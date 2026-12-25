"""Parts that many pieces share: raised panels, mouldings round a case, feathers, seals, chains. Used by quest.py, rooms.py, ..."""
from lib import *
BASE = [(0, 0), (.032, 0), (.032, .030), (.020, .044), (.010, .052), (.006, .064), (0, .064)]
CORNICE = [(0, 0), (.006, 0), (.010, .012), (.024, .020), (.030, .036), (.046, .042), (.046, .056), (0, .056)]
BEAD = [(0, 0), (.008, .001), (.012, .007), (.012, .013), (.008, .019), (0, .020)]
OGEE = [(0, 0), (.012, .002), (.018, .012), (.010, .022), (.004, .028), (0, .030)]
def grow(p, k): return [(x * k, y * k) for x, y in p]
def case_path(w, d, y0=0., z=0.): return [(w / 2, y0, z), (w / 2, y0 - d, z), (-w / 2, y0 - d, z), (-w / 2, y0, z)]
def around(s, w, d, z, prof, m, y0=0.): s.sweep(case_path(w, d, y0, z), prof, m)             # three sides, open at the back
def ring4(s, w, d, z, prof, m, c=(0, 0)): s.sweep([(c[0] + w / 2, c[1] + d / 2, z), (c[0] + w / 2, c[1] - d / 2, z), (c[0] - w / 2, c[1] - d / 2, z), (c[0] - w / 2, c[1] + d / 2, z)], prof, m, closed=True)
def moulding(w, h, prof, m):
    """A frame in the plane that faces the front: prof = (outwards from the opening, towards the front)."""
    g = Mesh(); g.sweep([(w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0), (-w / 2, -h / 2, 0)], [(-x, y) for x, y in prof][::-1], m, closed=True); f = Mesh(); f.add(g, R(90, 'X')); return f
def panel(s, c, w, h, m, M=None, edge=.03, rise=.008, frame=None, face=None):
    """A raised field on a front, facing -Y: sloping border, flat middle, small moulding around. c = its middle on the face."""
    g = Mesh(); a, b = w / 2, h / 2; i, j = a - edge, b - edge; O = [(-a, .0005, -b), (a, .0005, -b), (a, .0005, b), (-a, .0005, b)]; I = [(-i, -rise, -j), (i, -rise, -j), (i, -rise, j), (-i, -rise, j)]; uv = lambda q: [(p[0] + c[0], p[2] + c[2]) for p in q]
    g.quad(I, uv(I), face or m)
    for k in range(4): q = [O[k], O[(k + 1) % 4], I[(k + 1) % 4], I[k]]; g.quad(q, uv(q), m)
    f = Mesh(); f.add(g); f.add(moulding(w, h, [(0, 0), (.012, 0), (.012, .005), (.006, .010), (0, .010)], frame or m)); s.add(f, T(c) @ (M or Matrix.Identity(4)))
def feather(s, M, L, W, m, bend=.3, both=True, n=4, tip=.75, thick=.12):
    """One carved feather from the origin along -Z, face to -Y, curling to the front at its tip."""
    g = Mesh(); P = []
    for i in range(n + 1):
        t = i / n; w = W / 2 * (min(1, (t + .12) * 3.2) ** .5) * (1 if t < tip else math.cos((t - tip) / (1 - tip) * math.pi / 2) ** .7); y = bend * L * (t * t) * .5; P.append([(-w, -y + .0, -t * L), (0, -y - W * thick, -t * L * 1.0), (w, -y, -t * L)])
    for i in range(n):
        for k in range(2):
            q = [P[i + 1][k], P[i + 1][k + 1], P[i][k + 1], P[i][k]]; g.quad(q, [(p[0], p[2]) for p in q], m, True)
            if both: g.quad([(p[0], p[1] + W * .10 * (1 if j in (1, 2) and k == 0 or j in (0, 3) and k == 1 else .3), p[2]) for j, p in enumerate(q)][::-1], [(p[0], p[2]) for p in q][::-1], m, True)
    s.add(g, M)
def disc(s, c, r, m, M=None, n=36, depth=0.):
    """A round picture facing the front, UVs 0 to 1."""
    g = Mesh(); P = [(r * math.cos(TAU * i / n), 0, r * math.sin(TAU * i / n)) for i in range(n)]; q = lambda p: (.5 + p[0] / r / 2, .5 + p[2] / r / 2)
    for i in range(n): a, b = P[i], P[(i + 1) % n]; g.quad([(0, -depth, 0), a, b], [(.5, .5), q(a), q(b)], m)
    s.add(g, T(c) @ (M or Matrix.Identity(4)))
def seal(s, c, r, M=None, rim='Brass'):
    f = Mesh(); disc(f, (0, -.006, 0), r * .97, 'Seal', depth=.0015); f.lathe([(r * .95, .0), (r * 1.04, 0), (r * 1.05, .006), (r * 1.0, .012), (r * .95, .0065)], rim, 36, M=R(90, 'X')); s.add(f, T(c) @ (M or Matrix.Identity(4)))
def chain(s, a, b, m, link=.022, r=.0022, sag=0., sides=5):
    a, b = Vector(a), Vector(b); n = max(2, int((b - a).length / (link * .78)))
    for i in range(n):
        t = (i + .5) / n; p = a.lerp(b, t) - Vector((0, 0, sag * 4 * t * (1 - t))); t2 = t + .02; d = (a.lerp(b, t2) - Vector((0, 0, sag * 4 * t2 * (1 - t2))) - p).normalized(); q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); s.add(_link(link, r, m, sides), T(p) @ q @ R(90 * (i % 2)))
_links = {}
def _link(l, r, m, sides):
    k = (l, r, m, sides)
    if k not in _links: g = Mesh(); h = l * .30; g.tube([(h * math.cos(a), 0, (l / 2 - h) * (1 if math.sin(a) > 0 else -1) + h * math.sin(a)) for a in [TAU * (i + .5) / 8 for i in range(8)]], r, m, sides, closed=True); _links[k] = g
    return _links[k]
def screw(s, c, r, m, M=None): s.lathe([(r, 0), (r, r * .25), (r * .6, r * .55), (0, r * .6)], m, 8, M=T(c) @ (M or Matrix.Identity(4)) @ R(90, 'X'))
def scroll(c, r, a, turns=1.35, n=26, grow_to=.14, side=1):
    """Points of a spiral in the XZ plane, from outside in. a = start angle in degrees."""
    out = []
    for i in range(n + 1): t = i / n; q = r * (1 - t) ** .8 + r * grow_to * t; an = math.radians(a) + side * turns * TAU * t; out.append((c[0] + q * math.cos(an), c[1], c[2] + q * math.sin(an)))
    return out
