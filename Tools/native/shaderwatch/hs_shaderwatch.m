// Writes down what makes the game stutter. For measuring runs only (Tools/coldstart.py puts it into a copy of the game with DYLD_INSERT_LIBRARIES); the game never ships it.
// - every GPU program Metal makes: when, how long, on which thread, for which picture formats
// - every picture: when the render thread began it and when the GPU had finished it (hs_picture, a plugin event)
// - what the main thread and the render thread are doing while a frame takes too long: their stacks, every 3 ms (hs_frame, called by the main thread at the start of each frame)
// One line each in the file named by HS_SHADERWATCH: start in ms, length in ms, thread, kind, details. The clock is CLOCK_UPTIME_RAW.
#import <Metal/Metal.h>
#import <objc/runtime.h>
#include <pthread.h>
#include <time.h>
#include <stdio.h>
#include <stdlib.h>
#include <dlfcn.h>
#include <mach/mach.h>
#define API __attribute__((visibility("default")))
#define N 4096
#define SLOW 18.0

static FILE *out; static pthread_mutex_t m = PTHREAD_MUTEX_INITIALIZER; static pthread_t first;
static double ms(void) { return clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1e6; }
static void note(double from, const char *kind, NSString *what) {
    double to = ms(); char name[64] = ""; pthread_getname_np(pthread_self(), name, sizeof name); if (pthread_equal(pthread_self(), first)) snprintf(name, sizeof name, "main");
    pthread_mutex_lock(&m); fprintf(out, "%.3f\t%.3f\t%s\t%s\t%s\n", from, to - from, name[0] ? name : "?", kind, what.UTF8String ?: ""); fflush(out); pthread_mutex_unlock(&m);
}
static NSString *formats(MTLRenderPipelineDescriptor *d) {
    NSMutableString *s = [NSMutableString string]; for (int i = 0; i < 8; i++) { MTLRenderPipelineColorAttachmentDescriptor *c = d.colorAttachments[i]; if (c.pixelFormat != MTLPixelFormatInvalid) [s appendFormat:@"%lu%s%s ", (unsigned long)c.pixelFormat, c.blendingEnabled ? "b" : "", c.writeMask == 15 ? "" : c.writeMask == 0 ? "-" : "w"]; }
    unsigned long h = 0; for (int i = 0; i < 31; i++) { MTLVertexAttributeDescriptor *a = d.vertexDescriptor.attributes[i]; h = h * 31 + a.format * 1009 + a.offset * 17 + a.bufferIndex; } for (int i = 0; i < 31; i++) { MTLVertexBufferLayoutDescriptor *l = d.vertexDescriptor.layouts[i]; h = h * 31 + l.stride * 7 + l.stepFunction * 3 + l.stepRate; }
    return [NSString stringWithFormat:@"%@|%@|%@|color %@|depth %lu|stencil %lu|x%lu|topology %lu|vertices %lx", d.label, d.vertexFunction.label ?: d.vertexFunction.name, d.fragmentFunction.label ?: d.fragmentFunction.name, s, (unsigned long)d.depthAttachmentPixelFormat, (unsigned long)d.stencilAttachmentPixelFormat, (unsigned long)d.rasterSampleCount, (unsigned long)d.inputPrimitiveTopology, h & 0xffffffff];
}
#define SWAP(cls, sel, imp, old) do { Method f = class_getInstanceMethod(cls, sel); if (f) { *(void **)&old = (void *)method_getImplementation(f); class_replaceMethod(cls, sel, (IMP)imp, method_getTypeEncoding(f)); } else fprintf(out, "0\t0\t-\tmissing\t%s\n", sel_getName(sel)); } while (0)

// With HS_SHADERTEXT=folder every text the engine hands to Metal is kept, numbered in the order it came, with its macros in the first line: Tools/warmup.py packs them for the game, which has them compiled side by side before the engine asks (ShaderTexts.cs).
static void keep(NSString *t, MTLCompileOptions *o) {
    const char *dir = getenv("HS_SHADERTEXT"); static int n; if (!dir) return; int k = __sync_add_and_fetch(&n, 1); NSMutableArray *set = [NSMutableArray array]; for (NSString *m in [o.preprocessorMacros.allKeys sortedArrayUsingSelector:@selector(compare:)]) [set addObject:[NSString stringWithFormat:@"%@=%@", m, o.preprocessorMacros[m]]];
    if (o.languageVersion != [MTLCompileOptions new].languageVersion || !o.preserveInvariance) fprintf(out, "0\t0\t-\tmissing\tother options than ShaderTexts.cs uses: %s\n", [o.description stringByReplacingOccurrencesOfString:@"\n" withString:@" "].UTF8String);
    [[NSString stringWithFormat:@"%@\n%@", [set componentsJoinedByString:@";"], t] writeToFile:[NSString stringWithFormat:@"%s/%05d.metal", dir, k] atomically:NO encoding:NSUTF8StringEncoding error:nil];
}
static id (*libSource)(id, SEL, NSString *, id, NSError **); static id libSource_(id s, SEL c, NSString *t, id o, NSError **e) { keep(t, o); double a = ms(); id r = libSource(s, c, t, o, e); note(a, "library from text", [NSString stringWithFormat:@"%lu", (unsigned long)t.length]); return r; }
static void (*libSourceA)(id, SEL, NSString *, id, void (^)(id, NSError *)); static void libSourceA_(id s, SEL c, NSString *t, id o, void (^done)(id, NSError *)) { double a = ms(); libSourceA(s, c, t, o, ^(id l, NSError *e) { note(a, "library from text, async", [NSString stringWithFormat:@"%lu", (unsigned long)t.length]); done(l, e); }); }
static id (*libData)(id, SEL, dispatch_data_t, NSError **); static id libData_(id s, SEL c, dispatch_data_t d, NSError **e) { double a = ms(); id r = libData(s, c, d, e); note(a, "library from data", [NSString stringWithFormat:@"%lu", dispatch_data_get_size(d)]); return r; }
static id (*rend)(id, SEL, MTLRenderPipelineDescriptor *, NSError **); static id rend_(id s, SEL c, MTLRenderPipelineDescriptor *d, NSError **e) { double a = ms(); id r = rend(s, c, d, e); note(a, "render", formats(d)); return r; }
static id (*rendO)(id, SEL, MTLRenderPipelineDescriptor *, NSUInteger, id *, NSError **); static id rendO_(id s, SEL c, MTLRenderPipelineDescriptor *d, NSUInteger o, id *f, NSError **e) { double a = ms(); id r = rendO(s, c, d, o, f, e); note(a, "render", formats(d)); return r; }
static void (*rendA)(id, SEL, MTLRenderPipelineDescriptor *, void (^)(id, NSError *)); static void rendA_(id s, SEL c, MTLRenderPipelineDescriptor *d, void (^done)(id, NSError *)) { double a = ms(); NSString *w = formats(d); rendA(s, c, d, ^(id p, NSError *e) { note(a, "render, async", w); done(p, e); }); }
static void (*rendOA)(id, SEL, MTLRenderPipelineDescriptor *, NSUInteger, void (^)(id, id, NSError *)); static void rendOA_(id s, SEL c, MTLRenderPipelineDescriptor *d, NSUInteger o, void (^done)(id, id, NSError *)) { double a = ms(); NSString *w = formats(d); rendOA(s, c, d, o, ^(id p, id f, NSError *e) { note(a, "render, async", w); done(p, f, e); }); }
static id (*comp)(id, SEL, id, NSError **); static id comp_(id s, SEL c, id<MTLFunction> f, NSError **e) { double a = ms(); id r = comp(s, c, f, e); note(a, "compute", f.label ?: f.name); return r; }
static id (*compO)(id, SEL, id, NSUInteger, id *, NSError **); static id compO_(id s, SEL c, id<MTLFunction> f, NSUInteger o, id *x, NSError **e) { double a = ms(); id r = compO(s, c, f, o, x, e); note(a, "compute", f.label ?: f.name); return r; }
static id (*compD)(id, SEL, MTLComputePipelineDescriptor *, NSUInteger, id *, NSError **); static id compD_(id s, SEL c, MTLComputePipelineDescriptor *d, NSUInteger o, id *x, NSError **e) { double a = ms(); id r = compD(s, c, d, o, x, e); note(a, "compute", d.label ?: d.computeFunction.name); return r; }

// ---- pictures
typedef struct { double begin, done; int id, open, closed; } Picture;
static Picture ring[N]; static int now = 0; static pthread_mutex_t pm = PTHREAD_MUTEX_INITIALIZER; static void (*commit)(id, SEL); static mach_port_t renderThread;
static void finish(Picture *p) { if (p->closed && p->open == 0 && p->id > 0) { pthread_mutex_lock(&m); fprintf(out, "%.3f\t%.3f\trender\tpicture\t%d\n", p->begin, p->done - p->begin, p->id); pthread_mutex_unlock(&m); p->id = 0; } }
static void commit_(id<MTLCommandBuffer> b, SEL c) {
    pthread_mutex_lock(&pm); int n = now; ring[n % N].open++; pthread_mutex_unlock(&pm);
    [b addCompletedHandler:^(id<MTLCommandBuffer> d) { double t = ms(); pthread_mutex_lock(&pm); Picture *p = &ring[n % N]; if (t > p->done) p->done = t; p->open--; finish(p); pthread_mutex_unlock(&pm); }]; commit(b, c);
}
static void picture(int n) { if (!renderThread) renderThread = mach_thread_self(); pthread_mutex_lock(&pm); Picture *p = &ring[now % N]; p->closed = 1; finish(p); now = n; ring[n % N] = (Picture){ .begin = ms(), .id = n }; pthread_mutex_unlock(&pm); }
API void *hs_picture(void) { return picture; }

// ---- stacks of slow frames
#define DEEP 48
typedef struct { double t; int thread, n; uintptr_t pc[DEEP]; } Stack;
static Stack stacks[20000]; static volatile int stackCount; static volatile double frameStart; static mach_port_t mainThread; static int told;
static int readable(uintptr_t a, uintptr_t *v, int words) { vm_size_t got = 0; return vm_read_overwrite(mach_task_self(), a, words * 8, (vm_address_t)v, &got) == KERN_SUCCESS && got == words * 8; }
static void look(mach_port_t th, int which) {
    if (!th || stackCount >= 20000) return; Stack *s = &stacks[stackCount]; s->t = ms(); s->thread = which; s->n = 0; arm_thread_state64_t st; mach_msg_type_number_t c = ARM_THREAD_STATE64_COUNT;
    if (thread_suspend(th) != KERN_SUCCESS) return;
    if (thread_get_state(th, ARM_THREAD_STATE64, (thread_state_t)&st, &c) == KERN_SUCCESS) {
        s->pc[s->n++] = arm_thread_state64_get_pc(st); s->pc[s->n++] = arm_thread_state64_get_lr(st) & 0x7fffffffffff; uintptr_t fp = arm_thread_state64_get_fp(st), v[2];
        while (s->n < DEEP && fp && !(fp & 7) && readable(fp, v, 2)) { s->pc[s->n++] = v[1] & 0x7fffffffffff; if (v[0] <= fp) break; fp = v[0]; }
    }
    thread_resume(th); stackCount++;
}
static void *watch(void *x) { pthread_setname_np("hs_watch"); pthread_set_qos_class_self_np(QOS_CLASS_USER_INTERACTIVE, 0); while (1) { usleep(3000); double f = frameStart; if (f > 0 && ms() - f > SLOW) { look(mainThread, 0); look(renderThread, 1); } } return 0; }
/// The main thread says that frame n begins. 0 = stop watching. Names of C# methods can only be asked for on a thread that runs C#, so it does that here, before the clock starts.
API void hs_frame(int n, const char *what) {
    static char *(*pmip)(void *); if (!mainThread) { mainThread = mach_thread_self(); pmip = dlsym(RTLD_DEFAULT, "mono_pmip"); if (!pmip) { void *l = dlopen("@executable_path/../Frameworks/libmonobdwgc-2.0.dylib", RTLD_NOLOAD); if (l) pmip = dlsym(l, "mono_pmip"); } pthread_t t; pthread_create(&t, 0, watch, 0); }
    double t = ms(); frameStart = 0;
    for (; told < stackCount; told++) {
        Stack *s = &stacks[told]; pthread_mutex_lock(&m); fprintf(out, "%.3f\t0\t%s\tstack\t", s->t, s->thread ? "render" : "main");
        for (int i = 0; i < s->n; i++) { Dl_info d; char *c = 0; if (dladdr((void *)s->pc[i], &d) && d.dli_fname) { const char *f = strrchr(d.dli_fname, '/'); fprintf(out, "%s+0x%lx(%s);", f ? f + 1 : d.dli_fname, s->pc[i] - (uintptr_t)d.dli_fbase, d.dli_sname ?: ""); } else if (pmip && (c = pmip((void *)s->pc[i]))) { char *e = strchr(c, '{'); fprintf(out, "C#%.*s;", (int)(e ? e - c : 90), c); } else fprintf(out, "?;"); }
        fprintf(out, "\n"); pthread_mutex_unlock(&m);
    }
    pthread_mutex_lock(&m); fprintf(out, "%.3f\t0\tmain\tframe\t%d %s\n", t, n, what ?: ""); if (n % 100 == 0) fflush(out); pthread_mutex_unlock(&m); if (n) frameStart = ms();
}

__attribute__((constructor)) static void start(void) {
    const char *path = getenv("HS_SHADERWATCH"); if (!path || !(out = fopen(path, "w"))) return; first = pthread_self(); unsetenv("DYLD_INSERT_LIBRARIES");
    @autoreleasepool {
        Class k = object_getClass(MTLCreateSystemDefaultDevice()); fprintf(out, "%.3f\t0\tmain\tstart\t%s\n", ms(), class_getName(k));
        SWAP(k, @selector(newLibraryWithSource:options:error:), libSource_, libSource); SWAP(k, @selector(newLibraryWithSource:options:completionHandler:), libSourceA_, libSourceA); SWAP(k, @selector(newLibraryWithData:error:), libData_, libData);
        SWAP(k, @selector(newRenderPipelineStateWithDescriptor:error:), rend_, rend); SWAP(k, @selector(newRenderPipelineStateWithDescriptor:options:reflection:error:), rendO_, rendO);
        SWAP(k, @selector(newRenderPipelineStateWithDescriptor:completionHandler:), rendA_, rendA); SWAP(k, @selector(newRenderPipelineStateWithDescriptor:options:completionHandler:), rendOA_, rendOA);
        SWAP(k, @selector(newComputePipelineStateWithFunction:error:), comp_, comp); SWAP(k, @selector(newComputePipelineStateWithFunction:options:reflection:error:), compO_, compO); SWAP(k, @selector(newComputePipelineStateWithDescriptor:options:reflection:error:), compD_, compD);
        id<MTLCommandBuffer> b = [[MTLCreateSystemDefaultDevice() newCommandQueue] commandBuffer]; SWAP(object_getClass(b), @selector(commit), commit_, commit); fflush(out);
    }
}
