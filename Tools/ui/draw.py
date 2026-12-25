"""Small vector-to-mask drawing kit for the interface icons. Coordinates are 0..100, y down. Everything is drawn 8x oversampled."""
import math, re
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

class Ink:
    def __init__(s, size=128, ss=8, aspect=1.0):
        s.size, s.ss, s.aspect = size, ss, aspect; s.k = size * ss / 100
        s.w, s.h = int(size * ss * aspect), size * ss
        s.m = Image.new('L', (s.w, s.h), 0); s.xf = [(1, 0, 0, 0, 1, 0)]; s.v = 255
    # --- state
    class _Cut:
        def __init__(c, s): c.s = s
        def __enter__(c): c.old = c.s.v; c.s.v = 0; return c.s
        def __exit__(c, *a): c.s.v = c.old
    def cut(s): return Ink._Cut(s)
    class _Xf:
        def __init__(c, s, m): c.s, c.m = s, m
        def __enter__(c):
            a, b, tx, d, e, ty = c.s.xf[-1]; A, B, X, D, E, Y = c.m
            c.s.xf.append((a * A + b * D, a * B + b * E, a * X + b * Y + tx, d * A + e * D, d * B + e * E, d * X + e * Y + ty)); return c.s
        def __exit__(c, *a): c.s.xf.pop()
    def rot(s, deg, cx=50, cy=50):
        c, n = math.cos(math.radians(deg)), math.sin(math.radians(deg)); return Ink._Xf(s, (c, -n, cx - c * cx + n * cy, n, c, cy - n * cx - c * cy))
    def move(s, dx, dy): return Ink._Xf(s, (1, 0, dx, 0, 1, dy))
    def scale(s, f, cx=50, cy=50, fy=None): fy = f if fy is None else fy; return Ink._Xf(s, (f, 0, cx - f * cx, 0, fy, cy - fy * cy))
    def mirror(s, cx=50): return Ink._Xf(s, (-1, 0, 2 * cx, 0, 1, 0))
    def P(s, x, y): a, b, tx, d, e, ty = s.xf[-1]; return ((a * x + b * y + tx) * s.k, (d * x + e * y + ty) * s.k)
    def _stamp(s, polys):
        t = Image.new('L', (s.w, s.h), 0)
        for p in polys:
            if len(p) < 3: continue
            q = Image.new('L', (s.w, s.h), 0); ImageDraw.Draw(q).polygon([tuple(v) for v in p], fill=255)
            t = ImageChops.difference(t, q) if len(polys) > 1 else q
        s.m.paste(s.v, (0, 0), t)
    # --- shapes
    def poly(s, pts): s._stamp([[s.P(*p) for p in pts]])
    def rect(s, x0, y0, x1, y1, r=0):
        if r <= 0: return s.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])
        r = min(r, (x1 - x0) / 2, (y1 - y0) / 2); pts = []
        for cx, cy, a in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
            pts += [(cx + r * math.cos(math.radians(a + t)), cy + r * math.sin(math.radians(a + t))) for t in range(0, 91, 6)]
        s.poly(pts)
    def ellipse(s, cx, cy, rx, ry=None): ry = rx if ry is None else ry; s.poly([(cx + rx * math.cos(t / 48 * math.pi), cy + ry * math.sin(t / 48 * math.pi)) for t in range(96)])
    def ring(s, cx, cy, r, w): s.arc(cx, cy, r, 0, 360, w)
    def arc(s, cx, cy, r, a0, a1, w, cap=False):
        n = max(3, int(abs(a1 - a0) / 3)); o, i = r + w / 2, r - w / 2; A = [math.radians(a0 + (a1 - a0) * t / n) for t in range(n + 1)]
        s.poly([(cx + o * math.cos(a), cy + o * math.sin(a)) for a in A] + [(cx + i * math.cos(a), cy + i * math.sin(a)) for a in reversed(A)])
        if cap:
            for a in (A[0], A[-1]): s.ellipse(cx + r * math.cos(a), cy + r * math.sin(a), w / 2)
    def line(s, pts, w, cap='round'):
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            l = math.hypot(x1 - x0, y1 - y0) or 1; nx, ny = -(y1 - y0) / l * w / 2, (x1 - x0) / l * w / 2
            s.poly([(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)])
        for i, p in enumerate(pts):
            if cap == 'round' or 0 < i < len(pts) - 1: s.ellipse(*p, w / 2)
    def taper(s, pts, widths):
        """A limb: a polyline whose width changes from point to point, with round joints."""
        for (x0, y0), (x1, y1), a, b in zip(pts, pts[1:], widths, widths[1:]):
            l = math.hypot(x1 - x0, y1 - y0) or 1; nx, ny = -(y1 - y0) / l / 2, (x1 - x0) / l / 2
            s.poly([(x0 + nx * a, y0 + ny * a), (x1 + nx * b, y1 + ny * b), (x1 - nx * b, y1 - ny * b), (x0 - nx * a, y0 - ny * a)])
        for p, w in zip(pts, widths): s.ellipse(*p, w / 2)
    def path(s, d): s._stamp([[s.P(*p) for p in sub] for sub in flatten(d)])
    def text(s, t, cx, cy, size, font):
        f = ImageFont.truetype(font, int(size * s.k)); l, tp, r, b = f.getbbox(t); x, y = s.P(cx, cy)
        q = Image.new('L', (s.w, s.h), 0); ImageDraw.Draw(q).text((x - (l + r) / 2, y - (tp + b) / 2), t, font=f, fill=255); s.m.paste(s.v, (0, 0), q)
    # --- whole-mask operations
    def round(s, r):
        """Rounds every corner by about r units, like a worn stamp."""
        a = np.asarray(s.m.filter(ImageFilter.GaussianBlur(r * s.k)), np.float32); s.m = Image.fromarray(np.uint8(np.clip((a - 127.5) * 6 + 127.5, 0, 255))); return s
    def outline(s, gap):
        """Mask grown by gap units: subtract it from what is behind to keep overlapping shapes readable."""
        a = np.asarray(s.m.filter(ImageFilter.GaussianBlur(gap * s.k / 2)), np.float32); return Image.fromarray(np.uint8(np.clip((a - 12) * 20, 0, 255)))
    def over(s, top, gap=4): s.m = ImageChops.lighter(ImageChops.subtract(s.m, top.outline(gap)), top.m); return s
    def image(s): return s.m.resize((int(s.size * s.aspect), s.size), Image.LANCZOS)
    def array(s): return np.asarray(s.m, np.float32) / 255
    def rgba(s): a = s.image(); im = Image.new('RGBA', a.size, (255, 255, 255, 0)); im.putalpha(a); return im

def flatten(d, n=20):
    """SVG path data (M L H V C Q Z, absolute or relative) to polylines."""
    tok = re.findall(r'[MLHVCQZmlhvcqz]|-?\d*\.?\d+', d); i = 0; subs = []; cur = []; x = y = 0; cmd = None
    def num():
        nonlocal i; i += 1; return float(tok[i - 1])
    while i < len(tok):
        if tok[i].isalpha(): cmd = tok[i]; i += 1
        rel = cmd.islower(); ox, oy = (x, y) if rel else (0, 0); c = cmd.upper()
        if c == 'Z':
            if cur: subs.append(cur); x, y = cur[0]; cur = []
            continue
        if c == 'M':
            if cur: subs.append(cur)
            x, y = ox + num(), oy + num(); cur = [(x, y)]; cmd = 'l' if rel else 'L'
        elif c == 'L': x, y = ox + num(), oy + num(); cur.append((x, y))
        elif c == 'H': x = ox + num(); cur.append((x, y))
        elif c == 'V': y = oy + num(); cur.append((x, y))
        elif c == 'C':
            a, b, e, f, g, h = (num() for _ in range(6)); p = [(x, y), (ox + a, oy + b), (ox + e, oy + f), (ox + g, oy + h)]
            for k in range(1, n + 1): t = k / n; u = 1 - t; cur.append(tuple(u ** 3 * p[0][j] + 3 * u * u * t * p[1][j] + 3 * u * t * t * p[2][j] + t ** 3 * p[3][j] for j in (0, 1)))
            x, y = p[3]
        elif c == 'Q':
            a, b, e, f = (num() for _ in range(4)); p = [(x, y), (ox + a, oy + b), (ox + e, oy + f)]
            for k in range(1, n + 1): t = k / n; u = 1 - t; cur.append(tuple(u * u * p[0][j] + 2 * u * t * p[1][j] + t * t * p[2][j] for j in (0, 1)))
            x, y = p[2]
    if cur: subs.append(cur)
    return subs

def sheet(images, path, cell=150, cols=10, bg=(40, 45, 46), labels=None):
    """Contact sheet for looking at the results: big, and again at HUD size."""
    lab = ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', 11); rows = -(-len(images) // cols); W = Image.new('RGB', (cols * cell, rows * (cell + 34)), bg); d = ImageDraw.Draw(W)
    for i, im in enumerate(images):
        x, y = i % cols * cell, i // cols * (cell + 34); im = im.convert('RGBA'); b = im.copy(); b.thumbnail((cell - 26, cell - 26), Image.LANCZOS); W.paste(b, (x + 10, y + 8), b)
        sm = im.copy(); sm.thumbnail((26, 26), Image.LANCZOS); W.paste(sm, (x + cell - 34, y + cell - 4), sm)
        if labels: d.text((x + 8, y + cell + 4), labels[i], font=lab, fill=(180, 180, 170))
    W.save(path)
