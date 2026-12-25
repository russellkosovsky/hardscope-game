// What sim.c and draw.c share: threads, noise, and the file of one moment.
#include <math.h>
#include <pthread.h>
#include <stdatomic.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <zlib.h>
static int NX, NY, NZ, THREADS = 6; static float CELL; // metres
#define AT(i, j, k) ((size_t)(i) + (size_t)NX * ((size_t)(j) + (size_t)NY * (size_t)(k)))
typedef struct { int n; atomic_int next; void (^f)(int); } Job;
static void *worker(void *p) { Job *j = p; int i; while ((i = atomic_fetch_add(&j->next, 1)) < j->n) j->f(i); return 0; }
static void par(int n, void (^f)(int)) { Job j = { n, 0, f }; pthread_t t[16]; for (int i = 1; i < THREADS; i++) pthread_create(t + i, 0, worker, &j); worker(&j); for (int i = 1; i < THREADS; i++) pthread_join(t[i], 0); }
static float clampf(float x, float a, float b) { return x < a ? a : x > b ? b : x; }
static float step01(float x) { x = clampf(x, 0, 1); return x * x * (3 - 2 * x); }
static float dice(int x, int y, int z, int s) { unsigned h = (unsigned)x * 374761393u + (unsigned)y * 668265263u + (unsigned)z * 2246822519u + (unsigned)s * 3266489917u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffffff) / 16777216.f; }
static float noise(float x, float y, float z, int s) {
    int i = (int)floorf(x), j = (int)floorf(y), k = (int)floorf(z); float a = step01(x - i), b = step01(y - j), c = step01(z - k), r = 0;
    for (int d = 0; d < 8; d++) r += dice(i + (d & 1), j + (d >> 1 & 1), k + (d >> 2), s) * (d & 1 ? a : 1 - a) * (d & 2 ? b : 1 - b) * (d & 4 ? c : 1 - c); return r * 2 - 1;
}
static float fbm(float x, float y, float z, int s, int n) { float r = 0, a = 0.5f; for (int o = 0; o < n; o++, a *= 0.55f) { r += a * noise(x, y, z, s + o); x *= 2.03f; y *= 2.03f; z *= 2.03f; } return r; }
static float billow(float x, float y, float z, int s, int n) { float r = 0, a = 0.5f; for (int o = 0; o < n; o++, a *= 0.55f) { r += a * (1 - 2 * fabsf(noise(x, y, z, s + o))); x *= 2.03f; y *= 2.03f; z *= 2.03f; } return r; }
// One moment: heat, smoke and dust as bytes, and the wind in metres a second at a quarter of the resolution.
typedef struct { int nx, ny, nz; float cell, time; } Head;
static void put(FILE *f, const void *p, size_t n) { uLongf z = compressBound(n); Bytef *b = malloc(z); compress2(b, &z, p, n, 1); unsigned long long s = z; fwrite(&s, 8, 1, f); fwrite(b, 1, z, f); free(b); }
static void get(FILE *f, void *p, size_t n) { unsigned long long s; if (fread(&s, 8, 1, f) != 1) exit(3); Bytef *b = malloc(s); if (fread(b, 1, s, f) != s) exit(3); uLongf m = n; if (uncompress(p, &m, b, s) != Z_OK) exit(4); free(b); }
