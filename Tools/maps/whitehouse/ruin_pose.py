"""The dead who stay down: bodies of the game (Assets/Game/Characters/Source~/Bodies, Rocketbox, MIT), laid on the floor by hand and frozen into still, cheap meshes.
Step 1 of 2: poses the bones, lets limbs rest on the floor and cloth hang, paints three weeks of cold on the picture (dry blood, dust, rime on what looks up).
  S/venv/bin/python Tools/maps/whitehouse/ruin_pose.py [Name ...]      then ruin_bodies.py in Blender makes the kits
Unity's axes: x right, y up, z forward. A lying body has its head towards +X. Directions on the floor: degrees from +X towards +Z."""
import os, sys, numpy as np
from PIL import Image, ImageFilter
Image.MAX_IMAGE_PIXELS = None
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); sys.path.insert(0, ROOT + '/Tools/characters'); sys.path.insert(0, ROOT + '/Tools')
import hsb
from rig import *
from undead import rasterize, Noise3
from where import folder
BODIES = ROOT + '/Assets/Game/Characters/'; OUT = folder('raw/whitehouse/bodies'); TEX = ROOT + '/Assets/Game/Maps/WhiteHouse/Textures/'
unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
def frame(up, fwd): u = unit(up); f = np.asarray(fwd, float); f = unit(f - u * (f @ u)); return m2q(np.stack([np.cross(u, f), u, f], 1))      # columns: right, up, forward
def lie(roll, az=0, pitch=0):
    """Head towards az; roll 0 on the back, 180 on the face, 90 on the left side, -90 on the right side; pitch lifts the head end."""
    a, p, r = np.radians([az, pitch, roll]); u = np.array([np.cos(a) * np.cos(p), np.sin(p), np.sin(a) * np.cos(p)]); s = np.array([-np.sin(a), 0, np.cos(a)]); n = np.cross(s, u); return frame(u, n * np.cos(r) * (1 if n[1] > 0 else -1) + s * np.sin(r))
def stand(az=90, lean=0, side=0):
    """Upright, looks towards az, lean > 0 forward, side > 0 to his right."""
    a, l, s = np.radians([az, lean, side]); f = np.array([np.cos(a), 0, np.sin(a)]); r = np.cross([0, 1, 0], f); u = np.array([0, 1., 0]) * np.cos(l) * np.cos(s) + f * np.sin(l) + r * np.sin(s); return frame(u, f)
def flat(az, e=0): a, e = np.radians([az, e]); return np.array([np.cos(a) * np.cos(e), np.sin(e), np.sin(a) * np.cos(e)])
def slerp(a, b, t):
    d = float(a @ b); b = b if d >= 0 else -b; d = min(1, abs(d)); o = np.arccos(d); return unit(a + (b - a) * t) if o < 1e-3 else (np.sin((1 - t) * o) * a + np.sin(t * o) * b) / np.sin(o)

class Body:
    def __init__(s, name):
        h, a = hsb.read(BODIES + f'Source~/Bodies/{name}.hsb'); s.name, s.j = name, a['joints'].astype(float); g = lambda k: a['lod0.' + k]; idx = g('idx').reshape(-1, 3); part = g('col')[:, 0] // 8; idx = idx[(part[idx] < 7).all(1)]; use = np.unique(idx); new = np.zeros(len(part), int); new[use] = np.arange(len(use))
        s.near = np.zeros(len(use));
        s.idx = new[idx]; s.v, s.n, s.uv = [g(k)[use].astype(float) for k in ('pos', 'nrm', 'uv')]; s.w = np.zeros((len(use), NB)); [np.add.at(s.w, (np.arange(len(use)), g('bi')[use][:, c]), g('bw')[use][:, c]) for c in range(4)]
    def solve(s, P):
        """P: hips, chest, head = turns; h = height of the hips; limbs = {bone: (direction on the floor, height of its far end, where its front looks)}."""
        Q = np.zeros((NB, 4)); X = np.zeros((NB, 3)); j = s.j; c, hd = P['chest'], P['head']; Q[I['Hips']] = P['hips']; X[I['Hips']] = (0, P['h'], 0)
        def put(b): p = PARENTS[I[b]]; X[I[b]] = X[p] + qrot(Q[p], j[I[b]] - j[p]); return p
        for b, t in (('Spine', .3), ('Spine1', .65), ('Spine2', 1)): put(b); Q[I[b]] = slerp(P['hips'], c, t)
        put('Neck'); Q[I['Neck']] = qmul(P.get('nod', np.array([0, 0, 0, 1.])), slerp(c, hd, .45)); put('Head'); Q[I['Head']] = qmul(P.get('nod', np.array([0, 0, 0, 1.])), hd); put('Jaw'); Q[I['Jaw']] = qmul(Q[I['Head']], qx(P.get('jaw', 8)))
        for sd in 'LR':
            for b, nx in (('Clavicle', None), ('UpperArm', 'Forearm'), ('Forearm', 'Hand'), ('Hand', 'Middle1'), ('Thigh', 'Calf'), ('Calf', 'Foot'), ('Foot', 'Toe'), ('Toe', None)):
                n = f'{sd}_{b}'; p = put(n); Q[I[n]] = Q[p]; a = P['limbs'].get(n)
                if b == 'Clavicle' and a: Q[I[n]] = qmul(Q[p], euler(*a)); continue
                if not a or not nx: continue
                az, far, look = a; r = j[I[f'{sd}_{nx}']] - j[I[n]]; L = np.linalg.norm(r); y = np.clip((far - X[I[n]][1]) / L, -.985, .985); d = flat(az, np.degrees(np.arcsin(y))); f0 = np.array([0, 0, 1.])
                if b == 'Foot': Q[I[n]] = qmul(m2q(np.stack([np.cross(d, unit(look - d * (look @ d))), d, unit(look - d * (look @ d))], 1)), qinv(m2q(np.stack([np.cross(unit(r), unit([0, 1, 0] - unit(r) * unit(r)[1])), unit(r), unit([0, 1, 0] - unit(r) * unit(r)[1])], 1)))); continue      # its front = where the instep looks
                if np.isscalar(look): r1 = unit(qrot(Q[p], r)); ax = np.cross(r1, d); c_ = float(r1 @ d); sw = aa(ax, np.degrees(np.arctan2(np.linalg.norm(ax), c_))) if np.linalg.norm(ax) > 1e-5 else np.array([0, 0, 0, 1.]); Q[I[n]] = qmul(aa(d, look), qmul(sw, Q[p])); continue
                rr = unit(r); g0 = unit(f0 - rr * (f0 @ rr)); look = np.asarray(look, float); g1 = unit(look - d * (look @ d)); Q[I[n]] = m2q(np.stack([np.cross(d, g1), d, g1], 1) @ np.stack([np.cross(rr, g0), rr, g0], 1).T)
            cu = P.get('curl', {}).get(sd, 26); sg = 1 if sd == 'L' else -1
            for k, f in enumerate(FINGERS):
                for q in (1, 2, 3): n = f'{sd}_{f}{q}'; p = put(n); Q[I[n]] = qmul(Q[p], qz(sg * cu * (.8 + .14 * k) * (1, 1.25, .8)[q - 1]) if f != 'Thumb' else euler(0, -sg * cu * .35, sg * cu * .2))
        return Q, X
    def skin(s, Q, X):
        p = np.zeros_like(s.v); n = np.zeros_like(s.n)
        for b in range(NB):
            k = s.w[:, b:b + 1]
            if k.max() > 0: p += k * (X[b] + qrot(Q[b], s.v - s.j[b])); n += k * qrot(Q[b], s.n)
        return p, norm(n)
    def pose(s, P):
        P = dict(P); W = lambda *b: s.w[:, [I[x] for x in b]].sum(1) > .6; torso, head = W('Hips', 'Spine', 'Spine1', 'Spine2'), W('Head', 'Jaw'); sink = P.get('sink', .012)
        for _ in range(0 if P.get('fix') else 3):                                                                                  # the trunk lies on the floor, a little pressed in; then the head finds it
            p, n = s.skin(*s.solve(P)); P['h'] -= np.percentile(p[torso, 1], 1.5) + sink
        if P.get('rest', True):
            Q, X = s.solve(P); u = X[I['Head']] - X[I['Neck']]; ax = np.cross([0, 1, 0], unit([u[0], 0, u[2]])); lo, hi = -75., 75.; low = lambda a: np.percentile(s.skin(*s.solve({**P, 'nod': aa(ax, a)}))[0][head, 1], 1)
            if low(20) < low(-20): ax = -ax
            for _ in range(12): m = (lo + hi) / 2; lo, hi = (m, hi) if low(m) < -.004 else (lo, m)
            P['nod'] = aa(ax, hi); print('   head turned by', round(hi, 1), 'to the floor')
        Q, X = s.solve(P); p, n = s.skin(Q, X); s.X = X; return p, n
def cells(p, r): k = np.floor(p / r).astype(int); return k
def weld(p): _, i = np.unique(np.round(p * 5000).astype(int), axis=0, return_inverse=True); return i.ravel()
def gown(b, p, box, nx=30, nz=24, hem=.05, spread=.30, seed=2):
    """The bell of a gown, sewn for walking, is taken off below the hips; a sheet that has fallen over the legs takes its place. box = its field of the picture (u0, v0, u1, v1). Head towards +X."""
    from scipy.ndimage import gaussian_filter
    u = b.uv; g = (u[:, 0] > box[0]) & (u[:, 0] < box[2]) & (u[:, 1] > box[1]) & (u[:, 1] < box[3]); X0 = b.X[I['Hips']][0]; x1 = X0 + .02; foot = min(b.X[I[s + '_Foot']][0] for s in 'LR'); x0 = foot - hem; body = p[~g]; near = p[g & (np.abs(p[:, 0] - X0) < .10)]; lo, hi = near[:, 2].min(), near[:, 2].max(); t = np.linspace(0, 1, nx + 1)
    legs = body[(body[:, 0] < X0) & (body[:, 0] > x0)]; mid = np.array([(lambda q: (q.min(), q.max()) if len(q) else (lo, hi))(legs[np.abs(legs[:, 0] - (x1 + (x0 - x1) * a)) < .07][:, 2]) for a in t]); a_ = gaussian_filter(np.minimum(mid[:, 0], lo + .06) - .035 - spread * .35 * t ** 1.3, 3, mode='nearest'); z_ = gaussian_filter(np.maximum(mid[:, 1], hi - .06) + .035 + spread * .65 * t ** 1.3, 3, mode='nearest'); tuck = np.clip(1 - t / .16, 0, 1) ** 1.5; a_, z_ = a_ + (lo + .015 - a_) * tuck, z_ + (hi - .015 - z_) * tuck      # it comes out from under the bodice
    v = np.linspace(0, 1, nz + 1); T, V = np.meshgrid(t, v, indexing='ij'); no = Noise3(seed); ragged = .05 * (no(np.stack([V * 5, V * 0, V * 0], -1), 1., 2) - .5) + .03 * np.sin(V * 23); PX = x1 + (x0 - x1) * T + ragged * T ** 3; PZ = a_[:, None] + (z_ - a_)[:, None] * V; every = np.concatenate([body, p[g & (p[:, 0] > X0 - .14)]])
    H = np.zeros_like(PX)
    for i in range(nx + 1):
        for k in range(nz + 1): d = np.hypot(every[:, 0] - PX[i, k], every[:, 2] - PZ[i, k]); q = d < .040; H[i, k] = every[q, 1].max() if q.any() else 0
    F = np.maximum(gaussian_filter(H, (3.2, 1.6), mode='nearest'), gaussian_filter(H, .8, mode='nearest')); edge = np.clip(np.minimum(V, 1 - V) * 7, 0, 1) ** .6; folds = (.012 * np.sin(V * 41 + 3 * T + 4 * no(np.stack([T * 2, V * 3, T * 0], -1), 1., 2)) + .008 * np.sin(V * 73 - 5 * T)) * np.clip(T * 3, .15, 1); Y = np.maximum(.004, (F + .012 + folds + .010) * edge); Y = np.maximum(.004, Y - .045 * np.clip(1 - T / .10, 0, 1)); Q = np.stack([PX, Y, PZ], -1).reshape(-1, 3)
    at = lambda i, k: i * (nz + 1) + k; n0 = len(p); idx = np.array([[at(i, k), at(i, k + 1), at(i + 1, k + 1)] for i in range(nx) for k in range(nz)] + [[at(i, k), at(i + 1, k + 1), at(i + 1, k)] for i in range(nx) for k in range(nz)]); f = np.cross(Q[idx[:, 1]] - Q[idx[:, 0]], Q[idx[:, 2]] - Q[idx[:, 0]])[:, 1]; idx = idx if np.median(f) > 0 else idx[:, ::-1]
    legs = b.w[:, [I[x + y] for x in ('L_', 'R_') for y in ('Thigh', 'Calf')]].sum(1) > .5; off = (g & (p[:, 0] < X0 - .06)) | (~g & legs & (p[:, 0] < X0 - .03) & (p[:, 0] > x0 + .07)); b.idx = b.idx[~off[b.idx].any(1)]; b.idx = np.concatenate([b.idx, idx + n0]); UV = np.stack([box[0] + .01 + (box[2] - box[0] - .02) * V, box[3] - .01 - (box[3] - box[1] - .02) * T], -1).reshape(-1, 2); b.uv = np.concatenate([b.uv, UV]); return np.concatenate([p, Q])
def settle(p):
    """Nothing below the floor: what is pressed in spreads a little instead."""
    low = np.clip(.006 - p[:, 1], 0, .08); c = p[:, [0, 2]].mean(0); p = p.copy(); p[:, 1] = np.maximum(p[:, 1], .003 + .0 * low); return p
def normals(p, idx):
    k = weld(p); f = np.cross(p[idx[:, 1]] - p[idx[:, 0]], p[idx[:, 2]] - p[idx[:, 0]]); a = np.zeros((k.max() + 1, 3)); [np.add.at(a, k[idx[:, c]], f) for c in range(3)]; return norm(a)[k]
def paint(b, name, p, n, frost=.7, dust=.5, size=(2048, 1024), seed=1, wash=None, suit=None):
    """Blood goes brown, skin goes grey, dust and rime settle on what looks up."""
    f = [x for e in ('png', 'jpg') if os.path.exists(x := f'{BODIES}Bodies/{b.name}/T_{b.name}_BC.{e}')][0]; im = Image.open(f).convert('RGBA'); al = np.asarray(im.getchannel('A').resize(size, Image.LANCZOS)); a = np.asarray(im.convert('RGB').resize(size, Image.LANCZOS), np.float32) / 255; W, H = size; mas = np.asarray(Image.open(f'{BODIES}Bodies/{b.name}/T_{b.name}_MAS.png').resize(size, Image.LANCZOS), np.float32) / 255
    r, g_, b_ = a[..., 0], a[..., 1], a[..., 2]; st = lambda x, lo, hi: (lambda t: t * t * (3 - 2 * t))(np.clip((x - lo) / (hi - lo), 0, 1)); skin = 1 - np.clip(mas[..., 2] * 2.4, 0, 1) * (mas[..., 2] < .55); eye = st(mas[..., 2], .58, .7)
    red = st((r - np.maximum(g_, b_)) / (r + .02), .48, .70) * (wash is None); l = a.mean(-1, keepdims=True); dry = np.array([.115, .050, .036]) * (.55 + 1.6 * l); a = a * (1 - red[..., None] * .88) + dry * red[..., None] * .88
    cloth = 1 - skin[..., None]
    if wash is not None: red2 = st((r - np.maximum(g_, b_)) / (r + .02), .80, .90) * st(.35 - r, 0, .12); a = a * (1 - red2[..., None]) + dry * red2[..., None]; a = a * (1 - .55 * cloth) + (l * np.array(wash)) * .55 * cloth
    a = a * (1 - eye[..., None]) + np.array([.42, .43, .43]) * eye[..., None]; s_ = skin[..., None] * (1 - red[..., None]) * .45; l = a.mean(-1, keepdims=True); a = a * (1 - s_) + (l * np.array([.92, .98, 1.06])) * s_
    if suit is not None: q = (cloth[..., 0] * (1 - red) * st(a.mean(-1), .42, .24))[..., None]; a = a * (1 - q) + a.mean(-1, keepdims=True) * np.array(suit) * q      # the dark cloth of a suit in its own colour, the blouse stays white
    val, cov = rasterize(b.uv[b.idx].copy(), np.concatenate([p, n], 1)[b.idx].astype(np.float32), W, H); no = Noise3(seed); P = val[..., :3]; up = val[..., 4]; big, fine = no(P, 7., 5, .62), no(P, 90., 3, .7); u = st(up, .05, .85)
    d = (.12 + .88 * u) * (.50 + .50 * st(big * .6 + fine * .4, .25, .75)) * (.35 + .65 * dust); a = a * (1 - d[..., None] * .50) + np.array([.40, .385, .36]) * d[..., None] * .50
    k = u ** 1.5 * st(big * .62 + fine * .38, .30, .95) * frost; a = a * (1 - k[..., None] * .52) + np.array([.62, .66, .70]) * k[..., None] * .52; edge = st(.05 - P[..., 1], 0, .05) * st(big, .35, .65) * .55; a = a * (1 - edge[..., None]) + np.array([.10, .075, .055]) * edge[..., None]
    a = a * (.45 + .55 * mas[..., 1:2]); m = ~cov
    for _ in range(10): bl = np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')).filter(ImageFilter.MaxFilter(3)), np.float32) / 255; break
    png = b.uv.shape[0] and (al < 250).mean() > .001; out = Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')); f = f'{TEX}T_{name}_BC.' + ('png' if png else 'jpg')
    if png: out.putalpha(Image.fromarray(al)); out.save(f)
    else: out.save(f, quality=92)
    Image.open(f'{BODIES}Bodies/{b.name}/T_{b.name}_N.png').convert('RGB').resize(size, Image.LANCZOS).save(f'{TEX}T_{name}_N.png'); print('  painted', os.path.basename(f), 'cut out' if png else '')
UP = np.array([0, 1., 0]); FEET, HEAD = np.array([-1., 0, 0]), np.array([1., 0, 0]); RI, LE = np.array([0, 0, 1.]), np.array([0, 0, -1.])
def go(name, body, P, box=None, bare=None, more=None, veil=None, **k):
    """box: the gown is laid over the legs (gown); bare: a gown that is left out, something else covers it; more(b, p, n): list of (points, uvs, triangles, material) that lie on the body."""
    b = Body(body); p, n = b.pose(P)
    if bare: g = (b.uv[:, 0] > bare[0]) & (b.uv[:, 0] < bare[2]) & (b.uv[:, 1] > bare[1]) & (b.uv[:, 1] < bare[3]); b.idx = b.idx[~g[b.idx].any(1)]
    if box: p = gown(b, p, box)
    p = settle(p); n = normals(p, b.idx); c = P.get('centre', 'xz'); lo, hi = p.min(0), p.max(0)
    if 'x' in c: p[:, 0] -= (lo[0] + hi[0]) / 2
    if 'z' in c: p[:, 2] -= (lo[2] + hi[2]) / 2
    else: p[:, 2] -= lo[2] - .01
    if 'back' in P: p = p + [0, 0, P['back']]
    ex = {f'{a}{i}': v for i, e in enumerate(more(b, p, n) if more else []) for a, v in zip(('ep', 'eu', 'ei', 'em'), e)};
    if veil: b.idx = b.idx[~veil(p)[b.idx].all(1)]      # what lies under the blanket is not drawn, so it cannot come through
    np.savez(f'{OUT}/{name}.npz', p=p, uv=b.uv, idx=b.idx, **ex); print('@@', name, 'size', np.round(p.max(0) - p.min(0), 2), len(b.idx), 'tris', flush=True)
    if '--notex' not in sys.argv: paint(b, name, p, n, **k)
def guest_man():
    """Fell on his back, one arm over his head, one knee dropped outwards."""
    go('BodyGuestMan', 'Dead_Guest_1', dict(h=.12, hips=lie(-6), chest=lie(9, 5), head=lie(52, 14), jaw=6, curl=dict(L=30, R=22), limbs={
        'R_UpperArm': (62, .05, 0), 'R_Forearm': (22, .045, 20), 'R_Hand': (6, .040, 0), 'L_UpperArm': (-128, .055, 0), 'L_Forearm': (-196, .17, 0), 'L_Hand': (-214, .185, 0),
        'R_Thigh': (158, .155, UP + RI * .9), 'R_Calf': (-166, .075, RI + UP * .5), 'R_Foot': (150, .05, UP * .4 + HEAD), 'L_Thigh': (184, .075, UP + LE * .3), 'L_Calf': (181, .065, UP + LE * .35), 'L_Foot': (206, .10, HEAD * .3 + UP)}), frost=.75, dust=.6, seed=3)
def guest_woman():
    """On her side with her face in the crook of the arm, as if asleep."""
    go('BodyGuestWoman', 'Dead_Lady_1', dict(h=.16, hips=lie(-112), chest=lie(-132, 6), head=lie(-128, 24), jaw=5, curl=dict(L=34, R=24), limbs={
        'R_UpperArm': (30, .045, 0), 'R_Forearm': (-38, .045, 0), 'R_Hand': (-52, .035, 0), 'L_UpperArm': (-70, .13, 0), 'L_Forearm': (-20, .045, 0), 'L_Hand': (-8, .030, 0),
        'L_Thigh': (-148, .115, LE + UP * .2), 'L_Calf': (146, .065, LE + UP * .2), 'L_Foot': (160, .05, LE), 'R_Thigh': (-164, .070, LE), 'R_Calf': (166, .055, LE), 'R_Foot': (178, .045, LE)}), box=(.64, .0, 1, .26), wash=(1.25, .42, .46), frost=.55, dust=.45, seed=5)
def guard():
    """Face down, one arm reaching forward, the other under him."""
    go('BodyGuard', 'Dead_Detail', dict(h=.16, hips=lie(176), chest=lie(188, -4), head=lie(116, 8), jaw=10, curl=dict(L=40, R=18), limbs={
        'R_UpperArm': (-38, .055, 0), 'R_Forearm': (-10, .045, 0), 'R_Hand': (2, .030, 0), 'L_UpperArm': (138, .075, 0), 'L_Forearm': (172, .045, 0), 'L_Hand': (196, .035, 0),
        'R_Thigh': (-158, .075, UP * -1 + LE * .5), 'R_Calf': (152, .070, LE + UP * -.4), 'R_Foot': (166, .050, LE + FEET * -.2), 'L_Thigh': (174, .080, UP * -1), 'L_Calf': (178, .085, UP * -1 + RI * .3), 'L_Foot': (160, .035, HEAD * -.2 - UP)}), frost=.6, dust=.7, seed=7)
def seated():
    """Slid down a wall, legs out, chin on the chest."""
    go('BodySeated', 'Dead_Waiter', dict(h=.13, centre='x', rest=False, sink=.02, hips=stand(90, -24), chest=stand(92, -4, 5), head=stand(102, 46, 14), jaw=10, curl=dict(L=30, R=24), limbs={
        'R_UpperArm': (18, .235, 0), 'R_Forearm': (62, .055, 0), 'R_Hand': (74, .035, 0), 'L_UpperArm': (176, .30, 0), 'L_Forearm': (62, .215, 0), 'L_Hand': (40, .20, 0),
        'R_Thigh': (74, .075, UP + RI * 0), 'R_Calf': (80, .065, UP + HEAD * .4), 'R_Foot': (68, .15, UP - RI * .3), 'L_Thigh': (112, .30, UP + FEET * .3), 'L_Calf': (84, .070, UP + FEET * .2 + RI * .5), 'L_Foot': (98, .035, UP)}), frost=.35, dust=.75, seed=9)
def chair_a():
    """Sits upright in P_ChairExecutive (origin of the chair), chin on the chest, arms on the rests."""
    go('BodyChairA', 'Dead_Clerk', dict(h=.60, fix=True, centre='', rest=False, back=-.185, hips=stand(90, -12), chest=stand(88, -13, -4), head=stand(80, 44, -14), jaw=8, curl=dict(L=30, R=26), limbs={
        'R_UpperArm': (20, .745, 0), 'R_Forearm': (84, .715, 0), 'R_Hand': (92, .690, 0), 'L_UpperArm': (160, .745, 0), 'L_Forearm': (97, .715, 0), 'L_Hand': (90, .690, 0),
        'R_Thigh': (80, .53, UP), 'R_Calf': (84, .085, RI + UP * .3), 'R_Foot': (76, .035, UP), 'L_Thigh': (104, .53, UP), 'L_Calf': (104, .085, RI + UP * .3), 'L_Foot': (108, .035, UP)}), frost=.25, dust=.85, seed=11)
def chair_b():
    """Fallen forward from the same chair onto a table 0.76 high, 0.35 before the chair; the right arm hangs."""
    go('BodyChairB', 'Dead_Secretary', dict(h=.59, fix=True, centre='', rest=False, back=-.12, hips=stand(90, 34), chest=stand(90, 79), head=lie(152, 78, -10), jaw=8, curl=dict(L=22, R=30), limbs={
        'R_UpperArm': (20, .60, 0), 'R_Forearm': (60, .36, 0), 'R_Hand': (60, .28, 0), 'L_UpperArm': (112, .815, 0), 'L_Forearm': (60, .80, 0), 'L_Hand': (40, .785, 0),
        'R_Thigh': (82, .53, UP), 'R_Calf': (90, .085, RI + UP * .3), 'R_Foot': (80, .035, UP), 'L_Thigh': (102, .53, UP), 'L_Calf': (110, .085, RI + UP * .3), 'L_Foot': (112, .035, UP)}), frost=.25, dust=.85, seed=13)
def blanket(p, prof, half=.31, nx=22, nv=30, mat='LinenGrey', seed=1, cell=.055):
    """A blanket over somebody who sits: prof = [(y, z, direction in degrees: 0 forward, 90 up)] from the chest over the lap to the floor, inside the body; from there it is pushed outwards until it lies on him."""
    from scipy.ndimage import gaussian_filter, maximum_filter
    P = np.array(prof, float); t = np.linspace(0, len(P) - 1, nv + 1); Y, Z, A = [np.interp(t, np.arange(len(P)), P[:, c]) for c in range(3)]; x = np.linspace(-half, half, nx + 1); E = np.zeros((nx + 1, nv + 1)); N = np.stack([np.sin(np.radians(A)), np.cos(np.radians(A))], 1); no = Noise3(seed)
    for i in range(nx + 1):
        for k in range(nv + 1): d = p - [x[i], Y[k], Z[k]]; al = d[:, 1] * N[k, 0] + d[:, 2] * N[k, 1]; si = np.hypot(d[:, 0], d[:, 1] * N[k, 1] - d[:, 2] * N[k, 0]); q = (si < cell) & (al > 0); E[i, k] = al[q].max() if q.any() else .05
    M = maximum_filter(E, 3); E = np.maximum(gaussian_filter(M, (1.5, 1.2)), E + .004); X_, V = np.meshgrid(x, np.linspace(0, 1, nv + 1), indexing='ij'); fold = .012 * np.sin(X_ * 34 + V * 5 + 5 * no(np.stack([X_ * 3, V * 2, V * 0], -1), 1., 2)) * np.clip(V * 2, .2, 1) + .008 * np.sin(X_ * 71 - V * 9); E = E + .014 + fold - .17 * np.clip((np.abs(X_) / half - .66) / .34, 0, 1) ** 1.6; Q = np.stack([X_ * (1 + .10 * V) + .02 * np.sin(V * 9), np.maximum(.008, np.minimum.accumulate(Y + E * N[:, 0], 1)), np.maximum.accumulate(Z + E * N[:, 1] - np.maximum(0, V - .72) * .25, 1)], -1).reshape(-1, 3); at = lambda i, k: i * (nv + 1) + k
    idx = np.array([t_ for i in range(nx) for k in range(nv) for t_ in ((at(i, k), at(i, k + 1), at(i + 1, k + 1)), (at(i, k), at(i + 1, k + 1), at(i + 1, k)))]); f = np.cross(Q[idx[:, 1]] - Q[idx[:, 0]], Q[idx[:, 2]] - Q[idx[:, 0]]); idx = idx if (f[:, 1] + f[:, 2]).sum() > 0 else idx[:, ::-1]; one = mat == 'ClothStained'; uv = np.stack([(X_ / half / 2 + .5) * (1 if one else 2 * half), V * (1 if one else 1.5)], -1).reshape(-1, 2); return Q, uv, idx, mat
def snowcap(b, p, low=.56, thick=.034, up=.52):
    """Snow that has settled on whoever does not move: lies on what looks up, thin at its edge."""
    n = normals(p, b.idx); k = weld(p); no = Noise3(8); a = np.clip((n[:, 1] - up) / .35, 0, 1) * np.clip((p[:, 1] - low) / .08, 0, 1); h = a * (.35 + .9 * no(p, 14., 3)); T = b.idx[(h[b.idx] > .20).any(1)]; m = np.bincount(k, h) / np.maximum(1, np.bincount(k)); h = m[k]; q = p + n * (h * thick - .005)[:, None] + [0, .35, 0] * (h * thick)[:, None]; return q, np.stack([p[:, 0] + p[:, 1] * .3, p[:, 2]], -1), T, 'Snow'
def arm_under():
    """Only an arm: reaches out from below a barricade, palm down. Origin where it comes out, hand to +Z. Wears the picture of BodyGuestMan."""
    b = Body('Dead_Guest_1'); P = dict(h=.14, rest=False, hips=lie(180), chest=lie(180), head=lie(180), curl=dict(L=20, R=13), limbs={'R_UpperArm': (6, .055, 0), 'R_Forearm': (-7, .045, 0), 'R_Hand': (-20, .030, 0)}); p, n = b.pose(P); keep = b.w[:, [I[x] for x in BONES if x.startswith('R_') and x[2:] not in ('Clavicle', 'Thigh', 'Calf', 'Foot', 'Toe')]].sum(1) > .5; e = b.X[I['R_Forearm']]; keep &= p[:, 0] > e[0] - .16
    b.idx = b.idx[keep[b.idx].all(1)]; used = np.unique(b.idx); new = np.zeros(len(p), int); new[used] = np.arange(len(used)); p = settle(p[used]); p = np.stack([-(p[:, 2] - e[2]), p[:, 1], p[:, 0] - (e[0] - .12)], 1); np.savez(f'{OUT}/ArmUnder.npz', p=p, uv=b.uv[used], idx=new[b.idx]); print('@@ ArmUnder', np.round(p.min(0), 2), np.round(p.max(0), 2), len(b.idx), 'tris')
SEAT = [(1.04, -.31, 0), (.92, -.29, 0), (.80, -.22, 15), (.70, -.10, 60), (.65, .00, 84), (.60, .10, 45), (.40, .11, 5), (.05, .10, 0)]      # the seat is tipped up under him, its edge 0.66 high
veil_ = lambda p: (p[:, 1] < 1.0) & (p[:, 2] > -.29) & (np.abs(p[:, 0]) < .30)
below = lambda b, p: p[np.isin(np.arange(len(p)), b.idx) & (b.w[:, [I[x] for x in ('Head', 'Jaw', 'Neck')]].sum(1) < .2)]
def seat(name, body, head, arms, h=.70, knee=.665, toe=.12, **k): go(name, body, dict(h=h, fix=True, centre='', rest=False, back=-.27, hips=stand(90, -18), jaw=10, curl=dict(L=30, R=30), head=head, chest=stand(90, -14), limbs={**arms, 'R_Thigh': (84, knee, UP), 'R_Calf': (90, .17, RI + UP * .3), 'R_Foot': (84, toe, UP), 'L_Thigh': (97, knee, UP), 'L_Calf': (92, .17, RI + UP * .3), 'L_Foot': (98, toe, UP)}), frost=.35, dust=.9, **k)
LAP = {'R_UpperArm': (30, .91, 0), 'R_Forearm': (112, .81, 0), 'R_Hand': (130, .79, 0), 'L_UpperArm': (150, .91, 0), 'L_Forearm': (72, .81, 0), 'L_Hand': (55, .79, 0)}
def seat_a():
    """In the cinema (CinemaSeat, its origin and front), wrapped in a blanket, head fallen to the side."""
    seat('BodySeatA', 'Dead_Lady_2', stand(74, 4, 48), LAP, bare=(.64, .0, 1, .26), more=lambda b, p, n: [blanket(below(b, p), SEAT, mat='BlanketGrey')], veil=veil_, seed=15)
def seat_b():
    """The seat beside: head hanging forward."""
    seat('BodySeatB', 'Dead_Guest_2', stand(96, 58, -10), LAP, more=lambda b, p, n: [blanket(below(b, p), SEAT, mat='LinenGrey', seed=4)], veil=veil_, seed=17)
def seat_c():
    """The first pose without a blanket: a guest in black tie, head fallen to the side, hands in his lap. No blanket hides his feet: he sits a little lower, the tips of his shoes on the floor."""
    seat('BodySeatC', 'Dead_Guest_1', stand(74, 8, 44), LAP, h=.67, knee=.605, toe=.045, seed=31)
def seat_d():
    """The second pose without a blanket: a lady in a green evening gown, head hanging forward."""
    def skirt(b, p, n): arms = b.w[:, [i for i, x in enumerate(BONES) if x[2:].startswith(('UpperArm', 'Forearm', 'Hand', *FINGERS))]].sum(1) > .3; q, uv, idx, m = blanket(p[np.isin(np.arange(len(p)), b.idx) & ~arms & (p[:, 1] < .93)], [(.84, -.24, 10), *SEAT[3:]], half=.27, nx=20, nv=24, seed=6); u, v = uv[:, 0] / uv[:, 0].max(), uv[:, 1] / uv[:, 1].max(); return [(q, np.stack([.65 + .34 * u, .25 - .24 * v], -1), idx, 'BodySeatD')]
    seat('BodySeatD', 'Dead_Lady_2', stand(98, 54, -10), LAP, bare=(.64, .0, 1, .26), more=skirt, veil=lambda p: (p[:, 1] < .70) & (p[:, 2] > -.20), seed=33)
def kneeling():
    """Froze on his knees in the queue for the helicopter, one arm round his suitcase (ruin_bodies.py puts it there)."""
    go('BodyKneelingFrozen', 'Dead_Coat', dict(h=.27, fix=True, centre='', rest=False, hips=stand(90, 12), chest=stand(86, 30, 4), head=stand(80, 66, 6), jaw=4, curl=dict(L=34, R=36), limbs={
        'R_UpperArm': (30, .53, 0), 'R_Forearm': (108, .40, 0), 'R_Hand': (150, .36, 0), 'L_UpperArm': (128, .50, 0), 'L_Forearm': (40, .42, 0), 'L_Hand': (22, .38, 0),
        'R_Thigh': (80, .075, UP), 'R_Calf': (-92, .070, FEET * 0 - UP + RI * .01), 'R_Foot': (-94, .035, -UP), 'L_Thigh': (101, .075, UP), 'L_Calf': (-88, .070, -UP), 'L_Foot': (-84, .035, -UP)}), more=lambda b, p, n: [snowcap(b, p)], frost=1.25, dust=.2, seed=19)
def seated_b():
    """Against a wall, sunk to his left, one knee up, a hand on his belly."""
    go('BodySeatedB', 'Dead_Guest_2', dict(h=.13, centre='x', rest=False, sink=.02, hips=stand(90, -26, -6), chest=stand(96, -8, -24), head=stand(112, 30, -40), jaw=12, curl=dict(L=22, R=34), limbs={
        'R_UpperArm': (64, .36, 0), 'R_Forearm': (140, .32, 0), 'R_Hand': (158, .30, 0), 'L_UpperArm': (165, .20, 0), 'L_Forearm': (110, .05, 0), 'L_Hand': (95, .035, 0),
        'R_Thigh': (80, .43, UP + RI * .4), 'R_Calf': (96, .075, RI + UP * .3), 'R_Foot': (84, .035, UP), 'L_Thigh': (116, .080, UP + FEET * .5), 'L_Calf': (122, .065, UP + FEET * .6), 'L_Foot': (150, .10, UP + RI * .4)}), frost=.35, dust=.7, seed=21)
def seated_c():
    """A woman against a wall: slid down it, feet apart as they came to rest, her head fallen forward, one hand open on the floor. She has not been here long: no dust, her suit is dark, her skin is not."""
    go('BodySeatedC', 'Dead_Secretary', dict(h=.13, centre='x', rest=False, sink=.02, hips=stand(88, -24, 3), chest=stand(84, 2, 9), head=stand(76, 58, 16), jaw=14, curl=dict(L=30, R=16), limbs={
        'R_UpperArm': (22, .19, 0), 'R_Forearm': (52, .05, 0), 'R_Hand': (66, .030, 0), 'L_UpperArm': (150, .24, 0), 'L_Forearm': (74, .16, 0), 'L_Hand': (52, .15, 0),
        'R_Thigh': (66, .085, UP + RI * -.2 + HEAD * .5), 'R_Calf': (76, .065, UP + HEAD * .6), 'R_Foot': (38, .13, UP - RI * .8), 'L_Thigh': (109, .16, UP + FEET * .4), 'L_Calf': (101, .070, UP + FEET * .5), 'L_Foot': (138, .12, UP - RI * .8)}), frost=.03, dust=.04, seed=23, suit=(.42, .47, .62))
def guard_b():
    """On his back, one arm flung out, a leg folded under the other."""
    go('BodyGuardB', 'Dead_Detail', dict(h=.15, hips=lie(10), chest=lie(-6, 4), head=lie(-46, 10), jaw=11, curl=dict(L=36, R=26), limbs={
        'R_UpperArm': (122, .060, 0), 'R_Forearm': (166, .045, 0), 'R_Hand': (176, .035, 0), 'L_UpperArm': (-78, .055, 0), 'L_Forearm': (-100, .045, 0), 'L_Hand': (-112, .035, 0),
        'R_Thigh': (172, .085, UP + RI * .3), 'R_Calf': (176, .070, UP + RI * .3), 'R_Foot': (150, .09, UP + HEAD * .3), 'L_Thigh': (-154, .13, UP + LE * .8), 'L_Calf': (146, .075, LE + UP * .4), 'L_Foot': (156, .055, UP * .4 + LE)}), frost=.65, dust=.65, seed=25)
def guest_man_b():
    """Face down, crawled a little further, one knee drawn up."""
    go('BodyGuestManB', 'Dead_Musician', dict(h=.14, hips=lie(170), chest=lie(182, -3), head=lie(-122, 6), jaw=8, curl=dict(L=16, R=34), limbs={
        'L_UpperArm': (34, .055, 0), 'L_Forearm': (8, .045, 0), 'L_Hand': (-4, .030, 0), 'R_UpperArm': (-118, .070, 0), 'R_Forearm': (-62, .045, 0), 'R_Hand': (-50, .032, 0),
        'L_Thigh': (128, .085, RI - UP * .5), 'L_Calf': (-168, .070, RI + UP * -.5), 'L_Foot': (-176, .045, RI - UP * .4), 'R_Thigh': (-172, .080, -UP), 'R_Calf': (-178, .075, -UP + LE * .2), 'R_Foot': (-164, .035, -UP)}), frost=.7, dust=.6, seed=27)
def guest_woman_b():
    """Green gown, on her back, an arm thrown wide."""
    go('BodyGuestWomanB', 'Dead_Lady_2', dict(h=.12, hips=lie(8), chest=lie(-8, 4), head=lie(-58, 12), jaw=7, curl=dict(L=24, R=20), limbs={
        'R_UpperArm': (96, .050, 0), 'R_Forearm': (72, .042, 0), 'R_Hand': (60, .034, 0), 'L_UpperArm': (-142, .060, 0), 'L_Forearm': (152, .19, 0), 'L_Hand': (138, .19, 0),
        'L_Thigh': (-172, .085, UP), 'L_Calf': (178, .065, UP), 'L_Foot': (-164, .08, UP), 'R_Thigh': (166, .13, UP + RI * .4), 'R_Calf': (-170, .070, UP + RI * .6), 'R_Foot': (170, .07, UP)}), box=(.64, .0, 1, .26), frost=.55, dust=.5, seed=29)
def covered(name, body, P):
    """Somebody on the back for a sheet to lie on (covered.py): only the shape and the joints, the picture is that of another body with the same skin."""
    b = Body(body); p, _ = b.pose(P); p = settle(p); o = (b.X[I['Hips']] + b.X[I['Neck']]) / 2 * [1, 0, 1]; np.savez(f'{OUT}/{name}.npz', p=p - o, uv=b.uv, idx=b.idx, X=b.X - o); print('@@', name, 'size', np.round(p.max(0) - p.min(0), 2), len(b.idx), 'tris', flush=True)
def out(az, up=.155, turn=.5): return (az, up, HEAD * .75 + UP * .55 + (RI if az < 180 else LE) * turn)      # a foot that has fallen outwards
def covered_a():
    """Straight, one arm slid out from under the sheet."""
    covered('CoveredA', 'Dead_Guest_1', dict(h=.12, hips=lie(-2), chest=lie(3, 4), head=lie(16, 12), jaw=12, curl=dict(L=24, R=34), limbs={
        'R_UpperArm': (170, .075, 0), 'R_Forearm': (186, .065, 0), 'R_Hand': (190, .05, 0), 'L_UpperArm': (-142, .060, 0), 'L_Forearm': (-104, .045, 0), 'L_Hand': (-92, .032, 0),
        'R_Thigh': (173, .085, UP + RI * .3), 'R_Calf': (175, .070, UP + RI * .5), 'R_Foot': out(134), 'L_Thigh': (189, .085, UP + LE * .3), 'L_Calf': (184, .070, UP + LE * .5), 'L_Foot': out(222, .14)}))
def covered_b():
    """Hands laid together on the belly, one knee up. The feet are bare."""
    covered('CoveredB', 'Undead_Flayed', dict(h=.12, hips=lie(3), chest=lie(-2, 4), head=lie(-9, 8), jaw=6, curl=dict(L=30, R=30), limbs={
        'R_UpperArm': (164, .10, 0), 'R_Forearm': (-128, .235, 0), 'R_Hand': (-110, .24, 0), 'L_UpperArm': (-164, .10, 0), 'L_Forearm': (128, .225, 0), 'L_Hand': (112, .21, 0),
        'R_Thigh': (170, .33, UP + RI * .3), 'R_Calf': (184, .085, UP + RI * .3), 'R_Foot': (168, .035, UP), 'L_Thigh': (187, .085, UP + LE * .3), 'L_Calf': (183, .070, UP + LE * .4), 'L_Foot': out(220, .16)}))
def covered_c():
    """A woman, her head to the side, one hand outside."""
    covered('CoveredC', 'Dead_Secretary', dict(h=.12, hips=lie(-4), chest=lie(4, 3), head=lie(-38, 10), jaw=8, curl=dict(L=30, R=20), limbs={
        'R_UpperArm': (138, .060, 0), 'R_Forearm': (158, .050, 0), 'R_Hand': (166, .036, 0), 'L_UpperArm': (-170, .075, 0), 'L_Forearm': (172, .19, 0), 'L_Hand': (160, .20, 0),
        'R_Thigh': (174, .080, UP + RI * .2), 'R_Calf': (178, .065, UP + RI * .4), 'R_Foot': out(144, .13), 'L_Thigh': (184, .080, UP + LE * .2), 'L_Calf': (180, .065, UP + LE * .4), 'L_Foot': out(212, .13)}))
ALL = dict(CoveredA=covered_a, CoveredB=covered_b, CoveredC=covered_c, BodySeatC=seat_c, BodySeatD=seat_d, BodySeatedB=seated_b, BodySeatedC=seated_c, BodyGuardB=guard_b, BodyGuestManB=guest_man_b, BodyGuestWomanB=guest_woman_b, BodySeatA=seat_a, BodySeatB=seat_b, BodyKneelingFrozen=kneeling, ArmUnder=arm_under, BodyChairA=chair_a, BodyChairB=chair_b, BodyGuestMan=guest_man, BodyGuestWoman=guest_woman, BodyGuard=guard, BodySeated=seated)
if __name__ == '__main__': a = [x for x in sys.argv[1:] if x[0] != '-']; [f() for k, f in ALL.items() if not a or k in a]
