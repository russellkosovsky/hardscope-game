#!/usr/bin/env python3
"""Draws what flies about after a hit: chips of stone, drops, and two bursts of liquid. All of it is our own, worked out here from random numbers.
  <venv>/bin/python -I Tools/vfx/make_bits.py [chips drops burst jet] [--out folder]        one to two minutes for all four
  T_FxDebris        4 x 4 stills: broken stone. A lump with pieces cut off by planes; every face is a little hollow and rough, the edges are worn.
  T_FxDrops         4 x 4 stills: drops that wobble in flight, two to four balls melted into one.
  T_FxSplashBurst   6 x 5 frames: liquid blown apart, seen along its way: a lump, holes, threads, drops.
  T_FxSplashStreak  6 x 5 frames: a jet out of a surface, seen from the side. It begins at the lower edge of the cell.
Channels as in the normal sheets of make_flipbooks.py: R light, G normal x, B normal y, A density. Outside of a shape light is 0 and the normal is flat:
a chip is a few pixels wide on the screen, so what counts there is the mean of its whole cell."""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))

def fbm(size, beta, seed):
    """Tiling fractal noise, mean 0, spread 1."""
    r = np.random.default_rng(seed); f = np.fft.fftfreq(size) * size; k = np.hypot(*np.meshgrid(f, f)); k[0, 0] = 1
    s = np.fft.ifft2(np.fft.fft2(r.standard_normal((size, size))) / k ** beta).real; return ((s - s.mean()) / s.std()).astype(np.float32)
def shrink(a, k): return a.reshape(a.shape[0] // k, k, a.shape[1] // k, k, *a.shape[2:]).mean((1, 3))
def pack(light, nx, ny, cover):
    """Light and normals count as much as they are covered, so the edge fades to black and flat like the space around it."""
    return np.dstack([light * cover, nx * cover * 0.5 + 0.5, ny * cover * 0.5 + 0.5, cover])
def save(out, name, cells, cols):
    a = np.vstack([np.hstack(cells[i:i + cols]) for i in range(0, len(cells), cols)]); Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f'{out}/{name}.png', optimize=True); print(name, a.shape, 'cover %.3f light %.3f' % (a[..., 3].mean(), a[..., 0].mean()), flush=True)

# ---------------------------------------------------------------- stone
def turn(r):
    q = r.standard_normal(4); q /= np.linalg.norm(q); w, x, y, z = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def lump(r, X, Y, shape, rough, n):
    """Front and back of a stone: the space between n planes that touch an egg of this shape."""
    R = turn(r); front = np.full(X.shape, 9., np.float32); back = -front; N = len(X)
    for i in range(n):
        d = r.standard_normal(3); d /= np.linalg.norm(d); d[2] = np.sign(d[2]) * max(abs(d[2]), 0.03); far = np.linalg.norm(R @ d * shape) * r.uniform(0.70, 0.98)
        face = np.roll(rough[i % len(rough)], tuple(r.integers(0, N, 2)), (0, 1)); hollow = r.uniform(0, 0.10) * ((X - r.uniform(-.4, .4)) ** 2 + (Y - r.uniform(-.4, .4)) ** 2)
        z = (far * (1 + 0.030 * face) + hollow - d[0] * X - d[1] * Y) / d[2]
        if d[2] > 0: front = np.minimum(front, z)
        else: back = np.maximum(back, z)
    return front, back
def chips(out):
    N = 512; y, x = np.mgrid[0:N, 0:N].astype(np.float32); X = (x + 0.5) / N * 2 - 1; Y = 1 - (y + 0.5) / N * 2; rough = [fbm(N, b, 10 + i) for i, b in enumerate((1.7, 1.5, 1.9, 1.6))]; grain = fbm(N, 0.9, 5); C = []
    # How much of its cell each one fills: small and large ones, like what a bullet breaks out of a wall.
    for i, want in enumerate((.29, .20, .42, .32, .22, .24, .30, .36, .35, .38, .19, .28, .46, .37, .25, .23)):
        r = np.random.default_rng(100 + i); shape = np.array([1, r.uniform(0.66, 0.95), r.uniform(0.6, 0.9)]); lo, hi = 0.2, 1.3; seed = r.integers(1 << 30)
        for _ in range(9):   # size until it fills that much
            k = (lo + hi) / 2; q = np.random.default_rng(seed); f, b = lump(q, X / k, Y / k, shape, rough, int(q.integers(16, 27))); m = (f > b) & (np.hypot(X, Y) < 0.97); lo, hi = (k, hi) if m.mean() < want else (lo, k)
        z = np.where(m, f, 0) * k; w = nd.gaussian_filter(m.astype(np.float32), 3) + 1e-3; z = np.where(m, nd.gaussian_filter(z, 3) / w * 0.8 + z * 0.2, 0)   # worn edges
        fill = nd.distance_transform_edt(~m, return_distances=False, return_indices=True); z = z[tuple(fill)]; gy, gx = np.gradient(z, 2 / N); n = 1 / np.sqrt(1 + gx * gx + gy * gy)
        deep = np.clip((z - nd.gaussian_filter(z, 26)) * 3.2, -0.35, 0.25); light = np.clip(n ** 0.9 * 0.70 + deep + 0.04 * grain, 0.05, 1)
        ys, xs = np.nonzero(m); s = (int(N / 2 - ys.mean()), int(N / 2 - xs.mean())); s = (int(np.clip(s[0], 8 - ys.min(), N - 9 - ys.max())), int(np.clip(s[1], 8 - xs.min(), N - 9 - xs.max())))
        C.append(shrink(np.roll(pack(light, -gx * n, gy * n, m.astype(np.float32)), s, (0, 1)), 4))
    save(out, 'T_FxDebris', C, 4)

# ---------------------------------------------------------------- drops
def drops(out):
    N = 256; y, x = np.mgrid[0:N, 0:N].astype(np.float32); X = (x + 0.5) / N * 2 - 1; Y = 1 - (y + 0.5) / N * 2; Z = np.linspace(1, -1, 128, dtype=np.float32); C = []
    for i, want in enumerate((.26, .28, .34, .36, .30, .28, .31, .18, .24, .36, .30, .23, .33, .27, .23, .29)):
        r = np.random.default_rng(40 + i); n = int(r.integers(2, 5)); at = r.normal(0, 0.20, (n, 3)); at -= at.mean(0); size = r.uniform(0.6, 1, n); size[0] = 1; lo, hi = 0.15, 1.2
        def field(k, z): return sum(np.exp(-((X / k - a[0]) ** 2 + (Y / k - a[1]) ** 2 + (z / k - a[2]) ** 2) / (0.16 * s * s)) for a, s in zip(at, size))
        for _ in range(9): k = (lo + hi) / 2; top = np.max([field(k, z) for z in Z[::8]], 0); lo, hi = (k, hi) if (top > 0.35).mean() < want else (lo, k)
        F = np.stack([field(k, z) for z in Z]); hit = F > 0.35; m = hit.any(0); j = np.maximum(hit.argmax(0), 1); a, b = np.take_along_axis(F, j[None] - 1, 0)[0], np.take_along_axis(F, j[None], 0)[0]; z = Z[j - 1] + (Z[1] - Z[0]) * np.clip((0.35 - a) / np.maximum(b - a, 1e-5), 0, 1)
        g = [sum(np.exp(-((X / k - p[0]) ** 2 + (Y / k - p[1]) ** 2 + (z / k - p[2]) ** 2) / (0.16 * s * s)) * (c / k - p[q]) / (s * s) for p, s in zip(at, size)) for q, c in enumerate((X, Y, z))]
        l = np.sqrt(g[0] ** 2 + g[1] ** 2 + g[2] ** 2) + 1e-6; nx, ny, nz = g[0] / l, g[1] / l, np.clip(g[2] / l, 0, 1); cover = nd.gaussian_filter(m.astype(np.float32), 1.2)
        C.append(shrink(pack(np.clip(0.12 + 0.80 * nz ** 0.9, 0, 1), np.where(m, nx, 0), np.where(m, ny, 0), cover), 2))
    save(out, 'T_FxDrops', C, 4)

# ---------------------------------------------------------------- liquid
G = 224   # cells of the cube in which a burst is worked out
def pull(seed, wave):
    """Where surface tension draws a sheet of liquid: a random field of forces with this wavelength (the field repeats after 2). It gathers an even sheet into threads and the threads into drops. Spread 1."""
    n = 512; r = np.random.default_rng(seed); f = np.fft.fftfreq(n) * n; ky, kx = np.meshgrid(f, f, indexing='ij'); l = np.hypot(kx, ky); l[0, 0] = 1; w = np.fft.fft2(r.standard_normal((n, n))) * np.exp(-0.5 * ((l - 2 / wave) / (0.5 / wave)) ** 2)
    d = np.stack([np.fft.ifft2(1j * k / l * w).real for k in (kx, ky)]); return (d / d.std()).astype(np.float32)
def at(field, x, y): n = field.shape[1]; return [nd.map_coordinates(c, [y * n / 2, x * n / 2], order=1, mode='grid-wrap') for c in field]
def gather(p):
    """Particles in -1..1 to density, each shared among its eight neighbours."""
    q = (p * 0.5 + 0.5) * G - 0.5; i = np.floor(q).astype(np.int32); f = (q - i).astype(np.float32); ok = ((i >= 0) & (i < G - 1)).all(1); i, f = i[ok], f[ok]; d = np.zeros(G ** 3, np.float32)
    for c in range(8):
        o = np.array([c >> 2 & 1, c >> 1 & 1, c & 1]); w = np.prod(np.where(o, f, 1 - f), 1); j = i + o; d += np.bincount(j[:, 0] * G * G + j[:, 1] * G + j[:, 2], w, G ** 3).astype(np.float32)
    return d.reshape(G, G, G)
def skin(d, want, thick):
    """The surface seen from the front (axes: z towards the eye, y down, x right): cover, normal, light. The level is chosen so that the liquid covers this share of the picture."""
    d = nd.gaussian_filter(d, thick); top = d.max(0); v = np.sort(top.ravel()); level = max(v[int(np.clip(1 - want, 0, 0.9999) * (len(v) - 1))], v[-1] * 0.02)
    hit = d > level; m = hit.any(0); j = np.maximum(hit.argmax(0), 1); iy, ix = np.mgrid[0:G, 0:G]; a, b = d[j - 1, iy, ix], d[j, iy, ix]; z = j - 1 + np.clip((level - a) / np.maximum(b - a, 1e-6), 0, 1)
    pts = np.stack([z, iy, ix]); e = 0.8; g = [nd.map_coordinates(d, pts - e * np.eye(3)[c][:, None, None], order=1) - nd.map_coordinates(d, pts + e * np.eye(3)[c][:, None, None], order=1) for c in range(3)]
    l = np.sqrt(sum(c * c for c in g)) + 1e-9; slope = np.hypot(*np.gradient(top)) + level * 0.02; cover = np.clip((top - level) / slope + 0.5, 0, 1); nz = np.clip(-g[0] / l, 0, 1)
    zz = np.where(m, z, z[m].mean()); deep = np.clip((nd.gaussian_filter(zz, 5) - zz) * 0.02, -0.15, 0.1); return cover, np.where(m, g[2] / l, 0), np.where(m, -g[1] / l, 0), np.clip(0.72 + 0.26 * nz + deep, 0, 1)
def place(pic, half, centre, w, h):
    """Puts the cube's picture (which is 2 * half cells wide) into a frame of w x h points; frames are stored squeezed, the card on the screen is square."""
    big = 3; v, u = np.mgrid[0:h * big, 0:w * big]; u = ((u + 0.5) / (w * big) - centre[0]) / half; v = ((v + 0.5) / (h * big) - centre[1]) / half; s = np.stack([(v * 0.5 + 0.5) * G - 0.5, (u * 0.5 + 0.5) * G - 0.5]); per = G / (2 * half * h * big)
    return np.dstack([shrink(nd.map_coordinates(nd.gaussian_filter(c, per * 0.45) if per > 1.2 else c, s, order=1, cval=0), big) for c in pic])
def film(out, name, frame, centre):
    """30 frames, 6 x 5 in 1024 x 1024. The columns do not divide evenly: the last pixels of a frame may be its neighbour's, so nothing touches the border."""
    S = 1024; xs = np.rint(np.linspace(0, S, 7)).astype(int); ys = np.rint(np.linspace(0, S, 6)).astype(int); sheet = np.zeros((S, S, 4), np.float32); sheet[..., 1:3] = 0.5
    for i in range(30):
        p, half, want, thick = frame((i + 0.5) / 30); c, nx, ny, light = skin(gather(p), want / (2 * half) ** 2, thick); r, q = divmod(i, 6); w, h = xs[q + 1] - xs[q], ys[r + 1] - ys[r]
        f = place((c, nx * c, ny * c, light * c), half, centre(half), w, h); d = np.minimum(np.minimum(*np.mgrid[0:h, 0:w]), np.minimum(*np.mgrid[0:h, 0:w][:, ::-1, ::-1])) ; f *= np.clip((d - 1) / 3, 0, 1)[..., None]
        sheet[ys[r]:ys[r + 1], xs[q]:xs[q + 1]] = np.dstack([f[..., 3], f[..., 1] * 0.5 + 0.5, f[..., 2] * 0.5 + 0.5, f[..., 0]])
    Image.fromarray((np.clip(sheet, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f'{out}/{name}.png', optimize=True); print(name, 'cover %.3f light %.3f' % (sheet[..., 3].mean(), sheet[..., 0].mean()), flush=True)
def curve(t, *points): x, y = zip(*points); return float(np.interp(t, x, y))
def ways(r, n): d = r.standard_normal((n, 3)); return d / np.linalg.norm(d, axis=1)[:, None]

def burst(out):
    """A thin bowl of liquid that opens towards the eye. Its rim runs ahead in fingers."""
    r = np.random.default_rng(3); n = 1_500_000; rad = r.random(n) ** 0.55; way = r.uniform(0, 2 * np.pi, n); x, y = rad * np.cos(way), rad * np.sin(way); deep = r.normal(0, 0.012, n)
    k = rad ** -0.35; w, f = at(pull(21, 0.34), x * k, y * k), at(pull(22, 0.10), x * k, y * k); ahead = 1 + 0.13 * np.sin(way * 3 + 1) + 0.10 * np.sin(way * 5 + 2.6) + 0.06 * np.sin(way * 8 + 0.4)
    for _ in range(11): d = np.angle(np.exp(1j * (way - r.uniform(0, 2 * np.pi)))); ahead += r.uniform(0.10, 0.42) * np.exp(-(d / r.uniform(0.035, 0.09)) ** 2) * rad ** 3
    def frame(t):
        draw = curve(t, (0, 0), (0.2, 0.3), (0.45, 0.8), (0.75, 1.1), (1, 1.2)); a, b = x + draw * (0.042 * w[0] + 0.015 * f[0]), y + draw * (0.042 * w[1] + 0.015 * f[1])
        return np.stack([-0.30 * (1 - a * a - b * b) + deep, b * ahead * 0.72, a * ahead * 0.72], 1), curve(t, (0, .045), (.1, .125), (.2, .21), (.35, .34), (.5, .46), (.75, .58), (1, .67)), curve(t, (0, .004), (.1, .02), (.2, .05), (.35, .11), (.47, .15), (.55, .14), (.65, .09), (.75, .05), (.85, .025), (1, .010)), curve(t, (0, 2.2), (.4, 1.1), (1, 0.75))
    film(out, 'T_FxSplashBurst', frame, lambda half: (0.5, 0.5))

def jet(out):
    """A thread that shoots up, bends and beads, and a torn crown around its foot. Everything is thrown and falls back; what has fallen back is gone."""
    r = np.random.default_rng(8); n = 1_700_000; crown = r.random(n) < 0.58; way = r.uniform(0, 2 * np.pi, n); tall = np.where(crown, r.random(n), r.random(n) ** 0.8); w, f = at(pull(31, 0.5), way / np.pi, tall), at(pull(32, 0.18), way / np.pi, tall)
    bead = at(pull(33, 0.15), 0.3 + 0.05 * np.cos(way), tall + 0.02 * np.sin(way))[1]; bend = [at(pull(34 + i, 0.6), 0 * way + 0.5, tall)[1] for i in (0, 1)]; thick = r.random(n) ** 0.5 * (1 + 0.3 * at(pull(36, 0.3), way / np.pi, tall)[0])
    rim = 1 + 0.22 * np.sin(way + 0.6) + 0.16 * np.sin(way * 4 + 1) + 0.10 * np.sin(way * 7 + 2)
    for _ in range(10): d = np.angle(np.exp(1j * (way - r.uniform(0, 2 * np.pi)))); rim += r.uniform(0.15, 0.6) * np.exp(-(d / r.uniform(0.06, 0.13)) ** 2) * tall ** 2
    low = r.random(n) * 0.05   # the foot thins out instead of ending in a straight line
    def frame(t):
        draw = curve(t, (0, 0), (0.2, 0.35), (0.45, 0.8), (0.75, 1.1), (1, 1.25)); s = 0.08 + 0.92 * t; a = way + np.where(crown, draw * (0.16 * w[0] + 0.07 * f[0]), 0); h = np.clip(tall + draw * np.where(crown, 0.05 * w[1] + 0.022 * f[1], 0.042 * t * bead), 0, 1.3)
        speed = np.where(crown, (0.10 + 0.52 * h) * rim, 0.12 + 1.05 * h); lean = np.where(crown, 0.46 + 0.13 * np.sin(a * 3) + 0.05 * w[0], 0); up = speed * np.cos(lean) * s - 0.32 * s * s; out_ = np.where(crown, 0.03, thick * (0.052 - 0.030 * t) * (1.25 - 0.6 * h)) + speed * np.sin(lean) * s
        x, z = np.cos(a) * out_, np.sin(a) * out_; sway = np.where(crown, 0, s * h); x, z = x + sway * (0.07 + 0.035 * bend[0]), z + sway * 0.035 * bend[1]
        tip = max(np.percentile(up, 99.9) + 0.05, 0.14); half = tip / 2; return np.stack([z / half, np.where(up < low, 9, 1 - (up + 0.02) / half), (x - 0.03 * s) / half], 1), half, curve(t, (0, .012), (.1, .035), (.25, .075), (.45, .105), (.65, .105), (.8, .08), (1, .05)), curve(t, (0, 2.4), (.4, 1.4), (1, 1.1))
    film(out, 'T_FxSplashStreak', frame, lambda half: (0.5, 0.965 - half))

if __name__ == '__main__':
    a = sys.argv[1:]; out = os.path.join(ROOT, 'Assets/Game/Vfx/Textures')
    if '--out' in a: i = a.index('--out'); out = a[i + 1]; del a[i:i + 2]; os.makedirs(out, exist_ok=True)
    for name, make in (('chips', chips), ('drops', drops), ('burst', burst), ('jet', jet)):
        if not a or name in a: make(out)
