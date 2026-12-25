#!/usr/bin/env python3
"""Tiling noise and wave normals used by the map shaders. All original.   <venv>/bin/python -I Tools/vfx/make_world_textures.py"""
import os
import numpy as np
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets/Game/Rendering/Textures')
def field(n, beta, seed, lo=0.0, hi=1.0):
    f = np.fft.fftfreq(n); k = np.hypot(*np.meshgrid(f, f)); k[0, 0] = 1; band = (k >= lo) & (k <= hi); s = np.fft.ifft2(np.fft.fft2(np.random.default_rng(seed).standard_normal((n, n))) * band / k ** beta).real; return (s - s.mean()) / s.std()
def rank(s):
    """Even spread of values, so 'cover 35 % of the ground' means 35 %."""
    o = np.empty(s.size); o[np.argsort(s, None)] = np.linspace(0, 1, s.size); return o.reshape(s.shape)
n = 512; noise = np.dstack([rank(field(n, 2.3, 1, 0, 0.12)), rank(field(n, 1.6, 2)), rank(field(n, 1.0, 3))]); Image.fromarray((noise * 255 + .5).astype(np.uint8)).save(OUT + '/T_WorldNoise.png', optimize=True)
h = field(n, 2.2, 5, 0.006, 0.05) - 0.25 * np.abs(field(n, 2.2, 6, 0.01, 0.07)); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0); gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); k = 0.35 / np.std(gx); x, y = -gx * k, gy * k; z = 1 / np.sqrt(x * x + y * y + 1)
Image.fromarray((np.dstack([x * z, y * z, z]) * 127.5 + 128).clip(0, 255).astype(np.uint8)).save(OUT + '/T_WaterWaves_N.png', optimize=True)
