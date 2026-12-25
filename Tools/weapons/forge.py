"""Bakes the etching of The Forge for each weapon: contour lines of a smooth 3D field in the gun's own space, so the pattern runs across UV seams.
  Blender -b --factory-startup --disable-autoexec -P Tools/weapons/forge.py -- carbine p9     (or: all)      -> T_<id>_ETCH.png (R line, G along the gun, B heat)"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
import build, rig
from guns import G
SIZE = 1024

def positions(meshes):
    """Gun-space position of every texel that is used."""
    out = np.full((SIZE, SIZE, 3), np.nan, np.float32)
    for m in meshes:
        P = m.co[m.tris]; T = (m.uv % 1.0 if m.uv.min() < -0.5 or m.uv.max() > 1.5 else m.uv) * SIZE - 0.5
        for p, t in zip(P, T):
            lo = np.maximum(np.floor(t.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(t.max(0)).astype(int) + 2, SIZE)
            if (hi <= lo).any(): continue
            e1, e2 = t[1] - t[0], t[2] - t[0]; det = e1[0] * e2[1] - e1[1] * e2[0]
            if abs(det) < 1e-9: continue
            x, y = np.meshgrid(np.arange(lo[0], hi[0]) - t[0, 0], np.arange(lo[1], hi[1]) - t[0, 1]); b = (x * e2[1] - y * e2[0]) / det; c = (e1[0] * y - e1[1] * x) / det
            pad = 1.5 / max(1.0, np.sqrt(abs(det))); inside = (b >= -pad) & (c >= -pad) & (b + c <= 1 + pad)
            out[lo[1]:hi[1], lo[0]:hi[0]][inside] = (p[0] + b[..., None] * (p[1] - p[0]) + c[..., None] * (p[2] - p[0]))[inside]
    return out

def field(p, seed, wave, n=28):
    """Smooth random field and its gradient per metre."""
    r = np.random.default_rng(seed); k = r.normal(size=(n, 3)); k *= (2 * np.pi / wave) * r.uniform(0.6, 1.3, (n, 1)) / np.linalg.norm(k, axis=1, keepdims=True); ph = r.uniform(0, 6.28, n)
    a = p @ k.T + ph; return np.cos(a).sum(1) / np.sqrt(n / 2), -(np.sin(a) @ k) / np.sqrt(n / 2)

def bake(name):
    g = G[name]; r = rig.load(g['uid'])
    if 'prepare' in g: g['prepare'](r)
    body = [m for m in r.meshes if m.mat == g['skin'] and m.name not in g['drop'] and 'bullet' not in m.name and 'slug' not in m.name]
    pos = positions(body); used = ~np.isnan(pos[..., 0]); p = pos[used].astype(float); p[:, 0] *= 0.6; img = np.zeros((SIZE, SIZE, 4), np.float32); img[..., 3] = 1
    h, dh = field(p, 7, 0.10); step = 0.4
    d = np.abs((h / step + 0.5) % 1 - 0.5) * step / (np.linalg.norm(dh, axis=1) + 8)                      # metres to the nearest contour
    patch, _ = field(p, 11, 0.16); line = np.clip((0.00042 - d) / 0.00036, 0, 1) * np.clip(patch * 1.5 + 0.35, 0, 1)
    heat, _ = field(p, 23, 0.05); y = p[:, 1]; img[used] = np.stack([line, (y.max() - y) / np.ptp(y), np.clip(heat * 0.35 + 0.5, 0, 1), np.ones(len(p))], 1)
    im = bpy.data.images.new('etch', SIZE, SIZE, alpha=False); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(img.reshape(-1)); im.file_format = 'PNG'; im.filepath_raw = f'{build.OUT}/{name}/T_{name}_ETCH.png'; im.save()
    print(f'[HS] etch {name}: {used.mean():.0%} of the sheet used, {line.mean():.1%} etched')

want = sys.argv[sys.argv.index('--') + 1:]
for n in ([k for k in G if G[k]['skin']] if want == ['all'] else want): bake(n)
