# Blender -b --factory-startup --disable-autoexec -P half.py -- codec file.exr [...]: rewrites Unity's 32 bit lightmaps in 16 bits (what the importer keeps anyway) and checks every pixel
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; codec, files = a[0], a[1:]; s = bpy.context.scene; s.view_settings.view_transform = 'Raw'
r = s.render.image_settings; r.file_format = 'OPEN_EXR'; r.color_mode = 'RGB'; r.color_depth = '16'; r.exr_codec = codec
def px(p):
    im = bpy.data.images.load(p, check_existing=False); im.colorspace_settings.name = 'Non-Color'; v = np.empty(len(im.pixels), dtype=np.float32); im.pixels.foreach_get(v); return im, v.reshape(-1, im.channels)[:, :3].astype(np.float64)
for f in files:
    im, old = px(f); tmp = f + '.half.exr'; im.save_render(tmp, scene=s); im2, new = px(tmp); d = np.abs(new - old); rel = (d / np.maximum(old, 1e-3)).max(); ok = im.size[:] == im2.size[:] and rel < 0.002 and old.max() < 65000
    print(f'HALF {os.path.basename(f)} {im.size[:]} max {old.max():.2f} worst error {rel:.5f} {os.path.getsize(f)/1e6:.1f} -> {os.path.getsize(tmp)/1e6:.1f} MB {"ok" if ok else "BAD"}')
    if ok and '--keep' not in sys.argv: os.replace(tmp, f)
