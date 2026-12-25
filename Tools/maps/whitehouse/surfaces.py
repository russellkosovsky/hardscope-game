"""Surfaces of the White House map: walls, floors, cloth, metal. Drawn here (marble, silk, gold, snow, ash, carpet ...) or made from CC0 scans of Poly Haven.
  $VENV/python Tools/maps/whitehouse/surfaces.py [Name ...]       without names: all. Writes Assets/Game/Maps/WhiteHouse/Surfaces/<Name>/{T_*,surface.json}
Then WhiteHouseProps.Build in Unity. All tile, all in metres; the blue channel of _MAS is the height."""
import json, os, sys, glob
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import map_coordinates, gaussian_filter
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); sys.path.insert(0, ROOT + '/Tools'); from where import RAW
OUT = ROOT + '/Assets/Game/Maps/WhiteHouse/Surfaces/'; ALL = {}
def surface(f): ALL[f.__name__] = f; return f
def sm(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t)[..., None]; return np.asarray(a, np.float32) * (1 - t) + np.asarray(b, np.float32) * t
class N:
    """Noise that tiles: 1/f^beta, 0 to 1, stretched by ax and ay, starting at lo waves per tile."""
    def __init__(s, n, seed): s.n = n; s.r = np.random.default_rng(seed); s.fx = np.fft.fftfreq(n)[None] * n; s.fy = np.fft.fftfreq(n)[:, None] * n; s.y, s.x = np.mgrid[0:n, 0:n].astype(np.float32)
    def __call__(s, beta=1.5, ax=1., ay=1., lo=1., hi=1e9):
        f = np.hypot(s.fx * ax, s.fy * ay); f[0, 0] = 1; a = np.where((f >= lo) & (f <= hi), f ** -beta, 0); a[0, 0] = 0
        v = np.real(np.fft.ifft2(np.fft.fft2(s.r.standard_normal((s.n, s.n))) * a)); p, q = np.percentile(v, (.5, 99.5)); return np.clip((v - p) / (q - p), 0, 1).astype(np.float32)
    def warp(s, a, dx, dy): return map_coordinates(a, [s.y + dy, s.x + dx], order=1, mode='grid-wrap')
def normal(h, metres, depth):
    """h 0-1, depth in metres. OpenGL, Y up."""
    k = depth * h.shape[0] / metres; dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2 * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2 * k; l = 1 / np.sqrt(dx * dx + dy * dy + 1); return np.stack([-dx * l, dy * l, l], -1) * .5 + .5
def u8(a): return (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
def small(a, n): return a if a.shape[0] <= n else np.asarray(Image.fromarray(a).resize((n, n), Image.LANCZOS))
def save(name, bc, h, smooth, metres, depth=.002, metal=0., ao=1., kind='Concrete', source='own', nsize=1024, size=2048, extra=None):
    d = OUT + name; os.makedirs(d, exist_ok=True); n = bc.shape[0]; full = lambda v: np.broadcast_to(np.asarray(v, np.float32), (n, n)); Image.fromarray(small(u8(bc), size)).save(f'{d}/T_{name}_BC.jpg', quality=91)
    nn = normal(h, metres, depth) if extra is None else extra; Image.fromarray(small(u8(nn), nsize)).save(f'{d}/T_{name}_N.png', optimize=True)
    mas = [full(metal), full(ao), full(h), full(smooth)]; ms = 512 if metres <= 1.6 else 1024; Image.fromarray(np.dstack([small(u8(m), ms) for m in mas]), 'RGBA').save(f'{d}/T_{name}_MAS.png', optimize=True)
    json.dump(dict(name=name, surface=dict(Cloth='Fabric', Snow='Sand').get(kind, kind), metres=metres, normal=1, height=True, source=source), open(d + '/surface.json', 'w'), indent=1); print('ok', name, round(sum(os.path.getsize(f) for f in glob.glob(d + '/T_*[gG]')) / 1e6, 1), 'MB', flush=True)
def scan(i, size=2048):
    d = f'{RAW}/polyhaven/tex/{i}/'
    def im(k): a = Image.open(glob.glob(d + k + '.*')[0]); a = np.asarray(a if a.mode in ('I;16', 'I', 'F', 'L') else a.convert('RGB')).astype(np.float32); return a / (65535 if a.max() > 255 else 255)
    def fit(a): one = lambda b: np.asarray(Image.fromarray(b).resize((size, size), Image.LANCZOS)); return np.dstack([one(a[..., k]) for k in range(3)]) if a.ndim == 3 else one(a)
    arm = fit(im('arm')); h = im('disp'); h = fit(h if h.ndim == 2 else h[..., 0]); p, q = np.percentile(h, (1, 99)); return dict(bc=fit(im('diff')), n=fit(im('nor')), ao=arm[..., 0], s=1 - arm[..., 1], h=np.clip((h - p) / max(q - p, 1e-6), 0, 1), src='polyhaven:' + i)
def lum(a): return a @ np.array([.3, .59, .11], np.float32)
def recolour(bc, col, contrast=1.): l = lum(bc); m = l.mean(); return np.clip(np.asarray(col, np.float32) * (1 + (l / m - 1) * contrast)[..., None], 0, 1)
# ---------------------------------------------------------------- marble
def veins(z, width, bend=130, lo=2):
    a = z(2.1, 1, 1, lo); a = z.warp(a, (z(1.9) - .5) * bend, (z(1.9) - .5) * bend); return np.exp(-(np.abs(a - .5) / (width * (.3 + 1.4 * z(1.6)))) ** 2)
def white_marble(n, seed):
    z = N(n, seed); cloud = z(1.9, 1, 1.6); v = veins(z, .010) * sm(.35, .75, z(1.7)); v2 = veins(z, .03, 200) * sm(.4, .8, z(1.8)) * .55; c = mix((.875, .87, .855), (.70, .71, .715), np.clip(sm(.45, 1, cloud) * .55 + v2 * .6, 0, 1)); c = mix(c, (.44, .45, .47), np.clip(v * .75, 0, 1)); return c * (.985 + .03 * z(.7)[..., None])
def black_marble(n, seed):
    z = N(n, seed); v = veins(z, .0045, 170) * sm(.45, .7, z(1.8)); v2 = veins(z, .0022, 90, 4) * sm(.5, .75, z(1.5)) * .6; c = mix((.030, .030, .034), (.065, .066, .072), z(1.6)); return mix(c, (.78, .76, .72), np.clip(v * .8 + v2 * .6, 0, 1))
def scuffs(z): return np.clip(1 - .16 * z(1.5) - .22 * sm(.6, .95, z(1.1)) - .3 * sm(.82, .97, z(.9, 1, 6)), 0, 1)
@surface
def MarbleWhite(): z = N(2048, 11); save('MarbleWhite', white_marble(2048, 5), z(1.4), .80 * scuffs(z), 2.4, .0004, kind='Tile')
@surface
def MarbleBlack(): z = N(2048, 12); save('MarbleBlack', black_marble(2048, 6), z(1.4), .84 * scuffs(z), 2.4, .0004, kind='Tile')
@surface
def MarbleChecker():
    """4 x 4 slabs of 60 cm, no two cut from the same place, a little dirt in the joints and wear where people walk."""
    n = 2048; k = n // 4; r = np.random.default_rng(7); W = (white_marble(n, 21), white_marble(n, 22)); B = (black_marble(n, 23), black_marble(n, 24)); c = np.zeros((n, n, 3), np.float32); lift = np.zeros((n, n), np.float32); z = N(n, 25)
    for i in range(4):
        for j in range(4):
            s = ((W, B)[(i + j) % 2])[r.integers(2)]; y, x = r.integers(0, n - k, 2); c[i * k:(i + 1) * k, j * k:(j + 1) * k] = np.rot90(s[y:y + k, x:x + k], r.integers(4)) * r.uniform(.93, 1.03); lift[i * k:(i + 1) * k, j * k:(j + 1) * k] = r.uniform(0, 1)
    e = np.minimum(np.minimum(z.x % k, k - 1 - z.x % k), np.minimum(z.y % k, k - 1 - z.y % k)); joint = sm(2.6, 1.0, e); near = np.exp(-e / 14) * z(1.) * .35; c = mix(c, (.20, .185, .165), joint * .95); c *= (1 - near * .6)[..., None]; c *= (1 - .10 * sm(.55, .95, z(1.6)))[..., None]
    save('MarbleChecker', c, np.clip(.75 + .06 * lift - joint * .75, 0, 1), .86 * scuffs(z) * (1 - joint * .7) - near * .3, 2.4, .0025, ao=1 - joint * .5, kind='Tile')
@surface
def WhiteStone():
    """Sandstone under many coats of white paint: brush, runs, old chips painted over, rain dirt."""
    z = N(2048, 31); chips = sm(.60, .66, z(1.35)) * sm(.45, .6, z(1.8)); h = .55 + .20 * z(1.5) + .06 * z(1.0, 14, 1) - .28 * chips; dirt = sm(.45, 1, z(1.7, 1, 6)) * .5 + sm(.55, 1, z(1.6)) * .4; c = mix((.865, .855, .825), (.66, .635, .575), np.clip(dirt * .55 + chips * .12, 0, 1)); c *= (.97 + .05 * z(.9))[..., None]; save('WhiteStone', c, h, .34 + .10 * z(1.2) - .1 * chips, 2.5, .006)
@surface
def WhiteStoneSoot():
    """The same wall after a fire, for window heads: black tongues going up."""
    z = N(2048, 31); chips = sm(.60, .66, z(1.35)) * sm(.45, .6, z(1.8)); h = .55 + .20 * z(1.5) + .06 * z(1.0, 14, 1) - .28 * chips; tongue = np.clip(z(1.6, 1, 3.2) * 1.5 - .25 + (z(1.4) - .5) * .5, 0, 1); c = mix((.70, .665, .59), (.035, .032, .030), sm(.15, .8, tongue)); c = mix(c, (.42, .33, .24), sm(.02, .3, tongue) * sm(.5, .2, tongue) * .5); save('WhiteStoneSoot', c, h, .22 - .12 * tongue, 2.5, .007)
@surface
def WhitePaint():
    """Oil paint on wood and plaster: panelling, doors, mouldings, ceilings."""
    z = N(1024, 41); b = z(.8, 22, 1); c = mix((.885, .875, .845), (.80, .785, .74), sm(.35, 1, z(1.7)) * .6); c *= (.99 + .015 * b)[..., None]; save('WhitePaint', c, .5 + .35 * b + .15 * z(1.4), .50 + .08 * z(1.3) - .06 * b, 1.6, .0010, kind='Wood')
def plaster(name, a, b, seed): z = N(1024, seed); h = .5 + .3 * z(1.1, 3, 1) + .2 * z(1.4); save(name, mix(a, b, sm(.3, 1, z(1.7)) * .7), h, .30 + .08 * z(1.3), 2.4, .0016, kind='Plaster')
@surface
def CreamPaint(): plaster('CreamPaint', (.82, .765, .64), (.72, .655, .52), 42)
@surface
def YellowPaint(): plaster('YellowPaint', (.83, .68, .36), (.72, .56, .27), 43)
@surface
def StoneGrey():
    """Limestone that has stood outside for two hundred years: carved eagles, plinths, urns, the oath stone."""
    z = N(1024, 33); p = sm(.72, .80, z(1.0)); h = .5 + .25 * z(1.5) + .2 * z(.9) - .35 * p; c = mix((.50, .48, .435), (.33, .315, .285), z(1.6)); c = mix(c, (.20, .19, .17), p * .6 + sm(.55, 1, z(1.6, 1, 4)) * .45); c = mix(c, (.50, .49, .33), sm(.72, .80, z(1.25)) * sm(.5, .7, z(1.7)) * .5); c *= (.93 + .13 * z(.7))[..., None]; save('StoneGrey', c, h, .16 + .06 * z(1.), 1.2, .004)
# ---------------------------------------------------------------- silk
def leaf(d, x, y, a, L, W, bend=0., lobes=0, fill=255, rib=0):
    """One leaf from (x, y) in direction a (0 = up), bending, with lobes like acanthus. rib: the middle vein in that tone."""
    A, B, M = [], [], []; px, py, an = x, y, a; n = 36
    for i in range(n + 1):
        t = i / n; w = W * np.sin(np.pi * min(1, t ** .72)) * (1 + (.30 * np.sin(lobes * 2 * np.pi * t - .8) if lobes else 0)); nx, ny = np.cos(an), np.sin(an); A.append((px + nx * w, py + ny * w)); B.append((px - nx * w, py - ny * w)); M.append((px, py)); an += bend / n; px += np.sin(an) * L / n; py -= np.cos(an) * L / n
    d.polygon(A + B[::-1], fill=fill)
    if rib is not None: d.line(M[3:-5], fill=rib, width=max(2, int(W * .10)))
def motif(w=800, h=1200):
    """The big figure of the damask: a pomegranate among palm leaves."""
    im = Image.new('L', (w, h)); d = ImageDraw.Draw(im); c = w / 2
    for s in (-1, 1):
        for L, W, a, b, y in ((330, 40, .95, -1.5, 860), (300, 38, .62, -1.1, 740), (270, 36, .40, -1.0, 600)): leaf(d, c + s * 14, y, s * a, L, W, s * b, 5)
        for L, W, a, b, y in ((210, 25, 2.2, 1.3, 850), (190, 22, 1.55, 1.5, 990)): leaf(d, c + s * 10, y, s * a, L, W, s * b, 4)
        leaf(d, c + s * 30, 470, s * .30, 250, 30, -s * .5, 5); leaf(d, c + s * 60, 520, s * .85, 230, 26, -s * 1.3, 4)
        for i in range(9): t = i / 8; r = 15 - 7 * t; px = c + s * (110 + 190 * np.sin(t * 2.5)); py = 1010 - t * 620; d.ellipse([px - r, py - r, px + r, py + r], fill=255)
    leaf(d, c, 520, 0, 320, 40, 0, 5); d.ellipse([c - 82, 520, c + 82, 740], fill=255); d.ellipse([c - 60, 545, c + 60, 716], fill=0)
    for i in range(-3, 4):
        for j in range(-4, 5):
            px, py = c + i * 30 + (j % 2) * 15, 630 + j * 22
            if (px - c) ** 2 / 50 ** 2 + (py - 630) ** 2 / 76 ** 2 < 1: d.ellipse([px - 8, py - 8, px + 8, py + 8], fill=255)
    d.rectangle([c - 7, 740, c + 7, 1080], fill=255); leaf(d, c, 1160, 0, 130, 34, 0, 3); return np.asarray(im, np.float32) / 255
def small_motif(w=800, h=1200):
    im = Image.new('L', (w, h)); d = ImageDraw.Draw(im); c, m = w / 2, h / 2
    for k in range(8): a = k * np.pi / 4; big = k % 2 == 0; leaf(d, c + np.sin(a) * 26, m - np.cos(a) * 26, a, 170 if big else 120, 34 if big else 22, 0, 3 if big else 0)
    d.ellipse([c - 30, m - 30, c + 30, m + 30], fill=0); d.ellipse([c - 18, m - 18, c + 18, m + 18], fill=255)
    for k in range(8): a = (k + .5) * np.pi / 4; px, py = c + np.sin(a) * 215, m - np.cos(a) * 215; d.ellipse([px - 11, py - 11, px + 11, py + 11], fill=255)
    return np.asarray(im, np.float32) / 255
def damask(second=False):
    """1.2 m square: figures 40 x 60 cm, every other column half a step down, in a net of pointed ovals."""
    S = 2400; a = np.zeros((S, S), np.float32); m, q = motif(), small_motif(); y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    for i in range(3):
        for j in range(2):
            for t, ox, oy in ((m, 0, 0), (q if second else m, 400, 600)): ix = np.ix_((np.arange(1200) + j * 1200 + oy) % S, (np.arange(800) + i * 800 + ox) % S); a[ix] = np.maximum(a[ix], t)
    w = 200 * (1 - np.cos(2 * np.pi * (y / 1200))); xm = np.abs(x % 800 - 400); dist = np.minimum(np.abs(xm - w), np.abs(800 - xm - w)); a = np.maximum(a * (dist > 26), dist < 7); return np.asarray(Image.fromarray(a.astype(np.float32)).resize((2048, 2048), Image.LANCZOS)).clip(0, 1)
def silk(name, ground, figure, seed, second=False, moire=0., sheen=(.30, .52)):
    z = N(2048, seed); f = gaussian_filter(damask(second), .7, mode='wrap'); slub = z(.55, 1, 26); warpt = z(.45, 30, 1); twill = np.sin((z.x + z.y) * np.pi / 2) * .5 + .5; g = np.full((2048, 2048), .5, np.float32)
    if moire: p = z.y / 2048 * 330 + (z(2.2, 1, .45) - .5) * 26; mo = np.abs(np.sin(p * np.pi)) * np.abs(np.sin((p + (z(2.0, 1, .3) - .5) * 3) * np.pi)); g = gaussian_filter(mo, 1.2, mode='wrap'); g = (g - g.min()) / (np.ptp(g) + 1e-6)
    c = mix(ground, figure, f * (1 - moire * .35)); c = c * (1 + (slub[..., None] - .5) * .16 + (warpt[..., None] - .5) * .07 + (g[..., None] - .5) * moire * .55)
    old = sm(.55, 1, z(1.8)); c = mix(c, lum(c)[..., None] * np.array([1.1, 1., .85]), old * .22); h = .35 + .35 * f + .16 * twill * (1 - f) + .12 * slub; save(name, c, h, sheen[0] + (sheen[1] - sheen[0]) * f + .08 * (slub - .5) + .14 * moire * (g - .5), 1.2, .0011, kind='Plaster')
@surface
def SilkRed(): silk('SilkRed', (.42, .055, .065), (.59, .115, .10), 51)
@surface
def SilkBlue(): silk('SilkBlue', (.085, .15, .36), (.20, .31, .56), 52, True)
@surface
def SilkBlueGold(): silk('SilkBlueGold', (.075, .135, .33), (.66, .53, .27), 52, True)
@surface
def SilkGreen(): silk('SilkGreen', (.155, .285, .195), (.235, .385, .265), 53, moire=.8)
@surface
def SilkGold(): silk('SilkGold', (.70, .54, .26), (.84, .71, .43), 54, True)
@surface
def WallpaperBedroom():
    """Upstairs: pale blue-green, climbing branches in flower, printed by hand, browned and lifting at the seams (every 60 cm)."""
    S = 2048; im = Image.new('RGB', (S * 2, S * 2), (167, 186, 176)); d = ImageDraw.Draw(im); r = np.random.default_rng(55); R3 = (0, -2 * S, 2 * S)
    def L3(x, y, *a, col, rib): [leaf(d, x + ox, y + oy, *a, fill=col, rib=rib) for ox in R3 for oy in R3]
    for col in range(4):
        x0 = (col + .5) * S / 2; ph = r.uniform(0, 6); P = [(x0 + 150 * np.sin(4 * np.pi * t + ph) + 40 * np.sin(10 * np.pi * t + ph), 2 * S * (1 - t)) for t in np.linspace(0, 1, 300)]
        for ox in R3: d.line([(p + ox, q) for p, q in P], fill=(96, 84, 66), width=13)
        for i in range(6, 296, 7):
            x, y = P[i]; s = 1 if (i // 7) % 2 else -1; a = s * r.uniform(.5, 1.3); g = (int(r.integers(70, 105)), int(r.integers(105, 130)), int(r.integers(72, 98))); L3(x, y, a, r.uniform(120, 210), r.uniform(20, 34), -s * r.uniform(.2, .9), col=g, rib=(150, 160, 130))
            if i % 21 == 6:
                fx, fy = x - s * r.uniform(110, 170), y - r.uniform(20, 90); d.line([(x, y), (fx, fy)], fill=(96, 84, 66), width=7); pc = ((196, 132, 124), (222, 205, 184), (170, 92, 88))[r.integers(3)]
                for k in range(6): L3(fx, fy, k * np.pi / 3 + ph, 66, 25, .3, col=pc, rib=tuple(int(v * .8) for v in pc))
                d.ellipse([fx - 13, fy - 13, fx + 13, fy + 13], fill=(190, 160, 80))
    c = np.asarray(im.resize((S, S), Image.LANCZOS), np.float32) / 255; z = N(S, 56); seam = np.exp(-(np.minimum(z.x % (S // 4), S // 4 - z.x % (S // 4)) / 5) ** 2); damp = sm(.5, .95, z(1.8)); c = mix(c, c * np.array([.80, .70, .52]), np.clip(damp * .35 + seam * .5, 0, 1)); c *= (.95 + .09 * z(.8))[..., None]; save('WallpaperBedroom', c, .5 + .2 * z(1.2) + .3 * seam, .20 + .05 * z(1.2), 2.4, .0012, kind='Plaster')
@surface
def WallpaperNursery():
    """Cream paper with stars, rocking horses and sprigs, faded."""
    S = 2048; im = Image.new('RGB', (S, S), (222, 210, 184)); d = ImageDraw.Draw(im); k = S // 8
    for i in range(8):
        for j in range(8):
            x, y = (i + .5) * k, (j + .5) * k
            if (i + j) % 2 == 0: d.polygon([(x + np.sin(a * np.pi / 5) * (34 if a % 2 == 0 else 14), y - np.cos(a * np.pi / 5) * (34 if a % 2 == 0 else 14)) for a in range(10)], fill=(116, 138, 158))
            elif j % 2 == 0:
                c = (170, 94, 82); d.ellipse([x - 40, y - 18, x + 30, y + 16], fill=c); d.polygon([(x + 14, y - 8), (x + 34, y - 52), (x + 62, y - 36), (x + 58, y - 26), (x + 42, y - 28), (x + 32, y + 4)], fill=c); d.polygon([(x - 36, y - 8), (x - 60, y + 18), (x - 48, y + 20), (x - 30, y + 4)], fill=c)
                for q in (-30, -18, 14, 24): d.line([x + q, y + 8, x + q * 1.25, y + 46], fill=c, width=8)
                d.arc([x - 74, y - 62, x + 74, y + 60], 32, 148, fill=(100, 78, 58), width=7)
            else:
                for q in range(-2, 3): leaf(d, x, y + 34, q * .5, 66, 9, q * .2, fill=(122, 142, 104), rib=None)
    c = np.asarray(im, np.float32) / 255; z = N(S, 57); c = mix(c, c * np.array([.84, .74, .58]), sm(.45, 1, z(1.8)) * .4); c *= (.95 + .08 * z(.8))[..., None]; save('WallpaperNursery', c, .5 + .3 * z(1.2), .18, 1.6, .0008, kind='Plaster')
# ---------------------------------------------------------------- floors, wood, cloth
def soft(n, k): return np.clip((n - np.array([.5, .5, 1])) * np.array([k, k, 1]) + np.array([.5, .5, 1]), 0, 1)
@surface
def Parquet(): s = scan('herringbone_parquet'); z = N(2048, 61); c = recolour(s['bc'], (.44, .255, .135), 1.15) * .55 + s['bc'] * np.array([.80, .64, .50]) * .45; save('Parquet', c * (1 - .14 * sm(.5, 1, z(1.6)))[..., None], s['h'], np.clip(.74 * scuffs(z) + (s['s'] - s['s'].mean()) * .6, 0, 1), 2.6, ao=s['ao'], kind='Wood', source=s['src'], extra=soft(s['n'], .55))
def wood(name, i, col, contrast, metres, sm0, flat=0): s = scan(i); b = s['bc']; b = b / np.clip(gaussian_filter(lum(b), flat, mode='wrap') / lum(b).mean(), .3, 3)[..., None] if flat else b; z = N(2048, 62); save(name, recolour(b, col, contrast) * (.95 + .08 * z(1.6))[..., None], s['h'], np.clip(sm0 * (1 - .12 * z(1.3)), 0, 1), metres, kind='Wood', source=s['src'], extra=soft(s['n'], .4))
@surface
def MahoganyFlame(): wood('MahoganyFlame', 'rosewood_veneer1', (.265, .098, .050), 1.25, 1.2, .74)
@surface
def Mahogany(): wood('Mahogany', 'sapele_veneer', (.235, .088, .048), 1.7, 1.0, .68, 150)
@surface
def WalnutDark(): wood('WalnutDark', 'sapele_veneer', (.125, .072, .045), 1.8, 1.0, .5, 150)
@surface
def CarpetRed():
    """Deep pile, one shade in the other: a small net of leaves, crushed where people walked."""
    z = N(2048, 71); f = np.asarray(Image.fromarray(np.tile(small_motif(), (2, 3))).resize((2048, 2048), Image.LANCZOS)).clip(0, 1); tuft = np.sin(z.x * np.pi / 4) * np.sin(z.y * np.pi / 4) * .5 + .5; n = z(.35); c = mix((.355, .030, .038), (.455, .060, .055), f * .8); c = c * (.72 + .18 * tuft[..., None] + .36 * n[..., None]); c *= (1 - .22 * sm(.5, 1, z(1.7)))[..., None]; save('CarpetRed', c, .35 * tuft + .45 * n + .2 * f, .07, 1.2, .0025, kind='Cloth')
def cloth(name, i, col, contrast, metres, smooth): s = scan(i, 1024); z = N(1024, 72); save(name, recolour(s['bc'], col, contrast) * (.90 + .16 * z(1.7))[..., None], s['h'], np.clip(smooth + (s['s'] - s['s'].mean()) * .5, 0, 1), metres, ao=s['ao'], kind='Cloth', source=s['src'], extra=s['n'])
@surface
def VelvetRed(): cloth('VelvetRed', 'velour_velvet', (.36, .030, .040), 1.5, .8, .30)
@surface
def VelvetBlue(): cloth('VelvetBlue', 'velour_velvet', (.060, .105, .28), 1.5, .8, .30)
@surface
def VelvetGreen(): cloth('VelvetGreen', 'velour_velvet', (.085, .19, .125), 1.5, .8, .30)
@surface
def VelvetGold(): cloth('VelvetGold', 'velour_velvet', (.62, .45, .19), 1.5, .8, .34)
@surface
def LinenWhite(): cloth('LinenWhite', 'rough_linen', (.80, .775, .72), 1.3, .5, .18)
@surface
def LinenGrey(): cloth('LinenGrey', 'poly_wool_herringbone', (.33, .34, .33), 1.4, .5, .14)
@surface
def LeatherOxblood(): cloth('LeatherOxblood', 'brown_leather', (.20, .045, .040), 1.3, .7, .52)
@surface
def LeatherBlack(): cloth('LeatherBlack', 'brown_leather', (.040, .038, .038), 1.2, .7, .50)
@surface
def Fur():
    """Long brown fur, combed one way, matted."""
    z = N(1024, 74); a = z(.55, 1, 16); w = z.warp(a, (z(1.8) - .5) * 60, (z(1.6) - .5) * 20); c = mix((.085, .050, .032), (.33, .215, .135), np.clip(w * 1.25 - .1, 0, 1)); c *= (.62 + .6 * z(1.7))[..., None]; save('Fur', c, w, .14 + .12 * w, .6, .006, kind='Cloth')
@surface
def LinenBlood():
    """A sheet somebody bled on, days ago. Blood soaks: a pale ring of water, a wide soft border, brown-red, never black (black with a hard edge was a cow hide)."""
    s = scan('rough_linen', 1024); z = N(1024, 75); c = recolour(s['bc'], (.62, .58, .50), 1.3) * (.82 + .24 * z(1.7))[..., None]; v = z(1.9) + .05 * (z(1.0, 1, 1, 12) - .5); halo = sm(.70, .78, v) * (1 - sm(.80, .88, v)); b = sm(.76, .92, v); c = mix(c, (.50, .40, .31), halo * .6); c = mix(c, (.335, .135, .095), b * .88); c = mix(c, (.215, .075, .052), sm(.90, 1., v) * .7)
    old = z(1.8); c = mix(c, (.44, .37, .27), (sm(.70, .74, old) * .22 + np.exp(-((old - .70) / .012) ** 2) * .20)); save('LinenBlood', c, s['h'], .12 + .06 * b, 1.0, ao=s['ao'], kind='Cloth', source=s['src'], extra=s['n'], size=1024)
@surface
def OakOld(): z = N(1024, 76); g = z(.95, 1, 24); st = sm(.93, .99, np.abs(((z.x / 1024 * 10) % 1) - .5) * 2); c = mix((.045, .032, .024), (.17, .115, .075), g) * (.8 + .35 * z(1.6))[..., None]; save('OakOld', c * (1 - .75 * st)[..., None], .5 + g * .5 - st * .5, .20 + .1 * g, .9, .003, kind='Wood', size=1024)
@surface
def BarkWood(): z = N(1024, 77); g = z(1.0, 1, 7); save('BarkWood', mix((.10, .075, .055), (.34, .28, .22), g) * (.7 + .5 * z(1.5))[..., None], g, .10, .8, .012, kind='Wood', size=1024)
# ---------------------------------------------------------------- metal
@surface
def BarrelRust(): z = N(1024, 87); c = mix((.21, .095, .045), (.10, .050, .032), z(1.2)); p = sm(.60, .66, z(1.4)); c = mix(c, (.12, .17, .19), p * .85); c = mix(c, (.020, .018, .017), sm(.50, .9, z(1.6)) * .75); save('BarrelRust', c, .5 + .3 * z(.9) + .2 * p, .14 + .22 * p, 1.0, .002, metal=.25 * p, kind='Metal', size=1024)
@surface
def GoldLeaf():
    """Squares of leaf, laid over each other, rubbed through to the red ground here and there."""
    n = 1024; z = N(n, 81); k = n // 8; w1, w2 = 6 * z(1.5), 6 * z(1.5); seam = np.minimum((z.x + w1) % k, (z.y + w2) % k); lap = np.exp(-(seam / 1.8) ** 2); worn = sm(.80, .92, z(1.0)); r = np.random.default_rng(8); tone = np.repeat(np.repeat(r.uniform(-.05, .05, (8, 8)), k, 0), k, 1)
    c = mix((.88, .66, .30), (.74, .50, .19), z(1.4)) * (1 + tone + lap * .08)[..., None]; c = mix(c, (.36, .13, .07), worn * .85); save('GoldLeaf', c, .5 + .2 * lap + .3 * z(1.1) - .3 * worn, .66 - .22 * z(1.2) - .3 * worn, .64, .0009, metal=1 - worn * .95, kind='Metal')
def metal(name, col, col2, smooth, seed, wear=.3, metres=.8, rust=None, depth=.0004):
    z = N(1024, seed); w = sm(.35, 1, z(1.15)) * wear; c = mix(col, col2, np.clip(w * 1.6 + .25 * z(1.7), 0, 1)); ru = sm(.76, .84, z(1.0)) if rust else 0 * w; c = mix(c, rust or col, ru); g = z(1.0); save(name, c, .5 + .3 * g - .3 * w, smooth - .35 * w - .10 * g - .3 * ru, metres, depth, metal=1 - ru * .9 - w * .3, kind='Metal')
@surface
def Brass(): metal('Brass', (.80, .60, .29), (.46, .32, .15), .80, 82, .35)
@surface
def Bronze(): metal('Bronze', (.33, .21, .12), (.17, .20, .15), .56, 83, .5)
@surface
def Silver(): metal('Silver', (.80, .79, .76), (.30, .28, .25), .84, 84, .35)
@surface
def Iron(): metal('Iron', (.095, .092, .092), (.055, .052, .050), .42, 85, .5, rust=(.21, .10, .05))
@surface
def SteelGrey(): z = N(1024, 86); chip = sm(.80, .83, z(1.0)); c = mix((.36, .40, .385), (.29, .32, .305), z(1.6)); c = mix(c, (.22, .13, .08), chip); save('SteelGrey', c, .7 + .1 * z(.9) - .6 * chip, .42 - .22 * chip - .1 * z(1.4), 1.2, .0008, metal=chip * .5, kind='Metal')
# ---------------------------------------------------------------- 1814, below, outside
@surface
def Brick1814(): s = scan('medieval_red_brick'); z = N(2048, 91); soot = np.clip(sm(.25, .85, z(1.5, 1, 2.)) * 1.1 + .22 * (1 - s['h']), 0, 1); c = s['bc'] * np.array([.74, .62, .58]); lime = sm(.62, .72, z(1.3)) * sm(.5, .8, z(1.7)) * s['h']; c = mix(c, (.62, .585, .52), lime * .55); c = mix(c, (.022, .020, .019), soot * .88); save('Brick1814', c, s['h'], np.clip(s['s'] * .6 + .16 * soot, 0, 1), 2.4, ao=s['ao'], source=s['src'], extra=s['n'])
@surface
def BunkerConcrete(): s = scan('concrete_wall_008'); z = N(2048, 92); run = sm(.55, 1, z(1.3, 1, 14)); c = recolour(s['bc'], (.43, .435, .415), 1.3); c = mix(c, (.20, .19, .165), run * .45 + sm(.55, 1, z(1.7)) * .3); save('BunkerConcrete', c, s['h'], .22 + .22 * run, 2.6, ao=s['ao'], source=s['src'], extra=s['n'])
@surface
def BunkerPaint():
    """Pale green oil paint on concrete, blistered."""
    s = scan('concrete_wall_008'); z = N(2048, 93); chip = sm(.66, .69, z(1.3)); c = mix((.45, .54, .455), (.37, .45, .375), sm(.3, 1, z(1.6))); c = mix(c, recolour(s['bc'], (.40, .395, .37)), chip); rim = np.clip(chip * (1 - chip) * 4, 0, 1); c = mix(c, (.20, .17, .12), sm(.6, 1, z(1.3, 1, 14)) * .35 + rim * .3); save('BunkerPaint', c, np.clip(.6 + .1 * s['h'] - .45 * chip, 0, 1), .46 - .28 * chip, 2.6, .003, source=s['src'])
@surface
def Snow(): z = N(2048, 95); h = .55 * z(2.2) + .30 * z(1.5) + .10 * z(.8); c = mix((.765, .795, .84), (.905, .92, .935), sm(.1, .8, h)); dirt = sm(.88, .96, z(1.1)) * sm(.5, .8, z(1.8)); save('Snow', mix(c, (.42, .39, .34), dirt * .5), h, .24 + .35 * sm(.78, .9, z(.1)), 3.2, .05, kind='Snow')
@surface
def SnowGrass(): s = scan('snow_03'); c = mix(s['bc'] * np.array([.95, .97, 1.02]), (.86, .885, .925), sm(.25, .75, s['h']) * .5); save('SnowGrass', c, s['h'], s['s'] * .8, 2.2, ao=s['ao'], kind='Snow', source=s['src'], extra=s['n'])
@surface
def HedgeSnow():
    """Clipped box hedge in winter: thousands of small leaves, frost, snow caught in the gaps."""
    n = 1024; im = Image.new('RGB', (n, n), (9, 13, 8)); hm = Image.new('L', (n, n), 0); d, e = ImageDraw.Draw(im), ImageDraw.Draw(hm); r = np.random.default_rng(98)
    for k in range(9000):
        x, y, a, L = r.uniform(0, n), r.uniform(0, n), r.uniform(0, 6.28), r.uniform(9, 19); t = k / 9000; g = .35 + .65 * t; c = (int((34 + r.uniform(-10, 16)) * g), int((54 + r.uniform(-12, 20)) * g), int((26 + r.uniform(-6, 10)) * g)); c = tuple(int(v + (205 - v) * .75) for v in c) if r.random() < .05 + .07 * t else c
        for ox in (0, -n, n):
            for oy in (0, -n, n):
                if -30 < x + ox < n + 30 and -30 < y + oy < n + 30: leaf(d, x + ox, y + oy, a, L, L * .30, .3, 0, fill=c, rib=tuple(int(v * 1.25) for v in c)); leaf(e, x + ox, y + oy, a, L, L * .30, .3, 0, fill=int(60 + 190 * t), rib=None)
    h = np.asarray(hm, np.float32) / 255; z = N(n, 99); s = sm(.66, .80, z(1.3)) * sm(.35, .7, 1 - h + .3 * z(.6)); c = mix(np.asarray(im, np.float32) / 255, (.86, .89, .93), s * .85); save('HedgeSnow', c, np.clip(h + .25 * s, 0, 1), .30 - .12 * s, 1.0, .02, ao=.35 + .65 * h, kind='Grass')
@surface
def Ash():
    """Fine grey ash with flakes of burnt paper and bits of charcoal."""
    z = N(2048, 96); h = .5 * z(2.) + .3 * z(1.3); c = mix((.205, .20, .195), (.46, .45, .435), sm(.15, .85, h)); fl = sm(.74, .76, z(.75)) * sm(.4, .7, z(1.6)); c = mix(c, (.62, .605, .58), fl * .7); co = sm(.80, .82, z(.95)); save('Ash', mix(c, (.030, .028, .027), co), np.clip(h + .18 * fl + .3 * co, 0, 1), .10, 2.4, .022, kind='Dirt')
@surface
def FrozenSoil(): z = N(2048, 97); h = .45 * z(1.8) + .45 * z(1.); fr = sm(.55, .8, h + .15 * z(.6) - .1); save('FrozenSoil', mix(mix((.085, .062, .045), (.19, .15, .115), h), (.72, .77, .82), fr * .75), h, .18 + .2 * fr, 2.0, .035, kind='Dirt')
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for k in sys.argv[1:] or ALL: ALL[k]()
