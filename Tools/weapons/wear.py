"""Where paint sits on each gun and where it goes first. GunPaint and WeaponCamo.shader read it.
  Blender -b --factory-startup --disable-autoexec -P Tools/weapons/wear.py -- carbine p9     (or: all)      -> Resources/Camos/Wear/<id>.png
R = chipped: hard outer edges, ridges, the hot end of the barrel. G = takes paint at all: not rounds, bolt, trigger, optics, sights, bore, rubber. B = rubbed by hands: grip, handguard, magazine. A = the dirt and marks of the gun's own paint, 0.5 = clean."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils.kdtree import KDTree
import build, rig
from guns import G
SIZE = 1024
OUT = os.path.join(build.ROOT, 'Assets', 'Game', 'Weapons', 'Resources', 'Camos', 'Wear')
BARE = ('bullet', 'slug', 'bolt', 'trigger', 'release', 'ejector', 'hammer', 'slidecatch', 'muzzlebreak', 'scope', 'lens', 'glass', 'reticle')      # parts that stay as they are, by the start of their name
HANDLED = ('clip', 'mag', 'handle', 'pump', 'slide', 'lid', 'front', 'casing')                                                                                    # parts a hand works all the time

def raster(meshes):
    """Position, normal and part of every texel in use."""
    pos = np.full((SIZE, SIZE, 3), np.nan, np.float32); nor = np.zeros((SIZE, SIZE, 3), np.float32); part = np.full((SIZE, SIZE), -1, np.int16)
    for i, m in enumerate(meshes):
        P = m.co[m.tris]; T = (m.uv % 1.0 if m.uv.min() < -0.5 or m.uv.max() > 1.5 else m.uv) * SIZE - 0.5
        for p, t, n in zip(P, T, m.nor):
            lo = np.maximum(np.floor(t.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(t.max(0)).astype(int) + 2, SIZE)
            if (hi <= lo).any(): continue
            e1, e2 = t[1] - t[0], t[2] - t[0]; det = e1[0] * e2[1] - e1[1] * e2[0]
            if abs(det) < 1e-9: continue
            x, y = np.meshgrid(np.arange(lo[0], hi[0]) - t[0, 0], np.arange(lo[1], hi[1]) - t[0, 1]); b = (x * e2[1] - y * e2[0]) / det; c = (e1[0] * y - e1[1] * x) / det
            pad = 1.5 / max(1.0, np.sqrt(abs(det))); inside = (b >= -pad) & (c >= -pad) & (b + c <= 1 + pad); b, c = b[..., None], c[..., None]; s = (slice(lo[1], hi[1]), slice(lo[0], hi[0]))
            pos[s][inside] = (p[0] + b * (p[1] - p[0]) + c * (p[2] - p[0]))[inside]; nor[s][inside] = (n[0] + b * (n[1] - n[0]) + c * (n[2] - n[0]))[inside]; part[s][inside] = i
    return pos, nor / (np.linalg.norm(nor, axis=-1, keepdims=True) + 1e-9), part

def edges(meshes, step=0.0007):
    """Points along every hard convex edge."""
    out = []
    for m in meshes:
        key = np.unique(np.round(m.co * 2e4).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1); t = key[m.tris]; p = m.co[m.tris]; fn = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); area = np.linalg.norm(fn, axis=1); fn /= area[:, None] + 1e-15; seen = {}
        for f in range(len(t)):
            if area[f] < 1e-10: continue
            for k in range(3):
                a, b = t[f, k], t[f, (k + 1) % 3]; o = seen.pop((min(a, b), max(a, b)), None)
                if o is None: seen[(min(a, b), max(a, b))] = (f, k); continue
                g, j = o; cos = float(fn[f] @ fn[g]); split = float(m.nor[f, k] @ m.nor[g, (j + 1) % 3] if t[g, (j + 1) % 3] == a else m.nor[f, k] @ m.nor[g, j])
                if cos > (0.90 if split < 0.9 else 0.72) or fn[f] @ (p[g, (j + 2) % 3] - p[f, k]) > -1e-6: continue
                q, r = p[f, k], p[f, (k + 1) % 3]; n = max(1, int(np.linalg.norm(r - q) / step)); out.append(q + (r - q) * ((np.arange(n) + .5) / n)[:, None])
    return np.concatenate(out)

def field(p, seed, wave, n=24):
    r = np.random.default_rng(seed); k = r.normal(size=(n, 3)); k *= (2 * np.pi / wave) * r.uniform(0.6, 1.4, (n, 1)) / np.linalg.norm(k, axis=1, keepdims=True); return np.cos(p @ k.T + r.uniform(0, 6.28, n)).sum(1) / np.sqrt(n / 2)

def pixels(name, kind):
    d = f'{build.OUT}/{name}'; f = next(x for x in os.listdir(d) if x.startswith(f'T_{name}_{kind}.') and not x.endswith('.meta')); im = bpy.data.images.load(f'{d}/{f}'); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.scale(SIZE, SIZE)
    a = np.empty(SIZE * SIZE * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(SIZE, SIZE, 4)

def blur(a, n):
    for ax in (0, 1): a = sum(np.roll(a, s, ax) for s in range(-n, n + 1)) / (2 * n + 1)
    return a

def bake(name):
    g = G[name]; r = rig.load(g['uid'])
    if 'prepare' in g: g['prepare'](r)
    body = [m for m in r.meshes if m.mat == g['skin'] and m.name not in g['drop']]; short = [m.name.replace('gun_', '') for m in body]; pos, nor, part = raster(body); used = part >= 0; p = pos[used].astype(float); n = nor[used]; who = part[used]
    solid = [m for m, s in zip(body, short) if not s.startswith(('bullet', 'slug'))]; mas = pixels(name, 'MAS')[used]; bc = pixels(name, 'BC')[used]; ao = mas[:, 1]; lum = bc[:, :3] @ [.3, .6, .1]

    pts = edges(solid); tree = KDTree(len(pts)); [tree.insert(q, i) for i, q in enumerate(pts)]; tree.balance(); d = np.fromiter((tree.find(q)[2] for q in p), float, len(p))
    m = pixels(name, 'N')[..., :2] * 2 - 1; ridge = blur((np.roll(m[..., 0], -1, 1) - np.roll(m[..., 0], 1, 1)) + (np.roll(m[..., 1], -1, 0) - np.roll(m[..., 1], 1, 0)), 1)[used]
    patchy = np.clip(0.62 + 0.30 * field(p, 3, 0.07), 0.15, 1); open_ = np.clip((ao - 0.35) / 0.5, 0, 1); mz = build.muzzle(r, g); hot = np.clip(1 - (p[:, 1] - mz[1]) / (0.02 if g.get('one_hand') else 0.05), 0, 1)
    chip = np.maximum(np.clip(1 - d / 0.007, 0, 1), np.clip(ridge * 1.5, 0, 1) * 0.7) * open_ * patchy + 0.22 * hot

    joints = lambda side: np.array([r.world[b][0][:3, 3] for b in r.bones if b.startswith(side + '_') and b not in (side + '_arm', side + '_elbow', side + '_wrist')])
    near = lambda q: np.sqrt(np.min(((p[:, None] - q[None]) ** 2).sum(-1), 1)) if len(q) else np.full(len(p), 9.0)
    rh, lh = near(joints('R')), near(joints('L')); rub = np.maximum(np.exp(-(rh / 0.028) ** 2), 0.9 * np.exp(-(lh / 0.030) ** 2)); handled = np.array([s.startswith(HANDLED) for s in short])[who]; rub = np.clip(rub + 0.20 * handled, 0, 1) * (0.35 + 0.65 * open_) * np.clip(0.75 + 0.35 * field(p, 5, 0.03), 0.2, 1)

    paint = np.where(np.array([s.startswith(BARE) for s in short])[who], 0.0, 1.0); s = np.array(g['sight'], float)
    if 'front' in g:                                              # iron sights stay dark: they are for aiming
        f = np.array(g['front'], float); u = (f - s) / np.linalg.norm(f - s); q = p - s; off = np.linalg.norm(q - (q @ u)[:, None] * u, axis=1); paint *= np.clip((off - 0.0075) / 0.002, 0, 1)
    out = p[:, [0, 2]] - mz[[0, 2]]; rad = np.linalg.norm(out, axis=1); inward = (out * n[:, [0, 2]]).sum(1) < -0.2 * rad; paint[(rad < 0.018) & inward & (p[:, 1] < mz[1] + 0.12)] = 0
    if not g.get('one_hand'): grey = np.ptp(bc[:, :3], axis=1) < 0.35 * bc[:, :3].max(1) + 0.02; paint[(p[:, 1] > p[:, 1].max() - 0.014) & grey] = 0      # rubber butt pad, not a wooden stock

    tone = np.zeros((SIZE, SIZE), np.float32); tone[used] = lum + 0.004; mean = blur(blur(tone, 14), 14) / np.maximum(blur(blur(used.astype(np.float32), 14), 14), 1e-3)      # darker than its surroundings = dirt
    dirt = 0.5 * np.clip(0.4 + 0.6 * tone[used] / np.maximum(mean[used], 1e-4), 0.35, 1) * (0.45 + 0.55 * np.clip((ao - 0.2) / 0.6, 0, 1))

    v = np.zeros((SIZE, SIZE, 4), np.float32); v[used] = np.stack([np.clip(chip, 0, 1), paint, rub, dirt], 1); w = used.astype(np.float32)
    for _ in range(12):                                          # paint over the gaps between islands, for the small mips
        k = sum(np.roll(w, s, a) for a in (0, 1) for s in (-1, 1)); f = sum(np.roll(v * w[..., None], s, a) for a in (0, 1) for s in (-1, 1)) / np.maximum(k, 1)[..., None]; new = (w == 0) & (k > 0); v[new] = f[new]; w[new] = 1
    v[w == 0] = v[used].mean(0); os.makedirs(OUT, exist_ok=True)
    im = bpy.data.images.new('wear', SIZE, SIZE, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(v.reshape(-1)); im.file_format = 'PNG'; im.filepath_raw = f'{OUT}/{name}.png'; im.save()
    print(f'[HS] wear {name}: {len(pts)} edge points, {(chip > .6).mean():.0%} chipped, {paint.mean():.0%} takes paint, {(rub > .5).mean():.0%} rubbed')

if __name__ == '__main__':
    want = sys.argv[sys.argv.index('--') + 1:]
    for n in ([k for k in G if G[k]['skin']] if want == ['all'] else want): bake(n)
