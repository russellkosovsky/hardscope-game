#!/usr/bin/env python3
"""Makes T_Grain.png: what a surface looks like from half a metre, for HsGrain.hlsl. Our own art, no scans.
  $VENV/python -I Tools/look/grain.py                writes Assets/Game/Rendering/Textures/T_Grain.png
Four tiles of 1024 px in one 2048 px sheet, read by Unity as a texture array: 0 metal, 1 stone and plaster, 2 wood (fibres run along U), 3 cloth.
R, G = slope along U and V (128 = flat, 255 = 45 degrees), B = brightness (128 = as it is, 0 = black, 255 = twice), A = smoothness the same way.
Every tile repeats without a seam and has a mean of exactly 128, so a surface keeps its colour where the grain fades out. Nothing in it is wider than about 8 mm: that is the business of the material's own texture."""
import os, sys
import numpy as np
from PIL import Image
N = 1024; Y, X = np.mgrid[0:N, 0:N].astype(np.float32); FX, FY = np.meshgrid(np.fft.fftfreq(N), np.fft.fftfreq(N)); rng = np.random.default_rng(22)

def noise(lo, hi, along=1.0, soft=0.35):
    """Even noise with details between lo and hi pixels; along = how much longer they are in U. Standard deviation 1."""
    f = np.hypot(FX * along, FY) + 1e-9; w = 1 / f; band = 1 / (1 + (lo / w) ** (2 / soft)) / (1 + (w / hi) ** (2 / soft)); band[0, 0] = 0
    n = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * band)); return ((n - n.mean()) / n.std()).astype(np.float32)
def move(a, dx, dy):
    """The picture pulled about by dx, dy pixels, around the edges."""
    x, y = X + dx, Y + dy; x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int); u, v = x - x0, y - y0; g = lambda j, i: a[j % N, i % N]
    return (g(y0, x0) * (1 - u) + g(y0, x0 + 1) * u) * (1 - v) + (g(y0 + 1, x0) * (1 - u) + g(y0 + 1, x0 + 1) * u) * v
def spots(count, rmin, rmax, power, where=None, edge=0.5):
    """Round things of many sizes, most of them small. 0 outside, 1 inside, soft edge."""
    out = np.zeros((N, N), np.float32); n = 0
    while n < count:
        x, y = rng.uniform(0, N, 2)
        if where is not None and rng.random() > where[int(y), int(x)]: continue
        r = rmin * (rmax / rmin) ** (rng.random() ** power); k = int(r * 1.6 + 3); j, i = np.mgrid[-k:k + 1, -k:k + 1]; a = rng.uniform(0, 3.14); q = rng.uniform(0.7, 1); fx, fy = i - x % 1, j - y % 1; c, s = np.cos(a), np.sin(a)
        d = np.hypot(fx * c + fy * s, (fy * c - fx * s) / q); v = np.clip((r - d) / (r * edge + 0.6) + 0.5, 0, 1); v = v * v * (3 - 2 * v) * min(1, r / 1.6); jj, ii = (j + int(y)) % N, (i + int(x)) % N; out[jj, ii] = np.maximum(out[jj, ii], v); n += 1
    return out
def lines(count, lmin, lmax, wmin, wmax, angle, bend=0.004):
    """Thin scratches: angle() gives their direction."""
    out = np.zeros((N, N), np.float32)
    for _ in range(count):
        x, y = rng.uniform(0, N, 2); a = angle(); l = lmin * (lmax / lmin) ** (rng.random() ** 1.6); w = rng.uniform(wmin, wmax); turn = rng.normal(0, bend); s = np.arange(0, l, 0.7); dirs = a + turn * s; px, py = x + np.cumsum(np.cos(dirs)) * 0.7, y + np.cumsum(np.sin(dirs)) * 0.7
        fade = np.sin(np.pi * np.clip(s / l, 0, 1)) ** 0.6 * rng.uniform(0.35, 1)
        for o in range(-3, 4):
            for p in range(-3, 4):
                ix, iy = np.floor(px).astype(int) + o, np.floor(py).astype(int) + p; d2 = (ix - px) ** 2 + (iy - py) ** 2; np.maximum.at(out, (iy % N, ix % N), (np.exp(-d2 / (2 * w * w)) * fade).astype(np.float32))
    return out

def grains(count, rmin, rmax):
    """Many small round grains, each a little higher or lower than the next. Not band-limited noise: that turns into worms and looks like leather."""
    out = np.zeros((N, N), np.float32); xs, ys, rs, hs = rng.uniform(0, N, count), rng.uniform(0, N, count), rmin * (rmax / rmin) ** (rng.random(count) ** 1.7), rng.normal(0, 1, count)
    for x, y, r, a in zip(xs, ys, rs, hs):
        k = int(r + 2); j, i = np.mgrid[-k:k + 1, -k:k + 1]; v = np.clip(1 - ((i - x % 1) ** 2 + (j - y % 1) ** 2) / (r + 0.5) ** 2, 0, 1); out[np.ix_((np.arange(-k, k + 1) + int(y)) % N, (np.arange(-k, k + 1) + int(x)) % N)] += a * v
    return (out - out.mean()) / out.std()

def metal():
    """Old paint on steel: nearly flat (in a low sun every bump more turns it into leather), with fine scratches, pin holes where rust begins, small chips, dust, places that are duller from hands."""
    group = 1 / (1 + np.exp(-2.4 * noise(90, 400))); tilt = lambda: rng.choice([rng.normal(0.25, 0.3), rng.normal(1.5, 0.4), rng.uniform(0, 3.14)], p=[0.45, 0.2, 0.35])
    worn = lines(170, 25, 300, 0.55, 0.95, tilt, 0.002); hair = lines(620, 12, 130, 0.42, 0.58, tilt, 0.003); pins = spots(700, 0.8, 3.4, 2.4, group ** 2); chips = spots(70, 2.0, 6.5, 1.8, group ** 3, 0.25); dust = grains(9000, 0.9, 2.2); smear = noise(24, 90, 1, 1.2)
    h = dust * 0.014 + smear * 0.05 - worn * 0.42 - hair * 0.17 - pins * 0.45 - chips * 0.7; b = dust * 0.026 + smear * 0.014 + worn * 0.19 + hair * 0.09 - pins * 0.30 - chips * 0.34; g = smear * 0.045 + dust * 0.03 - worn * 0.12 - hair * 0.05 - pins * 0.25 - chips * 0.35
    return h, b, g
def stone():
    """Sand and cement: grains of every size, a few pale and dark ones, air holes from the pour."""
    sand = grains(26000, 1.0, 3.6); lump = noise(16, 90, 1, 1.4); rough = 0.75 + 0.35 * np.tanh(noise(60, 260)); holes = spots(210, 1.3, 9.5, 2.6); pale = spots(260, 1.2, 4.2, 1.8); dark = spots(420, 1.0, 3.0, 1.6)
    h = sand * 0.115 * rough + lump * 0.40 - holes * 2.2 + pale * 0.25; b = sand * 0.040 * rough + lump * 0.020 - holes * 0.30 + pale * 0.10 - dark * 0.13; g = -sand * 0.02 + lump * 0.02 - holes * 0.18 + pale * 0.08
    return h, b, g
def wood():
    """Weathered softwood: raised fibres, open pores, a few drying cracks. Runs along U."""
    fibre = noise(2.6, 6, 22); band = noise(8, 26, 30); fine = noise(2, 4, 5); pores = lines(900, 14, 120, 0.5, 0.85, lambda: rng.normal(0, 0.012), 0.0002); crack = lines(15, 110, 420, 0.8, 1.3, lambda: rng.normal(0, 0.01), 0.0001); hairs = lines(260, 20, 130, 0.45, 0.6, lambda: rng.normal(0, 0.05), 0.0006)
    h = fibre * 0.44 + band * 0.38 + fine * 0.10 - pores * 1.1 - crack * 3.2 + hairs * 0.55; b = fibre * 0.055 + band * 0.030 + fine * 0.020 - pores * 0.24 - crack * 0.42 + hairs * 0.10; g = fibre * 0.03 - pores * 0.12 - crack * 0.2
    dy = noise(260, 700, 2.0) * 7 + noise(90, 220, 2.5) * 1.5; return tuple(move(a, 0, dy) for a in (h, b, g))
def cloth():
    """Coarse cloth: loose fibres, most of them along the threads, over a weave of 128 threads each way that only just shows, so it goes with the weave a material already has."""
    P = N / 128; x, y = X + noise(60, 260) * 1.6, Y + noise(60, 260) * 1.6; u, v = x / P * 2 * np.pi, y / P * 2 * np.pi; weave = np.cos(u) * np.cos(v) + 0.5 * np.cos(u / 2 + v / 2) * np.cos(u / 2 - v / 2)
    axis = lambda: rng.normal(rng.choice([0, 1.571]), 0.28); up = lines(1500, 12, 90, 0.5, 0.85, axis, 0.012); down = lines(1500, 12, 80, 0.55, 0.95, axis, 0.012); fuzz = grains(9000, 0.9, 1.8); slub = noise(10, 40, 1, 1.0)
    h = weave * 0.34 + up * 1.5 - down * 1.5 + fuzz * 0.09 + slub * 0.35; b = weave * 0.035 + up * 0.15 - down * 0.21 + fuzz * 0.03 + slub * 0.022; g = up * 0.05 - down * 0.06
    return h, b, g

def pack(h, b, g):
    sx, sy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2; out = []
    # V goes up in Unity, rows go down in a picture; a rising height tilts the normal the other way.
    for a, step in ((-sx, 1), (sy, 1), (b, 2), (g, 4)):
        a = np.tanh(a - a.mean())
        for _ in range(8): a = a - np.clip(np.round(a * 127), -127, 127).mean() / 127
        out.append(np.clip(np.round(a * 127 / step) * step + 128, 1, 255).astype(np.uint8))  # brightness and smoothness in coarser steps: less to store, nothing to see
    return np.dstack(out)

if __name__ == '__main__':
    os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); tiles = [pack(*f()) for f in (metal, stone, wood, cloth)]
    for n, t in zip(('metal', 'stone', 'wood', 'cloth'), tiles): d = t.astype(float) - 128; print(f'{n:6} mean {d.mean((0, 1)).round(2)}  spread: slope {np.hypot(d[..., 0], d[..., 1]).std() / 127:.3f}, brightness {d[..., 2].std() / 127:.3f}, smoothness {d[..., 3].std() / 127:.3f}')
    out = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Game/Rendering/Textures/T_Grain.png'; Image.fromarray(np.vstack([np.hstack(tiles[:2]), np.hstack(tiles[2:])]), 'RGBA').save(out, optimize=True); print(out, os.path.getsize(out) // 1024, 'KB')
