"""Draws the nine camo patterns: tileable, our own, from noise and strokes only.
  <scratchpad>/venv/bin/python -I Tools/weapons/camos.py [woodland gold ...]      -> Assets/Game/Weapons/Resources/Camos/<id>.png
RGB = paint. A = what the paint is like up close: chips and scratches (high goes first), the weave of the carbon, the depth of the engraving. One tile is as many centimetres as GunPaint says."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw

N = 1024
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Weapons', 'Resources', 'Camos')
F = np.fft.fftfreq(N) * N; FX, FY = np.meshgrid(F, F)
Y, X = np.mgrid[0:N, 0:N].astype(np.float32)

def noise(seed, freq, wide=1.0, band=0.45):
    """Seamless noise with about `freq` blobs across the tile, stretched sideways by `wide` (below 1: upright). Mean 0, deviation 1."""
    f = np.hypot(FX * wide, FY) / freq; g = np.exp(-(np.log(np.maximum(f, 1e-3)) / band) ** 2 / 2); g[0, 0] = 0
    n = np.fft.ifft2(np.fft.fft2(np.random.default_rng(seed).normal(size=(N, N))) * g).real; return n / n.std()

def fbm(seed, freq, octaves=4, gain=0.5, wide=1.0): n = sum(gain ** i * noise(seed + 97 * i, freq * 2 ** i, wide) for i in range(octaves)); return n / n.std()

def at(a, x, y):
    """Reads a tile at shifted places, wrapping round."""
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int); fx = x - x0; fy = y - y0; g = lambda i, j: a[(y0 + j) % N, (x0 + i) % N]
    if a.ndim == 3: fx = fx[..., None]; fy = fy[..., None]
    return (g(0, 0) * (1 - fx) + g(1, 0) * fx) * (1 - fy) + (g(0, 1) * (1 - fx) + g(1, 1) * fx) * fy

def ragged(a, seed, px, freq=26): return at(a, X + px * noise(seed, freq), Y + px * noise(seed + 1, freq))

def cover(f, share, soft=1.6):
    """1 where f is among its highest `share`, with an edge `soft` pixels wide."""
    t = np.quantile(f, 1 - share); gy, gx = np.gradient(f); return np.clip(0.5 + (f - t) / ((np.hypot(gx, gy) + 0.15 * np.hypot(gx, gy).mean()) * soft), 0, 1)

def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float) / 255
def lay(img, mask, colour): return img + (rgb(colour) - img) * mask[..., None]
def flat(colour): return np.broadcast_to(rgb(colour), (N, N, 3)).copy()

def lines(seed, count, length, bend, width, scale=2):
    """Thin seamless strokes, 0..1. For scratches and twigs."""
    r = np.random.default_rng(seed); im = Image.new('L', (N * scale, N * scale)); d = ImageDraw.Draw(im)
    for _ in range(count):
        p = r.uniform(0, N, 2); a = r.uniform(0, 2 * np.pi); n = max(2, int(r.uniform(0.4, 1) * length / 12)); pts = [p]
        for _ in range(n): a += r.normal() * bend; pts.append(pts[-1] + 12 * np.array([np.cos(a), np.sin(a)]))
        tone = int(r.uniform(110, 255)); w = max(1, int(round(r.uniform(0.6, 1.3) * width * scale)))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N): d.line([((x + ox) * scale, (y + oy) * scale) for x, y in pts], fill=tone, width=w, joint='curve')
    return np.asarray(im.resize((N, N), Image.LANCZOS), float) / 255

def chips(seed):
    """Where paint goes first: small flakes, a few scratches."""
    return np.clip(np.maximum(0.5 + 0.16 * fbm(seed, 22, 4, 0.75), lines(seed + 5, 46, 90, 0.05, 0.8)), 0, 1)

def dusty(img, seed, k=0.05): return img * (1 + k * fbm(seed, 7, 5, 0.7))[..., None]

# ---- the nine

def woodland():
    img = flat('465a37'); img = lay(img, cover(ragged(fbm(1, 3.4, 3, 0.36, 1.5), 11, 8), 0.33), '80785a'); img = lay(img, cover(ragged(fbm(2, 3.4, 3, 0.36, 1.5), 21, 8), 0.31), '46362a')
    twig = ragged(fbm(3, 5.5, 3, 0.42, 2.2) + 0.45 * noise(4, 3), 31, 9); return dusty(lay(img, cover(twig, 0.17), '1b1c19'), 8), chips(100)

def desert():
    img = flat('b09a74'); img = lay(img, cover(ragged(fbm(41, 3.2, 3, 0.36, 2.0), 42, 8), 0.36), 'c4b28d'); img = lay(img, cover(ragged(fbm(43, 3.4, 3, 0.38, 2.1), 44, 8), 0.28), '86684a')
    spot = ragged(fbm(45, 7, 2, 0.35, 2.2), 46, 6); return dusty(lay(img, cover(spot, 0.06), '54402f'), 48), chips(140)

def urban():
    """Splinters: straight-edged shards in four greys."""
    r = np.random.default_rng(51); n = 74; p = r.uniform(0, N, (n, 2)); ang = r.choice([0.5, -0.62, 1.2], n) + r.normal(0, .12, n); tone = r.choice(4, n, p=[.32, .27, .22, .19]); best = np.full((N, N), 1e9); who = np.zeros((N, N), int)
    for i in range(n):
        dx = (X - p[i, 0] + N / 2) % N - N / 2; dy = (Y - p[i, 1] + N / 2) % N - N / 2; d = np.abs(dx * np.cos(ang[i]) + dy * np.sin(ang[i])) + 2.3 * np.abs(-dx * np.sin(ang[i]) + dy * np.cos(ang[i])); hit = d < best; best[hit] = d[hit]; who[hit] = i
    pal = np.stack([rgb(c) for c in ('7f8387', '565b60', '2a2c2f', 'a4a8aa')]); img = pal[tone[who]]
    k = np.fft.ifft2(np.fft.fft2(img, axes=(0, 1)) * np.exp(-(FX ** 2 + FY ** 2) / (2 * 260.0 ** 2))[..., None], axes=(0, 1)).real; return dusty(np.clip(k, 0, 1), 58), chips(150)

def tiger():
    """Stripes across the gun, tapering out from above and below."""
    img = flat('86683c'); img = lay(img, cover(ragged(fbm(61, 3.4, 3, 0.45, 0.7), 62, 6), 0.40, 40), 'a5854f'); img = lay(img, cover(ragged(fbm(63, 4, 3, 0.45, 0.6), 64, 6), 0.22, 14), '56482c')
    bend = 0.75 * noise(65, 2.4) + 0.33 * noise(66, 6); s = np.cos(2 * np.pi * (7 * X / N + 0.9 * np.sin(2 * np.pi * Y / N) * 0.25) + bend * 1.6); f = ragged(s + 0.62 * noise(67, 3.4, 0.7) + 0.2 * noise(68, 11), 69, 4)
    return dusty(lay(img, cover(f, 0.37), '161512'), 59), chips(160)

def winter():
    img = flat('c3c8ca'); img = lay(img, cover(ragged(fbm(71, 3.0, 3, 0.4, 1.4), 72, 9), 0.34, 7), '9aa3a9'); img = lay(img, cover(ragged(fbm(73, 4.2, 3, 0.4, 1.8), 74, 8), 0.13, 3), '626c73')
    twig = np.clip(lines(75, 26, 460, 0.26, 6) * 1.6, 0, 1) * cover(noise(76, 9), 0.8, 3); return dusty(lay(img, twig, '30353a'), 78, .06), chips(170)

def digital():
    """Squares of 8 and 16 pixels, the way printed uniforms do it."""
    def grid(f, px): m = N // px; return np.repeat(np.repeat(f.reshape(m, px, m, px).mean((1, 3)), px, 0), px, 1)
    def layer(seed, share): f = grid(fbm(seed, 6, 3, 0.62, 0.7), 8) + 0.55 * grid(noise(seed + 3, 30), 16) * 0.7 + 0.38 * grid(noise(seed + 5, 64), 8); return (f > np.quantile(f, 1 - share)).astype(float)
    img = flat('55616b'); img = lay(img, layer(81, .33), '2b353e'); img = lay(img, layer(82, .23), '87939b'); img = lay(img, layer(83, .15), '11161a'); return dusty(img, 88, .04), chips(180)

def carbon():
    """2 x 2 twill, threads 16 pixels wide. A = height, so light plays over the threads."""
    w = 16; i, j = (X // w).astype(int), (Y // w).astype(int); up = (i + j) % 4 < 2; u = (X % w + .5) / w * 2 - 1; v = (Y % w + .5) / w * 2 - 1
    run = ((X + Y) / w) % 4                                              # where along its float a thread is
    across = np.where(up, u, v); hair = np.where(up, noise(91, 300, .06), noise(92, 300, 16)); round_ = np.sqrt(np.clip(1 - 0.86 * across ** 2, 0, 1)); h = 0.25 + 0.6 * round_ + 0.035 * hair
    tone = np.where(up, 0.115, 0.072) * (0.72 + 0.4 * round_) * (1 + 0.10 * hair); return tone[..., None] * np.array([0.97, 1, 1.05]), np.clip(h, 0, 1)

def rust():
    """Eaten steel: dark scale, orange bloom, pits, and runs where water went down."""
    big = fbm(101, 4, 6, 0.62); run = fbm(102, 6, 4, 0.6, 0.2); fine = fbm(103, 60, 3, 0.8); t = np.clip(0.5 + 0.20 * big + 0.10 * run + 0.09 * fine, 0, 1)[..., None]
    stops = [(0, '1f1613'), (.3, '3a231a'), (.5, '5e3520'), (.68, '7f4a28'), (.85, '9a6236'), (1, 'a9773f')]; img = np.zeros((N, N, 3))
    for (a, ca), (b, cb) in zip(stops, stops[1:]): k = np.clip((t - a) / (b - a), 0, 1); img = np.where(t >= a, rgb(ca) + (rgb(cb) - rgb(ca)) * k, img)
    pit = cover(noise(104, 46) + 0.7 * noise(105, 9), 0.09, 3); steel = cover(ragged(fbm(106, 5, 4, .6), 107, 9), 0.13, 7); img = lay(img, pit * .75, '140e0c'); img = lay(img, steel * .85, '35322f')
    return img, np.clip(0.5 + 0.13 * fine + 0.10 * big - 0.38 * pit + 0.25 * steel, 0, 1)

def wrapped(a): return (a + N / 2) % N - N / 2

def nearest(mask):
    """On a small wrapped grid: how far each pixel is from the mask, and where it is nearest (jump flooding)."""
    n = len(mask); yy, xx = np.mgrid[0:n, 0:n]; bx = np.where(mask, xx, -9999.); by = np.where(mask, yy, -9999.); best = np.where(mask, 0, 1e9); step = n // 2
    while step:
        for s in [(i, j) for i in (-step, 0, step) for j in (-step, 0, step)]:
            x = np.roll(bx, s, (0, 1)); y = np.roll(by, s, (0, 1)); far = np.where(x < -999, 1e9, ((xx - x + n / 2) % n - n / 2) ** 2 + ((yy - y + n / 2) % n - n / 2) ** 2); m = far < best; best = np.where(m, far, best); bx = np.where(m, x, bx); by = np.where(m, y, by)
        step //= 2
    return np.sqrt(best), bx, by

def gold():
    """Old gold in relief: about a hundred scrolls of acanthus of every size, packed edge to edge, leaves in every gap, on a cut-away, punched ground.
    No dots, no ring that closes, no two alike side by side and no rows: round things in pairs over a curve look like faces. A = how much is left standing, 0 = bottom of the cut."""
    s = 3; r = np.random.default_rng(11); im = Image.new('L', (N * s, N * s)); d = ImageDraw.Draw(im); spin = lambda: 1 if r.random() < .5 else -1
    def ribbon(p, w, tone=255, gap=2.4):                                  # a band along p, w wide, with a cut round it where it lies over others
        t = np.gradient(p, axis=0); n = np.stack([-t[:, 1], t[:, 0]], 1) / np.maximum(np.hypot(*t.T), 1e-6)[:, None]; w = np.broadcast_to(np.asarray(w, float), len(p))[:, None] / 2; reach = w.max() + gap
        for o in [np.array([x, y]) for x in (-N, 0, N) for y in (-N, 0, N)]:
            if (p.max(0) + reach + o < 0).any() or (p.min(0) - reach + o > N).any(): continue
            if gap:
                d.polygon([tuple(q) for q in (np.concatenate([p + n * (w + gap), (p - n * (w + gap))[::-1]]) + o) * s], fill=0)
                for e in (0, -1): k = (w[e, 0] + gap) * s; x, y = (p[e] + o) * s; d.ellipse([x - k, y - k, x + k, y + k], fill=0)
            d.polygon([tuple(q) for q in (np.concatenate([p + n * w, (p - n * w)[::-1]]) + o) * s], fill=tone)
    def leaf(p, a, l, hand, fat, bend):                                   # a lobe of acanthus: swells, bends over at the tip, two shading cuts on its hollow side
        q = np.linspace(0, 1, 22); ang = a + hand * bend * q ** 1.8; c = p + np.concatenate([[[0, 0]], np.cumsum(l / 21 * np.stack([np.cos(ang), np.sin(ang)], 1)[:-1], 0)]); w = l * fat * np.sin(np.pi * q ** 0.62) ** 0.9 * (1 - 0.25 * q) + l * 0.05 * (1 - q); n = np.stack([-np.sin(ang), np.cos(ang)], 1) * hand; ribbon(c, np.maximum(w, 0.8))
        for side, b, e in ((0.04, 2, 17), (0.27, 5, 13))[:2 if l * fat > 9 else 1]: k = np.sin(np.linspace(0.15, np.pi - 0.2, e - b)); ribbon(c[b:e] + n[b:e] * (w[b:e] * side)[:, None], 0.5 + min(2.2, l * 0.045) * k, 70, 0)
    packed = []
    for R in np.concatenate([np.linspace(86, 60, 16), np.linspace(58, 40, 30), np.linspace(38, 25, 60)]):                                         # big ones first
        for p in r.uniform(0, N, (900, 2)):
            if all(np.hypot(*wrapped(p - q)) > R + k for q, k in packed): packed.append((p, R)); break
    def along(c, R, h, a, th): k = R * 0.94 * np.exp(np.where(th < 0, 0.22 * th ** 2 - 0.15 * th, -0.15 * th)); return c + np.stack([np.cos(a + h * th), np.sin(a + h * th)], 1) * k[:, None]
    scrolls = []
    for i in r.permutation(len(packed)):                                  # every stem comes from under one of the two nearest scrolls
        c, R = packed[i]; q = sorted((x for j, x in enumerate(packed) if j != i), key=lambda x: np.hypot(*wrapped(c - x[0])) - x[1])[r.integers(0, 2)][0]; h = spin(); to = wrapped(q - c); scrolls.append((c, R, h, np.arctan2(to[1], to[0]) + h * 1.15))
    for c, R, h, a in scrolls: ribbon(along(c, R, h, a, np.linspace(-1.35, 0.1, 40)), 0.165 * R * np.linspace(.7, 1, 40))
    for c, R, h, a in scrolls:
        end = 2 * np.pi * r.uniform(0.92, 1.06); th = np.linspace(-0.25, end, 130); p = along(c, R, h, a, th); t = np.gradient(p, axis=0); ang = np.arctan2(t[:, 1], t[:, 0])
        for q in np.linspace(0.05, end * 0.8, 9 if R > 58 else 7 if R > 38 else 6)[::-1]: i = int(np.searchsorted(th, q)); leaf(p[i], ang[i] + h * 0.58, R * 0.8 * np.exp(-0.15 * q), h, 0.56, 1.35)
        ribbon(p, R * 0.17 * np.exp(-0.09 * np.maximum(th, 0)), gap=2.0); leaf(p[-1], ang[-1], R * 0.5, h, 0.62, 2.3)
    m = N // 2; yy, xx = np.ogrid[0:m, 0:m]
    for _ in range(14):                                                   # what is still empty gets a leaf of its size, growing out of whatever stands nearest
        away, bx, by = nearest(np.asarray(im.resize((m, m), Image.BOX)) > 90); taken = np.zeros((m, m), bool)
        for f in np.argsort(-away, axis=None)[:60000:7]:
            y, x = divmod(int(f), m); g = away[y, x]
            if g < 3.6: break
            if taken[y, x]: continue
            taken |= ((xx - x + m / 2) % m - m / 2) ** 2 + ((yy - y + m / 2) % m - m / 2) ** 2 < (g * 4.2 + 10) ** 2; p = np.array([x, y], float) * 2; v = wrapped(p - 2 * np.array([bx[y, x], by[y, x]])); h = spin(); leaf(p - v * 1.05, np.arctan2(v[1], v[0]) - h * 0.55, g * 4.6, h, 0.6, 1.5)
    up = np.asarray(im.resize((N, N), Image.LANCZOS), float) / 255; dome = np.clip(np.fft.ifft2(np.fft.fft2(up) * np.exp(-(FX ** 2 + FY ** 2) * (2 * np.pi * 3.2 / N) ** 2 / 2)).real, 0, 1) ** 1.5; punched = cover(noise(115, 230, band=.18), 0.42, 1.4); brushed = noise(111, 200, 9)
    metal = rgb('e2ae42') * (1 + 0.03 * fbm(112, 5, 5, .6) + 0.015 * brushed)[..., None] * (0.88 + 0.12 * dome)[..., None]; ground = lay(flat('321a06'), punched, '7a4a14'); return ground + (metal - ground) * up[..., None], np.clip(0.10 + 0.10 * punched * (1 - up) + up * (0.46 + 0.36 * dome + 0.02 * brushed), 0, 1)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); every = dict(woodland=woodland, desert=desert, urban=urban, tiger=tiger, winter=winter, digital=digital, carbon=carbon, rust=rust, gold=gold)
    for name in sys.argv[1:] or every:
        img, a = every[name](); px = np.dstack([np.clip(img, 0, 1), a]); Image.fromarray((px * 255 + 0.5).astype(np.uint8), 'RGBA').save(f'{OUT}/{name}.png', optimize=True); print(f'[HS] camo {name}: mean {img.mean((0, 1)).round(3)}')
