"""Blender: the big made-for-this-map pieces of DRYDOCK. Coordinates are map metres with y = north and z = up, so models drop in at the origin (yaw 180 in Unity).
   Blender -b --factory-startup -P Tools/maps/drydock/structures.py -- outdir [Name ...]"""
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib_mesh import *
A = sys.argv[sys.argv.index('--') + 1:]; OUT, ONLY = A[0], A[1:]
V = Vector
def deck(m, x0, y0, x1, y1, z, mat='Grating'):
    m.quad([V((x0, y0, z)), V((x1, y0, z)), V((x1, y1, z)), V((x0, y1, z))], [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], mat)
def rail(m, a, b, mat='Galvanised', kick=True, lod=0, step=1.5):
    a, b = V(a), V(b); n = max(1, round((b - a).length / step)); up = V((0, 0, 1)); sd = 8 if lod == 0 else 4
    for h, r in ((1.1, .021), (0.58, .017)): m.tube([a + up * h, b + up * h], r, mat, sd)
    for i in range(n + 1): p = a.lerp(b, i / n); m.tube([p, p + up * 1.1], .021, mat, sd, caps=False); lod == 0 and m.box(p + up * .012, (.09, .09, .016), mat, .003)
    if kick: m.beam(a + up * .07, b + up * .07, .006, .12, mat, 0)
def stair(m, foot, dx, width, rise, run, lod=0, kind='Grating'):
    """Straight flight along +-x. foot is the centre of the first step's front edge."""
    foot = V(foot); n = round(rise / .2); sh, sd = rise / n, run / n; top = foot + V((dx * run, 0, rise))
    for s in (-1, 1): y = V((0, s * (width / 2 + .03), 0)); m.beam(foot + y + V((-dx * .05, 0, -.02)), top + y + V((dx * .05, 0, -.02)), .055, .24, 'PaintYellow', .003, kind='C' if lod == 0 else 'box', t=.01)
    for i in range(n):
        z = sh * (i + 1); x = foot.x + dx * sd * (i + .5); e = [.55, .55 if i < n - 1 else .5][::dx]; deck(m, x - sd * e[0], foot.y - width / 2, x + sd * e[1], foot.y + width / 2, foot.z + z, kind); m.box((x - dx * sd * .5, foot.y, foot.z + z - .015), (.035, width, .036), 'PaintYellowWorn', .003 if lod == 0 else 0)  # 3 mm above the tread, in one plane they flicker
        if lod == 0: [m.box((x, foot.y + s * width / 2, foot.z + z - .023), (sd * 1.05, .012, .04), 'Galvanised', 0) for s in (-1, 1)]

ZS, ZN, LX, WY = -16.6, 5.2, 3.6, 8.0
def crane(lod):
    m = Mesh(); Y = 'PaintYellow'; D = 'PaintBlueGrey'; b = .012 if lod == 0 else 0
    for x in (-LX, LX):
        for y in (ZS, ZN):
            # leg: box column with flanges, a bolted joint and stiffeners
            m.box((x, y, 4.55), (.62, .62, 7.1), Y, b)
            for z in (1.02, 4.4, 4.46, 8.02): m.box((x, y, z), (.82, .82, .035), Y, .004 if lod == 0 else 0)
            if lod == 0:
                for z in (4.4,):
                    for i in range(-2, 3):
                        for s in (-1, 1): m.cyl((x + i * .17, y + s * .37, z - .035), (x + i * .17, y + s * .37, z + .10), .018, 'Galvanised', 6); m.cyl((x + s * .37, y + i * .17, z - .035), (x + s * .37, y + i * .17, z + .10), .018, 'Galvanised', 6)
                for a in range(4):
                    c, s = [(1, 0), (0, 1), (-1, 0), (0, -1)][a]; m.box((x + c * .345, y + s * .345, 1.2), (.02 + .06 * abs(c), .02 + .06 * abs(s), .32), Y, 0)
                m.box((x, y - .315, 1.9), (.36, .02, .5), 'PaintYellowWorn', .004); m.tube([(x - .2, y + .33, 7.6), (x - .2, y + .33, 1.1)], .022, 'Galvanised', 6); m.tube([(x - .12, y + .33, 7.6), (x - .12, y + .33, 1.4)], .014, 'Rubber', 6)
            # bogie: equaliser, two wheels, buffers, motor
            m.box((x, y, .78), (1.5, .52, .42), D, .03 if lod == 0 else 0); 
            for s in (-1, 1):
                m.box((x + s * .72, y - .22, .42), (.74, .06, .52), D, .015 if lod == 0 else 0); m.box((x + s * .72, y + .22, .42), (.74, .06, .52), D, .015 if lod == 0 else 0); m.cyl((x + s * .72, y - .09, .27), (x + s * .72, y + .09, .27), .25, 'SteelBare', 20 if lod == 0 else 8); m.cyl((x + s * .72, y + .09, .27), (x + s * .72, y + .13, .27), .30, 'SteelBare', 20 if lod == 0 else 8)
                m.box((x + s * 1.14, y, .5), (.10, .3, .3), 'Hazard', .01 if lod == 0 else 0); m.cyl((x + s * 1.19, y, .5), (x + s * 1.33, y, .5), .075, 'Rubber', 10)
            o = 1 if x > 0 else -1; m.cyl((x + o * .3, y - .28, .82), (x + o * .3, y - .74, .82), .13, D, 14); m.box((x + o * .3, y - .52, .99), (.16, .2, .10), D, .01 if lod == 0 else 0)
    for y in (ZS, ZN):  # portal beams
        m.box((0, y, 7.42), (8.2, .5, .66), Y, b); 
        for s in (-1, 1): m.beam((s * (LX - .2), y, 5.7), (s * (LX - 1.5), y, 7.1), .22, .22, Y, .01 if lod == 0 else 0)
        if lod == 0: [m.box((-3 + i * 1.0, y, 7.42), (.02, .56, .60), Y, 0) for i in range(7)]
    y0, y1 = ZS - .35, ZN + .35
    for s in (-1, 1):  # main girders
        m.box((s * 1.9, (y0 + y1) / 2, 9.0), (.62, y1 - y0, 1.72), Y, b); m.box((s * 1.9, (y0 + y1) / 2, 9.88), (.80, y1 - y0, .04), Y, 0); m.box((s * 1.9, (y0 + y1) / 2, 8.12), (.80, y1 - y0, .04), Y, 0); m.box((s * 1.9, (y0 + y1) / 2, 9.95), (.07, y1 - y0, .10), 'SteelBare', .01 if lod == 0 else 0)
        if lod == 0:
            for i in range(15): yy = y0 + .4 + i * (y1 - y0 - .8) / 14; [m.box((s * 1.9 + e * .35, yy, 9.0), (.08, .014, 1.68), Y, 0) for e in (-1, 1)]
    for y in (y0 + .2, y1 - .2): m.box((0, y, 9.1), (3.2, .34, .8), Y, b); m.box((0, y + (-.25 if y < 0 else .25), 9.98), (4.4, .12, .16), 'Hazard', .01 if lod == 0 else 0)
    # decks
    for k, (xa, ya, xb, yb) in enumerate(((-4.2, ZS - 2.25, 4.2, ZS + 1.2), (-4.2, ZN - 1.3, 4.2, ZN + 2.2), (-4.2, ZS + 1.2, -2.3, ZN - 1.3), (2.3, ZS + 1.2, 4.2, ZN - 1.3))):
        deck(m, xa, ya, xb, yb, WY); th = .008 * (k // 2)  # where two frames share a side one is thinner and hides in the other
        for (p, q) in (((xa, ya), (xb, ya)), ((xb, ya), (xb, yb)), ((xb, yb), (xa, yb)), ((xa, yb), (xa, ya))): m.beam((*p, WY - .075), (*q, WY - .075), .06 - th, .14 - th, D, .003, kind='C' if lod == 0 else 'box', t=.008)
        n = max(1, round(max(xb - xa, yb - ya) / 1.1))
        for i in range(1, n):
            if xb - xa > yb - ya: x = xa + (xb - xa) * i / n; m.beam((x, ya, WY - .06), (x, yb, WY - .06), .05, .10, D, 0)
            else: y = ya + (yb - ya) * i / n; m.beam((xa, y, WY - .06), (xb, y, WY - .06), .05, .10, D, 0)
    for s in (-1, 1):
        rail(m, (s * 4.15, ZS - .4, WY), (s * 4.15, ZN + 2.15, WY), lod=lod); stair(m, (s * 15, ZS - 1.3, 0), -s, 1.62, 4, 5, lod); stair(m, (s * 9, ZS - 1.3, 4), -s, 1.62, 4, 4.8, lod); deck(m, *(sorted((s * 9, s * 10))[0], ZS - 2.15), *(sorted((s * 9, s * 10))[1], ZS - .45), 4.0)
        for dy in (-.87, .87):
            y = ZS - 1.3 + dy; rail(m, (s * 14.9, y, .08), (s * 10, y, 4), 'Galvanised', False, lod); rail(m, (s * 10, y, 4), (s * 9, y, 4), lod=lod); rail(m, (s * 9, y, 4), (s * 4.2, y, WY), 'Galvanised', False, lod)
        for x in (10, 9):
            for dy in (-.7, .7): m.box((s * x, ZS - 1.3 + dy, 1.96), (.14, .14, 3.92), Y, .01 if lod == 0 else 0); m.box((s * x, ZS - 1.3 + dy, .015), (.32, .32, .03), D, 0)
            m.beam((s * x, ZS - 2.0, .5), (s * x, ZS - .6, 3.6), .06, .06, D, 0, kind='L', t=.008); m.beam((s * x, ZS - .6, .5), (s * x, ZS - 2.0, 3.6), .06, .06, D, 0, kind='L', t=.008)
        m.beam((s * 10, ZS - 1.3 - .7, 3.86), (s * 9, ZS - 1.3 - .7, 3.86), .1, .16, D, 0); m.beam((s * 10, ZS - 1.3 + .7, 3.86), (s * 9, ZS - 1.3 + .7, 3.86), .1, .16, D, 0)
        # switchgear platform on the north legs
        deck(m, min(s * 3.9, s * 5.3), ZN - 2.6, max(s * 3.9, s * 5.3), ZN - .2, 6.3, 'ChequerPlate'); m.box((s * 4.6, ZN - 1.4, 6.24), (1.4, 2.4, .1), D, 0); m.beam((s * 5.2, ZN - .4, 6.2), (s * 3.8, ZN - .2, 4.9), .1, .1, D, 0); m.beam((s * 5.2, ZN - 2.4, 6.2), (s * 3.8, ZN - .3, 4.9), .1, .1, D, 0); m.box((s * 4.15, ZN + .02 - .5, 6.95), (.45, .5, 1.25), 'PaintWhite', .01 if lod == 0 else 0)
    rail(m, (-4.15, ZS - 2.2, WY), (4.15, ZS - 2.2, WY), lod=lod); rail(m, (-4.15, ZN + 2.15, WY), (4.15, ZN + 2.15, WY), lod=lod); rail(m, (-1.4, ZS + 1.15, WY), (1.4, ZS + 1.15, WY), lod=lod); rail(m, (-1.4, ZN - 1.25, WY), (1.4, ZN - 1.25, WY), lod=lod)
    # trolley, winch, ropes, cab
    ty = -2.6
    for s in (-1, 1): m.box((s * 1.9, ty, 10.22), (.34, 3.3, .30), D, b); m.box((0, ty + s * 1.35, 10.32), (4.4, .3, .34), D, b); [m.cyl((s * 1.84, ty + e * 1.2, 10.12), (s * 1.96, ty + e * 1.2, 10.12), .16, 'SteelBare', 14) for e in (-1, 1)]
    m.cyl((-1.1, ty, 10.75), (.9, ty, 10.75), .34, 'SteelBare', 22 if lod == 0 else 8); m.cyl((-1.18, ty, 10.75), (-1.1, ty, 10.75), .46, D, 22); m.cyl((.9, ty, 10.75), (.98, ty, 10.75), .46, D, 22); m.box((1.45, ty, 10.72), (.8, .7, .6), Y, .03 if lod == 0 else 0); m.box((-1.5, ty + .2, 10.75), (.5, 1.2, .7), 'PaintWhite', .02 if lod == 0 else 0); deck(m, -2.2, ty - 1.6, 2.2, ty + 1.6, 10.493, 'ChequerPlate')
    if lod == 0:
        for i in range(24): x = -1.05 + i * .081; m.tube([(x, ty + .345 * math.cos(a * math.pi / 7), 10.75 + .345 * math.sin(a * math.pi / 7)) for a in range(14)], .013, 'SteelBare', 4, closed=True)
    E = Matrix.Translation((.3, ty, 7.29)) @ Matrix.Rotation(math.radians(-4), 4, 'Z') @ Matrix.Rotation(math.radians(-1.2), 4, 'X') @ Matrix.Rotation(math.radians(-.8), 4, 'Y'); g = Mesh()
    for s in (-1, 1): g.beam((-2.9, s * .55, .22), (2.9, s * .55, .22), .18, .26, Y, .01, kind='box'); g.box((s * 2.92, 0, .16), (.24, 2.4, .24), Y, .01); g.box((s * .9, 0, .30), (.22, 1.2, .26), Y, .01); [g.box((s * 2.95, e * 1.12, .02), (.20, .18, .16), 'SteelBare', .008) for e in (-1, 1)]; g.box((s * 3.05, 0, .17), (.02, 2.2, .18), 'Hazard', 0); [g.cyl((s * 1.2 - .06, e * .5, .55), (s * 1.2 + .06, e * .5, .55), .20, 'SteelBare', 14) for e in (-1, 1)]
    g.box((0, 0, .52), (1.1, .7, .42), D, .02); m.add(g, E)
    for sx in (-1.2, 1.2):
        for sy in (-.5, .5):
            p = E @ V((sx, sy, .74)); [m.tube([p + V((o, 0, 0)), V((sx * .72 + o, ty + sy * .6, 10.42))], .011, 'SteelBare', 5) for o in (-.07, .07)]
    cy = -6.4; m.box((.2, cy, 7.72), (1.7, 1.8, .10), D, b); m.box((.2, cy, 9.62), (1.8, 1.9, .10), Y, .02 if lod == 0 else 0); m.box((.2, cy + .86, 8.7), (1.62, .06, 1.8), Y, 0); m.box((.2, cy - .86, 8.05), (1.62, .06, .5), Y, 0); 
    for s in (-1, 1): m.box((.2 + s * .8, cy, 8.1), (.06, 1.7, .6), Y, 0); [m.box((.2 + s * .8, cy + e * .84, 8.7), (.08, .08, 1.8), D, .005 if lod == 0 else 0) for e in (-1, 1)]; m.quad([V((.2 + s * .8, cy - .8, 8.4)), V((.2 + s * .8, cy + .8, 8.4)), V((.2 + s * .8, cy + .8, 9.55)), V((.2 + s * .8, cy - .8, 9.55))][::s], [(0, 0), (1, 0), (1, 1), (0, 1)][::s], 'Glass')
    m.quad([V((-.6, cy - .86, 8.3)), V((1.0, cy - .86, 8.3)), V((1.0, cy - .86, 9.55)), V((-.6, cy - .86, 9.55))], [(0, 0), (1, 0), (1, 1), (0, 1)], 'Glass'); m.box((.2, cy + .3, 8.15), (.55, .55, .75), 'Rubber', .05 if lod == 0 else 0); [m.beam((.2 + s * .6, cy, 9.66), (.2 + s * .6, cy, 10.2), .1, .1, D, 0) for s in (-1, 1)]
    # festoon cable along the west girder, lamps under both
    pts = []; n = 14
    for i in range(n):
        ya, yb = ZN - .8 - i * .52, ZN - .8 - (i + 1) * .52
        for k in range(8): t = k / 8; pts.append((-1.38, ya + (yb - ya) * t, 8.75 - .95 * math.sin(math.pi * t)))
        if lod == 0: m.box((-1.42, ya, 8.82), (.07, .06, .12), 'SteelBare', 0)
    m.tube(pts, .022, 'Rubber', 6 if lod == 0 else 4); m.beam((-1.44, y0 + .5, 8.9), (-1.44, y1 - .5, 8.9), .06, .08, 'Galvanised', 0, kind='box')
    for s in (-1, 1):
        for y in (-13.4, -7.8, -1.2, 3.2): m.box((s * 1.9, y, 7.98), (.10, .10, .22), D, 0); m.box((s * 1.9, y, 7.82), (.46, .34, .15), D, .02 if lod == 0 else 0); m.quad([V((s * 1.9 - .19, y - .13, 7.742)), V((s * 1.9 - .19, y + .13, 7.742)), V((s * 1.9 + .19, y + .13, 7.742)), V((s * 1.9 + .19, y - .13, 7.742))], [(0, 0), (0, 1), (1, 1), (1, 0)], 'LampSodium')
    for s in (-1, 1): m.box((s * 1.9 + s * .37, -5.7, 9.0), (.012, 3.2, .8), 'SignCrane', 0)
    return m

def mast(lod):
    """14 m lattice-free light mast with four floodlights."""
    m = Mesh(); b = .01 if lod == 0 else 0; m.box((0, 0, .3), (1.0, 1.0, .6), 'ConcreteCast', .04 if lod == 0 else 0); m.box((0, 0, .62), (.5, .5, .03), 'Galvanised', 0); m.cyl((0, 0, .6), (0, 0, 14), .17, 'Galvanised', 14 if lod == 0 else 6, .09); m.box((.2, 0, 1.6), (.16, .26, .5), 'PaintBlueGrey', b); m.box((0, 0, 13.9), (2.6, .10, .12), 'Galvanised', b); m.box((0, 0, 13.4), (.5, .5, .06), 'Galvanised', b)
    if lod == 0: [m.cyl((.18 * sx, .18 * sy, .6), (.18 * sx, .18 * sy, .72), .02, 'Galvanised', 6) for sx in (-1, 1) for sy in (-1, 1)]
    for x in (-1.1, -.4, .4, 1.1):
        g = Mesh(); g.box((0, 0, 0), (.46, .16, .40), 'PaintBlueGrey', .03 if lod == 0 else 0); g.quad([V((-.2, -.082, -.17)), V((.2, -.082, -.17)), V((.2, -.082, .17)), V((-.2, -.082, .17))], [(0, 0), (1, 0), (1, 1), (0, 1)], 'LampSodium'); m.add(g, Matrix.Translation((x, -.16, 13.78)) @ Matrix.Rotation(math.radians(52), 4, 'X'))
    return m

def bollard(lod):
    m = Mesh(); n = 24 if lod == 0 else 10; prof = [(.36, 0), (.36, .05), (.24, .10), (.20, .22), (.20, .40), (.24, .47), (.33, .52), (.34, .58), (.26, .66), (.10, .70)]
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        for i in range(n):
            a, c = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; sx = lambda r, t: V((r * math.cos(t) * (1.35 if r > .3 and z1 > .4 else 1), r * math.sin(t), 0)); m.quad([sx(r0, a) + V((0, 0, z0)), sx(r0, c) + V((0, 0, z0)), sx(r1, c) + V((0, 0, z1)), sx(r1, a) + V((0, 0, z1))], [(a * .3, z0), (c * .3, z0), (c * .3, z1), (a * .3, z1)], 'PaintYellowWorn', True, .35)
    m.quad([V((.135 * math.cos(2 * math.pi * i / n), .10 * math.sin(2 * math.pi * i / n), .70)) for i in range(n)], [(.1 * math.cos(2 * math.pi * i / n), .1 * math.sin(2 * math.pi * i / n)) for i in range(n)], 'PaintYellowWorn', True, .2); m.box((0, 0, .012), (.95, .95, .024), 'SteelBare', .004); [m.cyl((sx * .38, sy * .38, .02), (sx * .38, sy * .38, .07), .03, 'SteelBare', 6) for sx in (-1, 1) for sy in (-1, 1)]; return m

def reel(lod):
    """Wooden cable drum lying on its rims, 1.9 m, cable still on it."""
    m = Mesh(); r, w = .95, 1.1; n = 28 if lod == 0 else 20; C = V((0, 0, r))
    for s in (-1, 1):
        y = s * (w / 2 - .04); ring = [C + V((r * math.cos(2 * math.pi * i / n), 0, r * math.sin(2 * math.pi * i / n))) for i in range(n)]
        for e in (-1, 1): q = [p + V((0, y + e * .04, 0)) for p in ring]; q = q[::-1] if e > 0 else q; m.quad(q, [(p.x, p.z) for p in q], 'PlanksGrey')
        for i in range(n): a, b = ring[i], ring[(i + 1) % n]; q = [a + V((0, y - .04, 0)), a + V((0, y + .04, 0)), b + V((0, y + .04, 0)), b + V((0, y - .04, 0))]; m.quad(q[::-1], [(i * .21, 0), (i * .21, .08), (i * .21 + .21, .08), (i * .21 + .21, 0)][::-1], 'PlanksGrey', True, .1)
        if lod == 0: m.tube([C + V((.89 * r * math.cos(2 * math.pi * i / 28), y + s * .042, .89 * r * math.sin(2 * math.pi * i / 28))) for i in range(28)], .012, 'SteelBare', 4, closed=True); m.cyl(C + V((0, y, 0)), C + V((0, y + s * .06, 0)), .13, 'SteelBare', 16); [m.cyl(C + V((.45 * math.cos(a), y, .45 * math.sin(a))), C + V((.45 * math.cos(a), y + s * .055, .45 * math.sin(a))), .025, 'SteelBare', 6) for a in (0.4, 1.97, 3.54, 5.1)]
    k = 11 if lod == 0 else 1
    if lod == 0:
        for i in range(k): y = -w / 2 + .12 + i * (w - .24) / (k - 1); m.tube([C + V((.66 * math.cos(2 * math.pi * j / 26), y, .66 * math.sin(2 * math.pi * j / 26))) for j in range(26)], .046, 'Rubber', 6, closed=True)
    m.cyl(C + V((0, -w / 2 + .08, 0)), C + V((0, w / 2 - .08, 0)), .66, 'Rubber', n); return m

def testweight(lod):
    m = Mesh(); m.box((0, 0, .55), (2.4, 1.2, 1.1), 'ConcreteCast', .05 if lod == 0 else .03); [m.box((s * 1.19, 0, .55), (.04, 1.0, .9), 'PaintYellowWorn', .004) for s in (-1, 1)]
    for s in (-1, 1): m.tube([(s * .7, -.12, 1.08), (s * .7, -.12, 1.17), (s * .7, -.06, 1.23), (s * .7, .06, 1.23), (s * .7, .12, 1.17), (s * .7, .12, 1.08)], .022, 'SteelBare', 8); [m.box((s * .75, e * .605, .06), (.34, .02, .12), 'Rubber', 0) for e in (-1, 1)]
    return m

def steps(lod):
    """Mobile steps up to a container roof (2.59 m). Climbs along +y, foot at y = 0."""
    m = Mesh(); w, rise, run = 1.62, 2.591, 3.6; n = 13; sh, sd = rise / n, run / n
    for s in (-1, 1):
        x = s * (w / 2 + .03); m.beam((x, -.05, .08), (x, run, rise - .06), .05, .20, 'PaintYellow', .003, kind='C' if lod == 0 else 'box', t=.008); rail(m, (x, .1, .1), (x, run, rise), 'PaintYellowWorn', False, lod, 1.3); rail(m, (x, run, rise), (x, run + 1.2, rise), 'PaintYellowWorn', True, lod) if s > 0 else None
        m.box((x, run + .1, rise / 2 - .05), (.07, .07, rise - .1), 'PaintYellow', .004); m.box((x, run + 1.1, rise / 2 - .05), (.07, .07, rise - .1), 'PaintYellow', .004); m.beam((x, run + .1, .4), (x, run + 1.1, rise - .3), .05, .05, 'PaintYellow', 0); m.beam((x, .1, .16), (x, run + 1.1, .16), .064, .10, 'PaintYellow', .003); [m.cyl((x - .05, y, .10), (x + .05, y, .10), .10, 'Rubber', 14) for y in (.5, run + .8)]
    for i in range(n): y = (i + .5) * sd; deck(m, -w / 2, y - sd * .55, w / 2, y + sd * .55, sh * (i + 1), 'ChequerPlate'); m.box((0, y - sd * .5, sh * (i + 1) - .012), (w, .03, .03), 'PaintYellowWorn', 0)  # 3 mm above the tread, in one plane they flicker
    deck(m, -w / 2, run + sd * .05, w / 2, run + 1.2, rise, 'ChequerPlate'); m.box((0, run + .6, rise - .05), (w, 1.2, .08), 'PaintYellow', .003); return m

def truss(lod):
    """Shed roof truss, spans the shed (16 m) along y, eaves 6.2, ridge 8.9. One is placed per frame; columns and haunch included."""
    m = Mesh(); y0, y1 = 9.34, 24.96; ym = 17.15; ze, zr = 6.05, 8.68; G = 'PaintGreen'
    for s in (-1, 1): m.beam((s * .05, y0, ze), (s * .05, y1, ze), .07, .09, G, 0, kind='L', t=.01)
    for ye in (y0, y1): [m.beam((s * .05, ye, ze + .12), (s * .05, ym, zr), .07, .09, G, 0, kind='L', t=.01) for s in (-1, 1)]
    n = 4
    for e in (-1, 1):
        half = (y1 - y0) / 2; pts = [(ym + e * half * i / n) for i in range(n + 1)]
        for i in range(n): z = lambda y: zr - (abs(y - ym) / half) * (zr - ze - .12); a, b = pts[i], pts[i + 1]; m.beam((0, b, ze), (0, a, z(a)), .05, .05, G, 0, kind='L', t=.008); (m.beam((0, b, ze), (0, b, z(b)), .044, .05, G, 0, kind='L', t=.008) if i < n - 1 else None); lod == 0 and m.box((0, b if i < n - 1 else b - e * .15, ze + .02), (.020, .34, .26), G, 0)
    m.beam((0, ym, ze), (0, ym, zr), .06, .06, G, 0, kind='L', t=.008); lod == 0 and m.box((0, ym, zr - .06), (.020, .5, .3), G, 0)
    for y in (y0 + .11, y1 - .11): m.beam((0, y, 0), (0, y, ze + .1), .20, .24, G, .004, up=(0, 1, 0), kind='I', t=.014); m.box((0, y, .012), (.36, .40, .024), G, 0); lod == 0 and [m.cyl((sx * .13, y + sy * .15, .02), (sx * .13, y + sy * .15, .07), .014, 'SteelBare', 6) for sx in (-1, 1) for sy in (-1, 1)]; m.box((0, y, .55), (.235, .275, 1.1), 'Hazard', .004)
    return m

def rackpart(bays, depth, height, seed):
    """Pallet racking: uprights with bracing, beams every 1.65 m, wire decks, damage protectors. Goods are props added in Unity. Starts at x = 0."""
    def make(lod):
        rnd = random.Random(seed); m = Mesh(); bay = 2.75; ys = [-depth / 2 + .05, depth / 2 - .05] if depth < 1.5 else [-depth / 2 + .05, -.06, .06, depth / 2 - .05]
        for i in range(bays + 1):
            x = i * bay
            for y in ys: m.beam((x, y, 0), (x, y, height), .075, .09, 'PaintRackBlue', .003, up=(0, 1, 0), kind='C' if lod == 0 else 'box', t=.006); m.box((x, y, .006), (.13, .12, .012), 'PaintRackBlue', 0)
            for a, b in zip(ys[::2], ys[1::2]):
                z = .25; f = 1
                while z + .9 < height: m.beam((x, a if f else b, z), (x, b if f else a, z + .8), .036 if f else .030, .03, 'PaintRackBlue', 0); lod == 0 and m.beam((x, a, z), (x, b, z), .024, .03, 'PaintRackBlue', 0); z += .82; f = 1 - f  # not equally thick, or they flicker where they cross
            for y in (ys[0] - .06, ys[-1] + .06): m.box((x, y, .2), (.16, .03, .4), 'Hazard', .003) if i in (0, bays) else None
        lv = []; z = 1.65
        while z <= height + .001: lv.append(z); z += 1.65 if height > 3.5 else 1.65
        for z in lv:
            for i in range(bays):
                for y in ys:
                    if abs(y) < .1 and depth > 1.5 and lod: continue
                    m.box(((i + .5) * bay, y, z - .065), (bay - .09, .045, .12), 'PaintOrangeRack', .004 if lod == 0 else 0); lod == 0 and [m.box((i * bay + (.06 if e < 0 else bay - .06), y, z - .07), (.012, .06, .2), 'PaintOrangeRack', 0) for e in (-1, 1)]
                m.box(((i + .5) * bay, 0, z + .008), (bay - .12, depth - .1, .022), 'PlanksGrey', 0) 
        return m
    return make

def shiphull(lod):
    """Coaster moored along the eastern quay: bow at x = 3, side at y = -27.7, deck 3.3 above the quay."""
    m = Mesh(); cy, B, X0, L = -34.6, 6.9, 3.0, 82.0; ns = 40 if lod == 0 else 16; zs = [-4.4, -2.9, -1.55, -1.5, -.4, .9, 2.2, 3.3, 4.6, 5.9]
    def fc(x): d = x - X0; return 5.9 if d < 13 else (5.9 + (3.9 - 5.9) * min(1, (d - 13) / 1.6))  # bulwark top
    def half(x, z):
        t = (z + 4.4) / 10.3; stem = X0 + 5.4 * (1 - t) ** 1.25; ent = 20 - 8.5 * t; d = max(0, (x - stem) / ent); f = 1 if d >= 1 else (1 - (1 - d) ** 2.1) ** (.62 + .28 * (1 - t)); aft = X0 + L - x; g = 1 if aft > 9 else max(.55 + .45 * t, 1 - ((9 - aft) / 9) ** 2 * .55); return B * f * g
    xs = [X0 + 26 * (i / (ns * .7)) ** 1.35 for i in range(int(ns * .7))]; xs += [X0 + 26 + (L - 26) * i / (ns - len(xs) - 1) for i in range(ns - len(xs))]
    for side in (-1, 1):
        for a, b in zip(xs, xs[1:]):
            for z0, z1 in zip(zs, zs[1:]):
                za0, za1, zb0, zb1 = min(z0, fc(a)), min(z1, fc(a)), min(z0, fc(b)), min(z1, fc(b))
                if za1 - za0 < .01 and zb1 - zb0 < .01: continue
                P = lambda x, z: V((max(x, X0 + 5.4 * (1 - (z + 4.4) / 10.3) ** 1.25), cy + side * half(x, z), z)); q = [P(a, za0), P(b, zb0), P(b, zb1), P(a, za1)]; t = [(p.x, p.z) for p in q]
                if side > 0: q, t = q[::-1], t[::-1]
                if (q[0] - q[2]).length < .01: continue
                m.quad(q, t, 'HullRed' if z1 <= -1.5 else 'PaintWhite' if z1 <= -1.4 and False else 'HullBlack', True, .8)
    # inside of bulwark, deck, capping rail
    for side in (-1, 1):
        for a, b in zip(xs[1:], xs[2:]):
            da, db = (4.75 if a - X0 < 13.6 else 2.85), (4.75 if b - X0 < 13.6 else 2.85); P = lambda x, z, o: V((x, cy + side * max(0, half(x, z) - o), z)); q = [P(a, da, .05), P(a, fc(a), .05), P(b, fc(b), .05), P(b, db, .05)]; q = q if side > 0 else q[::-1]; m.quad(q, [(p.x, p.z) for p in q], 'PaintGreen', True); c0, c1 = P(a, fc(a), .03), P(b, fc(b), .03); m.beam(c0, c1, .16, .05, 'PaintGreen', 0)
    for a, b in zip(xs[1:], xs[2:]):
        d = 4.75 if (a + b) / 2 - X0 < 13.6 else 2.85; ha, hb = half(a, d) - .05, half(b, d) - .05; q = [V((a, cy - ha, d)), V((b, cy - hb, d)), V((b, cy + hb, d)), V((a, cy + ha, d))]; m.quad(q, [(p.x, p.y) for p in q], 'PaintGreen')
    m.box((X0 + 13.6, cy, 3.8), (.1, 12.6, 1.9), 'PaintWhite', 0)
    # forecastle: windlasses, bitts, mast, breakwater; anchor in its pocket
    for s in (-1, 1): m.cyl((9.6, cy + s * 1.25, 5.5), (9.6, cy + s * 2.9, 5.5), .42, 'PaintGreen', 16); m.cyl((9.6, cy + s * 1.2, 5.5), (9.6, cy + s * 1.35, 5.5), .62, 'PaintGreen', 16); m.box((9.6, cy + s * 2, 5.0), (1.4, 2.0, .5), 'PaintGreen', .02); [m.cyl((12.6 + e, cy + s * 4.6, 4.75), (12.6 + e, cy + s * 4.6, 5.5), .16, 'HullBlack', 12) for e in (-.4, .4)]; [m.cyl((6.6 + e, cy + s * 1.9, 4.75), (6.6 + e, cy + s * 1.9, 5.5), .14, 'HullBlack', 12) for e in (-.35, .35)]
    m.cyl((14.6, cy, 4.7), (14.6, cy, 13.5), .16, 'PaintWhite', 10, .08); m.beam((14.6, cy - 1.4, 11.5), (14.6, cy + 1.4, 11.5), .08, .08, 'PaintWhite', 0)
    ay = cy + half(8.6, 3.2) + .02; m.box((8.7, ay, 3.1), (.95, .10, 1.0), 'HullBlack', .02); m.box((8.7, ay + .09, 2.75), (.16, .14, 1.3), 'SteelBare', .02); [m.beam((8.7, ay + .10, 2.18), (8.7 + s * .62, ay + .16, 2.62), .12, .16, 'SteelBare', .02) for s in (-1, 1)]
    # hatch coaming with covers, side rails
    for i in range(3): x = 30 + i * 13.2 - 5; m.box((x, cy, 3.45), (12.4, 10.6, 1.2), 'PaintGreen', .03); m.box((x, cy, 4.12), (12.6, 10.9, .22), 'PaintRed', .03)
    for x0, x1 in ((17.2, 62),): rail(m, (x0, cy + B - .1, 3.85), (x1, cy + B - .1, 3.85), 'PaintWhite', False, max(1, lod), 2.0)
    # accommodation and funnel
    for (x, z, w, d, h) in ((74, 4.2, 14, 13.0, 2.7), (75, 6.9, 12, 12.4, 2.7), (75, 9.6, 11, 11.6, 2.7), (75, 12.3, 10, 11.6, 2.7), (74.4, 15.0, 8, 13.4, 2.9)):
        m.box((x, cy, z + h / 2), (w, d, h - .12), 'PaintWhite', .02); m.box((x, cy, z + h - .05), (w + .9, d + .9, .1), 'PaintGreen', 0); k = int(d / 1.7)
        for i in range(k): m.box((x - w / 2 - .01, cy - d / 2 + .9 + i * (d - 1.8) / max(1, k - 1), z + 1.65), (.03, .55 if h < 2.8 else 1.35, .7 if h < 2.8 else 1.1), 'WindowDark', 0)
        for i in range(int(w / 2)): m.box((x - w / 2 + 1 + i * 2, cy + d / 2 + .01, z + 1.65), (.55, .03, .7), 'WindowDark', 0)
        rail(m, (x - w / 2 - .4, cy + d / 2 + .4, z + h), (x + w / 2 + .4, cy + d / 2 + .4, z + h), 'PaintWhite', False, 1, 2.2); rail(m, (x - w / 2 - .4, cy - d / 2 - .4, z + h), (x - w / 2 - .4, cy + d / 2 + .4, z + h), 'PaintWhite', False, 1, 2.2)
    m.box((79.5, cy, 17.5), (2.6, 3.4, 6), 'PaintRed', .1); m.box((79.5, cy, 20.0), (2.66, 3.46, .9), 'HullBlack', .05); m.cyl((74, cy, 17.9), (74, cy, 24), .14, 'PaintWhite', 8, .07); m.beam((74, cy - 1.6, 21), (74, cy + 1.6, 21), .1, .1, 'PaintWhite', 0); m.box((73.8, cy, 22.4), (.25, 2.6, .2), 'PaintWhite', 0)
    return m

def gangway(lod):
    """From the quay (x = 27, y = -25.7) up to the ship's side at x = 18.6, 3.4 m up."""
    m = Mesh(); a, b = V((27.4, -26.75, .32)), V((18.6, -26.75, 3.55)); d = (b - a)
    for s in (-1, 1): o = V((0, s * .42, 0)); m.beam(a + o, b + o, .05, .14, 'Galvanised', .003); rail(m, a + o, b + o, 'Galvanised', False, lod, 1.2)
    n = 24
    for i in range(n): p = a.lerp(b, (i + .5) / n); m.box(p + V((0, 0, .06)), (.30, .80, .03), 'PlanksGrey', .004 if lod == 0 else 0)
    m.box((27.7, -26.6, .14), (.9, 1.1, .12), 'PaintYellowWorn', .01); m.cyl((27.4, -27.2, .28), (27.4, -26.3, .28), .10, 'Rubber', 12); return m

def sts(lod):
    """Ship-to-shore gantry crane for the skyline, 60 m tall with its boom up. Waterside = -y."""
    m = Mesh(); C = 'BackCrane'; g = 15; w = 13; hx = w / 2; T = lambda a, b, r=.05: m.tube([a, b], r, C, 4, caps=False)
    def walk(a, b, side):  # catwalk with its handrail, just lines at this distance
        a, b, o = V(a), V(b), V(side); m.beam(a + o * .5, b + o * .5, .9, .10, C, 0); up = V((0, 0, 1.1)); T(a + o + up, b + o + up, .035); T(a + o + up * .5, b + o + up * .5, .025); n = max(1, int((b - a).length / 2.5)); [T(a.lerp(b, i / n) + o, a.lerp(b, i / n) + o + up, .03) for i in range(n + 1)]
    for sx in (-1, 1):
        for y in (0, g):
            m.beam((sx * hx, y, 1.6), (sx * hx, y, 34), 1.2, 1.5, C, 0, up=(0, 1, 0)); m.box((sx * hx, y, 1.35), (6.4, 1.3, 1.1), C, 0); [m.box((sx * hx + e * 1.05, y, .5), (1.6, .8, .9), 'BackDark', 0) for e in (-2.4, -.8, .8, 2.4)]
            for z in (6, 11.8, 17.5, 23, 28.5): m.box((sx * hx, y, z), (1.66, 1.42, .14), C, 0)
        m.beam((sx * hx, 0, 11), (sx * hx, g, 11), 1.0, 1.4, C, 0); m.beam((sx * hx, 0, 12), (sx * hx, g, 22.4), .6, .6, C, 0); m.beam((sx * hx, g, 22.4), (sx * hx, 0, 33), .6, .6, C, 0); m.beam((sx * hx, 0, 22.4), (sx * hx, g, 22.4), .7, .8, C, 0); m.beam((sx * hx, -1, 33.5), (sx * hx, g + 1, 33.5), 1.1, 1.7, C, 0)
        m.beam((sx * hx, 0, 34), (sx * 1.8, 1.5, 55), .9, .9, C, 0); m.beam((sx * hx, g, 34), (sx * 1.8, 2.5, 55), .7, .7, C, 0); [m.beam((sx * (hx - 4.7 * t), 1.5 * t, 34 + 21 * t), (sx * (hx - 4.7 * t), g - (g - 2.5) * t, 34 + 21 * t), .35, .35, C, 0) for t in (.33, .66)]
    for y in (0, g): m.beam((-hx, y, 11), (hx, y, 11), 1.0, 1.4, C, 0); m.beam((-hx, y, 33.5), (hx, y, 33.5), 1.1, 1.7, C, 0)
    [m.beam((-hx + 4.7 * t, 1.5 * t, 34 + 21 * t), (hx - 4.7 * t, 1.5 * t, 34 + 21 * t), .4, .4, C, 0) for t in (.33, .66)]
    for s in (-1, 1):
        m.beam((s * 2.6, -2, 34.6), (s * 2.6, g + 22, 34.6), .8, 1.9, C, 0); m.beam((s * 2.6, -2.5, 35), (s * 2.6, -17, 76), .7, 1.5, C, 0); walk((s * 3.05, -2, 35.6), (s * 3.05, g + 22, 35.6), (s * .9, 0, 0)); walk((s * 3.0, -3.1, 35.6), (s * 3.0, -17.4, 76), (s * .8, 0, 0))
        for k in (.42, .78): T((s * 1.8, 2, 55), (s * 2.6, -2.5 - 14.5 * k, 35 + 41 * k), .13)
        T((s * 1.8, 2, 55), (s * 2.6, g + 20, 35.6), .13); T((s * 1.8, 2, 55), (s * 2.6, g + 9, 35.6), .11); T((s * 1.8, 2, 55), (s * 2.6, -13.8, 67), .13)
    for i in range(15): t = i / 14; m.beam((-2.6, -2.5 - 14.5 * t, 35 + 41 * t), (2.6, -2.5 - 14.5 * t, 35 + 41 * t), .35, .45, C, 0); i < 14 and T((-2.6, -2.5 - 14.5 * t, 35 + 41 * t), (2.6, -2.5 - 14.5 * (t + 1 / 14), 35 + 41 * (t + 1 / 14)), .11)
    for i in range(15): y = -2 + (g + 24) * i / 14; m.beam((-2.6, y, 34.6), (2.6, y, 34.6), .35, .45, C, 0)
    # machinery house, trolley with cab, spreader left hanging, apex platform with its lamp
    m.box((0, g + 9, 38.2), (6.2, 11, 4.4), 'BackPale', 0); m.box((0, g + 9, 40.6), (6.8, 11.6, .3), 'BackDark', 0); [m.box((sx * 3.12, g + 5.4 + i * 1.8, 38.6), (.05, 1.1, 1.0), 'WindowDark', 0) for sx in (-1, 1) for i in range(5)]; m.box((0, 7, 33.2), (3.4, 3.2, .8), C, 0); m.box((1.5, 5.4, 31.6), (2.0, 2.4, 2.4), 'BackPale', 0); m.box((1.5, 4.18, 31.3), (1.7, .06, 1.5), 'WindowDark', 0)
    [T((x, 7 + y, 33), (x, 7 + y, 21), .03) for x in (-1.5, 1.5) for y in (-.6, .6)]; m.box((0, 7, 20.7), (6.1, 1.6, .5), 'BackPale', 0); m.beam((-2.4, 2, 55), (2.4, 2, 55), .8, .9, C, 0); walk((-2.4, 2.6, 55.5), (2.4, 2.6, 55.5), (0, .8, 0)); T((0, 2, 55.5), (0, 2, 59.5), .06)
    # stairs up one leg
    for i in range(9): z = 2 + i * 3.5; d = 1 if i % 2 else -1; m.beam((hx + 1.6, g - d * 1.7, z), (hx + 1.6, g + d * 1.7, z + 3.5), .8, .12, C, 0); T((hx + 2.0, g - d * 1.7, z + 1.1), (hx + 2.0, g + d * 1.7, z + 4.6), .03); m.box((hx + 1.6, g + d * 2.1, z + 3.5), (1.1, .9, .1), C, 0)
    [m.box((sx * 3.4, y, 33.2), (.5, .4, .25), 'LampSodium', 0) for sx in (-1, 1) for y in (-1, g / 2, g + 1, g + 14)]
    return m

def silos(lod):
    """Eight cement silos with their tower, the gallery over them and a covered conveyor down to the quay. Front = -y. Materials are names in silos.RECTS until pack() lays them on the one picture."""
    from silos import RECTS
    m = Mesh(); K = 'Steel'; r = random.Random(5); up = V((0, 0, 1)); T = lambda a, b, r_=.05, c=K: m.tube([a, b], r_, c, 4, caps=False); B = lambda a, b, w=.3, h=.3, c=K: m.beam(a, b, w, h, c, 0)
    def fence(p, h=1.1):  # handrail along points; at this distance a rail is a line
        for a, b in zip(p, p[1:]): a, b = V(a), V(b); T(a + up * h, b + up * h, .045); T(a + up * h * .5, b + up * h * .5, .03); T(a, a + up * h, .04)
    def walk(a, b, side): a, b, o = V(a), V(b), V(side); m.beam(a + o * .5, b + o * .5, o.length, .12, K, 0); n = max(1, int((b - a).length / 2.4)); fence([a.lerp(b, i / n) + o for i in range(n + 1)])
    n = 28
    for i in range(4):
        for k in range(2):
            x, y = i * 9.4, k * 9.4; P = lambda q, R, z: V((x + R * math.cos(q), y + R * math.sin(q), z))
            for j in range(n):
                a, b = math.pi + 2 * math.pi * j / n, math.pi + 2 * math.pi * (j + 1) / n; front = k == 0 and j < n // 2; w = 4.5 * 2 * math.pi / n; u = (j % (n // 2)) * w; H = 26.5 if front else 19.3
                m.quad([P(a, 4.5, 0), P(b, 4.5, 0), P(b, 4.5, 26.5), P(a, 4.5, 26.5)], [(u, 0), (u + w, 0), (u + w, H), (u, H)], f'S{i}' if front else 'Plain', True)
                for z0, z1, R0, R1 in ((26.5, 26.5, 4.5, 4.75), (26.5, 27.05, 4.75, 4.75), (27.05, 27.05, 4.75, 4.45)): m.quad([P(a, R0, z0), P(b, R0, z0), P(b, R1, z1), P(a, R1, z1)], [(u, 0), (u + w, 0), (u + w, .5), (u, .5)], 'Cone', True)
                m.quad([P(a, 4.45, 27.05), P(b, 4.45, 27.05), P(b, .9, 29.4), P(a, .9, 29.4)], [(u, 0), (u + w, 0), (u + w * .5, 4.3), (u + w * .5, 4.3)], 'Cone', True)
            if k == 0 or i == 3: fence([P(math.pi + 2 * math.pi * j / 18, 4.6, 27.05) for j in range(19)])
            for q in (4.1, 5.4): c = P(q, 3.1, 27.7); m.box(c, (.9, .9, 1.2), K, 0); T(c, c + up * 1.6, .16)
    # ladders in cages between the front silos, dust pipes down the wall
    for x in (4.7, 23.5): [T((x + s * .28, -2.0, 3), (x + s * .28, -2.0, 28), .05) for s in (-1, 1)]; [m.beam((x, -2.35, 4 + z * 1.6), (x, -2.35, 4.12 + z * 1.6), .85, .7, K, 0, up=(0, 1, 0)) for z in range(15)]
    for x, d in ((14.1, .32), (15.0, .22)): m.tube([(x, -2.3, 6), (x, -2.3, 27.6), (x - .6, 0, 29.6)], d, 'Cone', 8); [m.box((x, -2.0, z), (.9, .5, .16), K, 0) for z in (9, 15, 21, 26)]
    # tower: walls with windows, lid, lift house, hoist, stairs up the side, bucket lift, mast
    X, Y, w, d, H = -9, 4.7, 8, 9, 38; C = [V((X + a * w / 2, Y + b * d / 2, 0)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i, (l, tag) in enumerate(((w, 'Front'), (d, 'Side'), (w, 'Front'), (d, 'Side'))): a, b = C[i], C[(i + 1) % 4]; m.quad([a, b, b + up * H, a + up * H], [(0, 0), (l, 0), (l, H), (0, H)], tag)
    m.box((X, Y, H + .35), (w + .7, d + .7, .7), 'Cone', 0); m.box((X - .8, Y + 1, H + 2.4), (4.6, 5, 3.6), 'Clad', 0); m.box((X - .8, Y + 1, H + 4.3), (5.1, 5.5, .24), K, 0); fence([V((X + a * 4.1, Y + b * 4.6, H + .7)) for a, b in ((-1, 1), (-1, -1), (0, -1), (1, -1), (1, 1))]); B((X + 2, Y - 2, H - .8), (X + 2, Y - 7.6, H - .8), .3, .5, 'Yellow'); T((X + 2, Y - 7.2, H - 1), (X + 2, Y - 7.2, H - 9), .05); m.box((X + 2, Y - 7.2, H - 9.4), (.4, .4, .8), 'Yellow', 0)
    T((X - 2, Y + 2, H + 4), (X - 2, Y + 2, H + 12), .07); [T((X - 2.8, Y + 2, H + z), (X - 1.2, Y + 2, H + z), .04) for z in (8.5, 9.6, 10.7)]; m.cyl((X + 1.4, Y + 3, H + 4), (X + 1.4, Y + 3, H + 5.6), .75, 'Cone', 10); m.box((X - 2, Y + 2, H + 12), (.3, .3, .4), 'Dark', 0)
    for i in range(9): z = 1.8 + i * 4.0; s = 1 if i % 2 else -1; m.beam((X - w / 2 - .7, Y - s * 2.4, z), (X - w / 2 - .7, Y + s * 2.4, z + 4), .9, .14, K, 0); T((X - w / 2 - 1.15, Y - s * 2.4, z + 1.1), (X - w / 2 - 1.15, Y + s * 2.4, z + 5.1), .045); m.box((X - w / 2 - .7, Y + s * 3.1, z + 4), (1.3, 1.5, .12), K, 0); fence([V((X - w / 2 - 1.3, Y + s * (3.1 + e), z + 4)) for e in (-.7, .7)]); T((X - w / 2 - 1.3, Y + s * 3.8, z), (X - w / 2 - 1.3, Y + s * 3.8, z + 4), .06)
    for y in (2.6, 3.9): m.box((X + w / 2 + .6, y, 18.5), (.75, .6, 34), 'Clad', 0)
    m.box((X + w / 2 + .6, 3.2, 36.4), (1.3, 2.6, 2.2), 'Clad', 0); m.tube([(X + w / 2 + .7, 3.2, 35.6), (X + w / 2 + 2.6, 3.4, 33.8)], .4, 'Cone', 8); m.box((X - 1, Y - d / 2 - .7, 1.6), (5, 1.4, 3.2), 'Dark', 0)
    # gallery over the silos: clad, pitched roof, vents, legs, a walk along the front
    def hall(a, b, w, h, rise=.55):
        a, b = V(a), V(b); x = (b - a).normalized(); L = (b - a).length; y = V((0, 0, 1)).cross(x).normalized(); z = x.cross(y); Q = lambda t, s, q: a + x * t + y * s + z * q; k = max(1, round(L / 18))
        for i in range(k):
            t, e = L * i / k, L * (i + 1) / k
            for s in (-1, 1): q = [Q(t, s * w / 2, 0), Q(e, s * w / 2, 0), Q(e, s * w / 2, h), Q(t, s * w / 2, h)]; u = [(0, 0), (e - t, 0), (e - t, 4.4), (0, 4.4)]; m.quad(q if s < 0 else q[::-1], u if s < 0 else u[::-1], 'Clad'); q = [Q(t, s * (w / 2 + .15), h - .06), Q(e, s * (w / 2 + .15), h - .06), Q(e, 0, h + rise), Q(t, 0, h + rise)]; u = [(0, 0), (e - t, 0), (e - t, 1.8), (0, 1.8)]; m.quad(q if s < 0 else q[::-1], u if s < 0 else u[::-1], K)
            m.quad([Q(t, w / 2, 0), Q(e, w / 2, 0), Q(e, -w / 2, 0), Q(t, -w / 2, 0)], [(0, 0), (2, 0), (2, 2), (0, 2)], 'Dark')
        for t, s in ((0, 1), (L, -1)): q = [Q(t, s * w / 2, 0), Q(t, -s * w / 2, 0), Q(t, -s * w / 2, h), Q(t, 0, h + rise), Q(t, s * w / 2, h)]; m.quad(q, [(0, 0), (w, 0), (w, 1.2), (w / 2, 1.2), (0, 1.2)], K)
    hall((-5, 4.7, 30.2), (33.4, 4.7, 30.2), 3.8, 3.3, .7); [m.box((x, 4.7, 34.6), (1.5, 1.2, 1.1), K, 0) for x in (2, 10, 18, 26)]; walk((-4.8, 2.75, 30.3), (33, 2.75, 30.3), (0, -.9, 0))
    for i in range(8): x = -.6 + i * 4.4; [B((x, y, 27.6), (x, y, 30.2), .3, .3) for y in (3, 6.4)]
    # conveyor: covered bridge on a lattice girder, trestles, transfer house at its foot
    a, b = V((33.4, 4.7, 29.4)), V((74, 4.7, 5.2)); hall(a, b, 2.5, 2.5, .45); D = b - a; L = 12; low = V((0, 0, -1.7))
    for s in (-1, 1):
        o = V((0, s * 1.15, 0)); m.beam(a + o + low, b + o + low, .24, .24, K, 0)
        for i in range(L): p, q = a + D * (i / L) + o, a + D * ((i + 1) / L) + o; T(p, p + low, .08); T(p + low if i % 2 else p, q if i % 2 else q + low, .09)
    walk(a + V((0, -1.3, .1)), b + V((0, -1.3, .1)), (0, -.8, 0))
    for f in (.27, .52, .77):
        p = a + D * f + low; [B((p.x, 4.7 + s * 2.6, 0), (p.x, 4.7 + s * 1.15, p.z), .42, .42) for s in (-1, 1)]; k = max(1, int(p.z / 5))
        for i in range(k): z0, z1 = p.z * i / k, p.z * (i + 1) / k; e = lambda z: 2.6 - 1.45 * z / p.z; T((p.x, 4.7 - e(z0), z0), (p.x, 4.7 + e(z1), z1), .09); T((p.x, 4.7 + e(z0), z0), (p.x, 4.7 - e(z1), z1), .09); T((p.x, 4.7 - e(z1), z1), (p.x, 4.7 + e(z1), z1), .09)
    hall((72, 4.7, 0), (79.5, 4.7, 0), 7, 10.5, 1.2); m.box((71.94, 4.7, 1.6), (.1, 2.6, 3.2), 'Dark', 0); m.box((35.6, 4.7, 30), (4.6, 5.4, 6.6), 'Clad', 0); m.box((35.6, 4.7, 33.5), (5.2, 6, .3), K, 0)
    pack(m, RECTS, 'Terminal'); return m

def pack(m, rects, mat):
    """Lays faces with metre UVs onto their rectangles of one picture: painted walls (S0.., Front, Side) stay in place, everything else gets a random spot, shrunk if it is too long."""
    r = random.Random(3); k = 0; i = m.mat(mat); keep = lambda n: n[0] == 'S' and n[1:].isdigit() or n in ('Front', 'Side', 'Plain')
    for f, tag in zip(m.f, [m.mats[t] for t in m.m]):
        n = len(f); uv = m.uv[k:k + n]; x, y, w, h, p = rects[tag]; w, h = w - 6, h - 6; u0, v0 = min(u for u, _ in uv), min(v for _, v in uv); du, dv = max(u for u, _ in uv) - u0, max(v for _, v in uv) - v0
        if keep(tag): su = sv = p; ox = oy = 0; u0 = v0 = 0; su, sv = min(p, w / max(du, 1e-6)), min(p, h / max(dv, 1e-6))
        else: su, sv = min(p, w / max(du, 1e-6)), min(p, h / max(dv, 1e-6)); ox, oy = r.random() * (w - du * su) if tag != 'Clad' else 0, r.random() * (h - dv * sv) if tag != 'Clad' else 0
        m.uv[k:k + n] = [((x + 3 + ox + (u - u0) * su) / 2048, 1 - (y + h + 3 - oy - (v - v0) * sv) / 2048) for u, v in uv]; k += n
    m.m = [i] * len(m.m); m.mats[:] = [mat] * len(m.mats)

def chassis(lod):
    """Skeletal semi-trailer for one 20 ft box, parked on its landing legs. Container floor sits at z = 1.20. Long axis x, front at -x."""
    m = Mesh(); P = 'PaintRed'; D = 'SteelBare'; b = .006 if lod == 0 else 0; sd = 18 if lod == 0 else 10
    for s in (-1, 1): m.beam((-3.9, s * .46, .98), (3.45, s * .46, .98), .16, .34, P, b, kind='I' if lod == 0 else 'box', t=.016); m.beam((-3.0, s * 1.16, .74), (.6, s * 1.16, .74), .05, .10, P, 0); m.beam((-3.0, s * 1.16, .50), (.6, s * 1.16, .50), .05, .10, P, 0); [m.beam((x, s * 1.16, .46), (x, s * .5, .92), .05, .06, P, 0) for x in (-2.9, -1.2, .5)]
    for x in (-2.94, 2.94): m.box((x, 0, 1.08), (.24, 2.42, .20), P, b); [m.box((x, s * 1.13, 1.19), (.20, .18, .05), D, 0) for s in (-1, 1)]
    for x in (-1.8, -.7, .4, 1.5): m.box((x, 0, .98), (.10, .80, .16), P, 0)
    m.box((-3.75, 0, 1.0), (.5, 1.3, .24), P, b); m.cyl((-3.55, 0, .74), (-3.55, 0, .88), .05, D, 10)
    for s in (-1, 1): m.box((-2.35, s * .66, .62), (.14, .14, .76), P, b); m.box((-2.35, s * .66, .24), (.10, .10, .42), D, 0); m.box((-2.35, s * .66, .025), (.30, .26, .05), D, b); m.beam((-2.35, s * .66, .55), (-1.7, s * .46, .84), .05, .05, P, 0)
    m.cyl((-2.35, -.66, .72), (-2.35, .66, .72), .025, D, 8)
    for x in (1.35, 2.62):  # two axles with brake drums, springs, mudguards; the wheels are props of their own (wheel.py), DrydockDressing.Trailer hangs them on
        m.cyl((x, -.99, .488), (x, .99, .488), .075, D, 10); [m.cyl((x, s * .60, .488), (x, s * .84, .488), .205, D, sd) for s in (-1, 1)]
        for s in (-1, 1): m.box((x, s * .46, .74), (.9, .08, .12), D, 0); m.box((x, s * 1.0, 1.07), (1.12, .52, .025), 'Rubber', 0)
    m.box((3.42, 0, .62), (.08, 2.3, .16), 'Hazard', b); [m.box((3.47, s * .95, .64), (.03, .34, .11), 'LampTail', 0) for s in (-1, 1)]; m.box((3.47, 0, .64), (.02, .52, .12), 'PaintWhite', 0); return m

MODELS = dict(Chassis=(chassis, 2), Silos=(silos, 1), Crane=(crane, 2), LightMast=(mast, 2), Bollard=(bollard, 2), CableReel=(reel, 2), TestWeight=(testweight, 2), AccessSteps=(steps, 2), Truss=(truss, 2), RackA2=(rackpart(2, 2.2, 5.6, 1), 2), RackA4=(rackpart(4, 2.2, 3.36, 2), 2), RackB4=(rackpart(4, 1.1, 5.6, 3), 2), Ship=(shiphull, 2), Gangway=(gangway, 1), StsCrane=(sts, 1))
for n, (fn, lods) in MODELS.items():
    if ONLY and n not in ONLY: continue
    reset(); objs = []
    for l in range(lods): objs.append(fn(l).object(f'{n}_LOD{l}' if lods > 1 else n))
    export(objs, f'{OUT}/SM_{n}.fbx')
