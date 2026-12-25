"""The grade of the game (URP's LutBuilderHdr.shader with AgX, 32 steps) worked out on the light GradeSheet saved, so that LookBuilder numbers can be tried in seconds.
  python -I Tools/look/grade.py check  <dir>                      our maths against the pictures of the engine: difference per view with the numbers that are in LookBuilder.cs
  python -I Tools/look/grade.py sheet  <dir> <out.jpg> <views> <look> [<look> ...] [--wide 640]     one row per view, one column per look; a look is a name in looks.py, "now" or a haze candidate look+name
  python -I Tools/look/grade.py cards  <dir> <look> ...            what the colour cards and the darkest and brightest 1 % come out at
Needs numpy and Pillow. Numbers are read from LookBuilder.cs ("now") and from a python file of other looks (--looks file)."""
import os, re, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

W, H, N = 1296, 838, 32
A, B, C, D = 5.555556, 0.047996, 0.244161, 0.386036
LUMA = np.array([0.2126729, 0.7151522, 0.0721750])
to_log = lambda x: C * np.log10(np.maximum(A * x + B, 1e-9)) + D
to_lin = lambda x: (10 ** ((x - D) / C) - B) / A
LMS = np.array([[3.90405e-1, 5.49941e-1, 8.92632e-3], [7.08416e-2, 9.63172e-1, 1.35775e-3], [2.31082e-2, 1.28021e-1, 9.36245e-1]])
RGB = np.array([[2.85847e+0, -1.62879e+0, -2.48910e-2], [-2.10182e-1, 1.15820e+0, 3.24281e-4], [-4.18120e-2, -1.18169e-1, 1.06867e+0]])
INSET = np.array([[0.544814746488245, 0.373787398372697, 0.0813978551390581], [0.140416948464053, 0.754137554567394, 0.105445496968552], [0.0888104196149096, 0.178871756420858, 0.732317823964232]])
OUTSET = np.array([[1.96488741169489, -0.855988495690215, -0.108898916004672], [-0.299313364904742, 1.32639796461980, -0.0270845997150571], [-0.164352742528393, -0.238183969428088, 1.40253671195648]])
NOW = dict(exposure=0, contrast=0, saturation=0, temperature=0, tint=0, filter=(1, 1, 1), shadows=(1, 1, 1, 0), midtones=(1, 1, 1, 0), highlights=(1, 1, 1, 0), limits=(0, 0.3, 0.55, 1), split_shadows=(.5, .5, .5), split_highlights=(.5, .5, .5), balance=0, agx=1.45, grey=0.18, tone=True, hue_sat=None, lum_sat=None, sat_sat=None)

def linear(c): c = np.asarray(c, float); return np.where(c <= 0.04045, c / 12.92, ((np.maximum(c, 0) + 0.055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def soft(base, blend): return np.where(blend <= 0.5, 2 * base * blend + base * base * (1 - 2 * blend), np.sqrt(base) * (2 * blend - 1) + 2 * base * (1 - blend))
def balance(temperature, tint):
    t1, t2 = temperature / 65, tint / 65; x = 0.31271 - t1 * (0.1 if t1 < 0 else 0.05); y = 2.87 * x - 3 * x * x - 0.27509507 + t2 * 0.05; X, Z = x / y, (1 - x - y) / y
    return np.array([0.949237, 1.03542, 1.08728]) / np.array([0.7328 * X + 0.4296 - 0.1624 * Z, -0.7036 * X + 1.6975 + 0.0061 * Z, 0.0030 * X + 0.0136 + 0.9834 * Z])
def wheel(v): w = v[3] * (1 if v[3] < 0 else 4); return np.maximum(linear(v[:3]) + w, 0)
def curve(points, x, loop=False):
    """Keys with flat tangents, as LookBuilder writes them; 0.5 = leave alone. 128 steps, like the texture."""
    keys = sorted(points); t = np.arange(128) / 128
    if loop: keys = [(keys[-1][0] - 1, keys[-1][1])] + keys + [(keys[0][0] + 1, keys[0][1])]
    xs, ys = np.array([k[0] for k in keys]), np.array([k[1] for k in keys]); i = np.clip(np.searchsorted(xs, t, 'right') - 1, 0, len(xs) - 2); s = np.clip((t - xs[i]) / (xs[i + 1] - xs[i]), 0, 1)
    return np.interp(x * 128 - 0.5, np.arange(128), np.clip(ys[i] + (ys[i + 1] - ys[i]) * s * s * (3 - 2 * s), 0, 1))

def nodes(k):
    """The table the engine builds: 32 x 32 x 32 colours."""
    g = to_lin(np.arange(N) / (N - 1)); c = np.stack(np.meshgrid(g, g, g, indexing='ij'), -1).reshape(-1, 3)
    c = (c @ LMS.T * balance(k['temperature'], k['tint'])) @ RGB.T
    c = to_lin((to_log(c) - 0.4135884) * (1 + k['contrast'] / 100) + 0.4135884) * linear(k['filter']); c = np.maximum(c, 0)
    v = c ** (1 / 2.2); l = np.clip(np.clip(v, 0, 1) @ LUMA + k['balance'] / 100, 0, 1)[:, None]
    v = soft(v, 0.5 + (np.array(k['split_shadows']) - 0.5) * (1 - l)); v = soft(v, 0.5 + (np.array(k['split_highlights']) - 0.5) * l); c = np.maximum(v, 0) ** 2.2
    l = (c @ LUMA)[:, None]; a, b, d, e = k['limits']; lo = 1 - smooth(a, b, l); hi = smooth(d, e, l); c = c * wheel(k['shadows']) * lo + c * wheel(k['midtones']) * (1 - lo - hi) + c * wheel(k['highlights']) * hi
    m = c.max(1); n = c.min(1); d = m - n + 1e-12; r, gr, b_ = c.T; hue = np.where(m == r, ((gr - b_) / d) % 6, np.where(m == gr, (b_ - r) / d + 2, (r - gr) / d + 4)) / 6; sat = np.where(m > 1e-9, d / np.maximum(m, 1e-9), 0); l = c @ LUMA; mul = np.ones(len(c))
    if k['hue_sat']: mul = mul * 2 * curve(k['hue_sat'], hue, True)
    if k['sat_sat']: mul = mul * 2 * curve(k['sat_sat'], sat)
    if k['lum_sat']: mul = mul * 2 * curve(k['lum_sat'], l)
    c = l[:, None] + (1 + k['saturation'] / 100) * mul[:, None] * (c - l[:, None])
    f = np.minimum(c / (1 + c.max(1))[:, None], 127 / 128); c = f / (1 - f.max(1))[:, None]
    if k['tone']:
        p, q = k['agx'], k['grey']; w = 0.18 ** p; toe = w * (1 - q) / q; slope = p * 0.18 ** (p - 1) * toe / (w + toe) ** 2; x = np.minimum(np.maximum(c, 0) @ INSET.T, 16.29); room = 1 - q; far = (16.29 - 0.18) ** 2 / room * slope
        s = x - 0.18; up = slope * s * (1 + s / far) / (1 + slope * s / room) + q; t = x ** p; c = np.maximum(np.minimum(np.where(x >= 0.18, up, t / (t + toe)), 1) @ OUTSET.T, 0)
    return c.reshape(N, N, N, 3)

def table(lut, c):
    """The lookup of the engine, straight lines between the 32 steps."""
    shape = c.shape; p = np.clip(to_log(c.reshape(-1, 3)), 0, 1).astype(np.float32) * (N - 1); i = np.minimum(p.astype(np.int32), N - 2); f = p - i; lut = lut.reshape(-1, 3).astype(np.float32); at = i[:, 0] * N * N + i[:, 1] * N + i[:, 2]; r, g, b = f[:, :1], f[:, 1:2], f[:, 2:]
    side = lambda o: (lut[at + o] * (1 - b) + lut[at + o + 1] * b) * (1 - g) + (lut[at + o + N] * (1 - b) + lut[at + o + N + 1] * b) * g
    return (side(0) * (1 - r) + side(N * N) * r).reshape(shape)
PLAIN = nodes(NOW | dict(tone=False))
_light = {}
def light(path):
    """The light before the grade, at half size unless FULL: takes back what the plain table did to it."""
    key = path + str(FULL)
    if key not in _light:
        o = np.maximum(np.fromfile(path, np.float16).reshape(H, W, 4)[::-1, :, :3].astype(np.float32), 0); o = o if FULL else half(o); c = o
        for _ in range(2): c = c * (o + 1e-5) / (table(PLAIN, c) + 1e-5)
        _light[key] = c
    return _light[key]
FULL = False
def half(x): return x.reshape(H // 2, 2, W // 2, 2, 3).mean((1, 3))
def grade(c, k): return srgb(table(nodes(k), c * 2 ** k['exposure']))

def looks():
    """Reads the numbers out of LookBuilder.cs, so there is only one place for them."""
    src = open('Assets/Game/Rendering/Editor/LookBuilder.cs').read(); out = {}; base = dict(NOW)
    v = r'(-?[\d.]+)f?'; num = lambda s: [float(x.rstrip('f')) for x in re.findall(r'-?[\d.]+f?', s)]
    def read(text, k):
        for name, field in dict(exposure='Color.postExposure', contrast='Color.contrast', saturation='Color.saturation', temperature='White.temperature', tint='White.tint', balance='Split.balance', agx='Tone.agxContrast', grey='Tone.agxMidGrey').items():
            m = re.search(re.escape(field) + r'\.value = ' + v, text)
            if m: k[name] = float(m.group(1))
        for name, field in dict(shadows='Smh.shadows', midtones='Smh.midtones', highlights='Smh.highlights', split_shadows='Split.shadows', split_highlights='Split.highlights', filter='Color.colorFilter').items():
            m = re.search(re.escape(field) + r'\.value = new (?:Vector4|Color)\(([^)]*)\)', text)
            if m: k[name] = tuple(num(m.group(1)))
        for name, field in dict(hue_sat='HueSat', lum_sat='LumSat', sat_sat='SatSat').items():
            m = re.search(field + r'\(f, ((?:\([^)]*\)(?:, )?)+)\)', text)
            if m: n = num(m.group(1)); k[name] = list(zip(n[::2], n[1::2]))
        m = re.search(r'Smh\.highlightsStart\.value = ' + v + r'; f\.Smh\.highlightsEnd\.value = ' + v, text)
        if m: k['limits'] = (0, 0.3, float(m.group(1)), float(m.group(2)))
        return k
    read(src[src.index('static void Make('):], base)
    for m in re.finditer(r'Make\("Look_(\w+)", f =>\s*\{(.*?)\n\s*\}\)', src, re.S): out[m.group(1)] = read(m.group(2), dict(base))
    return out
MAPS = dict(d='Drydock', o='Outpost', h='Highline', z='Blackridge')
def look(name, view, more):
    """name: 'now' or a look from the file, +haze: photographed with that -hsTry candidate"""
    name, _, haze = name.partition('+'); k = dict(looks()[MAPS[view[0]]]) if name == 'now' else NOW | (more[view[0] + '_' + name] if view[0] + '_' + name in more else more[name]); return k, (f'{view}-{haze}' if haze else view)
def measure(img):
    l = img @ LUMA * 255; return np.percentile(l, 1), np.percentile(l, 99), np.median(l), float((img.max(-1) - img.min(-1)).mean() * 255)
def marks(d): out = {}; [out.setdefault(v, []).append((n, float(x), float(y))) for v, n, x, y in (l.split() for l in open(f'{d}/marks.txt'))]; return out
def cards(img, marks): h, w = img.shape[:2]; return {n: (img[max(0, int((1 - y) * h) - 5):int((1 - y) * h) + 6, max(0, int(x * w) - 5):int(x * w) + 6].reshape(-1, 3).mean(0) * 255).round().astype(int) for n, x, y in marks}

if __name__ == '__main__':
    a = sys.argv[1:]; opt = lambda k, d=None: (a.pop(i + 1), a.pop(i))[0] if k in a and (i := a.index(k)) >= 0 else d
    wide = int(opt('--wide', 640)); FULL = wide > W // 2; extra = opt('--looks'); more = {}
    if extra: exec(open(extra).read(), dict(), more)
    more = {n: v for n, v in more.items() if isinstance(v, dict)}; what, d = a[0], a[1]
    if what == 'check':
        for f in sorted(os.listdir(d)):
            if not f.endswith('.half') or '-' in f: continue
            v = f[:-5]; k, _ = look('now', v, more); ours = grade(light(f'{d}/{f}'), k) * 255; real = half(np.asarray(Image.open(f'{d}/{v}.png').convert('RGB'), np.float32)); e = np.abs(ours - real); lo, hi, mid, sat = measure(real / 255)
            print(flush=True, end=f'{v:16} difference {e.mean():5.2f}  worst 1 % {np.percentile(e, 99):5.1f} | darkest {lo:4.0f} brightest {hi:4.0f} middle {mid:4.0f} colour {sat:4.0f}\n')
    elif what == 'cards':
        m = marks(d)
        for name in a[2:]:
            for v in m:
                if name.partition('+')[0] != 'now' and not any(x in more for x in (v[0] + '_' + name.partition('+')[0], name.partition('+')[0])): continue
                k, f = look(name, v, more)
                if not os.path.exists(f'{d}/{f}.half'): continue
                img = grade(light(f'{d}/{f}.half'), k); lo, hi, mid, sat = measure(img); print(f'{name:12} {v:12} {lo:3.0f}-{hi:3.0f} ' + '  '.join(f'{n} {c[0]},{c[1]},{c[2]}' for n, c in cards(img, m[v]).items()))
    elif what == 'sheet':
        out, views, names = a[2], a[3].split(','), a[4:]; h = wide * H // W; font = ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', max(13, wide // 45)); page = Image.new('RGB', (len(names) * wide, len(views) * h))
        for y, v in enumerate(views):
            for x, name in enumerate(names):
                k, f = look(name, v, more)
                if not os.path.exists(f'{d}/{f}.half'): continue
                img = grade(light(f'{d}/{f}.half'), k); lo, hi, mid, _ = measure(img); im = Image.fromarray((img * 255 + 0.5).astype(np.uint8)).resize((wide, h), Image.LANCZOS); ImageDraw.Draw(im).text((8, 5), f'{v}  {name}   {lo:.0f} / {mid:.0f} / {hi:.0f}', font=font, fill=(255, 255, 255), stroke_width=2, stroke_fill=(0, 0, 0)); page.paste(im, (x * wide, y * h))
            _light.clear()
        page.save(out, quality=90); print(out, page.size)
