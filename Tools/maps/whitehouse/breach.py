"""Shell holes in the walls: what one sees in the thickness of a wall that was hit. Painted stone facing, three rows of brick with their bond, laths and plaster of the room behind, a beam; and the heap that came down.   Blender ... -P Tools/maps/whitehouse/breach.py [-- Name ...]
The wall itself (BuildWhiteHouse.Breach.cs) wears the map's own paint and light, so each hole also writes skin.json: the two faces of the wall round the hole as triangles, whose edges are the edges of this kit.
Front (-Y) = outside, y = 0 the middle of a wall 0.4 thick, z = 0 the middle of the hole."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import random
from mathutils.geometry import delaunay_2d_cdt, intersect_point_tri_2d
BR, MO, LW, SN = 'BrickBare', 'PlasterGrey', 'LathWood', 'Snow'; COURSE, LONG, HIGH, ROW = .072, .222, .061, .088; ROWS = (-.113, -.023, .067); FACE = .2
def inside(p, poly):
    c = False; x, y = p
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        if (y0 > y) != (y1 > y) and x < (x1 - x0) * (y - y0) / (y1 - y0) + x0: c = not c
    return c
def jag(poly, r, amp, cuts):
    """Broken edge: every side of the outline bent again and again, as plaster and stone break (straight for a hand, then a corner)."""
    for _ in range(cuts):
        o = []
        for a, b in zip(poly, poly[1:] + poly[:1]): d = Vector(b) - Vector(a); m = Vector(a) + d * r.uniform(.32, .68) + Vector((d.y, -d.x)) * r.gauss(0, amp); o += [tuple(a), tuple(m)]
        poly = o; amp *= .8
    return poly
def about(poly, f): c = Vector((sum(p[0] for p in poly), sum(p[1] for p in poly))) / len(poly); return [tuple(c + (Vector(p) - c) * f) for p in poly]
def cracks(poly, r, starts, box):
    """Thin wedges that run on from the edge into the wall."""
    n = len(poly); o = []; at = {min(range(n), key=lambda i: (Vector(poly[i]) - Vector(s)).length): (Vector(e) - Vector(s)) for s, e in starts}
    for i, p in enumerate(poly):
        if i not in at: o.append(p); continue
        d = at[i]; u = d.normalized(); w = Vector((u.y, -u.x)); q = Vector(p); m1 = q + d * .4 + w * r.uniform(-.05, .05); m2 = q + d * .72 + w * r.uniform(-.07, .07); s = 1 if sum((poly[k][0] - poly[k - 1][0]) * (poly[k][1] + poly[k - 1][1]) for k in range(n)) < 0 else -1; w = w * -s
        o += [tuple(q - w * .016), tuple(m1 - w * .010), tuple(m2 - w * .006), tuple(q + d), tuple(m2 + w * .006), tuple(m1 + w * .010), tuple(q + w * .016)]
    return [(max(box[0] + .01, min(box[1] - .01, x)), max(box[2] + .01, min(box[3] - .01, y))) for x, y in o]
def skin(poly, box):
    x0, x1, y0, y1 = box; V = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)] + poly; n = len(poly); E = [(0, 1), (1, 2), (2, 3), (3, 0)] + [(4 + i, 4 + (i + 1) % n) for i in range(n)]; v, _, f, *_ = delaunay_2d_cdt([Vector(p) for p in V], E, [], 0, 1e-6); P = [tuple(p) for p in v]
    T_ = [t for t in f if not inside(tuple(sum(P[i][k] for i in t) / 3 for k in (0, 1)), poly)]; return dict(x0=x0, x1=x1, y0=y0, y1=y1, v=[round(c, 4) for p in P for c in p], t=[i for t in T_ for i in t])
def slope(m, poly, y0, y1, into, mat, r, rows=3, rough=.012):
    """The broken edge of a layer between y0 (its face) and y1: it runs a little towards the hole. poly counter-clockwise seen from the front."""
    n = len(poly); N = []
    for i in range(n): a, b, c = (Vector(poly[k % n]) for k in (i - 1, i, i + 1)); d = ((b - a).normalized() + (c - b).normalized()); d = d.normalized() if d.length > 1e-4 else (c - b).normalized(); N.append(Vector((-d.y, d.x)))
    R_ = [[(x, y0, z) for x, z in poly]]
    for k in range(1, rows + 1): t = k / rows; R_.append([(p[0] + q.x * (into * t + r.uniform(-rough, rough)), y0 + (y1 - y0) * t + r.uniform(-.4, .4) * abs(y1 - y0) / rows * (k < rows), p[1] + q.y * (into * t + r.uniform(-rough, rough))) for p, q in zip(poly, N)])
    L = [0]
    for i in range(n): L.append(L[-1] + (Vector(poly[(i + 1) % n]) - Vector(poly[i])).length)
    for A, B, k in zip(R_, R_[1:], range(rows)):
        for i in range(n): j = (i + 1) % n; q = [A[i], A[j], B[j], B[i]]; q = q if y1 > y0 else q[::-1]; u = [(L[i], k * .03), (L[i + 1], k * .03), (L[i + 1], k * .03 + .03), (L[i], k * .03 + .03)]; m.quad(q, u if y1 > y0 else u[::-1], mat)
def face(m, r, x0, x1, z0, y, back, h=HIGH):
    """A brick inside the bond: only its face and the rounded rim, seen from the front or (back) from the room."""
    c, d = .005, .009; s = -1 if back else 1; z1 = z0 + h; A = [(x0, y + d * s, z0), (x1, y + d * s, z0), (x1, y + d * s, z1), (x0, y + d * s, z1)]; B = [(x0 + c, y, z0 + c), (x1 - c, y, z0 + c), (x1 - c, y, z1 - c), (x0 + c, y, z1 - c)]; du, dv = r.random(), r.random(); f = lambda q: m.quad(q[::-1] if back else q, [(p[0] + du, p[2] + dv + (p[1] - y)) for p in (q[::-1] if back else q)], BR); f(B); [f([A[i], A[(i + 1) % 4], B[(i + 1) % 4], B[i]]) for i in range(4)]
def brick(m, r, x0, x1, z0, y0, y1, bl=False, br=False, M=None, mat=BR, h=HIGH, back=False):
    """One brick. bl, br: broken off at this end. back: its rounded edges are on the side of the room."""
    c = .005; z1 = z0 + h; sec = [(y0, z0), (y0, z1), (y1 - c, z1), (y1, z1 - c), (y1, z0 + c), (y1 - c, z0)] if back else [(y0, z0 + c), (y0, z1 - c), (y0 + c, z1), (y1, z1), (y1, z0), (y0 + c, z0)]; du, dv = r.random(), r.random(); g = Mesh(); al = [0]; n = len(sec)
    for (a, b), (p, q) in zip(sec, sec[1:] + sec[:1]): al.append(al[-1] + math.hypot(a - p, b - q))
    E = []
    for x, broken, s in ((x0, bl, -1), (x1, br, 1)): E.append([(x + (r.uniform(-.022, .016) * s if broken else 0), a, b) for a, b in sec])
    for i in range(n): j = (i + 1) % n; g.quad([E[0][j], E[0][i], E[1][i], E[1][j]], [(E[0][j][0] + du, al[i + 1] + dv), (E[0][i][0] + du, al[i] + dv), (E[1][i][0] + du, al[i] + dv), (E[1][j][0] + du, al[i + 1] + dv)], mat)
    for e, broken, s in ((E[0], bl, -1), (E[1], br, 1)):
        mid = Vector((sum(p[0] for p in e) / n + (r.uniform(-.026, .012) * s if broken else 0), (y0 + y1) / 2, (z0 + z1) / 2))
        for i in range(n): j = (i + 1) % n; q = [mid, e[i], e[j]] if s < 0 else [mid, e[j], e[i]]; g.quad(q, [(p[1] + du, p[2] + dv) for p in q], mat)
    m.add(g, M or Matrix.Identity(4))
def loose(m, r, at, mat=BR, size=None, tilt=25):
    """A brick or a piece of one, lying as it fell."""
    w = r.choice((1, 1, .7, .5, .45, .3)) * .21; g = Mesh(); brick(g, r, -w / 2, w / 2, -HIGH / 2, -.05, .05, w < .2 and r.random() < .6, w < .2, mat=mat); m.add(g, T(at) @ R(r.uniform(0, 360)) @ R(r.gauss(0, tilt), 'X') @ R(r.gauss(0, tilt), 'Y'))
def chunk(m, r, at, s, t=.07, tilt=22, paint='WhiteStone', yaw=None, M=None):
    """A piece of the facing: painted on one side, raw at the edges."""
    n = r.randint(5, 7); o = [(s * r.uniform(.62, 1) * math.cos(TAU * i / n + r.uniform(-.25, .25)), s * r.uniform(.5, .9) * math.sin(TAU * i / n + r.uniform(-.25, .25))) for i in range(n)]; o = jag(o, r, .10, 1); g = Mesh(); k = len(o); b = [(x * .86 + r.uniform(-.015, .015), y * .86 + r.uniform(-.015, .015)) for x, y in o]; f = r.random() * 2
    for i in range(k): j = (i + 1) % k; g.quad([(0, 0, t), (*o[i], t), (*o[j], t)], [(f, f), (o[i][0] + f, o[i][1] + f), (o[j][0] + f, o[j][1] + f)], paint if r else MO); g.quad([(*b[i], 0), (*b[j], 0), (*o[j], t), (*o[i], t)], [(i * .1, 0), (i * .1 + .1, 0), (i * .1 + .1, .1), (i * .1, .1)], MO); g.quad([(0, 0, -.01), (*b[j], 0), (*b[i], 0)], [(0, 0), b[j], b[i]], MO)
    m.add(g, M or T(at) @ R(r.uniform(0, 360) if yaw is None else yaw) @ R(r.gauss(0, tilt), 'X') @ R(r.gauss(0, tilt), 'Y') @ (R(180, 'X') if r.random() < .4 else Matrix.Identity(4)))
def stick(m, r, a, b, w, h, mat=LW, s0=True, s1=True, long=.12, up=(0, 0, 1), n=(3, 2)):
    """A beam or a lath torn off: a bundle whose ends stand out as splinters."""
    a, b = Vector(a), Vector(b); d = (b - a); L = d.length; d.normalize(); x = d.cross(Vector(up)).normalized(); z = x.cross(d); g = Mesh(); du = r.random(); P = lambda t, u, v: a + d * t + x * u + z * v
    A, B = (long * .5 if s0 else 0), L - (long * .5 if s1 else 0); C = [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]; al = [0, w, w + h, 2 * w + h, 2 * (w + h)]
    for i in range(4): j = (i + 1) % 4; g.quad([P(A, *C[i]), P(A, *C[j]), P(B, *C[j]), P(B, *C[i])], [(A + du, al[i]), (A + du, al[i + 1]), (B + du, al[i + 1]), (B + du, al[i])], mat)
    for t, s, torn in ((A, -1, s0), (B, 1, s1)):
        if not torn: q = [P(t, *c) for c in C]; g.quad(q if s < 0 else q[::-1], C if s < 0 else C[::-1], mat); continue
        for i in range(n[0]):
            for j in range(n[1]):
                u0, u1, v0, v1 = -w / 2 + w * i / n[0], -w / 2 + w * (i + 1) / n[0], -h / 2 + h * j / n[1], -h / 2 + h * (j + 1) / n[1]; tip = P(t + s * long * r.uniform(.15, 1.5), r.uniform(u0, u1), r.uniform(v0, v1)); K = [P(t, u0, v0), P(t, u1, v0), P(t, u1, v1), P(t, u0, v1)]
                for e in range(4): f = (e + 1) % 4; q = [K[e], K[f], tip]; q = q if s > 0 else q[::-1]; g.quad(q, [(p.dot(d) + du, p.dot(x) + p.dot(z)) for p in q], mat)
    m.add(g)
def hole(name, seed, gone, bare, room, box, rbox, beam, crack):
    """gone: outline of the hole in the brick, bare: where the facing has come off outside, room: where the plaster has come off inside; all counter-clockwise seen from outside, in metres."""
    r = random.Random(seed); k = Kit(name, 'Concrete', collider='none', lods=3, sharp=32); m = k.m; clip = lambda p, b: [(max(b[0] + .012, min(b[1] - .012, x)), max(b[2] + .012, min(b[3] - .012, y))) for x, y in p]
    out = cracks(jag(bare, r, .13, 2), r, crack, box); inn = clip(jag(room, r, .15, 2), rbox); rim = [jag(about(gone, f), r, .10, 2) for f in (1.0, .955, 1.03)]
    slope(m, out, -FACE, ROWS[0] - .004, .030, MO, r); slope(m, inn, FACE, .160, .018, MO, r, 2, .008)
    # ---- the three rows of brick, each broken along its own line
    def there(w, i, j):
        x = i * LONG + (j % 2) * LONG / 2 + w * .067; z = j * COURSE; h = random.Random(i * 7919 + j * 104729 + w * 31 + seed); return not inside((x + LONG / 2 + h.gauss(0, .035), z + COURSE / 2 + h.gauss(0, .016)), rim[w])
    big = [about(out, 1.05), about(rim[0], 1.10), about(inn, 1.05)]; low = {}
    for w in range(3):
        for j in range(int(-2.0 / COURSE), int(2.0 / COURSE)):
            for i in range(-10, 10):
                x = i * LONG + (j % 2) * LONG / 2 + w * .067; z = j * COURSE
                if not there(w, i, j): continue
                if not (box[0] - .05 < x + .1 < box[1] + .05): continue
                q = [(x, z), (x + LONG, z), (x + LONG, z + COURSE), (x, z + COURSE)]
                if not any(inside(p, big[w]) for p in q): continue
                L, R__ = there(w, i - 1, j), there(w, i + 1, j); s = j % 2; ab = [there(w, i + a, j + 1) for a in ((0, 1) if s else (-1, 0))]; be = [there(w, i + a, j - 1) for a in ((0, 1) if s else (-1, 0))]; edge = not (L and R__ and all(ab) and all(be)); h = random.Random(i * 53 + j * 977 + w * 5 + seed); xa, xb = x + .005, x + LONG - .005; bl = br = False
                if edge and h.random() < .13 and not (L and R__): continue
                if edge and not L and h.random() < .62: xa += h.uniform(.02, .11); bl = True
                if edge and not R__ and h.random() < .62 and not bl: xb -= h.uniform(.02, .11); br = True
                y0 = ROWS[w]; y1 = y0 + ROW; mv = Matrix.Identity(4)
                if edge and h.random() < .55: c = Vector(((xa + xb) / 2, (y0 + y1) / 2, z + COURSE / 2)); mv = T((h.gauss(0, .006), h.gauss(-.004, .016), h.uniform(-.012, 0) if not any(be) else h.uniform(0, .006))) @ T(c) @ R(h.gauss(0, 4)) @ R(h.gauss(0, 2.4), 'X') @ R(h.gauss(0, 3), 'Y') @ T(-c)
                if edge: brick(m, h, xa, xb, z + .005, y0, y1, bl, br, mv, back=w == 2)
                else: face(m, h, xa, xb, z + .005, y1 if w == 2 else y0, w == 2)
                if not any(ab): low.setdefault((w, round((xa + xb) / 2 / .1)), []).append(z + COURSE)
                # mortar behind the faces and between the rows
                a, b, y2, y3 = xa - (.006 if L else -.012), xb + (.006 if R__ else -.012), y0 + .007, y1 - .007 + (.012 if w < 2 else 0); m.box(((a + b) / 2, (y2 + y3) / 2, z + COURSE / 2), (b - a, y3 - y2, COURSE + .001), MO, 0, skip=tuple(e for e, hid in (((0, -1), L), ((0, 1), R__), ((2, -1), all(be)), ((2, 1), all(ab)), ((1, 1), w < 2 and not edge), ((1, -1), w == 2 and not edge)) if hid))
    # ---- laths and what carried them, on the side of the room
    zs = [p[1] for p in inn]; z = min(zs) + .02
    for x in (box[0] + .35, -.42, .38, box[1] - .22):
        zz = [t * .05 for t in range(-40, 40) if inside((x, t * .05), inn)]; run = [t for t in zz if not inside((x, t), about(rim[2], .97))]
        for lo, hi in ((min(run, default=0), max([t for t in run if t < 0], default=0)), (min([t for t in run if t > 0], default=0), max(run, default=0))):
            if hi - lo > .15: stick(m, r, (x, .166, lo - .05), (x + r.gauss(0, .01), .166, hi + r.uniform(-.02, .16) * (1 if hi < 0 else -1) * .5), .045, .016, s0=hi > 0, s1=hi < 0, up=(0, 1, 0), long=.10)
    while z < max(zs) - .02:
        xs = [t * .04 for t in range(-50, 50) if inside((t * .04, z), inn)]
        if xs:
            hx = [x for x in xs if inside((x, z), rim[2])]
            for s, e in (((min(xs) - .04, min(hx)) if hx else (min(xs) - .04, max(xs) + .04)), ((max(hx), max(xs) + .04) if hx else None)) if hx else ((min(xs) - .04, max(xs) + .04),):
                if r.random() < .16 or e - s < .05: continue
                left = hx and e < 0 or hx and s == min(xs) - .04; reach = abs(r.gauss(0, .075)) + (r.uniform(.12, .42) if r.random() < .20 else 0) if hx else 0; a = s if left or not hx else s - reach; b = e + reach if left else e
                drop = r.uniform(-.015, .015) if r.random() < .72 else r.uniform(-.9, -.15) * min(.4, b - a); stick(m, r, (a, .181 + r.uniform(-.003, .003), z + (0 if left or not hx else drop)), (b, .181 + (abs(drop) * .3 if reach else 0), z + (drop if left else 0)), .032, .007, s0=bool(hx) and not left, s1=bool(hx) and bool(left), up=(0, 1, 0), long=min(.045, .3 * (b - a)), n=(2, 1))
        z += .049 + r.uniform(-.002, .003)
    # ---- a beam across, stones, dust and snow on the ledge
    [stick(m, r, a, b, w, h, 'BarkWood', long=l, n=(4, 3), s0=e) for a, b, w, h, l, e in beam]
    top = lambda x, w: max((t for (v, q), l in low.items() if v == w and abs(q * .1 - x) < .08 for t in l if t < .1), default=None)
    X = [x for x in (i * .05 for i in range(-40, 41)) if top(x, 0) is not None and top(x, 0) < -.35]; r2 = random.Random(seed + 5)
    for _ in range(30): x = r2.choice(X); v = r2.choice((0, 1, 1, 2)); t = top(x, v); t is not None and t < -.2 and loose(m, r2, (x + r2.uniform(-.04, .04), ROWS[v] + .044 + r2.uniform(-.03, .03), t + .03 + r2.uniform(0, .06)), tilt=16)
    for _ in range(4): x = r2.choice(X); t = top(x, 1); t is not None and t < -.3 and chunk(m, r2, (x, .03, t + .05), r2.uniform(.07, .12), .05)
    ph = [r2.uniform(0, 6) for _ in range(3)]
    def ledge(poly, x): c = [z0 + (z1 - z0) * (x - x0) / (x1 - x0) for (x0, z0), (x1, z1) in zip(poly, poly[1:] + poly[:1]) if (x0 > x) != (x1 > x)]; return min(c) if c else None
    for mat, ya, yb, lift, wide in ((MO, -.11, .15, .028, .035), (SN, -.205, -.06, .046, .030)):
        P_ = out if mat == SN else about(rim[0], 1.0); S_ = [(x * .04, ledge(P_, x * .04)) for x in range(-45, 45)]; S_ = [(x, z) for x, z in S_ if z is not None and z < -.3]
        for (xa, za), (xb, zb) in zip(S_, S_[1:]):
            if xb - xa > .06 or abs(zb - za) > .075: continue
            def P(x, z, t): y = ya + (yb - ya) * t; n = .5 + .5 * math.sin(x * 9 + ph[0]) * math.sin(x * 23 + ph[1] + t * 3); return (x, y, z - .012 + lift * (1 - (2 * t - 1) ** 2) ** .6 * (.45 + .75 * n))
            for q in range(5): t0, t1 = q / 5, (q + 1) / 5; c = [P(xa, za, t0), P(xb, zb, t0), P(xb, zb, t1), P(xa, za, t1)]; m.quad(c, [(p[0], p[1]) for p in c], mat, True)
    k.save(); json.dump(dict(outer=skin(out, box), inner=skin(inn, rbox)), open(HOME + f'Props/{name}/skin.json', 'w'))
@prop
def ShellHoleBed():
    """Upstairs, south front, over the lawn: the facing has gone far down to the left and hardly at all on the right, where the pilaster stands."""
    hole('ShellHoleBed', 5,
         gone=[(.80, -.12), (.98, .26), (.72, .50), (.84, .84), (.50, .98), (.30, 1.24), (-.10, 1.12), (-.24, .80), (-.60, .92), (-.94, .56), (-.74, .20), (-1.08, -.08), (-1.0, -.50), (-.60, -.64), (-.50, -1.06), (.0, -1.02), (.20, -.76), (.58, -.90), (.62, -.50)],
         bare=[(.86, -.12), (1.06, .27), (.82, .52), (.92, .88), (.58, 1.06), (.36, 1.32), (-.16, 1.24), (-.34, .98), (-.62, 1.12), (-1.04, .78), (-1.0, .40), (-1.38, .22), (-1.28, -.20), (-1.62, -.52), (-1.40, -.88), (-1.55, -1.30), (-1.10, -1.44), (-.90, -1.76), (-.40, -1.62), (-.18, -1.26), (.20, -.98), (.64, -1.06), (.74, -.56)],
         room=[(1.12, .0), (1.30, .56), (1.02, .92), (.74, 1.42), (.10, 1.34), (-.45, 1.45), (-1.0, 1.12), (-1.08, .52), (-1.34, .05), (-1.18, -.55), (-.92, -.92), (-.66, -1.36), (.05, -1.32), (.62, -1.16), (.92, -.92), (1.02, -.50)],
         box=(-1.70, 1.21, -1.84, 1.48), rbox=(-1.6, 1.6, -1.52, 1.52), beam=[((.98, .10, .80), (.02, .16, .40), .11, .16, .30, False), ((-.95, 1.05, -.62), (-.18, -.62, -1.10), .12, .16, .26, True)],
         crack=[((-.34, .98), (-.42, 1.46)), ((1.06, .27), (1.20, .10)), ((-1.62, -.52), (-1.69, -.30)), ((.64, -1.06), (.96, -1.52)), ((-1.0, .40), (-1.58, .86))])
@prop
def ShellHoleDining():
    """State Dining Room, over the Rose Garden, at eye height from there: the facing has gone up and to the right, the left edge is clean."""
    hole('ShellHoleDining', 12,
         gone=[(.98, .06), (.76, .44), (1.02, .92), (.66, 1.06), (.52, 1.36), (.0, 1.26), (-.18, .96), (-.56, 1.10), (-.76, .66), (-1.0, .40), (-.80, .02), (-1.02, -.36), (-.78, -.62), (-.90, -1.02), (-.42, -1.22), (.04, -1.04), (.42, -1.24), (.90, -1.0), (.74, -.46)],
         bare=[(1.26, .10), (1.02, .46), (1.34, .86), (1.22, 1.28), (.92, 1.50), (.62, 1.68), (.10, 1.52), (-.24, 1.20), (-.60, 1.24), (-.84, .74), (-1.08, .44), (-.88, .02), (-1.10, -.38), (-.86, -.64), (-1.0, -1.10), (-.46, -1.36), (.04, -1.18), (.46, -1.46), (1.06, -1.34), (1.10, -.86), (1.36, -.52)],
         room=[(1.14, .10), (1.0, .60), (1.24, 1.12), (.80, 1.54), (.30, 1.48), (-.16, 1.62), (-.72, 1.36), (-.90, .86), (-1.22, .56), (-1.0, .10), (-1.26, -.40), (-.98, -.74), (-1.04, -1.16), (-.50, -1.36), (.10, -1.24), (.60, -1.38), (1.08, -1.14), (.96, -.48)],
         box=(-1.40, 1.45, -1.62, 1.78), rbox=(-1.45, 1.45, -1.42, 1.80), beam=[((-1.02, .10, .86), (-.12, .20, .30), .11, .17, .30, False), ((.62, 1.15, -.70), (-.10, -.66, -1.02), .12, .17, .28, True)],
         crack=[((-.60, 1.24), (-.92, 1.66)), ((-1.08, .44), (-1.37, .70)), ((1.06, -1.34), (1.36, -1.56)), ((-1.0, -1.10), (-1.32, -1.50))])
@prop
def BrickHeap():
    """What came down: bricks, pieces of the facing, laths, in a heap against a wall (the wall is at the back, y = 0). 2.8 wide, 1.3 deep, 0.5 high."""
    r = random.Random(8); k = Kit('BrickHeap', 'Dirt', collider='none', lods=3, sharp=40); m = k.m; ph = [r.uniform(0, 6) for _ in range(6)]
    def H(x, y): d = math.sqrt((x / 1.35) ** 2 + (y / 1.12) ** 2); return .40 * max(0, 1 - d) ** .85 * (1 + .28 * math.sin(x * 4 + ph[0]) * math.cos(y * 5 + ph[1]) + .16 * math.sin(x * 11 + ph[2] + y * 7)) + .03 * math.sin(x * 23 + ph[3]) * math.sin(y * 19 + ph[4]) * (d < .9) - .02 * (d > .92)
    nx, ny = 30, 12
    for i in range(nx):
        for j in range(ny): q = [(-1.4 + 2.8 * a / nx, -1.2 * (1 - b / ny)) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]; m.quad([(x, y, H(x, y)) for x, y in q], q, MO, True)
    n = 0
    while n < 170:
        x, y = r.gauss(0, .62), -abs(r.gauss(0, .46)); d = math.hypot(x / 1.6, y / 1.4)
        if d > 1.15: continue
        n += 1; loose(m, r, (x, y - .05, max(.03, H(x, y) + .012 + r.uniform(-.02, .035))), tilt=24 if d < .7 else 6)
    for _ in range(15): x, y = r.gauss(0, .7), -abs(r.gauss(.1, .42)); chunk(m, r, (x, y - .05, max(.012, H(x, y) + .01)), r.uniform(.09, .24), r.uniform(.04, .085), 16)
    for _ in range(9): a = r.uniform(0, 360); x, y = r.gauss(0, .6), -abs(r.gauss(.1, .3)) - .1; l = r.uniform(.25, .8); d = R(a) @ R(r.uniform(-14, 20), 'Y') @ Vector((l / 2, 0, 0)); c = Vector((x, y, H(x, y) + .05)); d.y = max(d.y, -.6); p, q = c - d, c + d; p.y, q.y = min(p.y, -.02), min(q.y, -.02); p.z, q.z = max(p.z, .01), max(q.z, .01); stick(m, r, p, q, .034, .008, long=.07, n=(2, 1))
    stick(m, r, (-.75, -.55, .20), (.35, -.12, .52), .12, .15, 'BarkWood', long=.26, n=(4, 3)); k.save()
if __name__ == '__main__': main()
