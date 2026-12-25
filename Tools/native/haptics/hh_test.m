// hh_test            the scheduler, then the whole path with the hardware cut out (needs hh_dry inserted; build.sh does that)
// hh_test --live     on the real pad. Waits until nobody has touched keyboard or pad for 30 s, holds the pad lock, stops at the first input, about 15 s of single pulses in all
#import <Cocoa/Cocoa.h>
#include <fcntl.h>
#include <math.h>
#include <sys/file.h>
#include "hs_haptics.h"
static int gBad; static void check(bool ok, const char *what) { printf("%s %s\n", ok ? "ok  " : "FAIL", what); if (!ok) gBad++; }
static HHPulse pulse(double at, float s, int shape, int lane, int rank, int flags) { return (HHPulse){ at, s, (int16_t)shape, (uint8_t)lane, (uint8_t)rank, (uint8_t)flags, {0} }; }
static int run(HHCore *c, double from, double to, HHPulse *out, int max) { int n = 0; for (double t = from; t < to; t += 0.00025) { HHPulse p; while (n < max && hh_core_next(c, t, &p)) { p.at = t; out[n++] = p; } } return n; }

static void scheduler(void) {
    HHPulse o[256]; HHCore *c = hh_core_new(); for (int i = 0; i < HH_SHAPES; i++) hh_core_length(c, i, 0.010f);
    HHPulse seq[3] = { pulse(0, 1, 0, 0, 5, 0), pulse(0.030, 0.5f, 1, 0, 3, 0), pulse(0.060, 0.3f, 1, 0, 3, 0) };
    hh_core_submit(c, seq, 3, 0, 0); int n = run(c, 0, 1, o, 256); check(n == 3 && fabs(o[1].at - 0.030) < 0.0005 && fabs(o[2].at - 0.060) < 0.0005, "a sequence keeps its rhythm");

    for (int i = 0; i < 20; i++) { HHPulse t = pulse(i * 0.02, 0.4f, 2, 1, 1, 0); hh_core_submit(c, &t, 1, 10, 0); } HHPulse shot = pulse(0, 1, 0, 0, 5, 0); hh_core_submit(c, &shot, 1, 10.1, 0);
    n = run(c, 10, 11, o, 256); bool clear = true; double at = -1; for (int i = 0; i < n; i++) if (o[i].rank == 5) at = o[i].at; for (int i = 0; i < n; i++) if (o[i].rank == 1 && o[i].at > at - 0.0138 && o[i].at < at + 0.029) clear = false;
    check(at > 0 && fabs(at - 10.1) < 0.0005 && clear, "a shot in a rumble comes on time and has room around it");

    HHPulse kill = pulse(0, 0.9f, 3, 5, 4, HH_WAIT); hh_core_submit(c, &shot, 1, 20, 0); hh_core_submit(c, &kill, 1, 20, 0); n = run(c, 20, 21, o, 256); check(n == 2 && o[1].rank == 4 && o[1].at > 20.029 && o[1].at < 20.05, "a kill on top of its own shot is felt just after it");
    hh_core_submit(c, &kill, 1, 30, 0); hh_core_submit(c, &shot, 1, 30, 0); n = run(c, 30, 31, o, 256); check(n == 2 && o[0].rank == 5 && o[1].rank == 4, "also when the kill arrives first");

    HHPulse ring[4] = { pulse(0, 1, 0, 0, 5, 0), pulse(0.04, 0.4f, 1, 0, 3, 0), pulse(0.08, 0.3f, 1, 0, 3, 0), pulse(0.12, 0.2f, 1, 0, 3, 0) };
    hh_core_submit(c, ring, 4, 40, 1); run(c, 40, 40.0625, o, 256); hh_core_submit(c, ring, 1, 40.0625, 1); n = run(c, 40.0625, 41, o, 256); check(n == 1 && o[0].rank == 5, "the next shot ends the ring of the last one");

    hh_core_submit(c, ring, 4, 50, 0); hh_core_clear(c, ~0u); check(run(c, 50, 51, o, 256) == 0, "clear leaves nothing behind");
    hh_core_submit(c, ring, 1, 60, 0); check(run(c, 60.1, 61, o, 256) == 0, "what is late is not played late");
    HHPulse junk[4] = { pulse(0, NAN, 0, 0, 5, 0), pulse(-1, 1, 0, 0, 5, 0), pulse(0, 1, 99, 0, 5, 0), pulse(NAN, 1, 0, 0, 5, 0) }; check(hh_core_submit(c, junk, 4, 70, 0) == 0, "nonsense is refused");

    double load = 0; int late = 0; for (double t = 80; t < 90; t += 0.002) { HHPulse s = pulse(0.004, 1, 2, 1, 1, 0); hh_core_submit(c, &s, 1, t, 0); HHPulse p; while (hh_core_next(c, t, &p)) { if (t > 85) late++; } load = fmax(load, hh_core_load(c, t)); } check(load < 0.46, "a rumble that never ends fades to the ceiling"); printf("     load %.2f, %.0f pulses a second\n", load, late / 5.0);
    for (int i = 0; i < 5000; i++) { HHPulse s = pulse((i * 7919 % 4000) * 0.001, (i % 97) / 97.0f, i % HH_SHAPES, i % 6, i % 7, i % 3 == 0); hh_core_submit(c, &s, 1, 100, 0); } n = run(c, 100, 106, o, 256); bool apart = true; for (int i = 1; i < n; i++) if (o[i].at - o[i - 1].at < 0.0129 && o[i].rank <= o[i - 1].rank) apart = false; check(n > 20 && apart, "a flood stays in order and never overlaps");
    hh_core_free(c);
}

static HHShape sShot = { .base = 1, .baseMs = 7, .tones = 1, .preset = 6, .tone = { { 1, 1, 9, 0.12f, 1 } } }, sTick = { .base = 0.45f, .baseMs = 6, .preset = 1 }, sHum = { .tones = 1, .preset = 3, .tone = { { 0.6f, 0, 10, 0.1f, 1 } } };
static void info(void) { HHInfo i; hh_info(&i); printf("     mode %d, motors %d, open %d, revision %d, click %.0f, tone %.2f | played %lld, dropped %lld, failed %lld, reopened %lld, last result 0x%x | call mean %.3f ms worst %.3f ms, latest %.3f ms\n", i.mode, i.motors, i.open, i.revision, i.refBase, i.refTone, i.played, i.dropped, i.failed, i.reopened, i.lastResult, i.meanCall * 1e3, i.worstCall * 1e3, i.worstLate * 1e3); }
static void beat(double sec) { for (double t = hh_now(); hh_now() - t < sec;) { hh_beat(1); usleep(4000); } }

static void whole(void) {
    hh_define(0, &sShot); hh_define(1, &sTick); hh_define(2, &sHum); int mode = hh_start(); printf("     start: mode %d\n", mode); HHInfo i; hh_info(&i); if (i.motors == 0) { printf("skip  no pad with a motor here\n"); return; }
    HHPulse p = pulse(0, 1, 0, 0, 5, 0); check(hh_submit(&p, 1, 0) == 0, "silent until the game shows signs of life"); beat(0.3);
    HHPulse s[5] = { pulse(0.010, 1, 0, 0, 5, 0), pulse(0.050, 0.5f, 1, 0, 3, 0), pulse(0.090, 0.05f, 0, 0, 3, 0), pulse(0.130, 1, 2, 0, 3, 0), pulse(0.170, 1.4f, 0, 0, 5, 0) }; double t = hh_now(); hh_submit(s, 5, 0); beat(0.25);
    HHPulse h[16]; int n = hh_history(h, 16); double worst = 0; for (int k = 0; k < n && k < 5; k++) worst = fmax(worst, fabs(h[k].at - t - s[k].at)); check(n == 5, "all five played"); printf("     worst timing error %.3f ms\n", worst * 1e3); check(worst < 0.004, "on time without help from the frame rate");
    check(hh_moving(h[0].at + 0.005, 0) && !hh_moving(h[0].at + 0.030, 0.01), "knows when it moved"); check(hh_since() > 0.02 && hh_since() < 1, "time since the motor came to rest");
    HHPulse roll[20]; for (int k = 0; k < 20; k++) roll[k] = pulse(k * 0.03, 0.5f, 2, 1, 1, 0); hh_submit(roll, 20, 0); usleep(400000); n = hh_history(h, 16); check(n > 2 && n < 8, "silent when the game hangs"); printf("     %d pulses after the last sign of life\n", n);
    beat(0.05); hh_submit(roll, 20, 0); beat(0.1); hh_clear(~0u); hh_history(h, 16); beat(0.2); check(hh_history(h, 16) == 0, "stops when told");
    info(); hh_stop(); check(hh_start() == mode, "starts again after a stop"); beat(0.1); hh_submit(s, 1, 0); beat(0.05); check(hh_history(h, 16) == 1, "and plays"); hh_stop();
}

/// A pad whose motor opens but will not play. If the game called it its own every time it opens, the Mac's click would be silenced for nothing, again and again.
static void refuses(void) {
    hh_define(0, &sShot); hh_define(1, &sTick); hh_define(2, &sHum); int mode = hh_start(), ours = 0; HHInfo i; hh_info(&i); if (i.motors == 0) return; HHPulse p = pulse(0, 1, 0, 0, 5, 0); beat(0.1);
    setenv("HH_FAIL_AT", "0", 1); hh_submit(&p, 1, 0); beat(0.1); hh_info(&i); check(i.mode == HH_FEEDBACK && i.failed > 0, "a motor that will not play is not called ours");
    for (int k = 0; k < 6; k++) { beat(0.5); hh_info(&i); ours += i.mode != HH_FEEDBACK; hh_submit(&p, 1, 0); beat(0.02); hh_info(&i); ours += i.mode != HH_FEEDBACK; } check(ours == 0, "nor when it is opened again after two seconds");
    unsetenv("HH_FAIL_AT"); beat(2.1); hh_submit(&p, 1, 0); beat(0.1); hh_info(&i); check(i.mode == mode, "one pulse that was played, and it is ours again"); hh_stop();
}

// ------------------------------------------------------------------ live
static double idle(void) { return CGEventSourceSecondsSinceLastEventType(kCGEventSourceStateHIDSystemState, kCGAnyInputEventType); }
static bool touched(void) { return idle() < 1.0; }
static int live(const char *lock, double patience) {
    int fd = open(lock, O_CREAT | O_RDWR, 0644); double end = hh_now() + patience;
    for (;;) { if (idle() > 30 && flock(fd, LOCK_EX | LOCK_NB) == 0) break; if (hh_now() > end) { printf("not run: the Mac was in use the whole time, or the lock was taken\n"); return 2; } sleep(2); }
    hh_define(0, &sShot); hh_define(1, &sTick); hh_define(2, &sHum); printf("start: mode %d\n", hh_start()); beat(0.3); info();
    struct { const char *name; int shape; double gap; int n; float strength; } tests[] = { { "single full pulses", 0, 0.25, 4, 1 }, { "strength 0.2 to 1", 0, 0.25, 5, 0 }, { "hum", 2, 0.25, 3, 1 }, { "12 ms apart", 1, 0.012, 20, 0.6f }, { "9 ms apart", 1, 0.009, 20, 0.6f }, { "touching", 1, 0.0092, 20, 0.6f }, { "tones 13 ms apart", 2, 0.0135, 20, 0.8f } };
    for (unsigned k = 0; k < sizeof tests / sizeof *tests; k++) {
        HHPulse p[32], h[64]; for (int i = 0; i < tests[k].n; i++) p[i] = pulse(0.02 + i * tests[k].gap, tests[k].strength > 0 ? tests[k].strength : 0.2f * (float)(i + 1), tests[k].shape, 0, 5, 0); hh_history(h, 64); HHInfo a, b; hh_info(&a); int kept = hh_submit(p, tests[k].n, 0);
        for (double t = hh_now(); hh_now() - t < tests[k].n * tests[k].gap + 0.3;) { if (touched()) { hh_clear(~0u); hh_stop(); printf("stopped: input arrived\n"); return 3; } hh_beat(1); usleep(4000); }
        hh_info(&b); int n = hh_history(h, 64); double lo = 9, hi = 0; for (int i = 1; i < n; i++) { lo = fmin(lo, h[i].at - h[i - 1].at); hi = fmax(hi, h[i].at - h[i - 1].at); }
        printf("%-20s asked %d, kept %d, played %d, refused by the driver %lld, last result 0x%x, gaps %.2f to %.2f ms\n", tests[k].name, tests[k].n, kept, n, b.failed - a.failed, b.lastResult, n > 1 ? lo * 1e3 : 0, hi * 1e3);
    }
    // What happens when a stronger pulse cuts into a running one? All we can see from here is whether the driver takes it, and whether it makes us wait.
    HHShape longOne = { .base = 0.8f, .baseMs = 8, .tones = 2, .preset = 4, .tone = { { 0.5f, 0, 10.6f, 0.1f, 1 }, { 0.4f, 9.5f, 9, 0.11f, 1 } } }; hh_define(3, &longOne); beat(0.2); // 18.5 ms
    for (int gap = 0; gap <= 12; gap += 4) {
        double sum = 0, worst = 0; int n = 0; HHInfo a, b; hh_info(&a);
        for (int k = 0; k < 5; k++) {
            HHPulse first = pulse(0, 0.7f, 3, 0, 3, 0), second = pulse(0, 0.7f, 0, 0, 5, 0); HHPulse h[8]; hh_history(h, 8); if (touched()) { hh_stop(); printf("stopped: input arrived\n"); return 3; }
            if (gap) { hh_submit(&first, 1, 0); usleep(gap * 1000); } hh_beat(1); hh_submit(&second, 1, 0); beat(0.15); hh_info(&b); int got = hh_history(h, 8); if (got == (gap ? 2 : 1)) { n++; sum += b.lastCall; worst = fmax(worst, b.lastCall); }
        }
        hh_info(&b); printf(gap ? "cutting in after %2d ms: " : "alone%*s", gap ? gap : 18, ""); printf("%d of 5, call %.2f ms, worst %.2f ms, refused %lld, last result 0x%x\n", n, n ? sum / n * 1e3 : 0, worst * 1e3, b.failed - a.failed, b.lastResult);
    }
    info(); hh_stop(); flock(fd, LOCK_UN); return 0;
}

int main(int argc, char **argv) { @autoreleasepool {
    setvbuf(stdout, NULL, _IOLBF, 0); if (argc > 2 && !strcmp(argv[1], "--live")) return live(argv[2], argc > 3 ? atof(argv[3]) : 1500);
    scheduler(); if (getenv("DYLD_INSERT_LIBRARIES")) { whole(); refuses(); } else printf("skip  the motor path: not without hh_dry\n"); printf(gBad ? "%d FAILED\n" : "all good\n", gBad); return gBad != 0;
} }
