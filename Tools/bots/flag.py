#!/usr/bin/env python3
"""Draws the flag of Domination and lets it fly. Own art, no sources: letters from the HUD's own typeface, two emblems, eight seconds of cloth in the wind; and the smear that is all one sees of a gunship's blades.
  $VENV/python -I Tools/bots/flag.py [marks|wind|rotor|look <out.jpg>]      then Tools/u.py method Hardscope.EditorTools.BotAssets.Build
FlagWind.bytes: 240 pictures (30 a second, a loop) of 31 x 21 points, half floats x y z 0 in metres, hoist at x = 0. CaptureFlag.cs makes a 3D texture of it, Flag.shader moves the cloth with it."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = 'Assets/Game/Multiplayer/Resources/Flag'; W, H, NX, NY, FRAMES, FPS = 1.5, 1.0, 31, 21, 240, 30

def soft(mask, reach=40):
    """A drawing as distance to its edge: 0.5 on the line, sharp at any size on the screen."""
    m = np.asarray(mask) > 127; d = ndimage.distance_transform_edt(m) - ndimage.distance_transform_edt(~m); k = d.shape[0] // 512
    return np.clip(d.reshape(512, k, 512, k).mean((1, 3)) / (reach * k) * .5 + .5, 0, 1)
def canvas(): im = Image.new('L', (2048, 2048)); return im, ImageDraw.Draw(im)
def at(*p): return [(1024 + x * 850, 1024 - y * 850) for x, y in p]   # -1 to 1, y up; the rim stays empty, or the picture's edge would be drawn out over the cloth
def letter(c):
    im, d = canvas(); f = ImageFont.truetype('Assets/Game/UI/Fonts/HS-Display.ttf', 1900); x0, y0, x1, y1 = d.textbbox((0, 0), c, font=f); g = Image.new('L', (x1 - x0, y1 - y0)); ImageDraw.Draw(g).text((-x0, -y0), c, font=f, fill=255, stroke_width=18, stroke_fill=255)
    h = 1800; w = min(1700, int(g.width * h / g.height * 1.12)); im.paste(g.resize((w, h), Image.LANCZOS), (1024 - w // 2, 1024 - h // 2)); return im
def alpha():
    """Alpha: a spearhead over a chevron."""
    im, d = canvas(); d.polygon(at((0, .92), (.62, -.42), (0, -.12), (-.62, -.42)), fill=255); d.polygon(at((0, -.36), (.74, -.72), (.74, -.98), (0, -.62), (-.74, -.98), (-.74, -.72)), fill=255); return im
def bravo():
    """Bravo: a bull's head."""
    im, d = canvas(); d.ellipse(at((-.95, .98), (.95, -.62))[0] + at((.95, -.62))[0], fill=255); d.ellipse(at((-.74, 1.42))[0] + at((.74, .06))[0], fill=0); d.rectangle(at((-1, 1))[0] + at((1, .92))[0], fill=0)
    d.polygon(at((-.44, .02), (.44, .02), (.30, -.62), (.20, -.96), (-.20, -.96), (-.30, -.62)), fill=255); d.polygon(at((-.42, .0), (-.80, -.22), (-.40, -.32)), fill=255); d.polygon(at((.42, .0), (.80, -.22), (.40, -.32)), fill=255)
    for s in (-1, 1): d.polygon(at((s * .10, -.22), (s * .30, -.10), (s * .27, -.27)), fill=0)
    return im
def marks():
    os.makedirs(OUT, exist_ok=True); a = np.stack([soft(letter(c)) for c in 'ABC'] + [np.ones((512, 512))], -1); Image.fromarray((a * 255).astype('uint8')).save(OUT + '/T_FlagLetters.png'); b = np.stack([soft(alpha()), soft(bravo()), wear()], -1); Image.fromarray((b * 255).astype('uint8')).save(OUT + '/T_FlagSides.png')
def wear():
    """Sun, dust and old creases: 0.5 is clean cloth."""
    r = np.random.default_rng(5); n = sum(ndimage.gaussian_filter(r.standard_normal((512, 512)), s, mode='wrap') * s * w for s, w in ((60, 1.0), (22, .8), (7, .5), (2, .25))); n = n / n.std() * .10
    for _ in range(26): p, q, t = r.uniform(0, 512), r.uniform(0, 512), r.uniform(0, 3.14); y, x = np.mgrid[0:512, 0:512]; d = (x - p) * np.sin(t) - (y - q) * np.cos(t); l = (x - p) * np.cos(t) + (y - q) * np.sin(t); n -= .12 * np.exp(-(d / 2.2) ** 2 - (l / 70) ** 2)
    return np.clip(.5 + n, 0, 1)
def rotor():
    """One blade's share of the circle, across; hub to tip, upwards. The blade covers 29 degrees while the shutter is open, and pales the faster it goes."""
    u, v = np.meshgrid((np.arange(256) + .5) / 256, (np.arange(128) + .5) / 128); r = .09 + .91 * v; ease = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1))
    blade = ease(u / .10) * ease((.62 - u) / .40); thin = np.minimum(1, .16 / r) * ease(v / .06) * ease((1 - v) / .02); a = thin * (.34 + .95 * blade); tip = ease((v - .945) / .02)
    c = np.array([.07, .07, .075])[None, None] * (1 - tip[..., None]) + np.array([.50, .38, .10])[None, None] * tip[..., None]; Image.fromarray((np.dstack([c, np.clip(a, 0, 1)])[::-1] * 255).astype('uint8')).save('Assets/Game/Multiplayer/Gunship/T_GunshipBlur.png')

def wind():
    """The cloth: points held together by threads, pushed by the wind that leans on it and rolls along it. Everything that drives it repeats after eight seconds, so in the end the cloth does too."""
    s = W / (NX - 1); p = np.zeros((NY, NX, 3)); p[..., 0] = np.arange(NX) * s; p[..., 1] = np.arange(NY)[:, None] * s; p[..., 2] = .04 * np.sin(p[..., 0] * 5) * p[..., 0]; v = np.zeros_like(p); T = FRAMES / FPS; sub = 16; dt = 1 / FPS / sub; mass = .24 * s * s
    held = np.zeros((NY, NX), bool); held[[0, 7, 13, 20], 0] = True; home = p.copy(); free = (~held).astype(float); X, Y = p[..., 0].copy(), p[..., 1].copy(); ramp = np.clip(X / .5, 0, 1)
    waves = [(1.45, 11, .55, 1.0, .3), (.95, 19, -.7, .9, 1.9), (.62, 31, 1.1, .55, 4.1), (.42, 45, -1.6, .28, 2.6)]
    def pairs(dy, dx, step):
        a = np.s_[max(0, -dy):NY - max(0, dy), max(0, -dx):NX - max(0, dx)]; b = np.s_[max(0, dy):NY - max(0, -dy), max(0, dx):NX - max(0, -dx)]; rest = s * np.hypot(dy, dx); shape = p[a][..., 0].shape; g = np.indices(shape); return [(a, b, rest, ((g[1] // step if dx else g[0] // step) % 2 == k)) for k in (0, 1)]
    links = [(l, k) for (dy, dx, step, k) in ((0, 1, 1, 1.), (1, 0, 1, 1.), (1, 1, 1, .5), (1, -1, 1, .5), (0, 2, 2, .10), (2, 0, 2, .10)) for l in pairs(dy, dx, step)]
    def tick(t):
        nonlocal p, v
        tu = np.gradient(p, axis=1); tv = np.gradient(p, axis=0); n = np.cross(tu, tv); n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-9; w = 2 * np.pi / T
        U = 6.2 + 1.1 * np.sin(w * t + .4) + .6 * np.sin(3 * w * t + 2) + .3 * np.sin(5 * w * t); air = np.zeros_like(p); air[..., 0] = U; air[..., 1] = .35 * np.sin(2 * w * t + X); air[..., 2] = .6 * np.sin(2 * w * t + 1) + .5 * np.sin(5 * w * t - 2 * X); rel = air - v; on = (rel * n).sum(-1)
        roll = sum(a * np.sin(2 * np.pi * X / l - w * f * t + ky * 3 * Y + ph) for l, f, ky, a, ph in waves); q = .6 * U * U; F = (n * (1.05 * .6 * np.abs(on) * on + .27 * q * roll * ramp)[..., None] + .6 * .035 * np.linalg.norm(rel, axis=-1, keepdims=True) * rel) * s * s
        v = (v + dt * (F / mass + np.array([0, -9.81, 0]))) * (1 - .35 * dt); q0 = p; p = p + v * dt * free[..., None]
        for _ in range(2):
            for (a, b, rest, pick), k in links:
                d = p[b] - p[a]; l = np.linalg.norm(d, axis=-1); wa, wb = free[a], free[b]; c = np.where(pick, k * (l - rest) / (l * np.maximum(wa + wb, 1e-9) + 1e-9), 0) * ((wa + wb) > 0); p[a] += d * (c * wa)[..., None]; p[b] -= d * (c * wb)[..., None]
        p[held] = home[held]; v = (p - q0) / dt
    rec = []
    for i in range(FRAMES * 3):
        for j in range(sub): tick((i + j / sub) / FPS)
        rec.append(p.copy())
    rec = np.array(rec); a = rec[FRAMES * 2:].copy(); pre = rec[FRAMES:FRAMES * 2]; K = 24; e = (np.arange(K) + 1) / (K + 1); e = (e * e * (3 - 2 * e))[:, None, None, None]; print('how far the loop misses itself, metres:', round(float(np.abs(a[-K:] - pre[-K:]).mean()), 3)); a[-K:] = a[-K:] * (1 - e) + pre[-K:] * e
    o = np.zeros(a.shape[:3] + (4,), np.float16); o[..., :3] = a; os.makedirs(OUT, exist_ok=True); o.tofile(OUT + '/FlagWind.bytes'); print('reach', a.reshape(-1, 3).min(0).round(2), a.reshape(-1, 3).max(0).round(2), 'depth of the folds', round(float(a[..., 2].std()), 3), len(o.tobytes()) // 1000, 'kB')

def look(out):
    """Twelve pictures of the flight, plainly shaded, to judge the folds without the game."""
    a = np.fromfile(OUT + '/FlagWind.bytes', np.float16).reshape(FRAMES, NY, NX, 4)[..., :3].astype(float); sheet = Image.new('RGB', (4 * 330, 3 * 250), (150, 170, 190)); d = ImageDraw.Draw(sheet)
    for k in range(12):
        p = a[k * 20]; n = np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0)); n /= np.linalg.norm(n, axis=-1, keepdims=True); l = np.abs(n @ (np.array([.5, .55, .67]))); ox, oy = k % 4 * 330 + 15, k // 4 * 250 + 215
        for y in range(NY - 1):
            for x in range(NX - 1): c = l[y:y + 2, x:x + 2].mean(); q = [(ox + (p[j, i, 0] + .35 * p[j, i, 2]) * 200, oy - (p[j, i, 1] + .15 * p[j, i, 2]) * 200) for j, i in ((y, x), (y, x + 1), (y + 1, x + 1), (y + 1, x))]; edge = x in (0, NX - 2) or y in (0, NY - 2); t = c * (150 if edge else 230); d.polygon(q, fill=(int(t * .25), int(t * .5), int(t * .85)))
    sheet.save(out, quality=85)
if __name__ == '__main__':
    todo = sys.argv[1:] or ['marks', 'wind', 'rotor']
    if todo[0] == 'look': look(todo[1])
    else: [dict(marks=marks, wind=wind, rotor=rotor)[t]() for t in todo]
