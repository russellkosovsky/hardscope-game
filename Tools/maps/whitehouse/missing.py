"""The people of the wall of the missing as they were alive: heads of the Rocketbox avatars (MIT), reshaped, with other hair, skin and clothes, smiling into another camera each time. Nobody in them ever lived. Gives plain colour pictures; missing_wall.py makes old prints and one atlas of them.
  $PY missing_wall.py --sets <dir>/sets      the blurred places behind them, first
  Blender -b --factory-startup --disable-autoexec -P Tools/maps/whitehouse/missing.py -- <dir> [name ...]
Two are met again in the house: butler and clara are the avatars of the Butler and of the Wailer, not reshaped."""
import glob, math, os, sys, time
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
sys.path.insert(0, ROOT + '/Tools/assets'); from common import RAW
AV = RAW + '/rocketbox/Assets/Avatars'; DOWN = Vector((0, 0, -1))
# head: avatar. morph: millimetres (wide, jaw, long, cheek, gap, brow, nose = (wide, out, down), lips) and eyes in per cent. skin: gain. hair: colour (dyes scalp, brows, beard). dye: (part, box, colour, only).
# face: smile 0 to 1.6, open = jaw in degrees, one = more on one side, lid = lower lids, brow. turn, tilt: head. body: shoulders. light, bg: which camera, where. see: metres of height in the picture, mid: its middle below the eyes, far: metres to the lens. size: pixels
W_, G_, NAVY = (.80, .79, .76), (.40, .40, .40), (.075, .085, .125)
P = dict(
 butler=dict(head='Business_Male_03', tie=(.33, .82, .66, 1), dye=[('body', (0, .80, .27, 1), (.84, .83, .80), 'skin'), ('body', (.73, .80, 1, 1), (.84, .83, .80), 'skin'), ('body', (0, 0, 1, .84), (.055, .055, .062), 'dark')], bow='white', tray=True, smile=1.25, brow=1.5, turn=8, tilt=-3, body=-14, light='window', bg='hall', see=.92, mid=-.225, off=.055, far=2.2, size=(640, 780)),
 clara=dict(head='Female_Adult_15', hair=(.20, .155, .12), dye=[('body', (0, 0, 1, 1), (.80, .78, .73), 'blue')], smile=1.25, open=2.2, turn=-9, tilt=5, body=14, light='window', bg='nursery', see=.40, mid=-.045, far=1.3, size=(600, 660)),
 ella=dict(head='Female_Adult_17', morph=dict(jaw=-1.5, eyes=5, lips=.6), smile=1.35, open=3, turn=12, tilt=-5, body=-20, light='flash', bg='lights', see=.40, mid=-.05, far=1.2, size=(600, 600)),
 mason=dict(head='Construction_Male_01', morph=dict(wide=2.5, nose=(1.2, 1, 1)), hat='helmet', bare=True, smile=.6, turn=-14, tilt=2, body=18, light='sun', bg='street', see=.46, mid=-.03, far=1.5, size=(500, 700)),
 doctor=dict(head='Medical_Male_01', morph=dict(wide=3.5, jaw=2.5, long=-1.5, cheek=2, nose=(1.6, .5, 1), eyes=-4), hair=(.33, .30, .28), old=True, smile=.7, turn=0, tilt=0, body=0, light='booth', bg='pale', see=.38, mid=-.045, far=1.5, size=(420, 520)),
 mei=dict(head='Medical_Female_01', morph=dict(cheek=1.5, eyes=3), smile=1.45, open=2.6, turn=10, tilt=4, body=-16, light='overcast', bg='leaves', see=.42, mid=-.055, far=1.4, size=(480, 700)),
 samuel=dict(head='Military_Male_04', morph=dict(wide=-1.5, eyes=4), dye=[('body', (0, 0, 1, 1), (.20, .24, .17), None)], plain=True, smile=1.2, open=1.6, one=.25, turn=-8, tilt=-4, body=12, light='sun', bg='leaves', see=.42, mid=-.045, far=1.3, size=(500, 700)),
 papa=dict(head='Male_Adult_03', morph=dict(cheek=2, long=1.5, nose=(1.5, .5, 1)), old=True, glass=(.30, .22, .10), smile=1.45, open=1.2, brow=1, turn=14, tilt=3, body=-24, light='lamp', bg='room', see=.42, mid=-.045, far=1.5, size=(500, 660)),
 ruth=dict(head='Business_Female_04', morph=dict(nose=(.9, 1, .5), jaw=1.5, wide=1.5, long=1), hair=(.30, .19, .12), smile=.55, turn=0, tilt=0, body=0, light='booth', bg='white', see=.36, mid=-.04, far=1.6, size=(420, 500)),
 jun1=dict(head='Female_Adult_03', smile=.25, turn=0, tilt=0, body=0, light='booth', bg='curtain', see=.30, mid=-.035, far=1.0, size=(400, 330)),
 jun2=dict(head='Female_Adult_03', smile=1.5, open=3, turn=6, tilt=9, body=6, light='booth', bg='curtain', see=.30, mid=-.035, far=1.0, size=(400, 330)),
 jun3=dict(head='Female_Adult_03', smile=1.0, open=9, brow=3, turn=-16, tilt=-10, body=-14, light='booth', bg='curtain', see=.30, mid=-.035, far=.95, size=(400, 330)),
 jun4=dict(head='Female_Adult_03', smile=1.1, shut=True, turn=4, tilt=-13, body=4, light='booth', bg='curtain', see=.29, mid=-.035, far=.9, size=(400, 330)),
 tom=dict(head='Business_Male_01', morph=dict(wide=-2, long=2.5, nose=(-.8, 1.2, 0), eyes=5), hair=(.46, .31, .17), dye=[('body', (0, 0, 1, .84), (.20, .21, .25), 'dark')], smile=.9, turn=-11, tilt=-2, body=22, light='studio', bg='mottled', see=.44, mid=-.055, far=2.0, size=(500, 640)),
 gregor=dict(old=True, head='Business_Male_04', morph=dict(wide=4, cheek=3.5, jaw=2, nose=(2, 1, 0)), smile=1.5, open=3.2, turn=6, tilt=5, body=-10, light='lamp', bg='kitchen', see=.335, mid=-.045, far=1.0, size=(660, 500)),
 elias=dict(head='Business_Male_05', morph=dict(wide=4.5, cheek=4, jaw=3.5, long=-2, nose=(2, 0, 1), eyes=3), skin=(1.16, 1.10, 1.04), tie=(.35, .84, .63, 1), dye=[('body', (.2, .3, .8, .7), (.84, .83, .80), 'purple'), ('body', (0, 0, 1, .84), (.36, .10, .12), 'dark')], bow='black', smile=1.5, open=2.8, turn=17, tilt=2, body=-26, light='studio', bg='dark', see=.42, mid=-.05, far=2.0, size=(480, 660)),
 nico=dict(head='Business_Male_06', morph=dict(cheek=2.5, brow=1), hat='toque', smile=1.3, open=2.4, one=.3, turn=-7, tilt=-5, body=10, light='flash', bg='kitchen', see=.52, mid=.0, far=1.3, size=(520, 700)),
 dad=dict(head='Fire_Male_02', bare=True, rough=.58, morph=dict(wide=1.5, jaw=1.5), smile=1.35, open=2.6, turn=8, tilt=2, body=-14, light='sun', bg='street', see=.44, mid=-.06, far=1.4, size=(520, 700)),
 gardener=dict(head='Gardener_Male_01', morph=dict(wide=-3, long=4, nose=(2, 2.5, 1), cheek=-2.5, eyes=-6), hair=(.74, .72, .68), old=True, hat='straw', smile=.7, turn=-18, tilt=-3, body=24, light='sun', bg='roses', see=.48, mid=-.03, far=1.6, size=(500, 700)),
 henrik=dict(head='Male_Adult_05', morph=dict(wide=3, jaw=2.5, long=-2, nose=(-.5, -1, -1.5), eyes=5, cheek=2.5), hair=(.25, .14, .075), skin=(1.03, .97, .92), smile=1.3, open=2, turn=12, tilt=-3, body=-18, light='sun', bg='sea', see=.36, mid=-.05, far=1.2, size=(700, 500)),
 jonas=dict(head='Medical_Male_04', morph=dict(eyes=4, cheek=1.5), dye=[('body', (0, 0, 1, 1), (.10, .12, .20), 'green')], hat='santa', smile=1.5, open=5, turn=-6, tilt=8, body=8, light='flash', bg='lights', red=True, see=.50, mid=.0, far=1.0, size=(600, 600)),
 nora=dict(head='Military_Female_01', morph=dict(jaw=1.5, nose=(.6, 0, 0)), hair=(.21, .12, .07), dye=[('body', (0, 0, 1, 1), NAVY, None)], plain=True, smile=.35, turn=0, tilt=0, body=0, light='booth', bg='pale', see=.37, mid=-.045, far=1.5, size=(420, 520)),
 abel=dict(head='Military_Male_01', rough=.58, morph=dict(wide=-2, long=2), alone=True, dye=[('body', (0, 0, 1, 1), (.36, .16, .12), None)], plain=True, hat='beanie', smile=1.4, open=2.8, turn=-10, tilt=3, body=14, light='overcast', bg='snow', see=.42, mid=-.03, far=1.2, size=(500, 660)),
 pilot=dict(head='Pilot_Male_01', morph=dict(wide=3, jaw=2, long=-1.5, nose=(1.5, 0, .5), gap=1), skin=(.92, .84, .76), smile=.6, turn=15, tilt=0, body=-22, light='overcast', bg='sky', see=.48, mid=-.02, far=1.6, size=(480, 660)),
 ilse=dict(head='Business_Female_04', morph=dict(wide=4, cheek=4, jaw=3, long=-2, nose=(2.2, 1, 1), eyes=-7, lips=-1), hair=(.78, .76, .73), old=True, glass=(.45, .30, .16), dye=[('body', (0, 0, 1, 1), (.30, .22, .33), None)], smile=1.2, turn=-13, tilt=4, body=20, light='window', bg='room', see=.40, mid=-.045, far=1.4, size=(500, 640)),
 oona=dict(head='Female_Adult_17', morph=dict(wide=2.5, cheek=2.5, nose=(-1, -1.5, -1.5), eyes=8, gap=1, lips=.8), hair=(.33, .10, .035), blond=True, freckles=True, dye=[('body', (0, 0, 1, 1), (.62, .52, .22), 'green')], smile=1.55, open=3, turn=-10, tilt=-8, body=8, light='sun', bg='sea', see=.36, mid=-.03, far=.62, size=(500, 660)),
 amara=dict(head='Medical_Female_01', rough=.62, morph=dict(nose=(2.4, .5, 0), lips=1.8, wide=1.5, eyes=6, jaw=1), skin=(.50, .37, .30), dye=[('body', (0, 0, 1, 1), (.58, .20, .11), 'light')], smile=1.3, open=2.4, turn=11, tilt=4, body=-18, light='sun', bg='street', see=.40, mid=-.05, far=1.2, size=(480, 660)))
SKINNY = dict(eye=(.17, .82, .37, 1), mouth=(0, .58, .21, 1))      # where the head's picture has eyeballs and teeth
# ---------------------------------------------------------------- pictures on the skin, as arrays with their origin in the upper left corner
def pixels(path): im = bpy.data.images.load(path); a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(im.size[1], im.size[0], 4)[::-1].copy(); bpy.data.images.remove(im); return a
def image(a, name, data=False): im = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True, is_data=data); im.pixels.foreach_set(a[::-1].astype(np.float32).ravel()); im.update(); im.pack(); return im
def cells(a, box): h, w = a.shape[:2]; return slice(int(box[1] * h), max(1, int(box[3] * h))), slice(int(box[0] * w), max(1, int(box[2] * w)))
def soft(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def only(c, kind):
    r, g, b = c[..., 0], c[..., 1], c[..., 2]; l = r * .3 + g * .59 + b * .11; skin = soft(.05, .14, r - b) * soft(.0, .05, r - g) * soft(.12, .22, l) * soft(.85, .70, (r - b) / np.maximum(r, .01))
    return dict(skin=skin, dark=soft(.42, .28, l), blue=soft(.0, .05, b - r), green=soft(.0, .05, g - r), purple=soft(.0, .05, b - g), light=soft(.35, .5, l) * (1 - skin)).get(kind, 1 - skin * .999)
def dye(a, box, col, kind, flat=.55):
    """The cloth keeps its folds and gets another colour."""
    s = cells(a, box); c = a[s][..., :3]; m = only(c, kind); l = c @ np.array([.3, .59, .11], np.float32); w = np.maximum(m, 1e-4); mean = (l * w).sum() / w.sum(); n = np.asarray(col, np.float32) * (1 + (l / max(mean, .02) - 1) * flat)[..., None]; a[s][..., :3] = c + (np.clip(n, 0, 1) - c) * m[..., None]
def hairy(a, col, blond=False):
    """Scalp, brows, lashes and beard: what is not skin on the upper part of the head's picture."""
    h, w = a.shape[:2]; y, x = np.mgrid[0:h, 0:w].astype(np.float32); u, v = x / w, y / h; c = a[..., :3]; l = c @ np.array([.3, .59, .11], np.float32); sat = (c.max(-1) - c.min(-1)) / np.maximum(c.max(-1), .02)
    face = soft(1.12, .92, np.hypot((u - .5) / .20, (v - .30) / .20)); m = np.maximum(soft(.40, .24, l), soft(.40, .24, sat) * (v < .60)) * (1 - face * soft(.17, .30, l) * soft(.24, .34, sat)); m = m * (v < .62); gone = np.zeros_like(m)
    for (cu, cv, ru, rv) in ((.43, .283, .040, .020), (.57, .283, .040, .020), (.5, .358, .045, .022), (.5, .412, .060, .020)): gone = np.maximum(gone, soft(1.15, .85, np.hypot((u - cu) / ru, (v - cv) / rv)))
    if blond: m = soft(.95, 1.06, np.hypot((u - .5) / .185, (v - .31) / .205)) * soft(.47, .42, v) * soft(.95, 1.1, np.hypot((np.abs(u - .5) - .25) / .055, (v - .355) / .075)) * soft(.10, .2, l); gone *= 0
    m = np.maximum(m * (1 - gone), soft(.60, .64, v) * soft(.10, .14, u) * (1 - only(c, 'skin')) * (l > .01)); keep = np.maximum((u < SKINNY['eye'][2]) * (v > SKINNY['mouth'][1]), 0); m = m * (1 - keep); n = np.asarray(col, np.float32) * (.45 + 1.25 * np.clip(l / max(np.median(l[m > .5]) if (m > .5).any() else .2, .03), 0, 1.9) * .5)[..., None]; a[..., :3] = c + (np.clip(n, 0, 1) - c) * m[..., None]
def lines(a, k=.27):
    """Age: forehead, crow's feet, under the eyes, beside the mouth. The head's picture is laid out alike for all of them."""
    h, w = a.shape[:2]; m = np.zeros((h, w), np.float32); r = .0021 * h; q = int(4 * r); L = [[(.418, v + .004), (.46, v - .003), (.50, v), (.54, v - .003), (.582, v + .004)] for v in (.183, .203, .224)] + [[(.492, .247), (.4915, .275)], [(.508, .247), (.5085, .275)]]
    for x in (1, -1): L += [[(.5 + x * (u - .5), v) for u, v in l] for l in ([(.384, .283), (.350, .266)], [(.383, .287), (.346, .287)], [(.385, .292), (.352, .306)], [(.404, .304), (.432, .315), (.462, .302)], [(.410, .311), (.434, .324), (.458, .312)], [(.467, .350), (.447, .378), (.436, .414)], [(.452, .424), (.447, .450)])]
    for l in L:
        for (u0, v0), (u1, v1) in zip(l, l[1:]):
            for t in np.linspace(0, 1, 26): cx, cy = (u0 + (u1 - u0) * t) * w, (v0 + (v1 - v0) * t) * h; x0, y0 = int(cx) - q, int(cy) - q; Y, X = np.mgrid[y0:y0 + 2 * q, x0:x0 + 2 * q]; m[y0:y0 + 2 * q, x0:x0 + 2 * q] = np.maximum(m[y0:y0 + 2 * q, x0:x0 + 2 * q], np.exp(-((X - cx) ** 2 + (Y - cy) ** 2) / (2 * r * r)))
    a[..., :3] *= 1 - m[..., None] * k * np.array([.75, 1, 1.05], np.float32)
def teeth(a): s = cells(a, (0, .68, .135, .95)); c = a[s][..., :3]; l = c @ np.array([.3, .59, .11], np.float32); m = soft(.20, .42, l)[..., None]; a[s][..., :3] = np.clip(c * (1 - m) + (c * .4 + l[..., None] * np.array([1.02, .99, .90]) * .9) * 1.35 * m, 0, 1)
def skin(a, gain): m = only(a[..., :3], 'skin'); h, w = a.shape[:2]; k = np.ones((h, w), np.float32); s = cells(a, (0, .58, .37, 1)); k[s] = 0; a[..., :3] = np.clip(a[..., :3] * (1 + (np.asarray(gain, np.float32) - 1) * (np.maximum(m, .0) * k)[..., None]), 0, 1)
# ---------------------------------------------------------------- the head
def morph(V, L, m):
    """V: points in metres before the pose. Everything fades out softly, so that nothing tears."""
    e, n, c = L['eye'], L['nose'], L['chin']; x, y, z = V[:, 0], V[:, 1], V[:, 2]; mm = .001; head = soft(c[2] - .055, c[2] + .005, z); front = soft(.035, -.03, y); side = np.sign(x) * np.minimum(1, np.abs(x) / .030)
    def near(p, r): return np.exp(-((x - p[0]) ** 2 + (y - p[1]) ** 2 + (z - p[2]) ** 2) / (r * r))
    D = np.zeros_like(V); D[:, 0] += side * m.get('wide', 0) * mm * head; D[:, 0] += side * m.get('jaw', 0) * mm * np.exp(-((z - c[2] - .022) / .028) ** 2) * front; D[:, 2] -= m.get('long', 0) * mm * soft(n[2] + .012, c[2], z) * head * front; D[:, 1] -= m.get('long', 0) * .2 * mm * near(c, .03)
    for s in (-1, 1):
        w = near((s * .043, n[1] + .035, n[2] - .018), .024); D[:, 0] += s * m.get('cheek', 0) * mm * .8 * w; D[:, 1] -= m.get('cheek', 0) * mm * .6 * w; q = (s * abs(e[0]), e[1] - .008, e[2]); w = near(q, .021); k = m.get('eyes', 0) / 100
        for i in (0, 2): D[:, i] += (V[:, i] - q[i]) * k * w
        D[:, 0] += s * m.get('gap', 0) * mm * near(q, .026); D[:, 2] += m.get('brow', 0) * mm * near((s * .036, e[1] - .02, e[2] + .017), .018)
    nw, no, nd = m.get('nose', (0, 0, 0)); w = near((0, n[1], n[2] - .004), .017); D[:, 0] += side * nw * mm * w; D[:, 1] -= no * mm * near(n, .014); D[:, 2] -= nd * mm * near(n, .015); o = L['mouth']; w = near(o, .017); D[:, 2] += (z - o[2]) * m.get('lips', 0) * .13 * w; D[:, 1] -= m.get('lips', 0) * .7 * mm * w; return V + D
class Person:
    def __init__(s, q, at=(0, 0, 0)):
        s.q = q; f = glob.glob(f"{AV}/*/{q['head']}/Export/{q['head']}.fbx")[0]; s.tx = os.path.dirname(os.path.dirname(f)) + '/Textures/'; old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); new = [o for o in bpy.data.objects if o not in old]
        for o in [o for o in new if o.type == 'MESH' and o.name[:2] == 'c_']: new.remove(o); bpy.data.objects.remove(o, do_unlink=True)
        s.ar = next(o for o in new if o.type == 'ARMATURE'); s.me = [o for o in new if o.type == 'MESH']; s.inv = s.ar.matrix_world.to_3x3().inverted(); s.rest = {b.name[6:]: s.ar.matrix_world @ b.head_local for b in s.ar.data.bones}; s.trim(); s.shape(); s.pose(); s.dress(); s.things = []; s.wear(); piv = bpy.data.objects.new('p', None); bpy.context.scene.collection.objects.link(piv)
        for o in [s.ar] + s.me + s.things:
            if o.parent is None: o.parent = piv
        piv.rotation_euler.z = math.radians(q.get('body', 0)); piv.location = at; bpy.context.view_layer.update(); s.mid = (s.place('LEye') + s.place('REye')) / 2
    def trim(s):
        import bmesh
        for o in s.me:
            names = [m.name.split('.')[0].split('_')[-1] for m in o.data.materials]; keep = {'head', 'body'} | (set() if s.q.get('bare') else {'opacity'}) | ({'helmet'} if s.q.get('hat') == 'helmet' else set()); bm = bmesh.new(); bm.from_mesh(o.data); uv = bm.loops.layers.uv.active; gone = []
            for f in bm.faces:
                n = names[f.material_index]; c = [sum(l[uv].uv[i] for l in f.loops) / len(f.loops) for i in (0, 1)]; c = (c[0], 1 - c[1]); inside = lambda b: b[0] <= c[0] <= b[2] and b[1] <= c[1] <= b[3]
                if n not in keep or s.q.get('alone') and n != 'head' and (o.matrix_world @ f.calc_center_median()).z > s.rest['Head'].z + .02 or n == 'body' and s.q.get('tie') and inside(s.q['tie']) or n == 'head' and any(inside(b) for b in s.q.get('cut', [])) or n == 'helmet' and s.visor(f): gone.append(f)
                elif n == 'head' and inside(SKINNY['eye']) and min((o.matrix_world @ f.calc_center_median() - s.rest[e]).length for e in ('LEye', 'REye')) < .03: f.material_index = len(names)      # eyeballs get a wet skin of their own
            if s.q.get('alone'):      # goggles and straps are islands of the same mesh: only the head itself, its eyes and its mouth stay
                left = set(f for f in bm.faces if names[min(f.material_index, len(names) - 1)] == 'head' and f not in set(gone)); isles = []
                while left:
                    todo = [left.pop()]; isle = set(todo)
                    while todo:
                        for v in todo.pop().verts:
                            for g in v.link_faces:
                                if g in left: left.discard(g); isle.add(g); todo.append(g)
                    isles.append(isle)
                big = max(isles, key=len); M = o.matrix_world; near = lambda i: (lambda c: min((c - s.rest[n]).length for n in ('LEye', 'REye')) < .02 or abs(c.x) < .02 and (c - s.rest['MTongue']).length < .035)(sum((M @ v.co for f in i for v in f.verts), Vector()) / sum(len(f.verts) for f in i)); gone += [f for i in isles if i is not big and not near(i) for f in i]
            bmesh.ops.delete(bm, geom=list(set(gone)), context='FACES'); bm.to_mesh(o.data); bm.free(); m = o.data.materials[names.index('head')].copy(); m.name = 'eye'; o.data.materials.append(m)
    def visor(s, f): c = sum((v.co for v in f.verts), Vector()) / len(f.verts); c = s.me[0].matrix_world @ c; return c.z < s.rest['LEye'].z + .045       # the pane before the face and the straps go, the shell stays
    def shape(s):
        r = s.rest; pts = np.concatenate([np.array([o.matrix_world @ v.co for v in o.data.vertices]) for o in s.me]); mid = pts[np.abs(pts[:, 0]) < .006]; e = r['LEye']; low = mid[(mid[:, 2] < r['MBottomLip'].z - .012) & (mid[:, 2] > r['MBottomLip'].z - .05)]; c = low[low[:, 1].argmin()]
        s.L = dict(eye=tuple(e), nose=tuple(r['MNose']), chin=tuple(c), mouth=(0, r['MUpperLip'].y, (r['MUpperLip'].z + r['MBottomLip'].z) / 2)); s.pts = pts; skull = []
        for o in s.me:
            uv = o.data.uv_layers.active.data; M = o.matrix_world
            for f in o.data.polygons:
                if o.data.materials[f.material_index].name.split('.')[0][-5:] == '_head' and sum(uv[i].uv[1] for i in f.loop_indices) / len(f.loop_indices) > .42: skull += [M @ o.data.vertices[i].co for i in f.vertices]
        s.skull = np.array(skull); s.top = s.skull[:, 2].max()
        for o in s.me:
            uv = o.data.uv_layers.active.data; g = {v.index: v.name for v in o.vertex_groups}; M = o.matrix_world; I = M.inverted(); done = set()
            for f in o.data.polygons:
                if o.data.materials[f.material_index].name.split('.')[0][-5:] != '_head': continue
                u, v = (sum(uv[i].uv[k] for i in f.loop_indices) / len(f.loop_indices) for k in (0, 1))
                if u > .145 or not .05 < v < .32: continue
                for i in f.vertices:
                    if i in done: continue
                    p = M @ o.data.vertices[i].co; done.add(i)
                    if abs(p.x) > .042 or abs(p.z - s.L['mouth'][2]) > .03: continue
                    up = sum(e.weight for e in o.data.vertices[i].groups if g[e.group].endswith('Head')) > .5; o.data.vertices[i].co = I @ (p + Vector((0, -.0030, -.0046) if up else (0, -.0012, -.0004)))
        if s.q.get('morph'):
            for o in s.me: M = np.array(o.matrix_world); I = np.linalg.inv(M); V = np.array([v.co for v in o.data.vertices]); w = morph(V @ M[:3, :3].T + M[:3, 3], s.L, s.q['morph']); o.data.vertices.foreach_set('co', (w @ I[:3, :3].T + I[:3, 3]).astype(np.float32).ravel()); o.data.update()
    # ---- bones, in millimetres and degrees of the room
    def b(s, n): return s.ar.pose.bones['Bip01 ' + n]
    def shift(s, n, x=0, y=0, z=0): b = s.b(n); b.matrix = Matrix.Translation(s.inv @ (s.face @ Vector((x, y, z))) / 1000) @ b.matrix; bpy.context.view_layer.update()
    def turn(s, n, M): b = s.b(n); t = b.matrix.to_translation(); A = s.inv @ M @ s.inv.inverted(); b.matrix = Matrix.Translation(t) @ A.to_4x4() @ Matrix.Translation(-t) @ b.matrix; bpy.context.view_layer.update()
    def place(s, n): return s.ar.matrix_world @ s.b(n).head
    def aim(s, n, child, to): v = (s.place(child) - s.place(n)).normalized(); s.turn(n, v.rotation_difference(Vector(to).normalized()).to_matrix())
    def pose(s):
        q = s.q; s.face = Matrix.Identity(3); rot = lambda a, ax: Matrix.Rotation(math.radians(a), 3, ax)
        for sd, x in (('L', 1), ('R', -1)): s.aim(f'{sd} UpperArm', f'{sd} Forearm', (x * .16, .02, -1)); s.aim(f'{sd} Forearm', f'{sd} Hand', (x * .05, -.18, -1))
        if q.get('tray'): s.aim('L UpperArm', 'L Forearm', (.30, -.22, -.93)); s.aim('L Forearm', 'L Hand', (.10, -.80, .58)); s.aim('L Hand', 'L Finger2', (.30, -.95, .12))
        H = rot(q.get('turn', 0), 'Z') @ rot(q.get('tilt', 0), 'Y'); half = rot(q.get('turn', 0) * .4, 'Z') @ rot(q.get('tilt', 0) * .4, 'Y'); s.turn('Neck', half); s.turn('Head', H @ half.inverted()); s.face = H; k = q.get('smile', 0); o = q.get('open', 0); s.turn('MJaw', H @ rot(o, 'X') @ H.inverted())
        for sd, x in (('L', 1), ('R', -1)):
            a = k * (1 + q.get('one', 0) * x); s.shift(sd + 'MouthCorner', 4.6 * a * x, 3.0 * a, 4.0 * a + .25 * o); s.shift(sd + 'Cheek', 1.4 * a * x, -1.2 * a, 3.0 * a); s.shift(sd + 'Caninus', 1.2 * a * x, 0, 1.4 * a); s.shift(sd + 'Upperlip', 1.0 * a * x, .5 * a, .5 * a + .55 * o); s.shift(sd + 'MouthBottom', 1.0 * a * x, .4 * a, .7 * a)
            s.shift(sd + 'EyeBlinkBottom', 0, 0, 1.0 * a); s.shift(sd + 'EyeBlinkTop', 0, 0, -.35 * a - (0 if not q.get('shut') else 9.5)); b = q.get('brow', 0) + .5 * a; s.shift(sd + 'InnerEyebrow', 0, 0, b); s.shift(sd + 'OuterEyebrow', 0, 0, b)
        s.shift('MUpperLip', 0, .5 * k, .3 * k + .65 * o); view = Matrix.Rotation(math.radians(-q.get('body', 0)), 3, 'Z') @ Vector((0, -1, .0))
        for sd in 'LR': d = (H @ Vector((0, -1, 0))).rotation_difference(view + Vector((0, 0, .02))).to_matrix(); s.turn(sd + 'Eye', d)
    # ---- skin, hair, cloth
    def dress(s):
        q = s.q
        for o in s.me:
            for i, m in enumerate(o.data.materials):
                b0 = m.name.split('.')[0]; eye = b0 == 'eye'; b0 = o.data.materials[[x.name.split('.')[0].split('_')[-1] for x in o.data.materials].index('head')].name.split('.')[0] if eye else b0; part = b0.split('_')[-1]; p = next((f for f in (s.tx + b0 + '_color.tga', s.tx + b0 + '_color_acu.tga') if os.path.exists(f)), None)
                if not p: continue
                m.use_nodes = True; t = m.node_tree; t.nodes.clear(); out = t.nodes.new('ShaderNodeOutputMaterial'); b = t.nodes.new('ShaderNodeBsdfPrincipled'); t.links.new(b.outputs[0], out.inputs[0]); a = pixels(p); I = b.inputs
                if part == 'head':
                    teeth(a)
                    if q.get('hair'): hairy(a, q['hair'], q.get('blond'))
                    if q.get('old'): lines(a)
                    if q.get('skin'): skin(a, q['skin'])
                    if q.get('freckles'): r = np.random.default_rng(3); h, w = a.shape[:2]; y, x = np.mgrid[0:h, 0:w]; [a.__setitem__((slice(max(0, cy - 9), cy + 10), slice(max(0, cx - 9), cx + 10), slice(0, 3)), a[max(0, cy - 9):cy + 10, max(0, cx - 9):cx + 10, :3] * (1 - np.array([.16, .30, .38]) * (g * np.exp(-((y[max(0, cy - 9):cy + 10, max(0, cx - 9):cx + 10] - cy) ** 2 + (x[max(0, cy - 9):cy + 10, max(0, cx - 9):cx + 10] - cx) ** 2) / 12.))[..., None])) for cx, cy, g in zip((r.normal(.5, .075, 420) * w).astype(int), (r.normal(.335, .035, 420) * h).astype(int), r.uniform(.3, 1, 420))]
                    if q.get('red') and eye: h, w = a.shape[:2]; y, x = np.mgrid[0:h, 0:w]; g = soft(1.1, .7, np.hypot(x / w - .264, y / h - .930) / .0125)[..., None]; a[..., :3] = a[..., :3] * (1 - g) + np.array([.80, .10, .06]) * g
                if part == 'body':
                    if q.get('plain'): a[..., :3] = a[..., :3].mean(-1, keepdims=True) * .35 + .33        # camouflage, name tapes and flags become one cloth
                    if q.get('skin'): skin(a, q['skin'])
                for where, box, col, kind in q.get('dye', []):
                    if where == part: dye(a, box, col, kind, .30 if q.get('plain') else .55)
                if part == 'opacity' and q.get('hair'): l = a[..., :3].mean(-1, keepdims=True); a[..., :3] = np.clip(np.array(q['hair']) * (.45 + .6 * l / max(.05, float(l[a[..., 3] > .5].mean()))), 0, 1)
                c = t.nodes.new('ShaderNodeTexImage'); c.image = image(a, f'{b0}{i}'); t.links.new(c.outputs[0], I['Base Color']); I['Roughness'].default_value = dict(head=q.get('rough', .46), body=.78, opacity=.55, helmet=.35).get(part, .6)
                if part == 'opacity': t.links.new(c.outputs[1], I['Alpha'])
                if part == 'head' and not eye: I['Subsurface Weight'].default_value = .16; I['Subsurface Radius'].default_value = (1, .35, .2); I['Subsurface Scale'].default_value = .006
                if eye: I['Roughness'].default_value = .04; I['Coat Weight'].default_value = .6; I['Coat Roughness'].default_value = .02; continue
                f = s.tx + b0 + '_normal.tga'
                if os.path.exists(f): im = bpy.data.images.load(f); im.colorspace_settings.name = 'Non-Color'; n = t.nodes.new('ShaderNodeTexImage'); n.image = im; nm = t.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = 2.4 if part == 'head' and q.get('old') else 1.1; t.links.new(n.outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], I['Normal'])
            md = o.modifiers.new('s', 'SUBSURF'); md.levels = md.render_levels = 1
    # ---- things they wear, made in the pose of rest and carried along by the head
    def wear(s):
        q = s.q; g = Mesh(); L = s.L; ez = L['eye'][2]; ey = L['eye'][1]; ring = s.skull[np.abs(s.skull[:, 2] - ez - .062) < .012]; ring = ring if len(ring) else s.skull; rx = np.abs(ring[:, 0]).max() + .005; y0, y1 = np.percentile(ring[:, 1], (2, 98)); cy, ry = (y0 + y1) / 2, (y1 - y0) / 2 + .006; hat = q.get('hat'); z0 = ez + .050; top = s.top
        def cap(prof, m, n=48, lean=(0, 0), rib=0, ribs=0): g.cloth(lambda u, v: (lambda r, z, a: Vector((rx * r * (1 + rib * math.cos(a * ribs)) * math.sin(a) + lean[0] * v * v, cy + ry * r * (1 + rib * math.cos(a * ribs)) * math.cos(a) + lean[1] * v * v, z)))(*prof(v), u * TAU), n, 18, m, (1, 1), True, .003)
        if hat == 'beanie': h = top + .022 - z0; cap(lambda v: (1.05 * math.cos(v * math.pi / 2) ** .55 if v < 1 else 0, z0 + h * v ** .85), 'wool', 120, rib=.012, ribs=40); cap(lambda v: (1.085 + .02 * math.sin(v * math.pi), z0 - .004 + .040 * v), 'wool', 120, rib=.012, ribs=40)
        if hat == 'toque': cap(lambda v: (1.04, z0 + .075 * v), 'linen', 60); cap(lambda v: ((1.04 + .30 * math.sin(min(1, v * 1.35) * math.pi / 2)) * (1 if v < .72 else math.cos((v - .72) / .28 * math.pi / 2) ** .6), z0 + .072 + .115 * v ** .8), 'linen', 90, lean=(.02, .01), rib=.045, ribs=17)
        if hat == 'santa':
            cap(lambda v: (1.03 * (1 - v ** 1.5) ** .9 + .03, z0 + .20 * v - .05 * v ** 3), 'red', 60, lean=(.150, .02), rib=.02, ribs=5)
            r = np.random.default_rng(5)
            for i in range(190): a = r.uniform(0, TAU); g.ball((rx * (1.05 + r.normal(0, .035)) * math.sin(a), cy + ry * (1.05 + r.normal(0, .035)) * math.cos(a), z0 + .010 + r.normal(0, .007)), r.uniform(.010, .017), 'fluff', 7, 5)
            g.ball((.152, cy + .02, z0 + .150), .030, 'fluff', 14, 10)
        if hat == 'straw': z0 += .016; cap(lambda v: ((1.04 - .10 * v if v < .6 else .98 * math.cos((v - .6) / .4 * math.pi / 2) ** .55), z0 + .082 * min(1, v / .6) + .016 * max(0, v - .6) / .4), 'straw', 60, rib=.012, ribs=5); cap(lambda v: (1.02 + 1.0 * v, z0 + .004 - .026 * v ** 1.6 + .012 * math.sin(v * 3)), 'straw', 80, rib=.016, ribs=3); cap(lambda v: (1.055, z0 + .004 + .024 * v), 'band', 60)
        if q.get('glass'):
            c = [Vector((sx * (abs(L['eye'][0]) + .0015), ey - .040, ez - .004)) for sx in (-1, 1)]; y = min(p for p in s.pts[(np.abs(s.pts[:, 2] - ez - .006) < .006) & (np.abs(s.pts[:, 0]) < .006)][:, 1]) - .003; rim = lambda c, k=1: [Vector((c.x + .0245 * k * math.copysign(abs(math.cos(a)) ** .8, math.cos(a)), y + .010 * (abs(c.x + .0245 * math.cos(a)) / .06) ** 2, c.z + .0185 * k * math.copysign(abs(math.sin(a)) ** .8, math.sin(a)))) for a in [TAU * i / 32 for i in range(32)]]
            for v in c: g.tube(rim(v), .0014, 'frame', 8, closed=True); p = rim(v, .97); g.quad(p, [(0, 0)] * len(p), 'lens')
            g.tube([Vector((-.0085, y + .0005, ez + .001)), Vector((0, y - .0015, ez + .004)), Vector((.0085, y + .0005, ez + .001))], .0013, 'frame', 8)
            for sx in (-1, 1): g.tube([Vector((sx * .0565, y + .010, ez + .004)), Vector((sx * .066, y + .035, ez + .004)), Vector((sx * .073, y + .095, ez + .001))], .0014, 'frame', 8)
        if g.f:
            o = g.object('things', .0001, 60); hd = s.ar.data.bones['Bip01 Head']; M = s.ar.matrix_world @ s.b('Head').matrix @ hd.matrix_local.inverted() @ s.ar.matrix_world.inverted(); o.matrix_world = M; s.things.append(o)
        g = Mesh()
        if q.get('bow'):
            c = s.rest['Neck']; f = s.pts[(np.abs(s.pts[:, 2] - c.z - .012) < .012) & (np.abs(s.pts[:, 0]) < .02)][:, 1].min(); m = 'linen' if q['bow'] == 'white' else 'black'; p = Vector((0, f - .008, c.z + .006))
            for sx in (-1, 1):
                for lay, big in ((0, 1.), (.004, .86)): g.cloth(lambda u, v, sx=sx, lay=lay, big=big: p + Vector((sx * (.004 + .050 * big * u), lay - .0035 * math.sin(math.pi * v) + .0022 * math.sin(v * math.pi * 5) * (1 - u) ** 2 + .010 * u * u, (v - .5) * (.013 + .021 * u ** .7) * big - lay * .4)), 14, 12, m, (.05, .03), True, .0015)
            g.cushion(p + Vector((0, -.004, 0)), (.014, .012, .017), m, .6, 6)
        if q.get('tray'):
            h = s.place('L Finger2') + Vector((.0, -.02, .022)); s.hand = h; g.lathe([(0, 0), (.150, 0), (.158, .004), (.172, .016), (.176, .016), (.160, .001), (.150, -.004), (0, -.004)], 'silver', 72, h)
            for x, y in ((-.05, .02), (.045, -.03), (.03, .07)): g.lathe([(0, .001), (.030, .002), (.004, .010), (.0035, .080), (.020, .100), (.027, .150), (.026, .185), (.0245, .185), (.0255, .150), (.018, .102), (0, .098)], 'crystal', 24, h + Vector((x, y, 0))); g.lathe([(0, .103), (.0175, .104), (.0245, .148), (0, .148)], 'wine', 20, h + Vector((x, y, 0)))
        if g.f: s.things.append(g.object('worn', .0001, 60))
# ---------------------------------------------------------------- cameras
def mat(name, col, rough=.75, metal=0, bump=0, scale=300, trans=0, sheen=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); I = b.inputs; I['Base Color'].default_value = (*col, 1); I['Roughness'].default_value = rough; I['Metallic'].default_value = metal; I['Transmission Weight'].default_value = trans; I['Sheen Weight'].default_value = sheen
    if trans: I['IOR'].default_value = 1.45
    if bump: n = t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = 4; u = t.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump; u.inputs['Distance'].default_value = .004; t.links.new(n.outputs[0], u.inputs['Height']); t.links.new(u.outputs[0], I['Normal'])
    return m
def lamp(kind, loc, to, e, size, col, name='l'): l = bpy.data.objects.new(name, bpy.data.lights.new(name, kind)); l.data.energy = e; l.data.color = col; setattr(l.data, 'angle' if kind == 'SUN' else 'size', size); l.location = loc; l.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(l)
def backdrop(path, t, y, high, glow, wide=1.6):
    q = P[os.path.basename(bpy.context.scene.render.filepath)[:-4]]; high = q['see'] * (q['far'] + y - t.y) / q['far'] * 1.14; t = t + Vector((q.get('bgx', 0) * high * wide, 0, q['mid'])); me = bpy.data.meshes.new('bg'); w = high * wide; me.from_pydata([(-w / 2 + t.x, y, t.z - high / 2), (w / 2 + t.x, y, t.z - high / 2), (w / 2 + t.x, y, t.z + high / 2), (-w / 2 + t.x, y, t.z + high / 2)], [], [(0, 1, 2, 3)]); u = me.uv_layers.new(name='u'); [setattr(u.data[i], 'uv', v) for i, v in enumerate([(0, 0), (1, 0), (1, 1), (0, 1)])]; o = bpy.data.objects.new('bg', me); bpy.context.scene.collection.objects.link(o)
    m = bpy.data.materials.new('bg'); m.use_nodes = True; n = m.node_tree; n.nodes.clear(); out = n.nodes.new('ShaderNodeOutputMaterial'); c = n.nodes.new('ShaderNodeTexImage'); c.image = bpy.data.images.load(path); b = n.nodes.new('ShaderNodeEmission' if glow else 'ShaderNodeBsdfPrincipled'); n.links.new(c.outputs[0], b.inputs[0]); n.links.new(b.outputs[0], out.inputs[0]); me.materials.append(m)
    if glow: b.inputs[1].default_value = glow
    else: b.inputs['Roughness'].default_value = .9
def take(name, out):
    q = P[name]; bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; t0 = time.time(); s.render.filepath = f'{out}/{name}.png'
    mat('linen', (.80, .79, .76), .85, bump=.25); mat('black', (.012, .012, .014), .5); mat('wool', (.17, .022, .018), .95, bump=.5, scale=500, sheen=.12); mat('red', (.36, .006, .008), .85, bump=.3, sheen=.12); mat('fluff', (.86, .85, .82), 1, bump=1, scale=420, sheen=.8); mat('straw', (.58, .43, .20), .8, bump=.6, scale=260); mat('band', (.05, .035, .025), .8); mat('frame', q.get('glass') or (.1, .1, .1), .3, .4); mat('silver', (.93, .92, .90), .16, 1, .02, 60); mat('crystal', (1, 1, 1), .02, trans=1); mat('wine', (.90, .72, .32), .03, trans=.9)
    l = mat('lens', (1, 1, 1), .02); n = l.node_tree; bs = next(x for x in n.nodes if x.type == 'BSDF_PRINCIPLED'); bs.inputs['Alpha'].default_value = .09; pp = Person(q); t = pp.mid.copy(); bg = f'{out}/sets/{q["bg"]}.png'; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; sky = w.node_tree.nodes['Background'].inputs; K = q['light']; at = lambda x, y, z: t + Vector((x, y, z)); ev = 0.
    if K == 'booth': sky[0].default_value = (.9, .95, 1, 1); sky[1].default_value = .35; lamp('AREA', at(0, -1.1, .42), t, 11, .55, (1, .97, .92)); lamp('AREA', at(0, -.8, -.6), t, 2.5, .6, (1, 1, 1)); backdrop(bg, t, t.y + .34, 1.5, 0)
    if K == 'studio': sky[0].default_value = (.5, .5, .55, 1); sky[1].default_value = .22; lamp('AREA', at(-.9, -1.1, .7), t, 24, .7, (1, .95, .88)); lamp('AREA', at(1.2, -.7, .1), t, 4, 1, (.85, .92, 1)); lamp('AREA', at(.5, .9, .8), t, 12, .4, (1, .9, .78)); backdrop(bg, t, t.y + 1.6, 2.6, .8)
    if K == 'flash': sky[0].default_value = (1, .72, .45, 1); sky[1].default_value = .10; lamp('AREA', at(.05, -q['far'], .10), t, 15 * q['far'] ** 2, .035, (1, .98, .95)); backdrop(bg, t, t.y + 1.7, 2.8, .7)
    if K == 'sun': sky[0].default_value = (.55, .72, 1, 1); sky[1].default_value = .75; lamp('SUN', at(-1.1, -.9, 1.35), t, 3.6, .02, (1, .92, .80)); lamp('AREA', at(.8, -1, -.5), t, 5, 1.2, (1, .9, .75)); backdrop(bg, t, t.y + 2.4, 3.4, 1.15)
    if K == 'overcast': sky[0].default_value = (.86, .93, 1, 1); sky[1].default_value = .85; lamp('AREA', at(-.3, -.9, 1.3), t, 14, 1.2, (.95, .98, 1)); backdrop(bg, t, t.y + 2.4, 3.4, 1.05)
    if K == 'window': sky[0].default_value = (1, .86, .70, 1); sky[1].default_value = .30; lamp('AREA', at(-1.15, -.75, .30), t, 26, .9, (.92, .97, 1)); lamp('AREA', at(1.3, -.3, .2), t, 3, .8, (1, .78, .52)); backdrop(bg, t, t.y + 2.0, 3.0, .85)
    if K == 'lamp': sky[0].default_value = (1, .62, .32, 1); sky[1].default_value = .22; lamp('AREA', at(.6, -.6, .85), t, 13, .22, (1, .68, .36)); lamp('AREA', at(-1, -1, .1), t, 3, .7, (1, .74, .46)); backdrop(bg, t, t.y + 1.8, 2.8, .8)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; c = at(0, 0, q['mid']); c.x = t.x + q.get('off', 0); cam.location = c + Vector((0, -q['far'], .03)); cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.sensor_fit = 'VERTICAL'; cam.data.sensor_height = 24; cam.data.lens = 24 * q['far'] / q['see']
    s.render.engine = 'CYCLES'; s.cycles.samples = int(os.environ.get('HS_SAMPLES', 128)); s.cycles.use_denoising = True; pr = bpy.context.preferences.addons['cycles'].preferences
    try: pr.compute_device_type = 'METAL'; pr.get_devices(); [setattr(d, 'use', d.type == 'METAL') for d in pr.devices]; s.cycles.device = 'GPU'
    except TypeError: pass
    z = float(os.environ.get('HS_ZOOM', 1)); s.render.resolution_x, s.render.resolution_y = (int(v * z) for v in q['size']); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = q.get('ev', .35); s.render.image_settings.file_format = 'PNG'; bpy.ops.render.render(write_still=True); print('@@', name, round(time.time() - t0, 1), 's', flush=True)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for n in a[1:] or P: take(n, a[0])
