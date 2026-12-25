#!/usr/bin/env python3
"""Packs smoke and fire sheets into the channels Hardscope/Fx/Particle reads.
  <venv>/bin/python -I Tools/vfx/make_flipbooks.py
Heat sheets:   R light on the smoke, G heat, B unused, A density
Normal sheets: R light, G normal x, B normal y, A density
Mask sheets:   RGB shape, A shape
Source: Unity Labs VFX flipbooks (CC0), under $HS_RAW. Muzzle flashes, chips, drops and splashes are our own: make_flash.py, make_bits.py."""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
sys.path.insert(0, os.path.join(ROOT, 'Tools', 'assets'))
from common import RAW, credit
Image.MAX_IMAGE_PIXELS = None
OUT = os.path.join(ROOT, 'Assets/Game/Vfx/Textures'); os.makedirs(OUT, exist_ok=True)
LAB = RAW + '/unitylabs_vfx/'

def load(p, size=None):
    im = Image.open(p)
    if im.mode not in ('RGB', 'RGBA'): im = im.convert('RGBA')
    if size: im = im.resize(size, Image.LANCZOS)
    a = np.asarray(im).astype(np.float32) / 255
    return a if a.shape[2] == 4 else np.dstack([a, np.ones(a.shape[:2], np.float32)])
def lum(a): return a[..., :3] @ np.array([0.3, 0.5, 0.2], np.float32)
def save(n, *ch):
    a = np.clip(np.dstack(ch), 0, 1); Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(f'{OUT}/{n}.png', optimize=True); print(n, a.shape)
def cells(a, cols, rows):
    """Cell slices. Sizes need not divide evenly (5 columns in 1024)."""
    ys = np.rint(np.linspace(0, a.shape[0], rows + 1)).astype(int); xs = np.rint(np.linspace(0, a.shape[1], cols + 1)).astype(int)
    for r in range(rows):
        for c in range(cols): yield slice(ys[r], ys[r + 1]), slice(xs[c], xs[c + 1])
def edge_fade(a, cols, rows, px=3):
    """No density on cell borders, so neighbouring frames never bleed in."""
    def d(n, k): f = (np.arange(n) + 0.5) * k / n % 1; return np.minimum(f, 1 - f) * n / k
    m = np.minimum(d(a.shape[0], rows)[:, None], d(a.shape[1], cols)[None]); return a * np.clip((m - 0.5) / px, 0, 1).astype(np.float32)

def heat_sheet(n, src, cols, rows):
    """Splits fire from smoke by colour: smoke is grey, fire is warm or white-hot."""
    f = load(src); a = f[..., 3]; rgb = f[..., :3]
    warm = np.clip((rgb[..., 0] - rgb[..., 2]) * 1.6, 0, 1); white = np.clip((rgb.min(-1) - 0.55) * 3, 0, 1); fire = np.maximum(warm, white)
    light = np.clip(rgb.min(-1) * 2.6 + 0.12, 0, 1) * (1 - fire) + 0.45 * fire
    save(n, light, np.clip(lum(rgb * fire[..., None]) * 1.05, 0, 1) ** 0.8, np.zeros_like(a), edge_fade(a, cols, rows))

def normal_sheet(n, src, cols, rows, bump=6.0, size=None, gain=1.0, blur=2.2):
    s = load(src, size); a = s[..., 3]; l = lum(s); nx = np.zeros_like(a); ny = np.zeros_like(a); light = np.zeros_like(a)
    for k in cells(a, cols, rows):
        h = nd.gaussian_filter(a[k], blur) + 0.35 * nd.gaussian_filter(l[k], 1.2) * a[k]
        gy, gx = np.gradient(h); nx[k] = -gx * bump; ny[k] = gy * bump
        v = l[k][a[k] > 0.15]; lo, hi = (np.percentile(v, 3), np.percentile(v, 98)) if v.size > 50 else (0, 1)
        light[k] = np.clip((l[k] - lo) / max(hi - lo, 1e-3), 0, 1) * 0.75 + 0.25
    m = np.sqrt(nx ** 2 + ny ** 2); s_ = np.where(m > 0.95, 0.95 / np.maximum(m, 1e-4), 1)
    save(n, light, nx * s_ * 0.5 + 0.5, ny * s_ * 0.5 + 0.5, edge_fade(np.clip(a * gain, 0, 1), cols, rows))

def fire_sheet(n, src, cols, rows, size=None):
    """Pure fire: heat in G, density follows heat."""
    f = load(src, size); l = np.clip(lum(f), 0, 1); a = f[..., 3] if f[..., 3].min() < 0.98 else np.clip(l * 2.2, 0, 1)
    save(n, l * 0.5 + 0.2, l ** 0.85, np.zeros_like(l), edge_fade(a, cols, rows))

def noise(size, beta, seed):
    """Tiling fractal noise, 0-1."""
    r = np.random.default_rng(seed); f = np.fft.fftfreq(size); k = np.hypot(*np.meshgrid(f, f)); k[0, 0] = 1
    s = np.fft.ifft2(np.fft.fft2(r.standard_normal((size, size))) / k ** beta).real; s -= s.mean(); s /= s.std() * 2.6
    return np.clip(s * 0.5 + 0.5, 0, 1).astype(np.float32)

def shapes():
    """4 x 4 sheet of analytic shapes, 128 px each, left to right then down."""
    N = 128; y, x = np.mgrid[0:N, 0:N].astype(np.float32); x = (x + 0.5) / N * 2 - 1; y = (y + 0.5) / N * 2 - 1
    r = np.hypot(x, y); t = np.arctan2(y, x); rng = np.random.default_rng(7); rim = np.clip((1 - r) * 6, 0, 1); S = []
    S.append(np.clip(1 - r, 0, 1) ** 2.6 * np.exp(-r * r * 3))                                                                # 0 soft glow
    S.append(np.clip(1.15 - r * 1.25, 0, 1) ** 0.6 * rim)                                             # 1 disc
    S.append(0.02 / (r * r + 0.02) * np.clip(1 - r, 0, 1) ** 2.2)                                                   # 2 hot core, wide halo
    star = np.zeros_like(r)                                                                           # 3 lens star, uneven rays
    for _ in range(9):
        a0, w, l = rng.uniform(0, np.pi), rng.uniform(0.004, 0.014), rng.uniform(0.4, 0.95); d = np.abs(x * np.sin(a0) - y * np.cos(a0))
        star += np.exp(-d / w) * np.clip(1 - r / l, 0, 1) ** 2
    S.append(np.clip(star * 0.8 + np.exp(-r * r * 40), 0, 1) * rim)
    S.append(np.exp(-(x * 9) ** 2) * np.clip(1 - np.abs(y), 0, 1) ** 0.7)                             # 4 streak
    S.append(np.exp(-(x * 9) ** 2) * np.clip(0.5 - y * 0.5, 0, 1) ** 2 * np.clip((1 + y) * 8, 0, 1))  # 5 spark, bright head up
    S.append(np.exp(-((r - 0.82) / 0.05) ** 2) * rim)                                                 # 6 thin ring
    S.append(np.exp(-((r - 0.70) / 0.16) ** 2) * rim * (0.7 + 0.3 * np.sin(t * 7 + 1)))               # 7 broad ring
    S.append(np.clip((0.8 - np.hypot(x * (2.2 + 1.5 * np.clip(-y, 0, 1)), y * 1.05)) * 6, 0, 1))      # 8 drop
    S.append(np.clip((0.55 - r) * 7, 0, 1))                                                           # 9 hard dot
    S.append((np.exp(-((r - 0.45) / 0.035) ** 2) + 0.5 * np.exp(-((r - 0.78) / 0.05) ** 2)) * rim)    # 10 water rings
    S.append(np.exp(-(x * 30) ** 2) * np.clip(1 - y * y, 0, 1))                                       # 11 hair line
    crown = np.zeros_like(r)                                                                          # 12 rain splash, side on
    for i in range(9):
        cx = -0.62 + i * 0.155; h = (0.35 + 0.4 * np.cos(cx * 1.9)) * rng.uniform(0.6, 1.1); px = cx * (1 + 0.35 * (0.75 - y))
        crown = np.maximum(crown, np.exp(-((x - px) / 0.03) ** 2) * np.clip((y - (0.75 - h)) * 9, 0, 1) * np.clip((0.8 - y) * 9, 0, 1))
    S.append(np.clip(crown + 0.8 * np.exp(-(((x / 0.7) ** 2 + ((y - 0.72) / 0.1) ** 2 - 0.8) / 0.4) ** 2), 0, 1))
    S.append(np.clip((1 - r * 1.25) + (nd.zoom(noise(64, 1.6, 3), 2) - 0.5) * 0.9, 0, 1) * rim)       # 13 ragged puff
    S.append(np.clip((np.cos(t * 2) * 0.5 + 0.5) ** 14 * np.clip(1 - r, 0, 1) ** 1.4 + np.exp(-r * r * 30), 0, 1)) # 14 side flare
    S.append(np.ones_like(r))                                                                         # 15 solid
    s = edge_fade(np.vstack([np.hstack(S[i * 4:i * 4 + 4]) for i in range(4)]).astype(np.float32), 4, 4, 2); s[3 * N:, 3 * N:] = 1; s = np.sqrt(np.clip(s, 0, 1))
    save('T_FxShapes', s, s, s, s)

def main():
    heat_sheet('T_FxExplosionA', LAB + 'Explosion02HD/x/Explosion02HD_5x5.tga', 5, 5)
    explosion_b()
    normal_sheet('T_FxPuff', LAB + 'Explosion01-light-nofire/x/Explosion01-light-nofire_5x5.tga', 5, 5, 7)
    normal_sheet('T_FxSmoke', LAB + 'WispySmoke01/x/WispySmoke01_8x8.tga', 8, 8, 9, gain=1.35)
    normal_sheet('T_FxWisp', LAB + 'WispySmoke03/x/WispySmoke03_8x8.tga', 8, 8, 9, gain=1.5)
    normal_sheet('T_FxCloud', LAB + 'Cloud01/x/Cloud01_8x8.tga', 8, 8, 6, gain=1.15)
    normal_sheet('T_FxMist', LAB + 'Cloud03/x/Cloud03_8x8.tga', 8, 8, 6, size=(512, 512))
    normal_sheet('T_FxSteam', LAB + 'DiscSmoke01/x/DiscSmoke01_16x4.tga', 16, 4, 9, gain=1.6)
    fire_sheet('T_FxFireball', LAB + 'FireBall01/x/FireBall01_8x8.tga', 8, 8)
    fire_sheet('T_FxFireWisp', LAB + 'FireBall04/x/FireBall04_8x8.tga', 8, 8)
    fire_sheet('T_FxFlame', LAB + 'Flame02/x/Flame02_16x4.tga', 16, 4)
    fire_sheet('T_FxFlameLick', LAB + 'Flame03-hollow/x/Flame03-hollow_16x4.tga', 16, 4)
    shapes(); save('T_FxNoise', noise(256, 1.35, 1), noise(256, 1.35, 2), noise(256, 0.9, 3), noise(256, 1.9, 4))
    credit('unitylabs:vfx-flipbooks', title='Free VFX image sequences and flipbooks', author='Unity Technologies (Unity Labs Paris)', url='https://unity.com/blog/engine-platform/free-vfx-image-sequences-flipbooks', license='CC0 1.0', source='Unity Labs')

def explosion_b():
    """This one exists with and without fire, so heat is an exact difference."""
    f = load(LAB + 'Explosion01/x/Explosion01_5x5.tga'); s = load(LAB + 'Explosion01-nofire/x/Explosion01-nofire_5x5.tga'); l = load(LAB + 'Explosion01-light-nofire/x/Explosion01-light-nofire_5x5.tga')
    save('T_FxExplosionB', lum(l), np.clip(lum(np.clip(f - s, 0, 1)) * 1.05, 0, 1) ** 0.8, np.zeros_like(f[..., 3]), edge_fade(f[..., 3], 5, 5))
if __name__ == '__main__': main()
