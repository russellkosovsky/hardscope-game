"""Puts a body with somebody else's rig onto the shared skeleton: matches bone names, re-poses the limbs to our reference pose, fills in missing joints."""
import re, numpy as np
from rig import *
from retarget import ref_frames

def mixamo(n):
    m = re.match(r'mixamorig:(\w+?)_\d+$', n)
    if not m: return None
    n = m.group(1); core = dict(Hips='Hips', Spine='Spine', Spine1='Spine1', Spine2='Spine2', Neck='Neck', Head='Head', HeadTop_End='Head'); s = 'L' if n.startswith('Left') else 'R'; k = n[4:] if s == 'L' else n[5:]
    if n in core: return core[n]
    limb = dict(Shoulder='Clavicle', Arm='UpperArm', ForeArm='Forearm', Hand='Hand', UpLeg='Thigh', Leg='Calf', Foot='Foot', ToeBase='Toe', Toe_End='Toe')
    if k in limb: return f'{s}_{limb[k]}'
    f = re.match(r'Hand(Thumb|Index|Middle|Ring|Pinky)(\d)', k); return f'{s}_{f.group(1)}{min(3, int(f.group(2)))}' if f else None
def base_human(n):
    n = re.sub(r'_\d+$', '', n).replace('Base Human', ''); core = dict(Pelvis='Hips', Spine1='Spine', Spine2='Spine1', Ribcage='Spine2', Neck='Neck', Head='Head', HeadJaw='Jaw')
    if n in core: return core[n]
    if n.startswith('Head') or n in ('LEye', 'REye'): return 'Head'
    m = re.match(r'([LR])(Arm|Leg)?(\w+)$', n)
    if not m: return None
    s, _, k = m.groups(); limb = dict(Collarbone='Clavicle', Upperarm='UpperArm', Forearm='Forearm', Palm='Hand', Thigh='Thigh', Calf='Calf', Foot='Foot')
    if k in limb: return f'{s}_{limb[k]}'
    f = re.match(r'Digit(\d)(\d)', k)
    if f: return f'{s}_Toe' if m.group(2) != 'Arm' else f'{s}_{FINGERS[int(f.group(1)) - 1]}{f.group(2)}'
def giant(n):
    n = n.replace('_Armature', ''); core = dict(Spine1='Hips', Spine2='Spine1', Spine3='Spine2', Neck='Neck', Head='Head')
    if n in core: return core[n]
    m = re.match(r'(\w+?)(\d?)\.([LR])$', n)
    if not m: return None
    k, i, s = m.groups(); t = {'Shoulder': 'Clavicle', 'Arm1': 'UpperArm', 'Arm2': 'Forearm', 'Wrist': 'Hand', 'Leg1': 'Thigh', 'Leg2': 'Calf', 'Foot1': 'Foot', 'Foot2': 'Toe'}.get(k + i); return f'{s}_{t}' if t else f'{s}_{k}{i}' if k in FINGERS else None

def fit(axes=None, spine=True):
    """axes: rows give our x, y, z in terms of the model's own (after the usual axis change), for rigs that rest lying down."""
    def go(s, j, have, male):
        sk = Skeleton(male); cf = ref_frames(sk); j = j.copy()
        if axes is not None: A = np.array(axes, float); s.p = s.p @ A.T; s.n = s.n @ A.T; j = j @ A.T
        g = lambda b: j[I[b]]; got = lambda b: b in have
        j[I['Hips']] = (g('L_Thigh') + g('R_Thigh')) / 2; up = (j[I['Hips'], 1] - (g('L_Foot')[1] + g('R_Foot')[1]) / 2) / (male[I['Hips'], 1] - male[I['L_Foot'], 1])
        if spine:      # vertebrae go where ours are, so every clip bends the back in the same places
            for b in ('Spine', 'Spine1', 'Spine2'): f = (male[I[b], 1] - male[0, 1]) / (male[I['Neck'], 1] - male[0, 1]); j[I[b]] = g('Hips') + (g('Neck') - g('Hips')) * f
        if not got('Jaw'): j[I['Jaw']] = g('Head') + (male[I['Jaw']] - male[I['Head']]) * up
        turns = np.tile([0, 0, 0, 1.0], (NB, 1)); full = lambda b: m2q(cf[b] @ sf.T)
        for S, sg in (('L', -1), ('R', 1)):
            for b in range(I[f'{S}_Thumb1'], I[f'{S}_Thumb1'] + 15):       # hands without fingers borrow ours
                if BONES[b] not in have: j[b] = g(f'{S}_Hand') + qrot(swing(sk.p[I[f'{S}_Hand']] - sk.p[I[f'{S}_Forearm']], g(f'{S}_Hand') - g(f'{S}_Forearm')), (male[b] - male[I[f'{S}_Hand']]) * up)
            if not got(f'{S}_Toe'): j[I[f'{S}_Toe']] = g(f'{S}_Foot') + (male[I[f'{S}_Toe']] - male[I[f'{S}_Foot']]) * up
            for b, c in (('UpperArm', 'Forearm'), ('Forearm', 'Hand'), ('Thigh', 'Calf'), ('Calf', 'Foot')): turns[I[f'{S}_{b}']] = swing(g(f'{S}_{c}') - g(f'{S}_{b}'), cf[f'{S}_{b}'][:, 0])
            if got(f'{S}_Index1') and got(f'{S}_Pinky1'):
                d = g(f'{S}_Middle1') - g(f'{S}_Hand'); k = g(f'{S}_Pinky1') - g(f'{S}_Index1'); back = np.cross(d, k) * (-1 if S == 'L' else 1); sf = frame(d, back); h = full(f'{S}_Hand')
            else: h = turns[I[f'{S}_Forearm']]
            for b in [I[f'{S}_Hand']] + list(range(I[f'{S}_Thumb1'], I[f'{S}_Thumb1'] + 15)): turns[b] = h
            t = g(f'{S}_Toe') - g(f'{S}_Foot'); w = cf[f'{S}_Foot'][:, 0]; turns[I[f'{S}_Foot']] = turns[I[f'{S}_Toe']] = swing([t[0], 0, t[2]], w)
        import meshwork as mw
        nj = j.copy()
        for b in range(1, NB): p = PARENTS[b]; nj[b] = nj[p] + qrot(turns[p], j[b] - j[p])
        s.p, s.n = mw.repose(s.p, s.n, s.w, j, turns, nj); mid = nj[0].copy(); mid[1] = 0; s.p = s.p - mid; nj = nj - mid
        for b in range(NB):                                                         # left and right joints mirror each other exactly
            n = BONES[b]
            if n.startswith('L_'): r = I['R_' + n[2:]]; m = (nj[b] * [-1, 1, 1] + nj[r]) / 2; nj[r] = m; nj[b] = m * [-1, 1, 1]
            elif not n.startswith('R_'): nj[b, 0] = 0
        return s, nj
    return go

def brute_head(s, j):
    """The source hangs the Brute's head on its chest. Gives it a neck and a head that turn."""
    j = j.copy(); j[I['Neck']] = [0, 1.43, 0.0]; j[I['Head']] = [0, 1.515, 0.055]; j[I['Jaw']] = [0, 1.535, 0.085]; smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
    d = (s.p - [0, 1.42, 0.0]) @ norm([0, 0.8, 0.6]); core = smooth(0.175 - np.abs(s.p[..., 0]), 0, 0.03) * smooth(s.p[..., 2], -0.10, -0.03); head = smooth(d, 0.07, 0.125) * core; neck = smooth(d, 0.0, 0.07) * core * (1 - head); keep = np.maximum(0, 1 - head - neck); w = s.w.copy(); w[..., I['Neck']] = 0; w[..., I['Head']] = 0; t = w.sum(-1, keepdims=True); w = np.where(t > 0, w / np.maximum(t, 1e-9), 0); none = t[..., 0] <= 0; w[none, I['Spine2']] = 1
    w = w * keep[..., None]; w[..., I['Neck']] += neck; w[..., I['Head']] += head; s.w = w; return s, j
