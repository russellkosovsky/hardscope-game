// C API of HSTrackpad.bundle. Mirrored by Assets/Game/Trackpad/Native.cs: change both together.
#pragma once
#include <stdint.h>
#define HS_EXPORT __attribute__((visibility("default")))
#define HS_MAX_TOUCHES 10

enum { HS_BACKEND_NONE = 0, HS_BACKEND_MULTITOUCH = 1, HS_BACKEND_NSTOUCH = 2, HS_BACKEND_POINTER = 3 };

typedef struct {
    int32_t id, state;            // state: 3 landing, 4 touching, 5 lifting (only these three are delivered)
    float x, y;                   // millimetres from the lower-left corner of the pad
    float vx, vy;                 // mm/s as the driver sees it, 0 when unknown
    float size, major, minor, angle, pressure, density; // 0 when unknown. major/minor in millimetres
} HSTouch;

typedef struct {
    double time, arrived;         // sensor clock; host clock (hs_now) when we received it
    int32_t count, backend;
    HSTouch t[HS_MAX_TOUCHES];
} HSFrame;

enum { HS_EV_POINTER = 1, HS_EV_SCROLL, HS_EV_PRESSURE, HS_EV_DOWN, HS_EV_UP, HS_EV_MAGNIFY };
enum { HS_FLAG_TOUCH_DEVICE = 1, HS_FLAG_PRECISE = 2, HS_FLAG_INVERTED = 4, HS_FLAG_HAS_RAW = 8 };

typedef struct {
    double time;                  // host clock
    int32_t type, button, stage, phase, momentum, flags;
    float dx, dy;                 // points, y up; what the system made of the movement
    float rawx, rawy;             // counts at 400 per inch before acceleration, y up
    float pressure, magnification;
} HSEvent;

typedef struct {
    int32_t frameworkLoaded, devices, builtInOpen, running, monitor, mouseAttached, structVerified, force, opaque;
    float widthMm, heightMm;
    int64_t framesReceived, framesRejected, framesDropped, eventsReceived;
    double lastFrameArrived;
    uint64_t deviceId;            // the pad last touched
} HSInfo;

HS_EXPORT double hs_now(void);
HS_EXPORT int hs_start(void);                         // events, touch views and every touch backend that opens. Main thread. Returns a bit per backend
HS_EXPORT void hs_stop(void);                         // main thread
HS_EXPORT int hs_frames(int backend, HSFrame *out, int max);
HS_EXPORT int hs_events(HSEvent *out, int max);
HS_EXPORT void hs_info(HSInfo *out);
HS_EXPORT void hs_pressure_mode(int deepClick);       // 0: one stage. 1: two stages (the Squeeze scheme)
HS_EXPORT void hs_block_gestures(int block);          // main thread
HS_EXPORT int hs_verify_layout(void);                 // checks our contact struct against the framework's own accessors
HS_EXPORT int hs_mouse(void);                         // pointing devices attached that are not trackpads
HS_EXPORT int hs_active(void);                        // our app is frontmost
