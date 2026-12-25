// Raw mouse counts for Unity. macOS applies pointer acceleration to NSEvent deltas; GCMouse reports what the sensor sent.
// Movement is summed on a private queue and handed over when the game asks, so it is as fresh as possible and never lost.
#import <Foundation/Foundation.h>
#import <GameController/GameController.h>
#import <os/lock.h>

static os_unfair_lock lock = OS_UNFAIR_LOCK_INIT;
static double sumX, sumY;
static int events;
static dispatch_queue_t queue;
static id connected;

static void attach(GCMouse *mouse) {
    mouse.handlerQueue = queue;
    mouse.mouseInput.mouseMovedHandler = ^(GCMouseInput *input, float dx, float dy) {
        os_unfair_lock_lock(&lock); sumX += dx; sumY += dy; events++; os_unfair_lock_unlock(&lock);
    };
}

__attribute__((visibility("default"))) int HsMouse_Start(void) {
    if (queue) return 1;
    queue = dispatch_queue_create("hardscope.mouse", dispatch_queue_attr_make_with_qos_class(DISPATCH_QUEUE_SERIAL, QOS_CLASS_USER_INTERACTIVE, 0));
    connected = [NSNotificationCenter.defaultCenter addObserverForName:GCMouseDidConnectNotification object:nil queue:nil usingBlock:^(NSNotification *note) { attach(note.object); }];
    for (GCMouse *mouse in GCMouse.mice) attach(mouse);
    return 1;
}

// Counts since the last call, y up. Returns the number of events, 0 when nothing moved.
__attribute__((visibility("default"))) int HsMouse_Take(float *x, float *y) {
    os_unfair_lock_lock(&lock);
    *x = (float)sumX; *y = (float)sumY; int n = events; sumX = sumY = 0; events = 0;
    os_unfair_lock_unlock(&lock);
    return n;
}
