"""Tileable grime for every body. R blood splashes and runs, G smears, B dirt, A fine noise.  python grime.py <out.png>"""
import sys, numpy as np
from PIL import Image
N = 1024; rng = np.random.default_rng(11); fy, fx = np.meshgrid(np.fft.fftfreq(N), np.fft.fftfreq(N), indexing='ij')
def field(seed, power, lo=0.0, ax=1.0, ay=1.0):
    """Tileable noise with a 1/f^power spectrum, 0..1 with a flat histogram."""
    r = np.random.default_rng(seed); f = np.sqrt((fx * ax) ** 2 + (fy * ay) ** 2); f[0, 0] = 1; a = np.where(f < lo, 0, f ** -power); x = np.fft.ifft2(np.fft.fft2(r.normal(size=(N, N))) * a).real; o = np.empty(N * N); o[np.argsort(x.ravel())] = np.linspace(0, 1, N * N); return o.reshape(N, N)
yy, xx = np.mgrid[0:N, 0:N]; warp = (field(1, 1.6) - 0.5) * 26; warp2 = (field(2, 1.6) - 0.5) * 26; drops = np.zeros((N, N))
for _ in range(520):
    r = 2.2 + 46 * rng.random() ** 9; cx, cy = rng.random(2) * N; s = rng.uniform(1, 1.8); dx = (xx - cx + warp * min(1, r / 14) + N / 2) % N - N / 2; dy = ((yy - cy + warp2 * min(1, r / 14) + N / 2) % N - N / 2) / s; d = np.sqrt(dx * dx + dy * dy) / r; drops = np.maximum(drops, np.clip(1.25 - d, 0, 1) * 0.9)
    if r > 9 and rng.random() < 0.8:      # a run dripping down from the bigger ones
        L = r * rng.uniform(3, 9); t = dy * s / L; w = r * 0.22 * (1 - 0.5 * np.clip(t, 0, 1)); drops = np.maximum(drops, np.where((t > 0) & (t < 1), np.clip(1.3 - np.abs(dx) / w, 0, 1) * 0.85, 0))
patch = field(3, 1.9); splash = np.clip(np.maximum(drops * (0.55 + 0.6 * patch), patch * 0.92 - 0.02), 0, 1); smear = np.clip(field(4, 1.5, ax=2.6, ay=0.5) * 0.75 + field(5, 1.1) * 0.25, 0, 1); dirt = np.clip(field(6, 1.35) * 0.7 + field(7, 0.9) * 0.3, 0, 1); fine = field(8, 0.95, 0.01)
Image.fromarray((np.stack([splash, smear, dirt, fine], -1) * 255).astype(np.uint8), 'RGBA').save(sys.argv[1]); print('grime', sys.argv[1])
