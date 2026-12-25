"""Makes the DRYDOCK sky from a Poly Haven pure sky (CC0): lifts the low sun to 17 degrees so it agrees with the shadows, tames its disc (the real sun is a light), lays warm haze along the horizon.
   Blender -b --factory-startup -P Tools/maps/drydock/sky.py -- in.exr out.exr [preview.png exposure]
Written as linear half-float EXR through the Raw view transform. Image.save() would silently gamma-encode a Radiance file."""
import bpy, sys, numpy as np, math
a = sys.argv[sys.argv.index('--') + 1:]; W = np.array([.2126, .7152, .0722], np.float32)
def load(f): im = bpy.data.images.load(f); w, h = im.size; p = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(p); return p.reshape(h, w, 4)[..., :3].copy(), w, h  # row 0 = bottom
p, w, h = load(a[0]); up = h // 2; c = p.copy()
e = np.linspace(0, 90, up); src = 90 * (e / 90) ** 1.53; r = up + src / 90 * (up - 1); r0 = r.astype(int); f = (r - r0)[:, None, None].astype(np.float32); c[up:up * 2] = p[r0] * (1 - f) + p[np.minimum(r0 + 1, h - 1)] * f
L = c @ W; i = np.unravel_index(np.argmax(L), L.shape); print('@@ sun at elevation %.1f, u %.4f, peak %.0f; upper half median %.3f mean %.3f' % ((i[0] + .5) / h * 180 - 90, (i[1] + .5) / w, L.max(), np.median(L[up:]), L[up:].mean()))
c *= np.minimum(1, 14 / np.maximum(L, 1e-6))[..., None]
v = (np.arange(h) + .5) / h * math.pi - math.pi / 2; u = (np.arange(w) + .5) / w * 2 * math.pi; ca = np.clip(np.cos(u - (i[1] + .5) / w * 2 * math.pi), 0, 1)[None, :]
# golden hour: more contrast, light catches the clouds warm towards the sun and leaves them slate away from it
sv, su = (i[0] + .5) / h * math.pi - math.pi / 2, (i[1] + .5) / w * 2 * math.pi; cosd = np.sin(v)[:, None] * math.sin(sv) + np.cos(v)[:, None] * math.cos(sv) * np.cos(u - su)[None, :]; close = np.clip((cosd + .25) / 1.25, 0, 1) ** 1.6
g = np.maximum(c @ W, 1e-5); m = .20; g2 = m * (g / m) ** 1.30; g2 = np.where(g2 > .9, .9 + (g2 - .9) * .55, g2); c *= (g2 / g)[..., None]; lit = np.clip((g2 - .10) / .45, 0, 1) * (.30 + .70 * close); c *= (1 - lit)[..., None] * np.array([.86, .95, 1.10], np.float32) + lit[..., None] * np.array([1.34, .90, .48], np.float32)
near = np.exp(-np.maximum(v, 0) / math.radians(7))[:, None]; k = (near * (.50 + .35 * close))[..., None]; warm = np.array([1.0, .54, .22], np.float32) * (.15 + .60 * close[..., None] ** 4) + np.array([.055, .055, .075], np.float32); c = c * (1 - k) + warm * k
low = v < 0; n = int(low.sum()); c[low] = c[up:up + n][::-1] * .35  # below the horizon: a dim mirror, seen only by probes
o = bpy.data.images.new('o', w, h, float_buffer=True); q = np.ones((h, w, 4), np.float32); q[..., :3] = c; o.pixels.foreach_set(q.ravel()); s = bpy.context.scene.render.image_settings; s.file_format = 'OPEN_EXR'; s.color_depth = '16'; s.color_mode = 'RGB'; s.exr_codec = 'DWAA'; bpy.context.scene.view_settings.view_transform = 'Raw'; o.save_render(a[1])
b, _, _ = load(a[1]); m = b[up:]; el = np.cos(v[up:])[:, None]; print('@@ read back: median %.3f (meant %.3f), solid-angle mean %.3f, horizontal irradiance / pi %.3f, worst error %.4f' % (np.median(m @ W), np.median(c[up:] @ W), float(((m @ W) * el).sum() / (el.sum() * w)), float(((m @ W) * el * np.sin(v[up:])[:, None]).sum() * 2 / (el.sum() * w)), float(np.abs(np.clip(b, 0, 1) - np.clip(c, 0, 1)).mean())))
if len(a) > 2:  # what the game will show: skybox factor 2.297, fog towards its colour, post exposure, filmic curve
    x = m[::2, ::2] * 2.297 * float(a[3]); x = x * .72 + np.array([.62, .60, .58], np.float32) * .28 * .8; x = x * 1.366 * .6; y = np.clip(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1) ** (1 / 2.2); t = bpy.data.images.new('p', y.shape[1], y.shape[0]); z = np.ones((*y.shape[:2], 4), np.float32); z[..., :3] = y; t.pixels.foreach_set(z.ravel()); t.filepath_raw = a[2]; t.file_format = 'PNG'; t.save()
