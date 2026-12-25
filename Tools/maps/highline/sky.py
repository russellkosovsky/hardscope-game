"""Blender: turns a sunset sky into the blue hour after rain: violet clouds become slate blue, only the open strip over the horizon keeps its fire. args: in.exr out.hdr [preview.png]
The .hdr is written here, not with Image.save(): Blender puts a display gamma into Radiance files, which makes a sky flat and pale."""
import bpy, sys, numpy as np, math
a = sys.argv[sys.argv.index('--') + 1:]; im = bpy.data.images.load(a[0]); w, h = im.size; p = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(p); c = p.reshape(h, w, 4)[..., :3].copy()  # row 0 = bottom
W = np.array([.2126, .7152, .0722], np.float32); L = c @ W; i = np.unravel_index(np.argmax(L), L.shape); print('@@ size', w, h, 'sun elevation', (i[0] + .5) / h * 180 - 90, 'u', (i[1] + .5) / w, 'max', L.max(), 'median sky', np.median(L[h // 2:]))
def ss(x, lo, hi): t = np.clip((x - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
def write_hdr(path, rgb):
    """Radiance picture, linear, top row first, run-length coded."""
    v = rgb.max(-1); m, e = np.frexp(np.maximum(v, 1e-9)); k = np.where(v > 1e-9, m * 256 / np.maximum(v, 1e-9), 0); q = np.clip(np.concatenate([rgb * k[..., None], (e + 128)[..., None].astype(np.float32)], -1), 0, 255).astype(np.uint8); hh, ww = v.shape
    with open(path, 'wb') as f:
        f.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n' + f'-Y {hh} +X {ww}\n'.encode()); head = bytes((2, 2, ww >> 8, ww & 255))
        for y in range(hh):
            f.write(head)
            for ch in range(4):
                r = q[y, :, ch]; cut = np.flatnonzero(np.diff(r)) + 1; st = np.concatenate([[0], cut]); ln = np.diff(np.concatenate([st, [ww]])); out = bytearray(); lit = bytearray()
                def flush():
                    for s in range(0, len(lit), 128): out.append(len(lit[s:s + 128])); out.extend(lit[s:s + 128])
                    lit.clear()
                for s, n in zip(st.tolist(), ln.tolist()):
                    b = int(r[s])
                    if n < 4: lit.extend(bytes((b,)) * n); continue
                    flush()
                    while n > 0: t = min(n, 127); out.append(128 + t); out.append(b); n -= t
                flush(); f.write(out)
elev = np.abs((np.arange(h) + .5) / h * 180 - 90)[:, None]; warm = (ss(c[..., 0] / np.maximum(c[..., 2], 1e-5), .95, 1.7) * (1 - ss(elev, 10, 30)))[..., None]
g = L[..., None]; cool = (g + (c - g) * .55) * np.array([.46, .72, 1.16], np.float32) * (1 - .50 * ss(elev, 6, 75))[..., None]; fire = (g + (c - g) * .85) * np.array([1.12, .70, .50], np.float32); c = cool * (1 - warm) + fire * warm
L = c @ W; med = np.median(L[h // 2:]); c /= (1 + np.maximum(L / med - 3, 0) / 9)[..., None]; c *= .20 / med   # the sun itself is below the horizon: its glare is rolled off softly
half = h // 2; low = c[half:][::-1] * (np.array([.16, .18, .22], np.float32) + .6 * np.exp(-elev[:half] / 2.0)[..., None]); b = low.reshape(half // 8, 8, w // 8, 8, 3).mean((1, 3)); c[:half] = np.repeat(np.repeat(b, 8, 0), 8, 1); c[half - 64:half] = low[-64:]  # below the horizon: haze over the city, soft except at the horizon
c = np.clip(c, 0, 60); write_hdr(a[1], c[::-1]); L = c @ W; print('@@ wrote', a[1], 'median sky', np.median(L[half:]), 'max', L.max(), 'mean', L[half:].mean())
if len(a) > 2:
    v = bpy.data.images.new('v', w // 4, h // 4); q = np.ones((h // 4, w // 4, 4), np.float32); x = c[::4, ::4] * 1.8; q[..., :3] = np.clip(x / (1 + x * .5), 0, 1) ** (1 / 2.2); v.pixels.foreach_set(q.ravel()); v.file_format = 'PNG'; v.filepath_raw = a[2]; v.save()
