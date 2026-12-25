// Which pulse is felt. Rules:
//   a stronger rank keeps a clear space around it, so shots stay readable while the ground shakes;
//   equals never overlap, and the parts of one sequence follow each other as closely as it was written;
//   nothing late is played late;
//   the motor's load over the last second is capped: textures fade first, everything stops at the ceiling.
#include "hs_haptics.h"
#include <math.h>
#include <stdlib.h>
#include <string.h>
#define ROOM 128
#define BEFORE 0.004      // clear time in front of a stronger pulse
#define AFTER 0.020       // and behind its end
#define SPACE 0.003       // between equals
#define LATE 0.030
#define SOFT 0.20f        // load at which textures begin to fade
#define HARD 0.45f        // load at which nothing more is played

typedef struct { HHPulse p; double until; uint32_t group; } Slot; // until: a waiting pulse is given up after this. group: the sequence it came with
struct HHCore { Slot q[ROOM]; int n; float len[HH_SHAPES]; double lastEnd; int lastRank; uint32_t group, lastGroup; float load; double loadAt; int64_t dropped; };

HHCore *hh_core_new(void) { HHCore *c = calloc(1, sizeof *c); for (int i = 0; i < HH_SHAPES; i++) c->len[i] = 0.008f; c->lastEnd = c->loadAt = -1e9; return c; }
void hh_core_free(HHCore *c) { free(c); }
void hh_core_length(HHCore *c, int s, float sec) { if (s >= 0 && s < HH_SHAPES) c->len[s] = fminf(fmaxf(sec, 0.004f), 0.022f); }
float hh_core_len(HHCore *c, int s) { return c->len[s]; }
double hh_core_when(HHCore *c) { return c->n ? c->q[0].p.at : 1e300; }
double hh_core_end(HHCore *c) { return c->lastEnd; }
int64_t hh_core_dropped(HHCore *c) { return c->dropped; }
float hh_core_load(HHCore *c, double now) { return c->load * (float)exp(-fmax(0, now - c->loadAt)); }

static void cut(HHCore *c, int i) { memmove(&c->q[i], &c->q[i + 1], sizeof(Slot) * (size_t)(c->n - i - 1)); c->n--; }
static bool put(HHCore *c, Slot s) {
    if (c->n == ROOM) { if (s.p.rank <= c->q[ROOM - 1].p.rank) return false; cut(c, ROOM - 1); c->dropped++; }
    int i = c->n; while (i > 0 && c->q[i - 1].p.at > s.p.at) { c->q[i] = c->q[i - 1]; i--; }
    c->q[i] = s; c->n++; return true;
}
void hh_core_clear(HHCore *c, uint32_t lanes) { for (int i = c->n - 1; i >= 0; i--) if (lanes & 1u << c->q[i].p.lane) cut(c, i); }

// Too close? The gap that counts depends on which one is stronger.
static bool clash(HHCore *c, const Slot *a, const Slot *b) {
    const Slot *f = a->p.at <= b->p.at ? a : b, *s = f == a ? b : a;
    double gap = f->group == s->group ? 0 : f->p.rank == s->p.rank ? SPACE : f->p.rank > s->p.rank ? AFTER : BEFORE; return s->p.at < f->p.at + c->len[f->p.shape] + gap;
}
static double behind(HHCore *c, const HHPulse *first, int rank) { return first->at + c->len[first->shape] + (first->rank > rank ? AFTER : SPACE) + 0.0005; }

static bool fit(HHCore *c, Slot s) {
    for (int pass = 0; pass < 12; pass++) { // whoever has to wait steps behind what is in the way, then looks again
        bool again = false;
        for (int i = 0; i < c->n && !again; i++) {
            Slot q = c->q[i]; if (!clash(c, &q, &s)) continue;
            bool wins = s.p.rank > q.p.rank || s.p.rank == q.p.rank && s.p.strength > q.p.strength && !(s.p.flags & HH_WAIT);
            if (!wins) { if (!(s.p.flags & HH_WAIT)) return false; s.p.at = behind(c, &q.p, s.p.rank); if (s.p.at > s.until) return false; }
            else { cut(c, i); if (q.p.flags & HH_WAIT) q.p.at = behind(c, &s.p, q.p.rank); if (!(q.p.flags & HH_WAIT) || q.p.at > q.until || !put(c, q)) c->dropped++; }
            again = true;
        }
        if (!again) return put(c, s);
    }
    return false;
}

int hh_core_submit(HHCore *c, const HHPulse *in, int n, double now, uint32_t replace) {
    int kept = 0, top = 0; c->group++; for (int i = 0; i < n; i++) if (in[i].rank > top) top = in[i].rank;
    if (replace) for (int i = c->n - 1; i >= 0; i--) if (replace & 1u << c->q[i].p.lane && c->q[i].p.rank <= top) cut(c, i);
    for (int k = 0; k < n; k++) {
        Slot s = { .p = in[k], .group = c->group };
        if (s.p.shape < 0 || s.p.shape >= HH_SHAPES || s.p.lane > 31 || !(s.p.strength > 0.01f) || !(s.p.at >= 0) || s.p.at > 5) { c->dropped++; continue; }
        if (s.p.strength > 1.5f) s.p.strength = 1.5f;
        s.p.at += now; s.until = s.p.at + 0.12; if (fit(c, s)) kept++; else c->dropped++;
    }
    return kept;
}

int hh_core_next(HHCore *c, double now, HHPulse *out) {
    while (c->n && c->q[0].p.at <= now) {
        Slot s = c->q[0]; cut(c, 0); HHPulse *p = &s.p;
        if (now > p->at + LATE) { c->dropped++; continue; }
        double clear = p->rank > c->lastRank ? -1e9 : c->lastEnd + (s.group == c->lastGroup ? 0 : p->rank < c->lastRank ? AFTER : SPACE); // a stronger one cuts in at once
        if (now < clear) { if (p->flags & HH_WAIT && clear <= s.until) { p->at = clear; put(c, s); } else c->dropped++; continue; }
        float load = hh_core_load(c, now), len = c->len[p->shape];
        if (p->rank <= 1 && load > SOFT) p->strength *= fmaxf(0, 1 - (load - SOFT) / (HARD - SOFT) * 1.6f);
        if (load > HARD || p->strength < 0.02f) { c->dropped++; continue; }
        c->load = load + p->strength * len; c->loadAt = now; c->lastEnd = now + len; c->lastRank = p->rank; c->lastGroup = s.group; *out = *p; return 1;
    }
    return 0;
}
