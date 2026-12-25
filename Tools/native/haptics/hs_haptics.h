// The pad's motor for HARDSCOPE. C# composes pulses; this library decides which are played, when, and plays them on its own thread.
#pragma once
#include <stdbool.h>
#include <stdint.h>
#define HH_EXPORT __attribute__((visibility("default")))
#define HH_SHAPES 24
#define HH_TONES 5

// One waveform. base is a share of this pad's own full click, tone amplitudes are shares of the strongest tone Apple plays on this pad, so that every Mac feels alike.
typedef struct { float amplitude, delayMs, durationMs, kHz; int32_t type; } HHTone;           // type 1 sine, 2 square, 3 sawtooth
typedef struct { float base, baseMs; int32_t tones, preset; HHTone tone[HH_TONES]; } HHShape; // preset: the nearest built-in click (1-6), for systems that take no waveforms

// at: seconds from the moment of submitting. rank: the higher one is felt when two collide. A pulse with HH_WAIT that collides comes a little later instead of being lost.
typedef struct { double at; float strength; int16_t shape; uint8_t lane, rank, flags, pad[7]; } HHPulse;
enum { HH_WAIT = 1 };
_Static_assert(sizeof(HHPulse) == 24, "pulse layout");

typedef struct { int32_t mode, motors, open, lastResult; int64_t submitted, played, dropped, failed, reopened; float refBase, refTone, load; int32_t revision; double meanCall, worstCall, worstLate, lastCall; } HHInfo;
enum { HH_SILENT = 0, HH_FEEDBACK = 1, HH_PRESETS = 2, HH_WAVES = 3 };

// ---- the scheduler, free of hardware and clocks: the tests and the pictures drive it by hand
typedef struct HHCore HHCore;
HH_EXPORT HHCore *hh_core_new(void);
HH_EXPORT void hh_core_free(HHCore *);
HH_EXPORT void hh_core_length(HHCore *, int shape, float seconds);
HH_EXPORT int hh_core_submit(HHCore *, const HHPulse *, int n, double now, uint32_t replace); // replace: lanes whose waiting pulses of the same or lower rank make room
HH_EXPORT void hh_core_clear(HHCore *, uint32_t lanes);
HH_EXPORT double hh_core_when(HHCore *);                        // time of the next waiting pulse, or 1e300
HH_EXPORT int hh_core_next(HHCore *, double now, HHPulse *out); // 1 when one is to be played now; out->at is then its due time
HH_EXPORT double hh_core_end(HHCore *);                         // when the motor stops moving
HH_EXPORT float hh_core_load(HHCore *, double now);
HH_EXPORT int64_t hh_core_dropped(HHCore *);
float hh_core_len(HHCore *, int shape);

// ---- the motor
HH_EXPORT int hh_start(void);                                // returns the mode
HH_EXPORT void hh_stop(void);
HH_EXPORT double hh_now(void);
HH_EXPORT void hh_define(int index, const HHShape *);
HH_EXPORT void hh_beat(int wanted);                          // every frame; the motor falls silent when it stops coming
HH_EXPORT int hh_submit(const HHPulse *, int n, uint32_t replace);
HH_EXPORT void hh_clear(uint32_t lanes);
HH_EXPORT void hh_target(uint64_t deviceId);                 // the pad under the hand, 0 = the built-in one
HH_EXPORT double hh_since(void);                             // seconds since the motor came to rest, 0 while it moves
HH_EXPORT int hh_moving(double time, double settle);         // was it moving, or within settle seconds after it, at this hh_now time
HH_EXPORT int hh_history(HHPulse *out, int max);             // what was really played since the last call; at = hh_now time
HH_EXPORT void hh_info(HHInfo *);
