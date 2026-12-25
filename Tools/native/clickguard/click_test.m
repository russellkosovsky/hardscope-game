// The guard's test bodies; guard_test.py runs them.  game <folder> <seconds> [back|once|half]: a stand-in for the game that wants silence from 0.3 s on. back: presses the settings button half way and stops wanting. half: just stops wanting half way.
// once: stops wanting when silence ends by itself or the helper is lost, so that whatever brought the click back can be seen; otherwise the next helper silences it again within some 10 ms.
// watch: prints every change of the switch with the time.
#import <Cocoa/Cocoa.h>
#include "click_guard.h"
#include "pad_click.h"
#include <signal.h>
#define now click_now
static volatile sig_atomic_t gPlay = 1, gEnd; static void told(int s) { if (s == SIGUSR1) gPlay = !gPlay; else gEnd = 1; } // SIGUSR1: pause menu and back. SIGUSR2: quit, as from the menu
int main(int argc, char **argv) {
    setvbuf(stdout, NULL, _IOLBF, 0);
    if (argc == 2 && !strcmp(argv[1], "watch")) {
        PadClick was[PADS] = {{0}}, p[PADS]; int had = -2; for (;; usleep(10000)) {
            memset(p, 0, sizeof p); int n = pads_look(p); if (n == had && !memcmp(p, was, sizeof p)) continue;
            printf("%.4f", now()); for (int i = 0; i < n; i++) printf(" %llx=%d", (unsigned long long)p[i].id, p[i].value); puts(n > 0 ? "" : " none"); had = n; memcpy(was, p, sizeof p);
        }
    }
    if (argc == 3 && !strcmp(argv[1], "dog")) { // the dead man's switch of the live test: ready before anything is silenced, nobody's child, and after its time the click is on whatever else happened
        for (int s = 1; s < 32; s++) if (s != SIGKILL && s != SIGSTOP && s != SIGTRAP && s != SIGABRT && s != SIGSEGV && s != SIGBUS && s != SIGILL) signal(s, SIG_IGN);
        double end = now() + atof(argv[2]); PadClick p[PADS]; int n = pads_look(p); printf("%.4f armed, %d pads, pid %d\n", now(), n, getpid()); while (now() < end) usleep(20000);
        bool off = pads_state() != PAD_ON; click_trace(off ? "dog: finds it OFF" : "dog: finds it on"); printf("%.4f finds it %s\n", now(), off ? "OFF" : "on");
        while (pads_restore(1) != PAD_ON) usleep(200000); click_trace("dog: reads on"); printf("%.4f reads on\n", now()); return 0;
    }
    if (argc < 4 || strcmp(argv[1], "game")) return 2; signal(SIGUSR1, told); signal(SIGUSR2, told); int play = 1; bool hold = getenv("HS_TEST_HOLD") != NULL;
    double t0 = now(), secs = atof(argv[3]), slow = 0; bool half = argc > 4 && !strcmp(argv[4], "half"), back = argc > 4 && !strcmp(argv[4], "back"), once = argc > 4 && !strcmp(argv[4], "once"), enough = false, had = false, spoke = false; int s = -9; cg_start(argv[2]); slow = now() - t0; printf("%.4f start\n", now());
    pid_t parent = getppid(); while (now() - t0 < secs && getppid() == parent && !gEnd) { // the test is gone: so is the game
        double t = now(); if ((back || half) && !enough && t - t0 > secs / 2) { enough = true; click_trace("test: wants it back"); if (back) cg_give_back(); }
        if (gPlay != play) click_trace((play = gPlay) ? "test: plays on" : "test: wants it back"); int r = cg_want(t - t0 > 0.3 && !enough && gPlay); slow = fmax(slow, now() - t); had |= r == CG_SILENT; spoke |= r >= CG_REFUSED; if (once && ((had && r != CG_SILENT) || (spoke && r < CG_REFUSED))) enough = true; if (r != s) printf("%.4f state %d\n", now(), s = r); usleep(8000); if (hold && spoke) { hold = false; if (fork() == 0) { setsid(); sleep(4); _exit(0); } } // HS_TEST_HOLD: another program inherits the game's end of the socket
    }
    double t = now(); cg_stop(); printf("%.4f stopped, slowest call %.1f ms, stop %.1f ms\n", now(), slow * 1000, (now() - t) * 1000); return 0;
}
