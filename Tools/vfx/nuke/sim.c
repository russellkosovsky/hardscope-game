// Hot gas, its smoke and the dust of the ground: incompressible air on a staggered grid, MacCormack advection, pressure solved exactly (cosine transform across, one line of equations upwards).
// Only the half towards the viewer is computed (z >= 0); the other is its mirror image, and nobody sees it behind this one.
//   clang -O3 -ffast-math -mcpu=apple-m1 -framework Accelerate -lz sim.c -o sim;  nice -n 10 ./sim cloud|wall <cells across> <out dir> <seconds between pictures> <seconds in all>
#include <Accelerate/Accelerate.h>
#include "grid.h"
static size_t N; static float *U, *V, *W, *U2, *V2, *W2, *T, *C, *D, *A, *B; // velocities in cells a step
typedef struct { float v, lo, hi; } Near;
static inline Near look(const float *restrict f, float x, float y, float z) {
    x = clampf(x, 0, NX - 1.001f); y = clampf(y, 0, NY - 1.001f); z = clampf(z, 0, NZ - 1.001f); int i = (int)x, j = (int)y, k = (int)z; float a = x - i, b = y - j, c = z - k;
    const float *p = f + AT(i, j, k); const size_t Y = NX, Z = (size_t)NX * NY; float q[8] = { p[0], p[1], p[Y], p[Y + 1], p[Z], p[Z + 1], p[Z + Y], p[Z + Y + 1] }; Near n;
    float l = fminf(fminf(fminf(q[0], q[1]), fminf(q[2], q[3])), fminf(fminf(q[4], q[5]), fminf(q[6], q[7]))), h = fmaxf(fmaxf(fmaxf(q[0], q[1]), fmaxf(q[2], q[3])), fmaxf(fmaxf(q[4], q[5]), fmaxf(q[6], q[7])));
    float e = q[0] + (q[1] - q[0]) * a, g = q[2] + (q[3] - q[2]) * a, m = q[4] + (q[5] - q[4]) * a, o = q[6] + (q[7] - q[6]) * a; e += (g - e) * b; m += (o - m) * b; n.v = e + (m - e) * c; n.lo = l; n.hi = h; return n;
}
#define u_(i, j, k) U[AT(i, j, k)]
#define v_(i, j, k) V[AT(i, j, k)]
#define w_(i, j, k) W[AT(i, j, k)]
// The wind at a point of the grid: way 0 = middle of a cell, 1, 2, 3 = its left, lower, back face.
static inline void wind(int way, int i, int j, int k, float *a, float *b, float *c) {
    int I = i < NX - 1 ? i + 1 : i, J = j < NY - 1 ? j + 1 : j, K = k < NZ - 1 ? k + 1 : k, h = i ? i - 1 : 0, g = j ? j - 1 : 0, f = k ? k - 1 : 0; float edgeU = i < NX - 1, edgeW = k < NZ - 1;
    if (way == 0) { *a = .5f * (u_(i, j, k) + u_(I, j, k) * edgeU); *b = .5f * (v_(i, j, k) + v_(i, J, k)); *c = .5f * (w_(i, j, k) + w_(i, j, K) * edgeW); }
    else if (way == 1) { *a = u_(i, j, k); *b = .25f * (v_(i, j, k) + v_(h, j, k) + v_(i, J, k) + v_(h, J, k)); *c = .25f * (w_(i, j, k) + w_(h, j, k) + w_(i, j, K) + w_(h, j, K)); }
    else if (way == 2) { *b = v_(i, j, k); *a = .25f * (u_(i, j, k) + u_(i, g, k) + u_(I, j, k) + u_(I, g, k)); *c = .25f * (w_(i, j, k) + w_(i, g, k) + w_(i, j, K) + w_(i, g, K)); }
    else { *c = w_(i, j, k); *a = .25f * (u_(i, j, k) + u_(i, j, f) + u_(I, j, k) + u_(I, j, f)); *b = .25f * (v_(i, j, k) + v_(i, j, f) + v_(i, J, k) + v_(i, J, f)); }
}
static void carry(float *to, const float *from, int way) {
    par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) { float a, b, c; wind(way, i, j, k, &a, &b, &c); size_t n = AT(i, j, k); A[n] = a * a + b * b + c * c < 1e-8f ? from[n] : look(from, i - a, j - b, k - c).v; } });
    par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) {
        float a, b, c; wind(way, i, j, k, &a, &b, &c); size_t n = AT(i, j, k); if (a * a + b * b + c * c < 1e-8f) { to[n] = from[n]; continue; }
        Near q = look(from, i - a, j - b, k - c); to[n] = clampf(A[n] + .5f * (from[n] - look(A, i + a, j + b, k + c).v), q.lo, q.hi); } });
}
static vDSP_DFT_Setup X2, X3, Z2, Z3;
static void project(void) {
    float *P = A; const float sx = 2.f / NX, sz = 2.f / NZ;
    par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) P[AT(i, j, k)] = (i < NX - 1 ? u_(i + 1, j, k) : 0) - u_(i, j, k) + (j < NY - 1 ? v_(i, j + 1, k) : v_(i, j, k)) - v_(i, j, k) + (k < NZ - 1 ? w_(i, j, k + 1) : 0) - w_(i, j, k); });
    void (^across)(int, int) = ^(int j, int back) {
        float *s = malloc(sizeof(float) * NX * NZ), *t = malloc(sizeof(float) * NX * NZ), *o = malloc(sizeof(float) * (NX > NZ ? NX : NZ));
        for (int k = 0; k < NZ; k++) { vDSP_DCT_Execute(back ? X3 : X2, P + AT(0, j, k), s + (size_t)k * NX); } vDSP_mtrans(s, 1, t, 1, NX, NZ);
        for (int i = 0; i < NX; i++) { vDSP_DCT_Execute(back ? Z3 : Z2, t + (size_t)i * NZ, o); memcpy(t + (size_t)i * NZ, o, sizeof(float) * NZ); } vDSP_mtrans(t, 1, s, 1, NZ, NX);
        const float q = back ? sx * sz : 1; for (int k = 0; k < NZ; k++) for (int i = 0; i < NX; i++) P[AT(i, j, k)] = s[(size_t)k * NX + i] * q; free(s); free(t); free(o); };
    par(NY, ^(int j) { across(j, 0); });
    par(NZ, ^(int k) { // ground: no flow through; top: open
        float *g = malloc(sizeof(float) * NX * NY), lz = 2 - 2 * cosf(M_PI * k / NZ);
        for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) { float mid = -(2 + lz + 2 - 2 * cosf(M_PI * i / NX)) + (j == 0 ? 1 : 0), m = j ? 1 / (mid - g[(size_t)(j - 1) * NX + i]) : 1 / mid; g[(size_t)j * NX + i] = m; P[AT(i, j, k)] = (P[AT(i, j, k)] - (j ? P[AT(i, j - 1, k)] : 0)) * m; }
        for (int j = NY - 2; j >= 0; j--) for (int i = 0; i < NX; i++) P[AT(i, j, k)] -= g[(size_t)j * NX + i] * P[AT(i, j + 1, k)]; free(g); });
    par(NY, ^(int j) { across(j, 1); });
    par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) { size_t n = AT(i, j, k); if (i) U[n] -= P[n] - P[n - 1]; else U[n] = 0; if (j) V[n] -= P[n] - P[n - NX]; else V[n] = 0; if (k) W[n] -= P[n] - P[n - (size_t)NX * NY]; else W[n] = 0; } });
}
static void save(const char *dir, int number, float time, float perStep) {
    char name[600]; snprintf(name, 600, "%s/%03d.vol", dir, number); FILE *f = fopen(name, "wb"); Head h = { NX, NY, NZ, CELL, time }; fwrite(&h, sizeof h, 1, f); unsigned char *b = malloc(N);
    for (int q = 0; q < 3; q++) { const float *s = q == 0 ? T : q == 1 ? C : D; par(NZ, ^(int k) { for (size_t n = AT(0, 0, k); n < AT(0, 0, k + 1); n++) b[n] = (unsigned char)(clampf(s[n], 0, 1.25f) * 204 + .5f); }); put(f, b, N); }
    int x = NX / 4, y = NY / 4, z = NZ / 4; float *w = malloc(sizeof(float) * 3 * x * y * z); par(z, ^(int k) { for (int j = 0; j < y; j++) for (int i = 0; i < x; i++) { float *o = w + 3 * (i + (size_t)x * (j + (size_t)y * k)), a, c, d; wind(0, i * 4 + 2, j * 4 + 2, k * 4 + 2, &a, &c, &d); o[0] = a * perStep; o[1] = c * perStep; o[2] = d * perStep; } });
    put(f, w, sizeof(float) * 3 * x * y * z); free(w); free(b); fclose(f);
}
int main(int argc, char **argv) {
    int wall = !strcmp(argv[1], "wall"); NX = atoi(argv[2]); float every = atof(argv[4]), all = atof(argv[5]); if (getenv("THREADS")) THREADS = atoi(getenv("THREADS"));
    if (wall) { NY = NX * 5 / 16; NZ = NX / 2; CELL = 160.f / NX; } else { NY = NX * 7 / 8; NZ = NX / 2; CELL = 960.f / NX; } N = (size_t)NX * NY * NZ;
    float **all_[] = { &U, &V, &W, &U2, &V2, &W2, &T, &C, &D, &A, &B }; for (int i = 0; i < 11; i++) *all_[i] = calloc(N, sizeof(float));
    X2 = vDSP_DCT_CreateSetup(0, NX, vDSP_DCT_II); X3 = vDSP_DCT_CreateSetup(0, NX, vDSP_DCT_III); Z2 = vDSP_DCT_CreateSetup(0, NZ, vDSP_DCT_II); Z3 = vDSP_DCT_CreateSetup(0, NZ, vDSP_DCT_III); if (!X2 || !Z2) return 2;
    const float fast = wall ? 22 : 120, dt = 1.9f * CELL / fast, toCells = dt / CELL; const int steps = (int)(all / dt); printf("%d x %d x %d, %.2f m a cell, %d steps of %.4f s\n", NX, NY, NZ, CELL, steps, dt); fflush(stdout);
    const float R = 124, yc = 186;
    par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) {
        size_t n = AT(i, j, k); float x = (i + .5f - NX * .5f) * CELL, y = (j + .5f) * CELL, z = (k + .5f) * CELL, r = sqrtf(x * x + z * z) + 1e-3f;
        if (wall) { // the front of a blast on the ground: a heap of dust that boils up and rolls towards the viewer
            float lump = 13 * billow(x / 21, y / 21, z / 21, 11, 2) + 6 * billow(x / 8.5f, y / 8.5f, z / 8.5f, 21, 4), top = 19 + 9 * fbm(x / 34, 5, 2, 31, 3), u = y / top, face = 30 - 13 * u * u + lump * 1.15f; D[n] = step01((face - z) / 1.8f + .5f) * step01((top + 7 * lump / 13 - y) / 1.8f + .5f) * (.85f + .3f * noise(x / 5, y / 5, z / 5, 41)); T[n] = .5f * D[n];
            float in = step01((face + 6 - z) / 8); W[n] = toCells * in * (15 - 9 * u + 7 * noise(x / 9, y / 9, z / 9, 51) + 5 * noise(x / 4, y / 4, z / 4, 52)); V[n] = toCells * in * (6 + 8 * noise(x / 9, y / 9, z / 9, 61) + 5 * noise(x / 4, y / 4, z / 4, 62)); U[n] = toCells * in * (7 * noise(x / 9, y / 9, z / 9, 71) + 5 * noise(x / 4, y / 4, z / 4, 72)); continue; }
        float d = sqrtf(r * r + (y - yc) * (y - yc) * 1.12f), rim = R * (1 + .07f * fbm(x / 95, y / 95, z / 95, 1, 2) + .15f * billow(x / 30, y / 30, z / 30, 7, 4)); C[n] = step01((rim - d) / 9 + .5f); T[n] = C[n] * (1 - .25f * fabsf(noise(x / 30, y / 30, z / 30, 3)));
        float stem = step01((66 + 30 * fbm(x / 26, y / 40, z / 26, 9, 4) + 40 * expf(-y / 28) - r) / 14 + .5f) * step01((yc - 30 - y) / 40), edge = 250 + 90 * fbm(x / 70, 1, z / 70, 13, 3), deep = 9 + 22 * fbm(x / 45, 1, z / 45, 14, 3) + 24 * billow(x / 24, y / 24, z / 24, 17, 4) + 34 * expf(-(r - edge + 45) * (r - edge + 45) / (42 * 42));
        float carpet = step01((deep - y) / 7 + .5f) * step01((edge - r) / 30); D[n] = clampf(carpet * .95f + stem * .95f, 0, 1.1f); T[n] = fmaxf(T[n], .20f * carpet * step01((r - 110) / 60)); // the light has heated the ground: its dust boils up
        float rise = 88 * expf(-d * d / (R * R * .75f)) + 62 * stem, push = 85 * expf(-y / 26) * step01((r - 90) / 90) * step01((330 - r) / 90), q = 14 * noise(x / 30, y / 30, z / 30, 5) + 9 * noise(x / 13, y / 13, z / 13, 6), g = 14 * noise(x / 30, y / 30, z / 30, 15) + 9 * noise(x / 13, y / 13, z / 13, 16), m = 14 * noise(x / 30, y / 30, z / 30, 25) + 9 * noise(x / 13, y / 13, z / 13, 26);
        U[n] = toCells * (push * x / r + q); W[n] = toCells * (push * z / r + g); V[n] = toCells * (rise + m); } });
    project(); int shot = 0; float next = 0;
    for (int s = 0; s <= steps; s++) {
        float t = s * dt; if (t >= next - 1e-4f) { save(argv[3], shot++, t, 1 / toCells); next += every; } if (s % 20 == 0) { double m = 0; for (size_t n = 0; n < N; n += 7) m += T[n] + D[n]; printf("step %d of %d, %.2f s, matter %.0f\n", s, steps, t, m); fflush(stdout); }
        float *q; carry(U2, U, 1); carry(V2, V, 2); carry(W2, W, 3); carry(B, T, 0); q = T; T = B; B = q; carry(B, C, 0); q = C; C = B; B = q; carry(B, D, 0); q = D; D = B; B = q; q = U; U = U2; U2 = q; q = V; V = V2; V2 = q; q = W; W = W2; W2 = q;
        const float /* above 400 m the air is lighter than the cloud, which stops and spreads */ lift = (wall ? 14.f : 36.f) * dt * toCells, heavy = (wall ? 0 : 5.f) * dt * toCells;
        par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) {
            size_t n = AT(i, j, k), m = j ? n - NX : n; float thin = wall ? 0 : clampf(((j + .5f) * CELL - 400) / 260, 0, 1); V[n] += lift * .5f * (T[n] + T[m]) - lift * .62f * thin * fminf(1, C[n] + D[n]) - heavy * .5f * (D[n] + D[m]) - (wall ? 0 : lift * .05f * (C[n] + C[m]));
            float skin = 1 - clampf(C[n], 0, 1), h = T[n]; T[n] = fmaxf(0, h - dt * (.048f * h * h * h + 2.1f * skin * skin * h));
            if (!wall && j < 3) { float x = (i + .5f - NX * .5f) * CELL, z = (k + .5f) * CELL, w = sqrtf(U[n] * U[n] + W[n] * W[n]) / toCells; if (x * x + z * z < 260 * 260) D[n] = fminf(1.1f, D[n] + dt * .10f * fmaxf(0, w - 6)); }
            if (j > NY - 12) { V[n] *= .9f; } } });
        project();
    }
    printf("done, %d pictures\n", shot); return 0;
}
