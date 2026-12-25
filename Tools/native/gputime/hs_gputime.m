// How long the GPU and Unity's render thread work on each picture, from Metal's own clocks. For measuring runs only: Tools/perf.sh builds it, GpuClock.cs loads it, the game never ships it.
// Every command buffer this process commits is timed and counted to the picture that was begun last on the render thread. Overlap between two pictures counts once, for the earlier one.
#import <Metal/Metal.h>
#import <objc/runtime.h>
#include <pthread.h>
#include <time.h>
#define N 8192
#define API __attribute__((visibility("default")))
typedef struct { double gpu, cpu; int id, open, buffers, closed; } Picture;
static Picture ring[N]; static int now; static double cpu0, gpuEnd; static pthread_mutex_t m = PTHREAD_MUTEX_INITIALIZER; static pthread_cond_t c = PTHREAD_COND_INITIALIZER; static void (*commit)(id, SEL);

static void timedCommit(id<MTLCommandBuffer> b, SEL s) {
    pthread_mutex_lock(&m); int n = now; ring[n % N].open++; ring[n % N].buffers++; pthread_mutex_unlock(&m);
    [b addCompletedHandler:^(id<MTLCommandBuffer> d) {
        pthread_mutex_lock(&m); double from = d.GPUStartTime > gpuEnd ? d.GPUStartTime : gpuEnd, to = d.GPUEndTime; Picture *p = &ring[n % N];
        if (to > from) { p->gpu += (to - from) * 1000; gpuEnd = to; }
        p->open--; pthread_cond_broadcast(&c); pthread_mutex_unlock(&m);
    }];
    commit(b, s);
}

/// Runs on the render thread, through GL.IssuePluginEvent: from here on it is picture n.
static void begin(int n) {
    double t = clock_gettime_nsec_np(CLOCK_THREAD_CPUTIME_ID) / 1e6; pthread_mutex_lock(&m);
    ring[now % N].cpu = t - cpu0; ring[now % N].closed = 1; cpu0 = t; now = n; ring[n % N] = (Picture){ .id = n }; pthread_cond_broadcast(&c); pthread_mutex_unlock(&m);
}

API void *hs_gpu_start(void) {
    if (!commit) { id<MTLCommandBuffer> b = [[MTLCreateSystemDefaultDevice() newCommandQueue] commandBuffer]; Method f = class_getInstanceMethod([b class], @selector(commit)); if (!f) return 0; commit = (void (*)(id, SEL))method_setImplementation(f, (IMP)timedCommit); }
    return begin;
}
/// Waits until picture n is finished. 0 = not within ms.
API int hs_gpu_wait(int n, int ms) {
    struct timespec t; clock_gettime(CLOCK_REALTIME, &t); long ns = t.tv_nsec + ms % 1000 * 1000000L; t.tv_sec += ms / 1000 + ns / 1000000000L; t.tv_nsec = ns % 1000000000L;
    pthread_mutex_lock(&m); Picture *p = &ring[n % N]; int ok = 1;
    while (p->id <= n && !(p->id == n && p->closed && !p->open) && ok) ok = !pthread_cond_timedwait(&c, &m, &t);
    pthread_mutex_unlock(&m); return ok;
}
/// GPU ms, render thread ms, number of command buffers.
API void hs_gpu_read(int n, float *v) { pthread_mutex_lock(&m); Picture *p = &ring[n % N]; int ok = p->id == n; v[0] = ok ? p->gpu : -1; v[1] = ok ? p->cpu : -1; v[2] = ok ? p->buffers : 0; pthread_mutex_unlock(&m); }
/// 0 = cool, 1 = fair, 2 = serious, 3 = critical: from 2 on the Mac slows itself down.
API int hs_thermal(void) { return (int)[NSProcessInfo processInfo].thermalState; }
