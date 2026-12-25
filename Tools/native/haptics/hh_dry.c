// Stands between the test and the pad: the real framework composes its waveforms, but nothing reaches the hardware. Each request is written to file descriptor 3 as hex.
#include <IOKit/IOKitLib.h>
#include <dlfcn.h>
#include <mach/mach_time.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#define FAKE 0x4242
static kern_return_t my_open(io_service_t s, task_port_t t, uint32_t type, io_connect_t *c) { *c = FAKE; return KERN_SUCCESS; }
static kern_return_t my_close(io_connect_t c) { return c == FAKE ? KERN_SUCCESS : IOServiceClose(c); }
static kern_return_t my_scalar(mach_port_t c, uint32_t sel, const uint64_t *in, uint32_t n, uint64_t *out, uint32_t *no) { if (c != FAKE) return IOConnectCallScalarMethod(c, sel, in, n, out, no); dprintf(3, "scalar %u %llu\n", sel, n ? in[0] : 0); return KERN_SUCCESS; }
static kern_return_t my_struct(mach_port_t c, uint32_t sel, const void *in, size_t n, void *out, size_t *no) {
    if (c != FAKE) return IOConnectCallStructMethod(c, sel, in, n, out, no);
    static int calls; const char *f = getenv("HH_FAIL_AT"); if (f && (++calls == atoi(f) || atoi(f) == 0)) { dprintf(3, "fail\n"); return kIOReturnNotOpen; }
    const unsigned char *b = in; unsigned len = *(const unsigned *)(b + 0x204); mach_timebase_info_data_t tb; mach_timebase_info(&tb); char line[256]; int k = 0;
    for (unsigned i = 0; i < len + 1 && i < 64; i++) k += snprintf(line + k, sizeof line - (size_t)k, "%02x", b[i]);
    dprintf(3, "struct %u %.6f %s\n", sel, (double)mach_absolute_time() * tb.numer / tb.denom * 1e-9, line); return KERN_SUCCESS;
}
// HH_OLD=1: a system that knows only the built-in clicks. HH_FAIL_AT=n: the nth request fails, 0: all of them.
static void *my_dlsym(void *h, const char *name) { return getenv("HH_OLD") && !strncmp(name, "MTActuationC", 12) ? NULL : dlsym(h, name); }
#define SWAP(a, b) __attribute__((used, section("__DATA,__interpose"))) static struct { const void *n, *o; } s_##b = { (const void *)a, (const void *)b };
SWAP(my_open, IOServiceOpen) SWAP(my_close, IOServiceClose) SWAP(my_scalar, IOConnectCallScalarMethod) SWAP(my_struct, IOConnectCallStructMethod) SWAP(my_dlsym, dlsym)
