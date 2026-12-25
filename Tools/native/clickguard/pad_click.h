// The one switch HARDSCOPE uses to quiet the Mac's own click: the "SystemActuations" property on a trackpad's HID service.
// It is a single yes/no inside the system's trackpad plugin, asked each time the plugin is about to play a click. Button events, pressure and touches do not pass through it.
//
// The rule for everything in this folder: a time limit may only bring the click back earlier. It never ends an attempt to bring it back.
#pragma once
#include <stdint.h>
#define PADS 4
#define CLICK_NOTE "trackpad-click-is-off.txt" // on disk before the click goes silent, removed once its return was read back
#define CLICK_LOCK "clickguard.lock"           // held by the helper in charge, with its process id inside
#define CLICK_LOOK 2.0                         // seconds between looks while something a dead helper sent may still arrive
enum { PAD_ON = 1, PAD_OFF = 0, PAD_NO_SWITCH = -1, PAD_NO_ANSWER = -2, PAD_NONE = -3 }; // no switch: the pad is there, its system plugin does not know the property
typedef struct { uint64_t id; int value; } PadClick;
int pads_read(PadClick out[PADS]);   // every pad with a click motor; how many, -1 if the system cannot be asked. A failed answer looks like "no switch", so the rest of the code asks through pads_look
int pad_write(uint64_t id, int on);  // returns once the system has carried it out: 1 accepted. Read it back to be sure

// pads.c, on top of the two above
int pads_look(PadClick out[PADS]);   // pads_read, but "no switch" from a pad that is known to have one counts as no answer
void pads_know(uint64_t id);         // this pad has the switch. Every pad that ever said on or off is remembered by itself; this is for those in a note
int pads_state(void);                // PAD_OFF if any is off, else NO_ANSWER or NONE (after asking again for 0.1 s), else NO_SWITCH, and ON only if every pad is on
int pads_restore(int always);        // turns on every pad that is off (always: every pad), and returns pads_state()
int pads_there(const uint64_t *ids, int n);                   // 1 if every one of them is present now
int note_write(const char *path, const uint64_t *ids, int n); // 1 once it is on disk
int note_read(const char *path, uint64_t ids[PADS]);          // how many pads it names, -1 if there is no note; pads_know for each
static inline int pads_fine(int state) { return state == PAD_ON || state == PAD_NO_SWITCH; } // every pad has answered and none is off
double click_now(void);              // seconds; stands still while the Mac sleeps
void click_trace(const char *what);  // one line with the time into the file named by HS_CLICK_TRACE, if set: how a test or a failure is explained afterwards
