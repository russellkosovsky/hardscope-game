#include "pad_click.h"
#include <fcntl.h>
#include <os/lock.h>
#include <stdio.h>
#include <stdlib.h>
#include <time.h>
#include <unistd.h>
static uint64_t gKnown[16]; static int gKnowns; static os_unfair_lock gLock = OS_UNFAIR_LOCK_INIT;
static int known(uint64_t id, int add) {
    os_unfair_lock_lock(&gLock); int yes = 0; for (int i = 0; i < 16; i++) yes |= gKnown[i] == id; if (!yes && add) gKnown[gKnowns++ % 16] = id;
    os_unfair_lock_unlock(&gLock); return yes;
}
void pads_know(uint64_t id) { known(id, 1); }
int pads_look(PadClick p[PADS]) {
    int n = pads_read(p); for (int i = 0; i < n; i++) if (p[i].value >= PAD_OFF) known(p[i].id, 1); else if (p[i].value == PAD_NO_SWITCH && known(p[i].id, 0)) p[i].value = PAD_NO_ANSWER;
    return n;
}
int pads_state(void) {
    for (int t = 0;; t++) {
        PadClick p[PADS]; int n = pads_look(p), off = 0, dumb = n < 0, without = 0; for (int i = 0; i < n; i++) { off |= p[i].value == PAD_OFF; dumb |= p[i].value == PAD_NO_ANSWER; without |= p[i].value == PAD_NO_SWITCH; }
        if (off) return PAD_OFF; if (n > 0 && !dumb) return without ? PAD_NO_SWITCH : PAD_ON;
        if (t == 9) return dumb ? PAD_NO_ANSWER : PAD_NONE; usleep(10000);
    }
}
int pads_restore(int always) {
    int s = PAD_NO_ANSWER; for (int t = 0; t < 3 && !pads_fine(s); t++) {
        PadClick p[PADS]; int n = pads_look(p); for (int i = 0; i < n; i++) if (p[i].value == PAD_OFF || (always && p[i].value == PAD_ON)) pad_write(p[i].id, 1);
        s = pads_state();
    }
    return s;
}
int pads_there(const uint64_t *ids, int n) {
    PadClick p[PADS]; int k = 0; for (int t = 0; t < 10 && (k = pads_look(p)) <= 0; t++) usleep(10000);
    for (int i = 0; i < n; i++) { int there = 0; for (int j = 0; j < k; j++) there |= p[j].id == ids[i]; if (!there) return 0; }
    return k > 0;
}
int note_write(const char *path, const uint64_t *ids, int n) {
    int f = open(path, O_WRONLY | O_CREAT | O_TRUNC, 0600); if (f < 0) return 0;
    char s[512]; int l = snprintf(s, sizeof s, "The trackpad's own click is off for HARDSCOPE. The next start of the game turns it back on.\n"); for (int i = 0; i < n; i++) l += snprintf(s + l, sizeof s - l, "pad %llx\n", (unsigned long long)ids[i]);
    int ok = write(f, s, l) == l && fsync(f) == 0; close(f); return ok;
}
int note_read(const char *path, uint64_t ids[PADS]) {
    FILE *f = fopen(path, "r"); if (!f) return -1; char line[200]; int n = 0; unsigned long long id; while (n < PADS && fgets(line, sizeof line, f)) if (sscanf(line, "pad %llx", &id) == 1) pads_know(ids[n++] = id);
    fclose(f); return n;
}
double click_now(void) { return clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1e9; }
void click_trace(const char *what) {
    static int f = -2; if (f == -2) { const char *path = getenv("HS_CLICK_TRACE"); f = path ? open(path, O_WRONLY | O_CREAT | O_APPEND | O_CLOEXEC, 0600) : -1; }
    if (f < 0) return; char s[200]; int l = snprintf(s, sizeof s, "%.4f %d %s\n", click_now(), getpid(), what); if (write(f, s, l) != l) return;
}
