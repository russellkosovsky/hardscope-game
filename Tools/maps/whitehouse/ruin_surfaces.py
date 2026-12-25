"""The house three weeks after the end: the same surfaces torn, burst, burnt, soaked. Each is laid together from the whole ones of surfaces.py (make those first) and what lies under them.
  $VENV/python Tools/maps/whitehouse/ruin_surfaces.py [Name ...]"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter, zoom
from scipy.spatial import cKDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from surfaces import N, sm, mix, save, lum, recolour, scan, OUT
from scipy import fft as F
S = 2048; ALL = {}
class N(N):
    """The same noise, four times as fast: half of the spectrum, single precision."""
    def __init__(s, n, seed): super().__init__(n, seed); s.hx = s.fx[:, :n // 2 + 1].astype(np.float32); s.hy = s.fy.astype(np.float32); s.w = F.rfft2(s.r.standard_normal((n, n), dtype=np.float32), workers=2); s.k = 0
    def __call__(s, beta=1.5, ax=1., ay=1., lo=1., hi=1e9):
        f = np.hypot(s.hx * ax, s.hy * ay); f[0, 0] = 1; a = np.where((f >= lo) & (f <= hi), f ** -beta, 0).astype(np.float32); a[0, 0] = 0; s.k += 1
        ph = np.exp(1j * s.r.uniform(0, 6.283, s.w.shape, ).astype(np.float32)).astype(np.complex64); v = F.irfft2(np.abs(s.w) * ph * a, (s.n, s.n), workers=2); q = np.sort(v[::16, ::16].ravel()); p0, p1 = q[int(len(q) * .005)], q[int(len(q) * .995)]; return np.clip((v - p0) / (p1 - p0), 0, 1).astype(np.float32)
def surface(f): ALL[f.__name__] = f; return f
class Lay:
    """A surface as arrays of 2048: c colour, h height in millimetres, s smoothness, m metal, a occlusion."""
    def __init__(o, c, h, s, m=0., a=1.): full = lambda v: np.broadcast_to(np.asarray(v, np.float32), (S, S)).copy(); o.c = np.broadcast_to(np.asarray(c, np.float32), (S, S, 3)).copy(); o.h, o.s, o.m, o.a = full(h), full(s), full(m), full(a)
def whole(name, mm=1.5, metres=None):
    """One that exists, tiled to cover `metres`."""
    d = f'{OUT}{name}/'; own = json.load(open(d + 'surface.json'))['metres']; k = max(1, round((metres or own) / own)); up = lambda a: np.tile(np.asarray(Image.fromarray(a).resize((S // k, S // k), Image.LANCZOS)), (k, k) + (1,) * (a.ndim - 2)).astype(np.float32) / 255
    def fill(a): return a if a.shape[0] == S else np.pad(a, [(0, S - a.shape[0]), (0, S - a.shape[1])] + [(0, 0)] * (a.ndim - 2), mode='wrap')
    c = fill(up(np.asarray(Image.open(d + f'T_{name}_BC.jpg').convert('RGB')))); M = fill(up(np.asarray(Image.open(d + f'T_{name}_MAS.png')))); return Lay(c, M[..., 2] * mm, M[..., 3], M[..., 0], M[..., 1])
def over(A, B, k, step=0., lip=None, dark=.5):
    """B shows where k is 1; A ends in an edge `step` mm above B, with a pale or dark lip and a shadow behind it."""
    q = k[..., None]; o = Lay(A.c * (1 - q) + B.c * q, 0, 0); o.h = (A.h + step) * (1 - k) + B.h * k; o.s, o.m, o.a = A.s * (1 - k) + B.s * k, A.m * (1 - k) + B.m * k, A.a * (1 - k) + B.a * k; e = np.clip(4 * k * (1 - k), 0, 1); sh = np.clip(gaussian_filter(1 - k, 7, mode='wrap') * k * 1.6, 0, 1); sh = np.maximum(sh, np.roll(gaussian_filter(1 - k, 4, mode='wrap'), 9, 0) * k); o.c *= (1 - dark * sh)[..., None]; o.a *= 1 - .6 * sh
    if lip is not None: o.c = mix(o.c, lip, e * .8)
    return o
def out(name, L, metres, kind, size=2048, nsize=1024): h = L.h - L.h.min(); d = np.ptp(h) + 1e-6; save(name, L.c, h / d, np.clip(L.s, 0, 1), metres, d / 1000., metal=L.m, ao=np.clip(L.a, 0, 1), kind=kind, size=size, nsize=nsize)
def cells(n, seed):
    """Voronoi that tiles: distance to the nearest point, distance to the border, number of the cell."""
    r = np.random.default_rng(seed); p = r.random((n, 2)); P = np.concatenate([p + (i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)]); k = S // 2; y, x = np.mgrid[0:k, 0:k] / k; d, i = cKDTree(P).query(np.stack([x.ravel(), y.ravel()], 1), 2, workers=3); up = lambda a: zoom(a.reshape(k, k), 2, order=1); return up(d[:, 0]), up(d[:, 1] - d[:, 0]), np.repeat(np.repeat((i[:, 0] % n).reshape(k, k), 2, 0), 2, 1)
def torn(z, amount, beta=1.55, ragged=.25, ay=1.): v = z(beta, 1, ay) * (1 - ragged) + z(.85) * ragged; t = np.quantile(v, 1 - amount); return sm(t - .008, t + .008, v), v - t
def stain(L, z, k=1., col=(.30, .20, .10)):
    """Rings of old water, running down; grime."""
    v = z(1.9, 1, 1.8); ring = sum(np.exp(-((v - t) / .012) ** 2) * w for t, w in ((.42, .5), (.55, .8), (.68, 1.))); run = sm(.58, .95, z(1.25, 1, 14)) * sm(.35, .7, z(1.8)); L.c = mix(L.c, np.array(col) * lum(L.c).mean() * 1.6, np.clip(sm(.38, .8, v) * .30 + ring * .30 + run * .50, 0, 1) * k); L.c *= (1 - .30 * k * sm(.45, 1, z(1.6)))[..., None]; return L
def soot(L, z, k=.8): v = sm(.42, .92, z(1.6, 1, 2.4)) * k; L.c = mix(L.c, (.022, .020, .018), v); L.s *= 1 - .5 * v; return L
def cracks(L, z, w=.0022, k=.85, mm=1.5):
    one = lambda: np.exp(-(np.abs(z.warp(z(1.7, lo=3), (z(1.4) - .5) * 60, (z(1.4) - .5) * 60) - .5) / w) ** 2); e = np.maximum(one(), one()) * sm(.25, .55, z(1.8)); L.c = mix(L.c, (.05, .043, .036), e * k); L.h -= e * mm; return L
def lath(metres=2.4, seed=3):
    """Split wood strips nailed across dark; keys of old plaster squeezed through."""
    z = N(S, seed); n = round(metres / .046); p = S / n; row = np.floor(z.y / p); f = z.y / p - row; wob = (z(1.4, 6, 1) - .5) * .16; r = np.random.default_rng(seed); tone = r.uniform(.7, 1.25, n + 1)[row.astype(int)]; w = sm(.10, .16, f + wob) * sm(.90, .84, f + wob); g = z(.9, 22, 1); c = mix((.040, .034, .030), (.40, .30, .195), w) * (tone * (.62 + .6 * g))[..., None]; key = sm(.70, .78, z(1.2, 2, 1)) * (1 - w * .55); c = mix(c, (.52, .49, .44), key * .8); L = Lay(c, w * 7 + key * 5 + g * .6, .12, 0, .35 + .65 * w)
    q = S / 6; d = np.hypot((z.x % q) - q / 2 - 9 * np.sin(row * 7), (f - .5) * p); L.c = mix(L.c, (.10, .055, .035), sm(5.5, 3.5, d)); return L
def coat(z, col=(.56, .53, .475)): return Lay(mix(col, np.array(col) * .72, z(1.6)) * (.9 + .2 * z(.6))[..., None], 1.4 * z(1.3) + .8 * z(.7), .10)
def bricks(): L = whole('Brick1814', 8); s = scan('medieval_red_brick'); L.c = s['bc'] * np.array([.78, .68, .64]); L.h = s['h'] * 8; L.a = s['ao'].copy(); return stain(L, N(S, 44), .5)
def ruin(top, z, a_coat, a_deep, under, thick=9, lipc=(.66, .63, .57)):
    """Wall with its skin off in places, down to the grey coat, and in fewer to lath or brick."""
    k1, v = torn(z, a_coat); t2 = np.quantile(v[v > 0], 1 - a_deep / a_coat); return over(top, over(coat(z), under, sm(-.004, .012, v - t2), thick, (.62, .58, .52)), k1, 1.3, lipc)
@surface
def PlasterLath(): z = N(S, 201); out('PlasterLath', cracks(ruin(stain(whole('CreamPaint', .8, 2.4), z, .9), z, .42, .24, lath()), z), 2.4, 'Plaster')
@surface
def PlasterBrick(): z = N(S, 202); out('PlasterBrick', soot(cracks(ruin(stain(whole('CreamPaint', .8, 2.4), z, 1.), z, .50, .34, bricks(), 14), z), z, .55), 2.4, 'Brick')
@surface
def WhitePaintRuin():
    """Panelling and doors: paint in flakes, wood below, hand height dirt."""
    z = N(S, 203); W = whole('WalnutDark', .6, 2.0); W.c = recolour(W.c, (.34, .245, .16), 1.); k, v = torn(z, .20, 1.35, .4, 1.6); T = stain(whole('WhitePaint', .5, 1.6), z, 1.1); T.h += .9 * sm(-.05, 0, v); out('WhitePaintRuin', soot(over(T, W, k, .5, (.80, .78, .72)), z, .5), 1.6, 'Wood')
@surface
def CeilingRuin(): z = N(S, 204); L = stain(whole('WhitePaint', .5, 2.4), z, 1.3, (.36, .23, .10)); out('CeilingRuin', soot(cracks(ruin(L, z, .34, .22, lath(2.4, 9), 10), z, .0028), z, .6), 2.4, 'Plaster')
def rags(name, silk, seed, amount=.34, metres=2.4):
    """Wall silk or paper that hangs in strips: tears run down, the edges have curled and show their pale back."""
    z = N(S, seed); T = stain(whole(silk, 1., metres), z, 1.); v = z(1.5, 1, 4.5) * .72 + z(1.6) * .28; t = np.quantile(v, 1 - amount); v = v + (z(1.0, 1, 6) - .5) * .05; k = sm(t - .004, t + .006, v); curl = sm(t - .045, t - .002, v) * (1 - k); T.c = mix(T.c, (.50, .44, .35), curl * .82); T.c *= (1 - .35 * np.exp(-((v - t + .05) / .012) ** 2))[..., None]; T.h += curl * 4; B = ruin(coat(z, (.52, .48, .40)), z, .30, .22, lath(metres, seed), 9); out(name, soot(over(T, B, k, 1.2), z, .65), metres, 'Plaster')
@surface
def SilkRedTorn(): rags('SilkRedTorn', 'SilkRed', 211)
@surface
def SilkBlueTorn(): rags('SilkBlueTorn', 'SilkBlue', 212)
@surface
def SilkGreenTorn(): rags('SilkGreenTorn', 'SilkGreen', 213)
@surface
def SilkGoldTorn(): rags('SilkGoldTorn', 'SilkGold', 214)
@surface
def WallpaperBedroomTorn(): rags('WallpaperBedroomTorn', 'WallpaperBedroom', 215, .28)
# ---------------------------------------------------------------- floors
def dust(L, z, k, col=(.47, .44, .39)):
    """Plaster dust trodden in, chips and grit."""
    d = sm(.35, .85, z(1.5)) * k; L.c = mix(L.c, np.array(col) * (.8 + .35 * z(.5))[..., None], d); L.s *= 1 - .8 * d; ch = sm(.80, .83, z(.75)) * sm(.3, .7, z(1.6)) * min(1, k * 1.4); L.c = mix(L.c, (.66, .63, .57), ch * .9); L.h += ch * 3; L.s *= 1 - .7 * ch; L.c = mix(L.c, (.07, .06, .055), sm(.84, .86, z(.55)) * .7); return L
@surface
def MarbleCheckerRuin():
    """Slabs cracked through, pieces gone, grit in every joint, boot dirt."""
    z = N(S, 221); L = whole('MarbleChecker', .8, 2.4); d, b, i = cells(40, 5); k = S // 4; tile = ((z.y // k) * 4 + z.x // k).astype(int); r = np.random.default_rng(5); broken = r.random(16)[tile] < .55; cr = np.exp(-(b / .0016) ** 2) * broken; L.h += r.uniform(-1, 1, 40)[i] * broken * 1.4 + (z.x % k / k - .5) * r.uniform(-2, 2, 16)[tile] * broken; L.c = mix(L.c, (.045, .040, .035), cr * .95); L.h -= cr * 4; L.c *= (1 - .10 * r.random(40)[i] * broken)[..., None]; g = gaussian_filter(((r.random(40)[i] < .14) & broken).astype(np.float32), 1.6, mode='wrap'); L = over(L, coat(z, (.33, .30, .265)), g, 16, (.5, .48, .45)); L.c *= (1 - .38 * sm(.4, .9, z(1.5)))[..., None]; out('MarbleCheckerRuin', dust(L, z, .62), 2.4, 'Tile')
@surface
def MarbleWhiteDirty(): z = N(S, 222); L = stain(whole('MarbleWhite', .6, 2.4), z, .9); L.s *= .55; out('MarbleWhiteDirty', soot(cracks(L, z, .0018), z, .5), 2.4, 'Tile')
@surface
def ParquetRuin():
    """Swollen with water, blocks torn up for the stoves, black screed below, puddle shine."""
    z = N(S, 223); L = whole('Parquet', 1.2, 2.6); d, b, i = cells(300, 7); lift = np.random.default_rng(7).uniform(0, 1, 300)[i]; v = z(1.6) * .8 + lift * .22; k = gaussian_filter((v > np.quantile(v, .76)).astype(np.float32), 1.2, mode='wrap'); L.c = mix(L.c, recolour(L.c, (.13, .085, .055), 1.2), sm(.40, .75, z(1.8)) * .75 + .2); L.h += (lift - .5) * 3 * (1 - k); B = coat(z, (.13, .115, .10)); B.h += 3 * z(.8); o = dust(over(L, B, k, 17, (.26, .17, .10)), z, .42, (.36, .33, .29)); pud = sm(.60, .72, z(2.0)); o.s = np.maximum(o.s, pud * .92); o.h *= 1 - pud * .6; o.c *= (1 - .35 * pud)[..., None]; out('ParquetRuin', o, 2.6, 'Wood')
@surface
def CarpetRedFilthy(): z = N(S, 224); L = whole('CarpetRed', 2.5, 2.4); L.c = mix(L.c, lum(L.c)[..., None] * np.array([1.5, 1.05, .8]), .35 + .3 * z(1.6)); L.c = mix(L.c, (.035, .012, .010), sm(.60, .74, z(1.7)) * .85); v = z(1.5); hole = sm(.86, .88, v); L.c = mix(L.c, (.020, .017, .015), sm(.76, .87, v) * (1 - hole) * .95); out('CarpetRedFilthy', dust(over(L, coat(z, (.22, .19, .16)), hole, 9, (.03, .025, .02)), z, .70, (.40, .36, .31)), 2.4, 'Fabric')
@surface
def CarpetGreyFilthy(): z = N(S, 225); L = whole('LinenGrey', 2., 2.0); L.c = recolour(L.c, (.22, .225, .235), 1.6); L.c = mix(L.c, (.05, .035, .028), sm(.58, .75, z(1.7)) * .8); out('CarpetGreyFilthy', dust(L, z, .65), 2.0, 'Fabric')
@surface
def RubbleFloor():
    """What lies where a ceiling came down: dust, lumps, laths, glass."""
    z = N(S, 226); L = coat(z, (.42, .395, .35)); L.h += 14 * z(1.6)
    for n, seed, big in ((130, 1, 1.), (700, 2, .5), (2600, 3, .22)):
        d, b, i = cells(n, 30 + seed); r = np.random.default_rng(seed); on = (r.random(n) < .55)[i]; lump = sm(0, .10 / np.sqrt(n), b) * on; c = np.where((r.random(n) < .20)[i][..., None], np.array([.36, .17, .12]), np.array([.56, .53, .475])) * r.uniform(.55, 1.35, n)[i][..., None]; L.c = mix(L.c * (1 - .45 * on * (1 - lump))[..., None], c * (.85 + .3 * z(.7))[..., None], lump * .95); L.h += lump * 26 * big * r.uniform(.6, 1.2, n)[i]; L.a *= 1 - .55 * on * (1 - lump)
    im = Image.new('L', (S, S)); d = ImageDraw.Draw(im); r = np.random.default_rng(12)
    for _ in range(46):
        x, y, a, l, t, w = r.uniform(0, S), r.uniform(0, S), r.uniform(0, 3.14), r.uniform(60, 210), int(r.uniform(120, 255)), int(r.uniform(12, 26)); [d.line([x + ox - np.cos(a) * l, y + oy - np.sin(a) * l, x + ox + np.cos(a) * l, y + oy + np.sin(a) * l], fill=t, width=w) for ox in (0, S, -S) for oy in (0, S, -S)]
    w = np.asarray(im, np.float32) / 255; k = (w > .1).astype(np.float32); L.c = mix(L.c, np.array([.33, .235, .15]) * (.4 + .9 * w)[..., None], k * .95); L.h += k * 9; gl = sm(.86, .87, z(.65)) * sm(.4, .6, z(1.5)); L.c = mix(L.c, (.62, .70, .72), gl * .7); L.s = np.maximum(L.s, gl * .95); out('RubbleFloor', L, 2.4, 'Concrete')
# ---------------------------------------------------------------- what the rubble is made of
@surface
def PlasterGrey(): z = N(S, 241); L = coat(z, (.60, .575, .52)); L.h += 1.2 * z(.6); L.c = mix(L.c, (.72, .70, .65), sm(.7, .74, z(1.2)) * .7); out('PlasterGrey', L, 1.2, 'Plaster', size=1024)
@surface
def LathWood(): z = N(S, 242); g = z(.9, 22, 1); out('LathWood', Lay(mix((.20, .135, .08), (.47, .36, .245), g) * (.75 + .4 * z(1.7))[..., None], g * 1.2, .12), 1.0, 'Wood', size=1024)
@surface
def PlankRaw(): z = N(S, 243); g = z(1.0, 26, 1); r = np.sin((z(1.6, 7, 1) * 26)) * .5 + .5; c = mix((.36, .25, .145), (.62, .475, .30), np.clip(g * .7 + r * .3, 0, 1)); c = mix(c, (.16, .13, .11), sm(.55, .95, z(1.6)) * .55); out('PlankRaw', Lay(c, g * .8, .16), 1.0, 'Wood', size=1024)
@surface
def BrickBare(): z = N(S, 244); c = mix((.40, .165, .11), (.27, .11, .08), z(1.5)); c = mix(c, (.60, .56, .50), sm(.60, .72, z(1.25)) * .85); c = mix(c, (.05, .045, .04), sm(.72, .9, z(1.5)) * .7); out('BrickBare', Lay(c * (.85 + .3 * z(.6))[..., None], 1.6 * z(1.0), .08), .8, 'Brick', size=1024)
# ---------------------------------------------------------------- burnt, shot
@surface
def WoodBurnt():
    """Charred timber: black scales with grey ash on the ridges."""
    z = N(S, 231); d, b, i = cells(900, 11); b2 = sm(0, .010, b); g = z(.9, 1, 18); c = mix((.012, .011, .010), (.060, .056, .054), b2 * g) * np.random.default_rng(3).uniform(.6, 1.5, 900)[i][..., None]; c = mix(c, (.27, .26, .25), sm(.62, .85, z(1.1)) * b2 * .55); out('WoodBurnt', Lay(c, b2 * 5 + g * 1.5, .18 + .22 * b2 * g, 0, .3 + .7 * b2), 1.2, 'Wood', size=1024)
@surface
def WhiteStoneHit():
    """The front after the siege: rows of bullet craters, cracks, the black breath of fires."""
    z = N(S, 232); L = stain(whole('WhiteStone', 1.5, 2.5), z, .9); r = np.random.default_rng(8); hole = np.zeros((S, S), np.float32); rim = hole.copy(); chip = z(.8, lo=24)
    for _ in range(8):
        x, y, a = r.uniform(0, S), r.uniform(0, S), r.normal(0, .25)
        for j in range(r.integers(3, 9)): px, py, q = (x + j * r.uniform(60, 130)) % S, (y + j * 100 * a + r.normal(0, 22)) % S, r.uniform(9, 24); dx, dy = np.abs(z.x - px), np.abs(z.y - py); e = np.hypot(np.minimum(dx, S - dx), np.minimum(dy, S - dy)); hole = np.maximum(hole, sm(q, q * .35, e)); rim = np.maximum(rim, sm(q * 2.3, q * .9, e + q * (chip - .5) * 1.1))
    L = over(L, coat(z, (.50, .455, .38)), rim, 3, (.72, .69, .62)); L.h -= hole * 14; L.c *= (1 - .75 * hole)[..., None]; out('WhiteStoneHit', soot(cracks(L, z, .0020), z, .62), 2.5, 'Concrete')
if __name__ == '__main__':
    for k in sys.argv[1:] or ALL: ALL[k]()
