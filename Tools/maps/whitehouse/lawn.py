"""The snow on the South Lawn, as people and the dead have left it: paths, single tracks, what was dragged, the furrow of the helicopter.
  python lawn.py [out folder of a picture to look at]
Writes  Textures/T_LawnSnow_N.png   the fine shape, one picture for the whole lawn (2.6 by 1.6 cm a pixel)
        Tools/maps/whitehouse/lawn.bytes   the coarse shape for the mesh: nx, nz (int32), then per point height in metres and how much ground shows (float32), rows from south to north
        Textures/T_SnowPrints_BC/_N/_MAS.png   atlas 4 x 4 for SnowPrints: shoe right, left, bare right, left, paw, dragged foot
        Textures/T_FarTrees_BC.png   four bare trees with frost for the horizon
Heights count from the floor one walks on: trodden snow lies on it, fresh snow 6 to 8 cm above, so feet sink in. BuildWhiteHouse.Grounds.cs has the same numbers for the edges."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); TEX = os.path.join(HERE, '../../../Assets/Game/Maps/WhiteHouse/Textures'); os.makedirs(TEX, exist_ok=True)
X0, X1, Z0, Z1, PX, STEP = -26.3, 26.3, -50.3, -17.1, 2048, 0.25
rng = np.random.default_rng(1814)
def noise(cells, shape=(PX, PX), seed=0, octaves=3, gain=.5):
    """Smooth noise about 0, roughly -1 to 1; cells = (x, z) metres of a lump."""
    r = np.random.default_rng(seed); out = 0; a = 1; tot = 0
    for o in range(octaves):
        nx, nz = [max(2, int(math.ceil(w / (c / 2 ** o))) + 3) for w, c in ((X1 - X0, cells[0]), (Z1 - Z0, cells[1]))]; g = r.normal(size=(nz, nx)); out = out + a * nd.zoom(g, (shape[0] / (nz - 1) * 1.0001, shape[1] / (nx - 1) * 1.0001), order=3, mode='nearest')[:shape[0], :shape[1]]; tot += a * a; a *= gain
    return out / math.sqrt(tot) * .8
x = X0 + (np.arange(PX) + .5) / PX * (X1 - X0); z = Z0 + (np.arange(PX) + .5) / PX * (Z1 - Z0); XX, ZZ = np.meshgrid(x, z)
def smooth(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def spline(p, step=.12):
    p = np.array(p, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(p) - 2):
        n = max(2, int(np.linalg.norm(p[i + 1] - p[i]) / step)); t = np.linspace(0, 1, n, endpoint=False)[:, None]; a, b, c, d = p[i - 1:i + 3]; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out + [p[-2:-1]])
def far(line, reach):
    """Distance in metres from a line, only worked out as far as 'reach'."""
    im = np.ones((PX, PX), bool); q = spline(line, .03); i = ((q[:, 0] - X0) / (X1 - X0) * PX).astype(int); j = ((q[:, 1] - Z0) / (Z1 - Z0) * PX).astype(int); ok = (i >= 0) & (i < PX) & (j >= 0) & (j < PX); im[j[ok], i[ok]] = False
    return nd.distance_transform_edt(im, sampling=((Z1 - Z0) / PX, (X1 - X0) / PX))
wob = noise((1.6, 1.6), seed=3, octaves=2)
# ---- fresh snow: soft swells, ripples across the wind
h = .068 + .020 * noise((5, 4), seed=1) + .006 * noise((1.5, .35), seed=2, octaves=2); show = np.zeros_like(h); used = np.zeros_like(h)
# drifts along the hedges and the terraces, open where the dead climb in and where the stairs end
edge = np.minimum.reduce([XX + 25.95, 25.95 - XX, ZZ + 49.95]); lump = 1 + .6 * noise((3, 3), seed=5, octaves=2)
gate = np.minimum.reduce([np.hypot(XX - a, ZZ - b) for a, b in ((-11, -50), (10, -50), (-26, -30), (26, -36))]); keep = smooth(1.2, 3.2, gate)
h += .42 * np.exp(-np.clip(edge, 0, 9) / .55) * np.clip(lump, .15, 2) * keep
wall = (-17.2 - ZZ) + 9 * (1 - smooth(9.3, 10.8, np.abs(XX))); stair = np.hypot(np.clip(np.abs(XX - 13.2) - 2.9, 0, 99), np.clip(np.abs(ZZ + 18.6) - 1.5, 0, 99)); h += .30 * np.exp(-np.clip(wall, 0, 9) / .5) * np.clip(lump, .15, 2) * smooth(0, 1.4, stair)
bow = np.hypot(XX / 6.3, (ZZ + 11.2) / 5.6); h += .22 * np.exp(-np.clip((bow - 1) * 5.8, 0, 9) / .4) * np.clip(lump, .1, 2) * (np.abs(XX) < 6.3)
# ---- where many have walked
def path(line, half, press=1., ground=.5):
    global h, show, used
    d = far(line, half * 2) + wob * .22; k = 1 - smooth(half * .72, half * 1.18, d); rim = np.exp(-((d - half * 1.32) / .13) ** 2) * .028 * press
    target = .006 + .010 * noise((.42, .42), seed=int(line[0][0] * 7 + 90), octaves=3, gain=.8); h = h * (1 - k * press) + target * k * press + rim * (1 - used); g = np.clip(.80 + .35 * noise((.9, .9), seed=int(line[-1][1] * 5 + 400), octaves=3), .35, 1); show = np.maximum(show, k * ground * g); used = np.maximum(used, k)
ring = [(5.0 * math.cos(a), -34 + 5.0 * math.sin(a)) for a in np.linspace(0, math.tau, 25)]
PATHS = [(ring, 1.0, 1, .8), ([(-8, -16.8), (-7.4, -20.2), (-4.4, -25), (-2.8, -29.4)], .85, 1, .7), ([(8, -16.8), (8.6, -20.4), (8.9, -23.6), (5.2, -27.6), (3, -30)], .8, 1, .7), ([(-2.4, -38.4), (-6.4, -43.4), (-10.6, -47), (-11, -50.4)], .62, 1, .6),
         ([(3.4, -37.8), (7.6, -44), (9.6, -47.4), (10, -50.4)], .6, 1, .6), ([(-4.6, -32), (-11, -31.6), (-14.4, -29.6), (-15.6, -26.6), (-20, -25.8), (-26.4, -30)], .55, .9, .5), ([(5, -35.4), (13.4, -36.4), (20, -35), (26.4, -36)], .55, .9, .5), ([(16.4, -18.6), (17.6, -20.4), (15, -23.4), (9.6, -24.6)], .5, .9, .5), ([(-8.2, -19.4), (-13, -21.6), (-18.6, -21.8)], .4, .8, .3), ([(8.6, -19.6), (10.3, -21.2), (12.6, -24), (15.4, -25.6), (18, -26.2)], .95, 1, .8), ([(17.6, -31), (20.6, -33.4), (25.8, -36)], .6, 1, .7)]
for p in PATHS: path(*p)
# ---- the furrow of the helicopter: it came down in the south and slid to where it lies
f = [(5.6, -44.6), (9, -39.4), (12.6, -33.4), (16.4, -29.4), (20, -28)]; d = far(f, 3) + wob * .3; k = 1 - smooth(.55, 1.15, d); clods = np.clip(noise((.34, .34), seed=77, octaves=3, gain=.8), 0, 2)
h = h * (1 - k) + (-.020 + .020 * noise((.5, .16), seed=78)) * k + np.exp(-((d - 1.45) / .38) ** 2) * (.045 + .10 * clods); show = np.maximum(show, np.clip(k * 1.15 + np.exp(-((d - 1.4) / .5) ** 2) * clods * .8, 0, 1))
under = np.hypot((XX - 20.5) / 4.6, (ZZ + 28) / 2.6); show = np.maximum(show, .75 * (1 - smooth(.6, 1.15, under + wob * .12)))
# ---- and everywhere else three weeks of feet: brown patches, most of them between the stairs and the wreck
many = np.exp(-(np.hypot((XX - 4) / 15, (ZZ + 23) / 7)) ** 2); show = np.maximum(show, np.clip(.30 * many + .10 * noise((2.4, 2.0), seed=60, octaves=4, gain=.7), 0, .34) * (1 - np.clip((h - .16) * 8, 0, 1)))
for cx, cz in ((-11, -49.4), (10, -49.4), (-25.4, -30), (25.4, -36)): d = np.hypot(XX - cx, ZZ - cz) + wob * .4; show = np.maximum(show, .72 * (1 - smooth(.7, 2.6, d)))
# ---- where shells have burst: a black bowl, earth thrown out in rays
for cx, cz, r in ((-10.4, -38.8, 1.5), (1.9, -25.2, 1.05), (19.4, -44.4, 1.7), (-20.8, -36.8, 1.2), (-4.4, -47.2, .9)):
    d = np.hypot(XX - cx, ZZ - cz) + wob * .16; a = np.arctan2(ZZ - cz, XX - cx); ray = .5 + .5 * np.sin(a * 9 + 3 * np.sin(a * 2 + cx)) * np.sin(a * 17 + cz); k = 1 - smooth(r * .75, r * 1.1, d); h = h * (1 - k) + (-.045 + .03 * (d / r) ** 2 + .012 * clods) * k + np.exp(-((d - r * 1.22) / (.22 * r)) ** 2) * (.05 + .09 * clods)
    show = np.maximum(show, np.clip(k + (1 - smooth(r * 1.1, r * (1.7 + 1.8 * ray), d)) * (.35 + .5 * clods), 0, 1))
# ---- what was dragged: two heels from the wreck to the house, one from the tree to the hole in the hedge
def drag(line, apart=.13, deep=.035):
    global h
    q = spline(line, .1); t = np.gradient(q, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; n = np.stack([-t[:, 1], t[:, 0]], 1); wide = far(line, 1); h -= .016 * np.exp(-(wide / .26) ** 2)
    for s in (-1, 1): e = far(q[::6] + n[::6] * apart * s, .5); h -= deep * np.exp(-(e / .055) ** 2) - .010 * np.exp(-((e - .13) / .05) ** 2)
drag([(15.8, -27.2), (12.6, -25.6), (9.6, -22.4), (8.7, -17.4)]); drag([(-15.6, -31.6), (-13.8, -37), (-11.6, -44), (-11, -50.2)]); drag([(1.2, -28), (-3.2, -24.6), (-7.2, -21), (-7.8, -17.2)], .1, .028)
# ---- single tracks
def shape(kind, n=96):
    """Height of one print, 0 = untouched, -1 = pressed: 0.5 m square, toes up."""
    v, u = np.mgrid[0:n, 0:n]; u = (u + .5) / n * .5 - .25; v = .25 - (v + .5) / n * .5; e = lambda cx, cy, rx, ry: np.hypot((u - cx) / rx, (v - cy) / ry); a = np.zeros((n, n))
    def dent(r, k=1.): nonlocal a; a = np.minimum(a, -k * (1 - smooth(.78, 1.12, r)))
    if kind == 'shoe': dent(e(.004, .055, .052, .098)); dent(e(-.006, -.095, .036, .046)); dent(e(0, -.02, .031, .07), .7)
    if kind == 'bare':
        dent(e(-.002, .045, .046, .052)); dent(e(.012, -.01, .028, .08), .75); dent(e(-.002, -.09, .034, .042))
        for i, (tx, ty, r) in enumerate(((-.034, .115, .018), (-.008, .124, .014), (.014, .119, .013), (.032, .108, .012), (.047, .092, .011))): dent(e(tx, ty, r, r * 1.2), .8)
    if kind == 'paw':
        dent(e(0, -.03, .042, .036))
        for tx, ty in ((-.047, .02), (-.017, .05), (.017, .05), (.047, .02)): dent(e(tx, ty, .017, .026)); dent(e(tx * 1.15, ty + .034, .005, .013), .8)
    if kind == 'drag': dent(e(0, .02, .05, .10)); dent(np.maximum(e(0, 0, .034, .245), 0), .6)
    full = -a; lip = nd.gaussian_filter((full > .25).astype(float), n * .035) * (1 - full); return a + lip * .55
KIND = {k: shape(k) for k in ('shoe', 'bare', 'paw', 'drag')}
def stamp(kind, cx, cz, yaw, deep, flip=False, size=1.):
    """yaw: 0 = north, 90 = east."""
    s = KIND[kind][:, ::-1] if flip else KIND[kind]; r = .36 * size; i0, i1 = [int((v - X0) / (X1 - X0) * PX) for v in (cx - r, cx + r)]; j0, j1 = [int((v - Z0) / (Z1 - Z0) * PX) for v in (cz - r, cz + r)]
    if i0 < 0 or j0 < 0 or i1 >= PX or j1 >= PX: return
    gx, gz = XX[j0:j1, i0:i1] - cx, ZZ[j0:j1, i0:i1] - cz; a = math.radians(yaw); u = (gx * math.cos(a) - gz * math.sin(a)) / size; v = (gx * math.sin(a) + gz * math.cos(a)) / size; n = s.shape[0]
    h[j0:j1, i0:i1] += deep * nd.map_coordinates(s, [(.25 - v) / .5 * n - .5, (u + .25) / .5 * n - .5], order=1, mode='constant')
def track(line, kind='shoe', stride=.68, side=.10, deep=.045, jitter=.03, size=1.):
    q = spline(line, .02); l = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]); foot = 0; at = rng.uniform(0, .3)
    while at < l[-1] - .1:
        i = np.searchsorted(l, at); i = min(max(i, 3), len(q) - 4); t = q[i + 3] - q[i - 3]; t /= np.linalg.norm(t) + 1e-9; s = 1 if foot % 2 else -1; p = q[i] + np.array([t[1], -t[0]]) * side * s + rng.normal(0, jitter, 2); yaw = math.degrees(math.atan2(t[0], t[1])) + s * 7 + rng.normal(0, 5); stamp(kind if not (kind == 'drag' and s > 0) else 'shoe', p[0], p[1], yaw, deep * rng.uniform(.8, 1.15), s < 0, size); at += stride * rng.uniform(.88, 1.12); foot += 1
for l in ([(-25.4, -30.4), (-19, -35), (-12, -38.6), (-5.6, -36)], [(-22, -46), (-15, -44.6), (-9, -39), (-5, -37)], [(23.6, -44), (17.6, -40.6), (11, -39), (5.6, -36.4)], [(24.6, -21), (18.4, -23.6), (12, -26), (6, -30)], [(-23, -20.6), (-16, -23.6), (-10, -26), (-5, -31)], [(14, -48.4), (8, -41), (4.6, -38)], [(-3, -49), (-1.4, -44), (0, -40)], [(9.4, -20), (3, -20.8), (-3, -20.6), (-7, -19.4)], [(2, -23.4), (1, -26), (.6, -29)], [(6, -23.8), (5.4, -28)], [(-18, -26.4), (-20.6, -29.6), (-18.4, -32.6), (-15.4, -30.6)], [(21.6, -31.6), (19.4, -37), (22.4, -42), (17, -47)]): track(l)
for l in ([(-22.4, -38.6), (-14, -41), (-6, -40.6), (-1, -44.4)], [(22, -40.6), (14.6, -43.4), (9, -36.6)], [(-10.6, -24), (-2, -25.4), (4, -24.8)], [(-23.8, -24), (-17, -34.6), (-10, -36)]): track(l, 'drag', .62, .12, .042)
for l in ([(-13, -48.6), (-10, -40), (-7.4, -30), (-9.4, -24)], [(20, -45.6), (12.4, -41.6), (7.6, -31.4)]): track(l, 'bare', .6, .09, .04)
for l in ([(-23, -47), (-12, -34), (-6, -27.6), (4, -21.4)], [(23, -46.4), (11.6, -31.6), (2.6, -26.4), (-9.4, -20)], [(22, -20.4), (15.4, -25), (8, -34), (9, -45)]): track(l, 'paw', .34, .09, .035, .05)
# a hound larger than any other, round and round the fountain
for k, r in enumerate((6.7, 7.1, 6.9)): track([(r * (1 + .05 * math.sin(3 * a + k)) * math.cos(a + k), -34 + r * (1 + .05 * math.sin(3 * a + k)) * math.sin(a + k)) for a in np.linspace(0, math.tau * .97, 30)], 'paw', .62, .17, .055, .03, 1.7)
# the many: they came through the hedges and all went to the house
for i in range(46):
    x0, z0 = [(-11, -49.6), (10, -49.6), (-25.4, -30), (25.4, -36), (rng.uniform(-24, 24), -48.8), (rng.choice([-1, 1]) * 24.6, rng.uniform(-46, -22))][i % 6]; x1 = rng.choice([-8, 8, rng.uniform(-24, 24)]); z1 = -18.2; mx, mz = (x0 + x1) / 2 + rng.normal(0, 3), (z0 + z1) / 2 + rng.normal(0, 2.5); near = math.hypot(mx, mz + 34)
    if near < 6: mx *= 6.5 / max(near, .5); mz = -34 + (mz + 34) * 6.5 / max(near, .5)
    track([(x0, z0), (mx, mz), (x1, z1)], ('drag', 'shoe', 'bare', 'drag', 'shoe')[i % 5], rng.uniform(.52, .74), .11, rng.uniform(.026, .046), .06)
# ---- trodden places are one print on the other
for (line, half, press, ground) in PATHS:
    q = spline(line, .1); t = np.gradient(q, axis=0)
    for i in range(0, len(q), 2):
        for _ in range(int(2 + half * 3)): s = rng.choice([-1, 1]); a = math.degrees(math.atan2(t[i, 0], t[i, 1])) + (0 if s > 0 else 180) + rng.normal(0, 16); w = np.array([t[i, 1], -t[i, 0]]); w /= np.linalg.norm(w) + 1e-9; p = q[i] + w * rng.uniform(-half, half) * .95; stamp(rng.choice(['shoe', 'shoe', 'bare', 'drag']), p[0], p[1], a, rng.uniform(.012, .026), rng.random() < .5)
h += .0016 * rng.normal(size=h.shape); h = nd.gaussian_filter(h, .5)
# ---- coarse for the mesh, the rest for the picture
nx, nz = round((X1 - X0) / STEP) + 1, round((Z1 - Z0) / STEP) + 1; gx, gz = np.linspace(X0, X1, nx), np.linspace(Z0, Z1, nz)
pick = lambda a: nd.map_coordinates(a, np.meshgrid((gz - Z0) / (Z1 - Z0) * PX - .5, (gx - X0) / (X1 - X0) * PX - .5, indexing='ij'), order=1, mode='nearest')
H = pick(nd.gaussian_filter(h, (STEP / (Z1 - Z0) * PX * .55, STEP / (X1 - X0) * PX * .55))); M = pick(nd.gaussian_filter(show, 9))
with open(os.path.join(HERE, 'lawn.bytes'), 'wb') as o: o.write(np.array([nx, nz], '<i4').tobytes()); o.write(np.stack([H, M], -1).astype('<f4').tobytes())
big = nd.map_coordinates(H, np.meshgrid((z - Z0) / (Z1 - Z0) * (nz - 1), (x - X0) / (X1 - X0) * (nx - 1), indexing='ij'), order=1); fine = h - big
def normal(f, dx, dz, k=1.):  # rows from south to north
    a, b = np.gradient(f); n = np.stack([-b / dx * k, -a / dz * k, np.ones_like(f)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
def save(n, p): Image.fromarray((np.clip(n * .5 + .5, 0, 1) * 255 + .5).astype(np.uint8)).save(p, optimize=True)
save(normal(fine, (X1 - X0) / PX, (Z1 - Z0) / PX)[::-1], f'{TEX}/T_LawnSnow_N.png')
# ---- atlas of prints for SnowPrints (first cell top left)
C = 256; bc = np.zeros((4 * C, 4 * C, 4), np.uint8); nn = np.zeros((4 * C, 4 * C, 3)); nn[..., 2] = 1; mas = np.zeros((4 * C, 4 * C, 4), np.uint8); bc[..., :3] = (150, 165, 190); mas[..., 1] = 255; mas[..., 3] = 60
for i, (kd, fl) in enumerate((('shoe', 0), ('shoe', 1), ('bare', 0), ('bare', 1), ('paw', 0), ('drag', 0))):
    s = shape(kd, C); s = s[:, ::-1] if fl else s; s = s + .05 * nd.gaussian_filter(rng.normal(size=s.shape), 2.4) * 4 * (np.abs(s) > .02); s = nd.gaussian_filter(s, 1.6); y0, x0 = i // 4 * C, i % 4 * C; cell = (slice(y0, y0 + C), slice(x0, x0 + C)); press = np.clip(-s, 0, 1); touch = np.clip(nd.gaussian_filter((np.abs(s) > .03).astype(float), 5) * 1.5, 0, 1); m = 10; fade = np.zeros((C, C)); fade[m:-m, m:-m] = 1; touch *= nd.gaussian_filter(fade, 4)
    f = s[::-1] * .045; q = normal(f, .5 / C, .5 / C)[::-1]; nn[cell] = q; bc[cell][..., 3] = (press * 120 * fade).astype(np.uint8); mas[cell][..., 2] = (touch * 255).astype(np.uint8); mas[cell][..., 1] = (255 - press * 110).astype(np.uint8)
Image.fromarray(bc, 'RGBA').save(f'{TEX}/T_SnowPrints_BC.png'); save(nn, f'{TEX}/T_SnowPrints_N.png'); Image.fromarray(mas, 'RGBA').save(f'{TEX}/T_SnowPrints_MAS.png')
# ---- bare trees for the horizon: red = frost on the upper side, alpha = wood
def trees(path, w=2048, hh=1024, up=2):
    a = Image.new('L', (w * up, hh * up), 0); c = Image.new('L', (w * up, hh * up), 0); da, dc = ImageDraw.Draw(a), ImageDraw.Draw(c); r = np.random.default_rng(12)
    for t in range(4):
        cx = (t + .5) * w * up / 4; tall = (.93, .80, .88, .72)[t] * hh * up; spread = (.42, .60, .48, .66)[t]
        def grow(x, y, ang, ln, th, lv):
            n = 5; px, py = x, y
            for i in range(n):
                ang += r.normal(0, .07 + .02 * lv) - (ang * .03 if lv < 3 else 0); qx, qy = px + math.sin(ang) * ln / n, py - math.cos(ang) * ln / n; k = th * (1 - .45 * i / n); da.line((px, py, qx, qy), fill=255 if k > 1.6 else int(255 * k / 1.6), width=max(1, round(k))); dc.line((px - k * .2, py - k * .3, qx - k * .2, qy - k * .3), fill=int(90 + 40 * min(lv, 4)), width=max(1, round(k * .45)))
                if lv > 0 and lv < 6 and i > 0 and r.random() < .55: grow(qx, qy, ang + r.choice([-1, 1]) * r.uniform(.4, .95), ln * r.uniform(.35, .6), k * .5, lv + 1)
                px, py = qx, qy
            if lv < 6 and ln > 14:
                for s in (-1, 1): grow(px, py, ang + s * r.uniform(.18, spread) , ln * r.uniform(.66, .84), th * .55 * r.uniform(.8, 1.15), lv + 1)
        grow(cx, hh * up, 0, tall * .27, 17 * up * (.8 + .2 * spread), 0)
    a, c = a.resize((w, hh), Image.LANCZOS), c.resize((w, hh), Image.LANCZOS); al = np.asarray(a, float) / 255; m = np.zeros((hh, w)); m[:, 6:-6] = 1
    for t in range(1, 4): m[:, t * w // 4 - 5:t * w // 4 + 5] = 0
    f = np.asarray(c, float) / 255; f = np.where(al > .02, f / np.clip(al, .3, 1), 0); f = np.maximum(f, nd.grey_dilation(f, 5) * (al < .02)); Image.fromarray(np.stack([np.clip(f, 0, 1) * 255, np.clip(f, 0, 1) * 255, np.clip(f, 0, 1) * 255, np.clip(al * 1.15, 0, 1) * m * 255], -1).astype(np.uint8), 'RGBA').save(path)
trees(f'{TEX}/T_FarTrees_BC.png')
print('mesh', nx, nz, 'height', H.min().round(3), H.max().round(3), 'ground', M.mean().round(3))
if len(sys.argv) > 1:
    o = sys.argv[1]; os.makedirs(o, exist_ok=True); n = normal(h, (X1 - X0) / PX, (Z1 - Z0) / PX); l = np.array([.55, .35, .55]); l /= np.linalg.norm(l); s = np.clip(n @ l, 0, 1) * .8 + .15; rgb = s[..., None] * (np.array([.9, .95, 1]) * (1 - show[..., None]) + np.array([.42, .36, .26]) * show[..., None]); Image.fromarray((np.clip(rgb[::-1], 0, 1) ** .7 * 255).astype(np.uint8)).resize((1600, 1010), Image.LANCZOS).save(o + '/lawn.jpg', quality=92)
    q = Image.fromarray((np.clip(rgb[::-1], 0, 1) ** .7 * 255).astype(np.uint8)); q.crop((0, 0, 0, 0)); q.crop((1000, 700, 1500, 1200)).resize((1000, 800), Image.BICUBIC).save(o + '/near.jpg', quality=92); t = Image.open(f'{TEX}/T_FarTrees_BC.png'); b = Image.new('RGB', t.size, (28, 38, 62)); f = Image.new('RGB', t.size, (60, 70, 90)); b.paste(Image.merge('RGB', t.split()[:3]), mask=t.split()[3]); b.resize((1024, 512), Image.LANCZOS).save(o + '/trees.jpg')
    p = Image.fromarray(((nn[:2 * C] * .5 + .5) * 255).astype(np.uint8)); p.save(o + '/prints.jpg')
