"""Weathered paint on steel, composed in numpy from CC0 photo textures and noise. Used for containers, crane, ship and other painted steel."""
import os, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
import sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import RAW, FONTS; TEX = RAW + '/polyhaven/tex/'
_c = {}
def photo(name, px, kind='diff'):
    k = (name, px, kind)
    if k not in _c:
        d = TEX + name; f = [x for x in os.listdir(d) if x.startswith(kind)][0]; _c[k] = np.asarray(Image.open(f'{d}/{f}').convert('RGB').resize((px, px), Image.LANCZOS)).astype(np.float32) / 255
    return _c[k]
def tile(a, h, w, oy, ox): return a[(np.arange(h)[:, None] + oy) % a.shape[0], (np.arange(w)[None, :] + ox) % a.shape[1]]
def fbm(h, w, scale, rng, octaves=5, gain=0.55, wrap=False):
    """0..1 noise, 'scale' = size in pixels of the largest blobs."""
    o = np.zeros((h, w), np.float32); amp = 1; tot = 0
    for i in range(octaves):
        s = max(1.0, scale / 2 ** i); gh, gw = max(2, int(round(h / s))) + (0 if wrap else 3), max(2, int(round(w / s))) + (0 if wrap else 3); g = rng.random((gh, gw)).astype(np.float32)
        if wrap: y, x = np.arange(h) * gh / h, np.arange(w) * gw / w; l = nd.map_coordinates(g, np.meshgrid(y, x, indexing='ij'), order=3, mode='grid-wrap')
        else: y, x = np.arange(h) / s + 1, np.arange(w) / s + 1; l = nd.map_coordinates(g, np.meshgrid(np.minimum(y, gh - 1), np.minimum(x, gw - 1), indexing='ij'), order=3, mode='nearest')
        o += amp * l; tot += amp; amp *= gain
    o /= tot; lo, hi = np.percentile(o, (0.5, 99.5)); return np.clip((o - lo) / (hi - lo), 0, 1)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def smear(m, keep, rng, wobble=0.35):
    """Runs a mask down the picture: every column carries on what is above it and fades. keep = fraction left after one row."""
    w = m.shape[1]; k = nd.gaussian_filter1d(rng.random(w).astype(np.float32), 1.2); k = (k - k.min()) / (np.ptp(k) + 1e-6); kk = keep ** (1 / (0.25 + 1.5 * k)); o = np.empty_like(m); c = np.zeros(w, np.float32); gate = 1 - wobble + wobble * k
    for y in range(m.shape[0]): c = np.maximum(m[y] * gate, c * kk); o[y] = c
    return nd.gaussian_filter(o, (2, 0.6))
def normal(h, ppm, strength=1.0, wrap=False):
    m = 'wrap' if wrap else 'nearest'; gx = nd.sobel(h, 1, mode=m) / 8 * ppm * strength; gy = nd.sobel(h, 0, mode=m) / 8 * ppm * strength; n = np.stack([-gx, gy, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return n * 0.5 + 0.5
def rgb(c): return np.array(c, np.float32) / 255

class Panel:
    """bc (sRGB 0..1), rust, height (m), smooth, ao for one flat piece of painted steel."""
    def __init__(s, h, w, ppm, paint, seed, wear=0.4, groove=None, edge=True, streak=1.0, grime=0.5, wrap=False):
        r = s.rng = np.random.default_rng(seed); s.h, s.w, s.ppm = h, w, ppm; T = int(2.0 * ppm); ox, oy = r.integers(0, T, 2)
        ph = tile(photo('rusty_metal_02', T), h, w, oy, ox); p2 = tile(np.rot90(photo('rusty_metal_02', T)) if wrap else photo('rusty_metal_02', int(T * 0.63))[:, ::-1], h, w, ox, oy); src = np.maximum((ph[..., 0] - ph[..., 2]), (p2[..., 0] - p2[..., 2]) * 0.8); lo, hi = np.percentile(src, (40, 97)); pm = np.clip((src - lo) / (hi - lo), 0, 1)
        big = fbm(h, w, 1.6 * ppm, r, 5, wrap=wrap); fine = fbm(h, w, 0.10 * ppm, r, 4, wrap=wrap); n = big * 0.5 + pm * 0.42 + fine * 0.16
        if edge:
            yy, xx = np.mgrid[0:h, 0:w]; d = np.minimum(np.minimum(xx, w - xx), np.minimum(yy, h - yy)) / ppm; n = n + 0.30 * np.exp(-d / 0.05) + 0.22 * np.exp(-(h - yy) / ppm / 0.16)
        if groove is not None: n = n + 0.05 * groove
        th = 1.02 - 0.42 * wear; s.rust = ss(th - 0.05, th + 0.05, n); halo = ss(th - 0.20, th + 0.02, n)
        run = smear(s.rust * ss(0.45, 0.8, fine), 0.988 if ppm > 200 else 0.976, r) * streak; run = np.clip(run - s.rust, 0, 1) if not wrap else run * 0
        # paint: faded, chalky, slightly uneven
        fade = fbm(h, w, 2.4 * ppm, r, 3, wrap=wrap); base = rgb(paint)[None, None] * (0.86 + 0.26 * fade[..., None]); g = base.mean(-1, keepdims=True); base = base * (1 - 0.18 * fade[..., None]) + (g * 0.6 + 0.4 * 0.62) * 0.18 * fade[..., None]
        lum = ph.mean(-1); lum = np.clip(lum / (np.median(lum) + 1e-6), 0.6, 1.25); base *= (0.72 + 0.28 * lum)[..., None]; base *= (0.95 + 0.10 * fine)[..., None]
        R1 = tile(photo('rust_coarse_01', T), h, w, ox, oy); R2 = tile(photo('rusty_metal_04', T), h, w, oy, ox); rusty = R1 * 0.85 * (0.55 + 0.75 * fine[..., None]) * np.array([1.0, 0.86, 0.76], np.float32); k = ss(0.55, 0.9, big)[..., None]; rusty = rusty * (1 - 0.35 * k) + R2 * 0.6 * 0.35 * k
        s.fine, s.big, s.base = fine, big, base
        c = base * (1 - 0.35 * (halo * (1 - s.rust))[..., None] * np.array([0.35, 0.8, 1.0], np.float32)); c = c * (1 - 0.62 * run[..., None]) + 0.62 * run[..., None] * (rusty * 0.7 + c * 0.35)
        s.paint_only = c; s.rusty = rusty; s.run = run; s.halo = halo
        # dirt running down and gathering low
        dirt = smear(ss(0.62, 0.9, fbm(h, w, 0.25 * ppm, r, 4, wrap=wrap)) * 0.8, 0.994 if ppm > 200 else 0.988, r) if not wrap else fbm(h, w, 0.8 * ppm, r, 5, wrap=True) * 0.6
        if edge: yy = np.mgrid[0:h, 0:w][0]; dirt = np.clip(dirt * 0.8 + 0.55 * np.exp(-(h - yy) / ppm / 0.30) * (0.5 + fine), 0, 1)
        s.dirt = np.clip(dirt * grime + (0.18 * grime * groove if groove is not None else 0), 0, 1); s.marks = np.zeros((h, w), np.float32); s.ink = np.zeros((h, w, 3), np.float32); s.groove = groove
        dents = fbm(h, w, 0.9 * ppm, r, 2, wrap=wrap); s.height = 0.010 * dents - 0.0005 * s.rust + 0.0005 * s.rust * fine + 0.00012 * fine
        s.scratch = np.zeros((h, w), np.float32)
    def scratches(s, n, y0=0.0, y1=1.0, length=0.6):
        im = Image.new('L', (s.w, s.h)); d = ImageDraw.Draw(im); r = s.rng
        for _ in range(n):
            x, y = r.random() * s.w, (y0 + r.random() * (y1 - y0)) * s.h; a = r.normal(0, 0.25) + (0 if r.random() < 0.75 else 1.4); L = r.exponential(length) * s.ppm; d.line([(x, y), (x + L * np.cos(a), y + L * np.sin(a))], fill=int(130 + 125 * r.random()), width=1 if r.random() < 0.75 else 2)
        s.scratch = np.maximum(s.scratch, np.asarray(im, np.float32) / 255 * ss(0.25, 0.6, s.fine)); return s
    def stencil(s, im, x, y, colour, wear=0.35):
        """im: L image; painted on, then worn away with the paint."""
        a = np.asarray(im, np.float32) / 255; x, y = int(x), int(y); h, w = a.shape; y0, x0 = max(0, y), max(0, x); y1, x1 = min(s.h, y + h), min(s.w, x + w)
        if y1 <= y0 or x1 <= x0: return s
        a = a[y0 - y:y1 - y, x0 - x:x1 - x]; hold = 1 - wear * ss(0.50, 0.78, s.fine[y0:y1, x0:x1] * 0.6 + s.big[y0:y1, x0:x1] * 0.4) - 0.8 * s.halo[y0:y1, x0:x1] * wear; a = a * np.clip(hold, 0, 1); m = s.marks[y0:y1, x0:x1]; s.ink[y0:y1, x0:x1] = s.ink[y0:y1, x0:x1] * (1 - a[..., None]) + rgb(colour) * a[..., None]; s.marks[y0:y1, x0:x1] = np.maximum(m, a); return s
    def done(s):
        k = s.marks[..., None]; c = s.paint_only * (1 - k) + np.where(k > 0, s.ink / np.maximum(k, 1e-3), 0) * k * (0.82 + 0.2 * s.fine[..., None]) * (1 - 0.4 * s.run[..., None])
        c = c * (1 - s.rust[..., None]) + s.rusty * s.rust[..., None]; sc = (s.scratch * (1 - s.rust))[..., None]; c = c * (1 - 0.75 * sc) + 0.75 * sc * np.array([0.50, 0.46, 0.43], np.float32); d = s.dirt[..., None]; c = c * (1 - 0.72 * d) + 0.72 * d * np.array([0.115, 0.10, 0.085], np.float32)
        ao = np.ones((s.h, s.w), np.float32)
        if s.groove is not None: ao = 1 - 0.42 * s.groove; c = c * (1 - 0.16 * s.groove[..., None])
        smooth = (0.50 + 0.10 * (s.fine - 0.5)) * (1 - s.rust) + (0.20 + 0.10 * s.fine) * s.rust; smooth = smooth * (1 - 0.45 * s.dirt); metal = 0.55 * s.scratch * (1 - s.rust)
        return np.clip(c, 0, 1), np.clip(np.stack([metal, ao, np.zeros_like(ao), smooth], -1), 0, 1), s.height

def text(t, px, font='SairaCondensed-Bold.ttf', spacing=0, axis=None):
    f = ImageFont.truetype(FONTS + font, int(px)); xs = []; x = 0
    for ch in t: xs.append(x); x += f.getlength(ch) + spacing
    im = Image.new('L', (int(x + px * 0.3), int(px * 1.35))); d = ImageDraw.Draw(im)
    for ch, xx in zip(t, xs): d.text((xx + px * 0.05, 0), ch, font=f, fill=255)
    b = im.getbbox(); return im.crop(b) if b else im
def save(path, bc, mas=None, height=None, ppm=300, wrap=False, q=92, nstrength=1.0):
    Image.fromarray((np.clip(bc, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path + '_BC.jpg', quality=q, subsampling=0)
    if mas is not None: Image.fromarray((mas * 255 + 0.5).astype(np.uint8), 'RGBA').save(path + '_MAS.png')
    if height is not None: Image.fromarray((normal(height, ppm, nstrength, wrap) * 255 + 0.5).astype(np.uint8)).save(path + '_N.png')
