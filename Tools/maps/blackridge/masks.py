"""Tiling masks for AsylumWall.shader: R paint flakes, G hairline cracks, B vertical water streaks, A big soft blotches.
  $VENV/python Tools/maps/blackridge/masks.py"""
import os
import numpy as np
from PIL import Image
N = 1024; rng = np.random.default_rng(7); out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Game/Maps/Blackridge/Shaders/T_AsylumMasks.png')
fx = np.fft.fftfreq(N)[None, :] * N; fy = np.fft.fftfreq(N)[:, None] * N
def norm(a, lo=1, hi=99): p, q = np.percentile(a, (lo, hi)); return np.clip((a - p) / (q - p), 0, 1)
def noise(beta, lo=1, hi=N, ax=1.0, ay=1.0):  # 1/f noise, periodic by construction; ax, ay stretch it
    f = np.sqrt((fx * ax) ** 2 + (fy * ay) ** 2); f[0, 0] = 1; a = np.where((f >= lo) & (f <= hi), f ** -beta, 0); return np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * a))
def voronoi(cells, warp=0.0):  # periodic; returns value of the nearest cell, F1, F2
    pts = rng.random((cells, cells, 2)); val = rng.random((cells, cells)); yy, xx = np.mgrid[0:N, 0:N] / N * cells
    if warp: xx = xx + (norm(noise(1.8, 2)) - 0.5) * warp; yy = yy + (norm(noise(1.8, 2)) - 0.5) * warp
    ci, cj = np.floor(yy).astype(int), np.floor(xx).astype(int); f1 = np.full((N, N), 9.0); f2 = f1.copy(); v = np.zeros((N, N))
    for di in (-1, 0, 1):
        for dj in (-1, 0, 1):
            i, j = (ci + di) % cells, (cj + dj) % cells; d = np.hypot(ci + di + pts[i, j, 0] - yy, cj + dj + pts[i, j, 1] - xx); near = d < f1; f2 = np.where(near, f1, np.minimum(f2, d)); v = np.where(near, val[i, j], v); f1 = np.where(near, d, f1)
    return v, f1, f2
big, a1, a2 = voronoi(11, 1.6); small, b1, b2 = voronoi(34, 1.2); soft = norm(noise(1.7, 2)); fine = norm(noise(1.0, 24))
flakes = norm(0.50 * soft + 0.26 * big + 0.16 * small + 0.08 * fine, 0.2, 99.8)
patch = norm(noise(2.0, 2, 12)); cracks = np.maximum(np.exp(-(a2 - a1) * 42), 0.7 * np.exp(-(b2 - b1) * 30)) * np.clip(patch * 1.7 - 0.55, 0, 1)
streak = norm(noise(1.15, 3, N, 1.0, 14.0)); thin = norm(noise(0.7, 20, N, 1.0, 30.0)); streaks = np.clip(streak * 1.35 - 0.35, 0, 1) * (0.55 + 0.45 * thin)
blot = norm(noise(2.1, 1.5, 40))
Image.fromarray((np.stack([flakes, cracks, streaks, blot], -1) * 255).astype(np.uint8), 'RGBA').save(out); print('ok', os.path.abspath(out))
