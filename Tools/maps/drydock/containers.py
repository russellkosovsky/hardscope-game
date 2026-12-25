"""Blender: ISO shipping containers with real corrugation. 20 and 40 ft, closed, open at both ends (tunnel). Three LODs each.
   Blender -b --factory-startup -P Tools/maps/drydock/containers.py -- outdir
   Textures come from container_textures.py; the atlas rectangles below must match it. Long axis X, door end at +X, pivot bottom centre.
   containers_light.npz holds the lightmap UVs the map was baked with, face by face in the order of this script, so that small repairs need no new bake. When faces are added or taken away it no longer fits:
   then delete it, let Unity unwrap again (DrydockAssets.Containers) and bake the map."""
import os, sys, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib_mesh import *
W, H = 2.438, 2.591; S = 2048
R20 = dict(side=(0, 0, 1818, 777), door=(0, 780, 732, 777), front=(736, 780, 732, 777), roof=(0, 1560, 909, 366), inner=(913, 1560, 1135, 450), frame=(1822, 0, 226, 1000), galv=(1822, 1004, 226, 250), dark=(1822, 1258, 226, 150))
R40 = dict(a=(0, 0, 1828, 777), b=(0, 780, 1828, 777), roof=(0, 1560, 1828, 366))
def uv(r, u, v): x, y, w, h = r; e = 1.5; return ((x + e + u * (w - 2 * e)) / S, 1 - (y + e + (1 - v) * (h - 2 * e)) / S)

def profile(L, pitch, depth, bev):
    """Trapezoid corrugation along 0..L, as (s, d) with d = 0 outer face, d = depth inner face."""
    n = round(L / pitch); p = L / n; o, sl = p * 0.26, p * 0.245; pts = [(0, 0)]
    for i in range(n):
        x = i * p
        for a, d in ((o / 2, 0), (o / 2 + sl, depth), (p - o / 2 - sl, depth), (p - o / 2, 0)):
            if bev:
                sgn = 1 if d == 0 else -1; k = bev; first = a in (o / 2, p - o / 2 - sl); s0 = depth / sl * k
                pts += [(x + a - k, d), (x + a + k, d + sgn * s0)] if first else [(x + a - k, d + sgn * s0), (x + a + k, d)]
            else: pts.append((x + a, d))
    pts.append((L, 0)); return pts

def wall(m, org, dx, up, nrm, L, h, pr, uvf, mat):
    """Corrugated wall: org + dx*s + up*t - nrm*d."""
    for (s0, d0), (s1, d1) in zip(pr, pr[1:]):
        a, b = org + dx * s0 - nrm * d0, org + dx * s1 - nrm * d1; q = [a, b, b + up * h, a + up * h]; t = [uvf(s0 / L, 0), uvf(s1 / L, 0), uvf(s1 / L, 1), uvf(s0 / L, 1)]
        if (q[1] - q[0]).cross(q[2] - q[0]).dot(nrm) < 0: q, t = q[::-1], t[::-1]
        m.quad(q, t, mat, True)

def frame_uv(m, i0, rect):
    """Remap metre UVs added since face loop i0 into an atlas rectangle: 226 px = 0.75 m wide, 1000 px = 3.3 m tall, mirrored on repeat."""
    x, y, w, h = rect; W_, H_ = w / 300, h / 300
    def fold(a, n): a = abs(a) % (2 * n); return a if a <= n else 2 * n - a
    # faces must not straddle a fold: fold by face centre
    k = 0; loops = []
    for f in m.f: loops.append((k, len(f))); k += len(f)
    for s, n in loops:
        if s < i0: continue
        us = m.uv[s:s + n]; uu = [u for u, _ in us]; vv = [v for _, v in us]; du, dv = max(uu) - min(uu), max(vv) - min(vv); sw = du > dv
        if sw: uu, vv = vv, uu; du, dv = dv, du
        ku = min(1, W_ / max(du, 1e-6)); kv = min(1, H_ / max(dv, 1e-6)); o = (abs(min(uu)) * 0.37) % max(1e-6, W_ - du * ku); p = (abs(min(vv)) * 0.61) % max(1e-6, H_ - dv * kv)
        m.uv[s:s + n] = [uv(rect, (o + (a - min(uu)) * ku) / W_, (p + (b - min(vv)) * kv) / H_) for a, b in zip(uu, vv)]

def door(lod):
    """One leaf (half = -1 left, 1 right seen from outside), 1.14 wide, hinge at y = 0 on its outer edge, outside facing +X."""
    def make(half):
        g = Mesh(); w, h, z0 = 1.135, 2.30, 0.165; U = lambda y, z: uv(R20['door'], 0.5 + y / W, z / H)
        Y = lambda y: half * (W / 2 - 0.075 - y)  # y from the hinge towards the middle
        rows = [0, .06, .10, .56, .60, .72, .76, 1.18, 1.22, 1.34, 1.38, 1.80, 1.84, 1.96, 2.0, 2.24, 2.30]; dep = [0, 0, .03, .03, 0, 0, .03, .03, 0, 0, .03, .03, 0, 0, .03, .03, 0]
        if lod == 2: rows, dep = [0, 2.30], [0, 0]
        for (a, da), (b, db) in zip(zip(rows, dep), zip(rows[1:], dep[1:])):
            for y0, y1, inset in ((0, .06, 0), (.06, 1.075, 1), (1.075, w, 0)) if lod < 2 else ((0, w, 0),):
                xa, xb = (-da, -db) if inset else (0, 0); q = [Vector((xa, Y(y0), z0 + a)), Vector((xa, Y(y1), z0 + a)), Vector((xb, Y(y1), z0 + b)), Vector((xb, Y(y0), z0 + b))]; t = [U(p.y, p.z) for p in q]
                if (q[1] - q[0]).cross(q[2] - q[0]).x < 0: q, t = q[::-1], t[::-1]
                g.quad(q, t, 'C20')
        if lod < 2:  # sides of the recesses, or one looks behind the sheet
            for y, s in ((.06, 1), (1.075, -1)):
                for (a, da), (b, db) in zip(zip(rows, dep), zip(rows[1:], dep[1:])):
                    q = [Vector((x, Y(y), z0 + z)) for x, z in [(0, a)] + [(-da, a)] * (da > 0) + [(-db, b)] * (db > 0) + [(0, b)]]
                    if len(q) < 3: continue
                    if (q[1] - q[0]).cross(q[2] - q[0]).y * half * s > 0: q = q[::-1]
                    g.quad(q, [U(Y(y - s * p.x), p.z) for p in q], 'C20')
        # the body behind it has no front: it would lie in the plane of the recesses and flicker
        i0 = len(g.uv); g.box((-0.03, Y(w / 2), z0 + h / 2), (0.06, w, h), 'C20', 0, skip=((0, 1),)); g.box((-0.02, Y(w + 0.004), z0 + h / 2), (0.05, 0.010, h), 'C20', 0); frame_uv(g, i0, R20['inner'])
        i0 = len(g.uv)
        for y in (0.30, 0.86):
            if lod < 2: g.cyl((0.035, Y(y), 0.10), (0.035, Y(y), H - 0.07), 0.0165, 'C20', 8 if lod == 0 else 4)
            if lod == 0:
                for z in (0.32, 0.95, 1.75, 2.28): g.box((0.02, Y(y), z), (0.05, 0.075, 0.05), 'C20', 0.006)
                for z in (0.115, H - 0.085): g.box((0.034, Y(y), z), (0.045, 0.085, 0.05), 'C20', 0.008)
                d = 1 if y < 0.5 else -1; g.box((0.062, Y(y + d * 0.24), 1.17 if y < 0.5 else 1.07), (0.012, 0.50, 0.035), 'C20', 0.004); g.box((0.045, Y(y + d * 0.42), 1.12), (0.03, 0.05, 0.16), 'C20', 0.004)
        frame_uv(g, i0, R20['galv'])
        if lod == 0:
            i0 = len(g.uv)
            for z in (0.42, 1.02, 1.62, 2.20): g.box((0.012, Y(0.0), z), (0.045, 0.13, 0.085), 'C20', 0.006)
            frame_uv(g, i0, R20['frame'])
        return g
    return make

def container(feet, kind, lod):
    L = 6.058 if feet == 20 else 12.192; m = Mesh(); X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)); post, rb, rt = 0.12, 0.165, 0.075; bev = 0.006 if lod == 0 else 0; flat = lod == 2; hx, hy = L / 2, W / 2
    # sides: panel between bottom and top rail, set back 25 mm
    l, h = L - 2 * post, H - rb - rt; pr = [(0, 0), (l, 0)] if flat else profile(l, 0.278, 0.036, bev)
    for sg in (-1, 1):
        org = Vector((sg * l / 2, sg * (hy - 0.022), rb)); dx = X if sg < 0 else -X; nrm = Y * sg
        def U(s, t):
            v = (rb + t * h) / H; q = (post + s * l) / L
            if feet == 20: return uv(R20['side'], q, v)
            return uv(R40['a'], q * 2, v) if q <= 0.5 else uv(R40['b'], q * 2 - 1, v)
        if feet == 40:  # cut the profile at the half so no quad spans both rows
            pr2 = []; mid = l / 2
            for (s0, d0), (s1, d1) in zip(pr, pr[1:]):
                pr2.append((s0, d0))
                if s0 < mid - 1e-6 < s1 - 2e-6: pr2.append((mid, d0 + (d1 - d0) * (mid - s0) / (s1 - s0)))
            pr2.append(pr[-1])
            lo = [p for p in pr2 if p[0] <= mid + 1e-6]; hi = [p for p in pr2 if p[0] >= mid - 1e-6]
            wall(m, org, dx, Z, nrm, l, h, lo, lambda s, t: uv(R40['a'], (post + s * l) / L * 2, (rb + t * h) / H), 'C40'); wall(m, org, dx, Z, nrm, l, h, hi, lambda s, t: uv(R40['b'], (post + s * l) / L * 2 - 1, (rb + t * h) / H), 'C40')
        else: wall(m, org, dx, Z, nrm, l, h, pr, U, 'C20')
        if kind == 'tunnel': wall(m, org + nrm * -0.004, dx, Z, -nrm, l, h, [(s, -d) for s, d in pr], lambda s, t: uv(R20['inner'], (s * (2 if feet == 40 else 1)) % 1.0000001 if s < 1 else 1, t), 'C20') if feet == 20 else [wall(m, org + nrm * -0.004, dx, Z, -nrm, l, h, [(s, -d) for s, d in pp], (lambda k: lambda s, t: uv(R20['inner'], s * 2 - k, t))(k), 'C20') for k, pp in ((0, lo), (1, hi))]
    # roof: shallow corrugation across the length
    rp = [(0, 0), (l, 0)] if lod else profile(l, 0.42, 0.018, 0.004); w = W - 0.09
    def roofuv(a, b): return uv(R40['roof'], a, b) if feet == 40 else uv(R20['roof'], a, b)
    wall(m, Vector((-l / 2, -w / 2, H - 0.012)), X, Y, Z, l, w, rp, roofuv, 'C40' if feet == 40 else 'C20')
    if kind == 'tunnel': m.quad([Vector((-hx + .02, hy - .01, H - rt - .002)), Vector((hx - .02, hy - .01, H - rt - .002)), Vector((hx - .02, -hy + .01, H - rt - .002)), Vector((-hx + .02, -hy + .01, H - rt - .002))], [uv(R20['inner'], *t) for t in ((0, .1), (1, .1), (1, .95), (0, .95))], 'C20')
    else: m.quad([Vector((-hx + .1, hy - .05, 0.05)), Vector((hx - .1, hy - .05, 0.05)), Vector((hx - .1, -hy + .05, 0.05)), Vector((-hx + .1, -hy + .05, 0.05))], [uv(R20['dark'], *t) for t in ((0, 0), (1, 0), (1, 1), (0, 1))], 'C20')
    # frame; the rails stay 3 mm behind the corner castings and rise 4 mm above the roof, or they flicker where they meet
    i0 = len(m.uv); b = 0.008 if lod == 0 else 0
    for sy in (-1, 1):
        m.box((0, sy * (hy - 0.033), rb / 2 + 0.018), (L - 0.3, 0.06, rb - 0.036), 'C20', b); m.box((0, sy * (hy - 0.033), H - rt / 2 - 0.004), (L - 0.3, 0.06, rt - 0.008), 'C20', b)
        for sx in (-1, 1):
            m.box((sx * (hx - post / 2 - 0.004), sy * (hy - 0.045), H / 2), (post, 0.082, H - 0.23), 'C20', b)
            for z in (0.059, H - 0.059): m.box((sx * (hx - 0.089), sy * (hy - 0.081), z), (0.178, 0.162, 0.118), 'C20', 0.012 if lod == 0 else 0)
    for sx in (-1, 1): m.box((sx * (hx - 0.05), 0, rb / 2 + 0.02), (0.09, W - 0.32, rb - 0.04), 'C20', b); m.box((sx * (hx - 0.05), 0, H - 0.06), (0.09, W - 0.32, 0.10), 'C20', b)
    frame_uv(m, i0, R20['frame'])
    if lod == 0:  # corner casting holes
        i0 = len(m.uv)
        for sx in (-1, 1):
            for sy in (-1, 1):
                for z in (0.059, H - 0.059): m.box((sx * (hx - 0.0005), sy * (hy - 0.081), z), (0.003, 0.05, 0.072), 'C20', 0); m.box((sx * (hx - 0.089), sy * (hy - 0.0005), z), (0.072, 0.003, 0.05), 'C20', 0)
                m.box((sx * (hx - 0.089), sy * (hy - 0.081), H - 0.0005), (0.11, 0.055, 0.003), 'C20', 0)
        for sy in (-1, 1):
            for x in (-0.9, 0.9): m.box((x * (1 if feet == 20 else 1.1), sy * (hy + 0.0005), 0.09), (0.35, 0.003, 0.095), 'C20', 0)  # forklift pockets
        frame_uv(m, i0, R20['dark'])
    mk = door(lod)
    if kind == 'closed':
        ph = H - rb - 0.11; w = W - 0.2; fp = [(0, 0), (w, 0)] if flat else profile(w, 0.27, 0.045, bev); wall(m, Vector((-hx + 0.02, w / 2, rb)), -Y, Z, -X, w, ph, fp, lambda s, t: uv(R20['front'], (0.1 + s * w) / W, (rb + t * ph) / H), 'C20')
        for sg in (-1, 1): m.add(mk(sg), Matrix.Translation((hx - 0.055, 0, 0)))
    else:
        for end in (1, -1):
            E = Matrix.Rotation(0 if end > 0 else math.pi, 4, 'Z')
            for sg, ang in ((-1, 266), (1, 268)):
                hinge = Vector((hx - 0.02, sg * (W / 2 + 0.075), 0)); leaf = Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(sg * ang), 4, 'Z') @ Matrix.Translation((0.03, -sg * (W / 2 - 0.075), 0)); m.add(mk(sg), E @ leaf)
        m.quad([Vector((-hx + .02, -hy + .01, 0.168)), Vector((hx - .02, -hy + .01, 0.168)), Vector((hx - .02, hy - .01, 0.168)), Vector((-hx + .02, hy - .01, 0.168))], [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)], 'Floor')
        m.quad([Vector((-hx + .1, hy - .05, 0.05)), Vector((hx - .1, hy - .05, 0.05)), Vector((hx - .1, -hy + .05, 0.05)), Vector((-hx + .1, -hy + .05, 0.05))], [uv(R20['dark'], *t) for t in ((0, 0), (1, 0), (1, 1), (0, 1))], 'C20')
    return m

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]; light = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'containers_light.npz'); light = np.load(light) if os.path.exists(light) else {}
    for feet in (20, 40):
        for kind in ('closed', 'tunnel'):
            reset(); objs = []
            for lod in range(3):
                g = container(feet, kind, lod); n = f'Container{feet}_{kind}_LOD{lod}'
                if n in light: assert len(light[n]) == len(g.uv), n + ': other faces than when the map was baked, see the top of this file'; g.light = light[n] / 65535
                objs.append(g.object(n))
            export(objs, f'{out}/SM_Container{feet}_{kind}.fbx')
