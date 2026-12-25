"""Blender: the made-for-this-map pieces of HIGHLINE. Coordinates are map metres with y = north and z = up (Unity x, z, y), so the big models drop in at the origin.
   Numbers match Assets/Game/Maps/Highline/Editor/HighlineLayout.cs. Materials are names of materials in Maps/Highline/Materials or Maps/Drydock/Materials.
   Blender -b --factory-startup -P Tools/maps/highline/structures.py -- outdir [Name ...]"""
import os, sys, math, random
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'drydock'))
from lib_mesh import *
A = sys.argv[sys.argv.index('--') + 1:]; OUT, ONLY = A[0], A[1:]
V = Vector; EDGE, DX, DZ, UP, DOWN = 13.0, 8.0, 6.0, 4.0, -4.0; Z = V((0, 0, 1))
def plate(m, x0, y0, x1, y1, z, mat): m.quad([V((x0, y0, z)), V((x1, y0, z)), V((x1, y1, z)), V((x0, y1, z))], [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], mat)
def treads(m, foot, d, width, rise, run, mat='ChequerPlate', frame='Galvanised', lod=0):
    """Open steel flight. foot = middle of the lowest edge, d = unit direction in plan."""
    foot, d = V(foot), V((*d, 0)); y = Z.cross(d); n = round(rise / .2); sh, sd = rise / n, run / n
    for s in (-1, 1): o = y * (s * (width / 2 + .02)); m.beam(foot + o + Z * .02, foot + o + d * run + Z * (rise - .05), .05, .22, frame, .003 if lod == 0 else 0, kind='C' if lod == 0 else 'box', t=.008)
    for i in range(n): c = foot + d * (sd * (i + .5)) + Z * (sh * (i + 1) - .02); m.beam(c - y * width / 2, c + y * width / 2, sd * 1.06, .035, mat, 0); lod == 0 and m.beam(c - d * sd * .5 - y * (width / 2 - .003), c - d * sd * .5 + y * (width / 2 - .003), .03, .045, 'PaintYellowWorn', 0)

# ---------------------------------------------------------------- tower crane
def section(m, z0, h, w, C, lod, r=.09, t=.05, ladder=False):
    """One lattice bay: four legs, a ring, one diagonal per face that turns with every bay."""
    c = [(-w, -w), (w, -w), (w, w), (-w, w)]
    for i in range(4):
        (x, y), (u, v) = c[i], c[(i + 1) % 4]; m.box((x, y, z0 + h / 2), (2 * r, 2 * r, h), C, .006 if lod == 0 else 0); m.beam((x, y, z0), (u, v, z0), 2 * t, 2 * t, C, 0)
        a, b = ((x, y, z0), (u, v, z0 + h)) if (int(round(z0 / h)) + i) % 2 else ((u, v, z0), (x, y, z0 + h)); m.beam(a, b, 1.7 * t, 1.7 * t, C, 0)
        if lod == 0: m.box((x, y, z0), (.30, .30, .06), C, .006); m.box((x * .985, y * .985, z0 + .02), (.36, .36, .30), C, .01) if int(round(z0 / h)) % 2 == 0 else None
def jib(m, a, b, w, h, C, bays, lod, tip=.55):
    """Triangular lattice jib from a to b: two lower chords, one upper."""
    a, b = V(a), V(b); d = (b - a).normalized(); s = Z.cross(d).normalized(); L = (b - a).length
    P = lambda i, k: a + d * (L * i / bays) + (s * (k * w) if k else Z * (h * (1 - (1 - tip) * i / bays))); r = .10 if lod == 0 else .13
    for k in (-1, 0, 1): m.beam(P(0, k), P(bays, k), r * (1.5 if k == 0 else 1.2), r * (1.5 if k == 0 else 1.2), C, 0)
    for i in range(bays + 1): m.beam(P(i, -1), P(i, 1), .07, .07, C, 0)
    for i in range(bays):
        for k in (-1, 1): top = (P(i, 0) + P(i + 1, 0)) / 2; m.beam(P(i, k), top, .065, .065, C, 0); m.beam(P(i + 1, k), top, .065, .065, C, 0)
        if lod == 0: m.beam(P(i, -1), P(i + 1, 1), .05, .05, C, 0)
def cranetop(m, z, yaw, C, lod, jl=46.0, load=True):
    """Slewing ring, cab, A-frame, jib, counter-jib. Everything turned by yaw about the mast."""
    g = Mesh(); b = .02 if lod == 0 else 0; g.box((0, 0, z + .35), (2.5, 2.5, .7), C, b); g.cyl((0, 0, z + .7), (0, 0, z + 1.15), 1.15, 'SteelBare', 24 if lod == 0 else 10); g.box((0, 0, z + 1.6), (2.2, 2.2, .9), C, b)
    if lod == 0:
        for i in range(4): c, s = [(1, 0), (0, 1), (-1, 0), (0, -1)][i]; plate(g, *sorted((c * 1.25 - abs(s) * 2, c * 2.1 + abs(s) * 2))[:1], *sorted((s * 1.25 - abs(c) * 2, s * 2.1 + abs(c) * 2))[:1], max(c * 1.25 - abs(s) * 2, c * 2.1 + abs(s) * 2), max(s * 1.25 - abs(c) * 2, s * 2.1 + abs(c) * 2), z + .70, 'Grating')
        for h in (.55, 1.1): g.tube([(-2.05, -2.05, z + .7 + h), (2.05, -2.05, z + .7 + h), (2.05, 2.05, z + .7 + h), (-2.05, 2.05, z + .7 + h)], .022, 'PaintYellowWorn', 6, closed=True)
        [g.cyl((x, y, z + .7), (x, y, z + 1.8), .022, 'PaintYellowWorn', 6) for x in (-2.05, 0, 2.05) for y in (-2.05, 0, 2.05) if x or y]
    zj = z + 2.1; ap = V((-.6, 0, z + 10.6))
    for s in (-1, 1): g.beam((1.0, s * .9, zj), ap, .22, .22, C, 0); g.beam((-1.6, s * .9, zj), ap, .20, .20, C, 0); g.beam((.45, s * .5, zj + 3.2), (-1.2, s * .5, zj + 3.2), .1, .1, C, 0)
    for h in (2.2, 4.4, 6.4): t = h / 8.5; g.beam((1.0 - 1.6 * t, -.9 * (1 - t), zj + h), (1.0 - 1.6 * t, .9 * (1 - t), zj + h), .1, .1, C, 0)
    jib(g, (1.2, 0, zj), (jl, 0, zj), .75, 1.7, C, 26 if lod == 0 else 18, lod); [g.beam((-1.4, s * .7, zj), (-15.5, s * .7, zj), .22, .34, C, 0) for s in (-1, 1)]; [g.beam((-1.5 - i * 1.75, -.7, zj), (-1.5 - i * 1.75, .7, zj), .12, .16, C, 0) for i in range(9)]; plate(g, -15.4, -.65, -1.4, .65, zj + .18, 'Grating')
    for h in (.55, 1.1): [g.tube([(-1.4, s * 1.0, zj + .1 + h), (-15.5, s * 1.0, zj + .1 + h)], .022, 'PaintYellowWorn', 5 if lod == 0 else 3) for s in (-1, 1)]
    [g.cyl((-1.4 - i * 1.76, s * 1.0, zj + .1), (-1.4 - i * 1.76, s * 1.0, zj + 1.22), .02, 'PaintYellowWorn', 5) for s in (-1, 1) for i in range(9)] if lod == 0 else None
    for i in range(5): g.box((-14.9 + i * .62, 0, zj - .75), (.55, 1.9, 2.9), 'ConcreteCast', .03 if lod == 0 else 0)
    g.box((-9.8, 0, zj + .85), (2.4, 1.1, 1.1), 'PaintBlueGrey', b); g.cyl((-7.4, -.5, zj + .8), (-7.4, .5, zj + .8), .45, 'SteelBare', 18 if lod == 0 else 8)
    top = zj + 1.7
    for x, t in ((13.5, .9), (31.0, .72)): [g.tube([ap + V((0, s * .12, 0)), V((x, s * .12, zj + 1.7 * (1 - .45 * x / jl) + .1))], .035, 'SteelBare', 5) for s in (-1, 1)]
    [g.tube([ap + V((0, s * .15, 0)), V((-13.6, s * .7, zj + .3))], .035, 'SteelBare', 5) for s in (-1, 1)]
    g.box((1.75, -1.95, z + 1.55), (1.9, 1.5, 2.1), 'PaintWhite', .06 if lod == 0 else 0); g.box((2.72, -1.95, z + 1.75), (.05, 1.3, 1.5), 'WindowDark', 0); [g.box((2.0, -1.95 + s * .76, z + 1.85), (1.2, .03, 1.1), 'WindowDark', 0) for s in (-1, 1)]
    g.box((1.75, -1.95, z + 2.68), (2.1, 1.7, .1), 'PaintWhite', 0); g.box((2.2, -1.95, z + 2.45), (.7, 1.0, .04), 'LampWarm', 0)
    for p in (V((jl, 0, zj + 1.25)), ap + V((0, 0, .15)), V((-15.6, 0, zj + .5))): g.cyl(p, p + Z * .28, .12, 'LampRed', 10); g.cyl(p - Z * .1, p, .15, 'SteelBare', 10)
    if load:  # trolley and hook, a bundle of formwork beams in the slings
        x = 17.5; hz = 11.2; g.box((x, 0, zj - .16), (1.7, 1.75, .22), C, b); [g.cyl((x + e * .6, s * .82, zj - .05), (x + e * .6, s * .92, zj - .05), .14, 'SteelBare', 12) for e in (-1, 1) for s in (-1, 1)]
        for e in (-.35, .35):
            for s in (-.2, .2): g.tube([(x + e, s, zj - .25), (x + e * .7, s, hz + .75)], .014, 'SteelBare', 4)
        g.box((x, 0, hz + .55), (.75, .34, .62), 'PaintYellow', .05 if lod == 0 else 0); g.box((x, 0, hz + .55), (.55, .36, .16), 'Hazard', 0); g.tube([(x, 0, hz + .2), (x, 0, hz), (x + .12, 0, hz - .12), (x, 0, hz - .24), (x - .12, 0, hz - .14)], .035, 'SteelBare', 8)
        for i in range(6):
            for k in range(3): g.box((x, -.55 + i * .22, hz - 2.9 + k * .21), (4.9, .08, .20), 'PaintYellowBeam', .004 if lod == 0 else 0)
        [g.tube([(x, 0, hz - .2), (x + e * 1.5, s * .68, hz - 2.35), (x + e * 1.5, s * .68, hz - 3.0), (x + e * 1.5, 0, hz - 3.02)], .012, 'SteelBare', 4) for e in (-1, 1) for s in (-1, 1)]
    m.add(g, Matrix.Rotation(math.radians(yaw), 4, 'Z'))
def crane(lod):
    m = Mesh(); C = 'PaintRed'; h = 2.0
    for i in range(-4, 17): section(m, i * h, h, .85, C, lod)
    m.box((0, 0, 34.0), (1.9, 1.9, .12), C, 0)
    if lod == 0:
        for x in (-.22, .22): m.beam((x, .35, -8), (x, .35, 34), .05, .03, 'Galvanised', 0)
        for i in range(120): m.beam((-.22, .35, -7.8 + i * .35), (.22, .35, -7.8 + i * .35), .022, .022, 'Galvanised', 0)
        for z in (8.1, 16.1, 24.1): plate(m, -.8, -.8, .8, .1, z, 'Grating')
        m.tube([(.6, -.7, -8), (.6, -.7, 34)], .05, 'Rubber', 6)
    for i in range(20): section(m, -8 - 6 * (i + 1), 6, .85, C, 2, .09, .06)
    # ties to both towers: how a crane this tall is held
    for z in (9.4,):
        for s in (-1, 1): m.box((0, s * 1.02, z), (2.4, .22, .34), C, .01); m.box((s * 1.1, 0, z), (.22, 2.2, .34), C, .01); m.beam((s * 1.1, -1.0, z), (s * 18.4, -3.6, z - .4), .18, .18, C, 0); m.beam((s * 1.1, 1.0, z), (s * 18.4, 3.6, z - .4), .18, .18, C, 0); m.beam((s * 1.1, 1.0, z), (s * 18.4, -3.0, z - .4), .13, .13, C, 0); [m.box((s * 18.44, y, z - .4), (.08, .6, .6), C, .01) for y in (-3.4, 3.6)]
    cranetop(m, 34.1, 152, C, lod); return m
def farcrane(lod):
    m = Mesh(); C = 'BackCrane'
    for i in range(14): section(m, i * 4, 4, .9, C, 2, .14, .08)
    cranetop(m, 56, 0, C, 1, 50, False); return m

# ---------------------------------------------------------------- steel that carries the decks
def frame(lod):
    m = Mesh(); Y, G, b = 'PaintBlueGrey', 'Galvanised', .006 if lod == 0 else 0; I = 'I' if lod == 0 else 'box'
    def joists(x0, y0, x1, y1, z, step, along, h=.14, mat=Y, w=.08):
        n = max(1, round((x1 - x0 if along == 'y' else y1 - y0) / step))
        for i in range(n + 1): t = i / n; m.beam(*(((x0 + (x1 - x0) * t, y0, z - h / 2), (x0 + (x1 - x0) * t, y1, z - h / 2)) if along == 'y' else ((x0, y0 + (y1 - y0) * t, z - h / 2), (x1, y0 + (y1 - y0) * t, z - h / 2))), w, h, mat, 0, kind=I, t=.012)
    # mid deck: timber beams on steel on two deep girders that run from tower to tower
    for i in range(21): x = -DX + .1 + i * .79; m.beam((x, -DZ, -.224), (x, 4.22 if 1.1 < abs(x) < 6.3 else DZ, -.224), .08, .20, 'PaintYellowBeam', 0, kind=I, t=.012)  # 4 mm under the girders' top, level they flicker
    for s in (-1, 1): m.beam((s * 1.1, 4.22, -.22), (s * 6.3, 4.22, -.22), .10, .20, Y, 0, kind=I, t=.012); [m.beam((s * x, 4.2, -.22), (s * x, 5.98, -.22), .10, .20, Y, 0, kind=I, t=.012) for x in (1.14, 6.26)]
    for y in (-5.75, -2.05, 1.8, 5.98): m.beam((-DX, y, -.47), (DX, y, -.47), .20, .30, Y, b, kind=I, t=.018)
    for x in (-7.7, -2.4, 2.4, 7.7) if False else (-7.7, 7.7): m.beam((x, -DZ, -.75), (x, DZ, -.75), .22, .30, Y, b, kind=I, t=.018)
    for s in (-1, 1):
        for y in (-5.0, .9):  # girder ends on brackets at the slab edge
            m.beam((s * DX, y, -.47), (s * EDGE, y, -.47), .20, .30, Y, b, kind=I, t=.018); m.box((s * (EDGE - .02), y, -.55), (.06, .5, .7), Y, b); lod == 0 and [m.cyl((s * (EDGE - .05), y + e * .18, -.55 + f * .25), (s * (EDGE - .11), y + e * .18, -.55 + f * .25), .025, 'SteelBare', 6) for e in (-1, 1) for f in (-1, 1)]
            m.beam((s * EDGE, y, -3.2), (s * (DX + .3), y, -.62), .12, .12, Y, 0)
        for y in (1.05, 3.35): m.beam((s * DX, y, -.24), (s * EDGE, y, -.24), .09, .22, 'PaintYellow', b, kind=I, t=.012)   # gangway
        joists(min(s * 10.6, s * 13), -5.2, max(s * 10.6, s * 13), -2.2, -.18, .7, 'x', .16); [m.beam((s * 10.65, y, -.42), (s * 14.4, y, -.42), .12, .16, 'PaintYellow', b, kind=I) for y in (-4.95, -2.45)]; [m.tube([(s * 10.7, y, .02), (s * 12.95, y, 2.6)], .02, 'SteelBare', 6) for y in (-5.12, -2.28)]  # loading platform and its stays
        for y in (-2.55, -.65): m.beam((s * DX, y, DOWN - .20), (s * EDGE, y, DOWN - .20), .08, .20, 'PaintYellow', b, kind=I)
        # hung deck: rods, trusses at both long sides
        for x in (2.5, 7.85):
            for y in (-2.9, 1.7, 5.9): m.cyl((s * x, y, DOWN - .3), (s * x, y, -.4), .028, 'SteelBare', 8); lod == 0 and [m.cyl((s * x, y, z), (s * x, y, z + .09), .055, 'SteelBare', 6) for z in (DOWN - .34, DOWN + .02, -.5)]
        treads(m, (s * 1.2, 5.1, DOWN), (s, 0), 1.36, 4, 5, lod=lod)
    joists(-DX, -3, DX, 6, DOWN - .10, .9, 'x', .10); [m.beam((x, -3, DOWN - .28), (x, 6, DOWN - .28), .10, .18, Y, 0, kind=I) for x in (-7.85, -2.5, 2.5, 7.85)]
    for y in (-2.95, 5.95):  # side trusses of the hung deck
        m.beam((-DX, y, DOWN + 1.05), (DX, y, DOWN + 1.05), .07, .07, Y, 0) if y < 0 else None
        for i in range(8): x = -DX + 2 * i; y < 0 and m.beam((x, y, DOWN + (1.05 if i % 2 else 0)), (x + 2, y, DOWN + (0 if i % 2 else 1.05)), .05, .05, Y, 0)
    # north platform on two long beams
    for x in (-4.5, 4.5): m.beam((x, 5.5, -.42), (x, 13.6, -.42), .16, .30, Y, b, kind=I, t=.016); [m.tube([(x, 13.3, -.3), (x, 12.8 if False else 12.75, UP - .5)], .024, 'SteelBare', 6)]
    joists(-5, 8.7, 5, 13.5, -.12, .8, 'x', .16, 'PaintYellowBeam'); [m.beam((x, 6, -.2), (x, 8.6, -.2), .07, .18, 'PaintYellow', b, kind=I) for x in (-.92, 0, .92)]
    return m

# ---------------------------------------------------------------- the bridge
def bridge(lod):
    m = Mesh(); C = 'PaintYellow'; b = .008 if lod == 0 else 0
    for s in (-1, 1):
        x0, x1 = 1.6, 13.0; n = 6; bay = (x1 - x0) / n; X = lambda i: s * (x0 + bay * i)
        for y in (10.45, 12.75):
            m.beam((X(0), y, UP + 1.06), (X(n), y, UP + 1.06), .12, .12, C, b); m.beam((X(0), y, UP - .30), (X(n), y, UP - .30), .14, .22, C, b)
            for i in range(n + 1): m.beam((X(i), y, UP - .2), (X(i), y, UP + 1.02), .08, .08, C, 0, up=(0, 1, 0)); lod == 0 and m.box((X(i), y + (.06 if y > 11 else -.06), UP - .22), (.34, .014, .30), C, 0)
            for i in range(n): a, c = (i, i + 1) if i % 2 else (i + 1, i); m.beam((X(a), y, UP + 1.0), (X(c), y, UP - .2), .07, .07, C, 0)
            m.tube([(X(0), y, UP + .5), (X(n), y, UP + .5)], .018, 'Galvanised', 6 if lod == 0 else 4)
        for i in range(n + 1): m.beam((X(i), 10.45, UP - .24), (X(i), 12.75, UP - .24), .073, .16, C, 0, kind='I' if lod == 0 else 'box'); i < n and lod == 0 and m.beam((X(i), 10.45, UP - .3), (X(i + 1), 12.75, UP - .3), .05, .05, C, 0)
        plate(m, *sorted((X(0), X(n)))[:1], 10.4, max(X(0), X(n)), 12.8, UP + .004, 'Grating')
        # cable stays to the columns, the bare end with its bolted splice plates waiting for the last piece
        for y in (10.4, 12.8): m.tube([(s * 4.4, y, UP + 1.1), (s * 13.6, y + (.0 if y < 11 else .2), UP + 4.6)], .028, 'SteelBare', 6); m.beam((s * 13.7, y + (.0 if y < 11 else .2), UP), (s * 13.7, y + (.0 if y < 11 else .2), UP + 4.9), .24, .24, C, b, up=(0, 1, 0), kind='I' if lod == 0 else 'box', t=.016)
        m.beam((s * 13.7, 10.4, UP + 4.7), (s * 13.7, 13.0, UP + 4.7), .2, .24, C, b)
        for y in (10.45, 12.75):
            for e in (-1, 1): m.box((s * 1.48, y + e * .09, UP - .30), (.5, .02, .20), 'SteelBare', .003 if lod == 0 else 0); m.box((s * 1.5, y + e * .075, UP + 1.06), (.36, .02, .11), 'SteelBare', 0)
        m.box((s * 1.66, 11.6, UP + .02), (.12, 2.3, .03), 'Hazard', 0)
        for y in (10.5, 12.7): m.box((s * 1.62, y, UP + 1.25), (.09, .09, .22), 'LampRed', .02 if lod == 0 else 0)
    return m

# ---------------------------------------------------------------- tube and board scaffold on the south walk
def scaffold(lod):
    r = random.Random(3); m = Mesh(); T = 'Galvanised'; sd = 8 if lod == 0 else 5; tube = lambda a, b, q=.0242: m.tube([a, b], q, T, sd, caps=lod == 0); SX, WX, FOOT = 3.8, 11.0, 9.0
    def couple(p):
        if lod == 0: m.box(p, (.075, .075, .085), 'SteelBare', .012)
    for x in [s * v for s in (-1, 1) for v in (.95, SX, 6.4, FOOT, WX, 12.8)]:
        mid = abs(x) < 5; wide = abs(x) <= WX
        for y in (-13.55, -11.15) + ((-9.65,) if wide else ()):
            top = 6.3 if mid and y < -13 else UP + 1.15 if mid and abs(x) > 3 else UP - .06 if mid else 1.15 if y < -13 or not wide or abs(x) == WX else -.05
            tube((x, y, -1.5), (x, y, top + (r.uniform(0, .12) if top > 0 else 0))); [couple((x, y, z)) for z in (-.12, -1.1)]
        ye = -9.4 if wide else -11.0; tube((x + .05, -13.8, -.12), (x + .05, ye, -.12)); tube((x + .05, -13.8, -1.1), (x + .05, ye, -1.1)); tube((x, -13.55, -1.1), (x, ye, -.15), .021)
        if mid: tube((x + .05, -13.8, UP - .14), (x + .05, -9.4, UP - .14)); [couple((x, y, UP - .14)) for y in (-13.55, -11.15, -9.65)]
    for y, x0 in ((-13.6, 12.95), (-11.2, 12.95), (-9.7, WX + .15)):
        for z in (-.18, -1.16): tube((-x0, y, z), (x0, y, z))
    [tube((-SX - .2, y, UP - .2), (SX + .2, y, UP - .2)) for y in (-13.6, -11.2, -9.7)]; tube((-SX - .2, -13.6, UP + 1.98), (SX + .2, -13.6, UP + 1.98))
    for s in (-1, 1): tube((s * SX, -13.62, 0), (s * .95, -13.62, UP - .2)); tube((s * 6.4, -13.62, -1.1), (s * SX, -13.62, -.2)); tube((s * FOOT, -13.62, -1.1), (s * 6.4, -13.62, -.2)); treads(m, (s * FOOT, -10.35, 0), (-s, 0), 1.36, UP, FOOT - SX, lod=lod)
    # held by struts from both towers
    for s in (-1, 1): [m.beam((s * 12.9, y, -3.2), (s * 7.6, y, -1.2), .10, .10, 'PaintBlueGrey', 0) for y in (-13.5, -11.2)]
    # boards, each a little off
    def boards(x0, x1, y0, y1, z):
        n = round((y1 - y0) / .235); L = 3.9 if x1 - x0 > 5 else x1 - x0; k = max(1, round((x1 - x0) / L)); w = (y1 - y0) / n
        for i in range(n):
            for j in range(k): lx = (x1 - x0) / k; m.box((x0 + lx * (j + .5) + r.uniform(-.02, .02), y0 + w * (i + .5), z - .019 + r.uniform(-.003, .004)), (lx - .012, w - .008, .038), 'PlanksGrey', .004 if lod == 0 else 0)
    boards(-WX, WX, -13.6, -9.6, .012); [boards(*sorted((s * WX, s * 13)), -13.6, -11.2, .012) for s in (-1, 1)]; boards(-SX, SX, -13.6, -9.6, UP + .012)
    return m

# ---------------------------------------------------------------- climbing formwork on top of a core
def coreform(lod):
    """The form that casts the next lift of the core and climbs up on it: panels above the finished concrete (9.2), a working platform hung round it, brackets, screens. Core 5.5 x 9 m, centred on the origin."""
    r = random.Random(12); m = Mesh(); X, Y, TOP, D = 2.75, 4.5, 9.2, 7.7; b = .006 if lod == 0 else 0; w = 1.35
    for ax in (0, 1):
        for s in (-1, 1):
            half, off = ((Y, X) if ax == 0 else (X, Y)); n = 4 if ax == 0 else 2; pw = 2 * half / n
            P = (lambda u, v, z: (s * (off + v), u, z)) if ax == 0 else (lambda u, v, z: (u, s * (off + v), z)); S = (lambda u, v, z: (v, u, z)) if ax == 0 else (lambda u, v, z: (u, v, z))
            for i in range(n):
                u = -half + pw * (i + .5); m.box(P(u, .02, TOP + .95), S(pw - .03, .03, 2.7), 'Floor', 0)
                for k in range(5 if lod == 0 else 3): m.box(P(u - pw / 2 + .12 + k * (pw - .24) / (4 if lod == 0 else 2), .14, TOP + .95), S(.08, .20, 2.7), 'PaintYellowBeam', 0)
                for z in (TOP - .1, TOP + .85, TOP + 1.8): m.box(P(u, .30, z), S(pw - .06, .10, .14), 'PaintRed', b)
                for q in (-.28, .28): m.beam(P(u + q * pw, .36, TOP + 1.7), P(u + q * pw, w - .1, D + .1), .07, .07, 'PaintRed', 0); m.beam(P(u + q * pw, .05, D - 1.5), P(u + q * pw, w - .1, D - .05), .08, .08, 'PaintRed', 0); m.beam(P(u + q * pw, .02, D - .08), P(u + q * pw, w, D - .08), .09, .14, 'PaintRed', b)
            nb = round(w / .24)
            for k in range(nb): m.box(P(0, (k + .5) * w / nb, D + .02 + r.uniform(-.004, .004)), S(2 * half + 2 * w * (ax == 0), w / nb - .01, .04), 'PlanksGrey', 0)
            L = half + (w if ax == 0 else w); posts = 6 if ax == 0 else 5
            for h in (.55, 1.1): m.tube([P(-L, w, D + h), P(L, w, D + h)], .024, 'Galvanised', 6 if lod == 0 else 4, caps=False)
            for i in range(posts + 1): u = -L + 2 * L * i / posts; m.tube([P(u, w, D), P(u, w, D + 1.15)], .024, 'Galvanised', 6 if lod == 0 else 4, caps=False)
            m.box(P(0, w, D + .1), S(2 * L, .03, .18), 'PlanksGrey', 0)
    for x, y in ((X - .4, Y - .5), (-X + .4, -Y + .5)): m.box((x, y, TOP + 2.5), (.5, .5, .3), 'PaintBlueGrey', b)
    m.cyl((0, 0, TOP - .3), (0, 0, TOP + 3.4), .09, 'PaintGreen', 10); m.tube([(0, 0, TOP + 3.4), (.35, 0, TOP + 3.8), (1.4, .2, TOP + 3.7), (2.2, .4, TOP + 2.6)], .08, 'PaintGreen', 8)   # the pump pipe feeding it
    for sx, sy in ((1, 1), (-1, -1)): m.cyl((sx * (X + .1), sy * (Y + .1), TOP + 2.3), (sx * (X + .1), sy * (Y + .1), TOP + 2.55), .10, 'LampRed', 10)
    return m

# ---------------------------------------------------------------- loose pieces
def wallform(lod):
    """Steel-framed shutter panel 2.4 x 2.7 with walers and two push-pull props. Face looks along -y."""
    m = Mesh(); b = .004 if lod == 0 else 0; m.box((0, 0, 1.38), (2.4, .02, 2.7), 'Floor', 0)
    for i in range(9): m.box((-1.16 + i * .29, .11, 1.38), (.08, .20, 2.7), 'PaintYellowBeam', b)
    for z in (.45, 1.4, 2.35): [m.box((0, .27, z + e * .06), (2.4, .10, .05), 'PaintBlueGrey', b) for e in (-1, 1)]
    for x in (-.8, .8): m.tube([(x, .32, 2.3), (x, 1.75, .06)], .03, 'Galvanised', 8); m.tube([(x, .32, .7), (x, 1.7, .06)], .024, 'Galvanised', 8); m.box((x, 1.75, .02), (.2, .3, .04), 'SteelBare', b); lod == 0 and m.cyl((x, 1.02, 1.18) if False else (x, .98, 1.24), (x, 1.12, 1.03), .045, 'SteelBare', 8)
    for x in (-.8, .8): [m.cyl((x, -.04, z), (x, .36, z), .012, 'SteelBare', 6) or m.cyl((x, .33, z), (x, .37, z), .05, 'SteelBare', 8) for z in (.45, 1.4, 2.35)]
    return m
def beams(lod):
    """Timber formwork beams stacked on dunnage, 1.02 m high: something to slide behind. 3.9 x 1.2."""
    r = random.Random(8); m = Mesh(); [m.box((x, 0, .05), (.1, 1.25, .1), 'PlanksGrey', .006) for x in (-1.4, 0, 1.4)]
    for k in range(4):
        z = .10 + k * .23
        for i in range(8):
            if k == 3 and i > 5: continue
            o = r.uniform(-.05, .05); y = -.52 + i * .149
            if lod == 0: [m.box((o, y, z + e), (3.9, .08, .04), 'PaintYellowBeam', .004) for e in (.02, .18)]; m.box((o, y, z + .10), (3.9, .028, .12), 'PaintYellowBeam', 0)
            else: m.box((o, y, z + .10), (3.9, .08, .20), 'PaintYellowBeam', 0)
        k < 3 and [m.box((x, 0, z + .215), (.08, 1.2, .03), 'PlanksGrey', 0) for x in (-1.3, 1.3)]
    return m
def rebar(lod):
    """Bundles of reinforcing steel on timbers, 5.6 m long, knee high."""
    r = random.Random(5); m = Mesh(); [m.box((x, 0, .06), (.12, 1.3, .12), 'PlanksGrey', .006) for x in (-2, 0, 2)]
    for cx, cz, n in ((-.38, .24, 19), (.02, .24, 19), (.40, .23, 14), (-.18, .45, 14)):
        for i in range(n if lod == 0 else 5):
            a = i * 2.4; q = .024 * math.sqrt(i) * (1 if lod == 0 else 2.2); o = r.uniform(-.14, .14); y, z = cx + q * math.cos(a) * 1.15, cz + q * math.sin(a); w = r.uniform(-.015, .015); m.tube([(-2.8 + o, y, z), (0, y + w, z - .01), (2.8 + o, y - w, z)], .0125 if lod == 0 else .05, 'RebarRust', 5, caps=lod == 0)
        [m.tube([(x + .12 * math.cos(t) * .1, cx + .135 * math.cos(t), cz + .12 * math.sin(t)) for t in [j * math.pi / 5 for j in range(10)]], .006, 'SteelBare', 4, closed=True) for x in (-1.7, .9)] if lod == 0 else None
    return m
def starters(lod):
    """Reinforcement standing out of a cut-off column, with orange caps. Origin = top of the concrete. 0.55 m column."""
    r = random.Random(9); m = Mesh(); pts = [(x, y) for x in (-.2, -.067, .067, .2) for y in (-.2, .2)] + [(x, y) for x in (-.2, .2) for y in (-.067, .067)]
    for x, y in pts: h = r.uniform(.95, 1.15); q = V((x + r.uniform(-.03, .03), y + r.uniform(-.03, .03), h)); m.tube([(x, y, -.05), (x, y, h * .5), q], .0125, 'RebarRust', 6 if lod == 0 else 3); lod == 0 and m.cyl(q - Z * .03, q + Z * .035, .026, 'PaintOrangeRack', 8)
    [m.tube([(-.215, -.215, z), (.215, -.215, z), (.215, .215, z), (-.215, .215, z)], .006, 'RebarRust', 4, closed=True) for z in (.1, .3, .52)]
    return m
def slabbars(lod):
    """Bars bent up out of a slab edge where the next pour will join. 3 m run along x."""
    r = random.Random(10); m = Mesh()
    for i in range(15): x = -1.45 + i * .207; l = r.uniform(.45, .62); m.tube([(x, .1, -.10), (x, -.12, -.10), (x + r.uniform(-.04, .04), -.12 - l * .3, -.10 + l * .5 * (i % 3 == 0)), (x + r.uniform(-.05, .05), -.12 - l, -.06 + r.uniform(-.05, .3) * (i % 4 == 0))], .009, 'RebarRust', 5 if lod == 0 else 3)
    return m
def skip(lod):
    """Concrete skip: a cone in a frame, 1.55 m."""
    m = Mesh(); n = 20 if lod == 0 else 10; prof = [(.20, .32), (.26, .50), (.68, 1.05), (.70, 1.50), (.73, 1.52), (.73, 1.56), (.67, 1.56), (.66, 1.06), (.2, .55)]
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        for i in range(n): a, c = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; P = lambda q, t, z: V((q * math.cos(t), q * math.sin(t), z)); m.quad([P(r0, a, z0), P(r0, c, z0), P(r1, c, z1), P(r1, a, z1)], [(a * .6, z0), (c * .6, z0), (c * .6, z1), (a * .6, z1)], 'PaintOrangeRack', True, .4)
    m.quad([V((.5 * math.cos(2 * math.pi * i / n), .5 * math.sin(2 * math.pi * i / n), .86)) for i in range(n)], [(math.cos(2 * math.pi * i / n) * .5, math.sin(2 * math.pi * i / n) * .5) for i in range(n)], 'ConcreteCast')
    for x in (-.62, .62):
        for y in (-.62, .62): m.box((x, y, .62), (.07, .07, 1.24), 'PaintOrangeRack', .004 if lod == 0 else 0)
    for z in (.05, 1.2): [m.box((0, s * .62, z), (1.30, .064, .064), 'PaintOrangeRack', 0) or m.box((s * .62, 0, z), (.058, 1.30, .058), 'PaintOrangeRack', 0) for s in (-1, 1)]  # posts and bars not equally thick, or they flicker at the corners
    m.tube([(-.6, 0, 1.5), (-.45, 0, 1.95), (0, 0, 2.05), (.45, 0, 1.95), (.6, 0, 1.5)], .025, 'SteelBare', 8); m.box((0, -.3, .36), (.1, .5, .05), 'SteelBare', .01); return m
def worklight(lod):
    """Two LED heads on a tripod, 2.1 m, looking along -y."""
    m = Mesh(); C = V((0, 0, .62)); [m.tube([C + V((0, 0, .25)), V((.55 * math.cos(a), .55 * math.sin(a), .02))], .014, 'PaintYellow', 6) or m.tube([C - V((0, 0, .22)), V((.33 * math.cos(a), .33 * math.sin(a), .36))], .009, 'PaintYellow', 5) for a in (math.pi / 2, math.pi / 2 + 2.094, math.pi / 2 + 4.189)]
    m.cyl((0, 0, .3), (0, 0, 1.4), .02, 'PaintYellow', 8); m.cyl((0, 0, 1.3), (0, 0, 1.86), .015, 'SteelBare', 8); m.box((0, 0, 1.86), (.72, .03, .03), 'SteelBare', .004)
    for x in (-.24, .24): g = Mesh(); g.box((0, 0, 0), (.36, .07, .27), 'PaintBlueGrey', .015 if lod == 0 else 0); g.box((0, -.036, 0), (.30, .008, .21), 'LampWork', 0); lod == 0 and [g.box((-.14 + i * .04, .045, 0), (.008, .03, .24), 'SteelBare', 0) for i in range(8)]; m.add(g, Matrix.Translation((x, -.03, 2.0)) @ Matrix.Rotation(math.radians(14), 4, 'X'))
    m.tube([(.1, .04, 1.9), (.06, .05, 1.2), (.1, .1, .5), (.3, .3, .02), (.8, .6, .015)], .008, 'Rubber', 5); return m
def powerbox(lod):
    """Site distribution board on legs, sockets and a mushroom switch."""
    m = Mesh(); b = .01 if lod == 0 else 0; [m.box((x, 0, .3), (.05, .32, .6), 'SteelBare', b) for x in (-.28, .28)]; m.box((0, 0, .98), (.72, .36, .8), 'PaintYellow', b); m.box((0, 0, 1.41), (.8, .46, .05), 'PaintYellow', b); m.box((0, -.185, 1.12), (.56, .012, .34), 'PaintBlueGrey', 0)
    [m.cyl((-.24 + i * .16, -.18, .74), (-.24 + i * .16, -.25, .72), .045, 'PaintRed' if i % 2 else 'PaintRackBlue', 12) for i in range(4)]; m.cyl((.26, -.19, 1.12), (.26, -.23, 1.12), .035, 'PaintRed', 12)
    [m.tube([(-.24 + i * .16, -.25, .72), (-.24 + i * .16, -.36, .5), (-.3 + i * .25, -.42, .05), (-.7 + i * .5, -.8, .015)], .011, 'Rubber', 5) for i in (0, 2, 3)]; return m
def toilet(lod):
    """Portable site toilet, 1.1 x 1.1 x 2.3."""
    m = Mesh(); b = .03 if lod == 0 else 0; m.box((0, 0, .08), (1.15, 1.2, .16), 'Rubber', b); m.box((0, 0, 1.12), (1.06, 1.1, 2.0), 'PaintRackBlue', b); m.box((0, 0, 2.18), (1.16, 1.2, .14), 'PaintWhite', b); m.box((0, 0, 2.28), (.9, .95, .1), 'PaintWhite', b); m.box((0, -.56, 1.1), (.72, .03, 1.86), 'PaintRackBlue', .01 if lod == 0 else 0); m.box((.28, -.585, 1.1), (.05, .03, .16), 'SteelBare', 0)
    [m.box((e * .5, -.4 + i * .27, 1.1), (.09, .05, 1.8), 'PaintRackBlue', 0) for e in (-1.02, 1.02) for i in range(4)]; m.cyl((.38, .4, 2.2), (.38, .4, 2.55), .05, 'Rubber', 8); return m
def glazing(lod):
    """A-frame rack with six window units in it. 2.6 long, 2.2 high."""
    m = Mesh(); C = 'PaintGreen'
    for x in (-1.0, 1.0): [m.beam((x, s * .62, .12), (x, s * .1, 2.2), .07, .07, C, 0) for s in (-1, 1)]; m.beam((x, -.75, .08), (x, .75, .08), .09, .1, C, 0)
    [m.beam((-1.2, y, z), (1.2, y, z), .06, .06, C, 0) for y, z in ((-.6, .15), (.6, .15), (0, 2.18), (-.38, 1.1), (.38, 1.1))]
    for s in (-1, 1):
        for i in range(3): g = Mesh(); g.box((0, 0, 1.0), (2.4, .02, 1.9), 'WindowDark', 0); [g.box((0, 0, z), (2.46, .06, .06), 'PaintBlueGrey', 0) for z in (.05, 1.95)]; [g.box((x, 0, 1.0), (.06, .06, 1.9), 'PaintBlueGrey', 0) for x in (-1.2, 1.2)]; m.add(g, Matrix.Translation((r_ := (i - 1) * .05, s * (.66 + i * .075), .16)) @ Matrix.Rotation(math.radians(s * 13.5), 4, 'X'))
    return m
def curtain(lod):
    """One storey of finished curtain wall, 3 m wide and 3.6 m high: mullions, transoms, spandrel. Outside looks along -y, origin at the floor."""
    m = Mesh(); C = 'PaintBlueGrey'; b = .006 if lod == 0 else 0
    for x in (-1.5, -.5, .5, 1.5): m.box((x, 0, 1.8), (.06 if abs(x) < 1 else .07, .16, 3.6), C, b)
    for z in (.03, .85, 2.75, 3.57): m.box((0, .01, z), (3.0, .12, .06), C, b)
    m.box((0, .02, .44), (2.94, .03, .78), 'PaintBlueGrey', 0); [m.box((x, .01, z), (.94, .016, h), 'Glass', 0) for x in (-1, 0, 1) for z, h in ((1.8, 1.84), (3.16, .76))]; return m
def hoist(lod):
    """Passenger and goods hoist on the outside of a tower: rack mast, cage at the working floor, landing gate. Mast at the origin, building on +y."""
    m = Mesh(); C = 'PaintOrangeRack'
    for i in range(-20, 8): section(m, i * 1.5, 1.5, .32, 'Galvanised', 1 if i % 1 == 0 else lod, .035, .02)
    b = .01 if lod == 0 else 0; x = 1.75; m.box((x, 0, .02), (2.6, 1.6, .14), C, b); m.box((x, 0, 2.55), (2.6, 1.6, .10), C, b)
    for sx in (-1, 1):
        for sy in (-1, 1): m.box((x + sx * 1.25, sy * .75, 1.3), (.08, .08, 2.5), C, b)
    for sy in (-1, 1): m.box((x, sy * .76, .55), (2.45, .02, 1.0), 'ChequerPlate', 0); m.quad([V((x - 1.2, sy * .76, 1.05)), V((x + 1.2, sy * .76, 1.05)), V((x + 1.2, sy * .76, 2.5)), V((x - 1.2, sy * .76, 2.5))], [(0, 0), (2.4, 0), (2.4, 1.45), (0, 1.45)], 'Grating')
    m.box((x + 1.26, 0, 1.3), (.02, 1.45, 2.4), 'ChequerPlate', 0); m.box((x, 0, 2.48), (.9, .14, .05), 'LampWork', 0); m.box((x - .6, 0, 2.9), (.7, .9, .6), 'PaintBlueGrey', b); return m
def bigbag(lod):
    """Bulk bag of sand on a pallet, 1.1 m high: soft sides, four lifting loops."""
    r = random.Random(21); m = Mesh(); n = 10 if lod == 0 else 5; W, H, z0 = .47, .86, .15
    for i in range(3): m.box((0, -.42 + i * .42, .05), (1.1, .10, .09), 'PlanksGrey', .004)
    for i in range(7): m.box((-.5 + i * .167, 0, .118), (.13, 1.1, .022), 'PlanksGrey', 0)
    ph = [r.uniform(0, 6) for _ in range(6)]
    def P(u, v, f):  # f: 0..3 sides, 4 top; u, v in -1..1
        bulge = lambda a, t: (1 - a * a) * (.10 + .05 * math.sin(t * 2.4 + ph[0])) * (1 - (t * .5) ** 4)
        if f < 4: t = (v + 1) / 2; k = 1 + bulge(u, v) - .05 * abs(u) ** 6 + .018 * math.sin(7 * u + ph[f] + 3 * v); sag = .97 - .06 * t; x, y = W * k * sag, W * u * .97; c, s = [(1, 0), (0, 1), (-1, 0), (0, -1)][f]; return V((c * x - s * y, s * x + c * y, z0 + H * t + (.02 * math.sin(5 * u + ph[f]) if v > .99 else 0)))
        return V((W * u * .92, W * v * .92, z0 + H + .10 * (1 - max(abs(u), abs(v)) ** 2) + .02 * math.sin(6 * u + ph[4]) * math.cos(5 * v + ph[5]) - .01))
    for f in range(5):
        for i in range(n):
            for j in range(n): q = [(-1 + 2 * (i + a) / n, -1 + 2 * (j + c) / n) for a, c in ((0, 0), (1, 0), (1, 1), (0, 1))]; m.quad([P(u, v, f) for u, v in q], [(u * .5 + f, v * .5) for u, v in q], 'BagWhite', True)
    for sx in (-1, 1):
        for sy in (-1, 1): a = V((sx * W * .9, sy * W * .9, z0 + H - .04)); m.tube([a, a + V((-sx * .02, -sy * .10, .13)), a + V((-sx * .06, -sy * .22, .14)), a + V((-sx * .04, -sy * .32, -.01))], .016, 'BagBlue', 5)
        m.box((sx * (W * 1.035), 0, z0 + .42), (.012, .06, .80), 'BagBlue', 0)
    return m
def blockpallet(lod):
    """Concrete blocks on a pallet, strapped, the top layer started: 1.05 m."""
    r = random.Random(22); m = Mesh(); [m.box((0, y, .05), (1.2, .10, .09), 'PlanksGrey', .004) for y in (-.42, 0, .42)]; [m.box((-.53 + i * .177, 0, .118), (.13, 1.0, .022), 'PlanksGrey', 0) for i in range(7)]; bx, by, bz = .39, .19, .19
    for z in range(5 if True else 4):
        for i in range(3):
            for j in range(5):
                if z == 4 and (i, j) in ((0, 0), (0, 1), (1, 0), (2, 4)): continue
                if lod and 0 < i < 2 and 0 < j < 4 and z < 3: continue
                m.box((-.4 + i * .40 + r.uniform(-.006, .006), -.39 + j * .196 + r.uniform(-.005, .005), .225 + z * .194), (bx, by, bz), 'BlockPlain', .006 if lod == 0 else 0)
    for x in (-.35, .35): m.tube([(x, -.51, .13), (x, -.51, .92), (x, .51, .92), (x, .51, .13)], .006, 'Rubber', 4) if lod == 0 else None
    return m
def boards_(lod):
    """Plasterboard sheets on bearers under a blue tarpaulin, 2.5 x 1.25, 1.0 m high."""
    r = random.Random(23); m = Mesh(); [m.box((x, 0, .05), (.10, 1.25, .10), 'PlanksGrey', .006) for x in (-1, 0, 1)]
    for i in range(10): m.box((r.uniform(-.015, .015), r.uniform(-.015, .015), .145 + i * .078), (2.5, 1.22, .072), 'BoardGrey', .003 if lod == 0 else 0)
    n, k = (22, 14) if lod == 0 else (10, 7); ph = [r.uniform(0, 6) for _ in range(8)]
    def T(u, v):  # a cloth over the box: flat on top, hanging down the sides with folds
        x, y = u * 1.62, v * 1.02; hx, hy = 1.32, .69; ox, oy = max(0, abs(x) - hx), max(0, abs(y) - hy); drop = min(.72, (ox + oy) * 1.55); fold = .035 * math.sin(9 * x + ph[0]) * (oy > 0) + .035 * math.sin(11 * y + ph[1]) * (ox > 0)
        return V((math.copysign(min(abs(x), hx + .02 + .05 * min(1, ox * 5)) + (fold if ox > 0 else 0), x), math.copysign(min(abs(y), hy + .02 + .05 * min(1, oy * 5)) + (fold if oy > 0 else 0), y), .965 - drop + .012 * math.sin(5 * x + ph[2]) * math.sin(6 * y + ph[3]) + (.03 * math.sin(4 * (x + y) + ph[4]) if ox + oy > .3 else 0)))
    for i in range(n):
        for j in range(k): q = [(-1 + 2 * (i + a) / n, -1 + 2 * (j + c) / k) for a, c in ((0, 0), (1, 0), (1, 1), (0, 1))]; m.quad([T(u, v) for u, v in q], [(u * 1.62, v * 1.02) for u, v in q], 'TarpBlue', True)
    [m.box((x, y, 1.01), (.39, .19, .10), 'BlockPlain', .006 if lod == 0 else 0) for x, y in ((-.9, .3), (.75, -.25), (.1, .4))]; return m
def pump(lod):
    """Concrete placing boom pipe on a stub mast: the grey pipe that climbs through every tower under construction. 6 m along x with a bend up."""
    m = Mesh(); pts = [(-3, 0, .28), (2.4, 0, .28), (2.75, 0, .33), (2.95, 0, .52), (3, 0, .85), (3, 0, 3.6)]; m.tube(pts, .07, 'PaintGreen', 12 if lod == 0 else 6)
    for x in (-2.9, -.1, 2.35): m.cyl((x - .04, 0, .28), (x + .04, 0, .28), .10, 'SteelBare', 12)
    for z in (.9, 2.4, 3.5): m.cyl((3, 0, z - .04), (3, 0, z + .04), .10, 'SteelBare', 12)
    [m.box((x, 0, .10), (.12, .4, .2), 'PlanksGrey', .01) for x in (-2, .8)]; return m

MODELS = dict(Crane=(crane, 2), FarCrane=(farcrane, 1), Frame=(frame, 2), Bridge=(bridge, 2), Scaffold=(scaffold, 2), WallForm=(wallform, 2), BeamStack=(beams, 2), RebarBundle=(rebar, 2), Starters=(starters, 2), SlabBars=(slabbars, 2), Skip=(skip, 2), WorkLight=(worklight, 2), PowerBox=(powerbox, 2), SiteToilet=(toilet, 2), GlassRack=(glazing, 1), Curtain=(curtain, 1), Hoist=(hoist, 1), PumpPipe=(pump, 2), CoreForm=(coreform, 2), BigBag=(bigbag, 2), BlockPallet=(blockpallet, 2), BoardStack=(boards_, 2))
for n, (fn, lods) in MODELS.items():
    if ONLY and n not in ONLY: continue
    reset(); objs = []
    for l in range(lods): objs.append(fn(l).object(f'{n}_LOD{l}' if lods > 1 else n))
    export(objs, f'{OUT}/SM_{n}.fbx')
