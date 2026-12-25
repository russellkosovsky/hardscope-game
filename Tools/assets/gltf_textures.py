"""Read a .glb/.gltf and write packed game textures: <prefix>_BC.jpg (or .png with alpha), _N.png, _MAS.png (R metal, G occlusion, B height/0, A smoothness), _E.jpg.
Handles metallic-roughness, specular-glossiness and plain factors. Needs Pillow + numpy (scratch venv)."""
import base64, io, json, os, struct
import numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS = None
def load(path):
    if path.endswith('.glb'):
        b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; js = json.loads(b[20:20 + n]); bin_ = b[20 + n + 8:]
    else: js = json.load(open(path)); bin_ = None
    return js, bin_
class Doc:
    def __init__(s, path): s.path = path; s.js, s.bin = load(path); s.cache = {}
    def image(s, tex):
        if tex is None: return None
        t = s.js['textures'][tex['index']]; i = t.get('source')
        if i is None: i = next((e['source'] for e in t.get('extensions', {}).values() if 'source' in e), None)
        if i is None: return None
        if i not in s.cache:
            im = s.js['images'][i]
            if 'bufferView' in im: v = s.js['bufferViews'][im['bufferView']]; o = v.get('byteOffset', 0); data = s.bin[o:o + v['byteLength']]
            elif im['uri'].startswith('data:'): data = base64.b64decode(im['uri'].split(',', 1)[1])
            else: data = open(os.path.join(os.path.dirname(s.path), im['uri'].replace('%20', ' ')), 'rb').read()
            s.cache[i] = Image.open(io.BytesIO(data)); s.cache[i].load()
        return s.cache[i]
def fit(im, size, mode): im = im.convert(mode); k = size / max(im.size); return im.resize((max(4, round(im.width * k)), max(4, round(im.height * k))), Image.LANCZOS) if k < 1 else im
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)
def pack(doc, i, prefix, size):
    """Returns the material description used by prop.json."""
    m = doc.js['materials'][i] if i is not None and 'materials' in doc.js else {}; pbr = m.get('pbrMetallicRoughness', {}); sg = m.get('extensions', {}).get('KHR_materials_pbrSpecularGlossiness')
    alpha = m.get('alphaMode', 'OPAQUE'); d = dict(alpha=alpha, cutoff=m.get('alphaCutoff', 0.5), doubleSided=bool(m.get('doubleSided')), source=m.get('name', ''))
    bc = doc.image((sg or {}).get('diffuseTexture') if sg else pbr.get('baseColorTexture')); f = (sg.get('diffuseFactor') if sg else pbr.get('baseColorFactor')) or [1, 1, 1, 1]
    if bc is not None:
        a = np.asarray(fit(bc, size, 'RGBA')).astype(np.float32) / 255; a[..., :3] *= srgb(np.array(f[:3])) if min(f[:3]) < 0.99 else 1; a[..., 3] *= f[3]
        im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
        if alpha == 'OPAQUE': im.convert('RGB').save(prefix + '_BC.jpg', quality=92); d['bc'] = os.path.basename(prefix) + '_BC.jpg'
        else: im.save(prefix + '_BC.png'); d['bc'] = os.path.basename(prefix) + '_BC.png'
    else: d['color'] = [float(x) for x in list(srgb(np.array(f[:3]))) + [f[3]]]
    n = doc.image(m.get('normalTexture'))
    if n is not None: fit(n, size, 'RGB').save(prefix + '_N.png'); d['n'] = os.path.basename(prefix) + '_N.png'
    occ = doc.image(m.get('occlusionTexture')); O = None
    if occ is not None: O = np.asarray(fit(occ, size, 'RGB'))[..., 0].astype(np.float32) / 255
    if sg:
        t = doc.image(sg.get('specularGlossinessTexture')); sf = sg.get('specularFactor', [1, 1, 1]); gf = sg.get('glossinessFactor', 1)
        if t is not None:
            a = np.asarray(fit(t, size, 'RGBA')).astype(np.float32) / 255; S = a[..., 3] * gf; spec = np.power(a[..., :3].max(-1) * max(sf), 2.2); M = np.clip((spec - 0.12) / 0.35, 0, 1)
        else: S = gf; M = 1.0 if max(sf) > 0.4 else 0.0
    else:
        t = doc.image(pbr.get('metallicRoughnessTexture')); mf = pbr.get('metallicFactor', 1 if t is not None or bc is not None else 0); rf = pbr.get('roughnessFactor', 1)
        if t is not None: a = np.asarray(fit(t, size, 'RGB')).astype(np.float32) / 255; S = 1 - a[..., 1] * rf; M = a[..., 2] * mf
        else: S = 1 - rf; M = mf
    if isinstance(S, np.ndarray) or O is not None:
        shape = S.shape if isinstance(S, np.ndarray) else O.shape
        def full(x, v):
            if isinstance(x, np.ndarray): return x if x.shape == shape else np.asarray(Image.fromarray((x * 255).astype(np.uint8)).resize(shape[::-1])).astype(np.float32) / 255
            return np.full(shape, v if x is None else x, np.float32)
        half = [max(min(v, 256), v // 2) for v in shape[::-1]]; Image.merge('RGBA', [Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).resize(half, Image.BOX) for c in (full(M, 0), full(O, 1), np.zeros(shape, np.float32), full(S, .5))]).save(prefix + '_MAS.png')  # each channel for itself: Pillow multiplies RGB by A when it scales RGBA, and occlusion turns black where nothing shines
        d['mas'] = os.path.basename(prefix) + '_MAS.png'
    else: d['metallic'] = float(M); d['smoothness'] = float(S)
    e = doc.image(m.get('emissiveTexture')); ef = m.get('emissiveFactor', [0, 0, 0]); k = m.get('extensions', {}).get('KHR_materials_emissive_strength', {}).get('emissiveStrength', 1)
    if e is not None and max(ef) > 0: fit(e, size, 'RGB').save(prefix + '_E.jpg', quality=90); d['e'] = os.path.basename(prefix) + '_E.jpg'; d['emission'] = [x * k for x in ef]
    elif max(ef) > 0: d['emission'] = [x * k for x in ef]
    if 'KHR_materials_transmission' in m.get('extensions', {}): d['alpha'] = 'BLEND'; d.setdefault('color', [1, 1, 1, 0.25])
    return d
