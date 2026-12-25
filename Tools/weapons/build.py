"""Raw GLB -> finished meshes and clips. Run with Blender:
  Blender -b --factory-startup --disable-autoexec -P Tools/weapons/build.py -- carbine longbow p9     (or: all; --world: only the world models)
Writes Assets/Game/Weapons/Models/<id>/SK_<id>_vm.fbx, SM_<id>_w.fbx and Tools/weapons/rigs/<id>.json (sockets, clip ranges, sound moments) for the Unity builder."""
import json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
import mags, rig, scene, takes
from guns import G
from hands import hinges

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Weapons', 'Models')
KEEP_CENTRE = 0.002

def unity(p): return dict(x=round(float(-p[0]), 5), y=round(float(p[2]), 5), z=round(float(-p[1]), 5))
def unit(v): return v / (np.linalg.norm(v) + 1e-12)

def tidy(r):
    """Drops static roots and weightless finger tips."""
    weighted = {b for m in r.meshes for _, b, _ in m.weights}
    keep = [b for b in r.bones if b in weighted or b.startswith('gun_') or any(c in weighted for c in _below(r, b))]
    keep = [b for b in keep if b.startswith('gun_') or not b.lower().startswith(('_root', 'joint', 'root'))]
    par = {}
    for b in keep:
        p = r.parent[b]
        while p and p not in keep: p = r.parent[p]
        par[b] = p
    order = []
    def add(b):
        if b in order: return
        if par[b]: add(par[b])
        order.append(b)
    for b in keep: add(b)
    r.bones, r.parent = order, par

def _below(r, b):
    out = []; stack = [b]
    while stack:
        x = stack.pop(); kids = [c for c in r.bones if r.parent[c] == x]; out += kids; stack += kids
    return out

def join(meshes):
    co, tris, uv, nor, w, n = [], [], [], [], [], 0
    for m in meshes: co.append(m.co); tris.append(m.tris + n); uv.append(m.uv); nor.append(m.nor); w += [(i + n, b, x) for i, b, x in m.weights]; n += len(m.co)
    return np.concatenate(co), np.concatenate(tris), np.concatenate(uv), np.concatenate(nor), w

def muzzle(r, g):
    """Centre of the ring of vertices at the front of the barrel."""
    if 'muzzle' in g: return np.array(g['muzzle'], float)
    co = np.concatenate([m.co for m in r.meshes if m.name == g['muzzle_part']])
    front = co[co[:, 1] < co[:, 1].min() + 0.004]; return np.array([(front[:, 0].min() + front[:, 0].max()) / 2, front[:, 1].min(), (front[:, 2].min() + front[:, 2].max()) / 2])

def level(g, idle, solid):
    if g.get('level') == 'base': return idle['gun_base'][:3, :3].T
    if g.get('level') == 'long':                              # longest axis forward, widest axis up; the thin end leads
        co = join(solid)[0]; c = co.mean(0); _, _, v = np.linalg.svd(co - c, full_matrices=False); f, u = v[0], v[1]; t = (co - c) @ f; lead = lambda m: np.ptp((co - c)[m] @ v[2])
        if lead(t > np.percentile(t, 90)) > lead(t < np.percentile(t, 10)): f = -f
        return np.stack([np.cross(-f, u), -f, u])
    return np.eye(3)

def hand(world, side):
    """Wrist frame in the idle pose: position, forward (wrist to knuckles), up (out of the back of the hand)."""
    P = lambda b: world[f'{side}_{b}'][0][:3, 3]
    w = P('wrist'); f = unit(P('middle1') - w); across = unit(P('point1') - P('pink1')); back = unit(np.cross(f, across)) * (-1 if side == 'L' else 1)
    return w, f, back

def hands(r, g):
    h = dict(rightHand=hand(r.world, 'R'), leftHand=hand(r.world, 'L')); m = np.array([-1, 1, 1])
    if g.get('one_hand'): w, f, u = h['rightHand']; h['leftHand'] = (w * m + [0, -0.03, -0.022], f * m, u * m)       # third person cups the pistol with the other hand
    return h

def build(name):
    t0 = time.time(); g = G[name]; r = rig.load(g['uid'])
    if 'prepare' in g: g['prepare'](r)
    tidy(r); r.meshes = [m for m in r.meshes if m.name not in g['drop']]
    take = takes.Take(r.bones, r.parent, r.world); take.hinge = {**hinges(r, 'L'), **hinges(r, 'R')}; parts = []; info = {}; at = 0
    for cname, make in g['clips'].items():
        c = make(take); parts.append(c); info[cname] = dict(name=cname, first=at, last=at + len(c) - 1, moments=sorted([dict(name=k, time=round(c.time_of(f), 3)) for k, v in g['moments'].get(cname, {}).items() for f in (v if isinstance(v, tuple) else (v,))] + [dict(name=k, time=s) for k, s in getattr(c, 'marks', {}).items()], key=lambda m: m['time'])); at += len(c)
    whole = takes.Clip(take, np.concatenate([c.p for c in parts]), np.concatenate([c.q for c in parts]), np.concatenate([c.src for c in parts]))
    world = takes.world_of(whole); idle = {b: r.world[b][0] for b in r.bones}
    for b in r.gun: r.rest[b] = idle[b]                       # gun parts rest in the idle pose, arms in the author's bind pose

    os.makedirs(f'{OUT}/{name}', exist_ok=True); scene.reset(); arm = scene.armature(r.bones, r.parent, r.rest)
    objs = [arm]; arms = [m for m in r.meshes if m.name == 'arms']; body = [m for m in r.meshes if m.mat == g['skin']]
    if arms: objs.append(scene.mesh('Arms', 'Arms', *join(arms), rig=arm))
    if body: objs.append(scene.mesh('Gun', 'Gun', *join(body), rig=arm))
    if '--world' not in sys.argv: scene.animate(arm, r.bones, r.parent, world); scene.fbx(f'{OUT}/{name}/SK_{name}_vm.fbx', objs, True)

    # World model: the gun as it sits in the idle pose, origin in the right hand.
    top = r.gun[0]; fingers = [idle[b][:3, 3] for b in idle if b.startswith('R_') and b not in ('R_arm', 'R_elbow')]; grip = np.mean(fingers, 0); grip[0] = 0
    solid = [m for m in body if m.name not in g.get('hidden', ()) and 'bullet' not in m.name]
    turn = level(g, idle, solid)                              # guns held at an angle stand upright in the world
    scene.reset(); objs = []; tcount = []; tris0 = sum(len(m.tris) for m in solid)
    # Pump or bolt is a file of its own: a soldier's hand moves it (Characters/SoldierBody.cs). It turns about its own bone.
    loose = [m for m in solid if m.name in g.get('action', ())]; solid = [m for m in solid if m not in loose]; axis = turn @ (idle[g['action'][0]][:3, 3] - grip) if loose else np.zeros(3)
    if loose:
        for lod, goal in enumerate((9000, 4000, 1300)): co, tris, uv, nor, _ = join(loose); o = scene.mesh(f'{name}_Action_LOD{lod}', 'Gun', (co - grip) @ turn.T, tris, uv, nor @ turn.T, []); scene.reduce(o, min(1, goal / tris0)); objs.append(o)
        scene.fbx(f'{OUT}/{name}/SM_{name}_a.fbx', objs, False); scene.reset(); objs = []
    for lod, goal in enumerate((9000, 4000, 1300) if solid else ()):
        co, tris, uv, nor, _ = join(solid); o = scene.mesh(f'{name}_LOD{lod}', 'Gun', (co - grip) @ turn.T, tris, uv, nor @ turn.T, []); scene.reduce(o, min(1, goal / tris0)); objs.append(o)
        tcount.append(len(o.data.loop_triangles))
    # The same mesh without what an attachment replaces, in every combination; the game swaps it in (Core/GearModels.cs). From far away the long magazine is part of it.
    gone = ([g['own']] if 'own' in g else []) + ([('Magazine', mags.CUT[name]['part'])] if name in mags.CUT else []) if solid else []
    for some in [[x] for x in gone] + ([gone] if len(gone) > 1 else []):
        rest = [m for m in solid if m.name not in [part for _, part in some]]; tag = ''.join('_no' + slot for slot, _ in some)
        for lod, goal in enumerate((9000, 4000, 1300)):
            far = [mags.longer(name, solid)] if lod == 2 and 'Magazine' in tag else []; co, tris, uv, nor, _ = join(rest + far); o = scene.mesh(f'{name}{tag}_LOD{lod}', 'Gun', (co - grip) @ turn.T, tris, uv, nor @ turn.T, []); scene.reduce(o, min(1, goal / tris0)); objs.append(o)
    if solid: scene.fbx(f'{OUT}/{name}/SM_{name}_w.fbx', objs, False)

    # Where a few bones must be at a few moments: the Unity builder checks import, slicing and compression against these.
    probes = [b for b in ('L_wrist', 'R_wrist', 'L_point3', 'R_thumb3', 'gun_base', g['bolt']) if b in world]; check = []
    for c in info.values():
        for k in (0.0, 0.37, 0.8, 1.0):
            i = int(round(c['first'] + k * (c['last'] - c['first']))); check += [dict(clip=c['name'], time=(i - c['first']) / 60, bone=b, position=unity(world[b][i][:3, 3])) for b in probes]
    lens = dict(kind='', radius=0, position=unity(np.zeros(3)))        # the glass becomes a clean disc in Unity, facing along the sight
    if g.get('lens'):
        if len(g['lens']) == 3: kind, radius, at = g['lens']
        else: kind, co = g['lens'][1], np.concatenate([m.co for m in r.meshes if m.mat == g['lens'][0]]); lo, hi = co.min(0), co.max(0); radius, at = round(float(hi[2] - lo[2]) / 2, 5), (lo + hi) / 2
        lens = dict(kind=kind, radius=radius, position=unity(np.array(at, float)))
    mz = muzzle(r, g); s = np.array(g['sight'], float); fr = np.array(g.get('front', s + [0, -1, 0]), float)
    data = dict(id=name, clips=list(info.values()), fps=60, cam=dict(position=unity(g['cam'][:3]), pitch=g['cam'][3], yaw=g['cam'][4]),
        root=r.gun[0], bolt=g['bolt'], lens=lens, sight=dict(position=unity(s), forward=unity(unit(fr - s)), bone=g.get('sight_bone', 'gun_base')), muzzle=unity(mz), eject=unity(g['eject']), grip=unity(grip), check=check,
        world=dict(muzzle=unity(turn @ (mz - grip)), eject=unity(turn @ (np.array(g['eject']) - grip)), action=unity(axis), **({k: dict(zip(('position', 'forward', 'up'), map(unity, (turn @ (p - grip), turn @ f, turn @ u)))) for k, (p, f, u) in hands(r, g).items()} if arms else {})),
        tris=tcount)
    os.makedirs(os.path.join(ROOT, 'Tools', 'weapons', 'rigs'), exist_ok=True); json.dump(data, open(os.path.join(ROOT, 'Tools', 'weapons', 'rigs', name + '.json'), 'w'), indent=1)
    print(f'[HS] {name}: {len(r.bones)} bones, {at} samples, clips ' + ' '.join(f'{k} {(v["last"] - v["first"]) / 60:.2f}s' for k, v in info.items()) + f', world tris {tris0} -> {tcount}, muzzle {np.round(mz, 3)}, {time.time() - t0:.1f}s')

if __name__ == '__main__':
    want = [a for a in sys.argv[sys.argv.index('--') + 1:] if a != '--world'] if '--' in sys.argv else []
    for n in (list(G) if want in ([], ['all']) else want): build(n)
