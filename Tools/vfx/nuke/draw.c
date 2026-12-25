// Draws one moment of sim.c the way it looks from the player's eye: true perspective from far away, light from four sides, heat, fire light on smoke, how the picture moves.
//   clang -O3 -ffast-math -mcpu=apple-m1 -lz draw.c -o draw;  ./draw in.vol out.raw cloud|wall <width> <height> <left> <right> <bottom> <top (metres)>
// out.raw: 11 planes of floats, top row first: right, left, above, front (for the wall, which has no holes: which way its surface looks, across and up, 0.5 = straight at us; above), heat, glow, dust, alpha, and motion across, motion up (metres a second), depth of what is seen (metres towards the viewer).
#include "grid.h"
static size_t N; static unsigned char *T, *C, *D, *L[4], *G; static float *S, *E, *Wind;
static const float Far = 1400, Eye = 2;
static float fine(const unsigned char *f, float x, float y, int k) { int i = (int)x, j = (int)y; float a = x - i, b = y - j; const unsigned char *p = f + AT(i, j, k); return (p[0] + (p[1] - p[0]) * a) * (1 - b) + (p[NX] + (p[NX + 1] - p[NX]) * a) * b; }
static float real(const float *f, float x, float y, int k) { int i = (int)x, j = (int)y; float a = x - i, b = y - j; const float *p = f + AT(i, j, k); return (p[0] + (p[1] - p[0]) * a) * (1 - b) + (p[NX] + (p[NX + 1] - p[NX]) * a) * b; }
// Light that has come through so much matter: a straight part and one that was scattered many times.
static float through(float t) { return .66f * expf(-1.0f * t) + .34f * expf(-.16f * t); }
static void blur(float *f, int r, int nx, int ny, int nz) { // box, three axes, mirrored in the middle plane by clamping
    const size_t X = nx, XY = (size_t)nx * ny; float w = 1.f / (2 * r + 1);
    par(nz, ^(int k) { float *t = malloc(sizeof(float) * (nx + ny)); for (int j = 0; j < ny; j++) { float *p = f + XY * k + X * j, s = 0; for (int i = -r; i <= r; i++) s += p[i < 0 ? 0 : i >= nx ? nx - 1 : i]; for (int i = 0; i < nx; i++) { t[i] = s * w; int a = i + r + 1, b = i - r; s += p[a >= nx ? nx - 1 : a] - p[b < 0 ? 0 : b]; } memcpy(p, t, sizeof(float) * nx); }
        for (int i = 0; i < nx; i++) { float *p = f + XY * k + i, s = 0; for (int j = -r; j <= r; j++) s += p[X * (j < 0 ? 0 : j >= ny ? ny - 1 : j)]; for (int j = 0; j < ny; j++) { t[j] = s * w; int a = j + r + 1, b = j - r; s += p[X * (a >= ny ? ny - 1 : a)] - p[X * (b < 0 ? 0 : b)]; } for (int j = 0; j < ny; j++) p[X * j] = t[j]; } free(t); });
    par(ny, ^(int j) { float *t = malloc(sizeof(float) * nz); for (int i = 0; i < nx; i++) { float *p = f + X * j + i, s = 0; for (int k = -r; k <= r; k++) s += p[XY * (k < 0 ? -k - 1 < nz ? -k - 1 : nz - 1 : k >= nz ? nz - 1 : k)]; for (int k = 0; k < nz; k++) { t[k] = s * w; int a = k + r + 1, b = k - r; s += p[XY * (a >= nz ? nz - 1 : a)] - p[XY * (b < 0 ? -b - 1 : b)]; } for (int k = 0; k < nz; k++) p[XY * k] = t[k]; } free(t); });
}
int main(int argc, char **argv) {
    if (getenv("THREADS")) THREADS = atoi(getenv("THREADS")); FILE *f = fopen(argv[1], "rb"); Head h; if (!f || fread(&h, sizeof h, 1, f) != 1) return 2; NX = h.nx; NY = h.ny; NZ = h.nz; CELL = h.cell; N = (size_t)NX * NY * NZ;
    int wall = !strcmp(argv[3], "wall"), w = atoi(argv[4]), hgt = atoi(argv[5]); float x0 = atof(argv[6]), x1 = atof(argv[7]), y0 = atof(argv[8]), y1 = atof(argv[9]); const float far = wall ? 1e6f : Far, eye = wall ? 0 : Eye;
    T = malloc(N); C = malloc(N); D = malloc(N); get(f, T, N); get(f, C, N); get(f, D, N); int qx = NX / 4, qy = NY / 4, qz = NZ / 4; Wind = malloc(sizeof(float) * 3 * qx * qy * qz); get(f, Wind, sizeof(float) * 3 * qx * qy * qz); fclose(f);
    // How thick: a cloud has an edge, the grid smears it; so the first tenth counts for nothing and the rest rises quickly. Optical depth a metre.
    S = malloc(N * sizeof(float)); E = malloc(N * sizeof(float)); const float smoke = .16f, dust = wall ? .8f : .085f;
    par(NZ, ^(int k) { for (size_t n = AT(0, 0, k); n < AT(0, 0, k + 1); n++) { float c = C[n] / 204.f, d = D[n] / 204.f, t = T[n] / 204.f; float a = step01((c - .055f) / .42f), b = wall ? step01((d - .01f) / 1.05f) : step01((d - .06f) / .55f); S[n] = (smoke * a + dust * b) * CELL; E[n] = a * powf(t, 4); } });
    for (int q = 0; q < 4; q++) L[q] = malloc(N);
    // light from the right, the left, above: sums along the rows and columns; from the front: from the viewer's side to the middle
    par(NZ, ^(int k) { for (int j = 0; j < NY; j++) { float s = 0; for (int i = NX - 1; i >= 0; i--) { size_t n = AT(i, j, k); s += S[n] * .5f; L[0][n] = 255 * through(s) + .5f; s += S[n] * .5f; } s = 0; for (int i = 0; i < NX; i++) { size_t n = AT(i, j, k); s += S[n] * .5f; L[1][n] = 255 * through(s) + .5f; s += S[n] * .5f; } }
        for (int i = 0; i < NX; i++) { float s = 0; for (int j = NY - 1; j >= 0; j--) { size_t n = AT(i, j, k); s += S[n] * .5f; L[2][n] = 255 * through(s) + .5f; s += S[n] * .5f; } } });
    par(NY, ^(int j) { for (int i = 0; i < NX; i++) { float s = 0; for (int k = NZ - 1; k >= 0; k--) { size_t n = AT(i, j, k); s += S[n] * .5f; L[3][n] = 255 * through(s) + .5f; s += S[n] * .5f; } } });
    // openness: how little stands around a point, near and further off (dark creases); fire light: heat spread through the smoke
    float *a = malloc(N * sizeof(float)), *b = malloc(N * sizeof(float)); memcpy(a, S, N * sizeof(float)); int near = NX / 170 + 1; blur(a, near, NX, NY, NZ); memcpy(b, a, N * sizeof(float)); blur(b, near * 4, NX, NY, NZ);
    const float full = smoke * CELL; par(NZ, ^(int k) { for (size_t n = AT(0, 0, k); n < AT(0, 0, k + 1); n++) { float o = 1 - .55f * clampf(a[n] / full - .25f, 0, 1) - .45f * clampf(b[n] / full - .15f, 0, 1); const float ripe = wall ? 0 : step01((h.time - 1.2f) / 3.6f); E[n] *= 1 - .78f * ripe * step01((o - .10f) / .42f); /* what stands out has cooled, the creases still glow */ L[2][n] = clampf(.62f * L[2][n] + .38f * 255 * clampf(o * 1.6f, 0, 1), 0, 255); } });
    if (wall) par(NZ, ^(int k) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) { size_t n = AT(i, j, k); float x = a[AT(i ? i - 1 : 0, j, k)] - a[AT(i < NX - 1 ? i + 1 : i, j, k)], y = a[AT(i, j ? j - 1 : 0, k)] - a[AT(i, j < NY - 1 ? j + 1 : j, k)], z = a[AT(i, j, k ? k - 1 : 0)] - a[AT(i, j, k < NZ - 1 ? k + 1 : k)], l = 127.5f / (sqrtf(x * x + y * y + z * z) + 1e-5f); L[0][n] = 127.5f + x * l; L[1][n] = 127.5f + y * l; } });
    memcpy(a, E, N * sizeof(float)); blur(a, near * 3, NX, NY, NZ); memcpy(b, a, N * sizeof(float)); blur(b, near * 8, NX, NY, NZ); blur(b, near * 8, NX, NY, NZ); G = malloc(N); par(NZ, ^(int k) { for (size_t n = AT(0, 0, k); n < AT(0, 0, k + 1); n++) G[n] = 255 * clampf(.55f * a[n] + 1.1f * b[n], 0, 1) + .5f; }); free(a); free(b);
    const int SS = 2; float *out = calloc((size_t)w * hgt * 11, sizeof(float));
    par(hgt, ^(int row) { for (int col = 0; col < w; col++) { double o[11] = { 0 }; for (int s = 0; s < SS * SS; s++) {
        float X = x0 + (x1 - x0) * (col + (s % SS + .5f) / SS) / w, Y = y1 - (y1 - y0) * (row + (s / SS + .5f) / SS) / hgt, see = 1, r[11] = { 0 }; float longer = wall ? 1 : sqrtf(1 + (X * X + (Y - eye) * (Y - eye)) / (far * far));
        for (int q = NZ - 1; q >= (wall ? 0 : -NZ); q--) {
            int k = q < 0 ? -q - 1 : q; float z = (q + .5f) * CELL, m = (far - z) / far, x = X * m / CELL + NX * .5f - .5f, y = (eye + (Y - eye) * m) / CELL - .5f; if (y < -.5f || x < 0 || x > NX - 2 || y > NY - 2) continue; if (y < 0) y = 0;
            float t = real(S, x, y, k); if (t < 1e-4f) continue; float cover = 1 - expf(-t * longer), g = see * cover; for (int n = 0; n < 4; n++) r[n] += g * fine(L[q < 0 && n == 3 ? 2 : n], x, y, k) / 255; r[4] += g * real(E, x, y, k); r[5] += g * fine(G, x, y, k) / 255;
            float c = fine(C, x, y, k), d = fine(D, x, y, k); r[6] += g * d / (c + d + 1e-3f); r[7] += g; const float *v = Wind + 3 * ((int)(x / 4) + (size_t)qx * ((int)(y / 4) + (size_t)qy * (k / 4))); r[8] += g * v[0]; r[9] += g * v[1]; r[10] += g * z; see *= 1 - cover; if (see < .004f) break; }
        for (int n = 0; n < 11; n++) o[n] += r[n] / (SS * SS); }
        for (int n = 0; n < 11; n++) out[(size_t)n * w * hgt + (size_t)row * w + col] = n == 7 ? o[7] : o[n] / fmax(o[7], 1e-3); } });
    f = fopen(argv[2], "wb"); fwrite(out, sizeof(float), (size_t)w * hgt * 11, f); fclose(f); return 0;
}
