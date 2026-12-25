"""The hound's skeleton. Import this before meshwork/bodies code: it swaps the shared constants for four-legged ones."""
import rig
P = {'Hips': None, 'Spine': 'Hips', 'Spine1': 'Spine', 'Spine2': 'Spine1', 'Neck': 'Spine2', 'Neck1': 'Neck', 'Neck2': 'Neck1', 'Head': 'Neck2', 'Jaw': 'Head', 'L_Ear': 'Head', 'R_Ear': 'Head'}
for s in 'LR': P.update({f'{s}_Clavicle': 'Spine2', f'{s}_UpperArm': f'{s}_Clavicle', f'{s}_Forearm': f'{s}_UpperArm', f'{s}_Hand': f'{s}_Forearm', f'{s}_Paw': f'{s}_Hand'})
for s in 'LR': P.update({f'{s}_Thigh': 'Hips', f'{s}_Calf': f'{s}_Thigh', f'{s}_Foot': f'{s}_Calf', f'{s}_Toe': f'{s}_Foot'})
P.update({'Tail': 'Hips', 'Tail1': 'Tail', 'Tail2': 'Tail1', 'Tail3': 'Tail2'})
rig.PARENT = P; rig.BONES = list(P); rig.INDEX = rig.I = {b: i for i, b in enumerate(P)}; rig.PARENTS = [rig.INDEX[P[b]] if P[b] else -1 for b in P]; rig.NB = rig.NA = len(P); rig.BODY = rig.BONES
def bmap(n):
    n = n.replace('dog ', ''); m = {'Pelvis': 'Hips', 'Ear R': 'R_Ear', 'Ear L': 'L_Ear', 'Xtra Mouth': 'Jaw', 'Xtra Eye L': 'Head', 'Xtra Eye R': 'Head'}
    if n in m: return m[n]
    if n[:2] in ('L ', 'R '): return n[0] + '_' + {'Finger0': 'Paw', 'Toe0': 'Toe'}.get(n[2:], n[2:])
    return n if n in P else None
