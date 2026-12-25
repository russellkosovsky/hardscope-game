"""A trailer wheel (11 R 22.5, twin fitting) for DRYDOCK, made here. Axle along y, outer face at +y, pivot in the hub, flat where it stands.
   $VENV/python Tools/maps/drydock/wheel.py                                              textures -> Assets/Game/Maps/Drydock/Models/T_TruckWheel_*
   Blender -b --factory-startup -P Tools/maps/drydock/wheel.py -- outdir                 meshes SM_TruckWheelA/B.fbx, three levels of detail
   Everything is unrolled into strips that repeat round the wheel, so 1024 pixels hold about one per millimetre."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
R, STAND, N = .505, .488, 1024  # free radius, height of the hub above the ground, texture size
# Cross-section as (y, radius), from the rim to the tread and from the lip of the rim to its bore
SIDE = [(.097, .293), (.111, .306), (.1195, .345), (.1235, .392), (.1195, .438), (.1085, .479), (.1010, .4955)]
TREAD = [(.1010, .4955), (.0920, .5025), (.0790, .5045), (.0620, .5048), (.0560, .4905), (.0500, .5050), (.0240, .5055), (.0180, .4905), (.0120, .5055)]
RIM = [(.1000, .3010), (.1060, .2995), (.1085, .2940), (.1050, .2870), (.0880, .2815), (.0660, .2745), (.0200, .2690), (-.0250, .2630), (-.0560, .2510), (-.0900, .2235), (-.1200, .1960), (-.1270, .1850), (-.1270, .1300)]
HUB = [(-.1270, .1290), (-.0640, .1250), (-.0400, .1180), (-.0380, .0990), (.0160, .0950), (.0310, .0820), (.0360, .0)]
STRIP = dict(side=(4, 258, 3), tread=(266, 500, 3), rim=(506, 906, 2), hub=(912, 988, 1), nut=(994, 1020, 1))  # first and last row, repeats round the wheel
STUDS, PCD, HOLE = 10, .1675, 9  # HOLE = the ring of RIM the hand holes sit on
def run(p):
    o = [0.0]
    for a, b in zip(p, p[1:]): o.append(o[-1] + math.dist(a, b))
    return o

def meshes(out):
    import random
    from lib_mesh import Mesh, Vector, reset, export
    def ring(m, prof, seg, strip, turn, v, bend, dent=None, up=1):
        y0, y1, rep = STRIP[strip]
        def P(y, r, k):
            a = 2 * math.pi * k / seg + turn; d = dent(y, r, a) if dent else 0; return bend(Vector((r * math.cos(a), y + d, r * math.sin(a))))
        def U(k, t): return (rep * k / seg, 1 - (y0 + (y1 - y0) * t) / N)
        for (a, b), (ta, tb) in zip(zip(prof, prof[1:]), zip(v, v[1:])):
            for k in range(seg):
                q = [P(*a, k), P(*b, k), P(*b, k + 1), P(*a, k + 1)]; u = [U(k, ta), U(k, tb), U(k + 1, tb), U(k + 1, ta)]
                if b[1] < 1e-6: q.pop(2); u.pop(2)
                if up < 0: q, u = q[::-1], u[::-1]
                m.quad(q, u, 'TruckWheel', True)
    def wheel(lod, seed):
        m = Mesh(); r = random.Random(seed); turn = r.random() * 6.28; seg = (56, 28, 14)[lod]; ph = [r.random() * 6.28 for _ in range(6)]
        def bend(p):  # the load: flat below, the side walls bulge above it
            low = max(0.0, (-p.z - .30) / (STAND - .30)); q = p.copy(); rr = math.hypot(p.x, p.z)
            if rr > .31: q.y *= 1 + .075 * min(low, 1) ** 2 * (1 - abs(rr - .42) / .13 if abs(rr - .42) < .13 else 0)
            q.z = max(q.z, -STAND); return q
        still = lambda p: p
        dent = lambda y, rad, a: (.0022 * math.sin(3 * a + ph[0]) + .0014 * math.sin(7 * a + ph[1]) - .010 * math.exp(-((math.remainder(a - ph[2], 2 * math.pi)) / .11) ** 2)) * max(0, (rad - .272) / .03) * (y > .08)
        side = [SIDE, [SIDE[i] for i in (0, 2, 3, 5, 6)], [SIDE[i] for i in (0, 3, 6)]][lod]; back = [SIDE[i] for i in (6, 3, 0)]
        half = [TREAD, TREAD[:3], TREAD[:1]][lod]; tread = half + [(-y, q) for y, q in half[::-1]]; s = run(SIDE); at = {p: s[i] / s[-1] for i, p in enumerate(SIDE)}
        ring(m, side, seg, 'side', turn, [at[p] for p in side], bend, None, -1); ring(m, [(-y, q) for y, q in back], seg, 'side', turn, [at[p] for p in back], bend, None, -1)
        ring(m, tread, seg, 'tread', turn, [.5 - y / (2 * TREAD[0][0]) for y, _ in tread], bend, None, -1)
        t = run(RIM); keep = (range(len(RIM)), (1, 2, 4, 7, 9, 11, 12), (1, 4, 9, 12))[lod]; ring(m, [RIM[i] for i in keep], (40, 20, 14)[lod], 'rim', turn, [t[i] / t[-1] for i in keep], still, dent if lod == 0 else None)
        # the other side: lip, barrel and the back of the disc
        b = [(-.1000, .3010), (-.1080, .2950), (-.0900, .2810), (-.1000, .2300), (-.1290, .1900), (-.1290, 0)]; bv = [t[i] / t[-1] for i in (0, 2, 4, 9, 11, 12)]; k = range(6) if lod == 0 else (0, 2, 4, 5); ring(m, [b[i] for i in k], (28, 14, 10)[lod], 'rim', turn, [bv[i] for i in k], still, None, -1)
        h = run(HUB); keep = (range(len(HUB)), (0, 2, 3, 4, 6), (0, 4, 6))[lod]; ring(m, [HUB[i] for i in keep], (24, 12, 8)[lod], 'hub', turn, [h[i] / h[-1] for i in keep], still)
        n0, n1, _ = STRIP['nut']; vt = lambda f: 1 - (n0 + (n1 - n0) * f) / N
        if lod < 2:
            for i in range(STUDS):
                a = 2 * math.pi * (i + .5) / STUDS + turn; c = Vector((PCD * math.cos(a), 0, PCD * math.sin(a))); u0 = r.random()
                for rad, y0, y1, sd in (((.0235, -.127, -.121, 10), (.0190, -.121, -.092, 6), (.0110, -.092, -.076, 8)) if lod == 0 else ((.0200, -.127, -.086, 5),)):
                    o = r.random() * 6; e = [Vector((rad * math.cos(o + 2 * math.pi * j / sd), 0, rad * math.sin(o + 2 * math.pi * j / sd))) for j in range(sd)]
                    for j in range(sd): p, q = e[j], e[(j + 1) % sd]; m.quad([c + p + Vector((0, y0, 0)), c + p + Vector((0, y1, 0)), c + q + Vector((0, y1, 0)), c + q + Vector((0, y0, 0))], [(u0 + j * .02, vt(0)), (u0 + j * .02, vt(.7)), (u0 + j * .02 + .02, vt(.7)), (u0 + j * .02 + .02, vt(0))], 'TruckWheel')
                    m.quad([c + p + Vector((0, y1, 0)) for p in e[::-1]], [(u0 + p.x * 1.1, vt(.85 + p.z * 6)) for p in e[::-1]], 'TruckWheel')
        if lod == 0:  # cap screws, valve, and a lead weight clipped to the lip
            [m.cyl((.072 * math.cos(k), .030, .072 * math.sin(k)), (.072 * math.cos(k), .042, .072 * math.sin(k)), .0075, 'TruckWheel', 6) for k in [turn + i * math.pi / 3 for i in range(6)]]; a = turn + .33; d = Vector((math.cos(a), 0, math.sin(a))); m.tube([d * .262 + Vector((0, .01, 0)), d * .250 + Vector((0, .045, 0)), d * .247 + Vector((0, .085, 0))], [.006, .006, .0075], 'TruckWheel', 6); a += 2.1
            for k in range(3): q = a + k * .07; e = [(q, .1095), (q, .1045), (q + .07, .1045), (q + .07, .1095)]; m.quad([Vector((rr * math.cos(x), y + .004, rr * math.sin(x))) for rr, (x, y) in zip((.2975, .2850, .2850, .2975), e)][::-1], [(k * .02, vt(.1)), (k * .02, vt(.4)), (k * .02 + .02, vt(.4)), (k * .02 + .02, vt(.1))][::-1], 'TruckWheel')
        out = [0, 0]  # Blender shows both sides of a face, Unity only one: the tyre must face away from its own core (the walls of the grooves face sideways)
        for q in m.f:
            e = [Vector(m.v[i]) for i in q]; c = sum(e, Vector()) / len(e); rr = math.hypot(c.x, c.z)
            if rr > .32: out[(e[1] - e[0]).cross(e[2] - e[0]).dot(c - Vector((c.x / rr * .40, 0, c.z / rr * .40))) > 0] += 1
        assert out[1] > 3 * out[0], f'tyre inside out {out}'
        return m
    for n, seed in (('A', 5), ('B', 11)):
        reset(); objs = [wheel(l, seed).object(f'TruckWheel{n}_LOD{l}', sharp=38) for l in range(3)]; export(objs, f'{out}/SM_TruckWheel{n}.fbx')

def textures():
    import numpy as np
    from weather import Panel, fbm, ss, text, save, nd, rgb
    W = N; bc = np.zeros((N, W, 3), np.float32) + .1; mas = np.zeros((N, W, 4), np.float32); mas[..., 1] = 1; hgt = np.zeros((N, W), np.float32); r = np.random.default_rng(21); u = np.arange(W) / W
    def rows(k): a, b, _ = STRIP[k]; return slice(a, b), b - a
    def soft(m, s=1.0): return nd.gaussian_filter(m.astype(np.float32), s, mode=('nearest', 'wrap'))
    # ---- side wall: rings, lettering, serrations, notched shoulder
    sl, h = rows('side'); s = (np.arange(h) / h * run(SIDE)[-1])[:, None]; H = np.zeros((h, W), np.float32)
    for c, w, k in ((.012, .010, .0030), (.030, .0022, .0010), (.036, .0022, .0010), (.126, .0022, .0010), (.150, .0035, .0016), (.172, .0030, .0014)): H += k * ss(0, .0016, w / 2 + .0008 - np.abs(s - c))
    H += .0006 * (np.sin(2 * np.pi * u * 150)[None] > 0) * ss(0, .002, .0095 - np.abs(s - .1385)); letters = np.zeros((h, W), np.float32); ppm = h / run(SIDE)[-1]
    def word(t, px, x, c):
        a = np.asarray(text(t, px, 'SairaCondensed-Bold.ttf', px * .06), np.float32)[::-1] / 255; y = int(c * ppm - a.shape[0] / 2); w = min(a.shape[1], W - x); letters[y:y + a.shape[0], x:x + w] = np.maximum(letters[y:y + a.shape[0], x:x + w], a[:, :w])
    word('BRACKHOLM', 62, 60, .082); word('TRAILER RIB', 26, 430, .096); word('11 R 22.5', 34, 640, .086); word('148/145 M', 18, 800, .097); word('TUBELESS  RADIAL', 15, 430, .068); word('REGROOVABLE', 15, 800, .068)
    H += .0011 * soft(letters, .7); notch = ss(.36, .42, (u * 27 % 1)) * ss(.36, .42, 1 - (u * 27 % 1)); H -= .0045 * notch[None] * ss(.186, .194, s)
    big, fine = fbm(h, W, 330, r, 5, wrap=True), fbm(h, W, 26, r, 4, wrap=True); H += .0004 * (fine - .5); cracks = ss(.93, .99, 1 - np.abs(fbm(h, W, 60, r, 4, wrap=True) - .5) * 2) * ss(.55, .8, big); H -= .0005 * cracks
    low = nd.gaussian_filter(H, 5, mode=('nearest', 'wrap')) - H; dust = np.clip(.16 + .62 * ss(.35, .85, big) + 260 * np.clip(low, 0, 1) + .35 * ss(.030, 0, s) + .22 * ss(.17, .21, s), 0, 1) * (.72 + .4 * fine)
    scuff = np.zeros((h, W), np.float32)
    for _ in range(46): y, x, l = int((.150 + .072 * r.random() ** .6) * ppm), r.integers(0, W), int(r.exponential(60)) + 8; scuff[min(y, h - 1), np.arange(x, x + l) % W] = r.random()
    scuff = np.clip(soft(scuff, .8) * 2.2, 0, 1) * (fine > .35); c = rgb((37, 36, 36))[None, None] * (.9 + .25 * fine[..., None]); c = c + (rgb((84, 79, 72)) - c) * (np.clip(dust, 0, 1) * .46)[..., None]; c = c + (rgb((104, 100, 95)) - c) * (.55 * scuff)[..., None]; c *= (1 - .5 * notch[None] * ss(.186, .194, s))[..., None]
    bc[sl] = c; mas[sl, :, 1] = np.clip(1 - 150 * np.clip(low, 0, 1), .45, 1) * (.62 + .38 * ss(0, .022, s)); mas[sl, :, 3] = np.clip(.44 - .30 * dust - .1 * scuff + .06 * soft(letters), .08, .5); hgt[sl] = H
    # ---- tread: five ribs with zigzag sipes, notched shoulders, stones and dust in the grooves (the grooves themselves are mesh)
    tl, h = rows('tread'); y = ((np.arange(h) + .5) / h * 2 - 1)[:, None] * TREAD[0][0]; ay = np.abs(y); groove = np.maximum(ss(.0072, .0058, np.abs(ay - .056)), ss(.0072, .0058, np.abs(ay - .018))); H = np.zeros((h, W), np.float32)
    zig = .0045 * np.abs((y / .012) % 2 - 1); x = (u[None] * 1.058 + zig) % (1.058 / 40); H -= .0030 * ss(.0011, .0005, np.abs(x - .013)) * (1 - groove) * (ay < .062); lug = ss(.36, .42, (u * 27 % 1)) * ss(.36, .42, 1 - (u * 27 % 1)); H -= .0060 * lug[None] * ss(.076, .083, ay)
    big, fine = fbm(h, W, 300, r, 5, wrap=True), fbm(h, W, 18, r, 4, wrap=True); H += .0007 * (fine - .5); worn = ss(.4, .8, big); dust = np.clip(.30 + .35 * worn + .5 * groove + .5 * lug[None] * ss(.076, .083, ay), 0, 1) * (.7 + .5 * fine)
    c = rgb((40, 39, 38))[None, None] * (.85 + .35 * fine[..., None]); c = c + (rgb((88, 82, 74)) - c) * (np.clip(dust, 0, 1) * .46)[..., None]; c *= (1 - .45 * groove - .4 * ss(.0005, .003, -H) * (1 - groove))[..., None]
    bc[tl] = c; mas[tl, :, 1] = np.clip(1 - .62 * groove - .45 * ss(.0005, .003, -H), .2, 1); mas[tl, :, 3] = np.clip(.34 - .22 * dust, .08, .4); hgt[tl] = H
    # ---- rim: silver paint, five hand holes and five studs per repeat, rust where water stands, brake dust in the dish
    rl, h = rows('rim'); s = run(RIM); p = Panel(h, W, 512, (158, 157, 151), 23, .50, None, edge=False, streak=0, grime=.42, wrap=True).scratches(26, 0, 1, .12); c, m, H = p.done(); d = (np.arange(h) / h * s[-1])[:, None]; circ = 2 * math.pi * .2235 / 2
    ux = ((u * 5) % 1 - .5) * circ / 5; hole = np.hypot(ux[None] / 1.12, d - s[HOLE]); inside = ss(.0255, .0235, hole); edge = ss(.0235, .0265, hole) * ss(.036, .028, hole); stud = np.hypot((((u * 5 + .5) % 1 - .5) * 2 * math.pi * PCD / 10)[None], d - (s[11] + (.185 - PCD)))
    H = H * .35 + .0028 * edge - .004 * inside; bead = ss(.004, .001, np.abs(d - s[8])); H += .0016 * bead; rusty = np.clip(.75 * ss(.050, .028, hole) * ss(.3, .7, p.fine) + .85 * ss(.038, .024, stud) * ss(.25, .6, p.fine) + .55 * bead * p.fine + .7 * ss(.030, .004, d) * ss(.42, .7, p.fine), 0, 1); rs = p.rusty * .85
    c = c + (rs - c) * rusty[..., None]; H -= .0003 * rusty; deep = ss(.05, .30, d); soot = np.clip(deep * (.42 + .4 * p.big) + .5 * ss(.10, .02, np.abs(d - s[7])) * p.fine, 0, 1); c = c * (1 - .66 * soot[..., None]) + .66 * soot[..., None] * rgb((58, 51, 44)) * (.75 + .5 * p.fine[..., None]); c = c * (1 - inside[..., None]) + inside[..., None] * .022
    bc[rl] = c; mas[rl] = m; mas[rl, :, 0] = np.clip(m[..., 0] * .5 + .25 * (1 - rusty) * (1 - soot), 0, 1) * (1 - inside); mas[rl, :, 1] = np.clip((1 - .50 * deep) * (1 - .9 * inside) * (1 - .3 * ss(.034, .024, stud)), .05, 1); mas[rl, :, 3] = np.clip((.52 - .30 * rusty - .28 * soot) * (1 - inside), .04, .6); hgt[rl] = H
    # ---- hub and nuts: oily cast steel
    for k, tone, sd in (('hub', (62, 60, 58), 31), ('nut', (120, 104, 88), 32)):
        q, h = rows(k); p = Panel(max(h, 64), W, 512, tone, sd, .62, None, edge=False, streak=0, grime=.7, wrap=True); c, m, H = p.done(); c, m, H = c[:h], m[:h], H[:h]; bc[q] = c * (.8 if k == 'hub' else .95); mas[q] = m; mas[q, :, 0] = .35; mas[q, :, 1] = .62 if k == 'hub' else .8; mas[q, :, 3] = .38; hgt[q] = H * .3
    for k in STRIP:  # carry the edge rows into the gaps, so smaller mip levels stay clean
        a, b, _ = STRIP[k]
        for t in (bc, mas, hgt): t[max(0, a - 4):a] = t[a]; t[b:b + 4] = t[b - 1]
    dst = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets/Game/Maps/Drydock/Models/T_TruckWheel')); save(dst, bc, mas, hgt, 1000, False); print('ok', dst)

if __name__ == '__main__':
    try: import bpy
    except ImportError: textures()
    else: meshes(sys.argv[sys.argv.index('--') + 1])
