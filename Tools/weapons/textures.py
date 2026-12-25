"""Raw GLB images -> T_<id>_BC.jpg, T_<id>_N.png, T_<id>_MAS.png (R metallic, G occlusion, A smoothness), upscaled to 2K.
  python -I Tools/weapons/textures.py [id ...]      needs Pillow and numpy"""
import io, json, os, struct, sys, types
import numpy as np
from PIL import Image, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
for n in ('bpy', 'mathutils'): sys.modules[n] = types.ModuleType(n)          # the gun table is shared with the Blender side
sys.modules['mathutils'].Matrix = None
from guns import G
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); import where; RAW = where.RAW + '/objaverse/'
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Game', 'Weapons', 'Models')
SIZE = 2048

def glb(uid):
    b = open(f'{RAW}{uid}/model.glb', 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); o = 20 + n; m = struct.unpack('<I', b[o:o + 4])[0]; data = b[o + 8:o + 8 + m]
    def image(ref):
        v = j['bufferViews'][j['images'][j['textures'][ref['index']]['source']]['bufferView']]; s = v.get('byteOffset', 0); return Image.open(io.BytesIO(data[s:s + v['byteLength']]))
    return j, image

def up(im, size): return im if im.size[0] == size else im.resize((size, size), Image.LANCZOS)

def write(uid, material, folder, name, size=SIZE):
    j, image = glb(uid); m = next(x for x in j['materials'] if x['name'] == material); p = m['pbrMetallicRoughness']; os.makedirs(f'{OUT}/{folder}', exist_ok=True); t = f'{OUT}/{folder}/T_{name}'
    bc = up(image(p['baseColorTexture']).convert('RGB'), size).filter(ImageFilter.UnsharpMask(2, 60, 2)); bc.save(t + '_BC.jpg', quality=92, subsampling=0)
    n = np.asarray(up(image(m['normalTexture']).convert('RGB'), size), np.float32) / 127.5 - 1; n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-6; Image.fromarray(np.uint8(np.clip(n * 127.5 + 128, 0, 255))).save(t + '_N.png', optimize=True)
    mr = np.asarray(up(image(p['metallicRoughnessTexture']).convert('RGB'), size), np.float32) / 255; ao = np.asarray(up(image(m['occlusionTexture']).convert('RGB'), size), np.float32)[..., 0] / 255 if 'occlusionTexture' in m else np.ones(mr.shape[:2], np.float32)
    mas = np.stack([mr[..., 2] * p.get('metallicFactor', 1), ao, np.zeros_like(ao), 1 - mr[..., 1] * p.get('roughnessFactor', 1)], 2); Image.fromarray(np.uint8(np.clip(mas * 255 + 0.5, 0, 255)), 'RGBA').save(t + '_MAS.png', optimize=True)
    print('[HS]', name, 'metal %.2f' % mas[..., 0].mean(), 'ao %.2f' % ao.mean(), 'smooth %.2f' % mas[..., 3].mean())

def frag():
    j, image = glb('0d3ae94a74b747c7b725479acdd4fea2'); m = j['materials'][0]; g = m['extensions']['KHR_materials_pbrSpecularGlossiness']; os.makedirs(f'{OUT}/grenades', exist_ok=True); t = f'{OUT}/grenades/T_frag'
    A = lambda im: np.asarray(im, np.float32) / 255; d = A(image(g['diffuseTexture']).convert('RGB')); sg = A(image(g['specularGlossinessTexture']).convert('RGBA')); ao = A(image(m['occlusionTexture']).convert('L')); spec = sg[..., :3].max(2); metal = np.clip((spec - 0.1) / 0.35, 0, 1)
    bc = d * (1 - metal[..., None]) + np.maximum(sg[..., :3], d) * metal[..., None]; save(t, bc, metal, ao, sg[..., 3]); image(m['normalTexture']).convert('RGB').save(t + '_N.png', optimize=True)

def save(t, bc, metal, ao, smooth):
    q = lambda a: np.uint8(np.clip(a * 255 + 0.5, 0, 255)); Image.fromarray(q(bc)).save(t + '_BC.jpg', quality=92, subsampling=0); Image.fromarray(np.stack([q(metal), q(ao), np.zeros_like(q(ao)), q(smooth)], 2), 'RGBA').save(t + '_MAS.png', optimize=True)

def grenades(n=1024):
    """Painted sheet for the three grenades modelled in grenades.py: paint, chips, grime, stencils."""
    from PIL import ImageDraw, ImageFont
    rng = np.random.default_rng(3); noise = lambda s: np.asarray(Image.fromarray(np.uint8(rng.random((s, s)) * 255)).resize((n, n), Image.BICUBIC), np.float32) / 255
    big, mid, fine = noise(12), noise(60), noise(400); scr = np.asarray(Image.fromarray(np.uint8(rng.random((n // 2, 24)) * 255)).resize((n, n), Image.BICUBIC), np.float32) / 255
    R = dict(smoke=(0, .67, .5, 1), flash=(.5, .67, 1, 1), sticky=(0, .45, .5, .67), steel=(.5, .45, 1, .67), lever=(0, .25, .5, .45), cap=(.5, .25, 1, .45), dark=(0, 0, .5, .25), led=(.5, 0, .75, .25), pad=(.75, 0, 1, .25))
    paint = dict(smoke=((.33, .36, .34), 0, .38), flash=((.16, .17, .165), 0, .42), sticky=((.17, .19, .12), 0, .32), steel=((.44, .44, .43), 1, .55), lever=((.27, .29, .22), .15, .42), cap=((.30, .33, .31), 0, .4), dark=((.012, .012, .012), 0, .15), led=((.65, .02, .01), 0, .85), pad=((.055, .05, .045), 0, .72))
    bc = np.zeros((n, n, 3), np.float32); metal = np.zeros((n, n), np.float32); sm = np.zeros((n, n), np.float32); ao = np.ones((n, n), np.float32); H = np.zeros((n, n), np.float32)
    mask = Image.new('L', (n, n)); D = ImageDraw.Draw(mask); font = lambda s: ImageFont.truetype(where.FONTS + 'BarlowCondensed-Bold.ttf', s)
    for x in (30, 286): D.text((x, 60), 'SMOKE', font=font(74), fill=255); D.text((x, 134), 'WHITE  8 SEC', font=font(36), fill=235); D.rectangle((0, 232, 511, 262), fill=255)
    for x in (540, 796): D.text((x, 268), 'STUN  1.5 SEC', font=font(38), fill=235)
    for x in (24, 200, 376): D.text((x, 392), 'CHG ADHESIVE', font=font(26), fill=220); D.text((x, 420), 'LOT 14-207', font=font(22), fill=200)
    text = np.asarray(mask, np.float32) / 255 * np.clip(mid * 2.2 - .1, .25, 1)
    for k, (x0, y0, x1, y1) in R.items():
        s = np.s_[int((1 - y1) * n):int((1 - y0) * n), int(x0 * n):int(x1 * n)]; c, m, g = paint[k]; v = .82 + .36 * big[s] * mid[s] + .1 * (fine[s] - .5); bc[s] = np.array(c) * v[..., None]; metal[s] = m; sm[s] = g + .16 * (mid[s] - .5) + .1 * (scr[s] - .5)
        if k in ('smoke', 'flash', 'sticky', 'lever', 'cap'):
            e = np.zeros_like(v); w = max(3, int(.03 * e.shape[0])); e[:w] = 1; e[-w:] = 1; chip = np.clip((mid[s] * .6 + fine[s] * .55 + e * .22 - .88) * 9, 0, 1); bc[s] = bc[s] * (1 - chip[..., None]) + np.array((.40, .39, .37)) * chip[..., None]; metal[s] = np.maximum(metal[s], chip); sm[s] += chip * .15; H[s] -= chip * .6
            t = text[s][..., None] * (1 - chip[..., None]); bc[s] = bc[s] * (1 - t) + np.array((.72, .72, .66)) * t
        dirt = np.clip(big[s] * 1.3 - .55, 0, 1) * .45; bc[s] = bc[s] * (1 - dirt[..., None]) + np.array((.10, .085, .065)) * dirt[..., None] if k != 'led' else bc[s]; sm[s] -= dirt * .3
    H += fine * .10 + scr * .05; gy, gx = np.gradient(H * 2.2); N = np.stack([-gx, gy, np.ones_like(gx)], 2); N /= np.linalg.norm(N, axis=2, keepdims=True); t = f'{OUT}/grenades/T_grenades'; save(t, bc, metal, ao, sm); Image.fromarray(np.uint8(N * 127.5 + 128)).save(t + '_N.png', optimize=True); print('[HS] grenade sheet')

def detail(n=512):
    """Tiling micro surface for close-ups (12 repeats over a gun): fine grain and hair scratches, as a normal and a grey multiplier."""
    from PIL import ImageDraw
    rng = np.random.default_rng(5); f = np.hypot(*np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n))) * n; spec = np.exp(-((np.log(f + 1e-3) - np.log(95)) / .75) ** 2) + .35 * np.exp(-((np.log(f + 1e-3) - np.log(18)) / .6) ** 2)
    grain = np.real(np.fft.ifft2(np.fft.fft2(rng.normal(size=(n, n))) * spec)); grain /= grain.std(); im = Image.new('L', (n * 3, n * 3)); d = ImageDraw.Draw(im)
    for _ in range(90):
        x, y = rng.uniform(0, n, 2); a = rng.normal(.35, .5); l = rng.uniform(20, 170); v = int(rng.uniform(50, 200))
        for i in range(3):
            for j in range(3): d.line((x + i * n, y + j * n, x + i * n + l * np.cos(a), y + j * n + l * np.sin(a)), fill=v)
    scratch = np.asarray(im.filter(ImageFilter.GaussianBlur(.6)), np.float32)[n:2 * n, n:2 * n] / 255; h = grain * .16 - scratch * 1.1
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2; N = np.stack([-gx, gy, np.ones_like(gx)], 2); N /= np.linalg.norm(N, axis=2, keepdims=True); os.makedirs(f'{OUT}/Shared', exist_ok=True)
    Image.fromarray(np.uint8(N * 127.5 + 128)).save(f'{OUT}/Shared/T_detail_N.png', optimize=True); Image.fromarray(np.uint8(np.clip(127.5 + grain * 7 + scratch * 60, 0, 255))).convert('RGB').save(f'{OUT}/Shared/T_detail_GREY.png', optimize=True); print('[HS] detail')

if __name__ == '__main__':
    want = sys.argv[1:] or list(G) + ['arms', 'grenades', 'detail']
    for k in want:
        if k == 'grenades': frag(); grenades()
        elif k == 'detail': detail()
        elif k == 'arms': write(G['p9']['uid'], 'material', 'arms', 'arms')
        elif G[k]['skin']: write(G[k].get('texture_uid', G[k]['uid']), G[k]['skin'], k, k)
