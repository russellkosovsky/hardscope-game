"""Reads materials straight out of a .glb and lays them into the body's atlas."""
import io, json, struct, os, numpy as np
from PIL import Image
class Glb:
    def __init__(self, path):
        d = open(path, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; self.j = json.loads(d[20:20+n]); self.b = d[20+n+8:]
        self.mats = {m.get('name', f'mat{i}'): m for i, m in enumerate(self.j.get('materials', []))}
    def image(self, tex):
        if tex is None: return None
        i = self.j['images'][self.j['textures'][tex['index']]['source']]; v = self.j['bufferViews'][i['bufferView']]; o = v.get('byteOffset', 0); return Image.open(io.BytesIO(self.b[o:o+v['byteLength']]))
def load(spec, raw, bodies, name):
    import textures; from textures import A
    g = Glb(os.path.join(raw, spec['file'])); W, H = spec['size']; bc = np.zeros((H, W, 3), np.float32) + 0.03; nm = np.zeros((H, W, 3), np.float32) + [0.5, 0.5, 1]; mas = np.zeros((H, W, 4), np.float32) + [0, 1, 0, 0.2]; al = np.ones((H, W), np.float32)
    for m, (x, y, w, h) in spec['atlas'].items():
        d = g.mats[m]; p = d.get('pbrMetallicRoughness', {}); f = p.get('baseColorFactor', [1, 1, 1, 1]); sz = lambda im, mode='RGB': A(im.convert(mode).resize((w, h), Image.LANCZOS))
        b = g.image(p.get('baseColorTexture')); c = sz(b) if b else np.ones((h, w, 3), np.float32); c = c * (np.array(f[:3], np.float32) ** (1 / 2.2)); q = spec.get('mul', {}).get(m); c = textures.grade(c, *q) if q else c
        if b and b.mode in ('RGBA', 'LA') and spec.get('alpha') and m in spec['alpha']: al[y:y+h, x:x+w] = sz(b.convert('RGBA').getchannel('A'), 'L')
        n = g.image(d.get('normalTexture')); mr = g.image(p.get('metallicRoughnessTexture')); oc = g.image(d.get('occlusionTexture')); r = sz(mr) if mr else np.ones((h, w, 3), np.float32)
        metal = r[..., 2] * p.get('metallicFactor', 1.0) * spec.get('metal', {}).get(m, 1.0); smooth = 1 - np.clip(r[..., 1] * p.get('roughnessFactor', 1.0), 0, 1); smooth = np.clip(smooth * spec.get('gloss', {}).get(m, 1.0), 0, 0.92); occ = sz(oc)[..., 0] if oc else np.ones((h, w), np.float32); cloth = spec.get('cloth', {}).get(m, 0.0)
        o = lambda k: spec.get(k, {}).get(m)
        if o('tone'): c = textures.tone(c, *o('tone'))
        if o('matt'): smooth = textures.matt(smooth, *o('matt'))
        nn = sz(n) if n else np.zeros((h, w, 3), np.float32) + [0.5, 0.5, 1]
        if o('soften'): nn = textures.soften(nn, o('soften'))
        if o('weave'): c, nn, smooth = textures.weave(c, nn, smooth, o('weave'))
        for op in spec.get('patch', {}).get(m, ()): c = getattr(textures, op[0])(c, *op[1:])
        bc[y:y+h, x:x+w] = c; mas[y:y+h, x:x+w] = np.stack([metal, occ, np.full((h, w), 0.45 * cloth, np.float32), smooth], -1)
        nm[y:y+h, x:x+w] = nn
    return bc, nm, mas, al
if __name__ == '__main__':
    import sys
    for p in sys.argv[1:]:
        g = Glb(p); print('==', p.split('/')[-2][:8])
        for n, m in g.mats.items():
            q = m.get('pbrMetallicRoughness', {}); s = lambda t: (lambda i: f'{i.size[0]}{i.mode}' if i else '-')(g.image(t)); print('  ', repr(n), 'bc', s(q.get('baseColorTexture')), [round(x, 2) for x in q.get('baseColorFactor', [])], 'mr', s(q.get('metallicRoughnessTexture')), q.get('metallicFactor'), q.get('roughnessFactor'), 'n', s(m.get('normalTexture')), 'o', s(m.get('occlusionTexture')), 'e', s(m.get('emissiveTexture')), m.get('alphaMode', ''), list(m.get('extensions', {})))
