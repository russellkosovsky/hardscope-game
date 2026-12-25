"""Every body in the game: where it comes from, which bones map to the shared skeleton and where its textures sit in the atlas (pixels, top-left origin)."""
from rig import rocketbox_map
import fit
RB = 'rocketbox/Assets/Avatars/'; PRO = RB + 'Professions/'; ADU = RB + 'Adults/'
_rb = rocketbox_map()
def rb_bones(n): return _rb.get(n, 'Head' if n.startswith('Bip01 ') and not n.startswith('Bip01 Foot') else None)
def rb(path, pre, extra=None, **k):
    """Rocketbox soldier layout: 4096 x 2048, body full size, the rest on the right."""
    a = {f'{pre}_body': (0, 0, 2048, 2048), f'{pre}_head': (2048, 0, 1024, 1024), f'{pre}_helmet': (3072, 0, 1024, 1024), f'{pre}_equipment': (2048, 1024, 1536, 768)}
    if extra: a[f'{pre}_{extra}'] = (3584, 1024, 512, 512)
    n = path.split('/')[-1]; return dict(file=f'{path}/Export/{n}.fbx', tex=f'{path}/Textures', bones=rb_bones, size=(4096, 2048), atlas=a, flesh=(3584, 1536, 512), kind='rocketbox', patch=PATCH.get(pre, {}), **k)
ACU = ((1.12, 1.07, 0.89), 0.94, 1.0)     # lighter and a little warmer than the original camouflage: cloth only, `people` gives the skin its own colour back
# Skin in neutral light: red : green, green : blue (linear), times the brightness, share of the blotches of the scan that stays. Measured people: fair 1.5 1.3, light 1.6 to 1.8 1.4, tanned 1.9 1.5, dark 2.0 1.5. The scans were photographed in warm light (2.0 to 2.8) and then lay under the cloth's grade, which made them orange and a third brighter.
def head(*skin): return [(2048, 0), (3072, 0), (3072, 1024), (2048, 1024)], (2378, 250, 2738, 615), *skin
ARM = [(0, 1335), (537, 1335), (458, 1745), (0, 1745)]     # sm004 has rolled up sleeves: left forearm, the right one is its mirror image. A boot lies close beside it
def arms(*skin): return [(ARM, (120, 1380, 440, 1700), *skin), ([(2048 - x, y) for x, y in ARM], (1608, 1380, 1928, 1700), *skin)]
SLEEVES = lambda l, r, dl, dr: [('clone', l, dl), ('clone', r, dr)]
def tag(pre, l, r, dl=(0, 230), dr=(0, 230), extra=()): return {f'{pre}_body': SLEEVES(l, r, dl, dr) + [('cover', (930, 715, 1075, 765))], f'{pre}_helmet': [('cover', (1150, 1135, 1420, 1240))], **dict(extra)}
PATCH = {'sm002': tag('sm002', (255, 1065, 430, 1310), (1610, 1065, 1805, 1310)), 'sm004': tag('sm004', (290, 1000, 440, 1215), (1590, 1000, 1775, 1205), (-160, 0), (180, 0)), 'sm005': tag('sm005', (265, 1070, 440, 1300), (1610, 1075, 1800, 1310)), 'sf003': tag('sf003', (265, 1070, 445, 1300), (1610, 1075, 1800, 1310)),
         'm158': {'m158_body': [('cover', (885, 525, 1155, 635)), ('cover', (805, 865, 985, 950))]}}
BODIES = {
    'Alpha_1': rb(PRO + 'Military_Male_01', 'sm002', 'combat_knife', grade=ACU, people=[head(2.08, 1.62)]),
    'Alpha_2': rb(PRO + 'Military_Male_03', 'sm004', 'pistol', grade=ACU, people=[head(1.66, 1.52, 0.78), *arms(1.64, 1.58, 0.94, 0.35)]),
    'Alpha_3': rb(PRO + 'Military_Male_04', 'sm005', grade=ACU, people=[head(1.86, 1.60, 0.88)]),
    
}
OBJ = 'objaverse/'
def glb(uid, bones, size, atlas, flesh=None, **k): return dict(file=f'{OBJ}{uid}/model.glb', bones=bones, size=size, atlas=atlas, flesh=flesh, kind='glb', **k)
LYING = [[1, 0, 0], [0, 0, 1], [0, -1, 0]]            # rigs whose rest pose lies on its back
OP = {'uniform': (0, 0, 1024, 1024), 'helmet': (1024, 0, 1024, 1024), 'boots': (0, 1024, 512, 512), 'gloves': (512, 1024, 512, 512), 'mask': (1024, 1024, 512, 512), 'night_vis_goggles': (1536, 1024, 512, 512), 'face': (0, 1536, 512, 512)}
CLOTH = {'uniform': 1, 'mask': 1, 'gloves': .6, 'pouch': 1, 'pouch.002': 1}
CORNEA = {'eyes': (0.86, 0, 1, 0.14)}     # corner of the eyes' picture that is fully transparent: meshwork.clear leaves these triangles out
BLUE, BROWN = ((1, 1, 1), 1.0, 0.45), ((1.05, 1.25, 1.1), 1.0, 0.4)     # the originals are neon blue and blood red
BODIES.update({
    'Bravo_1': glb('9e82fabf26194896b5ad4a364d864eab', fit.mixamo, (2048, 2048), {**OP, 'pouch': (512, 1536, 512, 512), 'lambert1.003': (1024, 1536, 512, 512), 'eyes': (1536, 1536, 256, 256)}, fit=fit.fit(LYING), cloth=CLOTH, clear=CORNEA, height=1.86, dense=('uniform', 'gloves', 'mask'), lods=(22000, 9000, 3500), mul={'eyes': BLUE}),
    'Alpha_5': glb('43a561e941704eefb1ab0614be4f0049', fit.mixamo, (2048, 2048), {**OP, 'pouch.002': (512, 1536, 512, 512), 'eyes': (1536, 1536, 256, 256)}, fit=fit.fit(LYING), cloth=CLOTH, clear=CORNEA, height=1.86, dense=('uniform', 'gloves', 'mask'), lods=(22000, 9000, 3500), mul={'uniform': ((1.40, 1.32, 1.12), 0.92, 0.6), 'mask': ((1.3, 1.25, 1.1),), 'pouch.002': ((1.4, 1.3, 1.1),), 'helmet': ((1.3, 1.25, 1.1),), 'eyes': BROWN}),
    'Undead_Husk': glb('73ef58af341e46afba1da53366ed79cf', fit.base_human, (2048, 1024), {'Zombie': (0, 0, 1024, 1024)}, (1024, 0, 512), fit=fit.fit(), mend=True, limbs=True, height=1.86, lods=(12000, 4200, 2000)),
    'Undead_Flayed': glb('7394bdf26d664810b42b83153411cf74', fit.giant, (2048, 1024), {'Material.001': (0, 0, 1024, 1024)}, (1024, 0, 512), fit=fit.fit(), limbs=True, height=1.88, lods=(12000, 5000, 2200)),
    'Undead_Claws': glb('d2f9be4f379a410f8c88745921bde6a0', fit.mixamo, (2048, 1024), {'Scene_-_Root': (0, 0, 1024, 1024)}, (1024, 0, 512), fit=fit.fit(), limbs=True, height=1.80, lods=(12000, 4500, 2200)),
    'Undead_Brute': glb('a024c6592c85493ea36f66e74903736f', fit.mixamo, (1024, 1024), {'Scene_-_Root': (0, 0, 1024, 1024)}, fit=fit.fit(), post=fit.brute_head, height=2.42, lods=(16000, 6500, 2800), grade=((0.80, 0.72, 0.66), 1.25, 0.62), undead=dict(pallor=0.0, bruise=0.8, veins=0.7, rot=0.8, sockets=0.0, eye_x=(), mouth_y=0.06, mouth=0.8, hands=1.0, gore=1.3, wounds=[('Spine1', (0.12, 0.03, 0.16), 0.07, (0.4, 0, 1)), ('L_Thigh', (-0.03, -0.2, 0.09), 0.07, (-0.3, 0, 1)), ('R_UpperArm', (0.03, 0.02, 0.05), 0.06, (0.4, 0.4, 0.8))])),
})
def zed(**k): return dict(limbs=True, lods=(11000, 5000, 2200), undead=k)
GUT = ('Spine', (0.06, 0.02, 0.11), 0.075, (0.2, 0, 1)); CHEST = ('Spine2', (-0.09, 0.02, 0.12), 0.06, (0, 0, 1)); CHEEK = ('Head', (0.055, 0.03, 0.07), 0.028, (0.7, 0, 0.7)); BROW = ('Head', (-0.04, 0.125, 0.075), 0.03, (-0.4, 0.3, 0.9)); NECK = ('Neck', (0.05, 0.03, 0.05), 0.045, (0.7, 0, 0.7))
FORE = lambda s, sg: (f'{s}_Forearm', (0.09 * sg, -0.10, 0.06), 0.05, (0.2 * sg, 0.3, 1)); THIGH = ('R_Thigh', (0.03, -0.20, 0.08), 0.07, (0.3, 0, 1)); BACK = ('Spine1', (-0.08, 0.05, -0.12), 0.08, (0, 0, -1))
def rbz(path, pre, mats, size=(4096, 2048), **u):
    """An undead made from a Rocketbox civilian: body and head full size, extras small."""
    n = path.split('/')[-1]; a = {f'{pre}_body': (0, 0, 2048, 2048), f'{pre}_head': (2048, 0, 1536, 1536)}; x = 2048
    for m in mats: a[f'{pre}_{m}'] = (x, 1536, 512, 512); x += 512
    return dict(file=f'{path}/Export/{n}.fbx', tex=f'{path}/Textures', bones=rb_bones, size=size, atlas=a, flesh=(3584, 0, 512), kind='rocketbox', patch=PATCH.get(pre, {}), **zed(**u))
BODIES.update({
    'Undead_Soldier': rb(PRO + 'Military_Male_01', 'sm002', skip=('sm002_combat_knife',), **zed(skin=(0.40, 0.40, 0.35), torn=0.9, wounds=[GUT, FORE('L', -1), CHEEK, THIGH])),
    'Undead_Orderly': rbz(PRO + 'Medical_Male_04', 'm162', ['protection'], torn=1.0, cloth=(0.92, 0.88, 0.80), desat=0.5, gore=1.1, mouth=0.5, wounds=[CHEST, GUT, FORE('R', 1), BACK]),
    'Undead_Groundsman': rbz(ADU + 'Male_Adult_05', 'm009', ['opacity'], torn=1.0, cloth=(0.70, 0.68, 0.60), skin=(0.50, 0.50, 0.44), wounds=[NECK, FORE('L', -1), THIGH, CHEEK]),
    'Undead_Nurse': dict(rbz(PRO + 'Medical_Female_01', 'f152', ['opacity'], eye_x=(-0.029, 0.029), eye_y=0.087, mouth_y=0.026, bandage=0.132, pallor=0.95, torn=1.0, mud=0.45, cloth=(0.93, 0.90, 0.84), gore=1.3, skin=(0.50, 0.50, 0.45), wounds=[NECK, GUT, FORE('L', -1)]), fit=fit.fit(), height=1.72),
    'Undead_Doctor': rbz(PRO + 'Medical_Male_01', 'm152', ['opacity'], torn=0.9, mud=0.5, cloth=(0.90, 0.87, 0.81), gore=1.3, wounds=[CHEST, CHEEK, FORE('R', 1), THIGH]),
    'Undead_Worker': dict(rbz(PRO + 'Construction_Male_01', 'm111', [], torn=1.0, cloth=(0.66, 0.64, 0.58), wounds=[GUT, FORE('R', 1), BROW]), skip=('m111_helmet', 'm111_tools', 'm111_opacity')),
    'Alpha_4': dict(rb(PRO + 'Military_Female_01', 'sf003', grade=ACU, people=[head(1.56, 1.44, 0.80)]), fit=fit.fit(), height=1.74),
})
for n, u in (('Undead_Husk', dict(pallor=0.35, skin=(0.42, 0.45, 0.36), veins=0.3, sockets=0.4, bruise=0.5, eye_y=0.047, mouth_y=-0.015, eye_r=0.0065, wounds=[CHEST, FORE('L', -1)], mud=0.5)), ('Undead_Flayed', dict(pallor=0.0, veins=0, sockets=0.0, bruise=0, rot=0.2, eye_x=(-0.047, 0.047), eye_y=0.131, eye_r=0.0062, mouth_y=0.0, shut=0.36, mouth=0.4, wounds=[])), ('Undead_Claws', dict(pallor=0.3, skin=(0.50, 0.50, 0.44), veins=0.4, sockets=0.5, eye_x=(-0.0075,), eye_y=0.09, eye_r=0.009, mouth_x=-0.032, mouth_y=0.02, wounds=[GUT]))): BODIES[n]['undead'] = u
# The two sides are told apart by shape and tone first: Alpha wears a helmet and light sand, Bravo a bare balaclava and one dark slate, on every body.
MATT = {'uniform': (0.05, 0.17), 'mask': (0.04, 0.09), 'gloves': (0.12, 0.28), 'pouch': (0.10, 0.26), 'pouch.002': (0.10, 0.26), 'boots': (0.15, 0.36), 'helmet': (0.12, 0.30)}; CUT = dict(matt=MATT, soften={'uniform': 0.75, 'pouch': 0.9, 'pouch.002': 0.9}, weave={'uniform': 0.10, 'mask': 0.12})
BARE = {'uniform': (0, 0, 1536, 1536), 'boots': (1536, 0, 512, 512), 'gloves': (1536, 512, 512, 512), 'mask': (1536, 1024, 512, 512), 'pouch': (1536, 1536, 512, 512), 'pouch.002': (1536, 1536, 512, 512), 'lambert1.003': (0, 1536, 512, 512), 'face': (512, 1536, 512, 512), 'eyes': (1024, 1536, 256, 256)}
def bravo(src, cloth, mask=(44, 45, 47), pouch=(41, 42, 44), **k):
    names = [m for m in src['atlas'] if m not in ('helmet', 'night_vis_goggles') and m not in k.get('skip', ())]; t = {'uniform': cloth, 'mask': (mask, 0.7, 0.1), 'pouch': (pouch, 0.7, 0.1), 'pouch.002': (pouch, 0.7, 0.1), 'gloves': ((40, 42, 47), 0.7, 0.2), 'boots': ((38, 37, 38), 0.8, 0.3)}
    return dict(src, atlas={m: BARE[m] for m in names}, mul={'eyes': src['mul']['eyes']}, tone=t, lods=(17000, 7500, 3000), **{**CUT, **k, 'skip': ('helmet', 'night_vis_goggles', *k.get('skip', ()))})
_op = BODIES['Bravo_1']; _fsb = BODIES['Alpha_5']
SLIT = [(512, 1536), (1024, 1536), (1024, 2048), (512, 2048)], (680, 1650, 900, 1780)     # the face of the glb bodies in BARE: outline, box that counts as his colour
# Four men, four outfits (kit.py: colours in sRGB): plain slate with black gear; brush strokes and brown boots, dark skin, no pack and no neck guard; the officer in navy with a black vest; the original's print in slate.
BODIES['Bravo_1'] = bravo(_op, ((62, 65, 67), 0.8, 0.1), kit={})
BODIES['Bravo_2'] = bravo(_op, ((68, 71, 73), 0.8, 0.1), skip=('pouch',), height=1.82, kit=dict(iris=(1.25, .72, .42), camo=('brush', (70, 74, 78), (38, 40, 43), (53, 56, 60), (93, 97, 99)), vest=((39, 39, 38), 0.7, .11, .20, .8, .7, .35), knit=((44, 47, 51), 0.8, .03, .08, 1, 0, .1), glove=((50, 44, 37), 0.7, .18, .34, 0, .5, .3), boot=((49, 41, 34), 0.8, .24, .44, 0, .6, .7), knee=((37, 36, 35), 0.6, .16, .28, .3, .3, .5)), people=[(*SLIT, 1.95, 1.5, 0.36)], less=((-0.23, 1.04, 0.03), (0.23, 1.28, 0.21), (-0.30, 0.95, -0.40), (0.30, 1.35, -0.145), (-0.30, 1.44, -0.40), (0.30, 1.70, 0.12)))
BODIES['Bravo_3'] = dict(rb(PRO + 'Police_Male_02', 'm158', 'pistol', tone=((59, 62, 64), 0.8, 0.1, 1.8), people=[([(2408, 60), (2708, 60), (2708, 220), (2408, 220)], (2448, 90, 2668, 190), 1.66, 1.50)]), skip=('m158_opacity', 'm158_helmet'), height=1.84, kit=dict(cloth=((53, 57, 63), 0.8, .05, .13, 1, 0, .5), legs=((49, 52, 57), 0.8, .05, .13, 1, 0, 1), vest=((31, 32, 34), 0.8, .11, .22, .8, .7, .3), knit=((27, 28, 31), 0.8, .03, .08, 1, 0, .1), boot=((27, 26, 26), 0.8, .28, .50, 0, .6, .8)))
BODIES['Bravo_4'] = bravo(_fsb, ((60, 63, 65), 0.75, 0.1), height=1.88, people=[(*SLIT, 1.75, 1.45, 0.8)], kit=dict(camo=('print', (36, 38, 41), (63, 67, 71), (95, 99, 101)), knit=((37, 38, 40), 0.8, .03, .08, 1, 0, .1), boot=((37, 34, 31), 0.8, .24, .44, 0, .6, .7)))
BODIES['Alpha_5'] = dict(_fsb, tone={'helmet': ((158, 146, 114), 0.6, 0.15), 'mask': ((124, 114, 88), 0.7, 0.1)}, **CUT)
from house_list import HOUSE; BODIES.update(HOUSE)      # the White House: guests, staff, three special ones, three bosses
