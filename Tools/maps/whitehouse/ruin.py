"""What broke and what came down: windows, boards, doors, ceilings, rubble, glass, snow on floors.   Blender ... -P Tools/maps/whitehouse/ruin.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random
WP, WR, BW, PL, LA, BK = 'WhitePaint', 'WhitePaintRuin', 'WoodBurnt', 'PlasterGrey', 'LathWood', 'BrickBare'
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
def _box(size, m, b=.003): g = Mesh(); g.box((0, 0, 0), size, m, b); return g
def stick(m, a, b, w, h, mat, r, tip=.10, held=False):
    """A broken plank or beam from a to b, its ends splintered to points; held: still whole at a, where it sits in its frame. The grain starts somewhere else in every one."""
    a, b = Vector(a), Vector(b); d = b - a; L = d.length; q = d.to_track_quat('X', 'Z').to_matrix().to_4x4(); g = Mesh(); y, z = w / 2, h / 2
    n = 4; e0 = [0 if held else r.uniform(0, tip) for _ in range(n + 1)]; e1 = [r.uniform(0, tip) for _ in range(n + 1)]; ys = [-y + w * i / n for i in range(n + 1)]
    for i in range(n):
        A, B = (e0[i], ys[i]), (e0[i + 1], ys[i + 1]); C, D = (L - e1[i + 1], ys[i + 1]), (L - e1[i], ys[i]); P = [A, D, C, B]
        g.quad([(p[0], p[1], z) for p in P], [(p[0], p[1]) for p in P], mat); g.quad([(p[0], p[1], -z) for p in P[::-1]], [(p[0], p[1]) for p in P[::-1]], mat); g.quad([(A[0], A[1], -z), (A[0], A[1], z), (B[0], B[1], z), (B[0], B[1], -z)], [(A[1], -z), (A[1], z), (B[1], z), (B[1], -z)], mat); g.quad([(D[0], D[1], z), (D[0], D[1], -z), (C[0], C[1], -z), (C[0], C[1], z)], [(D[1], z), (D[1], -z), (C[1], -z), (C[1], z)], mat)
    for s in (-1, 1): i = 0 if s < 0 else n; P = [(e0[i], s * y, -z), (L - e1[i], s * y, -z), (L - e1[i], s * y, z), (e0[i], s * y, z)]; P = P if s < 0 else P[::-1]; g.quad(P, [(p[0], p[2]) for p in P], mat)
    du, dv = r.uniform(0, 1), r.uniform(0, 1); g.uv = [(u + du, v + dv) for u, v in g.uv]; m.add(g, T(a) @ q @ R(0 if held else r.uniform(-9, 9), 'X'))
def lump(m, at, s, mat, r, flat=.7):
    """An irregular piece: a box with moved corners."""
    c = [Vector((x * s * r.uniform(.32, .6), y * s * r.uniform(.32, .6), z * s * flat * r.uniform(.3, .55))) for z in (-1, 1) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; M = T(at) @ R(r.uniform(0, 360)) @ R(r.uniform(-35, 35), 'X') @ R(r.uniform(-25, 25), 'Y'); g = Mesh()
    for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): p = [c[i] for i in q]; no = (p[1] - p[0]).cross(p[2] - p[0]); k = max(range(3), key=lambda i: abs(no[i])); g.quad(p, [((v.y, v.z), (v.x, v.z), (v.x, v.y))[k] for v in p], mat)
    m.add(g, M)
def shard(m, M, w, h, r, mat='GlassShard'):
    o = [(0, 0), (w * r.uniform(.6, 1), h * r.uniform(-.1, .3)), (w * r.uniform(.5, 1.0), h * r.uniform(.5, 1)), (w * r.uniform(-.1, .3), h)]; g = Mesh(); P = [(x, 0, y) for x, y in o]; g.quad(P, o, mat); g.quad([(x, .004, y) for x, y in o[::-1]], o[::-1], mat)
    for i in range(4): a, b = o[i], o[(i + 1) % 4]; g.quad([(b[0], 0, b[1]), (a[0], 0, a[1]), (a[0], .004, a[1]), (b[0], .004, b[1])], [(0, 0), (.01, 0), (.01, .01), (0, .01)], 'GlassEdge')
    m.add(g, M)
# ---------------------------------------------------------------- windows and doors
def jagged(m, x0, x1, z0, z1, r, keep):
    """What is left of a pane: teeth along its frame."""
    P = []
    def side(a, b, inw): n = 5; return [Vector(a).lerp(Vector(b), i / n) + Vector(inw) * (r.uniform(.02, .10) if i % 2 == 0 else r.uniform(.06, .30) * keep) for i in range(n)]
    O = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]; I = side((x0, z0), (x1, z0), (0, z1 - z0)) + side((x1, z0), (x1, z1), (-(x1 - x0), 0)) + side((x1, z1), (x0, z1), (0, -(z1 - z0))) + side((x0, z1), (x0, z0), (x1 - x0, 0)); E = [Vector(a).lerp(Vector(b), i / 5) for a, b in zip(O, O[1:] + O[:1]) for i in range(5)]; n = len(E)
    for i in range(n):
        j = (i + 1) % n; q = [(E[i].x, 0, E[i].y), (E[j].x, 0, E[j].y), (I[j].x, 0, I[j].y), (I[i].x, 0, I[i].y)]; m.quad(q, [(p[0], p[2]) for p in q], 'GlassShard'); m.quad([(p[0], .004, p[2]) for p in q[::-1]], [(p[0], p[2]) for p in q[::-1]], 'GlassShard')
def window(name, glass):
    """Sash window 1.4 x 2.8 as the wall leaves it, both sides seen. Origin: sill, middle of the wall."""
    k = Kit(name, 'Wood', collider='none', sharp=30); m = k.m; r = random.Random(name); W, H = 1.4, 2.8; [m.box((s * (W / 2 - .03), 0, H / 2), (.06, .16, H), WR, .004) for s in (-1, 1)]; m.box((0, 0, H - .03), (W, .16, .06), WR, .004); m.box((0, -.03, .03), (W + .10, .26, .06), WR, .006)
    for half, y in ((0, -.03), (1, .03)):
        z0 = .06 + half * 1.34; z1 = z0 + 1.36; w = W - .12; gone = half == 0 and not glass
        if gone: stick(m, (-w / 2, y, z0 + .02), (-w / 2 + .05, y, z0 + .8), .05, .04, WR, r, .12, True); stick(m, (w / 2 - .02, y, z0), (w / 2 - .16, y + .04, z0 + .55), .05, .04, WR, r, .12, True); continue
        for s in (-1, 1): m.box((s * (w / 2 - .025), y, (z0 + z1) / 2), (.05, .045, z1 - z0), WR, .003)
        for z in (z0 + .03, z1 - .025): m.box((0, y, z), (w - .1, .045, .06), WR, .003)
        nx, nz = 3, 2; px, pz = (w - .1) / nx, (z1 - z0 - .11) / nz
        for i in range(1, nx):
            x = -w / 2 + .05 + px * i
            if r.random() < .6: m.box((x, y, (z0 + z1) / 2), (.022, .035, z1 - z0 - .11), WR, .002)
            else: stick(m, (x, y, z0 + .06), (x + r.uniform(-.04, .04), y, z0 + r.uniform(.35, .8)), .024, .034, WR, r, .08, True); stick(m, (x, y, z1 - .05), (x + r.uniform(-.03, .03), y, z1 - r.uniform(.15, .3)), .024, .034, WR, r, .08, True)
        if r.random() < .7: m.box((0, y, z0 + .06 + pz), (w - .1, .035, .022), WR, .002)
        if glass:
            for i in range(nx):
                for j in range(nz):
                    if r.random() < .82: g = Mesh(); jagged(g, 0, px - .02, 0, pz - .02, r, r.uniform(.5, 1.2)); m.add(g, T((-w / 2 + .06 + px * i, y, z0 + .07 + pz * j)))
    if glass: [shard(m, T((r.uniform(-.6, .6), r.uniform(-.14, -.02), .062)) @ R(r.uniform(0, 360)) @ R(86, 'X'), r.uniform(.04, .10), r.uniform(.06, .16), r) for _ in range(9)]
    k.save()
@prop
def WindowJagged(): window('WindowJagged', True)
@prop
def WindowEmpty(): window('WindowEmpty', False)
@prop
def BoardsWindow():
    """Planks nailed over an opening of 1.6 x 2.2 in a hurry, one hangs by a nail. Origin: middle, on the wall."""
    k = Kit('BoardsWindow', 'Wood', sharp=30); m = k.m; r = random.Random(4)
    for i in range(8):
        z = -1.0 + .275 * i + r.uniform(-.03, .03); a = r.uniform(-7, 7) if i != 5 else 31; L = r.uniform(1.75, 2.1); w = r.uniform(.15, .22); d = Vector((math.cos(math.radians(a)), 0, math.sin(math.radians(a)))) * L / 2; y = -.022 - .024 * (i % 2); c = Vector((r.uniform(-.08, .08) + (.25 if i == 5 else 0), y, z - (.18 if i == 5 else 0))); g = Mesh(); stick(g, (-L / 2, 0, 0), (L / 2, 0, 0), w, .022, 'PlankRaw', r, .05); m.add(g, T(c) @ R(-a, 'Y') @ R(90, 'X'))
        [m.lathe([(.007, 0), (.007, .003), (0, .003)], 'Iron', 6, M=T(c + Vector((s * (L / 2 - .10), -.013, s * (L / 2 - .10) * math.tan(math.radians(a)) + q * w * .25))) @ R(90, 'X')) for s in (-1, 1) for q in (-1, 1) if not (i == 5 and s < 0)]
    k.col((0, -.03, 0), (1.9, .06, 2.2)); k.save()
def leaf(m, r, W=1.0, H=2.6, hole=True, mat='MahoganyFlame'):
    """A door leaf with its middle kicked in: whole stiles, panels as splinters."""
    y = .05; [m.box((s * (W / 2 - .06), 0, H / 2), (.12, y, H), 'Mahogany', .003) for s in (-1, 1)]
    for z, h in ((.12, .24), (H - .08, .16), (.80, .14)): m.box((0, 0, z), (W - .24, y, h), 'Mahogany', .003)
    stick(m, (-W / 2 + .11, 0, 1.78), (-.02, 0, 1.75), y, .13, 'Mahogany', r, .12, True); stick(m, (W / 2 - .11, 0, 1.80), (.16, 0, 1.84), y, .13, 'Mahogany', r, .12, True)
    for s in (-1, 1): panel(m, (s * .20, -.012, .48), .36, .44, 'Mahogany', None, .03, .006, face=mat); m.box((s * .20, 0, .48), (.37, .02, .45), 'Mahogany', 0)
    for i in range(16): x = -.37 + .05 * i; up = r.random() < .5; z0 = .865 if up else 2.445; l = r.uniform(.12, .5) * (1 if up else -1); stick(m, (x, 0, z0), (x + r.uniform(-.04, .04), r.uniform(-.05, .05), z0 + l), .018, .046, mat, r, .10, True)
    m.lathe([(.028, 0), (.028, .004), (.010, .008), (.009, .035), (.024, .045), (.030, .062), (.022, .076), (0, .080)], 'Brass', 14, M=T((-W / 2 + .065, -.025, 1.02)) @ R(90, 'X'))
@prop
def DoorSplintered():
    """1.0 x 2.6, still in its hinges, the upper half smashed through. Origin like DoorLeafMahogany."""
    k = Kit('DoorSplintered', 'Wood', sharp=30); leaf(k.m, random.Random(3)); k.col((0, 0, .45), (1.0, .06, .9)); [k.col((s * .44, 0, 1.3), (.12, .06, 2.6)) for s in (-1, 1)]; k.save()
@prop
def DoorFallen():
    """The other leaf, on the floor, on its splinters."""
    k = Kit('DoorFallen', 'Wood', sharp=30); r = random.Random(8); g = Mesh(); leaf(g, r); k.m.add(g, R(14) @ T((0, 0, .07)) @ R(3, 'Y') @ R(-90, 'X') @ T((0, 0, -1.3))); [stick(k.m, (r.uniform(-.9, .9), r.uniform(-1.2, 1.2), .012), (r.uniform(-.9, .9), r.uniform(-1.2, 1.2), .012), .05, .016, 'MahoganyFlame', r, .12) if False else stick(k.m, *(lambda c, a, l: ((c[0] - math.cos(a) * l, c[1] - math.sin(a) * l, .012), (c[0] + math.cos(a) * l, c[1] + math.sin(a) * l, .012)))((r.uniform(-.8, .8), r.uniform(-1.2, 1.2)), r.uniform(0, 3.1), r.uniform(.06, .22)), .045, .016, 'MahoganyFlame', r, .08) for _ in range(12)]; k.col((0, 0, .05), (1.2, 2.6, .10)); k.save()
# ---------------------------------------------------------------- ceilings
@prop
def CeilingHole():
    """Hangs under a ceiling: black hole 2.6 m across with joists, broken laths, plaster curling down. Origin: ceiling, middle."""
    k = Kit('CeilingHole', 'Wood', collider='none', sharp=30); m = k.m; r = random.Random(2); n = 26; rad = [r.uniform(.86, 1.14) for _ in range(n)]; P = [(1.22 * q * math.cos(TAU * i / n), 1.02 * q * math.sin(TAU * i / n)) for i, q in enumerate(rad)]
    m.v += []; [m.quad([(0, 0, -.004), (*P[(i + 1) % n], -.004), (*P[i], -.004)], [(0, 0)] * 3, 'Void') for i in range(n)]
    for i in range(n):
        a, b = Vector((*P[i], 0)), Vector((*P[(i + 1) % n], 0)); o = a.normalized() * r.uniform(.06, .15); o2 = b.normalized() * r.uniform(.06, .15); m.quad([a + Vector((0, 0, -.034)), b + Vector((0, 0, -.034)), b + o2 + Vector((0, 0, -.006)), a + o + Vector((0, 0, -.006))][::-1], [(a.x, a.y), (b.x, b.y), (b.x + o2.x, b.y + o2.y), (a.x + o.x, a.y + o.y)][::-1], 'CeilingRuin', True); m.quad([a + Vector((0, 0, -.004)), b + Vector((0, 0, -.004)), b + Vector((0, 0, -.034)), a + Vector((0, 0, -.034))], [(0, 0), (.3, 0), (.3, .03), (0, .03)], PL)
        if r.random() < .6: d = -a.normalized(); l = r.uniform(.12, .42); s = (b - a) * .5; drop = r.uniform(.05, .30); q = [a + Vector((0, 0, -.03)), b + Vector((0, 0, -.03)), b + d * l * .6 + Vector((0, 0, -drop)), a + d * l * .6 + Vector((0, 0, -drop * 1.1))]; m.quad(q, [(p.x, p.y) for p in q], PL); m.quad([p + Vector((0, 0, .014)) for p in q[::-1]], [(p.x, p.y) for p in q[::-1]], PL)
    for x in (-.8, -.4, 0, .4, .8): L = 1.02 * math.sqrt(max(.05, 1 - (x / 1.3) ** 2)); stick(m, (x, -L, -.030), (x + r.uniform(-.03, .03), L if x != .4 else -.1, -.030 if x != .4 else -.42), .09, .05, BW if x < 0 else LA, r, .05)
    for i in range(44):
        s = r.choice((-1, 1)); y = r.uniform(-.9, .9); x0 = s * 1.18 * math.sqrt(max(.04, 1 - (y / 1.05) ** 2)); l = r.uniform(.25, 1.1); stick(m, (x0, y, -.028), (x0 - s * l, y + r.uniform(-.06, .06), -.03 - r.uniform(0, .38) * l), .034, .008, LA, r, .10)
    k.save()
@prop
def CeilingFallen():
    """What fell out of it: a slab of plaster on laths leaning on two joists over a heap. 3 m."""
    k = Kit('CeilingFallen', 'Wood', sharp=30); m = k.m; r = random.Random(5); [stick(m, a, b, .11, .20, BW if i else LA, r, .18) for i, (a, b) in enumerate((((-1.5, -.5, .06), (.9, -.15, 1.05)), ((-1.3, .55, .08), (1.35, .45, .72)), ((-.9, 1.0, .05), (1.1, -1.0, .16))))]
    M = T((.05, .1, .52)) @ R(21, 'Y') @ R(5, 'X') @ R(8); n = 14; o = [(1.05 * r.uniform(.72, 1.1) * math.cos(TAU * i / n), .85 * r.uniform(.7, 1.1) * math.sin(TAU * i / n)) for i in range(n)]; g = Mesh(); g.plate(o, .012, .045, PL, top='CeilingRuin'); m.add(g, M @ R(180, 'X')); [m.add(_box((r.uniform(1.4, 2.3), .036, .010), LA, 0), M @ T((r.uniform(-.2, .2), -.8 + .073 * i, .010))) for i in range(23)]
    heap(m, 1.35, .30, 60, r); k.col((0, 0, .18), (2.4, 1.8, .36)); k.col((.3, 0, .55), (1.4, 1.5, .5)); k.save()
def heap(m, rad, h, n, r, mix=((PL, 5), (BK, 3), (LA, 0)), sticks=8, base=True):
    if base:
        p = [r.uniform(0, 6) for _ in range(4)]; f = lambda u, v: (lambda a, q: (rad * q * (1 + .14 * math.sin(a * 3 + p[0]) + .07 * math.sin(a * 7 + p[1])) * math.cos(a), rad * q * (1 + .14 * math.sin(a * 2 + p[2])) * math.sin(a), max(-.01, h * (1 - q ** 1.3) * (1 + .20 * math.sin(a * 5 + q * 9 + p[3])) - .012)))(u * TAU, 1 - v); m.cloth(f, 30, 7, 'RubbleFloor', (rad * 5, rad))
    bag = [a for a, w in mix for _ in range(w)]
    for i in range(n): a, q = r.uniform(0, TAU), r.random() ** .7; s = r.uniform(.05, .22) * (1.15 - .5 * q) * min(1.3, .55 + rad * .45); lump(m, (rad * 1.06 * q * math.cos(a), rad * 1.06 * q * math.sin(a), h * max(0, 1 - q ** 1.3) + s * .12), s, r.choice(bag), r, .6)
    for i in range(sticks): a, l = r.uniform(0, TAU), r.uniform(.35, .9) * min(1.4, rad); c = Vector((rad * .5 * r.uniform(-1, 1), rad * .5 * r.uniform(-1, 1), h * .55)); d = Vector((math.cos(a), math.sin(a), r.uniform(.05, .7))).normalized(); stick(m, c - d * l * .4, c + d * l, .036, .009, LA, r, .10)
def rubble(name, rad, h, n, sticks, beams, seed):
    k = Kit(name, 'Concrete', sharp=30); r = random.Random(seed); heap(k.m, rad, h, n, r, sticks=sticks)
    for i in range(beams): a = r.uniform(0, TAU); d = Vector((math.cos(a), math.sin(a), r.uniform(.12, .42))).normalized(); c = Vector((r.uniform(-.3, .3), r.uniform(-.3, .3), h * .5)); L = rad * r.uniform(.8, 1.25); stick(k.m, c - d * L * .5, c + d * L, .12, .17, BW if i % 2 == 0 else 'WalnutDark', r, .2)
    k.col((0, 0, h * .30), (rad * 1.5, rad * 1.5, h * .6)); 
    if h > .4: k.col((0, 0, h * .7), (rad * .8, rad * .8, h * .5))
    k.save()
@prop
def RubbleS(): rubble('RubbleS', .42, .14, 24, 4, 0, 1)
@prop
def RubbleM(): rubble('RubbleM', .92, .34, 60, 9, 1, 2)
@prop
def RubbleL(): rubble('RubbleL', 1.6, .72, 105, 14, 3, 3)
@prop
def BeamsFallen():
    """Three charred joists crossed, 3 m, with laths."""
    k = Kit('BeamsFallen', 'Wood', sharp=30); r = random.Random(7); [stick(k.m, a, b, .14, .22, BW, r, .25) for a, b in (((-1.5, -.3, .11), (1.4, .1, .13)), ((-.9, .9, .11), (.7, -.9, .42)), ((-1.2, -.8, .30), (1.0, .7, .55)))]; [stick(k.m, (r.uniform(-1, 1), r.uniform(-.7, .7), .02), (r.uniform(-1.2, 1.2), r.uniform(-.8, .8), r.uniform(.02, .3)), .036, .010, LA, r, .1) for _ in range(12)]; k.col((0, 0, .20), (2.4, .9, .40)); k.save()
@prop
def PlasterSlabs():
    """Pieces of ceiling lying about, 1.6 m."""
    k = Kit('PlasterSlabs', 'Plaster', collider='none', sharp=30); m = k.m; r = random.Random(9)
    for i in range(9): a, q = r.uniform(0, TAU), r.uniform(.1, .75); n = r.randint(5, 8); w = r.uniform(.10, .30); o = [(w * r.uniform(.6, 1.1) * math.cos(TAU * j / n), w * r.uniform(.6, 1.1) * math.sin(TAU * j / n)) for j in range(n)]; g = Mesh(); g.plate(o, 0, .024, PL, top='CeilingRuin' if i % 3 else PL); m.add(g, T((q * math.cos(a), q * math.sin(a), .004 + .012 * (i % 3))) @ R(r.uniform(0, 360)) @ R(r.uniform(-5, 5), 'X'))
    [lump(m, (r.gauss(0, .4), r.gauss(0, .4), .012), r.uniform(.02, .07), PL, r) for _ in range(34)]; k.save()
@prop
def GlassShards():
    """Broken panes on the floor, 1.4 m, a few standing."""
    k = Kit('GlassShards', 'Glass', collider='none', sharp=20); r = random.Random(3); [shard(k.m, T((r.gauss(0, .33), r.gauss(0, .30), .003 + .002 * (i % 4))) @ R(r.uniform(0, 360)) @ R(r.uniform(82, 90), 'X'), r.uniform(.03, .16), r.uniform(.05, .24), r) for i in range(64)]; k.save()
@prop
def CablesHanging():
    """Torn wires and a lamp tray out of a ceiling, down to 1.5 m below it. Origin: ceiling."""
    k = Kit('CablesHanging', 'Metal', collider='none'); m = k.m; r = random.Random(4)
    for i in range(9):
        x, y = r.uniform(-.5, .5), r.uniform(-.25, .25); L = r.uniform(.5, 1.5); e = (x + r.uniform(-.25, .25), y + r.uniform(-.2, .2), -L); pts = bez([(x, y, 0), (x + r.uniform(-.1, .1), y, -L * .5), (x + r.uniform(-.5, .5), y + r.uniform(-.3, .3), -L * 1.25), e], 10); c = ('Rubber', 'PlasticGrey', 'EnamelRed', 'Rubber')[i % 4]; m.tube(pts, .007 if i % 3 else .012, c, 6); [m.tube([pts[-1], pts[-1] + Vector((r.uniform(-.03, .03), r.uniform(-.03, .03), -.05))], .0018, 'Bronze', 4) for _ in range(3)]
    m.tube(bez([(-.5, .1, 0), (-.3, .1, -.9), (.3, 0, -.9), (.5, 0, 0)], 12), .009, 'Rubber', 6); g = Mesh(); g.box((0, 0, 0), (1.1, .15, .05), 'SteelGrey', .005); g.lathe([(0, 0), (.013, 0), (.013, .55), (0, .55)], 'BulbOff', 8, M=T((-.5, 0, -.05)) @ R(90, 'Y')); m.add(g, T((.1, .02, -.62)) @ R(-38, 'Y')); m.tube([(-.32, .02, -.28), (-.36, .02, 0)], .004, 'SteelDark', 4); k.save()
@prop
def PipesTorn():
    """Two pipes burst out of a ceiling, one bent down. Origin: ceiling."""
    k = Kit('PipesTorn', 'Metal', collider='none'); m = k.m; I = 'Iron'; m.tube([(-1.2, 0, -.10), (-.2, 0, -.10), (.1, .02, -.16), (.35, .05, -.42), (.45, .06, -.95)], .045, I, 10); m.tube([(1.2, 0, -.10), (.72, 0, -.10)], .045, I, 10); m.tube([(-1.2, .16, -.07), (1.2, .16, -.09)], .025, 'Bronze', 8); [m.lathe([(.045, 0), (.066, 0), (.066, .03), (.045, .03)], I, 12, M=T((x, 0, -.10)) @ R(90, 'Y')) for x in (-.75, .85)]; [m.tube([(x, -.07, 0), (x, -.07, -.13), (x, .22, -.13), (x, .22, 0)], .006, 'SteelDark', 5) for x in (-.95, -.35, .95)]
    for x, z, d in ((.72, -.10, -1), (.45, -.95, 0)): [m.quad([(x, .045 * math.cos(a), z + .045 * math.sin(a)), (x, .045 * math.cos(a + .7), z + .045 * math.sin(a + .7)), (x + d * .07, .075 * math.cos(a + .35), z + .075 * math.sin(a + .35))], [(0, 0)] * 3, I) for a in [TAU * i / 9 for i in range(9)]] if d else None
    k.save()
def snowfloor(name, w, d, h, seed):
    """Snow blown in through a broken window: highest at the wall (back edge), thin tongues into the room."""
    k = Kit(name, 'Sand', collider='none', sharp=80); r = random.Random(seed); p = [r.uniform(0, 6) for _ in range(5)]
    def f(u, v): x = (u - .5) * w; reach = d * (.45 + .30 * math.sin(u * 5 + p[0]) ** 2 + .25 * math.sin(math.pi * u) + .10 * math.sin(u * 17 + p[1])); y = -reach * (1 - v); e = math.sin(math.pi * min(1, max(0, u))) ** .45; return (x * (1 + .05 * math.sin(v * 5 + p[2])), y, -.006 + (h * v ** 2.2 + .035 * (v > .02) * smooth(0, .25, v)) * e * (1 + .15 * math.sin(u * 13 + p[3]) + .10 * math.sin(u * 7 + v * 9 + p[4])))
    k.m.cloth(f, 30, 14, 'Snow', (w, d)); k.save()
@prop
def SnowFloorA(): snowfloor('SnowFloorA', 2.4, 1.9, .24, 1)
@prop
def SnowFloorB(): snowfloor('SnowFloorB', 3.8, 3.2, .42, 2)
if __name__ == '__main__': main()
