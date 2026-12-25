// Everything about the plugin that can be proven without a finger.
//   hs_test --listen 20   also describes the sensor while someone uses the pad: statistics only, no positions
#import <Cocoa/Cocoa.h>
#include "hs_trackpad.h"
static int gFail; static void check(bool ok, const char *what) { printf("%s %s\n", ok ? "pass" : "FAIL", what); if (!ok) gFail++; }
static void pump(double s) { NSDate *end = [NSDate dateWithTimeIntervalSinceNow:s]; for (NSEvent *e; (e = [NSApp nextEventMatchingMask:NSEventMaskAny untilDate:end inMode:NSDefaultRunLoopMode dequeue:YES]);) [NSApp sendEvent:e]; }
static void post(CGEventRef e) { NSEvent *n = [NSEvent eventWithCGEvent:e]; if (n) [NSApp postEvent:n atStart:NO]; CFRelease(e); }

// Summary statistics of whatever contact happens during the run: what the sensor is like, never where the fingers went.
static int cmp(const void *a, const void *b) { float x = *(const float *)a, y = *(const float *)b; return x < y ? -1 : x > y; }
typedef struct { const char *name; float v[60000]; int n; } Stat; static void add(Stat *s, float v) { if (s->n < 60000) s->v[s->n++] = v; }
static void show(Stat *s) { if (!s->n) { printf("  %-34s none\n", s->name); return; } qsort(s->v, s->n, 4, cmp); printf("  %-34s n %5d  1%% %8.3f  50%% %8.3f  90%% %8.3f  99%% %8.3f  max %8.3f\n", s->name, s->n, s->v[s->n / 100], s->v[s->n / 2], s->v[s->n * 9 / 10], s->v[s->n * 99 / 100], s->v[s->n - 1]); }
static void describe_sensor(double seconds) {
    static Stat interval = {"sensor interval ms"}, delay = {"arrival delay over the best ms"}, gap = {"gap while touching ms"}, size = {"size"}, major = {"major mm"}, ratio = {"major / minor"}, press = {"pressure"}, still = {"step while still mm"}, vel = {"driver velocity / measured"}, landStep = {"step on frames 1-3 mm"}, liftStep = {"step on last 3 frames mm"}, fastSize = {"size / recent peak above 150 mm/s"}, slowSize = {"size / recent peak below 60 mm/s"}, liftSize = {"size / recent peak, last frame"}, liftSpeed = {"speed when lifting mm/s"}, life = {"contact life ms"}, topSpeed = {"finger speed mm/s"};
    static HSFrame f[256]; static double offs[60000]; int no = 0, states[8] = {0}, multi = 0, frames = 0; HSFrame prev = {0}; struct { int id, age; float x, y, size, peak, step[3], speed; double t, born; } c[32] = {0}; double end = hs_now() + seconds;
    while (hs_now() < end) { pump(0.05); int n = hs_frames(1, f, 256);
        for (int k = 0; k < n; k++, frames++) { HSFrame *q = &f[k]; if (no < 60000) offs[no++] = q->arrived - q->time; if (prev.time) { add(&interval, (q->time - prev.time) * 1000); if (prev.count) add(&gap, (q->arrived - prev.arrived) * 1000); } multi += q->count > 1;
            for (int j = 0; j < q->count; j++) { HSTouch *t = &q->t[j]; states[t->state]++; if (t->state != 4 && t->state != 3) continue; int s = t->id & 31; double dt = q->time - c[s].t; add(&size, t->size); add(&major, t->major); if (t->minor > 0) add(&ratio, t->major / t->minor); add(&press, t->pressure);
                if (c[s].id == t->id && c[s].age > 0 && dt < 0.03) { float d = hypotf(t->x - c[s].x, t->y - c[s].y), v = d / dt; if (c[s].age <= 3) add(&landStep, d); if (c[s].speed < 1 && v < 12 && c[s].age > 12) add(&still, d); if (v > 60) add(&vel, hypotf(t->vx, t->vy) / v); c[s].speed += (v - c[s].speed) * 0.1f; c[s].step[c[s].age % 3] = d; c[s].peak = fmaxf(c[s].peak * expf(-dt / 0.2f), t->size); if (c[s].age > 5) { if (v > 150) add(&fastSize, t->size / c[s].peak); else if (v < 60) add(&slowSize, t->size / c[s].peak); add(&topSpeed, v); } }
                else { c[s].id = t->id; c[s].age = 0; c[s].speed = 50; c[s].peak = t->size; c[s].born = q->time; }
                c[s].age++; c[s].x = t->x; c[s].y = t->y; c[s].size = t->size; c[s].t = q->time; }
            if (prev.count > q->count) for (int j = 0; j < prev.count; j++) { int s = prev.t[j].id & 31; bool here = false; for (int z = 0; z < q->count; z++) here |= q->t[z].id == prev.t[j].id; if (!here && c[s].age > 6) { for (int z = 0; z < 3; z++) add(&liftStep, c[s].step[z]); add(&liftSize, c[s].size / c[s].peak); add(&liftSpeed, c[s].speed); add(&life, (prev.time - c[s].born) * 1000); } if (!here) c[s].id = -1; }
            prev = *q; } }
    double best = 1e18; for (int k = 0; k < no; k++) best = fmin(best, offs[k]); for (int k = 0; k < no; k++) add(&delay, (offs[k] - best) * 1000);
    HSInfo i; hs_info(&i); printf("listened: %d frames, %d with several fingers, states 3:%d 4:%d 5:%d, rejected %lld, dropped %lld\n", frames, multi, states[3], states[4], states[5], i.framesRejected, i.framesDropped);
    Stat *all[] = {&interval, &delay, &gap, &size, &major, &ratio, &press, &still, &vel, &landStep, &liftStep, &fastSize, &slowSize, &liftSize, &liftSpeed, &life, &topSpeed}; for (int k = 0; k < 17; k++) show(all[k]);
}

int main(int argc, char **argv) {
    setbuf(stdout, NULL);
    @autoreleasepool {
        [NSApplication sharedApplication]; [NSApp setActivationPolicy:NSApplicationActivationPolicyAccessory]; [NSApp finishLaunching];
        HSInfo i; double t0 = hs_now(); int bits = hs_start(); printf("start took %.1f ms, backends %d\n", (hs_now() - t0) * 1000, bits); hs_info(&i);
        check(i.frameworkLoaded, "MultitouchSupport loads"); check(i.devices > 0, "a pad opens"); check(i.structVerified == 1, "contact struct agrees with the framework's accessors");
        printf("surface %.1f x %.1f mm, mouse attached %d\n", i.widthMm, i.heightMm, i.mouseAttached); printf("force %d, device id %s\n", i.force, i.deviceId ? "known" : "unknown"); check(i.deviceId != 0, "device id for the haptics engine"); check(i.widthMm > 80 && i.widthMm < 200 && i.heightMm > 50 && i.heightMm < 150, "surface has a believable size");
        check(i.running && i.builtInOpen, "device is running with our callback"); check(i.monitor, "event monitor installed");
        for (int k = 0; k < 30; k++) { hs_stop(); hs_start(); } hs_info(&i); check(i.running && i.builtInOpen, "30 stop/start cycles without a pause");
        int pads = i.devices; [NSWorkspace.sharedWorkspace.notificationCenter postNotificationName:NSWorkspaceDidWakeNotification object:NSWorkspace.sharedWorkspace]; pump(0.05); hs_start(); hs_info(&i); check(i.running && i.builtInOpen && i.devices == pads, "after a sleep the pads are opened anew"); hs_start(); hs_info(&i); check(i.running && i.devices == pads, "and only once");
        HSEvent ev[256]; pump(0.05); while (hs_events(ev, 256)) {}

        // Events made here and posted only to ourselves.
        CGEventRef m = CGEventCreateMouseEvent(NULL, kCGEventMouseMoved, CGPointMake(50, 50), 0); CGEventSetIntegerValueField(m, kCGMouseEventDeltaX, 7); CGEventSetIntegerValueField(m, kCGMouseEventDeltaY, -3); CGEventSetDoubleValueField(m, kCGEventUnacceleratedPointerMovementX, 5); CGEventSetDoubleValueField(m, kCGEventUnacceleratedPointerMovementY, -2); post(m);
        int64_t phases[] = {128, 1, 2, 4}; for (int k = 0; k < 4; k++) { CGEventRef s = CGEventCreateScrollWheelEvent(NULL, kCGScrollEventUnitPixel, 2, k == 2 ? 11 : 0, k == 2 ? -4 : 0); CGEventSetIntegerValueField(s, kCGScrollWheelEventScrollPhase, phases[k]); CGEventSetIntegerValueField(s, kCGScrollWheelEventIsContinuous, 1); post(s); }
        CGEventRef mo = CGEventCreateScrollWheelEvent(NULL, kCGScrollEventUnitPixel, 2, 30, 0); CGEventSetIntegerValueField(mo, kCGScrollWheelEventMomentumPhase, 1); post(mo);
        post(CGEventCreateMouseEvent(NULL, kCGEventLeftMouseDown, CGPointMake(50, 50), 0)); post(CGEventCreateMouseEvent(NULL, kCGEventLeftMouseUp, CGPointMake(50, 50), 0)); pump(0.1);
        int n = hs_events(ev, 256); int move = 0, may = 0, change = 0, ended = 0, momentum = 0, down = 0, up = 0;
        for (int k = 0; k < n; k++) { HSEvent *e = &ev[k];
            if (e->type == HS_EV_POINTER && e->dx == 7 && e->dy == 3) { move++; printf("raw %.1f %.1f flags %d\n", e->rawx, e->rawy, e->flags); }
            if (e->type == HS_EV_SCROLL) { if (e->momentum) momentum++; else if (e->phase == NSEventPhaseMayBegin) may++; else if (e->phase == NSEventPhaseChanged) { change++; printf("scroll %.1f %.1f flags %d\n", e->dx, e->dy, e->flags); } else if (e->phase == NSEventPhaseEnded) ended++; }
            if (e->type == HS_EV_DOWN) down++; if (e->type == HS_EV_UP) up++; }
        check(move == 1, "pointer event read with both deltas"); check(may == 1 && change == 1 && ended == 1, "scroll phases may-begin, changed, ended"); check(momentum == 1, "momentum marked"); check(down == 1 && up == 1, "clicks read");

        hs_pressure_mode(1); hs_pressure_mode(0); hs_block_gestures(1); hs_block_gestures(0); check(true, "pressure mode and gesture blocking do not throw");

        if (argc > 2 && !strcmp(argv[1], "--listen")) describe_sensor(atof(argv[2]));
        hs_stop(); hs_info(&i); int64_t before = i.framesReceived; pump(0.2); hs_info(&i); check(!i.running && !i.monitor && i.framesReceived == before, "everything stops"); printf(gFail ? "%d FAILED\n" : "all passed\n", gFail);
    }
    return gFail != 0;
}
