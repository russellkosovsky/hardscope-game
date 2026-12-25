"""Builds each body's atlas: base colour, normal (OpenGL) and MAS. Run with the venv Python (Pillow + numpy).
  python textures.py <RAW dir> <bodies dir> <out dir> [name ...]
MAS here: R metallic, G occlusion, B 0..0.45 cloth that takes the tint / above 0.6 glowing eyes, A smoothness."""
import os, sys, zlib, numpy as np
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from body_list import BODIES
Image.MAX_IMAGE_PIXELS = None
A = lambda im: np.asarray(im).astype(np.float32) / 255
def img(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))
def blur(a, r): return A(img(a).filter(ImageFilter.GaussianBlur(r))) if a.max() <= 1.001 else a
def lum(a): return a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11
def sat(a): return (a.max(-1) - a.min(-1)) / np.maximum(a.max(-1), 0.02)
def ramp(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(h, w, cells, seed, octaves=4, rough=0.55):
    """Smooth fractal noise 0..1."""
    r = np.random.default_rng(seed); o = np.zeros((h, w), np.float32); amp = tot = 0; a = 1.0
    for k in range(octaves):
        ch, cw = max(2, int(cells * 2 ** k * h / w)), cells * 2 ** k; g = Image.fromarray(r.random((ch + 1, cw + 1), np.float32)); o += np.asarray(g.resize((w, h), Image.BICUBIC)) * a; tot += a; a *= rough
    o /= tot; return np.clip((o - o.mean()) / (o.std() * 4 + 1e-6) + 0.5, 0, 1)

def clone(a, box, shift, feather=12):
    """Covers box with a patch taken from elsewhere, matched in brightness at the rim."""
    x0, y0, x1, y1 = box; m = np.zeros(a.shape[:2], np.float32); m[y0:y1, x0:x1] = 1; m = blur(m, feather / 2); m = np.clip(m * 2 - 0.6, 0, 1)[..., None]; s = np.roll(a, (-shift[1], -shift[0]), (0, 1)); rim = (m[..., 0] > 0.05) & (m[..., 0] < 0.6)
    return a * (1 - m) + np.clip(s * ((a[rim].mean(0) + 0.02) / (s[rim].mean(0) + 0.02)), 0, 1) * m
def cover(a, box, seed=3, grain=0.02):
    """Covers box with the tone of its rim plus cloth grain."""
    x0, y0, x1, y1 = box; p = 8; ring = np.concatenate([a[y0-p:y0, x0:x1].reshape(-1, a.shape[-1]), a[y1:y1+p, x0:x1].reshape(-1, a.shape[-1])]); m = np.zeros(a.shape[:2], np.float32); m[y0:y1, x0:x1] = 1; m = blur(m, 3)[..., None]; g = np.random.default_rng(seed).normal(0, grain, a.shape[:2])[..., None]; return a * (1 - m) + np.clip(np.median(ring, 0) + g, 0, 1) * m

def flesh(n=512, seed=5):
    """Cross-section of a severed limb: skin rim, fat, fibrous muscle, bone and marrow. Returns colour, normal, MAS."""
    y, x = np.mgrid[0:n, 0:n] / (n / 2) - 1; r = np.sqrt(x * x + y * y); a = np.arctan2(y, x); no = noise(n, n, 6, seed); fine = noise(n, n, 40, seed + 1, 3); w = r + (no - 0.5) * 0.18
    fib = 0.5 + 0.5 * np.sin(a * 26 + no * 9 + r * 5) * noise(n, n, 14, seed + 2); mus = np.stack([0.20 + 0.20 * fib, 0.028 + 0.03 * fib, 0.024 + 0.025 * fib], -1); fat = np.array([0.42, 0.25, 0.13]) * (0.7 + 0.5 * fine[..., None]); skin = np.array([0.22, 0.10, 0.08]) * (0.6 + 0.6 * fine[..., None]); bone = np.array([0.62, 0.52, 0.38]) * (0.75 + 0.4 * fine[..., None]); mar = np.array([0.25, 0.03, 0.02]) * (0.6 + 0.8 * fine[..., None])
    c = mus.copy(); k = lambda lo, hi: ramp(w, lo, hi)[..., None]; c = c * (1 - k(0.80, 0.84)) + fat * k(0.80, 0.84); c = c * (1 - k(0.89, 0.93)) + skin * k(0.89, 0.93); kb = 1 - ramp(r + (no - 0.5) * 0.03, 0.13, 0.17)[..., None]; c = c * (1 - kb) + bone * kb; km = 1 - ramp(r, 0.03, 0.07)[..., None]; c = c * (1 - km) + mar * km; bl = ramp(noise(n, n, 5, seed + 3), 0.42, 0.7)[..., None] * 0.7; c = c * (1 - bl) + np.array([0.13, 0.008, 0.006]) * bl
    h = blur(no * 0.6 + fib * 0.25 + fine * 0.15, 1.5); gy, gx = np.gradient(h); nn = np.stack([-gx * 22, gy * 22, np.ones_like(h)], -1); nn /= np.linalg.norm(nn, axis=-1, keepdims=True); mas = np.stack([0 * h, 0.55 + 0.45 * h, 0 * h, 0.62 + 0.25 * bl[..., 0]], -1); return c, nn * 0.5 + 0.5, mas

def rocketbox(spec, raw):
    """Stacks colour, normal and converted specular of every material into the atlas."""
    W, H = spec['size']; bc = np.zeros((H, W, 3), np.float32) + 0.03; nm = np.zeros((H, W, 3), np.float32) + [0.5, 0.5, 1]; mas = np.zeros((H, W, 4), np.float32) + [0, 1, 0, 0.2]; d = os.path.join(raw, spec['tex']); al = np.ones((H, W), np.float32)
    for m, (x, y, w, h) in spec['atlas'].items():
        if m.startswith('x_'): continue                                                                             # sewn on by tailor.py, painted by wear.py
        f = lambda k: next((os.path.join(d, m + s) for s in k if os.path.exists(os.path.join(d, m + s))), None); cf = f(['_color_acu.tga', '_color.tga'])
        src = Image.open(cf); c = A(src.convert('RGB')); a = A(src.getchannel('A')) if src.mode == 'RGBA' else None
        for op in spec.get('patch', {}).get(m, ()): c = globals()[op[0]](c, *op[1:])
        fn, fs = f(['_normal.tga']), f(['_specular.tga']); n = A(Image.open(fn).convert('RGB')) if fn else np.zeros((8, 8, 3), np.float32) + [0.5, 0.5, 1]; s = A(Image.open(fs).convert('RGB')) if fs else np.zeros((8, 8, 3), np.float32) + 0.1
        if m.endswith('_opacity') and 'undead' in spec: c, n = comb(c, a)
        rs = lambda q: A(img(q).resize((w, h), Image.LANCZOS)); c, n, s = rs(c), rs(n), rs(s); sp = lum(s); st = sat(c); hw = 1 - ramp(st, 0.10, 0.2)
        metal = ramp(sp, 0.55, 0.8) * hw; head = m.endswith('_head'); skin = ramp(c[..., 0] - c[..., 2], 0.10, 0.2) * ramp(lum(c), 0.12, 0.25) if not head else np.ones((h, w), np.float32); smooth = 0.14 + 0.62 * sp; smooth = smooth * (1 - skin) + (0.30 + 0.35 * sp) * skin
        if 'undead' not in spec: smooth = smooth * skin + (0.05 + 0.42 * sp) * (1 - skin)                                   # woven cloth and webbing; the undead keep their old, damper look
        if 'tone' in spec: k = (ramp(c[..., 0] - c[..., 2], 0.08, 0.16) if head else skin)[..., None]; c = c * k + tone(c, *spec['tone']) * (1 - k)
        if m.endswith('_opacity'): smooth = smooth * 0 + 0.06; skin = skin * 0                                      # hair cards: matte, or they mirror the sky
        cav = np.clip(0.5 + (lum(c) - lum(blur(c, 6))) * 2.2, 0, 1); occ = np.clip(0.72 + 0.5 * cav, 0, 1); cloth = (1 - skin) * (1 - metal) * 0.45
        if not head: k = (skin * 0.45)[..., None]; c = c * (1 - k) + (lum(c)[..., None] * [1.06, 0.99, 0.93]) * k      # bare arms were far redder than the faces
        bc[y:y+h, x:x+w] = c; nm[y:y+h, x:x+w] = n; mas[y:y+h, x:x+w] = np.stack([metal, occ, cloth, smooth], -1)
        if a is not None: al[y:y+h, x:x+w] = A(img(a).resize((w, h), Image.LANCZOS))
    return bc, nm, mas, al

def comb(c, a, clip=0.35):
    """Hair cards come without a normal map and shine like a cap: locks and strands out of the picture itself, as relief and as light and dark."""
    def soft(v, r): x = np.arange(-int(r * 3) - 1, int(r * 3) + 2); g = np.exp(-x * x / (2 * r * r)); g /= g.sum(); return np.apply_along_axis(np.convolve, 1, np.apply_along_axis(np.convolve, 0, v, g, 'same'), g, 'same')
    on = (a > clip).astype(np.float32); l = np.log(lum(c) + 0.03); low = lambda r: soft(l * on, r) / np.maximum(soft(on, r), 0.02); fine, lock = low(0.8) - low(3), low(2.5) - low(9); fit = lambda v: np.clip(v / (2.2 * v[on > 0].std()), -1, 1) * on; fine, lock = fit(fine), fit(lock)
    k = l.shape[0] / 512; gy, gx = np.gradient(fine * 0.55 * k + lock * 2.6 * k); nn = np.stack([-gx, gy, np.ones_like(gx)], -1); nn /= np.linalg.norm(nn, axis=-1, keepdims=True); return np.clip(c * np.exp(0.42 * fine + 0.40 * lock - 0.12)[..., None], 0, 1), (nn * 0.5 + 0.5).astype(np.float32)

def grade(c, mul=(1, 1, 1), gamma=1.0, sat_=1.0):
    c = np.clip(c, 0, 1) ** gamma * np.array(mul, np.float32); l = lum(c)[..., None]; return np.clip(l + (c - l) * sat_, 0, 1)
LIGHT = np.float32([0.2126, 0.7152, 0.0722])
def linear(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)
def people(bc, outline, face, rg, gb, bright=1.0, keep=0.6):
    """Skin with the colour it has in neutral light: rg and gb are the red : green and green : blue of the face in linear light, bright is times the brightness it has now. keep = how much of the differences within one man (lips, ears, neck) stays.
    Works inside the outline on what is skin or hair: far more red than blue, which no cloth, strap or lens there is. face: the box whose middle value counts as his colour."""
    x, y = np.min(outline, 0); u, v = np.max(outline, 0); area = Image.new('L', (int(u - x), int(v - y))); ImageDraw.Draw(area).polygon([(px - x, py - y) for px, py in outline], fill=255); c = bc[y:v, x:u]; f = slice(face[1] - y, face[3] - y), slice(face[0] - x, face[2] - x)
    m = A(area) * ramp(1 - c[..., 2] / np.maximum(c[..., 0], 0.02), 0.26, 0.38); l = linear(c); q = np.log(l + 0.002); rest = lambda d, to: np.log(to) + (d - np.median(d[f][m[f] > 0.9])) * keep
    a, b = rest(q[..., 0] - q[..., 1], rg), rest(q[..., 1] - q[..., 2], gb); n = np.stack([np.exp(a), np.ones_like(a), np.exp(-b)], -1); n *= (l @ LIGHT * bright / (n @ LIGHT))[..., None]; bc[y:v, x:u] = c * (1 - m[..., None]) + np.clip(srgb(n), 0, 1) * m[..., None]
def tone(c, to, contrast=0.8, keep=0.2, top=2.0):
    """One wanted cloth colour (sRGB 0..255) with the light and dark of the original on it. keep: how much of its own hue stays."""
    l = lum(c); k = np.minimum((np.maximum(l, 0.01) / np.median(l[l > 0.03])) ** contrast, top)[..., None]; t = np.array(to, np.float32) / 255; return np.clip(k * (t * (1 - keep) + t.mean() * c / np.maximum(l, 0.02)[..., None] * keep), 0, 1)
def matt(s, lo, hi):
    """The same differences in gloss, between lo and hi: cloth 0.05 to 0.2, nylon to 0.3, leather and plastic to 0.45."""
    a, b = np.percentile(s[s > 0.01], (5, 95)); return lo + (hi - lo) * np.clip((s - a) / max(b - a, 1e-3), 0, 1)
def soften(n, k): v = n * 2 - 1; v[..., :2] *= k; return v / np.linalg.norm(v, axis=-1, keepdims=True) * 0.5 + 0.5
def weave(c, n, s, amount, seed=7):
    """Threads, about two millimetres apart: seen at arm's length, gone from three metres on."""
    h, w = c.shape[:2]; y, x = np.mgrid[0:h, 0:w].astype(np.float32); wob = noise(h, w, 24, seed, 3) * 6; a, b = np.sin((x + y) * 1.75 + wob), np.sin((x - y) * 1.75 - wob); t = np.maximum(a, b) * (0.6 + 0.8 * noise(h, w, 60, seed + 1, 2)) * amount
    v = n * 2 - 1; v[..., 0] += t * 0.9; v[..., 1] += np.roll(t, 1, 0) * 0.9; return np.clip(c * (1 + t[..., None]), 0, 1), v / np.linalg.norm(v, axis=-1, keepdims=True) * 0.5 + 0.5, np.clip(s * (1 + t), 0, 1)
def put_flesh(spec, bc, nm, mas):
    if not spec.get('limbs'): return
    x, y, z = spec['flesh']; c, n, m = flesh(z); s = slice(y, y + z), slice(x, x + z); bc[s] = c; nm[s] = n; mas[s] = m
def save(name, out, bc, nm, mas, al=None, half=False):
    d = f'{out}/{name}'; os.makedirs(d, exist_ok=True); H, W = bc.shape[:2]; p = f'{d}/T_{name}'
    if al is not None and al.min() < 0.9: Image.fromarray((np.clip(np.dstack([bc, al]), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(p + '_BC.png', optimize=True); os.path.exists(p + '_BC.jpg') and os.remove(p + '_BC.jpg')
    else: img(bc).save(p + '_BC.jpg', quality=92, subsampling=0); os.path.exists(p + '_BC.png') and os.remove(p + '_BC.png')
    (img(nm) if not half else img(nm).resize((W // 2, H // 2), Image.LANCZOS)).save(p + '_N.png'); Image.merge('RGBA', [img(mas[..., k]).resize((W // 2, H // 2), Image.LANCZOS) for k in range(4)]).save(p + '_MAS.png')      # one by one: Pillow takes A for opacity and ruins the others where a surface is matt
    print('TEX', name, sum(os.path.getsize(os.path.join(d, f)) for f in os.listdir(d) if f.startswith('T_')) // 1024, 'KB')

def main():
    raw, bodies, out, names = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:] or list(BODIES)
    for n in names:
        spec = BODIES[n]
        if spec['kind'] == 'rocketbox': bc, nm, mas, al = rocketbox(spec, raw)
        else: import textures_glb; bc, nm, mas, al = textures_glb.load(spec, raw, bodies, n)
        if 'grade' in spec: bc = grade(bc, *spec['grade'])
        for who in spec.get('people', ()): people(bc, *who)
        if 'wear' in spec: import wear; bc, nm, mas, al = wear.paint(n, spec, bc, nm, mas, al)
        if spec.get('undead'): import undead; bc, nm, mas, al = undead.paint(n, spec, bodies, bc, nm, mas, al)
        if 'ember' in spec: import wear; bc, nm, mas = wear.after(n, spec, bodies, bc, nm, mas)
        if 'kit' in spec: import kit; bc, nm, mas = kit.paint(n, spec, bodies, bc, nm, mas)
        put_flesh(spec, bc, nm, mas); save(n, out, bc, nm, mas, al, 'wear' in spec)
if __name__ == '__main__': main()
