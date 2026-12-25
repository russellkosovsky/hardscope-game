"""Lawn, garden, upstairs, pantry.   Blender ... -P Tools/maps/whitehouse/grounds.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
from quest import house
import random
G, BR, WP, MA, FL, WD, St, Sn = 'GoldLeaf', 'Brass', 'WhitePaint', 'Mahogany', 'MahoganyFlame', 'WalnutDark', 'StoneGrey', 'Snow'
def _tube(p, r, m, n=6): g = Mesh(); g.tube(p, r, m, n); return g
def snowcap(m, outline, z, h, seed=1, over=.02):
    """Snow lying on something flat: a soft pillow over its outline."""
    r = random.Random(seed); n = len(outline); c = (sum(p[0] for p in outline) / n, sum(p[1] for p in outline) / n); q = lambda p, k: (c[0] + (p[0] - c[0]) * k, c[1] + (p[1] - c[1]) * k); far = max(math.dist(p, c) for p in outline); k0 = 1 + over / far; j = [r.uniform(.8, 1.2) for _ in outline]
    R_ = [[(*q(p, k), z + dz * h * (j[i] if dz not in (0,) else 1)) for i, p in enumerate(outline)] for k, dz in ((k0 * .995, -.12), (k0 * 1.004, .25), (k0 * .985, .62), (1 - .30 * h / far * 2, .90))]
    for a, b in zip(R_, R_[1:]): [m.quad([a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]], [(p[0], p[1] + p[2]) for p in (a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])], Sn, True) for i in range(n)]
    t = R_[-1]; m.v += []; [m.quad([(c[0], c[1], z + h), t[i], t[(i + 1) % n]], [c, t[i][:2], t[(i + 1) % n][:2]], Sn, True) for i in range(n)]
circle = lambda r, n=28, c=(0, 0): [(c[0] + r * math.cos(TAU * i / n), c[1] + r * math.sin(TAU * i / n)) for i in range(n)]
rect = lambda w, d, n=5: [(-w / 2 + w * i / n, -d / 2) for i in range(n)] + [(w / 2, -d / 2 + d * i / 3) for i in range(3)] + [(w / 2 - w * i / n, d / 2) for i in range(n)] + [(-w / 2, d / 2 - d * i / 3) for i in range(3)]
def icicles(m, c, r, z, n, seed, L=(.04, .22)):
    q = random.Random(seed)
    for i in range(n): a = q.uniform(0, TAU); l = q.uniform(*L) * q.random() ** .5; m.lathe([(0, -l), (.004, -l * .6), (.010, 0)], 'Ice', 5, (c[0] + r * math.cos(a), c[1] + r * math.sin(a), z))
def ringsnow(m, r0, r1, z, h, n=48): m.lathe([(r1 + .02, -.02), (r1 + .025, h * .4), (r1 * .5 + r0 * .5, h), (r0 - .01, h * .4), (r0, -.01)], Sn, n, (0, 0, z))
def jagged(o, r, amp, cuts):
    for _ in range(cuts): o = [q for a, b in zip(o, o[1:] + o[:1]) for q in (a, tuple(Vector(a) + (Vector(b) - Vector(a)) * r.uniform(.3, .7) + Vector((b[1] - a[1], a[0] - b[0])) * r.gauss(0, amp)))]
    return o
def icefield(m, z=.40, Z=3.4, thick=.04):
    """One sheet of dark ice over the basin, broken open in one place, snow blown over a third of it, five pieces as thick as a thumb pushed up at the hole. Clear towards the house (-Y left of the middle)."""
    from mathutils.geometry import delaunay_2d_cdt
    I, E = 'FountainIce', 'IceEdge'; r = random.Random(21); U_ = lambda x, y, du=0, dv=0: (x / Z + .5 + du, y / Z + .5 + dv); n = 48; rim = [(3.36 * math.cos(TAU * i / n), 3.36 * math.sin(TAU * i / n)) for i in range(n)]
    gap = jagged([(2.35, -1.55), (2.20, -.70), (1.60, -.42), (1.18, -.95), (1.02, -1.62), (1.50, -2.20), (2.02, -2.12)], r, .10, 2); V = rim + gap; k = len(gap); v, _, f, *_ = delaunay_2d_cdt([Vector(p) for p in V], [(i, (i + 1) % n) for i in range(n)] + [(n + i, n + (i + 1) % k) for i in range(k)], [], 0, 1e-6)
    def isin(p, o): c = False; [c := c != (p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]) for a, b in zip(o, o[1:] + o[:1]) if (a[1] > p[1]) != (b[1] > p[1])]; return c
    for t in f:
        P = [tuple(v[i]) for i in t]; c = (sum(p[0] for p in P) / 3, sum(p[1] for p in P) / 3)
        if not isin(c, gap): P = P if (P[1][0] - P[0][0]) * (P[2][1] - P[0][1]) - (P[1][1] - P[0][1]) * (P[2][0] - P[0][0]) > 0 else P[::-1]; m.quad([(*p, z) for p in P], [U_(*p) for p in P], I)
    g = Vector((sum(p[0] for p in gap) / k, sum(p[1] for p in gap) / k)); cw = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(gap, gap[1:] + gap[:1])) < 0; G = gap if not cw else gap[::-1]
    for a, b in zip(G, G[1:] + G[:1]): lo = lambda p: (*(Vector(p).lerp(g, .035)), z - thick); m.quad([(*b, z), (*a, z), lo(a), lo(b)], [(0, .1), (.1, .1), (.1, 0), (0, 0)], E)
    w = [tuple(g + (Vector(p) - g) * 1.12) for p in G]; [m.quad([(*g, z - thick), (*a, z - thick), (*b, z - thick)], [(0, 0), (1, 0), (1, 1)], 'WaterDark') for a, b in zip(w, w[1:] + w[:1])]
    def plate(at, s, q, turn_, tilt, axis, snow):
        o = jagged([(s * q.uniform(.55, 1) * math.cos(TAU * i / 5 + q.uniform(-.35, .35)), s * q.uniform(.45, .85) * math.sin(TAU * i / 5 + q.uniform(-.35, .35))) for i in range(5)], q, .09, 1); c = [tuple(Vector(p) * .985) for p in o]; h = Mesh(); du, dv = q.random(), q.random(); N_ = len(o)
        for i in range(N_):
            j = (i + 1) % N_; h.quad([(0, 0, thick), (*c[i], thick), (*c[j], thick)], [U_(0, 0, du, dv), U_(*c[i], du, dv), U_(*c[j], du, dv)], I); h.quad([(0, 0, 0), (*c[j], 0), (*c[i], 0)], [U_(0, 0), U_(*c[j]), U_(*c[i])], E); L = [(0, 0), (.1, 0), (.1, .1), (0, .1)]; h.quad([(*c[i], 0), (*c[j], 0), (*o[j], thick * .5), (*o[i], thick * .5)], L, E); h.quad([(*o[i], thick * .5), (*o[j], thick * .5), (*c[j], thick), (*c[i], thick)], L, E)
        if snow:
            u = [tuple(Vector(p) * q.uniform(.45, .80) + Vector((s * .12, 0))) for p in o]; [h.quad([(s * .12, 0, thick + .022), (*u[i], thick + .001), (*u[(i + 1) % N_], thick + .001)], [(0, 0), u[i], u[(i + 1) % N_]], Sn, True) for i in range(N_)]
        m.add(h, T(at) @ R(turn_) @ R(tilt, axis))
    q = random.Random(5)
    for at, s, t, ti, ax, sn in (((1.32, -1.02, z + .02), .46, 20, -13, 'Y', False), ((2.12, -1.30, z - .01), .52, 70, 17, 'X', True), ((1.62, -1.92, z + .03), .42, 200, 11, 'Y', False), ((1.74, -1.36, z + .055), .37, 130, -34, 'X', False), ((.72, -1.62, z + .012), .33, 310, 6, 'Y', True)): plate(at, s, q, t, ti, ax, sn)
    ph = [r.uniform(0, 6) for _ in range(5)]; na, nr = 44, 7; A = lambda i: math.radians(74 + 142 * i / na)
    def edge(a): t = (math.degrees(a) - 145) / 71; return 1.45 + 1.85 * min(1, abs(t)) ** 2.4 + .22 * math.sin(a * 7 + ph[0]) * (1 - abs(t)) + .12 * math.sin(a * 17 + ph[1]) * (1 - t * t)
    def Q(i, j): a = A(i); e = min(3.33, edge(a)); d = e + (3.36 - e) * j / nr; t = j / nr; return (d * math.cos(a), d * math.sin(a), z - .004 + (.050 * t ** .55 + .012 * math.sin(d * 5 + ph[2]) * math.sin(a * 9 + ph[3]) * t) * (1 - abs(2 * i / na - 1) ** 6))
    for i in range(na):
        for j in range(nr): c = [Q(i, j), Q(i, j + 1), Q(i + 1, j + 1), Q(i + 1, j)]; m.quad(c, [(p[0], p[1]) for p in c], Sn, True)
    for x, y, s in ((-.55, -1.25, .36), (-2.05, -1.35, .30), (.35, 1.9, .42), (1.9, 1.2, .50), (2.6, .5, .30), (-1.2, -2.6, .22)):
        o = jagged([(s * r.uniform(.6, 1.2) * math.cos(TAU * i / 7), s * r.uniform(.4, .8) * math.sin(TAU * i / 7)) for i in range(7)], r, .08, 1)
        for a, b in zip(o, o[1:] + o[:1]): ia, ib = (tuple(Vector(p) * .6) for p in (a, b)); m.quad([(x + a[0], y + a[1], z), (x + b[0], y + b[1], z), (x + ib[0], y + ib[1], z + .018), (x + ia[0], y + ia[1], z + .018)], [a, b, ib, ia], Sn, True); m.quad([(x, y, z + .024), (x + ia[0], y + ia[1], z + .018), (x + ib[0], y + ib[1], z + .018)], [(0, 0), ia, ib], Sn, True)
@prop
def Fountain():
    """South Lawn: basin 7.4 m across, 0.58 high, dark ice with a hole broken in it, snow on a third, two bowls with icicles, 3.3 m high. Origin: floor, middle."""
    k = Kit('Fountain', 'Concrete'); m = k.m; m.lathe([(3.74, 0), (3.74, .10), (3.64, .14), (3.58, .36), (3.66, .42), (3.72, .47), (3.72, .55), (3.32, .55), (3.32, .47), (3.38, .42), (3.38, .12), (0, .12)], St, 64)
    for i in range(16): a = R(22.5 * i + 11.25); m.add(_panelstone(), a @ T((0, -3.615, .26)))
    icefield(m); ringsnow(m, 3.34, 3.70, .55, .06, 64)
    m.lathe([(0, .1), (.80, .1), (.80, .50), (.72, .55), (.50, .60), (.36, .70), (.30, .90), (.34, 1.10), (.26, 1.18), (.30, 1.24), (.70, 1.32), (1.15, 1.46), (1.42, 1.62), (1.46, 1.66), (1.46, 1.71), (1.36, 1.71), (1.10, 1.60), (.30, 1.54), (.24, 1.62), (.19, 1.86), (.24, 2.04), (.18, 2.10), (.38, 2.18), (.66, 2.32), (.76, 2.42), (.76, 2.46), (.68, 2.46), (.50, 2.38), (.14, 2.34), (.12, 2.55), (.17, 2.66), (.11, 2.74), (.16, 2.86), (.19, 3.0), (.13, 3.12), (.05, 3.2), (.06, 3.26), (0, 3.34)], St, 40)
    for i in range(12): a = R(30 * i); [feather(m, a @ T((0, -.60, 1.33)) @ R(118, 'X'), .74, .32, St, -.10, False, 4)]; feather(m, a @ T((0, -.22, 2.115)) @ R(122, 'X'), .46, .17, St, -.1, False, 3)
    ringsnow(m, 1.34, 1.45, 1.71, .05, 40); ringsnow(m, .66, .75, 2.46, .045, 28); icicles(m, (0, 0), 1.44, 1.64, 60, 4, (.08, .50)); icicles(m, (0, 0), .74, 2.42, 34, 5, (.06, .34)); m.ball((0, 0, 3.05), .20, Sn, 12, 6, (1, 1, .55)) if False else None
    for i in range(20): a = 360 * i / 20; c = R(a) @ Vector((0, -3.52, .28)); k.boxes.append((tuple(c), (.10, .10, .56), None)) if False else None
    n = 16
    for i in range(n): a = TAU * i / n; k.parts.append((f'Wall{i}', None, Vector((3.53 * math.cos(a), 3.53 * math.sin(a), 0)), None, None, (0, -math.degrees(a), 0))); k.col((0, 0, .29), (.40, 1.46, .58), f'Wall{i}')
    k.col((0, 0, .9), (1.3, 1.3, 1.8)); k.save()
def _panelstone(): g = Mesh(); panel(g, (0, 0, 0), 1.0, .17, St, None, .02, .008); return g
def leaves(m, M, w, d, h, seed, mat='HedgeSnow', rnd=.10, nz=.035):
    """A clipped bush: a box with soft corners whose sides are uneven."""
    r = random.Random(seed); ph = [r.uniform(0, 6) for _ in range(6)]; g = Mesh(); nx, ny, nk = max(3, int(w / .22)), max(3, int(d / .22)), max(3, int(h / .22))
    def push(p):
        q = Vector((max(-w / 2 + rnd, min(w / 2 - rnd, p.x)), max(-d / 2 + rnd, min(d / 2 - rnd, p.y)), min(h - rnd, p.z))); n = p - q; n = n.normalized() if n.length > 1e-5 else Vector((0, 0, 1)); s = nz * (math.sin(p.x * 11 + ph[0]) + math.sin(p.y * 13 + ph[1]) + math.sin(p.z * 12 + ph[2]) + math.sin((p.x + p.z) * 23 + ph[3]) * .6) * .5; return q + n * (rnd + s)
    def face(a, b, c, na, nb):
        a, b, c = Vector(a), Vector(b), Vector(c)
        for i in range(na):
            for j in range(nb): q = [a + b * u / na + c * v / nb for u, v in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]; uv = [((b.length * u / na), (c.length * v / nb)) for u, v in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]; g.quad([push(p) for p in q], uv, mat, True)
    x, y = w / 2, d / 2; face((-x, -y, 0), (w, 0, 0), (0, 0, h), nx, nk); face((x, y, 0), (-w, 0, 0), (0, 0, h), nx, nk); face((x, -y, 0), (0, d, 0), (0, 0, h), ny, nk); face((-x, y, 0), (0, -d, 0), (0, 0, h), ny, nk); face((-x, -y, h), (w, 0, 0), (0, d, 0), nx, ny); m.add(g, M)
@prop
def HedgeStraight():
    """2 m along X, 0.8 deep, 1.15 high with its snow."""
    k = Kit('HedgeStraight', 'Grass', sharp=80); leaves(k.m, T((0, 0, 0)), 2.04, .80, 1.08, 1); snowcap(k.m, rect(1.84, .56), 1.055, .075, 2, .0); k.col((0, 0, .55), (2.0, .80, 1.10)); k.save()
@prop
def HedgeLow():
    """2 m, knee high, 0.5 deep, for the beds of the Rose Garden."""
    k = Kit('HedgeLow', 'Grass', sharp=80); leaves(k.m, T((0, 0, 0)), 2.04, .50, .46, 3, rnd=.08); snowcap(k.m, rect(1.86, .32), .44, .055, 4, .0); k.col((0, 0, .24), (2.0, .50, .48)); k.save()
@prop
def HedgeBall():
    k = Kit('HedgeBall', 'Grass', sharp=80); g = Mesh(); g.ball((0, 0, 0), .54, 'HedgeSnow', 20, 12); q = random.Random(5); g.v = [tuple(Vector(v) * (1 + .035 * math.sin(v[0] * 17 + 1) + .035 * math.sin(v[1] * 19 + 2) + .03 * math.sin(v[2] * 21))) for v in g.v]; k.m.add(g, T((0, 0, .50))); g = Mesh(); g.lathe([(.36, -.13), (.33, -.05), (.22, .02), (.10, .05), (0, .055)], Sn, 18); g.v = [(x * (1 + .13 * math.sin(math.atan2(y, x) * 4 + 1)), y * (1 + .13 * math.sin(math.atan2(y, x) * 3)), z) for x, y, z in g.v]; k.m.add(g, T((0, 0, 1.055))); k.col((0, 0, .52), (.90, .90, 1.0)); k.save()
@prop
def TopiaryCone():
    """2.4 m, in a white wooden tub."""
    k = Kit('TopiaryCone', 'Wood', sharp=80); m = k.m; m.box((0, 0, .27), (.62, .62, .50), WP, .010); [panel(m, tuple(R(a) @ Vector((0, -.31, .27))), .42, .32, WP, R(a), .03, .008) for a in (0, 90, 180, 270)]; [m.box((x, y, .29), (.07, .07, .58), WP, .006) or m.ball((x, y, .61), .042, WP, 8, 6) for x in (-.30, .30) for y in (-.30, .30)]
    g = Mesh(); g.lathe([(.05, .5), (.40, .56), (.46, .70), (.44, .82), (.36, 1.1), (.27, 1.5), (.17, 1.95), (.07, 2.3), (0, 2.40)], 'HedgeSnow', 22); r = random.Random(9); g.v = [(x * (1 + .10 * math.sin(z * 17 + x * 9)), y * (1 + .10 * math.sin(z * 15 + y * 12)), z) for x, y, z in g.v]; m.add(g); [m.add(_clump(r), T((q * math.cos(a), q * math.sin(a), z))) for a, z in ((r.uniform(0, TAU), r.uniform(.8, 2.1)) for _ in range(16)) for q in [.47 * (1 - (z - .6) / 1.95)]]; k.col((0, 0, .30), (.66, .66, .60)); k.col((0, 0, 1.2), (.60, .60, 1.4)); k.save()
def _clump(r): g = Mesh(); g.ball((0, 0, 0), r.uniform(.05, .11), Sn, 8, 5, (1, 1, .45)); return g
@prop
def BenchGarden():
    """White wooden bench, 1.6 m, slats and scrolls, snow on the seat."""
    k = Kit('BenchGarden', 'Wood'); m = k.m
    for x in (-.74, .74): [m.box((x, y, z), s, WP, .006) for y, z, s in ((-.24, .32, (.06, .06, .64)), (.24, .48, (.06, .06, .96)), (0, .64, (.07, .58, .035)), (0, .36, (.05, .46, .06)))]
    [m.box((0, -.22 + .085 * i, .435), (1.52, .070, .025), WP, .005) for i in range(6)]; m.box((0, .245, .93), (1.50, .045, .09), WP, .008); m.box((0, .245, .55), (1.50, .035, .05), WP, .005); [m.box((-.66 + .12 * i, .245, .735), (.045, .018, .33), WP, .004) for i in range(12)]
    snowcap(m, rect(1.44, .42), .447, .075, 7, .0); snowcap(m, [(x, y + .245) for x, y in rect(1.48, .05)], .975, .045, 8, .0); [snowcap(m, [(x + s * .74, y) for x, y in rect(.065, .52)], .657, .035, 9, .0) for s in (-1, 1)]; k.col((0, 0, .24), (1.56, .56, .48)); k.col((0, .245, .72), (1.52, .07, .52)); k.save()
@prop
def UrnStone():
    """Garden urn on a plinth, 1.35 m, snow and dead twigs."""
    k = Kit('UrnStone', 'Concrete'); m = k.m; m.box((0, 0, .25), (.46, .46, .50), St, .010); ring4(m, .46, .46, .0, grow(BASE, .9), St); m.box((0, 0, .52), (.54, .54, .05), St, .008); m.lathe([(.18, .545), (.18, .57), (.08, .61), (.06, .66), (.09, .70), (.20, .78), (.29, .92), (.31, 1.05), (.27, 1.13), (.30, 1.17), (.37, 1.20), (.37, 1.235), (.31, 1.235), (.27, 1.19), (0, 1.17)], St, 28); r = random.Random(5); [feather(m, R(30 * i) @ T((0, -.10, .715)) @ R(148, 'X'), .24, .11, St, -.25, False, 3) for i in range(12)]; m.lathe([(.30, 0), (.27, .06), (.14, .12), (0, .13)], Sn, 18, (0, 0, 1.19))
    for i in range(12): a = r.uniform(0, TAU); d = Vector((math.cos(a), math.sin(a), 0)); m.tube([d * .06 + Vector((0, 0, 1.24)), d * .16 + Vector((0, 0, 1.42 + r.uniform(0, .1))), d * r.uniform(.2, .36) + Vector((r.uniform(-.05, .05), 0, 1.5 + r.uniform(0, .25)))], [.008, .006, .002], 'Bark', 5)
    icicles(m, (0, 0), .365, 1.20, 10, 3, (.03, .10)); k.col((0, 0, .27), (.54, .54, .54)); k.col((0, 0, .9), (.6, .6, .7)); k.save()
def drift(name, w, d, h, seed):
    k = Kit(name, 'Sand', collider='none', sharp=80); r = random.Random(seed); ph = [r.uniform(0, 6) for _ in range(4)]
    def f(u, v): x, y = (u - .5) * w, (v - .5) * d; e = max(0, 1 - ((2 * u - 1) ** 2 + (2 * v - 1) ** 2)); return (x * (1 + .08 * math.sin(v * 7 + ph[0])), y * (1 + .08 * math.sin(u * 8 + ph[1])), -.03 + (h + .03) * e ** .8 * (1 + .22 * math.sin(u * 9 + ph[2]) * math.sin(v * 6 + ph[3])))
    k.m.cloth(f, 22, 14, Sn, (w, d)); k.save()
@prop
def SnowDriftA(): drift('SnowDriftA', 2.6, 1.3, .32, 1)
@prop
def SnowDriftB(): drift('SnowDriftB', 4.4, 2.0, .55, 2)
@prop
def SnowDriftWall():
    """Against a wall: 3 m along X, back edge at the origin."""
    k = Kit('SnowDriftWall', 'Sand', collider='none', sharp=80); k.m.cloth(lambda u, v: ((u - .5) * 3, -.75 * (1 - v) * (.75 + .3 * math.sin(u * 8 + 1)) * math.sin(math.pi * min(1, max(0, u))) ** .3 + .02, -.02 + (.36 + .10 * math.sin(u * 11)) * v ** 1.6 * math.sin(math.pi * u) ** .5), 20, 8, Sn, (3, .9)); k.save()
@prop
def GardenLamp():
    """Cast-iron lamp post, 2.9 m, one glass lantern."""
    k = Kit('GardenLamp', 'Metal'); m = k.m; I = 'Iron'; m.lathe([(.16, 0), (.16, .10), (.12, .14), (.10, .30), (.07, .36), (.055, .55), (.075, .60), (.045, .66), (.035, 2.10), (.055, 2.14), (.03, 2.20), (.05, 2.28), (.09, 2.32)], I, 16, flutes=8, flute=.006); m.lathe([(.10, 2.32), (.11, 2.34), (.17, 2.66), (.20, 2.68), (.19, 2.72), (.10, 2.82), (.03, 2.86), (.02, 2.93), (0, 2.96)], I, 6, smooth=False) if False else None
    for i in range(6): a = R(60 * i); m.add(_tube([(0, -.10, 2.32), (0, -.165, 2.66)], .008, I, 5), a)
    m.lathe([(.098, 2.325), (.160, 2.655)], 'GlassClear', 6, smooth=False); m.lathe([(.165, 2.65), (.205, 2.66), (.20, 2.69), (.10, 2.80), (.04, 2.84), (.025, 2.88), (.03, 2.90), (0, 2.95)], I, 6, smooth=False); m.lathe([(0, 2.34), (.02, 2.35), (.035, 2.42), (.028, 2.50), (0, 2.54)], 'GlowBulb', 10); m.lathe([(.19, 2.695), (.17, 2.735), (.09, 2.82), (.04, 2.86)], Sn, 12); m.tube([(-.24, 0, 2.18), (.24, 0, 2.18)], .012, I, 7); [m.ball((s * .245, 0, 2.18), .022, I, 8, 5) for s in (-1, 1)]; k.col((0, 0, 1.4), (.18, .18, 2.8)); k.save()
@prop
def Snowman():
    """1.75 m, somebody has given him a top hat, a bow tie and coal for eyes that all look the same way."""
    k = Kit('Snowman', 'Sand', sharp=60); m = k.m; r = random.Random(2); m.ball((0, 0, .40), .47, Sn, 18, 12, (1, 1, .90)); m.ball((0, -.01, .98), .33, Sn, 16, 10, (1, 1, .95)); m.ball((0, -.03, 1.40), .22, Sn, 16, 10); m.lathe([(.22, 0), (.22, .018), (.125, .022), (.120, .20), (.135, .24), (0, .245)], 'LacquerBlack', 24, M=T((0, -.02, 1.545)) @ R(8, 'Y') @ R(5, 'X')); m.lathe([(.1255, .022), (.1245, .06)], 'VelvetRed', 24, M=T((0, -.02, 1.545)) @ R(8, 'Y') @ R(5, 'X'))
    for x, z, q in ((-.075, 1.445, .026), (.085, 1.450, .030)): m.ball((x, -.232, z), q, 'Charcoal', 8, 6)
    for i in range(7): a = (i - 3) * .24; m.ball((.13 * math.sin(a), -.240 + .02 * abs(a), 1.345 + .030 * abs(i - 3) * .55), .014, 'Charcoal', 6, 4)
    m.lathe([(.026, 0), (.016, .10), (0, .19)], 'PaintYellow', 8, M=T((.005, -.235, 1.405)) @ R(97, 'X')); [m.cushion((s * .068, -.300, 1.215), (.125, .06, .095), 'VelvetRed', .5, 5, R(s * 8, 'Y')) for s in (-1, 1)]; [m.ball((0, -.325 + .01 * i, .86 + .12 * i), .019, 'Charcoal', 7, 5) for i in range(3)]
    for s in (-1, 1): e = Vector((s * .74, -.18, 1.22 if s > 0 else .80)); m.tube([(s * .28, -.02, 1.04), (s * .52, -.10, 1.08 if s > 0 else .95), e], [.016, .013, .008], 'Bark', 6); [m.tube([e, e + Vector((s * dx, dy, dz))], [.007, .002], 'Bark', 5) for dx, dy, dz in ((.10, -.03, .06), (.12, .0, -.01), (.05, -.05, .10))]
    k.col((0, 0, .45), (.8, .8, .9)); k.col((0, 0, 1.2), (.5, .5, .9)); k.save()
def sprigs(m, pts, r, n, seed, lights=True):
    q = random.Random(seed); P = [Vector(p) for p in pts]
    for i in range(n):
        t = q.random() * (len(P) - 1); j = int(t); c = P[j].lerp(P[min(j + 1, len(P) - 1)], t - j); d = Vector((q.gauss(0, 1), q.gauss(0, 1), q.gauss(0, 1))).normalized(); L = q.uniform(.7, 1.25) * r; e = c + d * L; s_ = d.cross(Vector((.3, .5, .8))).normalized() * .023; mt = 'EnamelGreen' if q.random() < .8 else Sn; m.quad([c - s_, c + s_, e], [(0, 0)] * 3, mt); m.quad([e, c + s_, c - s_], [(0, 0)] * 3, mt)
    if lights: [m.ball(P[0].lerp(P[-1], 0) * 0 + (lambda t: P[int(t)].lerp(P[min(int(t) + 1, len(P) - 1)], t - int(t)))(q.random() * (len(P) - 1)) + Vector((q.uniform(-r, r) * .7, -abs(q.uniform(.3, .9)) * r, q.uniform(-r, r) * .7)), .013, 'GlowBulb', 6, 4) for _ in range(int(n / 42))]
@prop
def Wreath():
    """0.7 m, red bow. Origin: middle, on the door."""
    k = Kit('Wreath', 'Grass', collider='none'); m = k.m; sprigs(m, [(.26 * math.cos(a), -.05, .26 * math.sin(a)) for a in [TAU * i / 24 for i in range(25)]], .105, 820, 1); [m.ball((.27 * math.cos(a), -.115, .27 * math.sin(a)), .021, 'EnamelRed', 8, 6) for a in (.3, .9, 1.9, 2.6, 3.6, 5.6)]; [m.cushion((s * .075, -.13, -.25), (.13, .05, .09), 'VelvetRed', .5, 5, R(s * 14, 'Y')) for s in (-1, 1)]; [m.cloth(lambda u, v, s=s: (s * (.02 + .06 * (1 - v)) + (u - .5) * .05, -.125 - .01 * math.sin(v * 8), -.26 - .24 * (1 - v)), 2, 5, 'VelvetRed', (.1, .3), True, .002) for s in (-1, 1)]; k.save()
@prop
def GarlandRail():
    """Green garland with lights, 2 m along X, sagging 12 cm: over doors, on rails and mantels."""
    k = Kit('GarlandRail', 'Grass', collider='none'); sprigs(k.m, [(-1 + 2 * i / 14, -.02, -.12 * (1 - (2 * i / 14 - 1) ** 2)) for i in range(15)], .10, 1000, 2); k.save()
@prop
def XmasTreeLights():
    """Two hundred warm bulbs on a wire round P_XmasTree, same origin."""
    k = Kit('XmasTreeLights', 'Glass', collider='none'); m = k.m; r = random.Random(3); P = []
    for i in range(200): t = i / 200; z = .75 + 5.6 * t; q = 2.45 * (1 - (z - .3) / 6.9) + .06; a = t * TAU * 11 + r.uniform(-.1, .1); p = Vector((q * math.cos(a), q * math.sin(a), z + r.uniform(-.07, .07))); P.append(p); m.lathe([(0, -.022), (.017, -.006), (.012, .016), (0, .024)], 'GlowBulb', 5, p)
    for a, b in zip(P, P[1:]): m.tube([a, a.lerp(b, .5) * .985 - Vector((0, 0, .03)), b], .0035, 'Rubber', 3, caps=False)
    k.save()
# ---------------------------------------------------------------- upstairs
@prop
def BedFourPoster():
    """2.1 x 2.3 m, 2.5 high: carved posts, tester with a valance, two curtains tied back, made bed that somebody has been in. Head at the wall (origin side)."""
    k = Kit('BedFourPoster', 'Wood', sharp=70); m = k.m; W, L = 1.86, 2.16; cl = 'VelvetBlue'; X = W / 2; ys = (-.06, -.06 - L)
    for x in (-X, X):
        for y in ys: m.box((x, y, .30), (.11, .11, .60), MA, .008); m.lathe([(.045, .60), (.058, .63), (.040, .68), (.050, .80), (.034, .88), (.040, 1.4), (.030, 2.02), (.046, 2.08), (.032, 2.13), (.045, 2.20), (.045, 2.30)], MA, 14, (x, y, 0), flutes=8, flute=.004); m.lathe([(0, 0), (.035, 0), (.05, .04), (.02, .09), (0, .16)], G, 12, (x, y, 2.42))
    c = (ys[0] + ys[1]) / 2; [m.box((x, c, .34), (.05, L, .18), MA, .006) for x in (-X, X)]; m.box((0, ys[1], .36), (W, .05, .26), MA, .006); m.box((0, ys[0] + .01, .95), (W, .05, 1.10), MA, .008); panel(m, (0, ys[0] - .016, 1.06), 1.50, .70, MA, face=FL); seal(m, (0, ys[0] - .026, 1.12), .15, rim=G); ring4(m, W + .10, L + .10, 2.30, grow(CORNICE, 1.9), MA, (0, c)); m.box((0, c, 2.32), (W + .06, L + .06, .03), 'LinenWhite', 0)
    m.cushion((0, c - .02, .53), (W - .10, L - .10, .24), 'LinenWhite', .15, 8, flat=True); [m.cushion((s * .42, -.34, .74), (.74, .46, .20), 'LinenWhite', .55, 8, R(12, 'X') @ R(s * 5)) for s in (-1, 1)]
    def quilt(u, v): x, y = (u - .5) * (W + .36), -.72 - (1 - v) * 1.60; ov = max(0, abs(x) - W / 2 + .06); fold = .16 * math.exp(-((u - .30) ** 2 + (v - .84) ** 2) / .02); return (math.copysign(min(abs(x), W / 2 - .02 + .10 * (ov > 0)), x) if ov else x, y + .05 * math.sin(u * 9) * v, .67 + .022 * math.sin(u * 13 + v * 6) + .02 * math.sin(v * 17) + fold - ov * 1.55 + .05 * smooth(.9, 1, v))
    m.cloth(quilt, 30, 20, 'SilkBlueGold', (2.2, 1.7), True, .012)
    def val(P0, P1): d = Vector(P1) - Vector(P0); n = int(d.length / .055); no = Vector((d.y, -d.x, 0)).normalized(); m.cloth(lambda u, v: Vector(P0) + d * u + no * (.02 + .012 * math.sin(u * d.length * 26)) + Vector((0, 0, -.30 * (1 - v) - .05 * abs(math.sin(u * d.length * 6.0)) * (1 - v))), n, 3, cl, (d.length, .3), True, .004)
    z = 2.36; val((-X - .05, ys[1] - .05, z), (X + .05, ys[1] - .05, z)); val((X + .05, ys[1] - .05, z), (X + .05, ys[0], z)); val((-X - .05, ys[0], z), (-X - .05, ys[1] - .05, z))
    for x, y in ((-X, ys[0] - .10), (X, ys[0] - .10), (-X, ys[1] + .08), (X, ys[1] + .08)): s = 1 if x > 0 else -1; e = -1 if y > c else 1; m.cloth(lambda u, v, x=x, y=y, s=s, e=e: (x + s * (.050 + .030 * math.sin(u * TAU * 4)), y + e * (u if s * e > 0 else 1 - u) * (.13 + .30 * abs(v - .36) ** 1.2), .10 + 2.14 * v), 20, 10, cl, (.9, 2.2), True, .005); m.tube([(x + s * .02, y - .02 * e, .93), (x + s * .10, y + e * .06, .90), (x + s * .03, y + e * .16, .95)], .012, 'VelvetGold', 6)
    k.col((0, c, .36), (W + .1, L + .1, .72)); k.col((0, ys[0], 1.0), (W, .1, 1.3)); [k.col((x, y, 1.2), (.11, .11, 2.4)) for x in (-X, X) for y in ys]; k.save()
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
@prop
def DollsHouse():
    """The house as a toy, 1.45 wide, on its table; behind one window a light burns."""
    k = Kit('DollsHouse', 'Wood'); m = k.m; h = Mesh(); house(h); m.add(h, T((0, -.30, .72)) @ S(1.9)); m.box((0, -.30, .455), (1.52, .56, .04), MA, .008); [m.leg((x, y, 0), .44, MA, .030, 'turned', 10) for x in (-.70, .70) for y in (-.08, -.52)]; m.box((-.0, -.30 - .075 * 1.9 - .0035, .72 + .073 * 1.9), (.026, .002, .044), 'GlowBulb', 0); k.col((0, -.30, .24), (1.5, .56, .48)); k.col((0, -.30, .72), (1.45, .46, .56)); k.save()
@prop
def Cot():
    """Old iron cot with a net, 1.2 m."""
    k = Kit('Cot', 'Metal', sharp=70); m = k.m; W = 'WhitePaint'; [m.tube([(x, y, .06), (x, y, 1.02)], .014, W, 7) or m.ball((x, y, 1.03), .022, BR, 8, 6) or m.ball((x, y, .035), .034, 'Rubber', 8, 6) for x in (-.58, .58) for y in (-.31, .31)]
    for z in (.42, .92): [m.tube([(-.58, y, z), (.58, y, z)], .010, W, 6) for y in (-.31, .31)]; [m.tube([(x, -.31, z), (x, .31, z)], .010, W, 6) for x in (-.58, .58)]
    [m.tube([(-.50 + .0835 * i, y, .42), (-.50 + .0835 * i, y, .92)], .0045, W, 5) for i in range(13) for y in (-.31, .31)]; [m.tube([(x, -.22 + .088 * i, .42), (x, -.22 + .088 * i, .92)], .0045, W, 5) for i in range(6) for x in (-.58, .58)]; m.cushion((0, 0, .50), (1.12, .60, .11), 'LinenWhite', .2, 6, flat=True); m.cushion((-.38, 0, .58), (.26, .40, .09), 'LinenWhite', .5, 6); m.tube([(-.58, 0, .9), (-.64, 0, 1.4), (-.45, 0, 1.78), (-.18, 0, 1.76)], .010, W, 7)
    m.cloth(lambda u, v: (-.18 + (.03 + (.52 + .06 * math.sin(u * TAU * 7)) * (1 - v) ** .8) * math.cos(u * TAU) * 1.0, (.03 + (.36 + .05 * math.sin(u * TAU * 7)) * (1 - v) ** .8) * math.sin(u * TAU), 1.77 - .92 * (1 - v)), 60, 8, 'Net', (2, 1)); k.col((0, 0, .5), (1.2, .66, 1.0)); k.save()
@prop
def ScreenFolding():
    """Three painted leaves, 1.7 high."""
    k = Kit('ScreenFolding', 'Wood'); m = k.m
    for i, a in enumerate((28, -30, 24)):
        x = -.56 + .54 * i; g = Mesh(); [g.box((s * .27, 0, .85), (.035, .028, 1.70), WD, .004) for s in (-1, 1)]; [g.box((0, 0, z), (.52, .026, .045), WD, .004) for z in (.10, .72, 1.68)]; g.box((0, 0, 1.20), (.51, .010, .92), 'WallpaperBedroom', 0); g.box((0, 0, .41), (.51, .010, .58), 'SilkGold', 0); m.add(g, T((x, .06 * (-1) ** i, 0)) @ R(a))
    k.col((0, 0, .85), (1.6, .30, 1.7)); k.save()
@prop
def TrunkOld():
    k = Kit('TrunkOld', 'Wood'); m = k.m; m.box((0, 0, .22), (.95, .50, .42), 'LeatherOxblood', .010); g = Mesh(); g.lathe([(0, 0), (.25, 0), (.25, .95), (0, .95)], 'LeatherOxblood', 24); m.add(g, T((-.475, 0, .43)) @ S(1, 1, .62) @ R(90, 'Y')); [m.box((x, 0, .22), (.045, .515, .44), WD, .004) or m.add(_band(), T((x, 0, .43))) for x in (-.33, 0, .33)]; m.box((0, -.255, .40), (.10, .014, .12), BR, .003); [m.box((x, -.253, .40), (.05, .010, .08), BR, .002) for x in (-.33, .33)]; [m.tube([(s * .48, -.09, .30), (s * .52, -.05, .26), (s * .52, .05, .26), (s * .48, .09, .30)], .011, 'LeatherBlack', 6) for s in (-1, 1)]; k.col((0, 0, .29), (.96, .52, .58)); k.save()
def _band(): g = Mesh(); [g.box((0, .256 * math.cos(a), .256 * .62 * math.sin(a)), (.045, .070, .010), WD, .001, None) for a in ()]; g.tube([(0, .254 * math.cos(math.pi * i / 14), .254 * .62 * math.sin(math.pi * i / 14)) for i in range(15)], .012, WD, 6); return g
@prop
def DressingTable():
    """With a tilting mirror, bottles and a hair brush, 1.15 wide."""
    k = Kit('DressingTable', 'Wood'); m = k.m; m.box((0, -.25, .74), (1.15, .48, .035), FL, .008); m.box((0, -.25, .655), (1.08, .43, .135), MA, .005); [m.leg((x, y, 0), .59, MA, .024, 'taper', 8) for x in (-.50, .50) for y in (-.07, -.43)]; [panel(m, (x, -.4655, .655), .32, .10, MA, None, .012, .006, face=FL) or m.ball((x, -.485, .655), .012, BR, 8, 6) for x in (-.35, 0, .35)]
    [m.box((s * .31, -.10, .99), (.03, .04, .48), MA, .005) or m.ball((s * .31, -.10, 1.25), .022, BR, 8, 6) for s in (-1, 1)]; g = Mesh(); g.lathe([(.245, 0), (.285, .0), (.285, .02), (.265, .030), (.245, .018)], MA, 36, M=R(90, 'X')); disc(g, (0, -.012, 0), .247, 'MirrorOld'); g.lathe([(0, -.004), (.28, -.004)][::-1], WD, 36, M=R(90, 'X')); m.add(g, T((0, -.10, 1.08)) @ S(1, 1, 1.22) @ R(-9, 'X')); r = random.Random(4)
    for i in range(6): x = -.42 + .11 * i if i < 3 else .14 + .11 * (i - 2); h = r.uniform(.06, .14); m.lathe([(.024, 0), (.028, h * .3), (.022, h * .65), (.008, h * .75), (.008, h * .9)], ('GlassClear', 'EnamelGreen', 'VelvetBlue', 'Porcelain')[i % 4], 12, (x, -.24 - .05 * (i % 2), .758)); m.ball((x, -.24 - .05 * (i % 2), .758 + h * .98), .012, BR, 8, 5)
    m.cushion((-.05, -.36, .772), (.20, .065, .028), 'Silver', .4, 5); k.col((0, -.25, .38), (1.12, .46, .76)); k.col((0, -.12, 1.08), (.66, .10, .64)); k.save()
# ---------------------------------------------------------------- pantry
@prop
def ServingTrolley():
    """Brass trolley with covered dishes, 0.95 long."""
    k = Kit('ServingTrolley', 'Metal'); m = k.m; [m.tube([(x, y, .06), (x, y, .88)], .011, BR, 8) or m.lathe([(0, -.012), (.05, -.012), (.05, .012), (0, .012)], 'Rubber', 14, M=T((x, y, .05)) @ R(90, 'X')) for x in (-.44, .44) for y in (-.24, .24)]
    for z in (.30, .80): m.box((0, 0, z), (.92, .50, .014), 'Silver', .002); [m.tube([(-.44, y, z + .07), (.44, y, z + .07)], .006, BR, 6) for y in (-.24, .24)]
    cloche(m, (-.20, 0, .807), .17); cloche(m, (.23, .02, .807), .13); m.lathe([(.0, 0), (.12, .004), (.13, .012), (.0, .008)], 'Porcelain', 18, (.10, 0, .307)); [m.lathe([(.05, .010 * i), (.115, .010 * i + .012), (.115, .010 * i + .015), (.05, .010 * i + .004)], 'Porcelain', 18, (.10, 0, .312)) for i in range(7)]; [bottle(m, (x, y, .307), c) for x, y, c in ((-.30, -.08, 'EnamelGreen'), (-.21, .08, 'GlassBlack'), (-.34, .10, 'EnamelGreen'))]; m.tube([(-.44, -.24, .88), (-.55, -.20, .93), (-.55, .20, .93), (-.44, .24, .88)], .012, BR, 7); k.col((0, 0, .46), (.95, .52, .92)); k.save()
def cloche(m, at, r): m.lathe([(0, 0), (r * 1.18, 0), (r * 1.2, .008), (r, .012), (r, .02), (r * .97, r * .55), (r * .72, r * .92), (r * .3, r * 1.10), (0, r * 1.13)], 'Silver', 26, at); m.lathe([(.008, 0), (.006, .02), (.016, .032), (.012, .046), (0, .05)], 'Silver', 10, (at[0], at[1], at[2] + r * 1.12))
def bottle(m, at, c): m.lathe([(0, .004), (.036, 0), (.038, .01), (.038, .19), (.028, .225), (.0145, .245), (.0135, .31), (.016, .312), (.016, .322), (0, .323)], c, 14, at); m.lathe([(.0385, .06), (.0385, .14)], 'PaperOld', 14, at)
@prop
def Cloche(): k = Kit('Cloche', 'Metal', collider='none'); cloche(k.m, (0, 0, 0), .16); k.save()
@prop
def PlateStacks():
    """Porcelain with gold rims in piles, some broken: on a shelf or table, 0.75 wide."""
    k = Kit('PlateStacks', 'Glass', collider='none'); m = k.m; r = random.Random(6)
    for x, y, n in ((-.25, 0, 14), (.02, .05, 9), (.26, -.03, 18)):
        for i in range(n): m.add(_plate(), T((x + r.uniform(-.004, .004), y + r.uniform(-.004, .004), .0085 * i)))
    for i in range(9): w = r.uniform(.02, .06); g = Mesh(); g.plate([(0, 0), (w, .01), (w * .8, w), (.1 * w, w * .7)], 0, .004, 'Porcelain'); m.add(g, T((r.uniform(-.1, .2), -.18 + r.uniform(-.04, .04), .002)) @ R(r.uniform(0, 360)))
    k.save()
def _plate(): g = Mesh(); g.lathe([(0, .001), (.075, 0), (.118, .012)], 'Porcelain', 18, M=S(1, 1, 1)); g.lathe([(.118, .012), (.124, .0145), (.122, .016)], G, 18); g.lathe([(.122, .016), (.078, .005), (0, .004)], 'Porcelain', 18); return g
@prop
def Bottles():
    k = Kit('Bottles', 'Glass', collider='none'); r = random.Random(8); [bottle(k.m, (-.22 + .11 * (i % 5) + r.uniform(-.01, .01), .05 - .10 * (i // 5), 0), ('EnamelGreen', 'GlassBlack', 'EnamelGreen', 'LeatherOxblood')[i % 4]) for i in range(9)]; k.save()
@prop
def RangeStove():
    """Cast-iron range of the pantry, 1.6 wide, with copper pots."""
    k = Kit('RangeStove', 'Metal'); m = k.m; I = 'Iron'; m.box((0, -.35, .47), (1.6, .68, .78), I, .010); m.box((0, -.35, .88), (1.66, .74, .045), I, .010); [m.leg((x, y, 0), .10, I, .04, 'taper', 8) for x in (-.72, .72) for y in (-.08, -.62)]; m.box((0, -.03, 1.2), (1.6, .05, .60), I, .006); m.box((0, -.13, 1.42), (1.6, .24, .03), I, .006)
    for x, w in ((-.48, .52), (.10, .52), (.60, .34)): m.box((x, -.70, .56), (w, .03, .40), I, .010); m.box((x, -.72, .30), (w, .03, .08), I, .008); m.tube([(x - w * .32, -.735, .73), (x + w * .32, -.735, .73)], .010, BR, 7)
    m.tube([(-.82, -.76, .84), (.82, -.76, .84)], .013, BR, 8); [m.lathe([(0, .006), (.12, .006), (.125, 0)][::-1], 'Charcoal', 20, (x, y, .9025)) for x in (-.5, 0, .5) for y in (-.22, -.52)]
    def pot(x, y, r, h): m.lathe([(0, 0), (r, 0), (r * 1.02, .01), (r * 1.02, h), (r * 1.05, h + .006), (r * .97, h), (r * .97, .02), (0, .015)], 'Bronze', 22, (x, y, .908)); m.tube([(x + r, y, .908 + h * .8), (x + r + .20, y - .05, .908 + h * .9)], .009, I, 6)
    pot(-.5, -.52, .13, .15); pot(0, -.22, .16, .20); pot(.48, -.50, .10, .11); m.lathe([(0, 0), (.09, 0), (.10, .03), (.08, .09), (.03, .12), (0, .125)], 'Bronze', 18, (.5, -.2, .908)); k.col((0, -.36, .45), (1.64, .72, .90)); k.col((0, -.08, 1.2), (1.6, .2, .6)); k.save()
for n in [n for n in ALL if n.startswith('Quest_')]: del ALL[n]
if __name__ == '__main__': main()
