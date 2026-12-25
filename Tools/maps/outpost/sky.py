"""Makes the Outpost sky from a Poly Haven pure sky: sun disc taken out (the real sun is a light), dust near the horizon, warm ground below.  Blender ... -P sky.py -- in.exr out.exr"""
import bpy, sys, numpy as np
src, out = sys.argv[sys.argv.index('--') + 1:]; i = bpy.data.images.load(src); w, h = i.size; a = np.empty(w * h * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(h, w, 4)[..., :3].copy()  # row 0 = bottom
lum = a @ np.array([.2126, .7152, .0722], np.float32); y, x = np.unravel_index(lum.argmax(), lum.shape); print('@@ sun elevation %.1f azimuth-u %.3f peak %.0f median %.3f' % ((y / h - .5) * 180, x / w, lum.max(), np.median(lum[h // 2:])))
cap = np.percentile(lum[h // 2:], 99.2) * 1.6; k = np.minimum(1, cap / np.maximum(lum, 1e-6)); a *= k[..., None]
el = (np.arange(h) + .5) / h * 180 - 90; up = lum[h // 2:].mean(); dust = np.array([1.0, .90, .76], np.float32) * np.median(lum[h // 2: h // 2 + h // 12]) * 1.05
t = np.clip(np.exp(-np.maximum(el, 0) / 7.0), 0, 1)[:, None, None] * .62; a = a * (1 - t) + dust * t
g = (a @ np.array([.2126, .7152, .0722], np.float32)); sat = .80; a = g[..., None] * (1 - sat) + a * sat
ground = np.array([.46, .36, .25], np.float32) * up * 1.6; b = np.clip(-el / 6, 0, 1)[:, None, None]; a = a * (1 - b) + ground * b
o = bpy.data.images.new('o', w, h, float_buffer=True); f = np.ones((h, w, 4), np.float32); f[..., :3] = a; o.pixels.foreach_set(f.ravel()); s = bpy.context.scene.render.image_settings; s.file_format = 'OPEN_EXR'; s.color_depth = '16'; s.color_mode = 'RGB'; s.exr_codec = 'DWAA'; bpy.context.scene.view_settings.view_transform = 'Raw'; o.save_render(out); print('@@ mean', a[h // 2:].mean((0, 1)))
