// Finger-level access to a Mac trackpad for HARDSCOPE.
//
// Three sources run side by side and the game picks the best that works:
//   1 MultitouchSupport, Apple's private framework: every contact in true millimetres at about 125 Hz on its own thread.
//     Private API is acceptable here because this is a personal project that will never go through the App Store.
//     Everything is looked up at run time and sanity-checked, so a macOS update can only make us fall back, not crash.
//   2 NSTouch, public: contacts carried by gesture events.
//   3 Pointer, scroll, pressure and click events, public: always there.
// Consumers poll; no callback ever enters managed code, so script reloads are safe.
#import <Cocoa/Cocoa.h>
#import <IOKit/IOKitLib.h>
#import <QuartzCore/QuartzCore.h>
#include <dlfcn.h>
#include <math.h>
#include <os/lock.h>
#include <stdatomic.h>
#include "hs_trackpad.h"

// ------------------------------------------------------------------ rings
#define FRAME_RING 256
#define EVENT_RING 1024
typedef struct { HSFrame f[FRAME_RING]; _Atomic uint64_t head, tail; os_unfair_lock producers; } FrameRing;
static FrameRing gRings[3];
static HSEvent gEvents[EVENT_RING]; static _Atomic uint64_t gEvHead, gEvTail;
static _Atomic int64_t gFrames, gRejected, gDropped, gEventCount;
static _Atomic double gLastArrived;
static _Atomic int gActive, gMouse;

HS_EXPORT double hs_now(void) { return CACurrentMediaTime(); }

static void push_frame(int backend, const HSFrame *f) {
    FrameRing *r = &gRings[backend];
    os_unfair_lock_lock(&r->producers); // only producers contend, and only with two pads attached; the game never takes it
    uint64_t h = atomic_load_explicit(&r->head, memory_order_relaxed);
    if (h - atomic_load_explicit(&r->tail, memory_order_acquire) >= FRAME_RING) atomic_fetch_add(&gDropped, 1);
    else { r->f[h % FRAME_RING] = *f; atomic_store_explicit(&r->head, h + 1, memory_order_release); }
    os_unfair_lock_unlock(&r->producers);
    atomic_fetch_add(&gFrames, 1); atomic_store(&gLastArrived, f->arrived);
}
HS_EXPORT int hs_frames(int backend, HSFrame *out, int max) {
    if (backend < 1 || backend > 2) return 0;
    FrameRing *r = &gRings[backend]; int n = 0;
    uint64_t t = atomic_load_explicit(&r->tail, memory_order_relaxed), h = atomic_load_explicit(&r->head, memory_order_acquire);
    while (t < h && n < max) out[n++] = r->f[t++ % FRAME_RING];
    atomic_store_explicit(&r->tail, t, memory_order_release); return n;
}
static void push_event(const HSEvent *e) { // main thread only
    uint64_t h = atomic_load_explicit(&gEvHead, memory_order_relaxed);
    if (h - atomic_load_explicit(&gEvTail, memory_order_acquire) >= EVENT_RING) return;
    gEvents[h % EVENT_RING] = *e; atomic_store_explicit(&gEvHead, h + 1, memory_order_release); atomic_fetch_add(&gEventCount, 1);
}
HS_EXPORT int hs_events(HSEvent *out, int max) {
    int n = 0; uint64_t t = atomic_load_explicit(&gEvTail, memory_order_relaxed), h = atomic_load_explicit(&gEvHead, memory_order_acquire);
    while (t < h && n < max) out[n++] = gEvents[t++ % EVENT_RING];
    atomic_store_explicit(&gEvTail, t, memory_order_release); return n;
}

// ------------------------------------------------------------------ 1: MultitouchSupport
typedef struct { float x, y; } MTPoint; typedef struct { MTPoint pos, vel; } MTVector;
typedef struct {            // community-documented layout (OpenMultitouchSupport and others), checked by hs_verify_layout and per frame
    int32_t frame; double timestamp; int32_t identifier, state, fingerId, handId;
    MTVector normalized; float zTotal, zPressure, angle, major, minor; MTVector absolute;
    int32_t field14, field15; float zDensity;
} MTContact;
_Static_assert(sizeof(MTContact) == 96, "contact layout");
typedef void *MTDeviceRef;
typedef void (*MTFrameCallback)(MTDeviceRef, MTContact *, int, double, int);

static struct {
    CFArrayRef (*CreateList)(void); MTDeviceRef (*CreateDefault)(void);
    void (*Register)(MTDeviceRef, MTFrameCallback); void (*Unregister)(MTDeviceRef, MTFrameCallback);
    int (*Start)(MTDeviceRef, int); bool (*IsBuiltIn)(MTDeviceRef); bool (*IsRunning)(MTDeviceRef);
    int (*Surface)(MTDeviceRef, int *, int *); int (*DeviceId)(MTDeviceRef, uint64_t *); bool (*Force)(MTDeviceRef);
    float (*Major)(const MTContact *), (*Minor)(const MTContact *);
} MT;
static bool gLoaded; static MTDeviceRef gDevices[4]; static float gW[4], gH[4]; static int gDeviceCount, gLayout; static CFIndex gListed;
static _Atomic bool gMtRunning; static _Atomic int gCurrentPad; static uint64_t gListedIds; static bool gStale; // both from the main thread only

static bool load_framework(void) {
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        void *h = dlopen("/System/Library/PrivateFrameworks/MultitouchSupport.framework/MultitouchSupport", RTLD_LAZY | RTLD_LOCAL); if (!h) return;
#define SYM(field, name) MT.field = dlsym(h, name)
        SYM(CreateList, "MTDeviceCreateList"); SYM(CreateDefault, "MTDeviceCreateDefault"); SYM(Register, "MTRegisterContactFrameCallback"); SYM(Unregister, "MTUnregisterContactFrameCallback");
        SYM(Start, "MTDeviceStart"); SYM(IsBuiltIn, "MTDeviceIsBuiltIn"); SYM(IsRunning, "MTDeviceIsRunning"); SYM(Surface, "MTDeviceGetSensorSurfaceDimensions"); SYM(DeviceId, "MTDeviceGetDeviceID"); SYM(Force, "MTDeviceSupportsForce");
        SYM(Major, "MTContact_getEllipseMajorAxisRadius"); SYM(Minor, "MTContact_getEllipseMinorAxisRadius");
        gLoaded = MT.CreateList && MT.Register && MT.Unregister && MT.Start && MT.Surface;
    });
    return gLoaded;
}

// The framework reads its own struct through exported accessors: feed it a contact we filled in and see if it finds our values.
HS_EXPORT int hs_verify_layout(void) {
    if (!load_framework() || !MT.Major || !MT.Minor) return 0;
    _Alignas(16) uint8_t room[256] = {0}; MTContact *c = (MTContact *)room; c->state = 4; c->zTotal = 1; c->angle = 0.5f; c->major = 8.25f; c->minor = 7.5f;
    float a = MT.Major(c), b = MT.Minor(c); float r = b > 0 ? a / b : 0; // some versions return radii, some diameters: the ratio tells
    return fabsf(r - 1.1f) < 0.01f ? 1 : -1;
}

static bool sane(const MTContact *c, int n, float w, float h) {
    if (n < 0 || n > 32) return false;
    for (int i = 0; i < n && i < HS_MAX_TOUCHES; i++) {
        const MTContact *t = &c[i];
        if (t->state < 0 || t->state > 7 || !isfinite(t->normalized.pos.x) || !isfinite(t->normalized.pos.y) || !isfinite(t->zTotal)) return false;
        if (t->normalized.pos.x < -0.05f || t->normalized.pos.x > 1.05f || t->normalized.pos.y < -0.05f || t->normalized.pos.y > 1.05f) return false;
        if (t->identifier < 0 || t->identifier > 4096 || t->zTotal < 0 || t->zTotal > 100) return false;
    }
    return true;
}
static float clean(float v, float max) { return isfinite(v) && v >= 0 && v < max ? v : 0; }

static void mt_frame(MTDeviceRef device, MTContact *c, int n, double time, int frame) {
    if (!atomic_load(&gMtRunning)) return;
    int d = -1; for (int i = 0; i < gDeviceCount; i++) if (gDevices[i] == device) d = i;
    if (d < 0) return;
    if (!sane(c, n, gW[d], gH[d])) { atomic_fetch_add(&gRejected, 1); return; }
    HSFrame f = { .time = time, .arrived = CACurrentMediaTime(), .backend = HS_BACKEND_MULTITOUCH };
    for (int i = 0; i < n && f.count < HS_MAX_TOUCHES; i++) {
        const MTContact *t = &c[i]; if (t->state < 3 || t->state > 5) continue; // 1, 2 hover in; 6, 7 linger out
        HSTouch *o = &f.t[f.count++]; o->id = t->identifier; o->state = t->state;
        o->x = t->normalized.pos.x * gW[d]; o->y = t->normalized.pos.y * gH[d]; o->vx = isfinite(t->normalized.vel.x) ? t->normalized.vel.x * gW[d] : 0; o->vy = isfinite(t->normalized.vel.y) ? t->normalized.vel.y * gH[d] : 0;
        o->size = clean(t->zTotal, 100); o->major = clean(t->major, 200); o->minor = clean(t->minor, 200); o->angle = isfinite(t->angle) ? t->angle : 0; o->pressure = clean(t->zPressure, 5000); o->density = clean(t->zDensity, 1000);
    }
    // With a second pad attached the one being touched has the floor.
    if (f.count > 0) atomic_store(&gCurrentPad, d); else if (atomic_load(&gCurrentPad) != d) return;
    push_frame(HS_BACKEND_MULTITOUCH, &f);
}

static void mt_stop(void);
// Which pads the system has now. One that went and came back is a new entry, even when the number is the same.
static uint64_t pads_listed(void) {
    io_iterator_t it; uint64_t sum = 0, id; if (IOServiceGetMatchingServices(kIOMainPortDefault, IOServiceMatching("AppleMultitouchDevice"), &it) != KERN_SUCCESS) return 0;
    for (io_object_t s; (s = IOIteratorNext(it)); IOObjectRelease(s)) if (IORegistryEntryGetRegistryEntryID(s, &id) == KERN_SUCCESS) sum += id * 0x9E3779B97F4A7C15ull;
    IOObjectRelease(it); return sum;
}
static bool mt_start(void) {
    if (!load_framework()) return false;
    uint64_t ids = pads_listed();
    if (gDeviceCount > 0) { // a Magic Trackpad may have come or gone since
        CFArrayRef now = MT.CreateList(); CFIndex n = now ? CFArrayGetCount(now) : 0; if (now) CFRelease(now);
        if (n != gListed || ids != gListedIds || gStale) { mt_stop(); gDeviceCount = 0; } // the old handles are kept alive on purpose, see mt_stop
        else if (atomic_load(&gMtRunning)) return true;
    }
    if (gDeviceCount == 0) { // opened once and kept: releasing devices is where this framework is fragile
        CFArrayRef list = MT.CreateList(); gListed = list ? CFArrayGetCount(list) : 0; gListedIds = ids; gStale = false;
        for (CFIndex i = 0; list && i < CFArrayGetCount(list) && gDeviceCount < 4; i++) {
            MTDeviceRef d = (MTDeviceRef)CFArrayGetValueAtIndex(list, i); int w = 0, h = 0; if (MT.Surface(d, &w, &h) != 0 || h < 3000 || w > 40000 || w <= h) continue; // skips the Touch Bar (a strip) and the Magic Mouse (taller than wide)
            CFRetain(d); gDevices[gDeviceCount] = d; gW[gDeviceCount] = w / 100.0f; gH[gDeviceCount] = h / 100.0f;
            bool builtIn = MT.IsBuiltIn && MT.IsBuiltIn(d);
            if (builtIn && gDeviceCount > 0) { MTDeviceRef td = gDevices[0]; gDevices[0] = d; gDevices[gDeviceCount] = td; float tw = gW[0], th = gH[0]; gW[0] = gW[gDeviceCount]; gH[0] = gH[gDeviceCount]; gW[gDeviceCount] = tw; gH[gDeviceCount] = th; }
            gDeviceCount++;
        }
        if (list) CFRelease(list);
    }
    if (gDeviceCount == 0) return false;
    if (gLayout == 0) gLayout = hs_verify_layout();
    if (gLayout < 0) return false;
    atomic_store(&gCurrentPad, 0); atomic_store(&gMtRunning, true); int ok = 0;
    for (int i = 0; i < gDeviceCount; i++) { MT.Register(gDevices[i], mt_frame); ok += MT.IsRunning && MT.IsRunning(gDevices[i]) ? 1 : MT.Start(gDevices[i], 0) == 0; }
    return ok > 0;
}
// Takes our callback off and leaves the device itself open until the process ends: MTDeviceStop traps inside the framework
// when it comes soon after a start (seen on macOS 27), which is exactly what a script reload does. An idle device costs nothing.
static void mt_stop(void) {
    if (!atomic_exchange(&gMtRunning, false)) return;
    for (int i = 0; i < gDeviceCount; i++) MT.Unregister(gDevices[i], mt_frame);
}

// ------------------------------------------------------------------ 2 and 3: AppKit
static id gMonitor; static NSMutableArray *gObservers; static NSPressureConfiguration *gPressure; static int gDeep;
static NSMutableDictionary<id, NSNumber *> *gTouchIds; static int gNextTouch; static dispatch_source_t gMouseTimer;
static NSHashTable<NSView *> *gViews;

static void prepare_view(NSView *v) {
    if (!v) return;
    if (![gViews containsObject:v]) { [gViews addObject:v]; v.allowedTouchTypes |= NSTouchTypeMaskIndirect; v.wantsRestingTouches = YES; }
    v.pressureConfiguration = gPressure;
    for (NSView *s in v.subviews) prepare_view(s);
}
static void prepare_window(void) { NSWindow *w = NSApp.keyWindow ?: NSApp.mainWindow; if (w) prepare_view(w.contentView); }

static void read_touches(NSEvent *e) {
    NSSet<NSTouch *> *all = [e touchesMatchingPhase:NSTouchPhaseAny inView:nil]; if (all.count == 0) return;
    HSFrame f = { .time = e.timestamp, .arrived = CACurrentMediaTime(), .backend = HS_BACKEND_NSTOUCH };
    for (NSTouch *t in all) {
        if (t.type != NSTouchTypeIndirect) continue;
        id key = (id)t.identity; NSNumber *n = gTouchIds[key];
        bool gone = t.phase == NSTouchPhaseEnded || t.phase == NSTouchPhaseCancelled;
        if (gone) { if (n) [gTouchIds removeObjectForKey:key]; continue; }
        if (!n) { n = @(++gNextTouch); gTouchIds[key] = n; }
        if (f.count >= HS_MAX_TOUCHES) continue;
        NSPoint p = t.normalizedPosition; NSSize s = t.deviceSize; HSTouch *o = &f.t[f.count++];
        o->id = n.intValue; o->state = t.phase == NSTouchPhaseBegan ? 3 : 4; o->x = p.x * s.width * 25.4 / 72; o->y = p.y * s.height * 25.4 / 72;
    }
    if (f.count == 0) [gTouchIds removeAllObjects];
    push_frame(HS_BACKEND_NSTOUCH, &f);
}

static void read_event(NSEvent *e) {
    HSEvent o = { .time = e.timestamp };
    switch (e.type) {
        case NSEventTypeGesture: case NSEventTypeBeginGesture: case NSEventTypeEndGesture: read_touches(e); return;
        case NSEventTypeMagnify: o.type = HS_EV_MAGNIFY; o.magnification = e.magnification; o.phase = (int)e.phase; push_event(&o); read_touches(e); return;
        case NSEventTypePressure: o.type = HS_EV_PRESSURE; o.stage = (int)e.stage; o.pressure = e.pressure; o.phase = (int)e.phase; push_event(&o); return;
        case NSEventTypeMouseMoved: case NSEventTypeLeftMouseDragged: case NSEventTypeRightMouseDragged: case NSEventTypeOtherMouseDragged: {
            o.type = HS_EV_POINTER; o.dx = e.deltaX; o.dy = -e.deltaY; if (e.subtype == NSEventSubtypeTouch) o.flags |= HS_FLAG_TOUCH_DEVICE;
            CGEventRef cg = e.CGEvent;
            if (cg) { o.rawx = CGEventGetDoubleValueField(cg, kCGEventUnacceleratedPointerMovementX); o.rawy = -CGEventGetDoubleValueField(cg, kCGEventUnacceleratedPointerMovementY); if (o.rawx != 0 || o.rawy != 0) o.flags |= HS_FLAG_HAS_RAW; }
            push_event(&o); return;
        }
        case NSEventTypeLeftMouseDown: case NSEventTypeRightMouseDown: case NSEventTypeOtherMouseDown:
            if (gDeep) [gPressure set];
            o.type = HS_EV_DOWN; o.button = (int)e.buttonNumber; o.pressure = e.pressure; if (e.subtype == NSEventSubtypeTouch) o.flags |= HS_FLAG_TOUCH_DEVICE; push_event(&o); return;
        case NSEventTypeLeftMouseUp: case NSEventTypeRightMouseUp: case NSEventTypeOtherMouseUp:
            o.type = HS_EV_UP; o.button = (int)e.buttonNumber; if (e.subtype == NSEventSubtypeTouch) o.flags |= HS_FLAG_TOUCH_DEVICE; push_event(&o); return;
        case NSEventTypeScrollWheel:
            o.type = HS_EV_SCROLL; o.phase = (int)e.phase; o.momentum = (int)e.momentumPhase; o.dx = e.scrollingDeltaX; o.dy = e.scrollingDeltaY;
            if (e.hasPreciseScrollingDeltas) o.flags |= HS_FLAG_PRECISE; if (e.isDirectionInvertedFromDevice) o.flags |= HS_FLAG_INVERTED; push_event(&o); return;
        default: return;
    }
}

static int find_mouse(void) { // any pointing device that is not a trackpad
    io_iterator_t it; int found = 0; if (IOServiceGetMatchingServices(kIOMainPortDefault, IOServiceMatching("IOHIDDevice"), &it) != KERN_SUCCESS) return 0;
    for (io_object_t s; (s = IOIteratorNext(it)); IOObjectRelease(s)) {
        int page = 0, usage = 0; CFTypeRef p = IORegistryEntryCreateCFProperty(s, CFSTR("PrimaryUsagePage"), NULL, 0), u = IORegistryEntryCreateCFProperty(s, CFSTR("PrimaryUsage"), NULL, 0), name = IORegistryEntryCreateCFProperty(s, CFSTR("Product"), NULL, 0), in = IORegistryEntryCreateCFProperty(s, CFSTR("Built-In"), NULL, 0);
        if (p && CFGetTypeID(p) == CFNumberGetTypeID()) CFNumberGetValue(p, kCFNumberIntType, &page); if (u && CFGetTypeID(u) == CFNumberGetTypeID()) CFNumberGetValue(u, kCFNumberIntType, &usage);
        bool pad = name && CFGetTypeID(name) == CFStringGetTypeID() && CFStringFind(name, CFSTR("Trackpad"), kCFCompareCaseInsensitive).location != kCFNotFound;
        bool points = page == 1 && usage == 2; NSArray *pairs = CFBridgingRelease(IORegistryEntryCreateCFProperty(s, CFSTR("DeviceUsagePairs"), NULL, 0)); // some mice name their keyboard part first
        if ([pairs isKindOfClass:NSArray.class]) for (NSDictionary *d in pairs) if ([d isKindOfClass:NSDictionary.class]) points |= [d[@"DeviceUsagePage"] intValue] == 1 && [d[@"DeviceUsage"] intValue] == 2;
        if (points && !pad && name && !(in && CFEqual(in, kCFBooleanTrue))) found++;
        if (p) CFRelease(p); if (u) CFRelease(u); if (name) CFRelease(name); if (in) CFRelease(in);
    }
    IOObjectRelease(it); return found;
}

HS_EXPORT int hs_start(void) {
    if (!gMonitor) {
        gTouchIds = [NSMutableDictionary new]; gViews = [NSHashTable weakObjectsHashTable]; gPressure = [[NSPressureConfiguration alloc] initWithPressureBehavior:gDeep ? NSPressureBehaviorPrimaryDeepClick : NSPressureBehaviorPrimaryClick];
        NSEventMask m = NSEventMaskMouseMoved | NSEventMaskLeftMouseDragged | NSEventMaskRightMouseDragged | NSEventMaskOtherMouseDragged | NSEventMaskLeftMouseDown | NSEventMaskLeftMouseUp | NSEventMaskRightMouseDown | NSEventMaskRightMouseUp
            | NSEventMaskOtherMouseDown | NSEventMaskOtherMouseUp | NSEventMaskScrollWheel | NSEventMaskPressure | NSEventMaskGesture | NSEventMaskBeginGesture | NSEventMaskEndGesture | NSEventMaskMagnify;
        gMonitor = [NSEvent addLocalMonitorForEventsMatchingMask:m handler:^NSEvent *(NSEvent *e) { read_event(e); return e; }];
        gObservers = [NSMutableArray new]; NSNotificationCenter *c = NSNotificationCenter.defaultCenter; atomic_store(&gActive, NSApp.isActive);
        [gObservers addObject:[c addObserverForName:NSApplicationDidBecomeActiveNotification object:nil queue:nil usingBlock:^(NSNotification *n) { atomic_store(&gActive, 1); prepare_window(); }]];
        [gObservers addObject:[c addObserverForName:NSApplicationDidResignActiveNotification object:nil queue:nil usingBlock:^(NSNotification *n) { atomic_store(&gActive, 0); hs_block_gestures(0); }]];
        [gObservers addObject:[c addObserverForName:NSApplicationWillTerminateNotification object:nil queue:nil usingBlock:^(NSNotification *n) { hs_stop(); }]];
        [gObservers addObject:[c addObserverForName:NSWindowDidBecomeKeyNotification object:nil queue:nil usingBlock:^(NSNotification *n) { prepare_window(); }]];
        [gObservers addObject:[NSWorkspace.sharedWorkspace.notificationCenter addObserverForName:NSWorkspaceDidWakeNotification object:nil queue:NSOperationQueue.mainQueue usingBlock:^(NSNotification *n) { gStale = true; }]]; // the handles may not live through sleep
        prepare_window();
        gMouseTimer = dispatch_source_create(DISPATCH_SOURCE_TYPE_TIMER, 0, 0, dispatch_get_global_queue(QOS_CLASS_UTILITY, 0)); atomic_store(&gMouse, find_mouse());
        dispatch_source_set_timer(gMouseTimer, dispatch_time(DISPATCH_TIME_NOW, 2 * NSEC_PER_SEC), 2 * NSEC_PER_SEC, NSEC_PER_SEC / 2); dispatch_source_set_event_handler(gMouseTimer, ^{ atomic_store(&gMouse, find_mouse()); }); dispatch_resume(gMouseTimer);
    }
    int bits = 1 << HS_BACKEND_NSTOUCH | 1 << HS_BACKEND_POINTER; if (mt_start()) bits |= 1 << HS_BACKEND_MULTITOUCH; return bits;
}
HS_EXPORT void hs_stop(void) {
    mt_stop(); hs_block_gestures(0);
    if (gMonitor) { [NSEvent removeMonitor:gMonitor]; gMonitor = nil; }
    for (id o in gObservers) { [NSNotificationCenter.defaultCenter removeObserver:o]; [NSWorkspace.sharedWorkspace.notificationCenter removeObserver:o]; } gObservers = nil;
    if (gMouseTimer) { dispatch_source_cancel(gMouseTimer); gMouseTimer = nil; }
    for (int i = 1; i <= 2; i++) atomic_store(&gRings[i].tail, atomic_load(&gRings[i].head)); atomic_store(&gEvTail, atomic_load(&gEvHead));
}

HS_EXPORT void hs_pressure_mode(int deep) {
    if (gDeep == deep && gPressure) return;
    gDeep = deep; gPressure = [[NSPressureConfiguration alloc] initWithPressureBehavior:deep ? NSPressureBehaviorPrimaryDeepClick : NSPressureBehaviorPrimaryClick]; if (gMonitor) prepare_window();
}

static bool gBlocked; static NSApplicationPresentationOptions gBefore;
HS_EXPORT void hs_block_gestures(int block) {
    if ((block != 0) == gBlocked) return;
    if (block && !NSApp.isActive) return;
    @try {
        if (block) {
            gBefore = NSApp.presentationOptions; bool full = (NSApp.currentSystemPresentationOptions & NSApplicationPresentationFullScreen) != 0;
            // Switching off process switching also switches off Mission Control and the swipes between Spaces.
            NSApp.presentationOptions = NSApplicationPresentationDisableProcessSwitching | (full ? NSApplicationPresentationFullScreen | NSApplicationPresentationAutoHideDock | NSApplicationPresentationAutoHideMenuBar : NSApplicationPresentationHideDock | NSApplicationPresentationHideMenuBar);
        } else NSApp.presentationOptions = gBefore;
        gBlocked = block != 0;
    } @catch (NSException *x) { gBlocked = false; NSLog(@"HSTrackpad: %@", x.reason); }
}
HS_EXPORT int hs_mouse(void) { return atomic_load(&gMouse); }
HS_EXPORT int hs_active(void) { return atomic_load(&gActive); }

HS_EXPORT void hs_info(HSInfo *o) {
    *o = (HSInfo){ .frameworkLoaded = load_framework(), .devices = gDeviceCount, .running = atomic_load(&gMtRunning), .monitor = gMonitor != nil, .mouseAttached = atomic_load(&gMouse), .structVerified = gLayout,
        .framesReceived = atomic_load(&gFrames), .framesRejected = atomic_load(&gRejected), .framesDropped = atomic_load(&gDropped), .eventsReceived = atomic_load(&gEventCount), .lastFrameArrived = atomic_load(&gLastArrived) };
    int d = atomic_load(&gCurrentPad); if (d < gDeviceCount) { o->widthMm = gW[d]; o->heightMm = gH[d]; o->force = !MT.Force || MT.Force(gDevices[d]); if (MT.DeviceId) MT.DeviceId(gDevices[d], &o->deviceId); o->builtInOpen = MT.IsBuiltIn && MT.IsBuiltIn(gDevices[0]) && MT.IsRunning && MT.IsRunning(gDevices[0]); }
}
