// Plays pulses on the trackpad's own motor, through Apple's private MultitouchSupport. What is known about it, measured or guessed, is in docs/HAPTICS.md.
//
// Only one thing is ever sent: "play this waveform now", the same request the system makes for its own clicks. Nothing here changes a setting, the firmware's click or a preference.
// Every function is looked up at run time; what is missing makes us fall back: own waveforms, then the built-in clicks, then NSHapticFeedbackManager, then silence.
//
// One thread owns the motor. The game only drops pulses into a bounded queue and shows signs of life; no signs of life for 150 ms, another app in front, sleep or quit mean silence.
#import <Cocoa/Cocoa.h>
#import <IOKit/IOKitLib.h>
#import <QuartzCore/QuartzCore.h>
#include <dlfcn.h>
#include <mach/mach.h>
#include <mach/mach_time.h>
#include <mach/thread_policy.h>
#include <math.h>
#include <os/lock.h>
#include <pthread.h>
#include <stdatomic.h>
#include "hs_haptics.h"

#define ALIVE 0.15
#define ID_KEY "Multitouch Actuator ID"

static struct {
    CFTypeRef (*Create)(uint64_t); int (*Open)(CFTypeRef, int); int (*Close)(CFTypeRef); int (*Actuate)(CFTypeRef, int, unsigned, float, float);
    CFTypeRef (*WaveCreate)(CFDictionaryRef, int); int (*WavePlay)(CFTypeRef wave, CFTypeRef actuator, unsigned flags, float amplitude, float length); CFDataRef (*Table)(void);
} MT;

typedef struct { uint64_t id; bool external; int revision; } Motor;
typedef struct { double start, end; } Span;
static os_unfair_lock gLock = OS_UNFAIR_LOCK_INIT;                 // guards the queue, the shapes, the histories
static HHCore *gCore; static HHShape gShapes[HH_SHAPES]; static bool gDefined[HH_SHAPES];
static Span gSpans[64]; static uint32_t gSpanAt; static HHPulse gPast[256]; static uint32_t gPastHead, gPastTail;
static _Atomic double gBeat = -1e9, gEnd = -1e9, gWorstLate, gWorstCall, gMeanCall, gLastCall; static _Atomic int gMode, gCount, gOpen, gResult, gActive, gAsleep, gRescan, gReshape, gRunning;
static _Atomic int64_t gSubmitted, gPlayed, gFailed, gReopened; static _Atomic uint64_t gTarget;
static semaphore_t gWake; static pthread_t gThread; static bool gHaveThread;
static double gTick; static NSMutableArray *gObservers; static IONotificationPortRef gPort; static io_iterator_t gCame, gWent;
// The thread's own.
static CFTypeRef gMotor, gWave[HH_SHAPES], gTones[HH_SHAPES]; static uint64_t gMotorId; static float gRefBase = 35, gRefTone = 0.29f; static int gRevision; static double gNextTry; static bool gRefused; // opened, but would not play

HH_EXPORT double hh_now(void) { return CACurrentMediaTime(); }
static uint64_t host(double seconds) { return (uint64_t)(seconds / gTick); }
static bool bad(float v) { return !isfinite(v) || v < 0; }

static bool load(void) {
    static dispatch_once_t once; static bool ok;
    dispatch_once(&once, ^{
        void *h = dlopen("/System/Library/PrivateFrameworks/MultitouchSupport.framework/MultitouchSupport", RTLD_LAZY | RTLD_LOCAL); if (!h) return;
#define SYM(f, name) MT.f = dlsym(h, name)
        SYM(Create, "MTActuatorCreateFromDeviceID"); SYM(Open, "MTActuatorOpen"); SYM(Close, "MTActuatorClose"); SYM(Actuate, "MTActuatorActuate");
        SYM(WaveCreate, "MTActuationCreateFromDictionary"); SYM(WavePlay, "MTActuationActuate"); SYM(Table, "MTActuatorGetProductionPlist");
        ok = MT.Create && MT.Open && MT.Actuate;
    });
    return ok;
}

// ------------------------------------------------------------------ which motors there are
static CFMutableDictionaryRef matching(void) { NSMutableDictionary *d = [NSMutableDictionary dictionaryWithObject:@ID_KEY forKey:@"IOPropertyExistsMatch"]; return (CFMutableDictionaryRef)CFBridgingRetain(d); }
static int find_motors(Motor *out, int max) {
    io_iterator_t it; int n = 0; if (IOServiceGetMatchingServices(kIOMainPortDefault, matching(), &it) != KERN_SUCCESS) return 0;
    for (io_object_t s; (s = IOIteratorNext(it)); IOObjectRelease(s)) {
        id key = CFBridgingRelease(IORegistryEntryCreateCFProperty(s, CFSTR(ID_KEY), NULL, 0)), rev = CFBridgingRelease(IORegistryEntryCreateCFProperty(s, CFSTR("ActuatorRevision"), NULL, 0));
        id way = CFBridgingRelease(IORegistryEntrySearchCFProperty(s, kIOServicePlane, CFSTR("Transport"), NULL, kIORegistryIterateRecursively | kIORegistryIterateParents));
        if (![key isKindOfClass:NSNumber.class] || n >= max) continue;
        Motor m = { [key unsignedLongLongValue], [way isKindOfClass:NSString.class] && ([way containsString:@"Bluetooth"] || [way containsString:@"USB"]), [rev isKindOfClass:NSNumber.class] ? [rev intValue] : 0 };
        bool seen = false; for (int i = 0; i < n; i++) seen |= out[i].id == m.id; if (!seen) out[n++] = m;
    }
    IOObjectRelease(it); return n;
}
static void drain(io_iterator_t it) { for (io_object_t o; (o = IOIteratorNext(it)); ) IOObjectRelease(o); }
static void pads_changed(void *ref, io_iterator_t it) { drain(it); atomic_store(&gRescan, 1); if (gWake) semaphore_signal(gWake); }

// ------------------------------------------------------------------ waveforms
// Apple tunes its clicks for every generation of motor. Two numbers of that table (the full click, the strong 100 Hz tone) make our shares mean the same on all of them.
static void read_table(int revision) {
    gRefBase = 35; gRefTone = 0.29f; gRevision = revision; CFDataRef d = MT.Table ? MT.Table() : NULL; if (!d) return;
    id all = [NSPropertyListSerialization propertyListWithData:CFBridgingRelease(d) options:0 format:NULL error:NULL]; if (![all isKindOfClass:NSDictionary.class]) return;
    id list = all[[NSString stringWithFormat:@"Actuator_%d", revision]] ?: all[@"Default"]; if (![list isKindOfClass:NSArray.class]) return;
    for (id a in list) {
        if (![a isKindOfClass:NSDictionary.class]) continue; id w = a[@"Default"]; if (![w isKindOfClass:NSDictionary.class]) continue; int n = [a[@"ActuationID"] intValue];
        if (n == 6) { id b = w[@"BaseWaveform"]; float v = [b isKindOfClass:NSDictionary.class] ? [b[@"Amplitude"] floatValue] : 0; if (v >= 20 && v <= 60) gRefBase = v; }
        if (n == 15) { id t = w[@"Tones"]; id f = [t isKindOfClass:NSArray.class] ? [t firstObject] : nil; float v = [f isKindOfClass:NSDictionary.class] ? [f[@"Amplitude"] floatValue] : 0; if (v >= 0.1f && v <= 0.5f) gRefTone = v; }
    }
}
static CFTypeRef make_wave(const HHShape *s, bool withBase) {
    NSMutableArray *tones = [NSMutableArray array]; NSArray *names = @[@"Sine", @"Square", @"Sawtooth"];
    for (int i = 0; i < s->tones; i++) { const HHTone *t = &s->tone[i]; [tones addObject:@{ @"Type": names[(NSUInteger)t->type - 1], @"Amplitude": @(t->amplitude * gRefTone), @"DelayMS": @(t->delayMs), @"DurationMS": @(t->durationMs), @"FrequencykHz": @(t->kHz) }]; }
    NSDictionary *even = @{ @"Light": @1, @"Medium": @1, @"Firm": @1 };
    NSDictionary *d = @{ @"BaseWaveform": @{ @"Type": @"Gaussian", @"Amplitude": @(withBase ? s->base * gRefBase : 0), @"DurationMS": @(s->baseMs) }, @"BaseMultipliers": even, @"ToneMultipliers": even, @"Tones": tones };
    return MT.WaveCreate((__bridge CFDictionaryRef)d, 0);
}
static void drop(CFTypeRef *r) { if (*r) CFRelease(*r); *r = NULL; }
static void shape_waves(void) {
    HHShape s[HH_SHAPES]; bool has[HH_SHAPES]; atomic_store(&gReshape, 0); os_unfair_lock_lock(&gLock); memcpy(s, gShapes, sizeof s); memcpy(has, gDefined, sizeof has); os_unfair_lock_unlock(&gLock);
    for (int i = 0; i < HH_SHAPES; i++) { drop(&gWave[i]); drop(&gTones[i]); if (!has[i] || !MT.WaveCreate || !MT.WavePlay) continue; if (s[i].base > 0) gWave[i] = make_wave(&s[i], true); if (s[i].tones) gTones[i] = make_wave(&s[i], false); }
}
HH_EXPORT void hh_define(int index, const HHShape *in) {
    if (index < 0 || index >= HH_SHAPES || !in) return;
    HHShape s = *in; float sum = 0, end = 0; if (bad(s.base) || bad(s.baseMs)) return; s.base = fminf(s.base, 1.3f); s.baseMs = fminf(fmaxf(s.baseMs, 4), 8); s.tones = s.tones < 0 ? 0 : s.tones > HH_TONES ? HH_TONES : s.tones; if (s.preset < 1 || s.preset > 6) s.preset = 4;
    for (int i = 0; i < s.tones; i++) { HHTone *t = &s.tone[i]; if (bad(t->amplitude) || bad(t->delayMs) || bad(t->durationMs) || bad(t->kHz) || t->type < 1 || t->type > 3) return; t->delayMs = fminf(t->delayMs, 10.6f); t->durationMs = fminf(t->durationMs, 10.6f); t->kHz = fminf(fmaxf(t->kHz, 0.095f), 4); sum += t->amplitude; end = fmaxf(end, t->delayMs + t->durationMs); }
    if (sum > 1.2f) for (int i = 0; i < s.tones; i++) s.tone[i].amplitude *= 1.2f / sum; // together never far beyond what Apple plays
    os_unfair_lock_lock(&gLock); if (!gCore) gCore = hh_core_new(); gShapes[index] = s; gDefined[index] = true; hh_core_length(gCore, index, fmaxf(s.base > 0 ? s.baseMs : 0, end) / 1000); os_unfair_lock_unlock(&gLock); atomic_store(&gReshape, 1);
}

// ------------------------------------------------------------------ the motor, from its own thread only
static void motor_close(void) { if (!gMotor) return; if (MT.Close) MT.Close(gMotor); drop(&gMotor); atomic_store(&gOpen, 0); }
static int best_mode(void) { for (int i = 0; i < HH_SHAPES; i++) if (gWave[i] || gTones[i]) return HH_WAVES; return HH_PRESETS; }
static bool motor_open(double now) {
    if (atomic_exchange(&gRescan, 0)) gNextTry = 0; else if (gMotor && (atomic_load(&gTarget) == 0 || atomic_load(&gTarget) == gMotorId)) return true; else if (now < gNextTry) return gMotor != NULL;
    gNextTry = now + 2; Motor m[8]; int n = find_motors(m, 8), best = -1; atomic_store(&gCount, n); uint64_t want = atomic_load(&gTarget);
    for (int i = 0; i < n; i++) if (want && m[i].id == want) best = i;
    for (int i = 0; i < n && best < 0; i++) if (!m[i].external) best = i;
    if (best < 0 && n) best = 0;
    if (best < 0) { motor_close(); atomic_store(&gMode, HH_SILENT); return false; }
    if (gMotor && gMotorId == m[best].id) return true;
    motor_close(); CFTypeRef a = load() ? MT.Create(m[best].id) : NULL; int r = a ? MT.Open(a, 0) : -1;
    if (r != 0) { drop(&a); atomic_store(&gResult, r); atomic_store(&gMode, HH_FEEDBACK); return false; }
    gMotor = a; gMotorId = m[best].id; atomic_store(&gOpen, 1); read_table(m[best].revision); shape_waves();
    atomic_store(&gMode, gRefused ? HH_FEEDBACK : best_mode()); return true;
}
static int strike(const HHPulse *p) {
    const HHShape *s = &gShapes[p->shape]; // written by the game only before play begins; a torn read could at worst pick a neighbouring strength
    if (atomic_load(&gMode) == HH_WAVES) {
        float top = fminf(1.3f, gRefBase > 0 && s->base > 0 ? 70 / (s->base * gRefBase) : 1.3f), k = fminf(p->strength, fmaxf(top, 0.1f));
        CFTypeRef w = s->base * gRefBase * k >= 10 ? gWave[p->shape] : gTones[p->shape]; // the framework never plays a base pulse below 14 units, so the faintest touches are tones alone
        if (!w) w = gWave[p->shape] ?: gTones[p->shape]; if (w) return MT.WavePlay(w, gMotor, 0, k, 1);
    }
    return MT.Actuate(gMotor, s->preset, 0, fminf(fmaxf(p->strength * 1.2f, 0.5f), 1.4f), 1);
}
static void feedback(const HHPulse *p) {
    static double last; double now = hh_now(); if (p->strength < 0.2f || now - last < 0.045) return; last = now;
    NSHapticFeedbackPattern f = p->strength > 0.65f ? NSHapticFeedbackPatternLevelChange : p->strength > 0.4f ? NSHapticFeedbackPatternAlignment : NSHapticFeedbackPatternGeneric;
    dispatch_async(dispatch_get_main_queue(), ^{ [NSHapticFeedbackManager.defaultPerformer performFeedbackPattern:f performanceTime:NSHapticFeedbackPerformanceTimeNow]; });
}
static void play(HHPulse *p) {
    double t0 = hh_now(), late = t0 - p->at; int r = 0; bool own = motor_open(t0);
    if (own) {
        r = strike(p);
        if (r != 0) { atomic_fetch_add(&gFailed, 1); motor_close(); gNextTry = 0; if (motor_open(hh_now())) { atomic_fetch_add(&gReopened, 1); r = strike(p); } if (r != 0) { motor_close(); gNextTry = hh_now() + 2; gRefused = true; atomic_store(&gMode, HH_FEEDBACK); } } // the handle dies over sleep
        else if (gRefused) { gRefused = false; atomic_store(&gMode, best_mode()); } // only a pulse that was played makes it the player's motor again: until then the Mac keeps its own click
        atomic_store(&gResult, r);
    }
    if (!own || r != 0) { if (atomic_load(&gMode) != HH_FEEDBACK) return; feedback(p); }
    double t1 = hh_now(); if (own && r == 0) { atomic_store(&gLastCall, t1 - t0); if (t1 - t0 > atomic_load(&gWorstCall)) atomic_store(&gWorstCall, t1 - t0); double m = atomic_load(&gMeanCall); atomic_store(&gMeanCall, m == 0 ? t1 - t0 : m * 0.95 + (t1 - t0) * 0.05); }
    if (late > atomic_load(&gWorstLate)) atomic_store(&gWorstLate, late); atomic_fetch_add(&gPlayed, 1);
    os_unfair_lock_lock(&gLock);
    double end = t1 + hh_core_len(gCore, p->shape); if (end > atomic_load(&gEnd)) atomic_store(&gEnd, end); gSpans[gSpanAt++ % 64] = (Span){ t0, end };
    p->at = t0; gPast[gPastHead++ % 256] = *p; if (gPastHead - gPastTail > 256) gPastTail = gPastHead - 256;
    os_unfair_lock_unlock(&gLock);
}
static bool allowed(double now) { return now - atomic_load(&gBeat) < ALIVE && atomic_load(&gActive) && !atomic_load(&gAsleep); }

static void *run(void *x) {
    pthread_setname_np("hardscope.haptics"); mach_timebase_info_data_t tb; mach_timebase_info(&tb); double perMs = 1e6 * tb.denom / tb.numer;
    thread_time_constraint_policy_data_t rt = { .period = 0, .computation = (uint32_t)(0.5 * perMs), .constraint = (uint32_t)(2 * perMs), .preemptible = 1 };
    thread_policy_set(pthread_mach_thread_np(pthread_self()), THREAD_TIME_CONSTRAINT_POLICY, (thread_policy_t)&rt, THREAD_TIME_CONSTRAINT_POLICY_COUNT);
    double quiet = hh_now(); gNextTry = 0;
    while (atomic_load(&gRunning)) @autoreleasepool {
        double now = hh_now(); bool may = allowed(now); HHPulse p; int got = 0; double when;
        if (may) { quiet = now; if (!gMotor || atomic_load(&gRescan) || atomic_load(&gTarget)) motor_open(now); if (gMotor && atomic_load(&gReshape)) shape_waves(); }
        else if (gMotor && (now - quiet > 5 || !atomic_load(&gActive) || atomic_load(&gAsleep))) { motor_close(); gNextTry = 0; } // not ours while another app is in front
        os_unfair_lock_lock(&gLock); if (!may) hh_core_clear(gCore, ~0u); else got = hh_core_next(gCore, hh_now(), &p); when = hh_core_when(gCore); os_unfair_lock_unlock(&gLock);
        if (got) { play(&p); continue; }
        double wait = when - hh_now(); if (wait <= 0) continue;
        if (wait < 0.0015) { mach_wait_until(host(when)); continue; }
        wait = fmin(wait - 0.001, gMotor || may ? 0.1 : 1.0); semaphore_timedwait(gWake, (mach_timespec_t){ (unsigned)wait, (clock_res_t)((wait - floor(wait)) * 1e9) });
    }
    motor_close(); for (int i = 0; i < HH_SHAPES; i++) { drop(&gWave[i]); drop(&gTones[i]); }
    return NULL;
}

// ------------------------------------------------------------------ the game's side
HH_EXPORT int hh_start(void) {
    if (gHaveThread) return atomic_load(&gMode);
    mach_timebase_info_data_t tb; mach_timebase_info(&tb); gTick = 1e-9 * tb.numer / tb.denom;
    os_unfair_lock_lock(&gLock); if (!gCore) gCore = hh_core_new(); os_unfair_lock_unlock(&gLock);
    Motor m[8]; int n = find_motors(m, 8); atomic_store(&gCount, n); atomic_store(&gMode, n == 0 ? HH_SILENT : !load() ? HH_FEEDBACK : MT.WaveCreate && MT.WavePlay ? HH_WAVES : HH_PRESETS);
    if (!gWake) semaphore_create(mach_task_self(), &gWake, SYNC_POLICY_FIFO, 0);
    if (!gObservers) {
        gObservers = [NSMutableArray new]; NSNotificationCenter *c = NSNotificationCenter.defaultCenter, *w = NSWorkspace.sharedWorkspace.notificationCenter; atomic_store(&gActive, NSApp ? NSApp.isActive : 1);
        void (^on)(NSNotificationCenter *, NSNotificationName, dispatch_block_t) = ^(NSNotificationCenter *from, NSNotificationName name, dispatch_block_t f) { [gObservers addObject:@[from, [from addObserverForName:name object:nil queue:nil usingBlock:^(NSNotification *note) { f(); if (gWake) semaphore_signal(gWake); }]]]; };
        on(c, NSApplicationDidBecomeActiveNotification, ^{ atomic_store(&gActive, 1); }); on(c, NSApplicationDidResignActiveNotification, ^{ atomic_store(&gActive, 0); }); on(c, NSApplicationWillTerminateNotification, ^{ hh_stop(); });
        on(w, NSWorkspaceWillSleepNotification, ^{ atomic_store(&gAsleep, 1); }); on(w, NSWorkspaceDidWakeNotification, ^{ atomic_store(&gAsleep, 0); atomic_store(&gRescan, 1); });
        on(w, NSWorkspaceSessionDidResignActiveNotification, ^{ atomic_store(&gActive, 0); }); on(w, NSWorkspaceSessionDidBecomeActiveNotification, ^{ atomic_store(&gActive, NSApp ? NSApp.isActive : 1); });
    }
    if (!gPort) { gPort = IONotificationPortCreate(kIOMainPortDefault); IONotificationPortSetDispatchQueue(gPort, dispatch_get_global_queue(QOS_CLASS_UTILITY, 0)); if (IOServiceAddMatchingNotification(gPort, kIOFirstMatchNotification, matching(), pads_changed, NULL, &gCame) == KERN_SUCCESS) drain(gCame); if (IOServiceAddMatchingNotification(gPort, kIOTerminatedNotification, matching(), pads_changed, NULL, &gWent) == KERN_SUCCESS) drain(gWent); }
    atomic_store(&gRunning, 1); gHaveThread = pthread_create(&gThread, NULL, run, NULL) == 0; return atomic_load(&gMode);
}
HH_EXPORT void hh_stop(void) {
    if (!gHaveThread) return; atomic_store(&gRunning, 0); atomic_store(&gBeat, -1e9); hh_clear(~0u); semaphore_signal(gWake); pthread_join(gThread, NULL); gHaveThread = false;
    for (NSArray *o in gObservers) [o[0] removeObserver:o[1]]; gObservers = nil; if (gPort) { IONotificationPortDestroy(gPort); gPort = NULL; IOObjectRelease(gCame); IOObjectRelease(gWent); }
}
HH_EXPORT void hh_beat(int wanted) { double b = atomic_exchange(&gBeat, wanted ? hh_now() : -1e9); if (gWake && (wanted != 0) != (b > 0)) semaphore_signal(gWake); }
HH_EXPORT int hh_submit(const HHPulse *p, int n, uint32_t replace) {
    if (!gHaveThread || !p || n <= 0 || !allowed(hh_now())) return 0;
    os_unfair_lock_lock(&gLock); int k = hh_core_submit(gCore, p, n, hh_now(), replace); os_unfair_lock_unlock(&gLock); atomic_fetch_add(&gSubmitted, n); semaphore_signal(gWake); return k;
}
HH_EXPORT void hh_clear(uint32_t lanes) { os_unfair_lock_lock(&gLock); if (gCore) hh_core_clear(gCore, lanes); os_unfair_lock_unlock(&gLock); }
HH_EXPORT void hh_target(uint64_t id) { if (atomic_exchange(&gTarget, id) != id && gWake) semaphore_signal(gWake); }
HH_EXPORT double hh_since(void) { double e = atomic_load(&gEnd); return e < 0 ? 999 : fmax(0, hh_now() - e); }
HH_EXPORT int hh_moving(double t, double settle) { int r = 0; if (t > atomic_load(&gEnd) + settle) return 0; os_unfair_lock_lock(&gLock); for (int i = 0; i < 64 && !r; i++) r = gSpans[i].end > 0 && t >= gSpans[i].start && t <= gSpans[i].end + settle; os_unfair_lock_unlock(&gLock); return r; }
HH_EXPORT int hh_history(HHPulse *out, int max) { int n = 0; os_unfair_lock_lock(&gLock); while (n < max && gPastTail != gPastHead) out[n++] = gPast[gPastTail++ % 256]; os_unfair_lock_unlock(&gLock); return n; }
HH_EXPORT void hh_info(HHInfo *o) {
    os_unfair_lock_lock(&gLock); int64_t dropped = gCore ? hh_core_dropped(gCore) : 0; float load = gCore ? hh_core_load(gCore, hh_now()) : 0; os_unfair_lock_unlock(&gLock);
    *o = (HHInfo){ .mode = atomic_load(&gMode), .motors = atomic_load(&gCount), .open = atomic_load(&gOpen), .lastResult = atomic_load(&gResult), .submitted = atomic_load(&gSubmitted), .played = atomic_load(&gPlayed), .dropped = dropped, .failed = atomic_load(&gFailed), .reopened = atomic_load(&gReopened),
        .refBase = gRefBase, .refTone = gRefTone, .load = load, .revision = gRevision, .meanCall = atomic_load(&gMeanCall), .worstCall = atomic_load(&gWorstCall), .worstLate = atomic_load(&gWorstLate), .lastCall = atomic_load(&gLastCall) };
}
