"""People were here: barricades, sandbags, camp and sick bay. What they carried: carried.py.   Blender ... -P Tools/maps/whitehouse/camp.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *; from ruin import stick, lump, _box; from rooms import ballchair
for n in list(ALL): del ALL[n]
import random
MA, FL, WD, I, PO, SD = 'Mahogany', 'MahoganyFlame', 'WalnutDark', 'Iron', 'PaintOlive', 'SteelDark'
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
def _tube(p, r, m, n=6): g = Mesh(); g.tube(p, r, m, n); return g
def low(g, M):
    """Turns a mesh and sets it on the floor."""
    h = Mesh(); h.add(g, M); z = min(v[2] for v in h.v); h.v = [(x, y, v - z) for x, y, v in h.v]; return h
def bag(m, at, turn, r, s=1., tilt=0): g = Mesh(); g.cushion((0, 0, 0), (.52 * s, .29 * s, .165 * s), 'Burlap', .42, 4); g.tube([(.24 * s, 0, 0), (.30 * s, r.uniform(-.02, .02), -.01)], [.045 * s, .02 * s], 'Burlap', 6); m.add(g, T(at) @ R(turn) @ R(tilt, 'Y') @ R(r.uniform(-5, 5), 'X'))
def bags(m, L, rows, r, slope=False):
    for j in range(rows):
        n = round(L / .46) - (j if slope else j % 2); off = .22 * (j % 2) * (not slope)
        for i in range(n):
            for d in ((0, 1) if j < rows - 1 else (0,)): bag(m, (-L / 2 + .24 + .44 * i + off + r.uniform(-.02, .02), -.12 if d == 0 else .13, .080 + .148 * j), r.uniform(-7, 7) + 180 * r.randrange(2), r, r.uniform(.94, 1.04))
@prop
def SandbagWall(): k = Kit('SandbagWall', 'Fabric', sharp=70); bags(k.m, 1.7, 7, random.Random(1)); k.col((0, 0, .5), (1.75, .52, 1.0)); k.save()
@prop
def SandbagEnd(): k = Kit('SandbagEnd', 'Fabric', sharp=70); bags(k.m, 1.7, 4, random.Random(2), slope=True); k.col((-.35, 0, .30), (1.0, .52, .6)); k.col((.4, 0, .15), (.8, .5, .3)); k.save()
@prop
def SandbagHeap():
    k = Kit('SandbagHeap', 'Fabric', sharp=70); r = random.Random(3); [bag(k.m, (r.uniform(-.55, .55), r.uniform(-.4, .4), .08), r.uniform(0, 360), r) for _ in range(9)]; [bag(k.m, (r.uniform(-.3, .3), r.uniform(-.25, .25), .22), r.uniform(0, 360), r, 1, r.uniform(-14, 14)) for _ in range(4)]; bag(k.m, (.05, 0, .35), 40, r)
    k.m.cloth(lambda u, v: (.75 * (1 - v) * math.cos(u * TAU) + .1, .55 * (1 - v) * math.sin(u * TAU), .05 * v ** .7 - .004), 20, 4, 'FrozenSoil', (3, .7)); k.col((0, 0, .18), (1.2, .9, .36)); k.save()
def desk(m, w, d, h): m.box((0, 0, h), (w, d, .035), FL, .006); [m.leg((x, y, 0), h, MA, .035, 'taper', 8) for x in (-w / 2 + .07, w / 2 - .07) for y in (-d / 2 + .07, d / 2 - .07)]; m.box((0, 0, h - .09), (w - .12, d - .12, .13), MA, .004)
def cupboard(m, w, d, h): m.box((0, 0, h / 2), (w, d, h), MA, .006); [panel(m, (s * w / 4, -d / 2, h * .52), w / 2 - .10, h - .30, MA, face=FL) for s in (-1, 1)]; ring4(m, w, d, h - .05, grow(CORNICE, .9), MA)
def barricade(name, a1):
    k = Kit(name, 'Wood', sharp=40); m = k.m; r = random.Random(1 if a1 else 2)
    g = Mesh(); desk(g, 1.9, .95, .76); m.add(low(g, R(84, 'X')), T((-.25 if a1 else .3, -.10, 0)) @ R(3)); g = Mesh(); cupboard(g, 1.05, .45, 1.85); m.add(low(g, R(8, 'X') @ R(-4 if a1 else 78, 'Y')), T((.62, .22, 0) if a1 else (-.35, .22, .90)) @ R(6))
    A = ((-.85, .15, .55, 40, 110, 20), (-.35, .10, 1.02, 200, 75, -40), (.10, -.30, 0, 80, -95, 10), (-.95, -.32, 0, 300, 60, 60)); B = ((.75, .15, .75, 130, 100, 30), (.95, -.25, 0, 20, -80, 40), (-.95, -.25, 0, 250, 95, 0), (.15, .2, .85, 310, 160, 20))
    for x, y, z, a, b, c in (A if a1 else B): g = Mesh(); ballchair(g); m.add(low(g, R(b, 'X') @ R(c, 'Y') @ T((0, 0, -.45))), T((x, y, z)) @ R(a))
    for _ in range(4): x = r.uniform(-1.1, 1.1); stick(m, (x, -.42 + r.uniform(-.05, .05), r.uniform(.02, .5)), (x + r.uniform(-.7, .7), -.36, r.uniform(1.1, 1.75)), .17, .024, 'PlankRaw', r, .06)
    g = Mesh(); g.cushion((0, 0, 0), (.9, 1.7, .16), 'LinenWhite', .15, 7); m.add(low(g, R(78, 'X')), T((.95 if a1 else -.9, .32, .02)) @ R(-8)); m.tube(bez([(-1.1, -.45, .9), (-.4, -.50, .75), (.5, -.52, 1.05), (1.15, -.42, .8)], 14), .010, 'Rubber', 5); k.col((0, 0, .75), (2.5, .95, 1.5)); k.save()
@prop
def BarricadeA(): barricade('BarricadeA', True)
@prop
def BarricadeB(): barricade('BarricadeB', False)
@prop
def BarbedWire():
    """A loose coil, 2 m along X."""
    k = Kit('BarbedWire', 'Metal'); m = k.m; r = random.Random(4); n = 260; P = [Vector((-1 + 2 * i / n + .05 * math.sin(i * .9), .34 * math.cos(i * TAU / 26) * (1 + .1 * math.sin(i * .37)), .36 + .34 * math.sin(i * TAU / 26) * (1 + .08 * math.sin(i * .23)))) for i in range(n + 1)]; m.tube(P, .0030, I, 3, caps=False)
    for i in range(3, n, 4): d = (P[i] - P[i - 1]).normalized(); a = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))).cross(d).normalized() * .024; b = d.cross(a).normalized() * .003; q = [P[i] - a, P[i] - b, P[i] + a, P[i] + b]; m.quad(q, [(0, 0)] * 4, I); m.quad(q[::-1], [(0, 0)] * 4, I)
    k.col((0, 0, .35), (2.0, .55, .7)); k.save()
@prop
def FloodStand():
    k = Kit('FloodStand', 'Metal'); m = k.m; h = 1.75; [m.add(_tube([(0, -.02, h * .42), (0, -.50, .02)], .012, 'PaintYellow', 6), R(120 * i + 30)) for i in range(3)]; [m.add(_tube([(0, -.02, .28), (0, -.27, .33)], .008, SD, 5), R(120 * i + 30)) for i in range(3)]; m.cyl((0, 0, .15), (0, 0, h), .016, SD, 8); m.box((0, 0, h), (.74, .035, .035), SD, .003)
    for s in (-1, 1): g = Mesh(); g.box((0, 0, 0), (.27, .07, .20), 'PaintYellow', .012); g.box((0, -.037, 0), (.225, .006, .155), 'GlowBulb' if s > 0 else 'GlassBlack', .001); [g.tube([(-.11 + .055 * i, -.050, -.085), (-.11 + .055 * i, -.050, .085)], .003, SD, 4) for i in range(5)]; [g.box((-.10 + .033 * i, .045, 0), (.008, .03, .17), 'PaintYellow', 0) for i in range(7)]; m.add(g, T((s * .24, -.02, h + .12)) @ R(s * -9) @ R(14 if s > 0 else 40, 'X'))
    m.tube(bez([(0, .02, 1.2), (.1, .3, .3), (.3, .5, .02), (.7, .35, .012), (.9, .5, .012)], 16), .008, 'Rubber', 6); k.col((0, 0, .95), (.45, .45, 1.9)); k.save()
@prop
def FireBarrel():
    """Oil drum with holes, coals and boards in it; the fire belongs at y 0.95."""
    k = Kit('FireBarrel', 'Metal', sharp=40); m = k.m; r = random.Random(6); m.lathe([(0, .01), (.28, .01), (.29, .02), (.29, .30), (.302, .315), (.29, .33), (.29, .58), (.302, .595), (.29, .61), (.29, .86), (.30, .88), (.285, .88), (.275, .85), (.270, .62), (0, .62)], 'BarrelRust', 26)
    for i in range(10): z = r.choice((.16, .45, .72)); m.lathe([(.022, 0), (0, .002)], 'GlowEmber' if z < .5 else 'Charcoal', 8, M=R(r.uniform(0, 360)) @ T((0, -.2905, z)) @ R(90, 'X'))
    for i in range(18): a, q = r.uniform(0, TAU), .24 * r.random() ** .6; lump(m, (q * math.cos(a), q * math.sin(a), .66), r.uniform(.06, .12), 'GlowEmber' if i % 3 == 0 else 'Charcoal', r)
    for i in range(5): a = r.uniform(0, TAU); stick(m, (.12 * math.cos(a), .12 * math.sin(a), .62), (-.22 * math.cos(a + .4), -.22 * math.sin(a + .4), 1.02 + r.uniform(0, .18)), .06, .025, 'WoodBurnt', r, .06)
    k.col((0, 0, .45), (.54, .54, .90)); k.save()
def blanket(m, x0, x1, w, z, hang, mat, seed, th=.012):
    r = random.Random(seed); p = [r.uniform(0, 6) for _ in range(3)]
    def f(u, v): x, y = x0 + (x1 - x0) * u, (v - .5) * (w + 2 * hang); ov = max(0, abs(y) - w / 2); return (x + .03 * math.sin(v * 9 + p[0]), math.copysign(min(abs(y), w / 2 + .012 + .06 * ov), y), z + .012 + .012 * math.sin(u * 13 + v * 6 + p[1]) + .010 * math.sin(v * 17 + p[2]) - ov * (.85 + .2 * math.sin(u * 9)))
    m.cloth(f, 18, 20, mat, (x1 - x0, w + 2 * hang), True, th)
@prop
def CampBed():
    k = Kit('CampBed', 'Fabric', sharp=70); m = k.m; L, w, h = 1.95, .68, .42; [m.tube([(-L / 2, y, h), (L / 2, y, h)], .014, SD, 7) for y in (-w / 2, w / 2)]
    for x in (-L * .42, 0, L * .42): m.tube([(x, -w / 2, h), (x, w / 2 * .85, .01)], .011, SD, 6); m.tube([(x + .03, w / 2, h), (x + .03, -w / 2 * .85, .01)], .011, SD, 6)
    m.cloth(lambda u, v: ((u - .5) * L, (v - .5) * w, h + .012 - .035 * math.sin(math.pi * v) * (.6 + .4 * math.sin(u * 5))), 12, 6, PO, (L, w), True, .004); m.cushion((-.75, 0, .50), (.34, .52, .11), 'LinenWhite', .5, 6); blanket(m, -.45, .95, .66, .435, .20, 'LinenGrey', 1); k.col((0, 0, .23), (1.95, .70, .46)); k.save()
@prop
def StretcherBlood():
    k = Kit('StretcherBlood', 'Fabric', sharp=70); m = k.m; [m.tube([(-1.1, y, .15), (1.1, y, .15)], .019, WD, 8) for y in (-.27, .27)]; [m.tube([(x, y, .15), (x, y, .0)], .012, SD, 6) for x in (-.75, .75) for y in (-.27, .27)]; m.cloth(lambda u, v: ((u - .5) * 1.8, (v - .5) * .54, .165 - .05 * math.sin(math.pi * v)), 10, 6, 'LinenBlood', (1.8, .54), True, .004); blanket(m, .15, .80, .46, .13, .06, 'LinenGrey', 5); k.col((0, 0, .10), (2.1, .6, .2)); k.save()
@prop
def TriageTable():
    """Long table made a surgeon's: bloody sheet, bowl, instruments, bottles, bandages. 1.8 x 0.8."""
    k = Kit('TriageTable', 'Wood', sharp=60); m = k.m; r = random.Random(7); desk(m, 1.8, .80, .78); blanket(m, -.75, .55, .78, .80, .22, 'LinenBlood', 3, .004); m.lathe([(.08, 0), (.15, .06), (.155, .065), (.145, .062), (.08, .008), (0, .006)], 'Enamel', 20, (.70, .15, .80)); m.lathe([(.125, .045), (0, .045)], 'BloodWet', 20, (.70, .15, .80))
    for i in range(7): m.add(_box((.16, .008, .003), 'Chrome', .001), T((.62 + .018 * i, -.22 + r.uniform(-.02, .02), .802)) @ R(80 + r.uniform(-12, 12)))
    for i in range(6): h = r.uniform(.07, .16); m.lathe([(.024, 0), (.026, h * .7), (.010, h * .8), (.012, h)], ('GlassClear', 'EnamelGreen', 'LeatherOxblood', 'Porcelain')[i % 4], 12, (.83 - .05 * (i % 3), .30 - .06 * (i // 3), .80))
    for i in range(5): m.lathe([(0, 0), (.032, 0), (.032, .06), (0, .06)], 'LinenWhite', 12, M=T((-.82 + .07 * i, .32, .80)) if i % 2 else T((-.82 + .07 * i, .33, .832)) @ R(90, 'X'))
    b = T((-.70, -.22, .865)) @ R(12); m.add(_box((.30, .20, .13), 'Enamel', .010), b); m.add(_box((.03, .10, .002), 'EnamelRed', 0), b @ T((0, 0, .0664))); m.add(_box((.10, .03, .002), 'EnamelRed', 0), b @ T((0, 0, .0672))); k.col((0, 0, .40), (1.8, .8, .80)); k.save()
@prop
def MedicalWaste():
    """Bandages, a drip bag, gloves, syringes: 1.1 m."""
    k = Kit('MedicalWaste', 'Fabric', collider='none', sharp=70); m = k.m; r = random.Random(8)
    for i in range(6):
        x, y, a = r.gauss(0, .28), r.gauss(0, .25), r.uniform(0, 6)
        def f(u, v, x=x, y=y, a=a, i=i): b = a + .8 * math.sin(u * 4); return (x + (u - .5) * .55 * math.cos(b) + (v - .5) * .07 * math.sin(a), y + (u - .5) * .55 * math.sin(b) - (v - .5) * .07 * math.cos(a), .006 + .018 * abs(math.sin(u * 11 + i)))
        m.cloth(f, 14, 1, 'LinenBlood' if i % 2 == 0 else 'LinenWhite', (.5, .07), True, .002)
    for i in range(4): m.lathe([(0, 0), (.028, 0), (.028, .055), (0, .055)], 'LinenWhite', 10, M=T((r.gauss(0, .3), r.gauss(0, .3), .028)) @ R(r.uniform(0, 360)) @ R(90, 'X'))
    m.cushion((.25, -.2, .012), (.14, .22, .024), 'GlassClear', .3, 5); m.tube(bez([(.25, -.09, .01), (.1, .1, .012), (-.3, 0, .012), (-.35, -.3, .008)], 14), .0028, 'Crystal', 5)
    for i in range(5): m.lathe([(.005, 0), (.007, .01), (.007, .08), (.012, .082), (.012, .086), (.004, .088), (.004, .13)], 'Enamel', 7, M=T((r.gauss(0, .3), r.gauss(0, .28), .008)) @ R(r.uniform(0, 360)) @ R(90, 'X'))
    [m.cushion((r.gauss(0, .3), r.gauss(0, .3), .008), (.10, .17, .014), 'VelvetBlue', .5, 4, R(r.uniform(0, 360))) for _ in range(3)]; k.save()
@prop
def BodyBag():
    """Closed, somebody in it, 1.95 along X."""
    k = Kit('BodyBag', 'Fabric', collider='none', sharp=80); m = k.m; end = lambda u: math.sin(math.pi * min(1, max(0, u * .96 + .02))); W = lambda u: .31 * end(u) ** .35 * (1 - .25 * smooth(.45, 1, u)); H = lambda u: (.09 + .10 * math.exp(-((u - .10) / .06) ** 2) + .13 * math.exp(-((u - .34) / .15) ** 2) + .05 * math.exp(-((u - .66) / .1) ** 2) + .09 * math.exp(-((u - .94) / .035) ** 2)) * end(u) ** .3
    m.cloth(lambda u, v: ((u - .5) * 1.95, -W(u) * math.cos(math.pi * v) * (1 + .05 * math.sin(u * 31)), max(0, H(u) * math.sin(math.pi * v) ** .7 + .007 * math.sin(u * 37 + v * 9) * math.sin(math.pi * v))), 44, 14, 'PlasticBlack', (2, .7)); m.tube([((u - .5) * 1.95, .015 * math.sin(u * 6), H(u) + .006) for u in [i / 32 for i in range(1, 32)]], .006, SD, 5); [m.tube([(x, s * .26, .10), (x + .05, s * .36, .05), (x + .20, s * .36, .05), (x + .25, s * .26, .10)], .009, 'Rubber', 5) for x in (-.65, .35) for s in (-1, 1)]; k.save()
if __name__ == '__main__': main()
