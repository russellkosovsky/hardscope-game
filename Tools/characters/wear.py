"""Paints the wardrobe of the White House: new colours for bought clothes, and the cloth of the pieces that tailor.py adds. Runs between the source textures and undead.py, so blood, dirt and tears go over all of it.
spec['wear'] is a list of steps, each (name, arguments): the functions below. Boxes are in shares of a material's own picture, from the top left."""
import zlib, numpy as np
from textures import A, img, blur, lum, sat, ramp, noise, tone, matt
from PIL import Image

class Atlas:
    def __init__(self, name, spec, bc, nm, mas, al): self.name, self.spec, self.bc, self.nm, self.mas, self.al = name, spec, bc, nm, mas, al; self.seed = zlib.crc32(name.encode()) % 9999
    def cell(self, mat, box=(0, 0, 1, 1)): x, y, w, h = next(v for k, v in self.spec['atlas'].items() if k == mat or k.endswith('_' + mat)); a, b, c, d = box; return slice(int(y + b * h), int(y + d * h)), slice(int(x + a * w), int(x + c * w))

def bump(h, s): gy, gx = np.gradient(h); n = np.stack([-gx * s, gy * s, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True) * 0.5 + 0.5

def dye(t, mat, box, colour, contrast=0.8, keep=0.0, top=1.7, gloss=None, only=None, fill=True, cloth=True):
    """Another colour (sRGB 0..255) for what lies in the box. only: 'cloth' or 'skin' as the source has it, 'light' or 'dark' by its brightness. It counts as cloth from then on."""
    s = t.cell(mat, box); c = t.bc[s].copy(); k = np.ones(c.shape[:2], np.float32); on = lum(c) > 0.012 if fill else k > 0
    if only == 'cloth': k = np.clip(t.mas[s][..., 2] / 0.45, 0, 1)
    if only == 'skin': k = 1 - np.clip(t.mas[s][..., 2] / 0.45, 0, 1)
    if only == 'light': k = ramp(lum(c), 0.38, 0.55)
    if only == 'dark': k = 1 - ramp(lum(c), 0.30, 0.45)
    if only == 'pale': k = ramp(lum(c), 0.40, 0.55) * (1 - ramp(sat(c), 0.18, 0.30))
    if only == 'vivid': k = ramp(sat(c), 0.20, 0.32) * (lum(c) > 0.03)
    if only == 'yellow': k = ramp(c[..., 0] - c[..., 2], 0.18, 0.32)
    if (k > 0.5).sum() < 20: return
    med = np.median(lum(c)[(k > 0.5) & on]) if ((k > 0.5) & on).any() else 0.3; l = np.maximum(lum(c), 0.004); g = np.clip((l / med) ** contrast, 0, top)[..., None]; target = np.array(colour, np.float32) / 255; new = np.clip(g * target, 0, 1); new = new * (1 - keep) + c * keep; q = k[..., None]; t.bc[s] = c * (1 - q) + new * q
    m = t.mas[s]; m[..., 2] = m[..., 2] * (1 - k) + (0.45 if cloth else 0) * k; m[..., 0] *= 1 - k
    if gloss: m[..., 3] = m[..., 3] * (1 - k) + matt(m[..., 3], *gloss) * k
    t.mas[s] = m
def stripe(t, mat, box, colour, a=0.7):
    """A flat band of one colour: braid on a cuff, a sash."""
    s = t.cell(mat, box); h, w = t.bc[s].shape[:2]; g = 0.75 + 0.5 * noise(h, max(w, 8), 24, t.seed, 3)[:h, :w]; t.bc[s] = t.bc[s] * (1 - a) + np.array(colour, np.float32) / 255 * g[..., None] * a

def fabric(t, mat, box, colour, kind='wool', folds=0, colour2=None, hem=None):
    """Cloth for a new piece. kind: wool, satin, linen, silk, leather, rubber, straw, brass, steel, hair, sacking."""
    s = t.cell(mat, box); h, w = t.bc[s].shape[:2]; sd = t.seed + 31; c = np.array(colour, np.float32) / 255; y, x = np.mgrid[0:h, 0:w].astype(np.float32); big, fine = noise(h, w, 5, sd, 5), noise(h, w, 70, sd + 1, 3)
    f = np.zeros((h, w), np.float32)
    if folds: u = x / w * folds * 2 * np.pi; wob = (noise(h, w, 4, sd + 2, 2) - 0.5) * 4; amp = 0.35 + 0.65 * (y / h); f = (np.sin(u + wob) * 0.6 + np.sin(u * 2.3 + wob * 1.7 + 1) * 0.4) * amp
    thread = (np.sin(x * 2.1) * 0.5 + np.sin(y * 2.1) * 0.5) * 0.5; metal, gloss, cloth, tex = 0.0, 0.10, 0.45, 0.05
    if kind == 'satin' or kind == 'silk': gloss, tex = (0.46 if kind == 'satin' else 0.36), 0.015
    if kind == 'linen': gloss, tex = 0.12, 0.05
    if kind == 'leather': gloss, tex, thread = 0.42, 0.0, noise(h, w, 110, sd + 3, 2) - 0.5
    if kind == 'rubber': gloss, tex = 0.55, 0.0
    if kind == 'sacking': gloss, tex, thread = 0.05, 0.16, (np.sin(x * 1.1) + np.sin(y * 1.1)) * 0.5
    if kind == 'straw': gloss, tex, thread = 0.22, 0.30, np.sin(y * 0.55) * 0.6 + np.sin((x + 3 * np.sin(y * 0.55)) * 0.9) * 0.4
    if kind in ('brass', 'steel'): metal, gloss, tex, cloth = 0.92, 0.62, 0.0, 0.0
    l = 0.80 + 0.30 * (big - 0.5) + 0.22 * f + tex * thread + 0.12 * (fine - 0.5); col = c * l[..., None] * 1.15; a = np.ones((h, w), np.float32)
    if colour2 is not None: k = ramp(noise(h, w, 3, sd + 5, 5), 0.45, 0.62)[..., None]; col = col * (1 - k) + np.array(colour2, np.float32) / 255 * l[..., None] * k
    if hem: y0, hc = hem; k = ramp(y / h, y0 - 0.004, y0 + 0.004)[..., None]; col = col * (1 - k) + np.array(hc, np.float32) / 255 * l[..., None] * k
    height = f * 0.5 * (w / 512) * 3.0 + big * 2.0 * (w / 512) + thread * (0.35 if tex else 0.12)
    if kind == 'hair':
        n = 6; gloss, cloth = 0.22, 0.0; col = np.zeros((h, w, 3), np.float32); a = np.zeros((h, w), np.float32); r = np.random.default_rng(sd); cw = w / n; height = np.zeros((h, w), np.float32)
        for i in range(n):
            for q in range(46):
                x0 = (i + 0.5 + r.uniform(-0.40, 0.40)) * cw; end = r.uniform(0.55, 1.0) if q > 14 else r.uniform(0.9, 1.0); sway, ph = r.uniform(-0.08, 0.08) * cw, r.uniform(0, 6); wd = r.uniform(1.0, 2.6) * w / 512; shade = r.uniform(0.55, 1.5); yy = np.arange(int(h * end)); cx = x0 + sway * np.sin(yy / h * 5 + ph) + (((i + 0.5) * cw) - x0) * 0.25 * (yy / h); ww = wd * (1 - 0.6 * (yy / h / end) ** 3)
                for dx in range(-4, 5): px = np.clip((cx + dx).astype(int), int(i * cw), int((i + 1) * cw) - 1); m = np.clip(1.2 - np.abs(px + 0.5 - cx) / ww, 0, 1); on = m > a[yy, px] * 0.9; col[yy[on], px[on]] = c * shade * (0.8 + 0.4 * m[on])[:, None]; height[yy[on], px[on]] = m[on] * 1.2; a[yy, px] = np.maximum(a[yy, px], m)
        col[a <= 0] = c * 0.8; a = np.clip(a * 1.15, 0, 1); a *= ramp(y / h + 0.05 * (noise(h, w, 60, sd + 9, 2) - 0.5), 0.0, 0.05)
    t.bc[s] = np.clip(col, 0, 1); t.nm[s] = bump(blur(np.clip(height / 8 + 0.5, 0, 1), 0.8) * 8, 1.0 if kind != 'hair' else 0.7); t.al[s] = a
    m = np.zeros((h, w, 4), np.float32); m[..., 0] = metal * (0.75 + 0.25 * fine); m[..., 1] = np.clip(0.82 + 0.18 * f + 0.1 * (big - 0.5), 0.3, 1); m[..., 2] = cloth; m[..., 3] = np.clip(gloss * (0.85 + 0.35 * (fine - 0.5) + 0.2 * f), 0.03, 0.9); t.mas[s] = m

def smear(t, mat, box, src):
    """Covers print on cloth with a piece of the same cloth from another place (both boxes have the same size)."""
    a, b = t.cell(mat, box), t.cell(mat, src); h, w = t.bc[a].shape[:2]; y, x = np.mgrid[0:h, 0:w]; k = ramp(np.minimum(np.minimum(x, w - 1 - x) / w, np.minimum(y, h - 1 - y) / h), 0, 0.12)[..., None].astype(np.float32); q = (b[0].start, b[1].start); o = slice(q[0], q[0] + h), slice(q[1], q[1] + w)
    for m in (t.bc, t.nm, t.mas): m[a] = m[a] * (1 - k) + m[o] * k
def pane(t, mat, box=(0, 0, 1, 1), glow=0.8, tint=(60, 70, 30)):
    """A clouded window with light behind it, brighter below, streaks running down."""
    s = t.cell(mat, box); h, w = t.bc[s].shape[:2]; y, x = np.mgrid[0:h, 0:w] / np.float32([[[h]], [[w]]]); n, f = noise(h, w, 4, t.seed, 5), noise(h, w, 40, t.seed + 1, 3); run = noise(h, 64, 40, t.seed + 2, 2); run = A(img(run).resize((w, h))); r = np.sqrt(((x - .5) / .5) ** 2 + ((y - .55) / .5) ** 2); g = np.clip((1.05 - r) * 1.1, 0, 1) * (0.45 + 0.9 * n) * (0.7 + 0.5 * ramp(run, 0.35, 0.6)); eyes = sum(np.exp(-(((x - e) / 0.07) ** 2 + ((y - 0.42) / 0.05) ** 2)) for e in (0.33, 0.67)); g = np.clip(g * glow + eyes * 0.5, 0, 1); t.bc[s] = np.float32(tint) / 255 * (0.3 + 0.9 * n)[..., None]; m = np.zeros((h, w, 4), np.float32); m[..., 1] = 1; m[..., 2] = 0.6 + 0.286 * g; m[..., 3] = 0.75 - 0.3 * f; t.mas[s] = m; t.nm[s] = bump(f * 0.6 + n * 2, 1.0)
def after(name, spec, bodies, bc, nm, mas):
    """What burns through the skin, painted over death: spec['ember'] = dict(kind='lava' or 'seams', ...). The shader reads the mask from 0.6 to 0.886 as light."""
    from undead import rasterize, Noise3; from rig import I
    e = spec['ember']; H, W = bc.shape[:2]; h, w = H // 2, W // 2; d = np.load(f'{bodies}/{name}_paint.npz'); j = d['j']; P, cov = rasterize(d['uv'].copy(), np.concatenate([d['p'], d['n']], -1), w, h); N, P = P[..., 3:], P[..., :3]; n3 = Noise3(zlib.crc32(name.encode()) + 5); big = lambda a: np.asarray(Image.fromarray(a.astype(np.float32)).resize((W, H), Image.BICUBIC)); cloth = np.asarray(Image.fromarray(mas[..., 2]).resize((w, h), Image.BILINEAR)); cloth = np.clip(cloth / 0.45, 0, 1) * (cloth < 0.55); wide, fine = n3(P + 4, 5, 4), n3(P, 70, 3)
    if e['kind'] == 'lava':
        q = P + 0.022 * np.stack([n3(P + 11, 16, 2), n3(P + 23, 16, 2), n3(P + 37, 16, 2)], -1); a = np.abs(n3(q, 19, 1) - 0.5); b = np.abs(n3(q + 5, 41, 1) - 0.5); skin = 1 - cloth; burnt = np.maximum(skin, ramp(n3(P + 9, 6, 4), 0.55, 0.66)); line = np.maximum(ramp(a, 0.055, 0.008), ramp(b, 0.050, 0.006) * 0.55 * ramp(wide, 0.40, 0.55)); halo = ramp(a, 0.16, 0.0) * 0.35; g = np.clip(line + halo * ramp(wide, 0.42, 0.6), 0, 1) * burnt * cov * (0.45 + 0.8 * ramp(wide, 0.36, 0.62)); rock = (np.float32([0.050, 0.044, 0.042]) * (0.55 + 1.1 * fine + 0.5 * n3(P + 2, 26, 3))[..., None]); k = burnt * cov
        k, g = big(k)[..., None], np.clip(big(g), 0, 1); r = np.stack([big(rock[..., i]) for i in range(3)], -1); bc = bc * (1 - k * 0.94) + r * k * 0.94; bc = bc * (1 - g[..., None] * 0.6) + np.float32([0.35, 0.10, 0.02]) * g[..., None] * 0.6; hgt = big(np.clip(a * 5, 0, 1) * k[::2, ::2, 0] + fine * 0.3); gy, gx = np.gradient(blur(np.clip(hgt, 0, 1), 1)); nx = nm * 2 - 1; nx[..., 0] -= gx * 5 * k[..., 0]; nx[..., 1] += gy * 5 * k[..., 0]; nm = nx / np.linalg.norm(nx, axis=-1, keepdims=True) * 0.5 + 0.5; mas = mas.copy(); mas[..., 3] = mas[..., 3] * (1 - k[..., 0]) + 0.34 * k[..., 0]; mas[..., 0] *= 1 - k[..., 0]; mas[..., 2] = np.where(mas[..., 2] > 0.6, mas[..., 2], mas[..., 2] * (1 - k[..., 0]))
    else:
        hip = j[0, 1]; ax = np.abs(P[..., 0]); body = (P[..., 1] < j[I['Neck'], 1] + 0.02); wob = (n3(P, 9, 3) - 0.5) * 0.03; lines = [np.abs(P[..., 0] + wob * 0.6) + (N[..., 2] < 0) * 9, np.abs(P[..., 1] - hip * 1.13 + wob), np.abs(P[..., 1] - hip * 1.42 + wob - 0.05 * np.cos(P[..., 0] * 9)), np.abs(np.linalg.norm(P - j[I['L_UpperArm']], axis=-1) - 0.10 + wob), np.abs(np.linalg.norm(P - j[I['R_UpperArm']], axis=-1) - 0.10 + wob), (np.abs(np.arctan2(P[..., 0], P[..., 2]) - 1.45) * 0.2 + (ax > 0.36)), (np.abs(np.arctan2(P[..., 0], P[..., 2]) + 1.45) * 0.2 + (ax > 0.36))]; dist = np.min(lines, 0); open_ = ramp(n3(P + 6, 13, 3), 0.40, 0.58); g = np.clip(np.exp(-(dist / 0.0065) ** 2) * open_, 0, 1) * body * cov; stain = np.exp(-(dist / 0.035) ** 2) * open_ * body * cov
        g, st = big(g), big(stain)[..., None]; bc = bc * (1 - st * 0.65) + np.float32([0.16, 0.17, 0.03]) * st * 0.65; mas = mas.copy(); mas[..., 3] = np.maximum(mas[..., 3], st[..., 0] * 0.62)
    lit = 0.6 + 0.286 * np.clip(g, 0, 1); mas[..., 2] = np.where(g > 0.05, np.maximum(lit, mas[..., 2] * (mas[..., 2] > 0.6)), mas[..., 2]); return np.clip(bc, 0, 1).astype(np.float32), nm.astype(np.float32), mas.astype(np.float32)

def paint(name, spec, bc, nm, mas, al):
    t = Atlas(name, spec, bc, nm, mas, al)
    for step, *args in spec['wear']: kw = args.pop() if args and isinstance(args[-1], dict) else {}; globals()[step](t, *args, **kw)
    return t.bc, t.nm, t.mas, t.al
