"""The Gardener's roots: three tangles that break out of the ground (a claw, a knot, an arch), forked, knotted, with broken ends, earth and snow on them, and the ring of torn earth they leave.
  python roots.py            the pictures: bark (Poly Haven, CC0), earth, snow and split wood on one sheet, relief and all
  Blender -b --factory-startup --disable-autoexec -P roots.py      the shapes, SM_Boss_Root.fbx
Then in Unity: Hardscope.EditorTools.BuildZmArt.Roots. One metre wide and one high like the danger they mean; ZmRoots stretches them to 1.7 m, so here everything is drawn that much flatter.
The sheet, v from below: 0 to 0.74 bark once around by two metres of length, above it earth (u 0 to 0.5), snow (0.5 to 0.8), split wood (0.8 to 1)."""
import os, sys, math
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); OUT = ROOT + '/Assets/Game/Zombies/Art/Boss_Root'
BARK, LONG, HIGH = 0.74, 2.0, 1.7
BLOCK = dict(earth=(0.02, 0.77, 0.48, 0.98), snow=(0.52, 0.77, 0.78, 0.98), wood=(0.82, 0.77, 0.98, 0.98))

# ------------------------------------------------------------------ pictures
def pictures():
    sys.path.insert(0, ROOT + '/Tools'); from where import WORK; from PIL import Image; from scipy import ndimage as nd
    S = 1024; yy, xx = np.mgrid[0:S, 0:S] / S; v = 1 - yy; u = xx
    def noise(cells, seed, stretch=(1, 1)):
        """Smooth noise that repeats at the borders, 0 to 1."""
        r = np.random.default_rng(seed); a = r.random((max(2, int(cells * stretch[1])), max(2, int(cells * stretch[0])))); a = np.tile(a, (3, 3)); z = nd.zoom(a, (3 * S / a.shape[0], 3 * S / a.shape[1]), order=3)[S:2 * S, S:2 * S]; return np.clip((z - z.min()) / (z.max() - z.min()), 0, 1)
    def fbm(cells, seed, n=5, stretch=(1, 1)): return sum(noise(cells * 2 ** i, seed + i, stretch) * 0.5 ** i for i in range(n)) / sum(0.5 ** i for i in range(n))
    step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
    P = WORK + '/raw/polyhaven/tex/bark_brown_02/'; load = lambda f, m: np.asarray(Image.open(P + f).convert(m).resize((S, S), Image.LANCZOS)).astype(float)
    diff = load('diff.jpg', 'RGB') / 255; disp = np.asarray(Image.open(P + 'disp.png')).astype(float); disp = disp[..., 0] if disp.ndim > 2 else disp; disp = nd.zoom(disp, S / disp.shape[0], order=1); disp = (disp - disp.min()) / (disp.max() - disp.min())
    # once around a root is half the width of that trunk, there and back again, so that it closes
    ix = (np.abs(2 * ((u + 0.03 * (fbm(4, 40, 3) - 0.5)) % 1) - 1) * (S * 0.5 - 1)).astype(int) + int(S * 0.29); iy = (yy * S).astype(int); ix %= S; bark = diff[iy, ix]; rise = disp[iy, ix]
    rise = rise - nd.gaussian_filter(rise, S / 34, mode='wrap'); rise = np.clip(0.5 + rise * 2.4, 0, 1); grey = bark.mean(-1, keepdims=True); tone = np.clip((grey - 0.10) / 0.42, 0, 1)
    col = np.array([0.050, 0.034, 0.022]) * (1 - tone) + np.array([0.46, 0.37, 0.28]) * tone; col = col * (0.72 + 0.56 * fbm(5, 50, 4)[..., None]) * (0.45 + 0.75 * rise[..., None]) * np.array([0.74, 0.70, 0.66])      # wet: it was in the ground a second ago
    h = rise * 0.9 + 0.10 * fbm(60, 60, 3, (1, 0.25)); smooth = 0.16 + 0.22 * step(0.55, 0.8, fbm(6, 70, 4)); ao = np.clip(0.35 + 0.8 * rise, 0, 1)
    # earth
    clod = np.abs(fbm(26, 80, 5) * 2 - 1); clod = 1 - clod; crumb = fbm(120, 90, 3); eh = 0.65 * clod + 0.35 * crumb; earth = np.array([0.026, 0.018, 0.012]) * (1 - eh[..., None]) + np.array([0.118, 0.080, 0.052]) * eh[..., None]; stones = step(0.84, 0.88, noise(90, 95)); earth = earth * (1 - stones[..., None] * 0.6) + np.array([0.36, 0.34, 0.31]) * stones[..., None] * 0.6
    # the foot of every root is crusted with it, the deep places first
    foot = step(0.30, 0.05, v / BARK + 0.24 * (fbm(9, 100, 4) - 0.5) + 0.10 * (rise - 0.5)); col = col * (1 - foot[..., None]) + earth * foot[..., None]; h = h * (1 - foot * 0.75) + foot * (0.35 + 0.45 * eh); smooth = smooth * (1 - foot) + 0.10 * foot; ao = ao * (1 - foot) + (0.45 + 0.55 * eh) * foot
    soil = 0.75 * step(0.50, 0.66, fbm(7, 105, 5) + 0.20 * (0.5 - rise)) * (1 - foot); col = col * (1 - soil[..., None]) + earth * soil[..., None]; h = h * (1 - 0.5 * soil) + 0.5 * soil * (0.30 + 0.5 * eh); smooth = smooth * (1 - soil) + 0.10 * soil      # and earth sticks to it in patches, first in the grooves
    # hoar frost on what stands out, a little
    frost = 0.34 * step(0.62, 0.82, fbm(8, 110, 5)) * step(0.55, 0.85, rise) * step(0.25, 0.5, v / BARK); col = col * (1 - frost[..., None]) + np.array([0.74, 0.79, 0.86]) * frost[..., None]
    snow_h = np.clip(0.5 + 1.5 * (0.45 * fbm(26, 120, 4) + 0.35 * fbm(90, 125, 3) + 0.20 * noise(330, 128) - 0.5), 0, 1); snow = np.array([0.150, 0.180, 0.240]) * (1 - snow_h[..., None]) + np.array([0.460, 0.500, 0.560]) * snow_h[..., None]; grit = step(0.66, 0.78, fbm(60, 130, 3)); snow = snow * (1 - 0.55 * grit[..., None]) + earth * 0.55 * grit[..., None]
    grain = fbm(8, 140, 5, (9, 0.6)); wood = np.array([0.30, 0.19, 0.10]) * (1 - grain[..., None]) + np.array([0.70, 0.54, 0.35]) * grain[..., None]
    def put(m, c, hh, s, a): nonlocal col, h, smooth, ao; m3 = m[..., None]; col = col * (1 - m3) + c * m3; h = h * (1 - m) + hh * m; smooth = smooth * (1 - m) + s * m; ao = ao * (1 - m) + a * m
    top = (v > BARK + 0.01).astype(float); put(top * (u < 0.5), earth, 0.2 + 0.8 * eh, 0.10, 0.40 + 0.6 * eh); put(top * ((u >= 0.5) & (u < 0.8)), snow, 0.10 + 0.80 * snow_h, 0.20, 0.55 + 0.45 * snow_h); put(top * (u >= 0.8), wood, 0.7 * grain, 0.16, 0.5 + 0.5 * grain)
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 2.8; gy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * 2.8; n = np.stack([-gx, -gy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    os.makedirs(OUT, exist_ok=True); to = lambda a: (np.clip(a, 0, 1) * 255 + 0.5).astype('u1'); srgb = lambda c: np.where(c <= 0.0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, 1) ** (1 / 2.4) - 0.055)
    small = Image.fromarray; small(to(srgb(col))).save(OUT + '/T_Boss_Root_BC.jpg', quality=93); small(to(n * 0.5 + 0.5)).save(OUT + '/T_Boss_Root_N.png', optimize=True); small(to(np.dstack([0 * ao, ao, 0 * ao, smooth]))).save(OUT + '/T_Boss_Root_MAS.png', optimize=True); print('pictures', OUT)

# ------------------------------------------------------------------ shapes. x, z on the ground, y up
class Mesh:
    def __init__(s): s.v, s.uv, s.f = [], [], []
    def add(s, v, uv, f): n = len(s.v); s.v += [tuple(p) for p in v]; s.uv += [tuple(p) for p in uv]; s.f += [tuple(i + n for i in q) for q in f]
def norm(a): return a / max(1e-9, np.linalg.norm(a))
def spline(p, n):
    """Through all points, evenly spaced along the way."""
    p = np.asarray(p, float); q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(q) - 2):
        for t in np.linspace(0, 1, 24, endpoint=False): a, b, c, d = q[i - 1:i + 3]; out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.array(out + [p[-1]]); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(out, axis=0), axis=1))]; return np.stack([np.interp(np.linspace(0, s[-1], n), s, out[:, k]) for k in range(3)], 1), s[-1]
def even(a, times=1):
    """The same noise, a little calmer from one to the next."""
    for _ in range(times): b = np.r_[a[:1], a, a[-1:]]; a = (b[:-2] + 2 * b[1:-1] + b[2:]) / 4
    return a
def frames(p):
    t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); up = np.array([0, 0, 1.0]) if abs(t[0][1]) > 0.9 else np.array([0, 1.0, 0]); a = norm(np.cross(up, t[0])); A = [a]
    for i in range(1, len(p)): a = A[-1] - t[i] * np.dot(A[-1], t[i]); A.append(norm(a))
    A = np.array(A); return t, A, np.cross(t, A)

def strand(m, r, pts, thick, thin=0.42, sides=10, broken=True, snow=None, gap=0.0, foot=0.0):
    """One root along these points, from thick to thin times that. Not round: flattened, twisted, with ridges and knots. broken: it ends in splinters."""
    gap = gap or (0.042 if thick > 0.045 else 0.060); rough = np.asarray(pts, float); rough[1:-1] += r.normal(0, 0.032 + 0.28 * thick, (len(rough) - 2, 3)); way, long_ = spline(rough, 60)
    for _ in range(4): way[1:-1] = (way[:-2] + 2 * way[1:-1] + way[2:]) / 4      # bent, not folded
    n = max(5, int(long_ / gap)); p, long_ = spline(way[::3] if (len(way) - 1) % 3 == 0 else np.vstack([way[::3], way[-1:]]), n); t, A, B = frames(p); s = np.linspace(0, 1, n)
    rad = thick * (1 - (1 - thin) * s ** 0.85); [rad.__imul__(1 + k * np.exp(-((s - c) / w) ** 2)) for c, k, w in [(r.uniform(0.12, 0.9), r.uniform(0.15, 0.42), r.uniform(0.03, 0.07)) for _ in range(1 + int(long_ * 1.3))]]; rad = rad * (1 + even(r.normal(0, 0.055, n))); th = np.arange(sides + 1) / sides * 2 * np.pi; f1, f2, tw, tw2 = r.uniform(0, 6.3, 2).tolist() + r.uniform(-4, 4, 2).tolist(); ridge = r.integers(3, 6); u0 = r.random(); v0 = foot
    V, U = [], []
    for i in range(n):
        shape = 1 + 0.18 * np.cos(2 * th + f1 + tw * s[i]) + 0.13 * np.cos(ridge * th + f2 + tw2 * s[i]) + (0.05 * np.cos(th * 5 + 9 * s[i]) if sides > 7 else 0); q = p[i] + (A[i] * np.cos(th)[:, None] + B[i] * np.sin(th)[:, None]) * (rad[i] * shape)[:, None]
        if broken and i == n - 1: j = r.uniform(0, 0.7, sides + 1) ** 2 * thick * 2.6; j[-1] = j[0]; q = q * 1.0 + t[i] * j[:, None]
        V.append(q); U.append(np.stack([u0 + th / (2 * np.pi), np.full(sides + 1, min(BARK - 0.01, BARK * (v0 + s[i] * long_) / LONG))], 1))
    V = np.concatenate(V); U = np.concatenate(U); F = [(i * (sides + 1) + k, i * (sides + 1) + k + 1, (i + 1) * (sides + 1) + k + 1, (i + 1) * (sides + 1) + k) for i in range(n - 1) for k in range(sides)]; m.add(V, U, F)
    # the end: split wood, a little hollow, or a cap
    x0, y0, x1, y1 = BLOCK['wood'] if broken else BLOCK['earth']; ring = V[-(sides + 1):]; mid = p[-1] - t[-1] * (thick * 0.25 if broken else 0); m.add(np.vstack([ring, mid]), [(x0 + (0.5 + 0.45 * math.cos(a)) * (x1 - x0), y0 + (0.5 + 0.45 * math.sin(a)) * (y1 - y0)) for a in th] + [((x0 + x1) / 2, (y0 + y1) / 2)], [(k, k + 1, sides + 1) for k in range(sides)])
    if snow is not None:
        snowed(m, r, p, t, rad, snow)
        for _ in range(1 + int(long_ * 2.2)): k = int(r.integers(1, max(2, int(n * 0.75)))); a = r.uniform(0, 6.3); lump(m, r, p[k] + (A[k] * math.cos(a) + B[k] * math.sin(a)) * rad[k] * 1.02, r.uniform(0.012, 0.034))      # earth that came up with it
    return p, t, rad

def snowed(m, r, p, t, rad, share):
    """Snow it has lifted with it: crusts along the back of what runs level enough. Lumpy, and thin at the rim, where it goes under the bark, so that no edge is straight: one stands with one's eyes half a metre from it."""
    lie = (np.abs(t[:, 1]) < 0.66) & (p[:, 1] > 0.22); i = 0; x0, y0, x1, y1 = BLOCK['snow']; X = 11
    while i < len(p):
        if not lie[i]: i += 1; continue
        j = i
        while j < len(p) and lie[j]: j += 1
        at, i = i, j
        while j - at >= 3:
            e = min(j, at + int(r.integers(4, 9))); a0, a1 = at, e - 1; at = e + int(r.integers(1, 5))
            if a1 - a0 < 2 or r.random() > share * 0.85: continue
            n = (a1 - a0) * 2 + 1; f = np.linspace(a0, a1, n); q = np.stack([np.interp(f, np.arange(len(p)), p[:, c]) for c in range(3)], 1); w = np.interp(f, np.arange(len(p)), rad); tt = np.stack([np.interp(f, np.arange(len(p)), t[:, c]) for c in range(3)], 1); ends = np.clip(np.minimum(np.arange(n), n - 1 - np.arange(n)) / 2.6, 0, 1) ** 0.7; x = np.linspace(-1, 1, X); wave = r.normal(0, 1, (n + 2, X + 2)); wave = (wave[:-2, 1:-1] + wave[2:, 1:-1] + wave[1:-1, :-2] + wave[1:-1, 2:]) * 0.18 + wave[1:-1, 1:-1] * 0.42
            lean = r.uniform(-0.25, 0.25) + np.cumsum(r.normal(0, 0.07, n)); half = [r.uniform(0.55, 1.0) * (0.45 + 0.55 * ends) * np.clip(1 + even(r.normal(0, 0.42, n)), 0.35, 1.5) for _ in (0, 1)]; V, U = [], []; dv = r.uniform(0, 0.4); far = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]
            for k in range(n):
                side = norm(np.cross([0, 1, 0], tt[k])); up = norm(np.cross(tt[k], side)); out = np.where(x < 0, half[0][k], half[1][k]); th = lean[k] + x * out; body = np.clip(1 - np.abs(x) ** 2.4, 0, 1) * ends[k]; high = w[k] * (0.90 + 0.17 * body) + body * (0.016 + 0.013 * wave[k]); V.append(q[k] + side * (np.sin(th) * high)[:, None] + up * (np.cos(th) * high)[:, None])
                U.append(np.stack([x0 + (0.5 + x * out * w[k] / 0.26).clip(0.02, 0.98) * (x1 - x0), np.full(X, y0 + (0.02 + 0.96 * abs((dv + far[k] / 0.22) % 2 - 1)) * (y1 - y0))], 1))
            m.add(np.concatenate(V), np.concatenate(U), [(a * X + b, (a + 1) * X + b, (a + 1) * X + b + 1, a * X + b + 1) for a in range(n - 1) for b in range(X - 1)])
            for c in range(int(r.integers(3, 7))): k = int(r.integers(0, n)); side = norm(np.cross([0, 1, 0], tt[k])); up = norm(np.cross(tt[k], side)); a = r.uniform(-0.9, 0.9); lump(m, r, q[k] + (up * math.cos(a) + side * math.sin(a)) * w[k] * 1.03, r.uniform(0.007, 0.022), 'earth' if c % 2 else 'snow', 0.7)

def lump(m, r, c, size, block='earth', flat=0.75):
    """A clod."""
    g = (1 + 5 ** 0.5) / 2; v = np.array([(-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1)], float); v /= np.linalg.norm(v[0]); f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    q = v * r.uniform(0.72, 1.18, (12, 1)) * size * np.array([r.uniform(0.8, 1.25), flat, r.uniform(0.8, 1.25)]); a = r.uniform(0, 6.3); q = np.stack([q[:, 0] * math.cos(a) + q[:, 2] * math.sin(a), q[:, 1], q[:, 2] * math.cos(a) - q[:, 0] * math.sin(a)], 1) + np.asarray(c); x0, y0, x1, y1 = BLOCK[block]; o = r.uniform(0.2, 0.8, 2); uv = [(x0 + np.clip(o[0] + p[0] * 0.18, 0, 1) * (x1 - x0), y0 + np.clip(o[1] + (p[2] + p[1]) * 0.18, 0, 1) * (y1 - y0)) for p in v]; m.add(q, uv, [(a_, c_, b_) for a_, b_, c_ in f])

def pol(a, r, y): a = math.radians(a); return np.array([math.sin(a) * r, y, math.cos(a) * r])
def fork(m, r, p, t, rad, at, turn, long_, up=0.3, sides=7, snow=0.6):
    """A branch out of a strand, at this share of its length."""
    i = int(at * (len(p) - 1)); d = norm(t[i] + pol(turn, 0.95, up)); a = p[i]; b = a + d * long_ * 0.45 + r.normal(0, 0.03, 3); c = b + norm(d + pol(turn + r.uniform(-50, 50), 0.5, r.uniform(-0.2, 0.7))) * long_ * 0.55; return strand(m, r, [a, (a + b) / 2, b, (b + c) / 2, c], rad[i] * 0.72, 0.45, sides, True, snow, foot=0.7)
def hairs(m, r, p, t, rad, n):
    """Thin ones that hang from it."""
    for _ in range(n): i = r.integers(1, len(p) - 1); d = norm(np.r_[r.normal(0, 1), r.uniform(-0.9, 0.3), r.normal(0, 1)]); L = r.uniform(0.10, 0.28); a = p[i] + d * rad[i] * 0.6; strand(m, r, [a, a + d * L * 0.5 + r.normal(0, 0.02, 3), a + d * L + np.array([0, -L * 0.5, 0])], r.uniform(0.007, 0.013), 0.25, 4, False, None, 0.05, 0.9)
def dirt(m, r, feet):
    for q in feet:
        for _ in range(8): lump(m, r, q + np.r_[r.normal(0, 0.095), r.uniform(-0.01, 0.13), r.normal(0, 0.095)], r.uniform(0.025, 0.080))

def claw(r):
    """A hand that closes: five thick ones from around, bent over the middle."""
    m = Mesh(); feet = []
    for k in range(5):
        a = k * 72 + r.uniform(-14, 14); far = r.uniform(0.62, 0.84); high = r.uniform(1.25, 1.62) if k % 2 == 0 else r.uniform(0.85, 1.15); feet.append(pol(a, far, 0)); th = r.uniform(0.070, 0.105)
        p = strand(m, r, [pol(a, far * 0.85, -0.3), pol(a, far, 0), pol(a + 8, far * 1.04, high * 0.35), pol(a + 3, far * 0.86, high * 0.72), pol(a - 6, far * 0.50, high * 0.97), pol(a - 14, far * 0.12, high * r.uniform(0.80, 1.0))], th, 0.40, snow=0.9); fork(m, r, *p, r.uniform(0.45, 0.6), a + r.choice([-75, 75]), r.uniform(0.34, 0.55), 0.6); hairs(m, r, *p, 3)
        if k in (0, 3): fork(m, r, *p, 0.75, a + 170, r.uniform(0.25, 0.4), 0.5)
    for k in range(4): a = r.uniform(0, 360); f = r.uniform(0.25, 0.9); feet.append(pol(a, f, 0)); strand(m, r, [pol(a, f, -0.2), pol(a, f, 0.1), pol(a + 20, f * 0.9, 0.38), pol(a + 30, f * 0.7, r.uniform(0.5, 0.75))], r.uniform(0.026, 0.042), 0.35, 7, True, None, foot=0.1)
    dirt(m, r, feet); return m
def knot(r):
    """Three wound round each other that come apart on top, stumps around them."""
    m = Mesh(); feet = []
    for k in range(3):
        a = k * 120 + r.uniform(-10, 10); turn = 215; high = r.uniform(1.25, 1.65); feet.append(pol(a, 0.40, 0)); path = [pol(a - 30, 0.50, -0.3), pol(a, 0.40, 0)] + [pol(a + turn * u, 0.22 - 0.09 * math.sin(math.pi * u), high * (0.12 + 0.62 * u)) for u in (0.2, 0.45, 0.7, 0.95)] + [pol(a + turn + 25, 0.40, high * 0.92), pol(a + turn + 40, 0.66, high * r.uniform(0.86, 1.06))]
        p = strand(m, r, path, r.uniform(0.085, 0.115), 0.36, snow=0.9); hairs(m, r, *p, 4); fork(m, r, *p, 0.80, a + turn - 60, r.uniform(0.35, 0.5), 0.9); fork(m, r, *p, 0.62, a + turn + 160, r.uniform(0.25, 0.4), 0.2)
    for k in range(6): a = k * 60 + r.uniform(-18, 18); f = r.uniform(0.60, 0.88); high = r.uniform(0.30, 0.80); feet.append(pol(a, f, 0)); p = strand(m, r, [pol(a, f * 0.8, -0.25), pol(a, f, 0), pol(a + 8, f * 1.05, high * 0.5), pol(a + 14, f * 0.92, high)], r.uniform(0.042, 0.066), 0.52, 8, True, 0.8, foot=0.05); hairs(m, r, *p, 1)
    dirt(m, r, feet); return m
def arch(r):
    """Two that come up and go down again, and what stands between them."""
    m = Mesh(); feet = []
    for k, (a, high) in enumerate(((18, 1.18), (112, 0.80))):
        f = 0.80; b = a + 180 + r.uniform(-14, 14); feet += [pol(a, f, 0), pol(b, f, 0)]; p = strand(m, r, [pol(a, f, -0.3), pol(a, f, 0), pol(a + 5, f * 0.92, high * 0.55), pol(a + 16, f * 0.45, high * 0.96), pol(b + 80, 0.10, high), pol(b - 14, f * 0.50, high * 0.86), pol(b - 4, f * 0.90, high * 0.46), pol(b, f, 0), pol(b, f, -0.3)], (0.088, 0.070)[k], 0.80, snow=0.9); hairs(m, r, *p, 6)
        fork(m, r, *p, 0.40, a + 90, r.uniform(0.45, 0.6), 1.3); fork(m, r, *p, 0.60, a - 70, r.uniform(0.35, 0.5), 1.2)
    for k in range(5): a = k * 72 + 40 + r.uniform(-16, 16); f = r.uniform(0.35, 0.80); high = r.uniform(0.7, 1.6) if k < 3 else r.uniform(0.35, 0.6); feet.append(pol(a, f, 0)); p = strand(m, r, [pol(a, f * 0.7, -0.25), pol(a, f, 0), pol(a + 10, f * 1.02, high * 0.4), pol(a - 6, f * 0.92, high * 0.75), pol(a + 4, f * 1.02, high)], r.uniform(0.05, 0.082), 0.40, 9, True, 0.8, foot=0.05); hairs(m, r, *p, 2); high > 0.9 and fork(m, r, *p, 0.6, a + 120, 0.36, 0.5)
    dirt(m, r, feet); return m
def ring(r):
    """Torn earth: the ground burst open, a crumbled wall of clods and pieces of the snow's crust around the place; the middle is high enough that the lawn's uneven snow does not lie in it. Its rim goes under the floor, so nothing shows where it ends."""
    m = Mesh(); n = 104; R = [0.0, 0.18, 0.34, 0.46, 0.54, 0.61, 0.68, 0.75, 0.83, 0.92, 1.06]; H = [0.070, 0.066, 0.072, 0.088, 0.112, 0.134, 0.136, 0.110, 0.074, 0.028, -0.06]; x0, y0, x1, y1 = BLOCK['earth']; A = np.arange(n) / n * 2 * np.pi; V, U = [], []
    loop = lambda size, times: (lambda a: [a := (np.roll(a, 1) + 2 * a + np.roll(a, -1)) / 4 for _ in range(times)][-1])(r.normal(0, size, n)); fold = lambda a: abs((a / 0.55) % 2 - 1)
    w = 1 + 0.30 * np.array([math.sin(3 * a + 1) * 0.45 + math.sin(5 * a + 2.2) * 0.35 + math.sin(9 * a) * 0.3 for a in A]) + loop(0.16, 4) + loop(0.05, 1)
    for i, (q, h) in enumerate(zip(R, H)):
        torn = np.clip(1 + loop(0.9, 3) + loop(0.35, 1), 0.2, 2.1) if 2 < i < 10 else np.ones(n); push = loop(0.05, 2) if 1 < i < 10 else np.zeros(n)
        for k in range(n + 1): j = k % n; e = q * (w[j] if q > 0.3 else 1) + push[j]; x, z = math.sin(A[j]) * e, math.cos(A[j]) * e; V.append((x, h * torn[j], z)); U.append((x0 + fold(x + 0.3) * (x1 - x0), y0 + fold(z + 0.1) * (y1 - y0)))
    m.add(V, U, [(i * (n + 1) + k, (i + 1) * (n + 1) + k, (i + 1) * (n + 1) + k + 1, i * (n + 1) + k + 1) for i in range(len(R) - 1) for k in range(n)])
    for k in range(46): a = r.uniform(0, 360); lump(m, r, pol(a, r.uniform(0.50, 1.05), r.uniform(0.0, 0.09)), r.uniform(0.02, 0.085))
    for k in range(60): a = r.uniform(0, 360); lump(m, r, pol(a, 1.0 + 0.62 * r.random() ** 1.7, 0.004), 0.010 + 0.034 * r.random() ** 2)      # thrown out over the snow, thinner and thinner
    for k in range(16): a = r.uniform(0, 360); lump(m, r, pol(a, r.uniform(0.62, 1.20), r.uniform(0.02, 0.10)), r.uniform(0.025, 0.070), 'snow', 0.55)      # the crust of the lawn, broken
    return m

def shapes():
    import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); mat = bpy.data.materials.new('M_Boss_Root'); os.makedirs(OUT, exist_ok=True)
    for name, make, seed in (('Root0', claw, 5), ('Root1', knot, 11), ('Root2', arch, 23), ('Ring', ring, 3)):
        r = np.random.default_rng(seed); m = make(r); flat = 1.0 if name == 'Ring' else HIGH; v = [(-x, -z, y / flat) for x, y, z in m.v]; me = bpy.data.meshes.new(name); me.from_pydata(v, [], [q[::-1] for q in m.f]); me.materials.append(mat); uv = me.uv_layers.new(name='UVMap')
        for loop in me.loops: uv.data[loop.index].uv = m.uv[loop.vertex_index]
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.validate(); me.update(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.select_set(True); top = max(p[1] for p in m.v); wide = max(math.hypot(p[0], p[2]) for p in m.v); print('@@', name, sum(len(p.vertices) - 2 for p in me.polygons), 'triangles, high', round(top, 2), 'wide', round(wide, 2))
    bpy.ops.export_scene.fbx(filepath=OUT + '/SM_Boss_Root.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)

if __name__ == '__main__':
    try: import bpy
    except ImportError: pictures()
    else: shapes()
