"""Pictures for the grounds, all drawn here: bed sheets with letters for the balcony, people who stand at the fence.
  python outside.py <hand font .ttf, SIL OFL>       writes Textures/T_BedSheets_BC.png (1024 x 1024, two sheets one above the other) and T_FencePeople_BC.png (four figures, alpha)"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage as nd
TEX = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/WhiteHouse/Textures'); rng = np.random.default_rng(37)
def cloud(w, h, cell, seed): r = np.random.default_rng(seed); g = r.normal(size=(h // cell + 3, w // cell + 3)); a = nd.zoom(g, cell, order=3)[:h, :w]; return a / (abs(a).max() + 1e-6)
def sheet(draw, seed, w=1024, h=512):
    base = np.ones((h, w, 3)) * np.array([.70, .68, .63]); base *= (1 + .10 * cloud(w, h, 90, seed) + .05 * cloud(w, h, 14, seed + 1))[..., None]; im = Image.new('L', (w * 2, h * 2), 0); draw(ImageDraw.Draw(im), w * 2, h * 2)
    a = np.asarray(im.resize((w, h), Image.LANCZOS), float) / 255; run = a.copy()  # paint that ran down
    for y in range(1, h): run[y] = np.maximum(run[y], run[y - 1] * np.where(cloud(w, 4, 5, seed + 3)[0] > .28, .986, .80))
    dry = np.clip(1.15 + .9 * cloud(w, h, 9, seed + 2), .25, 1); a = np.maximum(a * dry, run * .55); red = np.array([.16, .025, .02]); base = base * (1 - a[..., None]) + red * a[..., None]
    y = np.arange(h)[:, None] / h; dirt = np.clip((y - .72) * 2 + .5 * cloud(w, h, 60, seed + 4), 0, .6); base = base * (1 - dirt[..., None] * .6); return np.clip(base, 0, 1)
def paint(d, words, box, W, H, size=520):
    """Letters pressed into a box (left, top, right, bottom, 0 to 1)."""
    f = ImageFont.truetype(sys.argv[1], size); b = d.textbbox((0, 0), words, font=f); t = Image.new('L', (b[2] - b[0] + 60, b[3] - b[1] + 60), 0); ImageDraw.Draw(t).text((30 - b[0], 30 - b[1]), words, font=f, fill=255, stroke_width=9, stroke_fill=255); t = t.resize((int((box[2] - box[0]) * W), int((box[3] - box[1]) * H))); d.bitmap((int(box[0] * W), int(box[1] * H)), t, fill=255)
def number(d, W, H):
    paint(d, '37', (.10, .06, .62, .44), W, H); d.line([(W * .04, H * .36), (W * .70, H * .14)], fill=255, width=20); d.line([(W * .08, H * .15), (W * .66, H * .38)], fill=255, width=20); R = .105 * W; cx, cy = .81 * W, .345 * H
    for i in range(200):
        t = i / 199; x, y = (cx + 1.25 * R - 2.25 * R * math.sin(t / .4 * 1.5708), cy - .22 * H + .22 * H * (1 - math.cos(t / .4 * 1.5708))) if t < .4 else (cx - R * math.cos((t - .4) / .6 * 6.6), cy + R * math.sin((t - .4) / .6 * 6.6)); d.ellipse((x - 27, y - 27, x + 27, y + 27), fill=255)
    paint(d, 'ALIVE', (.05, .54, .95, .84), W, H)
left = sheet(number, 5, 512, 1024); come = sheet(lambda d, W, H: paint(d, 'COME', (.07, .24, .93, .78), W, H), 8, 512, 512); back = sheet(lambda d, W, H: paint(d, 'BACK', (.07, .22, .93, .76), W, H), 11, 512, 512)
Image.fromarray((np.concatenate([left, np.concatenate([come, back])], axis=1) * 255).astype(np.uint8)).save(TEX + '/T_BedSheets_BC.png')
# ---- figures: arms hang, heads lean, hands on the bars
W, H = 256, 512; out = Image.new('L', (4 * W * 2, H * 2), 0); d = ImageDraw.Draw(out)
def limb(p, r):
    for (a, b), (r0, r1) in zip(zip(p, p[1:]), zip(r, r[1:])):
        for i in range(41): t = i / 40; x, y, q = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, r0 + (r1 - r0) * t; d.ellipse((x - q, y - q, x + q, y + q), fill=255)
for i, (lean, head, up, coat, tall) in enumerate(((8, -16, 0, 1, 1.0), (-6, 24, 1, 0, .94), (3, 6, 2, 1, .90), (-12, -26, 0, 0, .97))):
    c = (i + .5) * W * 2; g = H * 2 - 2; u = tall * 9.0; P = lambda x, y: (c + (x + lean * y / 100) * u * .62, g - y * u * 1.09)
    limb([P(-7, 0), P(-6, 24), P(-5, 47)], [24, 28, 38]); limb([P(9, 0), P(6, 24), P(5, 47)], [24, 28, 38]); limb([P(0, 46), P(0, 60), P(1, 76)], [58, 54, 62]); limb([P(-13, 74.5), P(0, 79), P(13, 75)], [27, 33, 27]); limb([P(1, 80), P(2 + head * .08, 84)], [30, 24])
    x, y = P(2 + head * .14, 88.5); d.ellipse((x - 35, y - 44, x + 35, y + 44), fill=255)
    for s in (-1, 1):
        if up == 1 or (up == 2 and s > 0): limb([P(s * 15, 76), P(s * 22, 64), P(s * 15, 82 + 3 * s)], [24, 18, 13])
        else: limb([P(s * 15, 76), P(s * 19, 58), P(s * 17, 40)], [24, 19, 14])
    if coat: limb([P(0, 58), P(-1, 34)], [62, 76])
a = np.asarray(out.resize((4 * W, H), Image.LANCZOS), float) / 255; n = cloud(4 * W, H, 8, 3) + .6 * cloud(4 * W, H, 3, 4); a = nd.gaussian_filter(a, 1.4); a = np.clip((a + n * .16 * (a < .98) - .42) * 5, 0, 1); rim = np.clip(a - nd.shift(nd.gaussian_filter(a, 2), (4, 3), order=1), 0, 1); v = .10 + .05 * n + rim * .5
Image.fromarray((np.stack([np.clip(v * k, 0, 1) for k in (.95, 1, 1.12)] + [a], -1) * 255).astype(np.uint8), 'RGBA').save(TEX + '/T_FencePeople_BC.png')
# ---- a branch of the Christmas tree: stem from below to above, twigs, needles, snow on it (left half; right half with less snow)
N = 512; a = Image.new('RGBA', (N * 4, N * 2), (20, 34, 18, 0)); d = ImageDraw.Draw(a); r = np.random.default_rng(12)
def twig(x, y, ang, ln, cx, snow, lv):
    n = int(ln / 5); px, py = x, y
    for i in range(n):
        t = i / n; ang += r.normal(0, .03); qx, qy = px + math.sin(ang) * 5, py - math.cos(ang) * 5; d.line((px, py, qx, qy), fill=(52, 38, 24, 255), width=max(2, int((9 if lv == 0 else 5) * (1 - t))))
        for s in (-1, 1):
            for _ in range(2): b = ang + s * r.uniform(.5, 1.15); l = r.uniform(26, 44) * (1 - .4 * t); g = r.uniform(.55, 1.15); d.line((qx, qy, qx + math.sin(b) * l, qy - math.cos(b) * l), fill=(int(30 * g), int(58 * g), int(30 * g), 255), width=4)
        if r.random() < snow * (.75 if lv else .95): w = r.uniform(6, 17); d.ellipse((qx - w, qy - w * .7, qx + w, qy + w * .7), fill=(214, 220, 228, 255))
        if lv == 0 and i > 4 and i % 9 == 0:
            for s in (-1, 1): twig(qx, qy, ang + s * r.uniform(.75, 1.0), (1 - t) * 330 * r.uniform(.8, 1.1) + 50, cx, snow, 1)
        px, py = qx, qy
for j, sn in enumerate((.62, .22)): twig((j + .5) * N * 2, N * 2 - 4, 0, N * 2 * .90, 0, sn, 0)
m = np.asarray(a.resize((1024, 512), Image.LANCZOS)).copy(); al = m[..., 3:].astype(float) / 255; idx = nd.distance_transform_edt(m[..., 3] < 128, return_distances=False, return_indices=True); m[..., :3] = m[idx[0], idx[1], :3]; m[:, 508:516, 3] = 0; Image.fromarray(m, 'RGBA').save(TEX + '/T_FirBranch_BC.png')
