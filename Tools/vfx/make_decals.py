#!/usr/bin/env python3
"""Draws the bullet-hole, blood and scorch atlases from height fields. All original.
  <venv>/bin/python -I Tools/vfx/make_decals.py [crater star ...]      the names of single kinds draw only those and leave the rest of the sheets alone
T_DecalImpact_*: 8 x 8 cells of 256 px, four variants per set, two sets per row (order = SETS).
T_DecalSplat_*:  4 x 4 cells of 512 px: wall spray, floor splat, spatter and drips, then blasts: two craters for soft ground, two stars for hard floors.
BC = colour + colour coverage.  N = normal x, y.  MAS = metallic, occlusion, coverage of normal and MAS, smoothness."""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); OUT = os.path.join(ROOT, 'Assets/Game/Vfx/Textures'); os.makedirs(OUT, exist_ok=True)
SETS = ['concrete', 'metal', 'wood', 'dirt', 'sand', 'plaster', 'brick', 'tile', 'glass', 'fabric', 'gravel', 'grass', 'dent', 'slash', 'burn', 'arc']
SS = 2  # supersampling

class Cell:
    def __init__(s, n, seed):
        s.n = n * SS; s.rng = np.random.default_rng(seed); g = (np.arange(s.n) + 0.5) / s.n * 2 - 1; s.x, s.y = np.meshgrid(g, g); s.r = np.hypot(s.x, s.y); s.t = np.arctan2(s.y, s.x)
        s.rgb = np.zeros((s.n, s.n, 3)); s.a = np.zeros((s.n, s.n)); s.h = np.zeros((s.n, s.n)); s.metal = np.zeros((s.n, s.n)); s.ao = np.ones((s.n, s.n)); s.cov = np.zeros((s.n, s.n)); s.sm = np.full((s.n, s.n), 0.12)
    def noise(s, scale, octaves=4, stretch=(1, 1)):
        """Fractal value noise, about -1..1. scale = features across the cell."""
        out = np.zeros((s.n, s.n)); amp = 1; tot = 0
        for o in range(octaves):
            k = scale * 2 ** o; ny, nx = max(2, int(k * stretch[1]) + 2), max(2, int(k * stretch[0]) + 2); g = s.rng.uniform(-1, 1, (ny + 3, nx + 3))
            yy = (s.y * 0.5 + 0.5) * ny + 1; xx = (s.x * 0.5 + 0.5) * nx + 1; out += amp * nd.map_coordinates(g, [yy, xx], order=3, mode='nearest'); tot += amp; amp *= 0.5
        return out / tot * 1.4
    def ring(s, harmonics, amount):
        """1 + smooth random wobble around the circle."""
        w = np.zeros_like(s.t)
        for k in harmonics: w += np.sin(s.t * k + s.rng.uniform(0, 6.28)) * s.rng.uniform(0.5, 1) / k ** 0.6
        return 1 + amount * w
    def facets(s, count):
        """Broken-stone facets: height, and distance to the nearest facet edge."""
        p = s.rng.uniform(-1, 1, (count, 2)); sl = s.rng.normal(0, 1, (count, 2)); lift = s.rng.uniform(-0.3, 0.3, count); d = np.stack([np.hypot(s.x - a, s.y - b) for a, b in p]); i = np.argsort(d, 0)[:2]
        f1 = np.take_along_axis(d, i[:1], 0)[0]; f2 = np.take_along_axis(d, i[1:2], 0)[0]; k = i[0]; h = (s.x - p[k, 0]) * sl[k, 0] + (s.y - p[k, 1]) * sl[k, 1] + lift[k]; return h, f2 - f1
    def line(s, pts, w0, w1):
        """Coverage of a tapering polyline."""
        c = np.zeros((s.n, s.n)); m = len(pts) - 1
        for i in range(m):
            a, b = np.array(pts[i]), np.array(pts[i + 1]); v = b - a; L = v @ v + 1e-9; u = np.clip(((s.x - a[0]) * v[0] + (s.y - a[1]) * v[1]) / L, 0, 1); d = np.hypot(s.x - a[0] - u * v[0], s.y - a[1] - u * v[1]); w = w0 + (w1 - w0) * (i + u) / m
            c = np.maximum(c, np.clip((w - d) / (2.5 / s.n) + 0.5, 0, 1))
        return c
    def crack(s, ang, r0, r1, w, wander=0.25, branch=0.35):
        pts = []; r = r0; p = np.array([np.cos(ang), np.sin(ang)]) * r0; a = ang
        while r < r1: pts.append(tuple(p)); st = s.rng.uniform(0.05, 0.12); a += s.rng.normal(0, wander); p = p + np.array([np.cos(a), np.sin(a)]) * st; r += st
        pts.append(tuple(p)); c = s.line(pts, w, w * 0.15)
        if s.rng.random() < branch and len(pts) > 3: q = pts[len(pts) // 2]; b = a + s.rng.choice([-1, 1]) * s.rng.uniform(0.5, 0.9); e = [q]; [e.append((e[-1][0] + np.cos(b + s.rng.normal(0, .2)) * 0.09, e[-1][1] + np.sin(b + s.rng.normal(0, .2)) * 0.09)) for _ in range(3)]; c = np.maximum(c, s.line(e, w * 0.6, w * 0.1))
        return c
    def specks(s, count, r0, r1, size, pow_=1.0):
        c = np.zeros((s.n, s.n))
        for _ in range(count):
            a = s.rng.uniform(0, 6.283); r = r0 + (r1 - r0) * s.rng.random() ** pow_; q = s.rng.uniform(size * 0.35, size); X = s.x - np.cos(a) * r; Y = s.y - np.sin(a) * r; b = s.rng.uniform(0, 3.14); e = s.rng.uniform(1, 1.8)
            c = np.maximum(c, np.clip((q - np.hypot((X * np.cos(b) + Y * np.sin(b)), (Y * np.cos(b) - X * np.sin(b)) * e)) / (3 / s.n) + 0.5, 0, 1))
        return c
    def put(s, col, alpha):
        """Paint a colour (scalar field, or r,g,b) over what is there."""
        alpha = np.clip(alpha, 0, 1)[..., None]; c = np.stack([np.broadcast_to(v, (s.n, s.n)) for v in col], -1); o = alpha[..., 0] + s.a * (1 - alpha[..., 0]); s.rgb = np.where(o[..., None] > 1e-4, (c * alpha + s.rgb * s.a[..., None] * (1 - alpha)) / np.maximum(o, 1e-4)[..., None], s.rgb); s.a = o
    def done(s, bump):
        """Channels at final size."""
        n = s.n // SS; border = smooth(1.0, 0.82, s.r); s.a = s.a * border; s.cov = s.cov * border; h = nd.gaussian_filter(s.h, SS * 0.45); gy, gx = np.gradient(h); k = bump * s.n / 128
        def dn(v): return v.reshape(n, SS, n, SS).mean((1, 3))
        nx, ny = -gx * k, gy * k; m = np.sqrt(nx ** 2 + ny ** 2 + 1); a = dn(s.a); rgb = np.stack([dn(s.rgb[..., i] * s.a) for i in range(3)], -1) / np.maximum(a, 1e-4)[..., None]; mean = (s.rgb * s.a[..., None]).sum((0, 1)) / max(s.a.sum(), 1e-4); rgb = np.where(a[..., None] > 0.004, rgb, mean)
        return np.clip(np.dstack([rgb, a]), 0, 1), np.clip(np.dstack([dn(nx / m) * 0.5 + 0.5, dn(ny / m) * 0.5 + 0.5, np.ones((n, n))]), 0, 1), np.clip(np.dstack([dn(s.metal), dn(s.ao), dn(s.cov), dn(s.sm)]), 0, 1)

def smooth(e0, e1, v): t = np.clip((v - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

def stone(c, R, inner, dust, hole=0.07, chips=26, facet=46, cracks=3, rough=1.0, halo=0.3, deep=None):
    """Spalled crater in anything mineral: broken facets, dark bore, loose chips, dust halo."""
    edge = R * c.ring((2, 3, 5, 8, 13), 0.17) * (1 + 0.10 * c.noise(9)); d = np.clip(1 - c.r / edge, 0, 1); inside = smooth(0, 0.07, d); fh, fe = c.facets(facet); bore = smooth(hole * 1.5, hole * 0.8, c.r * c.ring((3, 5), 0.12))
    c.h = -0.55 * d ** 0.55 * inside + fh * 0.16 * inside * rough + c.noise(26, 3) * 0.035 * inside - 0.5 * bore
    grain = 1 + 0.16 * c.noise(40, 2) + 0.18 * c.noise(6) - 0.30 * smooth(0.035, 0.0, fe) * inside; shade = grain * (1 - 0.45 * smooth(0.45, 1.0, d))
    c.put([dust[i] for i in range(3)], halo * np.exp(-(c.r / (R * 2.0)) ** 2.4) * np.clip(0.75 + 0.8 * c.noise(5), 0, 1.4))
    for _ in range(cracks): k = c.crack(c.rng.uniform(0, 6.28), R * 0.8, R * c.rng.uniform(1.5, 2.3), 0.011); c.put([v * 0.28 for v in inner], k * 0.85); c.h -= k * 0.16; c.cov = np.maximum(c.cov, k)
    sp = c.specks(chips, R * 1.0, R * 2.0, 0.035, 1.8); c.put([v * grain * 0.92 for v in inner], sp * 0.9); c.h -= sp * 0.12; c.cov = np.maximum(c.cov, sp)
    col = [v * shade for v in inner]
    if deep: k = smooth(0.42, 0.62, d + 0.10 * c.noise(7)); col = [col[i] * (1 - k) + deep[i] * grain * k for i in range(3)]; c.h -= 0.12 * k
    c.put(col, inside); c.put([0.02, 0.019, 0.018], bore * 0.97); c.ao = 1 - 0.55 * smooth(0.15, 0.9, d) - 0.35 * bore; c.cov = np.maximum(c.cov, inside); c.sm = np.full_like(c.h, 0.08); return c.done(2.4)

def concrete(c, v): return stone(c, [0.40, 0.33, 0.46, 0.37][v], (0.60, 0.585, 0.56), (0.70, 0.69, 0.665), cracks=[3, 2, 5, 3][v])
def plaster(c, v): return stone(c, [0.46, 0.52, 0.40, 0.48][v], (0.78, 0.765, 0.73), (0.86, 0.85, 0.82), facet=34, chips=34, cracks=[4, 6, 3, 5][v], rough=0.7, halo=0.45, deep=(0.46, 0.40, 0.34))
def brick(c, v): return stone(c, [0.38, 0.32, 0.43, 0.36][v], (0.52, 0.30, 0.23), (0.62, 0.46, 0.39), cracks=[2, 1, 3, 2][v], halo=0.35)
def tile(c, v):
    o = stone(c, [0.30, 0.26, 0.36, 0.30][v], (0.72, 0.62, 0.52), (0.85, 0.83, 0.79), facet=22, chips=16, cracks=0, rough=1.3, halo=0.12)
    c.cov *= 1; k = np.zeros_like(c.r)
    for i in range([6, 8, 5, 7][v]): k = np.maximum(k, c.crack(i / [6, 8, 5, 7][v] * 6.283 + c.rng.uniform(-0.35, 0.35), 0.22, c.rng.uniform(0.7, 1.05), 0.0085, 0.13, 0.5))
    c.put([0.10, 0.09, 0.085], k * 0.9); c.h -= k * 0.22; c.cov = np.maximum(c.cov, k); return c.done(2.4)

def metal(c, v):
    """Clean hole punched through painted sheet: lip bent inward, bare bright ring, chipped paint, soot."""
    R = [0.135, 0.12, 0.15, 0.13][v]; ov = [1, 1.12, 1.35, 1.05][v]; a = c.rng.uniform(0, 3.14); X = c.x * np.cos(a) + c.y * np.sin(a); Y = (c.y * np.cos(a) - c.x * np.sin(a)) * ov; r = np.hypot(X, Y); rag = c.ring((3, 5, 7, 11), 0.09); hole = smooth(R * 1.03, R * 0.93, r * rag)
    chip = R * 2.15 * c.ring((2, 3, 5, 7, 11), 0.20) * (1 + 0.14 * c.noise(10)); bare = smooth(0, 0.02, chip - r); c.h = -0.42 * np.exp(-(r / 0.30) ** 2) - 0.55 * np.exp(-np.clip(r - R, 0, 9) / 0.05) + 0.018 * bare * c.noise(40, 2) - 0.05 * bare
    c.put([0.06, 0.055, 0.05], 0.42 * np.exp(-np.clip(r - R, 0, 9) / 0.16) * np.clip(0.8 + 0.7 * c.noise(6), 0, 1.3)); g = 1 + 0.12 * c.noise(24, 3, (4, 1)); sc = np.zeros_like(r)
    for _ in range(5): b = c.rng.uniform(0, 6.28); sc = np.maximum(sc, c.line([(np.cos(b) * R, np.sin(b) * R), (np.cos(b) * R * c.rng.uniform(2.4, 3.6), np.sin(b) * R * c.rng.uniform(2.4, 3.6))], 0.006, 0.002))
    m = np.maximum(bare, sc); c.put([0.60 * g, 0.60 * g, 0.615 * g], m); heat = np.exp(-((r - R * 1.25) / 0.045) ** 2) * bare; c.put([0.34, 0.25, 0.19], heat * 0.45); c.put([0.012, 0.012, 0.013], hole); c.metal = m * (1 - hole); c.sm = 0.62 * m * (1 - hole) + 0.08 * hole + 0.3 * (1 - m); c.ao = 1 - 0.75 * hole; c.cov = np.clip(np.maximum(m, hole) + 0.85 * np.exp(-(r / 0.34) ** 4), 0, 1); return c.done(2.0)
def dent(c, v):
    """Glancing hit: long scrape to bare metal, no hole."""
    a = c.rng.uniform(-0.5, 0.5); X = c.x * np.cos(a) + c.y * np.sin(a); Y = c.y * np.cos(a) - c.x * np.sin(a); L = [0.55, 0.42, 0.62, 0.5][v]; w = 0.075 * np.sqrt(np.clip(1 - (X / L) ** 2, 0, 1)) * (1 + 0.5 * X / L) * (1 + 0.3 * c.noise(12)); m = smooth(-0.004, 0.012, w - np.abs(Y)) * (np.abs(X) < L); g = 1 + 0.2 * c.noise(20, 3, (0.5, 5))
    c.h = -0.5 * np.exp(-(Y / 0.10) ** 2) * np.exp(-(X / L) ** 4) + 0.03 * m * c.noise(18, 2, (0.5, 5)); c.put([0.05, 0.045, 0.04], 0.35 * np.exp(-(Y / 0.14) ** 2 - (X / L) ** 2)); c.put([0.62 * g, 0.62 * g, 0.63 * g], m); c.metal = m.copy(); c.sm = 0.3 + 0.35 * m; c.cov = np.clip(m + np.exp(-(Y / 0.16) ** 2 - (X / (L * 1.1)) ** 4), 0, 1); return c.done(1.8)
def wood(c, v):
    """Torn fibres run along the grain (vertical)."""
    R = 0.10; fib = c.noise(5, 4, (9, 0.6)); fine = c.noise(16, 3, (7, 0.35)); L = [0.62, 0.50, 0.74, 0.58][v]; W = [0.17, 0.21, 0.15, 0.19][v]; e = 1 - np.sqrt((c.x / W) ** 2 + (c.y / L) ** 2) + 0.42 * fib + 0.14 * fine; torn = smooth(0.05, 0.16, e); hole = smooth(R * 1.12, R * 0.86, np.hypot(c.x * 1.15, c.y * 0.86) * c.ring((3, 5, 9), 0.12)); g = 1 + 0.26 * fine + 0.10 * fib
    c.h = -0.30 * torn * np.clip(e, 0, 1) ** 0.5 + 0.13 * fine * torn - 0.65 * np.exp(-(c.r / (R * 1.25)) ** 2); c.put([0.07, 0.045, 0.03], 0.35 * np.exp(-((c.x / 0.2) ** 2 + (c.y / 0.34) ** 2))); k = np.zeros_like(c.r)
    for _ in range([3, 4, 2, 3][v]): x0 = c.rng.uniform(-0.09, 0.09); s = c.rng.choice([-1, 1]); k = np.maximum(k, c.line([(x0, s * 0.06), (x0 + c.rng.normal(0, .015), s * 0.35), (x0 + c.rng.normal(0, .025), s * c.rng.uniform(0.6, 0.92))], 0.013, 0.002))
    c.put([0.05, 0.032, 0.02], k * 0.92); c.h -= 0.2 * k; c.put([0.62 * g, 0.49 * g, 0.345 * g], torn); c.put([0.03, 0.02, 0.014], hole * 0.98); c.ao = 1 - 0.65 * hole - 0.2 * torn; c.cov = np.maximum(np.maximum(torn, hole), k); c.sm = np.full_like(c.r, 0.1); return c.done(2.2)
def soil(c, v, dark, mid, rock, grit=60):
    """Shallow blown-out pock with a raised lip, clods and thrown crumbs."""
    R = [0.34, 0.28, 0.40, 0.32][v] * c.ring((2, 3, 5, 7, 11), 0.15) * (1 + 0.16 * c.noise(9)); q = c.r / R; bowl = np.clip(1 - q * q, 0, 1); lip = np.exp(-((q - 1.10) / 0.17) ** 2); fine = c.noise(30, 3); g = 1 + 0.38 * fine + 0.15 * c.noise(6); fh, fe = c.facets(150); near = np.exp(-(q / 1.35) ** 4)
    c.h = -0.80 * bowl ** 0.8 + 0.26 * lip * (1 + 0.8 * c.noise(12)) + (0.10 * fine + 0.10 * fh) * near; c.put([m * g for m in mid], 0.62 * np.exp(-(q / 1.5) ** 3) * np.clip(0.9 + 0.8 * c.noise(9), 0, 1.3))
    k = g * (1 - 0.35 * smooth(0.02, 0.0, fe)) * (1 - 0.35 * bowl); c.put([d * k for d in dark], smooth(1.04, 0.72, q) * 0.94); k = 1 + 0.3 * c.noise(22); sp = c.specks(grit, 0.28, 0.88, 0.030, 1.8); c.put([d * k for d in rock], sp * 0.85)
    c.h += sp * 0.16; c.ao = 1 - 0.6 * bowl; c.cov = np.clip(np.exp(-(q / 1.4) ** 5) + sp, 0, 1); c.sm = np.full_like(c.r, 0.06); return c.done(2.4)
def dirt(c, v): return soil(c, v, (0.17, 0.12, 0.085), (0.33, 0.25, 0.18), (0.38, 0.30, 0.22))
def sand(c, v):
    """Loose sand: a soft pit with a low rim and the sand it threw out in short rays. Nothing breaks here, so there are no edges."""
    R = [0.29, 0.24, 0.34, 0.27][v] * c.ring((2, 3, 4), 0.10) * (1 + 0.05 * c.noise(7)); q = c.r / R; bowl = np.clip(1 - q, 0, 1) ** 1.1; lip = np.exp(-((q - 1.10) / 0.24) ** 2); grain = c.noise(70, 2); ray = np.zeros_like(c.r)
    for k in c.rng.integers(5, 23, 14): ray += np.sin((c.t + 0.12 * c.noise(5)) * k + c.rng.uniform(0, 6.28))
    ray = nd.gaussian_filter(ray / ray.std(), SS); thrown = np.exp(-np.clip(q - 0.95, 0, 9) / np.clip(0.36 + 0.09 * ray, 0.12, 1.0)) * smooth(0.55, 0.95, q); g = 1 + 0.10 * grain
    c.put([0.55 * g, 0.465 * g, 0.375 * g], 0.42 * thrown * np.clip(0.8 + 0.5 * c.noise(14), 0, 1)); c.put([0.29 * g, 0.24 * g, 0.19 * g], 0.82 * smooth(1.05, 0.10, q)); sp = c.specks(60, 0.30, 0.90, 0.014, 1.6); c.put([0.44 * g, 0.37 * g, 0.30 * g], sp * 0.7)
    c.h = -0.95 * bowl + 0.20 * lip * (1 + 0.6 * c.noise(9)) + 0.02 * ray * thrown + 0.035 * grain * np.exp(-(q / 1.6) ** 4) + 0.08 * sp; c.ao = 1 - 0.5 * bowl; c.cov = np.clip(np.exp(-(q / 1.5) ** 5) + 0.6 * thrown + sp, 0, 1); c.sm = np.full_like(c.r, 0.05); return c.done(2.2)
def gravel(c, v): return soil(c, v, (0.22, 0.20, 0.18), (0.42, 0.40, 0.37), (0.56, 0.54, 0.51), 90)
def grass(c, v): return soil(c, v, (0.15, 0.10, 0.065), (0.24, 0.20, 0.10), (0.30, 0.31, 0.13), 70)
def glass(c, v):
    """Star of cracks around a crushed white core. Drawn on the glass itself, not into the decal buffer."""
    n = [13, 16, 11, 14][v]; ang = np.sort(np.arange(n) / n * 6.283 + c.rng.uniform(-0.17, 0.17, n)); k = np.zeros_like(c.r); reach = c.rng.uniform(0.55, 0.98, n)
    for a, e in zip(ang, reach): k = np.maximum(k, c.crack(a, 0.05, e, 0.0065, 0.07, 0.45) * c.rng.uniform(0.6, 1))
    for q in (0.17, 0.30, 0.47)[:[3, 2, 3, 2][v]]:
        for i in range(n):
            if c.rng.random() < 0.72: a, b = ang[i], ang[(i + 1) % n] + (6.283 if i == n - 1 else 0); r1, r2 = q * c.rng.uniform(0.9, 1.1), q * c.rng.uniform(0.9, 1.1); k = np.maximum(k, c.line([(np.cos(a) * r1, np.sin(a) * r1), (np.cos(b) * r2, np.sin(b) * r2)], 0.004, 0.004) * c.rng.uniform(0.5, 1))
    core = smooth(0.13, 0.05, c.r * c.ring((3, 5, 9), 0.2) + 0.03 * c.noise(18)); hole = smooth(0.045, 0.03, c.r); fh, _ = c.facets(60); frost = 0.16 * np.exp(-(c.r / 0.3) ** 2); c.h = fh * 0.2 * np.exp(-(c.r / 0.6) ** 2) - k * 0.2; g = 0.86 + 0.14 * c.noise(30, 2); c.put([g, g * 1.0, g * 1.01], np.clip(k * 0.85 + core * 0.9 + frost, 0, 1)); c.put([0.03, 0.035, 0.04], hole * 0.9); c.cov = np.clip(k + core + 0.6 * np.exp(-(c.r / 0.5) ** 2), 0, 1); c.sm = np.full_like(c.r, 0.75); return c.done(1.6)
def fabric(c, v):
    R = [0.085, 0.07, 0.10, 0.08][v]; th = c.noise(30, 2, (3, 0.4)) + c.noise(30, 2, (0.4, 3)); r = np.hypot(c.x * [1, 1.3, 0.8, 1.1][v], c.y) * c.ring((3, 5, 7), 0.16) + 0.02 * th; hole = smooth(R * 1.1, R * 0.8, r); fray = smooth(R * 1.9, R * 1.05, r + 0.03 * th); c.h = -0.3 * np.exp(-(c.r / 0.26) ** 2) + 0.05 * np.sin(c.t * [7, 9, 6, 8][v]) * np.exp(-((c.r - 0.24) / 0.14) ** 2); c.put([0.09, 0.08, 0.07], 0.30 * np.exp(-(c.r / 0.24) ** 2)); g = 1 + 0.3 * th; c.put([0.52 * g, 0.49 * g, 0.43 * g], fray * 0.55); c.put([0.015, 0.014, 0.013], hole * 0.98); c.ao = 1 - 0.6 * hole; c.cov = np.exp(-(c.r / 0.42) ** 4); c.sm = np.full_like(c.r, 0.08); return c.done(1.6)
def slash(c, v):
    a = [-0.75, 0.6, -0.95, 0.85][v]; p = [(np.cos(a) * s + c.rng.normal(0, .02), np.sin(a) * s + 0.06 * np.sin(s * 3)) for s in np.linspace(-0.8, 0.8, 9)]; k = np.maximum(c.line(p, 0.004, 0.024), 0); k2 = nd.gaussian_filter(k, 3 * SS); c.h = -0.5 * k2; c.put([0.07, 0.065, 0.06], k2 * 0.5); c.put([0.66, 0.64, 0.61], np.clip(k * (0.9 + 0.3 * c.noise(30, 2)), 0, 1)); c.cov = np.clip(k2 * 2.2, 0, 1); return c.done(2)
def burn(c, v):
    q = c.r * c.ring((2, 3, 5, 9), 0.12) + 0.10 * c.noise(6); c.put([0.035, 0.03, 0.027], 0.9 * smooth(0.72, 0.08, q) * np.clip(0.85 + 0.4 * c.noise(14), 0, 1)); c.sm = np.full_like(c.r, 0.05); c.cov = smooth(0.6, 0.2, q); c.h = 0.02 * c.noise(20); return c.done(1)
def arc(c, v):
    k = np.zeros_like(c.r)
    for i in range(7): k = np.maximum(k, c.crack(i / 7 * 6.283 + c.rng.uniform(-.3, .3), 0.02, c.rng.uniform(0.5, 0.95), 0.013, 0.42, 1))
    b = nd.gaussian_filter(k, 5 * SS); c.put([0.03, 0.026, 0.024], np.clip(b * 1.5 + 0.7 * np.exp(-(c.r / 0.2) ** 2), 0, 0.85)); c.put([0.015, 0.013, 0.013], k * 0.9); c.h = -0.12 * k; c.cov = np.clip(b * 2, 0, 1); return c.done(1.5)

# ---- blood and scorch -------------------------------------------------------------------------------------------------
class Blood(Cell):
    def __init__(s, n, seed): super().__init__(n, seed); s.f = np.zeros((s.n, s.n))
    def drop(s, x, y, r, ang=0.0, stretch=1.0, gain=1.0):
        """Adds one droplet to the thickness field; stretched ones taper like a tail."""
        R = r * max(stretch, 1) * 2.6; i0, i1 = [int(np.clip((v + 1) / 2 * s.n, 0, s.n)) for v in (y - R, y + R)]; j0, j1 = [int(np.clip((v + 1) / 2 * s.n, 0, s.n)) for v in (x - R, x + R)]
        if i1 <= i0 or j1 <= j0: return
        X = s.x[i0:i1, j0:j1] - x; Y = s.y[i0:i1, j0:j1] - y; u = (X * np.cos(ang) + Y * np.sin(ang)) / stretch; w = Y * np.cos(ang) - X * np.sin(ang); w = w * (1 + 0.55 * np.clip(u / r, -1, 1.5) * (stretch > 1.3)); s.f[i0:i1, j0:j1] += gain * np.exp(-((u / r) ** 2 + (w / r) ** 2) * 1.6)
    def drip(s, x, y, length, w):
        yy = y; xx = x
        while yy < min(y + length, 0.97): s.drop(xx, yy, w * (1 - 0.35 * (yy - y) / length), gain=0.75); yy += w * 0.6; xx += s.rng.normal(0, 0.0016)
        s.drop(xx, yy, w * 1.35, 1.57, 1.3, 1.0)
    def finish(s, thin=(0.36, 0.020, 0.016), thick=(0.165, 0.008, 0.008)):
        wob = s.noise(10, 4) * 0.10; f = s.f + wob * np.clip(s.f * 2, 0, 1); a = smooth(0.36, 0.44, f); d = smooth(0.4, 1.5, nd.gaussian_filter(f, SS * 1.5)); rim = np.exp(-((f - 0.46) / 0.07) ** 2) * a; m = np.clip(d + 0.35 * rim, 0, 1); g = 1 + 0.10 * s.noise(14)
        s.put([(thin[i] * (1 - m) + thick[i] * m) * g for i in range(3)], a * (0.93 + 0.07 * d)); s.h = 0.30 * np.sqrt(np.clip(f - 0.36, 0, 1.2)) * a + 0.015 * s.noise(18) * d; s.sm = 0.60 + 0.20 * d; s.cov = a; s.ao = np.ones_like(f); return s.done(1.5)
def spray(c, v):
    """High-velocity hit on a wall: dense heart, long streaks outward and up, runs downward."""
    r = c.rng; bias = [-1.57, -1.2, -1.9, -1.57][v]
    for _ in range([90, 70, 110, 80][v]): a = r.uniform(0, 6.28); d = abs(r.normal(0, 0.13)); c.drop(np.cos(a) * d, np.sin(a) * d, r.uniform(0.025, 0.065))
    for _ in range([260, 200, 320, 240][v]):
        a = bias + r.normal(0, 1.15); d = 0.10 + 0.82 * r.beta(1.3, 2.2); sz = np.clip(r.lognormal(-4.25, 0.55), 0.004, 0.042) * (1.15 - 0.5 * d); c.drop(np.cos(a) * d, np.sin(a) * d, sz, a, 1 + 2.6 * d * r.random(), 1.1)
    for _ in range([5, 7, 4, 6][v]): c.drip(r.normal(0, 0.12), r.uniform(0.02, 0.16), r.uniform(0.2, 0.72), r.uniform(0.010, 0.017))
    return c.finish()
def splat(c, v):
    """Lands on the floor: ragged pooled body, short lobes, round satellites thrown one way."""
    r = c.rng; s = [1, 0.8, 1.12, 0.68][v]; way = r.uniform(0, 6.28); wx, wy = np.cos(way) * 0.10 * s, np.sin(way) * 0.10 * s
    for _ in range(70): a = r.uniform(0, 6.28); d = abs(r.normal(0, 0.19)) * s; c.drop(np.cos(a) * d - wx, np.sin(a) * d * 0.85 - wy, r.uniform(0.035, 0.105) * s, gain=0.85)
    for _ in range(16):
        a = way + r.normal(0, 1.3); L = r.uniform(0.22, 0.46) * s; b = r.uniform(0.022, 0.05) * s
        for t in np.linspace(0.35, 1, 7): c.drop(np.cos(a) * t * L - wx * (1 - t) + r.normal(0, 0.010), np.sin(a) * t * L - wy * (1 - t) + r.normal(0, 0.010), b * r.uniform(0.6, 1.15) * (1.1 - 0.55 * t), a, 1.35, 0.8)
    for _ in range(190): a = way + r.normal(0, 1.5); d = 0.26 + 0.68 * r.beta(1.1, 2.3); c.drop(np.cos(a) * d, np.sin(a) * d, np.clip(r.lognormal(-4.35, 0.62), 0.004, 0.036), a, 1 + r.random() * 1.5 * d, 1.1)
    return c.finish()
def spatter(c, v):
    r = c.rng
    if v < 2:   # loose spatter
        for _ in range([150, 90][v]): a = r.uniform(0, 6.28); d = 0.9 * np.sqrt(r.random()); c.drop(np.cos(a) * d, np.sin(a) * d, np.clip(r.lognormal(-3.9, 0.55), 0.006, 0.055), r.uniform(0, 3), 1 + r.random(), 1.1)
    elif v == 2:  # cast-off arc
        for i in range(60): t = i / 59; c.drop(-0.85 + 1.7 * t + r.normal(0, .03), 0.45 - 1.1 * t + 0.5 * t * t + r.normal(0, .05), r.uniform(0.012, 0.045) * (1.2 - 0.6 * t), -0.5, 1 + 2.4 * r.random(), 1.1)
    else:       # runs
        for _ in range(12): x = r.uniform(-0.5, 0.5); c.drop(x, r.uniform(-0.85, -0.45), r.uniform(0.03, 0.06)); c.drip(x, -0.6, r.uniform(0.4, 1.4), r.uniform(0.011, 0.02))
    return c.finish()
def rays(c, count, short, long, wide, soft=1.5, broken=0.5):
    """Torn streaks out of the middle: each has its own length, width and gaps."""
    r = c.rng; out = np.zeros_like(c.r); bend = 0.05 * c.noise(4) + 0.02 * c.noise(15); grit = c.noise(34, 3)
    for _ in range(count):
        a = r.uniform(-np.pi, np.pi); L = short + (long - short) * r.random() ** 1.8; w = r.uniform(0.4, 1) * wide; d = np.abs((c.t + bend - a + np.pi) % (2 * np.pi) - np.pi); u = c.r / L
        k = np.exp(-(d / (w * (0.45 + 0.9 * u))) ** 2) * np.clip(1 - u, 0, 1) ** soft * np.clip(1.15 + broken * (grit + 0.8 * np.sin(c.r * r.uniform(9, 22) + r.uniform(0, 6))), 0, 1.4) * r.uniform(0.6, 1); out = np.maximum(out, k)
    return out
def thrown(c, count, size, most=0.95):
    """Clods and crumbs: many near the hole, fewer and smaller further out. Coverage and height."""
    r = c.rng; cov = np.zeros_like(c.r); h = np.zeros_like(c.r); n = c.n
    for _ in range(count):
        a = r.uniform(0, 6.283); far = 0.16 + (most - 0.16) * r.random() ** 1.5; q = r.uniform(0.3, 1) * size * (1.25 - 0.8 * far); cx, cy = (np.cos(a) * far * 0.5 + 0.5) * n, (np.sin(a) * far * 0.5 + 0.5) * n; R = int(q * n * 0.9) + 3; x0, y0 = int(cx) - R, int(cy) - R
        if min(x0, y0) < 0 or max(x0, y0) + 2 * R >= n: continue
        k = slice(y0, y0 + 2 * R), slice(x0, x0 + 2 * R); X, Y = (np.arange(x0, x0 + 2 * R) - cx) / n * 2, ((np.arange(y0, y0 + 2 * R) - cy) / n * 2)[:, None]; b = r.uniform(0, 3.14); e = r.uniform(1, 1.7); t = np.arctan2(Y, X); lump = 1 + 0.16 * np.sin(3 * t + b) + 0.10 * np.sin(5 * t + 2 * b)
        d = 1 - np.hypot(X * np.cos(b) + Y * np.sin(b), (Y * np.cos(b) - X * np.sin(b)) * e) / q * lump; cov[k] = np.maximum(cov[k], np.clip(d * q * n / 3, 0, 1)); h[k] = np.maximum(h[k], np.sqrt(np.clip(d, 0, 1)) * q)
    return cov, h
# The two marks of a blast. Their colours are shares of the ground's own (the mark is tinted with it): 1 is thrown earth or stone dust, soot is what darkens it.
def crater(c, v):
    """Soft ground: a small hole with a raised, crumbled lip, earth torn outwards in streaks, a film of soot between them."""
    R = [0.20, 0.17][v]; q = c.r * c.ring((2, 3, 5, 8), 0.10); fine = c.noise(30, 4); lump = c.noise(11, 4); earth = rays(c, 70, 0.35, 1.05, 0.085, 1.1); soot = rays(c, 60, 0.35, 1.05, 0.085, 0.9, 0.6); film = smooth(0.66, 0.08, q + 0.10 * lump + 0.05 * fine); cov, h = thrown(c, 420, 0.030); g = 1 + 0.16 * fine
    c.put([0.29 * g, 0.275 * g, 0.26 * g], np.clip(1.0 * soot + 0.75 * film * np.clip(0.75 + 0.8 * lump, 0, 1.2), 0, 0.9)); c.put([0.90 * g, 0.88 * g, 0.86 * g], np.clip(earth * np.clip(0.9 + 0.9 * lump, 0, 1.3) - 0.55 * soot, 0, 0.85))
    bowl = np.clip(1 - q / R, 0, 1); lip = np.exp(-((q - R * 1.22) / (R * 0.34)) ** 2) * np.clip(0.8 + 0.9 * lump + 0.4 * fine, 0, 1.8); c.put([0.82 * g, 0.79 * g, 0.76 * g], np.clip(lip * 1.1, 0, 0.9)); c.put([(0.52 + 0.12 * fine + 0.10 * lump) * (1 - 0.40 * bowl)] * 3, 0.9 * smooth(0, 0.75, bowl + 0.12 * lump)); tone = 0.70 + 0.22 * c.noise(40, 2)
    c.put([tone, tone * 0.98, tone * 0.96], cov * 0.95); c.h = -0.20 * smooth(0, 1, bowl) + 0.055 * lip + 0.035 * earth * (1 + lump) + 0.012 * fine * np.maximum(film, earth) + 1.1 * h; c.ao = 1 - 0.35 * bowl - 0.25 * np.clip(nd.gaussian_filter(cov, 3 * SS) - cov, 0, 1); c.sm = np.full_like(c.r, 0.04); c.cov = np.clip(np.maximum.reduce([lip, smooth(0, 0.2, bowl), cov, earth * 0.8]), 0, 1); return c.done(1.5)
def star(c, v):
    """Hard floor: a star of soot, scoured pale in the middle, with chips broken out and scratches of the splinters."""
    q = c.r * c.ring((2, 3, 5, 7), 0.10); fine = c.noise(30, 4); lump = c.noise(8, 4); soot = rays(c, 100, 0.30, 1.05, 0.060, 0.9, 0.7); film = smooth(0.52, 0.06, q + 0.12 * lump + 0.05 * fine); g = 1 + 0.25 * fine
    c.put([0.23 * g, 0.225 * g, 0.22 * g], np.clip(1.0 * soot + 0.85 * film * np.clip(0.8 + 0.7 * lump, 0, 1.2), 0, 0.93)); pale = np.exp(-(q / 0.13) ** 2) * np.clip(0.55 + 0.9 * lump, 0, 1); c.put([0.80 * g, 0.79 * g, 0.78 * g], pale * 0.8); scratch = np.zeros_like(c.r)
    for _ in range(26): a = c.rng.uniform(0, 6.283); r0 = c.rng.uniform(0.15, 0.6); L = c.rng.uniform(0.05, 0.24); scratch = np.maximum(scratch, c.line([(np.cos(a) * r0, np.sin(a) * r0), (np.cos(a + 0.02) * (r0 + L), np.sin(a + 0.02) * (r0 + L))], c.rng.uniform(0.002, 0.006), 0.001))
    c.put([1.0, 0.99, 0.97], scratch * 0.75); cov, h = thrown(c, 150, 0.016); tone = 0.85 + 0.2 * fine; c.put([tone, tone, tone], cov * 0.9); fh, fe = c.facets(60); pit = smooth(0.17, 0.05, q + 0.05 * lump); c.h = (0.05 * fh - 0.10) * pit - 0.05 * scratch + 0.9 * h; c.ao = 1 - 0.35 * pit; c.sm = np.full_like(c.r, 0.05); c.cov = np.clip(np.maximum.reduce([soot, film, cov, scratch]), 0, 1); return c.done(1.4)

def atlas(name, n, grid, jobs, only=None):
    A = [np.zeros((n * grid, n * grid, k)) for k in (4, 3, 4)]; A[1][...] = (0.5, 0.5, 1)
    if only: A = [np.asarray(Image.open(f'{OUT}/T_Decal{name}_{s}.png')).astype(float) / 255 for s in ('BC', 'N', 'MAS')]
    for i, (cls, fn, v) in enumerate(jobs):
        if only and fn.__name__ not in only: continue
        out = fn(cls(n, 1000 + i * 7), v); r, c = divmod(i, grid); k = slice(r * n, (r + 1) * n), slice(c * n, (c + 1) * n)
        for t, o in zip(A, out): t[k] = o
    for t, s in zip(A, ('BC', 'N', 'MAS')): Image.fromarray((np.clip(t, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f'{OUT}/T_Decal{name}_{s}.png', optimize=True)
    print(name, 'done')
if __name__ == '__main__':
    only = sys.argv[1:]; jobs = [(Blood, spray, v) for v in range(4)] + [(Blood, splat, v) for v in range(4)] + [(Blood, spatter, v) for v in range(4)] + [(Cell, crater, 0), (Cell, crater, 1), (Cell, star, 0), (Cell, star, 1)]
    if not only or set(only) & set(SETS): atlas('Impact', 256, 8, [(Cell, globals()[s], v) for s in SETS for v in range(4)], only)
    if not only or set(only) - set(SETS): atlas('Splat', 512, 4, jobs, only)
