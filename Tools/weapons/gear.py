"""Attachments, built from nothing and baked to 1K maps. Run with Blender:
  Blender -b --factory-startup --disable-autoexec -P Tools/weapons/gear.py -- dot holo 3x muzzle        (no name: all; --draft = fast, noisy maps; --look <folder> = pictures)
Sizes in millimetres: x left, f forward to the muzzle, z up; origin on the mount (docs/GEAR.md). Writes Assets/Game/Weapons/Models/gear: SM_<sheet>.fbx (every model with LOD0..2), T_<sheet>_BC/_N/_MAS and
Tools/weapons/rigs/gear.json (glass and muzzle of each model) for Weapons/Editor/GearPrefabs.cs. Longer magazines are made by mags.py from the guns' own."""
import json, math, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
import scene
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Weapons', 'Models', 'gear')
DRAFT = '--draft' in sys.argv
APART = 0.6                                                    # metres between the pieces of a sheet while it is baked, so that they do not shade each other

# ---- shapes. Each returns an object in millimetres; finish() scales and joins them.

def P(x, f, z): return Vector((x, -f, z))
def put(bm, mat, bevel, smooth_to=40):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('p'); bm.to_mesh(me); bm.free(); me.materials.append(MATS[mat]); o = bpy.data.objects.new('p', me); bpy.context.collection.objects.link(o)
    if bevel:
        m = o.modifiers.new('B', 'BEVEL'); m.width = bevel; m.segments = 2; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(smooth_to); m.use_clamp_overlap = True; m.miter_outer = 'MITER_ARC'
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='B')
    return o

def lathe(profile, mat='body', at=(0, 0, 0), axis='f', n=40, bevel=0, shape=None):
    """profile: (along, radius) pairs, a loop when it ends where it began. shape(angle, index, radius) -> radius for flats, hexagons, knurls."""
    bm = bmesh.new(); loop = profile[0] == profile[-1]; pts = profile[:-1] if loop else profile; rings = []
    to = {'f': lambda a, u, v: P(at[0] + u, at[1] + a, at[2] + v), 'x': lambda a, u, v: P(at[0] + a, at[1] + u, at[2] + v), 'z': lambda a, u, v: P(at[0] + u, at[1] + v, at[2] + a)}[axis]
    for i, (a, r) in enumerate(pts):
        if r <= 0: rings.append([bm.verts.new(to(a, 0, 0))]); continue
        rings.append([bm.verts.new(to(a, math.cos(t) * q, math.sin(t) * q)) for t in (2 * math.pi * k / n for k in range(n)) for q in (shape(t, i, r) if shape else r,)])
    for a, b in list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if loop else []):
        for k in range(n):
            q = [a[k % len(a)], a[(k + 1) % len(a)], b[(k + 1) % len(b)], b[k % len(b)]]; q = [v for i, v in enumerate(q) if v not in q[:i]]
            if len(q) > 2: bm.faces.new(q)
    if not loop:
        for r in (rings[0], rings[-1]):
            if len(r) > 1: bm.faces.new(r)
    return put(bm, mat, bevel)

def extrude(poly, lo, hi, plane='xz', mat='body', bevel=0.5):
    """poly in the plane: 'xz' runs forward, 'fz' runs sideways, 'xf' runs up."""
    to = {'xz': lambda a, b, h: P(a, h, b), 'fz': lambda a, b, h: P(h, a, b), 'xf': lambda a, b, h: P(a, b, h)}[plane]; bm = bmesh.new()
    A = [bm.verts.new(to(a, b, lo)) for a, b in poly]; B = [bm.verts.new(to(a, b, hi)) for a, b in poly]; n = len(poly)
    bm.faces.new(A); bm.faces.new(B[::-1]); [bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i])) for i in range(n)]; return put(bm, mat, bevel)

def block(x0, x1, f0, f1, z0, z1, mat='body', bevel=0.5): return extrude([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], f0, f1, 'xz', mat, bevel)
def oval(w, h, r, cz, n=6):
    """Rounded rectangle, half sizes, as points."""
    return [(sx * (w - r) + r * math.cos(t), cz + sz * (h - r) + r * math.sin(t)) for sx, sz, t0 in ((1, 1, 0), (-1, 1, .5), (-1, -1, 1), (1, -1, 1.5)) for t in (math.pi * (t0 + .5 * k / n) for k in range(n + 1))]
def frame(outer, inner, f0, f1, mat='body', bevel=0.5):
    """A hood: the space between two outlines with the same number of points."""
    bm = bmesh.new(); L = [[bm.verts.new(P(x, f, z)) for x, z in ring] for ring, f in ((outer, f0), (outer, f1), (inner, f1), (inner, f0))]; n = len(outer)
    for a, b in zip(L, L[1:] + L[:1]): [bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])) for i in range(n)]
    return put(bm, mat, bevel)

def flats(k, a): return lambda t, i, r: min(r, a / math.cos((t + math.pi / k) % (2 * math.pi / k) - math.pi / k))
def knurl(rings, k, depth): return lambda t, i, r: r - depth if i in rings and round(t * 2 * k / (2 * math.pi)) % 2 else r
def screw(at, axis, d, r=2.6, mat='steel'):
    """Socket head: d = +1 or -1, the way it points."""
    hexed = lambda t, i, q: q / math.cos((t + math.pi / 6) % (math.pi / 3) - math.pi / 6) * .87 if i in (3, 4) else q
    return lathe([(-2 * d, r), (1.1 * d, r), (1.5 * d, r * .82), (1.5 * d, r * .5), (.2 * d, r * .5), (.2 * d, 0)], mat, at, axis, 24, shape=hexed)

# ---- feet

def clamp(back=-18, front=20):
    """Holds a rail 23 mm wide whose top is the mount."""
    jaw = lambda s: [(s * x, z) for x, z in ((12, 4.6), (15, 4.6), (15.6, 3.4), (15.6, -3.8), (12.8, -6.6), (10.2, -6.6), (10.2, -4.6), (11.4, -3.3), (11.4, 0), (12, 0))]; mid = (back + front) / 2
    return [block(-12, 12, back, front, 0, 7), extrude(jaw(1), back, front), extrude(jaw(-1), back + 3, front - 3, mat='steel'),
        lathe([(14, 3.6), (16.8, 3.6), (17.4, 3), (17.4, 0)], 'steel', (0, mid - 9, .4), 'x', 20), lathe([(14, 3.6), (16.8, 3.6), (17.4, 3), (17.4, 0)], 'steel', (0, mid + 9, .4), 'x', 20),
        lathe([(-15, 5.4), (-21, 5.4), (-21.6, 4.8), (-21.6, 0)], 'steel', (0, mid - 9, .4), 'x', 36, shape=knurl((0, 1), 18, .5)), screw((-15.4, mid + 9, .4), 'x', -1, 3.2)]

def rail(back, front, low=-6.5):
    """A strip of rail for guns without one."""
    foot = [(-9, low), (9, low), (9, -4), (-9, -4)]; tooth = [(-9, -4.2), (9, -4.2), (11.4, -2.8), (9.6, 0), (-9.6, 0), (-11.4, -2.8)]; at = np.arange(back, front - 4, 10.)
    return [extrude(foot, back, front)] + [extrude(tooth, f, f + 5, bevel=.4) for f in at] + [screw((0, at[1] - 2.5, -4), 'z', 1, 2.4), screw((0, at[-1] - 2.5, -4), 'z', 1, 2.4)]

def saddle():
    """The AK has a bare dust cover: a bridge over it, held by an arm on the left of the receiver, clear of bolt and port on the right."""
    over = [(-13.4, -13), (14.4, -17), (15.5, -14), (15.5, -6), (11, -1.6), (-9.6, -1.6), (-13.4, -6)]
    arm = [(-27, -8), (31, -8), (31, -16), (24, -26), (22, -42), (-14, -42), (-18, -28), (-27, -16)]; window = [(-14, -15), (18, -15), (14, -28), (-9, -28)]
    return rail(-30, 34, -5) + [extrude(over, -30, 34), extrude(arm, 13.2, 17.2, 'fz'), extrude(window, 17, 17.35, 'fz', 'black', 0), screw((17.2, -7, -36), 'x', 1, 3), screw((17.2, 15, -36), 'x', 1, 3),
        extrude([(-3, -33.5), (11, -33.5), (11, -38.5), (-3, -38.5)], 17, 19, 'fz', 'steel', .8)]

def riser():
    """Lifts a sight 15 mm, over the iron sights of the HMG-60, whose rail is 18 mm wide."""
    body = [(-12, -21), (-9.6, -21), (-8.6, -18.6), (-8.6, -15), (8.6, -15), (8.6, -18.6), (9.6, -21), (12, -21), (12.6, -14), (9.4, -10), (9.4, -4.4), (11.4, -2.8), (9.6, 0), (-9.6, 0), (-11.4, -2.8), (-9.4, -4.4), (-9.4, -10), (-12.6, -14)]
    return [extrude(body, -28, 32)] + [extrude([(f, -5.6), (f + 12, -5.6), (f + 12, -9.4), (f, -9.4)], x, x + .35, 'fz', 'black', 0) for f in (-22, -4, 14) for x in (9.2, -9.55)] + [screw((12.2, f, -17), 'x', 1, 2.8) for f in (-16, 20)] + [screw((-12.2, f, -17), 'x', -1, 2.8) for f in (-16, 20)]

# ---- sights

def dot():
    c = 34; hull = [(-12, 5), (12, 5), (13.4, 15), (12.9, 27.4)] + [(14.6 * math.cos(t), c + 14.6 * math.sin(t)) for t in np.radians(np.linspace(-32, -148, 9))] + [(-12.9, 27.4), (-13.4, 15)]
    tube = [(-22, 13.7), (-22, 14.9), (-21.2, 15.6), (-17.4, 15.6), (-16.8, 15), (-13.4, 15), (-12.8, 15.7), (15, 15.7), (15.6, 15.1), (18.4, 15.1), (19, 16), (27, 16), (28, 15.2), (28, 14), (27, 13.4), (-20.6, 13.4), (-22, 13.7)]
    cap = [(0, 7.6), (3.8, 7.6), (4.6, 6.8), (4.6, 0)]
    return [lathe(tube, at=(0, 0, c), n=56), extrude(hull, -17, 21, bevel=.7), lathe(cap, 'body', (0, 3, c + 15), 'z', 40, shape=knurl((0, 1), 20, .45)), block(-5, 5, 2.3, 3.7, c + 19.3, c + 19.68, 'black', 0),
        lathe([(-14, 11), (-17, 11), (-17.4, 10.4), (-18.4, 10.4)], 'body', (0, 3, c), 'x', 40), lathe([(-18, 10.6), (-24, 10.6), (-25, 9.6), (-25, 0)], 'rubber', (0, 3, c), 'x', 48, shape=knurl((0, 1), 24, .55)),
        lathe([(14, 7), (18.4, 7), (19.2, 6.2), (19.2, 0)], 'body', (0, 3, c), 'x', 40, shape=knurl((0, 1), 20, .4)), block(18.9, 19.28, -2, 8, c - .7, c + .7, 'black', 0), screw((0, -17, 13), 'f', -1, 2.2)]

def holo():
    c = 36; out, hole = oval(22.6, 17.6, 5, c), oval(20.2, 15.2, 3.4, c); body = [(-37, 6), (-37, 13), (-31, 20), (-9, 21), (26, 21), (35, 14), (35, 6)]; wing = [(-19, 9), (-19, 17), (-10.5, 27), (-10.5, 44), (-4, 51), (12, 51), (19, 40), (19, 9)]
    button = [(0, 4.6), (-1.3, 4.6), (-2, 3.8), (-2, 0)]
    return [extrude(body, -17.4, 17.4, 'fz', bevel=1.1), frame(out, hole, -10, 20, bevel=.6), extrude(wing, 21.8, 24.4, 'fz', bevel=.7), extrude(wing, -24.4, -21.8, 'fz', bevel=.7), block(-23, 23, -18, 18, 9, 15, bevel=.8),
        lathe(button, 'rubber', (7.6, -36.6, 10.6), 'f', 28), lathe(button, 'rubber', (-7.6, -36.6, 10.6), 'f', 28), lathe([(-17, 7), (-20.4, 7), (-21.2, 6.2), (-21.2, 0)], 'body', (0, 27, 13), 'x', 40, shape=knurl((0, 1), 20, .45)), block(-21.6, -21, 22, 32, 12.3, 13.7, 'black', 0),
        extrude([(-34, 1), (-34, 5), (8, 6.4), (10, 1)], 15.4, 18.6, 'fz', 'steel', .7)] + [screw((s * 24.2, f, z), 'x', s, 2.4) for s in (1, -1) for f, z in ((-13, 13), (13, 13), (5, 45))]

def prism():
    c = 36; oct_ = [(x, c + z) for x, z in ((-17.6, -11), (-11, -18), (11, -18), (17.6, -11), (17.6, 11), (11, 18), (-11, 18), (-17.6, 11))]
    eye = [(-36, 19.2), (-36, 20.6), (-34.8, 21.8), (-29.6, 21.8), (-29, 20.9), (-28, 20.9), (-27.6, 21.7), (-19, 21.7), (-18.4, 20.9), (-15, 18), (-12, 17), (-12, 9), (-14, 9), (-16, 18.6), (-34, 18.9), (-36, 19.2)]
    front = [(15, 16.4), (22, 16.4), (27, 18.2), (39, 18.2), (39.8, 18.9), (43, 18.9), (43.8, 18.2), (43.8, 16.8), (41, 16.4)]
    turret = [(0, 9.6), (3.4, 9.6), (3.8, 8.6), (10, 8.6), (10.8, 7.8), (10.8, 0)]; side = [(-a - 17, r) for a, r in turret]; cell = [(17, 9.4), (21.4, 9.4), (22.2, 8.6), (22.2, 0)]
    return [lathe(eye, at=(0, 0, c), n=60, shape=knurl((6, 7), 30, .6)), lathe([(-35.9, 20.7), (-35.4, 21.9), (-30.2, 21.9), (-29.8, 21.1), (-30.2, 19.8), (-35.6, 19.8), (-35.9, 20.7)], 'rubber', (0, 0, c), 'f', 60), extrude(oct_, -14, 17, bevel=1), lathe(front, at=(0, 0, c), n=56), lathe([(41.2, 16.5), (40.2, 0)], 'lens', (0, 0, c), 'f', 40),
        lathe(turret, at=(0, 1, c + 17.4), axis='z', n=44, shape=knurl((3,), 22, .5)), lathe(side, at=(0, 1, c), axis='x', n=44, shape=knurl((3,), 22, .5)), block(-.7, .7, -6, 8, c + 28, c + 28.45, 'black', 0), lathe(cell, at=(0, 1, c), axis='x', n=44, shape=knurl((0, 1), 22, .45)), block(21.9, 22.4, -5, 7, c - .7, c + .7, 'black', 0),
        block(-13.4, 13.4, -16, 23, 6, 21, bevel=.8)] + [screw((s * 17.4, f, c + z), 'x', s, 1.9) for s in (1, -1) for f in (-11, 13) for z in (-8, 8)]

# ---- muzzles

def bore(f, r, wide): return [(f, wide), (f, r + 1.6), (f - 2, r + .5), (f - 2, r), (f - 16, r)]
def can(length, r, k, flat, collar, step=None):
    """A suppressor: steel collar, long body with k shallow flats, end cap. step = (from, radius) for a thinner front half."""
    s = step or (length - 14, r); tail = length - 12
    body = [(13, r - 2.6), (14.6, r - .6), (15.4, r), (26, r), (26.4, r - .7), (27.6, r - .7), (28, r), (31, r), (31.4, r - .7), (32.6, r - .7), (33, r), (35, r)]; n0 = len(body); body += [(37, r), (s[0] - 4, r)]; body += [(s[0], s[1]), (tail - 1, s[1])] if step else [(tail - 1, r)]; flat_rings = (n0, n0 + 1)
    cap = [(tail - 1.4, s[1] - .9), (tail, s[1] - .9), (tail + .5, s[1]), (length - 3, s[1]), (length, s[1] - 3)] + bore(length, 4.7 if r < 24 else 7.4, s[1] - 4)
    return [lathe([(0, collar - 3), (0, collar - .8), (.8, collar), (11, collar), (13.4, collar - .8)], 'steel', n=48, shape=flats(6, collar * .93)), lathe(body, n=80, shape=lambda t, i, q: flats(k, flat)(t, i, q) if i in flat_rings else q), lathe(cap, 'body', n=48), lathe([(length - 15.8, 5 if r < 24 else 7.8), (length - 15.9, 0)], 'black', n=24)] + [
        lathe([(length + .02, 1.3), (length - 1.4, 1.2), (length - 1.4, 0)], 'black', (math.cos(t) * (s[1] - 6.4), 0, math.sin(t) * (s[1] - 6.4)), 'f', 10) for t in (math.pi / 3 * j + .5 for j in range(6))]

def ported(length=72, r=16.6, k=3):
    """Rifle brake, a sleeve over the gun's own flash hider."""
    step = (length - 24) / k; discs = [14 + step * i for i in range(1, k)]
    return [lathe([(0, 12), (0, r - 2.4), (1, r - 1.4), (9, r - 1.4), (10, r - .5), (15, r - .5), (15.6, r)] + [(16.6, r), (16.6, 14)], 'steel', n=48, shape=lambda t, i, q: flats(6, r * .87)(t, i, q) if 2 <= i <= 3 else q), lathe([(12, 14.7), (length - 8, 14.7)], 'black', n=36)] + [
        lathe([(f - 2.4, 14), (f - 2.4, r - .6), (f - 1.8, r), (f + 1.8, r), (f + 2.4, r - .6), (f + 2.4, 14)], n=48) for f in discs] + [lathe([(length - 10.4, 14), (length - 10.4, r - .6), (length - 9.8, r), (length - 2.4, r), (length, r - 2.4)] + bore(length, 5, r - 3.4), n=48), lathe([(length - 15.8, 5.4), (length - 15.9, 0)], 'black', n=20),
        extrude([(math.sin(a) * q, math.cos(a) * q) for q, s in ((r - .1, 1), (14, -1)) for a in np.radians(np.linspace(-30, 30, 7))[::s]], 12, length - 6, bevel=.3), extrude([(math.sin(a) * q, -math.cos(a) * q) for q, s in ((r - .1, 1), (14, -1)) for a in np.radians(np.linspace(-46, 46, 9))[::s]], 12, length - 6, bevel=.3)]

def tank(w, h, length, k, core):
    """Sniper brake: two plates, swept baffles, big side windows, through which the gun's own barrel or brake shows. core = half its width."""
    t = 3.2; step = (length - 10) / k; out = [extrude([(-w + 3, z0), (w - 3, z0), (w, z0 + s * 3), (w, z0 + s * t), (-w, z0 + s * t), (-w, z0 + s * 3)], 4, length - 2, bevel=.6) for z0, s in ((-h, 1), (h, -1))]
    out += [extrude([(s * core, 8 + step * i), (s * w, 1 + step * i), (s * w, 6 + step * i), (s * core, 13 + step * i)], -h + 1, h - 1, 'xf', bevel=.5) for i in range(1, k) for s in (1, -1)]
    out += [extrude(oval(w, h, 4, 0, 4), 0, 8, bevel=.9), extrude(oval(w, h, 4, 0, 4), length - 8, length, bevel=.9), lathe([(length - 1, 11.5), (length + 2.4, 11.5), (length + 3.6, 10.4)] + bore(length + 3.6, 7, 9.6), 'steel', n=40), lathe([(length - 11, 7.4), (length - 11.1, 0)], 'black', n=20)]
    out += [screw((s * (w - 6), f, h), 'z', 1, 2.3) for s in (1, -1) for f in (length - 13, 14)]
    return out

def comp():
    """Pistol compensator: a block that carries on the lines of the slide, two chambers open to the top."""
    wall = lambda f0, f1: block(-13.2, 13.2, f0, f1, -6, 14.4, bevel=.8)
    return [block(-13.2, 13.2, .5, 58, -19, -5, bevel=1), wall(.5, 8), wall(23, 28), wall(38, 43), wall(51, 58), block(10.4, 12.7, 1, 57, -8, 8.5, bevel=.5), block(-12.7, -10.4, 1, 57, -8, 8.5, bevel=.5), block(-2, 2, 1, 57, 10.6, 13.7, bevel=.5), block(-10.6, 10.6, 2, 56, -6, 4, 'black', 0),
        lathe([(57, 8), (58.8, 8), (59.6, 7.2)] + bore(59.6, 4.9, 6.6), 'steel', n=32), lathe([(46, 5.2), (45.9, 0)], 'black', n=16)] + [screw((s * 13, f, -12.5), 'x', s, 2.6) for s in (1, -1) for f in (9, 48)]

# ---- what goes on which sheet: pieces (each baked once), models (pieces joined), glass or muzzle of each, letters

FEET = dict(ak=lambda: saddle(), smg45=lambda: rail(-32, 36, -7), lmg=lambda: riser())
def sight(name, make, glass, guns, words): return dict(pieces=dict(top=lambda: make() + clamp(*((-20, 20) if name == 'holo' else (-18, 20))), **FEET), models={**({name: ('top',)} if guns else {}), **{f'{name}_{g}': ('top', g) for g in FEET}}, glass=glass, words=words)
SHEETS = {
    'dot': sight('dot', dot, dict(f=-19, z=34, w=13.6, h=13.6), False, [('HS-D1', 11, 1, (0, 12.4), 3.6), ('SER 00417', 11, -1, (-6, 12.4), 2.4)]),
    'holo': sight('holo', holo, dict(f=-7.4, z=36, w=20.4, h=15.4), True, [('HS-H4', 24, 1, (2, 26), 4.6), ('HOLOGRAPHIC', 24, 1, (0, 21), 2.4), ('SER 01163', 24, -1, (1, 25), 2.8)]),
    '3x': sight('3x', prism, dict(f=-32.4, z=36, w=19, h=19), True, [('HS-P3  3x24', 13, 1, (4, 12.6), 4), ('SER 02290', 13, -1, (4, 12.6), 3)]),
    'muzzle': dict(pieces=dict(suppressor=lambda: can(160, 19, 8, 18.2, 16), suppressor_p9=lambda: can(140, 14.8, 6, 14.1, 12.4), suppressor_sniper=lambda: can(230, 22.4, 10, 21.5, 20.2, (128, 19.4)), brake=lambda: ported(), brake_p9=comp,
            brake_warden=lambda: tank(18.5, 16, 86, 3, 12.5), brake_longbow=lambda: tank(24, 21.6, 126, 4, 18.6), brake_reaper=lambda: tank(37, 25.6, 116, 3, 31)),
        ends=dict(suppressor=160, suppressor_p9=140, suppressor_sniper=230, brake=72, brake_p9=59.6, brake_warden=89.6, brake_longbow=129.6, brake_reaper=119.6), words=[('HS-S16  5.56 / 7.62', 10, 1, (62, 1.6), 5), ('SER 10233', 10, 1, (60, -4.6), 3), ('HS-S16', 10, -1, (66, -1.6), 5)]),
}

# ---- paint: colours, worn edges, dirt in corners, engraving. Values follow the metal of the guns (colour 32 to 56 of 255, metallic .8, smoothness .6).

LOOK = dict(body=(.034, .80, .54, 1), steel=(.052, .92, .62, .8), rubber=(.014, 0, .30, .12), black=(.003, 0, .15, 0), lens=(.006, 0, .96, 0))      # colour (linear), metallic, smoothness, how much edges wear
MATS = {}

def words_of(sheet, words, folder):
    """Each line of text as a picture, white on black, drawn with Blender's own font."""
    out = []
    for i, (text, out_x, side, (f, z), size) in enumerate(words):
        sc = bpy.data.scenes.new('text'); cu = bpy.data.curves.new('t', 'FONT'); cu.body = text; cu.size = 1; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; o = bpy.data.objects.new('t', cu); sc.collection.objects.link(o); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
        long = .62 * len(text) + .4; cam.data.type = 'ORTHO'; cam.data.ortho_scale = long; cam.location = (0, 0, 5); sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'SINGLE'; sc.display.shading.single_color = (1, 1, 1); sc.world = bpy.data.worlds.new('w'); sc.world.color = (0, 0, 0); sc.display.shading.background_type = 'WORLD'
        sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = int(long * 96); sc.render.resolution_y = 128; sc.render.filepath = os.path.join(folder, f'{sheet}_{i}.png'); bpy.ops.render.render(write_still=True, scene=sc.name); img = bpy.data.images.load(sc.render.filepath); img.colorspace_settings.name = 'Non-Color'
        out.append((img, out_x, side, f, z, size * long, size * 128 / 96)); bpy.data.scenes.remove(sc)
    return out

def paint(kind, words):
    colour, metal, smooth, wear = LOOK[kind]; m = MATS[kind]; m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = lambda k, **a: (lambda n: [setattr(n, x, y) for x, y in a.items()] and n or n)(t.nodes.new('ShaderNode' + k)); link = t.links.new
    def math_(op, a, b=0., c=0.):
        if op == 'SMOOTHSTEP': op, b, c = 'MULTIPLY_ADD', 1 / (c - b), b / (b - c)
        n = N('Math', operation=op, use_clamp=op == 'MULTIPLY_ADD')
        for i, v in enumerate((a, b, c)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: link(v, n.inputs[i])
        return n.outputs[0]
    where = N('NewGeometry'); pos = where.outputs['Position']; sep = N('SeparateXYZ'); link(pos, sep.inputs[0]); nor = N('SeparateXYZ'); link(where.outputs['True Normal'], nor.inputs[0])
    def noise(scale, detail=3, stretch=(1, 1, 1)): mp = N('Mapping'); mp.inputs['Scale'].default_value = stretch; link(pos, mp.inputs[0]); n = N('TexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; link(mp.outputs[0], n.inputs['Vector']); return n.outputs[0]
    out_ = N('AmbientOcclusion', samples=8, only_local=True); out_.inputs['Distance'].default_value = .007; ao = out_.outputs['AO']; inn = N('AmbientOcclusion', samples=8, inside=True, only_local=True); inn.inputs['Distance'].default_value = .0011
    patches, grain, hair = noise(90, 4), noise(900, 2), noise(260, 5, (1, .06, 1)); edge = math_('MULTIPLY', math_('SUBTRACT', 1, inn.outputs['AO']), math_('MULTIPLY_ADD', patches, 1.7, -.3)); worn = math_('MULTIPLY', math_('SMOOTHSTEP', edge, .09, .27), wear)
    scratch = math_('MULTIPLY', math_('SMOOTHSTEP', hair, .66, .74), .3 * wear); worn = math_('MAXIMUM', worn, scratch); dirt = math_('SMOOTHSTEP', ao, .35, .95)
    letter = None
    for img, out_x, side, f, z, w, h in words if kind == 'body' else ():
        u = math_('ADD', math_('DIVIDE', math_('ADD', sep.outputs[1], f / 1000), side * w / 1000), .5); v = math_('ADD', math_('DIVIDE', math_('SUBTRACT', sep.outputs[2], z / 1000), h / 1000), .5); c = N('CombineXYZ'); link(u, c.inputs[0]); link(v, c.inputs[1])
        tex = N('TexImage', image=img, extension='CLIP'); link(c.outputs[0], tex.inputs[0]); near = math_('GREATER_THAN', math_('MULTIPLY', sep.outputs[0], side), out_x / 1000); on = math_('MULTIPLY', math_('MULTIPLY', tex.outputs[0], math_('GREATER_THAN', math_('MULTIPLY', nor.outputs[0], side), .8)), near); letter = math_('MAXIMUM', letter, on) if letter else on
    base = math_('MULTIPLY', math_('MULTIPLY_ADD', patches, .5 * colour, colour * .75), math_('MULTIPLY_ADD', dirt, .45, .55)); tone = math_('ADD', math_('MULTIPLY', base, math_('SUBTRACT', 1, worn)), math_('MULTIPLY', worn, .21))
    if letter: tone = math_('ADD', math_('MULTIPLY', tone, math_('SUBTRACT', 1, letter)), math_('MULTIPLY', letter, .20))
    sm = math_('ADD', math_('MULTIPLY_ADD', patches, .22, smooth - .11), math_('MULTIPLY', math_('SUBTRACT', dirt, 1), .18)) if kind != 'lens' else math_('ADD', smooth, 0.)
    sm = math_('ADD', math_('MULTIPLY', sm, math_('SUBTRACT', 1, worn)), math_('MULTIPLY', worn, .68)); me = math_('ADD', math_('MULTIPLY', metal, math_('SUBTRACT', 1, worn)), math_('MULTIPLY', worn, .95))
    if letter: me = math_('MULTIPLY', me, math_('SUBTRACT', 1, letter)); sm = math_('MULTIPLY', sm, math_('MULTIPLY_ADD', letter, -.5, 1))
    bev = N('Bevel', samples=8); bev.inputs['Radius'].default_value = .00045; bump = N('Bump'); bump.inputs['Strength'].default_value = .35 if kind in ('body', 'steel') else .6 if kind == 'rubber' else 0; bump.inputs['Distance'].default_value = .0003; link(bev.outputs[0], bump.inputs['Normal'])
    height = math_('ADD', math_('MULTIPLY', grain, .12), math_('MULTIPLY', worn, -.25)); height = math_('SUBTRACT', height, math_('MULTIPLY', letter, .9)) if letter else height; link(height, bump.inputs['Height'])
    grey = N('CombineColor'); [link(tone, grey.inputs[i]) for i in range(3)]; tint = N('Mix', data_type='RGBA', blend_type='MULTIPLY'); tint.inputs[0].default_value = 1; link(grey.outputs[0], tint.inputs[6]); tint.inputs[7].default_value = (.96, 1, 1.06, 1) if kind in ('body', 'steel') else (1, 1, 1, 1) if kind != 'lens' else (1.2, .8, 2.4, 1)
    mas = N('CombineColor'); link(me, mas.inputs[0]); link(math_('MULTIPLY_ADD', ao, .9, .1), mas.inputs[1]); link(sm, mas.inputs[2]); glow = N('Emission'); end = N('OutputMaterial'); bsdf = N('BsdfPrincipled'); link(bump.outputs[0], bsdf.inputs['Normal'])
    img = N('TexImage'); t.nodes.active = img
    def use(what, image):
        img.image = image
        if what == 'N': link(bsdf.outputs[0], end.inputs[0])
        else: link((tint.outputs[2] if what == 'BC' else mas.outputs[0]), glow.inputs[0]); link(glow.outputs[0], end.inputs[0])
    return use

# ---- a sheet from start to end

def arrays(o, keep):
    """Triangles of some faces: positions, corners, UV, normals."""
    me = o.data; me.calc_loop_triangles(); n = len(me.loop_triangles); lt = np.empty(n * 3, int); me.loop_triangles.foreach_get('loops', lt); po = np.empty(n, int); me.loop_triangles.foreach_get('polygon_index', po); lt = lt.reshape(-1, 3)[keep[po]]
    lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv); co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', co); uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); no = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get('vector', no)
    v = lv[lt]; used, inv = np.unique(v, return_inverse=True); return co.reshape(-1, 3)[used], inv.reshape(-1, 3), uv.reshape(-1, 2)[lt], no.reshape(-1, 3)[lt]

def merge(parts):
    co, tr, uv, no, n = [], [], [], [], 0
    for c, t, u, m in parts: co.append(c); tr.append(t + n); uv.append(u); no.append(m); n += len(c)
    return np.concatenate(co), np.concatenate(tr), np.concatenate(uv), np.concatenate(no)

def sheet(name):
    t0 = time.time(); S = SHEETS[name]; sc = scene.reset(); MATS.clear(); [MATS.__setitem__(k, bpy.data.materials.new(k)) for k in LOOK]; tmp = os.path.join(ROOT, '.swarm', 'gear'); os.makedirs(tmp, exist_ok=True); os.makedirs(OUT, exist_ok=True); words = words_of(name, S['words'], tmp)
    names = list(S['pieces']); objs = []
    for i, p in enumerate(names):
        for o in S['pieces'][p](): o.data.transform(Matrix.Scale(.001, 4)); o.data.attributes.new('piece', 'INT', 'FACE').data.foreach_set('value', np.full(len(o.data.polygons), i)); o.data.transform(Matrix.Translation((0, 0, -APART * i))); objs.append(o)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active
    o.data.shade_smooth(); m = o.modifiers.new('T', 'TRIANGULATE'); m.min_vertices = 5; bpy.ops.object.modifier_apply(modifier='T'); m = o.modifiers.new('N', 'WEIGHTED_NORMAL'); m.weight = 90; m.keep_sharp = True; o.data.set_sharp_from_angle(angle=math.radians(46)); bpy.ops.object.modifier_apply(modifier='N')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.002, correct_aspect=True, scale_to_bounds=False); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.0024, rotate=True, shape_method='CONCAVE' if not DRAFT else 'AABB'); bpy.ops.object.mode_set(mode='OBJECT')

    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 12 if DRAFT else 48; sc.cycles.use_denoising = False; sc.render.bake.margin = 6; sc.render.bake.margin_type = 'EXTEND'; size = 1024
    try: pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'METAL'; pr.get_devices(); [setattr(d, 'use', d.type == 'METAL') for d in pr.devices]; sc.cycles.device = 'GPU'
    except Exception as e: print('[HS] no GPU, the CPU bakes:', e)
    used = {s.material.name for s in o.material_slots}; uses = {k: paint(k, words) for k in used}; px = {}
    for what in ('BC', 'MAS', 'N'):
        im = bpy.data.images.new(what, size, size, float_buffer=what != 'BC'); im.colorspace_settings.name = 'sRGB' if what == 'BC' else 'Non-Color'; [u(what, im) for u in uses.values()]; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.object.bake(type='NORMAL' if what == 'N' else 'EMIT'); a = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(a); px[what] = a.reshape(size, size, 4)
    def save(kind, rgba, ext):
        rgb = bpy.data.images.new('save', size, size, alpha=True); rgb.colorspace_settings.name = 'Non-Color'; rgb.alpha_mode = 'CHANNEL_PACKED'; rgb.pixels.foreach_set(rgba.astype(np.float32).reshape(-1)); st = sc.render.image_settings; st.file_format = 'JPEG' if ext == 'jpg' else 'PNG'; st.quality = 92; st.color_mode = 'RGBA' if kind == 'MAS' else 'RGB'; st.compression = 90
        rgb.filepath_raw = os.path.join(OUT, f'T_{name}_{kind}.{ext}'); rgb.file_format = st.file_format; rgb.save()
    ones = np.ones((size, size, 1), np.float32); bc = px['BC'][..., :3]; mas = px['MAS']; save('BC', np.concatenate([np.clip(bc, 0, 1), ones], 2), 'jpg'); save('MAS', np.stack([mas[..., 0], mas[..., 1], mas[..., 0] * 0, np.clip(mas[..., 2], 0, 1)], 2), 'png'); save('N', np.concatenate([px['N'][..., :3], ones], 2), 'png')

    piece = np.empty(len(o.data.polygons), int); o.data.attributes['piece'].data.foreach_get('value', piece); cut = {}
    for i, p in enumerate(names): c, t, u, m = arrays(o, piece == i); cut[p] = (c + np.array([0, 0, APART * i]), t, u, m)
    models = S.get('models') or {p: (p,) for p in names}; scene.reset(); objs = []; info = {}
    for mname, parts in models.items():
        c, t, u, m = merge([cut[p] for p in parts]); tris = len(t); count = []
        for lod, goal in enumerate((tris, max(900, tris * .22), 150)): ob = scene.mesh(f'{mname}_LOD{lod}', 'Gear', c, t, u, m, []); scene.reduce(ob, min(1, goal / tris)); objs.append(ob); count.append(len(ob.data.loop_triangles))
        g = S.get('glass'); info[mname] = dict(name=mname, sheet=name, glass=dict(x=0, y=g['z'] / 1000, z=g['f'] / 1000) if g else dict(x=0, y=0, z=0), width=g['w'] / 1000 if g else 0, height=g['h'] / 1000 if g else 0, end=S['ends'][mname] / 1000 if 'ends' in S else 0, tris=count)
    scene.fbx(os.path.join(OUT, f'SM_{name}.fbx'), objs, False)
    path = os.path.join(ROOT, 'Tools', 'weapons', 'rigs', 'gear.json'); old = json.load(open(path))['models'] if os.path.exists(path) else []; json.dump(dict(models=sorted([m for m in old if m['sheet'] != name] + list(info.values()), key=lambda m: m['name'])), open(path, 'w'), indent=1)
    uvs = np.concatenate([cut[p][2] for p in names]); a, b = uvs[:, 1] - uvs[:, 0], uvs[:, 2] - uvs[:, 0]; area = np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]).sum() / 2; print(f'[HS] {name}: ' + ', '.join(f'{k} {v["tris"]}' for k, v in info.items()) + f'; {100 * area:.0f} % of the sheet used, {time.time() - t0:.0f} s')
    if '--look' in sys.argv: look(name, objs)

def look(name, objs):
    """Every model from behind and from the front, lit by three lamps, with the baked maps."""
    folder = sys.argv[sys.argv.index('--look') + 1]; os.makedirs(folder, exist_ok=True); sc = bpy.context.scene; m = bpy.data.materials['Gear']; m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; L = t.links.new
    def tex(kind, ext, data): n = t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.join(OUT, f'T_{name}_{kind}.{ext}')); n.image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; n.image.alpha_mode = 'CHANNEL_PACKED'; return n
    L(tex('BC', 'jpg', 0).outputs[0], b.inputs['Base Color']); ms = tex('MAS', 'png', 1); s = t.nodes.new('ShaderNodeSeparateColor'); L(ms.outputs[0], s.inputs[0]); L(s.outputs[0], b.inputs['Metallic']); inv = t.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; L(ms.outputs[1], inv.inputs[1]); L(inv.outputs[0], b.inputs['Roughness']); nm = t.nodes.new('ShaderNodeNormalMap'); L(tex('N', 'png', 1).outputs[0], nm.inputs[1]); L(nm.outputs[0], b.inputs['Normal'])
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; bg = sc.world.node_tree.nodes['Background']; grad = sc.world.node_tree; tc = grad.nodes.new('ShaderNodeTexCoord'); sp = grad.nodes.new('ShaderNodeSeparateXYZ'); ramp = grad.nodes.new('ShaderNodeValToRGB'); grad.links.new(tc.outputs['Generated'], sp.inputs[0]); grad.links.new(sp.outputs[2], ramp.inputs[0]); grad.links.new(ramp.outputs[0], bg.inputs[0]); ramp.color_ramp.elements[0].color = (.10, .09, .08, 1); ramp.color_ramp.elements[1].color = (.75, .85, 1, 1); bg.inputs[1].default_value = .9
    for at, power, sz in (((-.5, .5, .7), 9, .25), ((.7, -.3, .4), 5, .5), ((0, -.9, .2), 3, .3)): l = bpy.data.lights.new('l', 'AREA'); l.energy = power; l.size = sz; ob = bpy.data.objects.new('l', l); ob.location = at; ob.rotation_euler = (-Vector(at)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(ob)
    cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70; cam.data.clip_start = .01; sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = 560, 420; sc.view_settings.view_transform = 'AgX'
    for ob in objs: ob.hide_render = True
    for ob in objs:
        if not ob.name.endswith('_LOD0'): continue
        ob.hide_render = False; co = np.array([v.co for v in ob.data.vertices]); mid = Vector((co.min(0) + co.max(0)) / 2); r = np.linalg.norm(co.max(0) - co.min(0)) / 2
        for tag, d in (('back', (-.55, 1, .5)), ('front', (.9, -.75, .35))): v = Vector(d).normalized(); cam.location = mid + v * r * 4.6; cam.rotation_euler = (-v).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(os.path.abspath(folder), f'{ob.name[:-5]}_{tag}.png'); bpy.ops.render.render(write_still=True)
        ob.hide_render = True

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; want = [a for a in args if a in SHEETS]
    for n in want or SHEETS: sheet(n)
