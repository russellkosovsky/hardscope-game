"""Decals of the ruined White House, two atlases of 4 x 4 cells of 512, drawn here: T_RuinDecals (blood, bullets, claws, water, leaves; with normals) and T_Scrawls (what frightened people wrote on the walls, in a hand of our own); T_WallStory, 2 x 2, four writings for one place each; T_WallCalls, the operator's list; T_SnowBlood, 2 x 2, blood for snow only.
The order of the cells is fixed (PROPS.md, Decals): the dressers count on it.
  $VENV/python Tools/maps/whitehouse/ruin_decals.py [RuinDecals|Scrawls|WallStory|SnowBlood] [cell ...]      with numbers only those cells are painted anew"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter as blur, map_coordinates
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from surfaces import N, sm, mix, u8, ROOT
TEX = os.environ.get('HS_LOOK') or ROOT + '/Assets/Game/Maps/WhiteHouse/Textures'; S = 1024; OUT = 512
y, x = np.mgrid[0:S, 0:S].astype(np.float32); X, Y = x / S, y / S; TAU = math.tau
EDGE = sm(.012, .07, X) * sm(.012, .07, 1 - X) * sm(.012, .07, Y) * sm(.012, .07, 1 - Y)
def g(seed, b=1.6, ax=1., ay=1., lo=1., hi=1e9): return N(S, seed)(b, ax, ay, lo, hi)
def rng(s): return np.random.default_rng(s)
def cl(a): return np.clip(a, 0, 1)
class Pen:
    """A mask one draws on, coordinates 0 to 1 with y down."""
    def __init__(s, k=1): s.k = k; s.im = Image.new('L', (S * k, S * k)); s.d = ImageDraw.Draw(s.im); s.n = S * k
    def line(s, p, w, v=255): q = [(a * s.n, b * s.n) for a, b in p]; s.d.line(q, fill=int(v), width=max(1, int(round(w * s.n))), joint='curve')
    def dot(s, a, b, r, r2=None, v=255): r2 = r2 or r; s.d.ellipse([(a - r) * s.n, (b - r2) * s.n, (a + r) * s.n, (b + r2) * s.n], fill=int(v))
    def poly(s, p, v=255): s.d.polygon([(a * s.n, b * s.n) for a, b in p], fill=int(v))
    def get(s, soft=0): a = np.asarray(s.im if s.k == 1 else s.im.resize((S, S), Image.LANCZOS), np.float32) / 255; return blur(a, soft) if soft else a
def cracks(seed, n, w=1.5):
    """Lines of a dried skin: borders between cells."""
    from scipy.spatial import cKDTree
    r = rng(seed); p = r.random((n, 2)) * S; q = np.dstack([x + 14 * (g(seed + 1, 1.2) - .5) * 2, y + 14 * (g(seed + 2, 1.2) - .5) * 2]).reshape(-1, 2); d, _ = cKDTree(p).query(q, k=2); return sm(w * 2.2, w * .5, (d[:, 1] - d[:, 0]).reshape(S, S))
# ---------------------------------------------------------------- blood: three weeks old, brown where thin, nearly black where it stood
THIN, MID, THICK = (.360, .062, .032), (.235, .024, .015), (.105, .013, .010)
def dried(thick, seed, skin=0.):
    """Colour, cover and height from how much blood there was (0 to 1)."""
    t = cl(thick); f = g(seed, 1.1); c = mix(mix(THIN, MID, sm(.12, .5, t + (f - .5) * .25)), THICK, sm(.45, .95, t + (f - .5) * .3)); a = sm(.02, .30, t) * (.62 + .36 * sm(.2, .7, t)) * (.90 + .1 * f)
    if skin: k = cracks(seed + 5, 420, 1.4) * sm(.55, .9, t) * skin * sm(.35, .7, g(seed + 6, 1.8)); c = c + np.array((.07, .035, .02)) * k[..., None] * .5; a = a * (1 - .22 * k)
    return c, a, blur(t, 1.5) * .5
def rim(body, w=9): e = blur(body, w); return cl(body * (1 - e) * 2.2)
def pool(seed, long=1., fingers=.34, at=(.5, .5), r=.30):
    ang = np.arctan2(Y - at[1], (X - at[0]) / long); d = np.hypot((X - at[0]) / long, Y - at[1]); q = d + (g(seed, 2.5) - .5) * fingers * 1.25 + (g(seed + 1, 1.9, lo=4) - .5) * .05; body = sm(r, r - .012, q); inner = sm(r, r - .16, q); return body, inner, q
def drops(seed, n, near, spread, size=.006):
    r = rng(seed); p = Pen(2)
    for _ in range(n): a = r.uniform(0, TAU); l = near + abs(r.normal(0, spread)); s = min(.022, r.exponential(size) + .0012); px, py = .5 + math.cos(a) * l, .5 + math.sin(a) * l; p.dot(px, py, s * r.uniform(.8, 1.25), s)
    return p.get(.8)
def PoolA():
    b, i, q = pool(3); halo = sm(.345, .295, q) * .16; f = g(9, 1.5); t = np.maximum(b * (.40 + .52 * i * (.65 + .6 * f)) + rim(b) * .34, np.maximum(halo, drops(5, 70, .32, .07) * .62)); return dried(t, 20, 1.)
def PoolB():
    """Ran out along the joints of the floor, then somebody stepped back out of it and wiped."""
    b, i, q = pool(31, 1.45, .30, (.44, .46), .21); p = Pen(2); r = rng(4)
    for (a, c), (e, f), w in (((.30, .58), (.27, .80), .020), ((.36, .60), (.38, .72), .026)): m = 24; [p.dot(a + (e - a) * j / m + .006 * math.sin(j * .7), c + (f - c) * j / m, w * (1 - .55 * j / m)) for j in range(m + 1)]
    run = sm(.35, .6, p.get(5) + (g(33, 1.2) - .5) * .35); st = g(35, .9, 1, 16, lo=2); wx, wy = (X - .68) * .8 + (Y - .60) * .6, (Y - .60) * .8 - (X - .68) * .6; st = map_coordinates(st, [(wx * S) % S, (wy * S) % S], order=1, mode='grid-wrap')
    wipe = sm(.16, .05, np.abs(wy + .02 * np.sin(wx * 14))) * sm(-.22, -.05, wx) * sm(.30, .02, wx) * sm(.24, .66, st) * 1.5; t = np.maximum.reduce([b * (.42 + .5 * i * (.6 + .6 * g(36, 1.5))) + rim(b) * .32, run * .66, wipe * .40, sm(.25, .20, q) * .14, drops(37, 40, .30, .06) * .6]); return dried(t, 40, .9)
def streaks(seed, stretch=22, b=.85): return g(seed, b, 1, stretch, lo=2)
def TrailA():
    """A body was pulled along: a broad smear with the grain of cloth, one arm beside it. From the bottom to the top; the ends run out, so that several can follow each other."""
    mid = .47 + .035 * np.sin(Y * 5.3 + .6) + .012 * np.sin(Y * 17); u = np.abs(X - mid); a = streaks(51); b = streaks(52, 9, 1.3); wide = .165 + .03 * np.sin(Y * 7 + 2); env = sm(wide + .03, wide - .08, u + (b - .5) * .10); t = env * (.10 + .62 * sm(.38, .78, a) + .16 * b)
    arm = .755 - .05 * Y + .022 * np.sin(Y * 11 + 1); e2 = sm(.030, .008, np.abs(X - arm + (b - .5) * .03)) * sm(.30, .6, streaks(53, 14)) * sm(.35, .6, g(54, 1.5, 1, 4)); t = np.maximum(t, e2 * .5); patch = sm(.60, .85, g(55, 1.6)) * env * .30; en = .26 * g(58, 1.0, 1, 30); t = (t + patch) * sm(.02, .12, Y - en) * sm(.02, .12, 1 - Y - .26 * g(59, 1.0, 1, 30)); t = np.maximum(t, drops(56, 34, .22, .12, .004) * .5 * (np.abs(X - .5) < .36)); return dried(t, 57)
def TrailB():
    """Two heels and a coat that hardly touched."""
    t = np.zeros((S, S), np.float32); b = streaks(62, 8, 1.3)
    for k, (c, w, s) in enumerate(((.36, .040, 63), (.60, .032, 64))): m = c + .030 * np.sin(Y * 6 + k * 1.3) + .008 * np.sin(Y * 31 + k); u = np.abs(X - m + (b - .5) * .022); lift = sm(.22, .46, g(65 + k, 1.4, 1, 5)); t = np.maximum(t, sm(w, w * .35, u) * (.18 + .66 * sm(.30, .75, streaks(s))) * (.25 + .75 * lift) + rim(sm(w, w * .8, u), 5) * .16 * lift)
    cloth = sm(.26, .10, np.abs(X - .48 + (b - .5) * .12)) * sm(.62, .86, streaks(66, 16)) * .30; t = np.maximum(t, cloth) * sm(.02, .12, Y - .2 * g(68, 1.0, 1, 30)) * sm(.02, .12, 1 - Y - .2 * g(69, 1.0, 1, 30)); return dried(t, 67)
def seg(ax, ay, bx, by, ra, rb):
    """Distance to a finger bone with two radii, below 0 inside."""
    px, py = X - ax, Y - ay; dx, dy = bx - ax, by - ay; t = cl((px * dx + py * dy) / (dx * dx + dy * dy + 1e-9)); return np.hypot(px - dx * t, py - dy * t) - (ra + (rb - ra) * t)
def smin(a, b, k): h = cl(.5 + .5 * (b - a) / k); return b + (a - b) * h - k * h * (1 - h)
def hand(cx, cy, size, rot=0, flip=1, seed=0, spread=1., curl=0.):
    """Pressure of a hand laid on a wall, 0 to 1: heel and ball of the palm, a hollow in the middle, three pads a finger. size = height in the cell."""
    r = rng(seed); a0 = math.radians(rot); k = size / 1.0
    def P(u, v): u *= flip * k; v *= k; return cx + u * math.cos(a0) - v * math.sin(a0), cy + u * math.sin(a0) + v * math.cos(a0)
    palm = seg(*P(-.105, .055), *P(.105, .060), .072 * k, .060 * k); palm = smin(palm, seg(*P(-.095, .20), *P(-.055, .33), .092 * k, .070 * k), .05 * k); palm = smin(palm, seg(*P(.095, .14), *P(.050, .335), .072 * k, .070 * k), .07 * k); press = np.exp(-(np.hypot((X - P(.02, .19)[0]), (Y - P(.02, .19)[1]) * .8) / (.085 * k)) ** 2); m = sm(.006 * k + .002, -.022 * k, palm) * (1 - .85 * press)
    for i, (bx, by, an, L, w) in enumerate(((-.112, .01, -11, .35, .050), (-.038, -.015, -3, .39, .052), (.040, -.010, 4, .365, .050), (.110, .030, 14, .285, .042), (-.150, .21, -46, .30, .054))):
        an = math.radians(an * spread + r.normal(0, 2.5)); L *= 1 - curl * r.uniform(.4, 1); u, v = bx, by; bone = [.44, .30, .26] if i < 4 else [.02, .52, .46]
        for j, b in enumerate(bone):
            e = an + r.normal(0, .035); u2, v2 = u + math.sin(e) * L * b, v - math.cos(e) * L * b; gap = .012
            if b > .05: s = seg(*P(u + math.sin(e) * gap, v - math.cos(e) * gap), *P(u2 - math.sin(e) * gap, v2 + math.cos(e) * gap), w * k * (1 - .08 * j), w * k * (.92 - .08 * j)); m = np.maximum(m, sm(.003 * k + .0015, -.020 * k, s) * r.uniform(.62, 1) * (1.0 if j == 2 else .82))
            u, v = u2, v2
    return m
def ridges(seed): return .72 + .28 * np.sin((X * .8 + Y * .6 + (g(seed, 2.) - .5) * .3) * S * .9)
def drip(p, a, b, L, w, r):
    [p.dot(a, b - w * 1.4 * j / 5, w * (1.25 - .75 * (1 - j / 5)) * .5 + w * .28 * j / 5, v=225) for j in range(6)]; q = [(a, b)]; m = max(4, int(L * 40)); [q.append((q[-1][0] + r.normal(0, .0012), b + L * (j + 1) / m)) for j in range(m)]
    for j in range(m): p.line(q[j:j + 2], w * (1 - .45 * j / m), 255 * (.62 + .2 * (1 - j / m)))
    p.dot(q[-1][0], q[-1][1], w * .62, w * .95, 215)
def blot(press, seed, hold=.30):
    """Not every bit of the skin touched, and it had already begun to dry."""
    n = g(seed, .75); w = g(seed + 1, 1.7); return press * sm(hold, hold + .38, press * .55 + n * .42 + (w - .5) * .55) * (.75 + .25 * ridges(seed + 2)) + rim(sm(.1, .3, press), 3) * .22 * press
def Hands():
    """Three people, or one three times, looking for the way in the dark."""
    t = blot(hand(.33, .40, .40, -14, 1, 1), 71) * .85; t = np.maximum(t, blot(hand(.69, .55, .39, 17, -1, 2, 1.15), 74, .38) * .75); t = np.maximum(t, blot(hand(.42, .80, .30, 28, 1, 3, .8, .2), 77, .46) * .5); r = rng(7); p = Pen(2); [drip(p, a, b, L, .0055, r) for a, b, L in ((.315, .55, .22), (.355, .545, .11), (.71, .70, .17))]; return dried(np.maximum(t, p.get(1) * .62), 80)
def Slide():
    """Held on, then slid down."""
    p0 = [np.roll(hand(.5, .27, .44, -5, 1, 4, .9), int(i * 11), 0) for i in range(40)]; t = np.zeros((S, S), np.float32); st = streaks(82, 26, .8); fade = np.linspace(0, 1, 40)
    first = blot(p0[0], 83, .24) * .9
    for i, m in enumerate(p0[1:]): t = np.maximum(t, m * (1 - fade[i + 1]) ** .8)
    t = t * (.10 + .75 * sm(.36, .74, st)) * sm(.95, .55, Y + (g(84, 1.6, 1, 4) - .5) * .5); wob = map_coordinates(t, [y, x + 16 * np.sin(Y * 7.) * Y], order=1); r = rng(8); p = Pen(2); [drip(p, a, b, L, .005, r) for a, b, L in ((.46, .60, .26), (.555, .57, .18))]; return dried(np.maximum.reduce([first, wob * .72, p.get(1) * .55]), 86)
def Spray():
    """From the lower left upwards; the big drops ran."""
    r = rng(6); p = Pen(2); d = Pen(2); o = (.10, .82)
    for k in range(560):
        a = r.normal(-.62, .24) if k % 5 else r.normal(-.75, .5); l = abs(r.normal(.42, .26)) + .02; s = min(.013, r.exponential(.0032) + .0009) * (1.25 - .6 * min(1, l)); el = 1 + min(3.4, r.exponential(1.1) * (.6 + l)); px, py = o[0] + math.cos(a) * l, o[1] + math.sin(a) * l
        if not (.04 < px < .96 and .04 < py < .95): continue
        m = 9; [p.dot(px + math.cos(a) * s * el * (j / m - .3), py + math.sin(a) * s * el * (j / m - .3), s * (1 - .72 * j / m), v=235) for j in range(m)]
        if s > .0085 and r.random() < .55: drip(d, px, py, r.uniform(.04, .22) * min(1, (.95 - py) / .2), s * .62, r)
    t = np.maximum(p.get(.7), d.get(.8) * .8); mist = sm(.72, .95, g(90, .35)) * np.exp(-((X - .32) ** 2 + (Y - .62) ** 2) / .05) * .30; return dried(np.maximum(t * (.62 + .3 * g(91, 1.4)), mist), 92)
def BloodBoots():
    """Four steps out of a pool, each fainter: from the bottom to the top, left foot first."""
    t = np.zeros((S, S), np.float32)
    for i, (cx, cy, rot, f, w) in enumerate(((.36, .84, -7, -1, 1.), (.63, .61, 6, 1, .82), (.37, .385, -5, -1, .64), (.62, .165, 8, 1, .46))):
        a = math.radians(rot); u = ((X - cx) * math.cos(a) + (Y - cy) * math.sin(a)) * f / .225; v = (-(X - cx) * math.sin(a) + (Y - cy) * math.cos(a)) / .225; half = .158 + .034 * np.cos((v + .22) * 5.2) - .022 * sm(.02, .16, v) * sm(.34, .2, v); c = .025 * np.cos(v * 4) ; e = np.maximum(np.abs(u - c) - half, np.abs(v) - .5 + (np.abs(u) / .2) ** 3 * .10); sole = sm(.006, -.012, e) * (1 - sm(.030, .010, np.abs(v - .175)) * .75)
        bars = sm(-.1, .35, np.cos((v + .35 * np.abs(u)) * 62)) * (v < .16) + sm(-.2, .3, np.cos(v * 58)) * (v >= .16); border = sm(-.040, -.022, e); tread = np.maximum(bars * .95, border); n = g(100 + i, 1.0); worn = g(104 + i, 1.7); t = np.maximum(t, sole * np.maximum(tread, .55 * sm(.5, .8, worn)) * w * sm(.30 + .10 * i, .66 + .10 * i, n * .6 + worn * .45 + .12) * .95)
    return dried(np.maximum(t, drops(108, 16, .2, .14, .003) * .4), 109)
# ---------------------------------------------------------------- fire, bullets, claws, water, leaves
def Burn():
    """Something burned here: char in the middle, ash on it, brown where the heat went; tongues at the edge."""
    ang = np.arctan2(Y - .5, X - .5); d = np.hypot(X - .5, Y - .5); lick = map_coordinates(g(111, 1.3), [((ang / TAU) * S * 1.) % S, d * S * .22 % S], order=1, mode='grid-wrap'); q = d + (g(112, 1.8) - .5) * .20 + (lick - .5) * .05 + (g(116, 1.2, lo=5) - .5) * .07; coal = sm(.29, .13, q); brown = sm(.44, .20, q); al = cracks(113, 900, 1.8) * coal; ash = sm(.60, .80, g(114, 1.3)) * sm(.20, .08, q); c = mix((.235, .135, .065), (.034, .024, .018), sm(.25, 1., coal)); c = mix(c, (.36, .345, .33), ash * .62); c = c * (1 + .55 * al * (1 - ash))[..., None]; a = np.maximum(brown * .62 * (.7 + .5 * g(115, 1.2)), coal * .97); return c, cl(a), .5 * (1 - al * .8) * sm(0, .4, coal)
def shots(P, seed, big=1.):
    """Holes in plaster: P = [(x, y, size)]. A dark hole, a crater of broken plaster around it, chips further out, thin cracks, dust that ran down."""
    r = rng(seed); hgt = np.zeros((S, S), np.float32); hole = hgt.copy(); crater = hgt.copy(); chip = hgt.copy(); n1, n2 = g(seed + 1, 1.15, lo=6), g(seed + 2, 1.5); ck = Pen(2); du = Pen()
    for (a, b, s) in P:
        d = np.hypot(X - a, Y - b); an = np.arctan2(Y - b, X - a); ph = r.uniform(0, TAU, 4); w = 1 + .13 * np.sin(an * 2 + ph[0]) + .10 * np.sin(an * 3 + ph[1]) + .06 * np.sin(an * 7 + ph[2]); R = s * 1.0; q = d / (R * w) + (n1 - .5) * .62 * sm(0, .5, d / R); m = sm(1.04, .94, q); crater = np.maximum(crater, m); hgt = np.minimum(hgt, -m * sm(1.05, .30, q) - m * .22); hole = np.maximum(hole, sm(.33, .22, d / R * (1 + .10 * np.sin(an * 3 + ph[3])) + (n1 - .5) * .10)); chip = np.maximum(chip, sm(1.75, 1.05, d / (R * w) + (n1 - .5) * 1.7) * sm(.52, .60, n1) * .8)
        for _ in range(r.integers(2, 5)):
            t = r.uniform(0, TAU); L = s * r.uniform(1.6, 4.2); q2 = [(a + math.cos(t) * R * .8, b + math.sin(t) * R * .8)]
            for j in range(9): t += r.normal(0, .30); q2.append((q2[-1][0] + math.cos(t) * L / 9, q2[-1][1] + math.sin(t) * L / 9))
            for j in range(9): ck.line(q2[j:j + 2], .0022 * (1 - j / 11), 210 * (1 - j / 12))
        du.line([(a, b + s * .3), (a + r.normal(0, .004), b + s * r.uniform(3, 6))], s * .9, 150)
    ck = ck.get(.6); dust = du.get(9) * sm(.2, .7, g(seed + 3, 1., 1, 10)) * .32; body = np.maximum(crater, chip); lit = mix((.66, .60, .50), (.83, .78, .69), n2) * (.84 + .26 * n1)[..., None]; deep = sm(-.72, -1.2, hgt); c = lit * (1 - .42 * deep)[..., None]; e = cl(crater - blur(np.roll(crater, 5, 0), 3)); c = c * (1 - .50 * e)[..., None]
    c = np.where((body > .05)[..., None], c, np.array((.70, .67, .61))); c = mix(c, (.10, .088, .078), ck * (1 - body)); c = mix(c, (.022, .020, .018), hole); a = np.maximum.reduce([body * .97, ck * .72, dust, hole]); return c, a, hgt * 1.0 - ck * .3 - hole * .5
def row(seed, n, y0, slope, wob, size=.026):
    r = rng(seed); xs = np.linspace(.09, .91, n) + r.normal(0, .022, n); return [(float(a), y0 + slope * (a - .5) + r.normal(0, wob), size * r.uniform(.72, 1.35)) for a in xs]
def ShotsA(): return shots(row(121, 7, .47, -.10, .030), 121)
def ShotsB(): return shots(row(131, 5, .56, .26, .024, .029) + [(.70, .30, .021)], 131)
def ShotGroup():
    r = rng(141); P = [(.5 + r.normal(0, .15), .48 + r.normal(0, .14), .029 * r.uniform(.7, 1.3)) for _ in range(11)] + [(.47, .45, .055), (.55, .50, .046)]; return shots([(float(np.clip(a, .13, .87)), float(np.clip(b, .13, .85)), s) for a, b, s in P], 141)
def Claws():
    """Four fingers of something that was not in a hurry, and once more across it."""
    r = rng(151); h = np.zeros((S, S), np.float32); cover = h.copy(); fuzz = g(152, 1.0, lo=8)
    for (ox, oy, an, L, gap, k) in ((.30, .07, 77, .80, .105, 1.), (.16, .46, 40, .62, .078, .62)):
        for i in range(4):
            t0 = math.radians(an + r.normal(0, 2.0) + (i - 1.5) * 2.2); nx, ny = -math.sin(t0), math.cos(t0); a, b = ox + (-nx) * gap * i, oy + (-ny) * gap * i * .4 + r.uniform(0, .05); LL = L * r.uniform(.72, 1.) * (1 if i in (1, 2) else .82); u = (X - a) * math.cos(t0) + (Y - b) * math.sin(t0); v = (X - a) * nx + (Y - b) * ny - .020 * np.sin(u * 7 + i); w = .0165 * k * sm(0, .10, u) * sm(LL, LL * .45, u) * (1 + .55 * (fuzz - .5)) * r.uniform(.8, 1.15); q = np.abs(v + (blur(fuzz, 2) - .5) * .008) / (w + 1e-5); on = ((u > 0) & (u < LL)).astype(np.float32) * (w > .0011); h = np.minimum(h, -sm(1., 0, q) * on * cl(w / .012)); cover = np.maximum(cover, sm(1.08, .92, q) * on)
    deep = cl(-h); dry = sm(.25, .7, g(154, 1.3, 1, 3)); c = mix(mix((.44, .33, .24), (.27, .075, .040), dry), (.050, .022, .016), sm(.30, .85, deep)) * (.84 + .28 * g(153, 1.))[..., None]; film = blur(cover, 5) * .55 * dry * (1 - cover) * sm(.3, .6, g(155, .8, 1, 3)); c = np.where((cover > .05)[..., None], c, np.array((.21, .040, .024))); return c, cl(np.maximum(cover * .96, film)), h
def tide(q, seed, lines, base=.22, edge=.50):
    """Stain of water that came more than once: q = distance from where it came, each line a rim where it stopped."""
    a = np.zeros((S, S), np.float32); f = g(seed, 1.2)
    for j, (l, k) in enumerate(lines): w = .010 + .006 * f; a = np.maximum(a, sm(l, l - .015, q) * base * (.65 + .6 * f) * k); a = np.maximum(a, (sm(l + .003, l - .003, q) * sm(l - .05, l - .004, q)) * edge * k * (.55 + .7 * g(seed + 3 + j, 1.4)))
    c = mix((.36, .235, .105), (.205, .125, .055), sm(.2, .6, a)); mould = sm(.66, .92, g(seed + 9, 1.25)) * sm(lines[0][0], lines[0][0] - .14, q) * .8; return mix(c, (.085, .085, .060), mould), np.maximum(a, mould * .55), None
def WaterA():
    """From the cornice down the wall."""
    col = g(161, 1.5, 1, 7); fine = g(162, 1.3, 1, 14); q = Y * 1.05 - .62 * col - .16 * fine + (g(163, 1.5) - .5) * .06 + 2.6 * np.abs(X - .5) ** 2.1 + .42; c, a, _ = tide(q, 164, [(.80, 1.), (.64, .8), (.52, .7), (.98, .45)], .30, .54); streak = sm(.55, .85, streaks(165, 30)) * sm(1.0, .55, q) * .20; return c, cl(a + streak) * sm(-.02, .03, Y + .03), None
def WaterB():
    """On a ceiling, or where a puddle dried."""
    q = np.hypot((X - .5) * .95, (Y - .5) * 1.1) + (g(171, 2.0) - .5) * .30 + (g(172, 1.4, lo=4) - .5) * .07; return tide(q, 173, [(.375, .8), (.315, 1.), (.235, .85), (.15, .7), (.42, .32)], .36, .66)
def Leaves():
    """Blown in through the windows: oak, elm, a few bare stems. Each lies on its own shadow."""
    r = rng(181); C = np.zeros((S, S, 3), np.float32); A = np.zeros((S, S), np.float32); H = A.copy(); f = g(182, 1.); vein = g(183, .8)
    for k in range(34):
        a, b = np.clip(.5 + r.normal(0, .21, 2), .10, .90); s = r.uniform(.040, .085); t = r.uniform(0, TAU); oak = r.random() < .55; bend = r.normal(0, .5); half = []; m = 26
        for j in range(m + 1):
            u = j / m; w = math.sin(math.pi * u ** .8) * (.36 + (.17 * math.sin(u * 21 + 1) if oak else .03 * math.sin(u * 60))) * (1.12 if oak else .9); half.append((u, max(0., w)))
        curl = r.uniform(.55, 1.); T = lambda u, v: (a + s * ((u - .5) * math.cos(t + bend * (u - .5)) - v * curl * math.sin(t + bend * (u - .5))) * 2, b + s * ((u - .5) * math.sin(t + bend * (u - .5)) + v * curl * math.cos(t + bend * (u - .5))) * 2); p = Pen(2); p.poly([T(u, w * r.uniform(.93, 1.04)) for u, w in half] + [T(u, -w * r.uniform(.93, 1.04)) for u, w in half[::-1]]); p.line([T(-.22, 0), T(.05, 0)], .0030); m1 = p.get(.7); ve = Pen(2); ve.line([T(0, 0), T(.96, 0)], .0024); [ve.line([T(u, 0), T(min(1, u + .16), q * .30 * math.sin(math.pi * u))], .0013) for u in (.18, .34, .5, .66, .8) for q in (-1, 1)]; ve = ve.get(.6)
        sh = np.roll(np.roll(blur(m1, 6), 7, 0), 5, 1) * .55; C = C * (1 - sh * (1 - m1))[..., None]; A = np.maximum(A, sh); hue = [(.33, .185, .080), (.255, .140, .068), (.40, .265, .120), (.185, .105, .058), (.285, .195, .115)][r.integers(5)]; c = np.asarray(hue, np.float32) * (.70 + .55 * f + .20 * (vein - .5))[..., None]; c = c * (1 - .38 * ve)[..., None] * (1 - .30 * sm(.55, .8, vein))[..., None]; side = ((X - a) * -math.sin(t) + (Y - b) * math.cos(t)); c = c * (1 + np.clip(side * 5, -.22, .22) * r.choice((-1, 1)))[..., None]; C = C * (1 - m1)[..., None] + c * m1[..., None]; A = np.maximum(A, m1); H = np.maximum(H * (1 - m1), m1 * .6 + ve * .4)
    return C, A, H
# ---------------------------------------------------------------- a hand of our own: capitals as strokes, no letter twice the same
def arc(cx, cy, rx, ry, a0, a1, n=12): return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
GL = {  # width, strokes; y down, 0 top, 1 foot
 'A': (.72, [[(.02, 1), (.36, 0), (.72, 1)], [(.14, .64), (.60, .62)]]), 'B': (.60, [[(.05, 0), (.05, 1)], [(.05, .02)] + arc(.26, .25, .28, .24, -90, 90) + [(.05, .49)] + arc(.28, .74, .32, .25, -90, 90) + [(.05, .99)]]), 'C': (.66, [arc(.38, .5, .36, .5, -52, -308, 16)]), 'D': (.66, [[(.06, 0), (.06, 1)], [(.06, .01)] + arc(.18, .5, .46, .49, -88, 88, 14) + [(.06, .99)]]),
 'E': (.60, [[(.06, 0), (.05, 1)], [(.06, .02), (.60, -.02)], [(.06, .50), (.44, .47)], [(.05, .99), (.62, 1.0)]]), 'F': (.54, [[(.06, 0), (.05, 1)], [(.06, .02), (.54, 0)], [(.06, .50), (.42, .48)]]), 'G': (.70, [arc(.38, .5, .36, .5, -50, -350, 18) + [(.72, .58), (.44, .57)]]), 'H': (.66, [[(.06, 0), (.05, 1)], [(.62, 0), (.61, 1)], [(.06, .51), (.61, .48)]]), 'I': (.14, [[(.07, 0), (.07, 1)]]),
 'K': (.62, [[(.06, 0), (.06, 1)], [(.56, .02), (.08, .55)], [(.20, .43), (.62, 1)]]), 'L': (.54, [[(.06, 0), (.05, .98), (.54, .96)]]), 'M': (.84, [[(.04, 1), (.08, 0), (.42, .66), (.76, 0), (.82, 1)]]), 'N': (.66, [[(.06, 1), (.06, 0), (.62, 1), (.62, 0)]]), 'O': (.74, [arc(.37, .5, .35, .5, -100, 268, 20)]), 'P': (.58, [[(.06, 0), (.05, 1)], [(.06, .02)] + arc(.24, .28, .32, .27, -90, 90) + [(.06, .55)]]), 'Q': (.76, [arc(.37, .5, .35, .5, -100, 268, 20), [(.46, .72), (.78, 1.08)]]),
 'R': (.62, [[(.06, 0), (.05, 1)], [(.06, .02)] + arc(.24, .27, .32, .26, -90, 90) + [(.06, .53)], [(.24, .53), (.62, 1)]]), 'S': (.58, [arc(.30, .26, .25, .25, -30, -205, 9) + arc(.29, .74, .27, .25, -50, 150, 11)]), 'T': (.64, [[(.0, .02), (.64, 0)], [(.32, .01), (.31, 1)]]), 'U': (.66, [[(.06, 0), (.06, .62)] + arc(.33, .64, .27, .36, 180, 0, 10)[1:] + [(.60, 0)]]), 'V': (.68, [[(.02, 0), (.34, 1), (.68, 0)]]), 'W': (.94, [[(.02, 0), (.24, 1), (.47, .32), (.70, 1), (.94, 0)]]), 'Y': (.64, [[(.02, 0), (.32, .50)], [(.64, 0), (.20, 1.04)]]),
 '1': (.24, [[(.0, .20), (.16, 0), (.15, 1)]]), '2': (.58, [arc(.29, .27, .26, .27, 190, 385, 10) + [(.03, .98), (.58, .96)]]), '3': (.56, [arc(.26, .25, .25, .25, 200, 445, 10) + arc(.27, .73, .28, .27, -75, 155, 10)]), '4': (.60, [[(.44, 1), (.44, 0), (.02, .66), (.60, .65)]]), '6': (.56, [[(.44, 0), (.12, .42)] + arc(.29, .72, .26, .28, 205, 565, 16)]), '9': (.56, [arc(.29, .28, .25, .28, 0, -360, 16) + [(.54, .30), (.42, 1)]]), '.': (.12, [[(.04, .97), (.07, .99)]]), ' ': (.36, [])}
def layout(lines, box, seed, slant=.0, tilt=.012, gap=.20, lead=1.42, wild=.030, squeeze=True):
    """Lines of words -> strokes in the cell. The hand gets tired: letters lean, sink and crowd towards the right edge."""
    r = rng(seed); x0, y0, x1, y1 = box; W = [sum(GL[c][0] + gap for c in l) - gap for l in lines]; h = min((x1 - x0) / max(W), (y1 - y0) / (lead * (len(lines) - 1) + 1)); out = []
    for i, l in enumerate(lines):
        px = x0 + r.uniform(0, .5) * max(0, (x1 - x0) - W[i] * h); base = y0 + i * lead * h + r.uniform(-.05, .05) * h
        for c in l:
            w, st = GL[c]; s = r.uniform(.84, 1.13); a = r.normal(slant, .075); dy = r.normal(0, .055) * h; w *= r.uniform(.94, 1.06)
            for q in st:
                q = [np.array(p) for p in q]; cor = (r.normal(0, wild, 2), r.normal(0, wild, 2)); pts = []; n = len(q)
                for j, p in enumerate(q): t = j / max(1, n - 1); p = p + cor[0] * (1 - t) + cor[1] * t + (r.normal(0, wild * .45, 2) if n < 6 else 0); u = p[0] * s + a * (1 - p[1]); pts.append((px + u * h, base + dy + (p[1] - .5) * s * h + .5 * h + (px - x0) * tilt * (1 if seed % 2 else -1)))
                out.append(smooth(pts))
            px += (w * s + gap * r.uniform(.8, 1.15)) * h
    return out, h
def smooth(p, step=.006):
    """Points close together; corners of straight strokes stay corners, but a wrist rounds them a little."""
    q = [np.array(p[0])]
    for a, b in zip(p, p[1:]): a, b = np.array(a), np.array(b); m = max(1, int(np.hypot(*(b - a)) / step)); [q.append(a + (b - a) * (j + 1) / m) for j in range(m)]
    q = np.array(q); k = min(5, len(q) // 2 * 2 - 1)
    if k >= 3: e = np.pad(q, ((k // 2, k // 2), (0, 0)), 'edge'); q = np.stack([np.convolve(e[:, d], np.ones(k) / k, 'valid') for d in (0, 1)], 1)
    return q
def brush(strokes, w, seed, bristles=30, dry=.5, load=1.):
    """A flat brush: every hair draws its own line, runs dry towards the end, leaves gaps on rough ground. Gives how much paint there is."""
    r = rng(seed); p = Pen(2); ends = []
    for q in strokes:
        n = len(q); L = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(q, axis=0).T))]); d = np.gradient(q, axis=0) if n > 1 else np.array([[1., 0.]]); d /= np.hypot(d[:, 0], d[:, 1])[:, None] + 1e-9; nor = np.stack([-d[:, 1], d[:, 0]], 1); press = .82 + .18 * np.sin(np.linspace(.3, 2.8, n)) + r.normal(0, .03); full = r.uniform(.5, 1.) * load
        for b in range(bristles):
            o = (b / (bristles - 1) - .5) * w + r.normal(0, w * .015); run = full * r.uniform(.25, 1.25) * .75; start = r.exponential(.004); v = 205 + r.integers(0, 50); on = True
            for j in range(n - 1):
                e = L[j] - start
                if e < 0: continue
                over = max(0, (e - run) / .22); on = (r.random() > .10 * dry + .75 * over * dry) if r.random() < .30 else on
                if on: a = q[j] + nor[j] * o * press[j]; c = q[j + 1] + nor[j + 1] * o * press[j + 1]; p.line([tuple(a), tuple(c)], w / bristles * r.uniform(1.2, 1.9), v)
        ends.append((tuple(q[0]), tuple(q[-1]), max(q, key=lambda a: a[1])))
    return p.get(), ends
def runs(ends, seed, w, share=.35, long=.16, top=.97):
    r = rng(seed); p = Pen(2)
    for a, b, low in ends:
        for q in (a, low):
            if r.random() < share: L = min(top - q[1], abs(r.normal(0, long)) + .02); L > .02 and drip(p, q[0] + r.normal(0, w * .22), q[1] + w * .12, L, w * r.uniform(.14, .28), r)
    return p.get(1.)
def paint(strokes, w, seed, col, dry=.5, drips=.35, long=.16, thin=.0):
    m, ends = brush(strokes, w, seed, dry=dry); m = np.maximum(m, blur(m, 2.5) * .9); grain = g(seed + 1, .8); m = m * sm(.05 + thin, .30 + thin, grain + .22 * m); d = runs(ends, seed + 2, w, drips, long) if drips else 0; m = np.maximum(m, d); f = g(seed + 3, 1.4); c = np.asarray(col, np.float32) * (.80 + .42 * f)[..., None] * (1 - .28 * cl(blur(m, 7) - .55))[..., None]; return c, cl(m * (.90 + .1 * f)), None
def rubbed(strokes, w, seed, col, press=1., tooth=.42, passes=2, dust=.10):
    """Charcoal or chalk: catches only the high spots of the wall, crumbs, and the sleeve that wiped over it."""
    r = rng(seed); m = np.zeros((S, S), np.float32)
    for k in range(passes): m = np.maximum(m, brush([q + r.normal(0, w * .16, 2) + np.linspace(0, 1, len(q))[:, None] * r.normal(0, w * .30, 2) for q in strokes], w * r.uniform(.72, 1), seed + 10 + k, 18, .2, 3.)[0])
    t = g(seed + 1, .42, lo=10); lo = g(seed + 2, 1.6); a = blur(m, 1.2) * sm(tooth - .16, tooth + .16, t + (press - 1) * .3 + (lo - .5) * .34); halo = np.maximum(blur(m, 9), blur(np.roll(m, 24, 1), 16) * sm(.4, .8, lo) * 1.4) * dust * 1.6; f = g(seed + 3, 1.2); return np.asarray(col, np.float32) * (.82 + .36 * f)[..., None], cl(np.maximum(a * .94, halo)), None
def scratched(strokes, w, seed, col=(.80, .76, .69), again=3):
    """With a knife: thin, gone over again, never quite in the same line; torn edges, light plaster below."""
    r = rng(seed); p = Pen(2)
    for q in strokes:
        for k in range(again):
            o = r.normal(0, w * .55, 2); e = r.normal(0, w * .9, 2); n = len(q); t = np.linspace(0, 1, n)[:, None]; z = q + o * (1 - t) + e * t; a, b = r.integers(0, max(1, n // 8)), n - r.integers(0, max(1, n // 8)); [p.line([tuple(z[j]), tuple(z[j + 1])], w * (.35 + .5 * math.sin(math.pi * (j + 1) / n)) * r.uniform(.7, 1.2), 255 if k == 0 else 215) for j in range(a, b - 1)]
    m = p.get(.5); chips = sm(.60, .70, g(seed + 1, .9, lo=6)) * sm(.12, .5, blur(m, 5)); body = np.maximum(m, chips * .85); e = cl(body - blur(np.roll(body, 3, 0), 2)); return np.asarray(col, np.float32) * (.86 + .24 * g(seed + 2, 1.))[..., None] * (1 - .55 * e)[..., None], body * .95, -body
def tally(seed, days, box, per_row=4, h=.17, tired=.6):
    """Bundles of five, one a day; they get worse with the days."""
    r = rng(seed); out = []; x0, y0, x1, y1 = box; rows = math.ceil(days / 5 / per_row); step = (x1 - x0) / per_row; lead = min((y1 - y0) / max(rows, 1), h * 1.5); y0 += max(0, (y1 - y0 - rows * lead) / 2); d = 0
    while d < days:
        g5 = d // 5; i = d % 5; q = d / days; cx = x0 + (g5 % per_row) * step + r.normal(0, .006); cy = y0 + (g5 // per_row) * lead; k = 1 + tired * q; w = step * .72
        if i < 4: a = cx + (i + .5) / 4 * w + r.normal(0, .006 * k); out.append(smooth([(a + r.normal(0, .007 * k), cy + r.normal(0, .010 * k)), (a + r.normal(0, .005 * k), cy + h * .5), (a + r.normal(0, .009 * k), cy + h * r.uniform(.88, 1.06))]))
        else: out.append(smooth([(cx - step * .03, cy + h * (.80 + r.normal(0, .06))), (cx + w * 1.05, cy + h * (.20 + r.normal(0, .07)))]))
        d += 1
    return out
RED, BLACK, WHITE, COAL, CHALK, BLOOD = (.43, .048, .036), (.040, .037, .036), (.80, .775, .71), (.050, .045, .042), (.86, .85, .80), (.165, .032, .022)
def TallyA(): return rubbed(tally(201, 17, (.14, .10, .90, .92), 2, .165), .0125, 201, COAL, 1.15, .38)
def TallyB(): return scratched(tally(211, 21, (.12, .09, .92, .92), 2, .125), .0070, 211)
def TallyC():
    s = tally(221, 11, (.10, .09, .72, .58), 2, .20, 1.2); w, _ = layout(['DAY 11'], (.10, .66, .84, .86), 223, wild=.05); return paint(s + w, .020, 221, RED, .75, .25, .10)
def TallyD(): return rubbed(tally(231, 20, (.10, .08, .94, .92), 2, .27, 1.3), .0165, 231, CHALK, 1.1, .40, 2, .14)
def Arrow():
    s = [smooth([(.10, .56), (.32, .50), (.60, .49), (.88, .47)]), smooth([(.64, .24), (.78, .36), (.90, .465)]), smooth([(.91, .47), (.80, .60), (.67, .74)])]; return paint(s, .075, 241, RED, .8, .55, .13)
def Cross(): return paint([smooth([(.17, .15), (.48, .47), (.83, .80)]), smooth([(.84, .14), (.55, .45), (.19, .83)])], .085, 251, RED, .8, .7, .10)
def words(lines, box, seed, w, how, col, **k): lay = {a: k.pop(a) for a in ('slant', 'tilt', 'gap', 'lead', 'wild') if a in k}; s, h = layout(lines, box, seed, **lay); return how(s, w * h, seed, col, **k)
def DoNotSleep(): return words(['DO NOT', 'SLEEP', 'HERE'], (.08, .10, .92, .84), 261, .145, paint, BLACK, dry=.6, drips=.30, long=.10)
def TheyHear(): return words(['THEY', 'HEAR THE', 'CLOCKS'], (.07, .14, .93, .82), 271, .105, paint, RED, wild=.045, dry=.75, drips=.22, long=.09)
def NoMoreRoom(): return words(['NO MORE', 'ROOM'], (.07, .20, .93, .70), 281, .155, paint, RED, dry=.8, drips=.35, long=.12)
def WaterBelow():
    s, h = layout(['WATER', 'BELOW'], (.10, .09, .90, .60), 291); s += [smooth([(.49, .66), (.50, .78), (.485, .91)]), smooth([(.37, .80), (.43, .87), (.485, .92)]), smooth([(.485, .92), (.55, .86), (.62, .785)])]; return rubbed(s, .12 * h, 291, CHALK, 1.2, .40, 3, .13)
def DeadInside(): return words(['DEAD', 'INSIDE'], (.07, .16, .93, .76), 301, .165, paint, WHITE, dry=.65, drips=.40, long=.13)
def WeWaited():
    """With a finger, in what there was."""
    s, h = layout(['WE', 'WAITED'], (.08, .20, .92, .72), 311, wild=.05); m, ends = brush(s, .15 * h, 311, 16, .35, .8); n = g(312, .9); m = np.maximum(blur(m, 3) * sm(.18, .5, n + .3 * m), runs(ends, 313, .15 * h, .25, .09) * .8); return dried(m * (.50 + .45 * g(314, 1.4)), 315)[:2] + (None,)
def Quiet(): return words(['QUIET'], (.06, .33, .94, .68), 321, .145, paint, BLACK, dry=.55, drips=.35, long=.14)
def StillBurning(): return words(['STILL', 'BURNING'], (.07, .22, .93, .74), 331, .115, rubbed, CHALK, slant=.10, wild=.04, press=1.25, tooth=.40, passes=3, dust=.16)
def DoNotOpen():
    s, h = layout(['DO NOT', 'OPEN'], (.13, .22, .87, .72), 343); c = [smooth(q) for q in ([(.05, .135), (.5, .115), (.95, .14)], [(.935, .10), (.945, .5), (.93, .85)], [(.95, .83), (.5, .845), (.05, .82)], [(.065, .85), (.05, .5), (.07, .10)])]; m1 = paint(s, .16 * h, 343, RED, .55, .40, .11); m2 = paint(c, .030, 345, RED, .8, .4, .06); return m1[0], np.maximum(m1[1], m2[1]), None
def NineLeft():
    """61, 23 and 14 are crossed out."""
    s, _ = layout(['61  23  14'], (.09, .10, .74, .25), 353, wild=.04); k = [smooth([(a, .20 + .03 * i), (b, .13 + .02 * i)]) for i, (a, b) in enumerate(((.07, .23), (.32, .50), (.58, .77)))]; big, h = layout(['9 LEFT'], (.08, .42, .92, .80), 355, wild=.035); a = rubbed(s + k, .016, 353, COAL, 1.2, .38, 2); b = paint(big, .15 * h, 355, BLACK, .6, .35, .10); return np.where((b[1] > a[1])[..., None], b[0], a[0]), np.maximum(a[1], b[1]), None
# Four writings that belong to one place each (briefs: the story in papers.json), 2 x 2 cells.
def Kept(): return words(['NOT BURIED', 'KEPT IN'], (.05, .18, .95, .80), 364, .070, scratched, (.74, .70, .62), wild=.035, gap=.30)
def Hurry(): return words(['LAID IN A HURRY', 'FROM THIS SIDE', 'COLD', 'NOT THIS ONE'], (.05, .10, .95, .90), 374, .12, rubbed, CHALK, wild=.03, gap=.28, press=1.3, tooth=.38, passes=3)
def HeadNotVest(): return words(['HEAD', 'NOT THE', 'VEST'], (.08, .12, .92, .84), 381, .13, paint, BLACK, dry=.7, drips=.30, long=.10)
def Stairs(): return words(['THEY CANNOT', 'CLIMB STAIRS', 'WE SAID'], (.06, .12, .88, .82), 395, .13, rubbed, CHALK, wild=.035, gap=.26, press=1.35, tooth=.36, passes=3)
def WallCalls():
    """The operator's list beside the switchboard, one picture of its own: whom she called, and the hand getting worse from row to row. Behind the last one stands nothing. No times: the clocks of the house are a question of their own."""
    from PIL import ImageFont; from where import FONTS
    r = rng(401); im = Image.new('L', (S, S)); rows = ['hospital', 'fire station', 'the city', 'the coast', 'anybody', 'anybody', 'anybody', 'mother']; y0, step = .10 * S, .100 * S
    for i, who in enumerate(rows):
        bad = (i / 7) ** 1.6; px = S * (.07 + r.uniform(0, .02) + .03 * bad)
        for j, w in enumerate([who] + ([] if i == 7 else ['no', 'answer'] if i != 6 else ['no', 'answ'])):
            z = S * (.088 + .016 * bad * r.uniform(-1, 1.6)); fo = ImageFont.truetype(FONTS + 'OvertheRainbow.ttf', int(z)); px = max(px, S * (.52 + .05 * bad * r.uniform(-1, 1))) if j == 1 else px
            for c in w:
                q = Image.new('L', (int(z * 2), int(z * 2.4))); ImageDraw.Draw(q).text((z * .5, z * .3), c, font=fo, fill=255, stroke_width=1 + (r.random() < bad * .5)); q = q.rotate(r.normal(0, .6 + 7 * bad), resample=Image.BICUBIC); im.paste(255, (int(px - z * .5), int(y0 + i * step - z * .3 + r.normal(0, .002 + .005 * bad) * S + bad * .05 * (px - S * .1))), q); px += fo.getlength(c) * r.uniform(1 - .10 * bad, 1.02 + .06 * bad)
            px += z * .30
    m = np.asarray(im, np.float32) / 255; w = g(402, 2.); m = map_coordinates(m, [y + 9 * (w - .5), x + 9 * (g(403, 2.) - .5)], order=1); tail = Pen(2); tail.line([(.60 + .3 * t + .004 * math.sin(t * 19), .855 + .02 * t + .012 * math.sin(t * 7)) for t in np.linspace(0, 1, 40)], .0032, 170); m = np.maximum(m, tail.get(.6) * .8); t = g(404, .42, lo=10); a = blur(m, .7) * sm(.10, .46, t + .10 * g(405, 1.6)); halo = np.maximum(blur(m, 8), blur(np.roll(m, 30, 1), 14)) * .10; return np.asarray((.80, .79, .73), np.float32) * (.85 + .3 * g(406, 1.2))[..., None], cl(np.maximum(a * .92, halo)) * EDGE
# ---------------------------------------------------------------- blood on snow: by moonlight a half transparent edge over white turns mauve. Snow drinks it instead: every grain is red or it is not
def soaked(t, seed):
    """Colour and cover on snow from how much blood there was (0 to 1): a ragged edge of single grains, bright where it spread (frozen blood stays red, and only that is still red in blue light), dark where it stood."""
    grain = g(seed, .30, lo=60); f = g(seed + 1, 1.2); t = cl(t); a = sm(.20, .30, t + (grain - .5) * .62) * sm(.05, .12, t) * .97; c = mix(mix((.56, .026, .018), (.35, .013, .009), sm(.25, .55, t + (f - .5) * .3)), (.120, .008, .007), sm(.60, 1.02, t + (f - .5) * .4)); return c * (.86 + .28 * grain[..., None]), a, None
def SnowPool(): b, i, q = pool(137, 1.15, .26, (.5, .5), .25); far = sm(.36, .25, q) * .42; return soaked(np.maximum.reduce([far, b * (.50 + .5 * i * (.6 + .7 * g(133, 1.5))), drops(134, 60, .30, .06) * .8]), 135)
def SnowTrail():
    """Somebody was dragged through it: a broad furrow, breaks where the snow was higher, an arm beside it."""
    mid = .47 + .040 * np.sin(Y * 5.0 + .9) + .014 * np.sin(Y * 15); u = np.abs(X - mid); lumps = g(141, 1.5, 1, 2.2, lo=4); env = sm(.20, .05, u + (g(142, 1.3) - .5) * .16); t = env * (.30 + .85 * sm(.34, .72, lumps)) * (.75 + .5 * (streaks(143, 12, 1.0) - .5)); arm = .77 - .06 * Y + .02 * np.sin(Y * 9); t = np.maximum(t, sm(.034, .006, np.abs(X - arm + (lumps - .5) * .04)) * sm(.42, .66, g(144, 1.4, 1, 4)) * .62)
    return soaked(np.maximum(t * sm(.01, .16, Y - .20 * g(145, 1.2, 1, 12)) * sm(.01, .16, 1 - Y - .20 * g(146, 1.2, 1, 12)), drops(147, 30, .24, .12, .005) * .7 * (np.abs(X - .5) < .38)), 148)
def SnowSpray():
    """Thrown out of the lower left corner; every drop has melted its own hole."""
    r = rng(151); p = Pen(2)
    for _ in range(210): an = math.radians(r.normal(42, 19)); l = .06 + abs(r.normal(0, .36)); s = (.0035 + r.exponential(.0062)) * max(.3, 1.25 - l); px, py = .10 + math.cos(an) * l, .90 - math.sin(an) * l; w = s * r.uniform(.7, 1.2); [p.dot(px + math.cos(an) * s * k * .8, py - math.sin(an) * s * k * .8, w * (1 - .16 * k)) for k in range(int(r.uniform(1, 5)))]
    d = np.hypot(X - .16, Y - .84); return soaked(np.maximum(p.get(1.6) * .60, sm(.17, .05, d + (g(152, 1.8) - .5) * .20) * .9), 153)
def SnowBoots(): c, a, h = BloodBoots(); return soaked(blur(cl(a * 1.25), 1.2), 161)
SETS = dict(WallStory=[Kept, Hurry, HeadNotVest, Stairs],
            RuinDecals=[PoolA, PoolB, TrailA, TrailB, Hands, Slide, Spray, Burn, ShotsA, ShotsB, ShotGroup, Claws, WaterA, WaterB, Leaves, BloodBoots],
            SnowBlood=[SnowPool, SnowTrail, SnowSpray, SnowBoots],
            Scrawls=[TallyA, TallyB, TallyC, TallyD, Arrow, Cross, DoNotSleep, TheyHear, NoMoreRoom, WaterBelow, DeadInside, WeWaited, Quiet, StillBurning, DoNotOpen, NineLeft])
def shrink(a): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((OUT, OUT), Image.LANCZOS), np.float32)
def cell(f, relief):
    c, a, h = f(); a = cl(np.asarray(a, np.float32)) * EDGE; c = np.broadcast_to(np.asarray(c, np.float32), (S, S, 3)); w = a + 1e-4; rgb = np.dstack([shrink(c[..., k] * w) for k in range(3)]) / (shrink(w)[..., None]); al = cl(shrink(a)); spread = np.dstack([blur(np.clip(rgb[..., k], 0, 1) * al, 9) for k in range(3)]) / (blur(al, 9)[..., None] + 1e-4); rgb = np.where((al > .02)[..., None], rgb, np.where((blur(al, 9) > 1e-3)[..., None], spread, rgb)); n = None
    if relief: z = shrink(np.broadcast_to(np.asarray(0 if h is None else h, np.float32), (S, S)) * EDGE) * relief; dx, dy = np.gradient(z, axis=1), np.gradient(z, axis=0); l = 1 / np.sqrt(dx * dx + dy * dy + 1); n = np.dstack([-dx * l, dy * l, l]) * .5 + .5
    return cl(rgb), al, n
def atlas(name, only=None):
    from concurrent.futures import ProcessPoolExecutor
    fs = SETS[name]; q = round(len(fs) ** .5); relief = 5. if name == 'RuinDecals' else 0; A = np.zeros((q * OUT, q * OUT, 4), np.float32); B = np.zeros((q * OUT, q * OUT, 3), np.float32) + np.array((.5, .5, 1), np.float32); todo = only or range(len(fs))
    if only and os.path.exists(f'{TEX}/T_{name}_BC.png'): A = np.asarray(Image.open(f'{TEX}/T_{name}_BC.png'), np.float32) / 255
    if only and relief and os.path.exists(f'{TEX}/T_{name}_N.png'): B = np.asarray(Image.open(f'{TEX}/T_{name}_N.png').resize((4 * OUT, 4 * OUT), Image.BICUBIC), np.float32) / 255
    with ProcessPoolExecutor(4) as ex:
        for i, (c, a, n) in zip(todo, ex.map(cell, [fs[i] for i in todo], [relief] * len(todo))): s = (slice(i // q * OUT, i // q * OUT + OUT), slice(i % q * OUT, i % q * OUT + OUT)); A[s] = np.dstack([c, a]); B[s] = n if n is not None else B[s]
    os.makedirs(TEX, exist_ok=True); Image.fromarray(u8(A), 'RGBA').save(f'{TEX}/T_{name}_BC.png', optimize=True)
    if relief: Image.fromarray(u8(B)).resize((1024, 1024), Image.LANCZOS).save(f'{TEX}/T_{name}_N.png', optimize=True)
    print('ok', name, flush=True)
if __name__ == '__main__':
    if not sys.argv[1:] or 'WallCalls' in sys.argv: c, al = WallCalls(); Image.fromarray(u8(np.dstack([c, al])), 'RGBA').save(TEX + '/T_WallCalls_BC.png', optimize=True); print('ok WallCalls')
    if sys.argv[1:] == ['WallCalls']: sys.exit()
    a = sys.argv[1:]; sets = [k for k in a if k in SETS] or list(SETS); [atlas(k, [int(i) for i in a if i.isdigit()] or None) for k in sets]
