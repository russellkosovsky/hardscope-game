"""Draws the app icon: a rifle scope's view with a mil-dot reticle. Output: Assets/Game/UI/Icon/AppIcon.png"""
import os, numpy as np
from PIL import Image, ImageDraw, ImageFilter
S = 2048; R = np.random.default_rng(7); y, x = np.mgrid[0:S, 0:S].astype(np.float32); cx = cy = S / 2
def smooth(e0, e1, v): t = np.clip((v - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
# rounded square body, macOS grid (824/1024)
h = S * 0.4025; r = S * 0.181; qx, qy = np.abs(x - cx) - (h - r), np.abs(y - cy) - (h - r); sd = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r; body = 1 - smooth(-1.5, 1.5, sd)
rgb = np.zeros((S, S, 3), np.float32); g = (y - (cy - h)) / (2 * h); rgb[:] = (np.array([0.135, 0.14, 0.145]) * (1 - g[..., None]) + np.array([0.045, 0.047, 0.05]) * g[..., None]); rgb += R.normal(0, 0.006, (S, S, 1)).astype(np.float32); rgb += (0.10 * np.exp(-((sd + 5) / 5) ** 2) * np.clip(1 - g * 1.5, 0, 1))[..., None]
d = np.hypot(x - cx, y - cy); ang = np.arctan2(y - cy, x - cx); ro = S * 0.335; ri = S * 0.285
# knurled metal ring lit from above
ring = smooth(ro + 2, ro - 2, d) * smooth(ri - 2, ri + 2, d); lit = 0.17 + 0.20 * np.clip(-np.sin(ang), 0, 1) ** 1.5 + 0.05 * np.cos(ang * 120) * smooth(ri + 40, ri + 60, d) + 0.35 * np.exp(-((d - ri - 14) / 8) ** 2) * np.clip(-np.sin(ang + 0.3), 0, 1); rgb = rgb * (1 - ring[..., None]) + (lit[..., None] * np.array([0.92, 0.95, 1.0])) * ring[..., None]
# the view: a hazy dusk ridge
v = smooth(ri + 1.5, ri - 1.5, d); t = np.clip((y - (cy - ri)) / (2 * ri), 0, 1)[..., None]; sky = np.array([0.20, 0.27, 0.33]) * (1 - t) + np.array([0.98, 0.62, 0.30]) * t ** 1.6
sun = np.exp(-(np.hypot(x - cx - ri * 0.33, y - cy - ri * 0.02) / (ri * 0.11)) ** 2)[..., None]; glow = np.exp(-(np.hypot(x - cx - ri * 0.33, y - cy - ri * 0.02) / (ri * 0.6)) ** 2)[..., None]; sky = sky + sun * np.array([1, 0.85, 0.6]) + glow * np.array([0.35, 0.18, 0.06])
xs = np.arange(S); view = sky
for k, (base, amp, col) in enumerate([(0.565, 0.035, (0.52, 0.37, 0.27)), (0.61, 0.045, (0.30, 0.24, 0.21)), (0.67, 0.05, (0.115, 0.105, 0.105))]):
    n = sum(np.sin(xs / S * f * 6.283 + p) / f for f, p in zip((1.3, 2.9, 5.7, 11, 23), R.uniform(0, 6.28, 5))); hy = (cy - ri) + 2 * ri * (base + amp * n); m = smooth(-2, 2, y - hy[None, :])[..., None]; view = view * (1 - m) + np.array(col) * m
view = view * (1 - 0.85 * smooth(ri * 0.62, ri, d))[..., None]; rgb = rgb * (1 - v[..., None]) + view * v[..., None]
im = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).convert('RGBA'); o = Image.new('RGBA', (S, S)); p = ImageDraw.Draw(o); ink = (8, 8, 9, 255); w = 5
for sx, sy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
    p.line([cx + sx * 34, cy + sy * 34, cx + sx * ri * 0.55, cy + sy * ri * 0.55], fill=ink, width=w); a = ri * 0.55; b = ri - 3; t = 13
    p.polygon([(cx + sx * a - sy * t * .4, cy + sy * a - sx * t * .4), (cx + sx * a + sy * t * .4, cy + sy * a + sx * t * .4), (cx + sx * (a + 40) + sy * t, cy + sy * (a + 40) + sx * t), (cx + sx * b + sy * t, cy + sy * b + sx * t), (cx + sx * b - sy * t, cy + sy * b - sx * t), (cx + sx * (a + 40) - sy * t, cy + sy * (a + 40) - sx * t)], fill=ink)
    for k in range(1, 5): c = ri * 0.115 * k; p.ellipse([cx + sx * c - 11, cy + sy * c - 11, cx + sx * c + 11, cy + sy * c + 11], fill=ink)
im = Image.alpha_composite(im, o); gl = Image.new('RGBA', (S, S)); q = ImageDraw.Draw(gl); q.ellipse([cx - 40, cy - 40, cx + 40, cy + 40], fill=(255, 120, 30, 120)); im = Image.alpha_composite(im, gl.filter(ImageFilter.GaussianBlur(18))); q = ImageDraw.Draw(im); q.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=(255, 150, 50, 255))
im.putalpha(Image.fromarray((body * 255).astype(np.uint8))); sh = Image.new('RGBA', (S, S)); sh.putalpha(Image.fromarray((body * 90).astype(np.uint8))); sh = sh.filter(ImageFilter.GaussianBlur(22)); out = Image.new('RGBA', (S, S)); out.paste(sh, (0, 20), sh); out = Image.alpha_composite(out, im)
out.resize((1024, 1024), Image.LANCZOS).save(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets/Game/UI/Icon/AppIcon.png')); print('icon written')
