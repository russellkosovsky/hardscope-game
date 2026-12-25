// Quiets the Mac's own click for HARDSCOPE and guarantees that it comes back. A separate process, so that nothing that happens to the game can prevent that.
//
//   hs_clickhelper --guard      started by the game; HS_CLICK_FOLDER is the game's folder, stdin a socket to the game. The first thing it does is to turn on a click that is off, whoever did it.
//                               Bytes in, each answered with one byte: S "silent, please" (repeated, also the heartbeat): 1 silent, d not now.
//                               R "give it back", B "give it back whatever you remember": 0 reads on, u no pad here has such a switch, F does not read on yet, still trying. The start counts as an R.
//                               Unasked: + it reads on again, given back by itself.
//   hs_clickhelper --status     prints the state of every pad
//   hs_clickhelper --restore    gives the click back by hand
//
// The click returns when the game says so, when the game is gone (any kind of death), when S stops for 2 s (a hang), and before sleep, screen lock, user switch, logout and
// shutdown. If it does not read back as on, this process stays and tries again for as long as it takes, also after the game is gone. It lets go only of a pad that the system
// no longer lists: the switch lives in the plugin that serves the pad, and a pad that comes back gets a new one, which starts with "on". The note stays then.
// The note is on disk before the click goes silent and leaves once its return was read back: if game and helper are both killed, the next start finds it and restores first.
// Only this process ever turns the click off. The game can turn it on too, if no helper answers.
#include "pad_click.h"
#include <CoreGraphics/CoreGraphics.h>
#include <IOKit/IOMessage.h>
#include <IOKit/pwr_mgt/IOPMLib.h>
#include <dispatch/dispatch.h>
#include <errno.h>
#include <fcntl.h>
#include <signal.h>
#include <stdbool.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/file.h>
#include <sys/socket.h>
#include <unistd.h>
#define HANG 2.0
#define GONE 60.0 // seconds without any pad in the system's list; a sleeping or re-registering one is back long before
static bool gSilent, gOwed, gSettled, gAsleep, gLeaving; // gSilent: a pad may be off because of us. gOwed: giving it back was tried and does not read as on yet
static double gHeard, gOwedSince, gUneasy, gNext, gNone; // gUneasy: since when we know that a helper died while the click was off, 0 if not. What it sent last may arrive late, so look again and again; gSettled after the first good look 2 s later. gNone: since when no pad is listed
static uint64_t gOff[PADS]; static int gOffs; static char gNote[1024]; static pid_t gGame; // gOff: the pads we turned off
static io_connect_t gPower; static dispatch_queue_t gQ; static dispatch_source_t gIn;

static void say(char c) { send(0, &c, 1, MSG_DONTWAIT); }
static bool noted(void) { return access(gNote, F_OK) == 0; }
static void suspect(void) { gUneasy = click_now(); gSettled = false; }

// True once every pad that is there was read back as on; a pad that never had the switch does not matter. Until then tick() goes on trying.
static bool restore(bool always) {
    click_trace("helper: turns it on"); int s = pads_restore(always); double t = click_now(); if (s != PAD_NONE) gNone = 0; else if (!gNone) gNone = t;
    if (s == PAD_NONE && t - gNone > GONE) { click_trace("helper: the pad is gone, and its switch with it"); gSilent = gOwed = false; gOffs = 0; gSettled = true; return true; }
    if (!pads_fine(s)) { click_trace("helper: does not read on yet"); if (!gOwed) gOwedSince = t; gOwed = true; return false; }
    click_trace("helper: reads on"); bool all = pads_there(gOff, gOffs); // a pad that left while it was off keeps the note once more
    gSilent = gOwed = false; gOffs = 0; gSettled = !gUneasy || click_now() - gUneasy > CLICK_LOOK; if (all && gSettled && noted()) { unlink(gNote); click_trace("helper: note gone"); }
    return true;
}
static void give_back(bool whatever) {
    int s = pads_state(); if (whatever || (s == PAD_OFF && !gSilent && !gOwed) || (noted() && !gSilent)) suspect(); // off without us, or left behind by an earlier helper
    if (whatever || s == PAD_OFF || gSilent || gOwed || noted()) s = restore(whatever) ? pads_state() : PAD_OFF;
    say(s == PAD_ON ? '0' : s == PAD_OFF ? 'F' : 'u');
}
static bool away(void) { // locked, or another user has the screen
    CFDictionaryRef d = CGSessionCopyCurrentDictionary(); if (!d) return true;
    bool gone = CFDictionaryGetValue(d, CFSTR("CGSSessionScreenIsLocked")) == kCFBooleanTrue || CFDictionaryGetValue(d, kCGSessionOnConsoleKey) != kCFBooleanTrue; CFRelease(d); return gone;
}
static bool all_off(void) { for (int t = 0; t < 10; t++) { PadClick p[PADS]; int n = pads_look(p); bool ok = n > 0; for (int i = 0; i < n; i++) ok &= p[i].value == PAD_OFF; if (ok) return true; usleep(10000); } return false; }
static void silence(void) {
    gHeard = click_now(); if (gSilent && !gOwed) { say('1'); return; }
    PadClick p[PADS]; int n = gOwed || gAsleep || gLeaving || away() ? 0 : pads_look(p); bool ok = n > 0; for (int i = 0; i < n; i++) ok &= p[i].value == PAD_ON; // only if every pad answers with a plain "on"
    for (int i = 0; i < n; i++) gOff[i] = p[i].id;
    if (!ok || !note_write(gNote, gOff, n)) { say('d'); return; }
    gSilent = true; gOffs = n; click_trace("helper: note written, turns it off"); for (int i = 0; i < n; i++) ok &= pad_write(p[i].id, 0);
    if (ok && all_off()) { click_trace("helper: reads off"); say('1'); } else { restore(false); say('d'); }
}
static void leave(void);
static void tick(void) { // ten times a second
    double t = click_now(); if (!gLeaving && (getppid() != gGame || gGame == 1)) { click_trace("helper: the game is gone"); leave(); return; } // the socket says so too, unless another program holds the game's end open
    if (gOwed) { if (t > gNext) { gNext = t + (t - gOwedSince < 60 ? 0.5 : 5); if (restore(false)) say('+'); } }
    else if (gSilent) { bool hang = t - gHeard > HANG; if (hang) click_trace("helper: no word from the game"); if ((hang || away()) && restore(false)) say('+'); }
    else if (gUneasy && t > gNext) { gNext = t + CLICK_LOOK; restore(false); }
    if (gLeaving && !gSilent && !gOwed && (!gUneasy || gSettled)) { click_trace("helper: leaves"); exit(0); }
}
static void leave(void) { if (!gLeaving) { gLeaving = true; if (gIn) dispatch_source_cancel(gIn); if (gSilent || gOwed) restore(false); } tick(); }
static void power(void *x, io_service_t s, natural_t type, void *arg) {
    if (type == kIOMessageSystemWillSleep) { gAsleep = true; if ((gSilent || gOwed) && restore(false)) say('+'); }
    if (type == kIOMessageSystemHasPoweredOn) gAsleep = false;
    if (type == kIOMessageSystemWillSleep || type == kIOMessageCanSystemSleep) IOAllowPowerChange(gPower, (long)arg);
}
static void hear(void) {
    static char before; char b[64]; ssize_t n = recv(0, b, sizeof b, MSG_DONTWAIT); if (n < 0 && (errno == EAGAIN || errno == EINTR)) return;
    if (n <= 0) { click_trace("helper: the game is gone"); leave(); return; }
    ssize_t back = n - 1; while (back >= 0 && b[back] == 'S') back--; // an S with a later wish behind it is out of date: do not switch off only to switch on again
    for (ssize_t i = 0; i < n; i++) { if (b[i] != before) click_trace(b[i] == 'S' ? "helper: asked for silence" : "helper: asked to give it back"); before = b[i]; if (b[i] != 'S') give_back(b[i] == 'B'); else if (i < back) say('d'); else silence(); }
}
static int show(void) {
    PadClick p[PADS]; int n = pads_look(p); if (n <= 0) puts(n ? "the trackpad cannot be asked" : "no trackpad with a click motor");
    for (int i = 0; i < n; i++) printf("pad %llx: the Mac's own click is %s\n", (unsigned long long)p[i].id, p[i].value == PAD_ON ? "on (normal)" : p[i].value == PAD_OFF ? "OFF" : p[i].value == PAD_NO_SWITCH ? "on: this macOS has no switch for it" : "not readable now");
    return n;
}

int main(int argc, char **argv) {
    if (argc == 2 && !strcmp(argv[1], "--status")) return show() > 0 ? 0 : 1;
    if (argc == 2 && !strcmp(argv[1], "--restore")) { bool ok = pads_fine(pads_restore(1)); show(); return ok ? 0 : 1; }
    const char *dir = getenv("HS_CLICK_FOLDER"); if (argc != 2 || strcmp(argv[1], "--guard") || !dir) { fputs("usage: hs_clickhelper --status | --restore\n", stderr); return 2; }
    click_trace("helper: starts"); signal(SIGPIPE, SIG_IGN); gGame = getppid(); char lock[1024]; snprintf(gNote, sizeof gNote, "%s/" CLICK_NOTE, dir); snprintf(lock, sizeof lock, "%s/" CLICK_LOCK, dir);
    int l = open(lock, O_RDWR | O_CREAT | O_CLOEXEC, 0600); if (l < 0) return 3; uint64_t left[PADS]; note_read(gNote, left); // its pads are known to have the switch
    for (int t = 0, s = PAD_ON; flock(l, LOCK_EX | LOCK_NB); t++, usleep(50000)) { // one helper at a time. The other may be stuck, or serve a copy of the game that is no longer in front: turning it on is right either way
        if (t % 10 == 0) s = pads_restore(0);
        if (s != PAD_OFF && (t >= 60 || getppid() != gGame)) { click_trace("helper: another one is in charge"); return 4; } // that one, or the note, takes care of a pad that does not answer now
    }
    char pid[16]; if (ftruncate(l, 0) || write(l, pid, snprintf(pid, sizeof pid, "%d\n", getpid())) < 0) click_trace("helper: could not note its id");
    gQ = dispatch_queue_create("clickguard", NULL); if (noted()) click_trace("helper: finds a note"); give_back(false);
    int sigs[] = { SIGTERM, SIGINT, SIGHUP, SIGQUIT };
    for (int i = 0; i < 4; i++) { signal(sigs[i], SIG_IGN); dispatch_source_t s = dispatch_source_create(DISPATCH_SOURCE_TYPE_SIGNAL, sigs[i], 0, gQ); dispatch_source_set_event_handler(s, ^{ click_trace("helper: told to quit"); leave(); }); dispatch_resume(s); }
    IONotificationPortRef port; io_object_t note; gPower = IORegisterForSystemPower(NULL, &port, power, &note); if (gPower) IONotificationPortSetDispatchQueue(port, gQ); else gAsleep = true; // cannot be told about sleep: never silence
    gIn = dispatch_source_create(DISPATCH_SOURCE_TYPE_READ, 0, 0, gQ); dispatch_source_set_event_handler(gIn, ^{ hear(); }); dispatch_resume(gIn);
    dispatch_source_t t = dispatch_source_create(DISPATCH_SOURCE_TYPE_TIMER, 0, 0, gQ); dispatch_source_set_timer(t, DISPATCH_TIME_NOW, NSEC_PER_SEC / 10, NSEC_PER_SEC / 50); dispatch_source_set_event_handler(t, ^{ tick(); }); dispatch_resume(t);
    dispatch_main();
}
