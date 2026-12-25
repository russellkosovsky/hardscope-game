#include "pad_click.h"
#include <IOKit/IOKitLib.h>
#include <IOKit/hidsystem/IOHIDEventSystemClient.h>
#include <IOKit/hidsystem/IOHIDServiceClient.h>
#include <dlfcn.h>
#include <stdbool.h>
#define KEY CFSTR("SystemActuations")

// The kind of client Apple's own MTActuatorGet/SetSystemActuationsEnabled uses: it can ask and set, and receives no events.
static IOHIDEventSystemClientRef client(void) {
    static IOHIDEventSystemClientRef (*make)(CFAllocatorRef, int, CFDictionaryRef); if (!make) make = dlsym(RTLD_DEFAULT, "IOHIDEventSystemClientCreateWithType");
    return make ? make(kCFAllocatorDefault, 2, NULL) : NULL;
}
static int motors(uint64_t ids[PADS]) {
    io_iterator_t it; int n = 0; if (IOServiceGetMatchingServices(MACH_PORT_NULL, IOServiceMatching("AppleMultitouchDevice"), &it) != KERN_SUCCESS) return -1;
    for (io_object_t s; (s = IOIteratorNext(it)); IOObjectRelease(s)) {
        CFTypeRef can = IORegistryEntryCreateCFProperty(s, CFSTR("ActuationSupported"), NULL, 0); uint64_t id = 0;
        if (can == kCFBooleanTrue && n < PADS && IORegistryEntryGetRegistryEntryID(s, &id) == KERN_SUCCESS) ids[n++] = id;
        if (can) CFRelease(can);
    }
    IOObjectRelease(it); return n;
}
static IOHIDServiceClientRef service(CFArrayRef all, uint64_t id) {
    for (CFIndex i = 0; all && i < CFArrayGetCount(all); i++) {
        IOHIDServiceClientRef s = (IOHIDServiceClientRef)CFArrayGetValueAtIndex(all, i); CFTypeRef r = IOHIDServiceClientGetRegistryID(s); int64_t v = 0;
        if (r && CFGetTypeID(r) == CFNumberGetTypeID() && CFNumberGetValue(r, kCFNumberSInt64Type, &v) && (uint64_t)v == id) return s;
    }
    return NULL;
}
int pads_read(PadClick out[PADS]) {
    uint64_t ids[PADS]; int n = motors(ids); if (n <= 0) return n;
    IOHIDEventSystemClientRef c = client(); if (!c) return -1; CFArrayRef all = IOHIDEventSystemClientCopyServices(c);
    for (int i = 0; i < n; i++) {
        IOHIDServiceClientRef s = service(all, ids[i]); CFTypeRef v = s ? IOHIDServiceClientCopyProperty(s, KEY) : NULL;
        out[i] = (PadClick){ ids[i], !s ? PAD_NO_ANSWER : v == kCFBooleanTrue ? PAD_ON : v == kCFBooleanFalse ? PAD_OFF : PAD_NO_SWITCH }; if (v) CFRelease(v);
    }
    if (all) CFRelease(all); CFRelease(c); return n;
}
int pad_write(uint64_t id, int on) {
    IOHIDEventSystemClientRef c = client(); if (!c) return 0; CFArrayRef all = IOHIDEventSystemClientCopyServices(c); IOHIDServiceClientRef s = service(all, id);
    bool ok = s && IOHIDServiceClientSetProperty(s, KEY, on ? kCFBooleanTrue : kCFBooleanFalse);
    if (all) CFRelease(all); CFRelease(c); return ok;
}
