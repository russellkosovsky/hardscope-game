#import <Cocoa/Cocoa.h>
#include "click_guard.h"
#include "pad_click.h"
#include <dlfcn.h>
#include <spawn.h>
#include <stdatomic.h>
#include <sys/file.h>
#include <sys/socket.h>
#include <sys/wait.h>
#define LIVES 3 // helpers that may die under us before we stop asking for silence
extern char **environ;
static bool gOn, gSpoke, gEver, gTold; // the present helper has spoken; any helper ever has; the present one was asked for silence
static bool gOpen;                     // silence was asked for, and no answer to a later "give it back" has come
static bool gUneasy;                   // a helper died or is stuck with the click perhaps off, or an old note was there: no silence until a helper has answered B
static int gSock = -1, gState = CG_NONE, gDeaths, gPending; static pid_t gHelper; static char gFolder[900], gLast; static double gSent, gAsked, gNext, gLost; static NSMutableArray *gSeen; // gPending: messages without an answer, gAsked: how long the oldest has waited
static dispatch_queue_t gLooks; static _Atomic int gBorn = -1, gLooking, gFound = PAD_ON; static _Atomic pid_t gBornPid, gDied;

// The game's own hand: at every start, and whenever no helper answers. It can only turn the click on. last: no helper is there or coming, so the note is ours to remove.
static void look(bool last, bool always) {
    atomic_fetch_add(&gLooking, 1); dispatch_async(gLooks, ^{
        click_trace("game: turns it on itself"); int s = pads_restore(always); click_trace(pads_fine(s) ? "game: reads on" : "game: does not read on yet"); gFound = s;
        if (pads_fine(s) && last) {
            char path[1100]; snprintf(path, sizeof path, "%s/" CLICK_LOCK, gFolder); int l = open(path, O_RDWR | O_CREAT | O_CLOEXEC, 0600); snprintf(path, sizeof path, "%s/" CLICK_NOTE, gFolder);
            if (l >= 0 && flock(l, LOCK_EX | LOCK_NB) == 0 && unlink(path) == 0) click_trace("game: note gone"); if (l >= 0) close(l);
        }
        atomic_fetch_sub(&gLooking, 1);
    });
}

static int launch(void) { // returns our end of the socket, -1 if it could not be started
    Dl_info me; char path[1100], folder[1000]; if (!dladdr((void *)launch, &me)) return -1; snprintf(path, sizeof path, "%s", me.dli_fname); snprintf(folder, sizeof folder, "HS_CLICK_FOLDER=%s", gFolder);
    for (int up = 0; up < 2; up++) { char *s = strrchr(path, '/'); if (!s) return -1; *s = 0; } strlcat(path, "/Helpers/hs_clickhelper", sizeof path); // from Contents/MacOS/HSClickGuard
    int p[2], n = 0; if (socketpair(AF_UNIX, SOCK_STREAM, 0, p)) return -1;
    fcntl(p[0], F_SETFD, FD_CLOEXEC); fcntl(p[1], F_SETFD, FD_CLOEXEC); fcntl(p[0], F_SETFL, O_NONBLOCK); int on = 1; setsockopt(p[0], SOL_SOCKET, SO_NOSIGPIPE, &on, sizeof on);
    posix_spawn_file_actions_t f; posix_spawn_file_actions_init(&f); posix_spawn_file_actions_adddup2(&f, p[1], 0); posix_spawn_file_actions_addopen(&f, 1, "/dev/null", O_WRONLY, 0); posix_spawn_file_actions_addopen(&f, 2, "/dev/null", O_WRONLY, 0);
    sigset_t none, every; sigemptyset(&none); sigfillset(&every); posix_spawnattr_t a; posix_spawnattr_init(&a); posix_spawnattr_setsigmask(&a, &none); posix_spawnattr_setsigdefault(&a, &every); // it must hear signals whatever this thread blocks
    posix_spawnattr_setflags(&a, POSIX_SPAWN_SETSID | POSIX_SPAWN_CLOEXEC_DEFAULT | POSIX_SPAWN_SETSIGMASK | POSIX_SPAWN_SETSIGDEF); // its own session: what kills the game's group does not reach it
    while (environ[n]) n++; char **env = calloc(n + 2, sizeof *env); memcpy(env, environ, n * sizeof *env); env[n] = folder; pid_t pid = 0;
    char *args[] = { "hs_clickhelper", "--guard", NULL }; // nothing with the game's name in it: "pkill -f HARDSCOPE" must not kill both at once
    int r = posix_spawn(&pid, path, &f, &a, args, env); free(env); posix_spawn_file_actions_destroy(&f); posix_spawnattr_destroy(&a); close(p[1]); if (r) { close(p[0]); return -1; }
    gBornPid = pid; dispatch_async(dispatch_get_global_queue(QOS_CLASS_UTILITY, 0), ^{ while (waitpid(pid, NULL, 0) < 0 && errno == EINTR) {} gDied = pid; }); return p[0]; // a second way to learn of its death, should another program hold its end of the socket open
}
static void start_helper(void) { // macOS may inspect a new program for seconds before it runs: never on the game's thread
    click_trace("game: starts a helper"); gState = CG_STARTING; gLast = 'R'; gPending = 1; gAsked = 0; gSpoke = gTold = false; // the first thing it does is an R
    dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{ int s = launch(); gBorn = s < 0 ? -2 : s; });
}
static void lost(void) {
    click_trace("game: the helper is gone"); close(gSock); gSock = -1; bool again = gOn && gSpoke && ++gDeaths < LIVES;
    gUneasy |= gTold; gOpen = gSpoke = gTold = false; gState = CG_NONE; gAsked = gNext = 0; gLost = click_now();
    if (again) start_helper(); // one that never said a word was not allowed to run: trying again would only repeat the same warning
}
static void hear(void) {
    char b[64]; while (gSock >= 0) {
        ssize_t n = recv(gSock, b, sizeof b, 0); if (n < 0 && errno == EINTR) continue; if (n < 0 && errno == EAGAIN) { if (gDied == gHelper) lost(); return; } if (n <= 0) { lost(); return; }
        if (!gSpoke) click_trace("game: the helper speaks"); gSpoke = gEver = true;
        for (ssize_t i = 0; i < n; i++) {
            char c = b[i]; if (c != '+' && gPending) gPending--; gAsked = gPending ? click_now() : 0;
            gState = c == '1' ? CG_SILENT : c == '0' || c == '+' ? CG_NORMAL : c == 'u' ? CG_NONE : CG_REFUSED;
            if (gPending == 0 && gLast != 'S' && (c == '0' || c == 'u' || c == '+')) { gOpen = false; if (gLast == 'B') gUneasy = false; } // the answer to the last message, so nothing asked before is still under way
        }
    }
}
static void tell(char c) {
    double pause = c == 'S' ? 0.25 : c == 'B' ? CLICK_LOOK : gState == CG_NONE ? 5 : 1e9; if (gSock < 0 || !gSpoke || (c == gLast && click_now() - gSent < pause)) return; // a pad may be plugged in later: then R is answered differently
    if (c == 'S' && (gUneasy || gLooking || gState == CG_NONE)) return; // never while our own hand is at the switch
    if (send(gSock, &c, 1, 0) != 1) return; gLast = c; gSent = click_now(); if (gPending++ == 0) gAsked = gSent; if (c == 'S') gOpen = gTold = true;
}

int cg_start(const char *folder) {
    if (gOn) return 1; strlcpy(gFolder, folder, sizeof gFolder); gOn = true; gDeaths = 0; if (!gLooks) gLooks = dispatch_queue_create("hardscope.clickguard", NULL);
    char note[1100]; snprintf(note, sizeof note, "%s/" CLICK_NOTE, gFolder); uint64_t ids[PADS]; gUneasy = note_read(note, ids) >= 0; gLost = click_now(); look(false, false); // note or no note: a click that is off goes on at every start
    gSeen = [NSMutableArray new]; for (NSNotificationName n in @[NSApplicationDidResignActiveNotification, NSApplicationWillTerminateNotification, NSApplicationDidHideNotification]) [gSeen addObject:[NSNotificationCenter.defaultCenter addObserverForName:n object:nil queue:nil usingBlock:^(NSNotification *x) { tell('R'); }]];
    start_helper(); return 1;
}
int cg_want(int silent) {
    if (!gOn) return CG_NONE; int s = atomic_exchange(&gBorn, -1); if (s >= 0) { gSock = s; gHelper = gBornPid; } else if (s == -2) { click_trace("game: the helper cannot be started"); gState = CG_NONE; }
    hear(); double t = click_now(); if (atomic_exchange(&gFound, PAD_ON) == PAD_OFF) gUneasy = true;
    bool stuck = gSpoke && gAsked && t - gAsked > (gLast == 'S' ? 3 : 1); if (stuck && gLast == 'S') { click_trace("game: the helper no longer answers"); gUneasy = true; } // while the click is silent nobody may be on guard
    if (((gUneasy && !gSpoke) || stuck) && t > gNext && !gLooking) { gNext = t + CLICK_LOOK; if (stuck) gState = CG_REFUSED; look(gState == CG_NONE && t - gLost > CLICK_LOOK, false); }
#ifndef CG_TEST
    silent = silent && NSApp.isActive;
#endif
    if (gUneasy) tell('B'); else tell(silent ? 'S' : 'R'); return gState;
}
void cg_give_back(void) { if (!gOn) return; gUneasy = true; look(false, true); tell('B'); }
void cg_stop(void) {
    if (!gOn) return; gOn = false; for (id o in gSeen) [NSNotificationCenter.defaultCenter removeObserver:o]; gSeen = nil;
    tell(gUneasy ? 'B' : 'R'); for (int t = 0; t < 30 && gSock >= 0 && gSpoke && (gOpen || gUneasy); t++) { usleep(10000); hear(); } // normally it was given back long ago and there is nothing to wait for
    if (gOpen || gUneasy) { // no answer: turn it on from here, and leave somebody behind who does not stop trying
        click_trace("game: ends without an answer, turns it on itself"); pads_restore(0); int s = gEver ? launch() : -1; if (s >= 0) { send(s, "B", 1, 0); close(s); }
    }
    if (gSock >= 0) close(gSock); gSock = -1; gState = CG_NONE; // the helper hears the end and does its own check
}
