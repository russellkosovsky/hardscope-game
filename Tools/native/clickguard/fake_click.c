// Stand-in for the real switch in tests: lines of "id value" in the file named by HS_FAKE_CLICK. Never part of the game.
// HS_FAKE_SLOW   every look takes up to that many ms, as on a very busy Mac
// HS_FAKE_LATE   every write takes up to that many ms, and is carried out even if whoever sent it dies meanwhile, like a message that waits in the system's queue
// HS_FAKE_FLAKY  that many looks and writes in a hundred fail: no answer at all, or one pad that seems to have no switch or not to be there
// HS_FAKE_HOLD   such a late write also keeps every open file of its sender open, like a program that another part of the game started at the wrong moment
#include "pad_click.h"
#include <fcntl.h>
#include <stdio.h>
#include <stdlib.h>
#include <sys/file.h>
#include <sys/wait.h>
#include <unistd.h>
static int setting(const char *name) { const char *s = getenv(name); return s ? atoi(s) : 0; }
static int look(PadClick out[PADS]) {
    FILE *f = fopen(getenv("HS_FAKE_CLICK"), "r"); if (!f) return -1; int n = 0; unsigned long long id; int v;
    while (n < PADS && fscanf(f, "%llu %d", &id, &v) == 2) out[n++] = (PadClick){ id, v };
    fclose(f); return n;
}
int pads_read(PadClick out[PADS]) {
    if (setting("HS_FAKE_SLOW")) usleep(arc4random_uniform(1000 * setting("HS_FAKE_SLOW") + 1));
    int n = look(out); if ((int)arc4random_uniform(100) >= setting("HS_FAKE_FLAKY")) return n;
    int how = arc4random_uniform(3); if (how == 0 || n <= 0) return -1; out[arc4random_uniform(n)].value = how == 1 ? PAD_NO_SWITCH : PAD_NO_ANSWER; return n;
}
static int carry_out(uint64_t id, int on) {
    char tmp[1024]; snprintf(tmp, sizeof tmp, "%s.stuck", getenv("HS_FAKE_CLICK")); if (access(tmp, F_OK) == 0) return 1; // a switch that says yes and does nothing
    snprintf(tmp, sizeof tmp, "%s.lock", getenv("HS_FAKE_CLICK")); int l = open(tmp, O_RDWR | O_CREAT, 0600); flock(l, LOCK_EX); PadClick p[PADS]; int n = look(p);
    snprintf(tmp, sizeof tmp, "%s.%d", getenv("HS_FAKE_CLICK"), getpid()); FILE *f = fopen(tmp, "w"); if (!f) return 0;
    for (int i = 0; i < n; i++) fprintf(f, "%llu %d\n", (unsigned long long)p[i].id, p[i].id == id ? on : p[i].value);
    fclose(f); int ok = rename(tmp, getenv("HS_FAKE_CLICK")) == 0; close(l); return ok;
}
int pad_write(uint64_t id, int on) {
    if ((int)arc4random_uniform(100) < setting("HS_FAKE_FLAKY")) return 0; if (!setting("HS_FAKE_LATE")) return carry_out(id, on);
    pid_t c = fork(); if (c == 0) { setsid(); for (int f = 0; f < 256 && !setting("HS_FAKE_HOLD"); f++) close(f); usleep(arc4random_uniform(1000 * setting("HS_FAKE_LATE") + 1)); _exit(carry_out(id, on)); }
    int s = 0; return c > 0 && waitpid(c, &s, 0) == c && WIFEXITED(s) && WEXITSTATUS(s) == 1;
}
