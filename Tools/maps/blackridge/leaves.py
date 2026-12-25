"""Four dry leaves, drawn here, as a 2 x 2 cutout atlas: T_DryLeaves_BC.png.   $VENV/python Tools/maps/blackridge/leaves.py"""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
S = 256; K = 4; rng = np.random.default_rng(12); out = os.path.dirname(os.path.abspath(__file__)) + '/../../../Assets/Game/Maps/Blackridge/Textures/T_DryLeaves_BC.png'
def leaf(kind):
    n = S * K; t = np.linspace(0, 1, 160); base = np.sin(np.pi * t ** .82) ** .8
    if kind % 2 == 0: w = base * .25 * (1 + .55 * np.maximum(0, np.sin(t * math.pi * 2 * 4.2)) - .18 * (np.sin(t * math.pi * 2 * 4.2) < 0))      # lobed
    else: w = base * .23 * (1 + .05 * np.sign(np.sin(t * 150)))                                                                              # toothed
    y = n * (.10 + .74 * t); bend = np.sin(t * 2.4) * n * .035 * (1 if kind < 2 else -1); L = [(n / 2 + b - ww * n, yy) for b, ww, yy in zip(bend, w, y)]; R = [(n / 2 + b + ww * n * rng.uniform(.94, 1.04), yy) for b, ww, yy in zip(bend, w, y)]
    m = Image.new('L', (n, n)); d = ImageDraw.Draw(m); d.polygon(L + R[::-1], fill=255); d.line([(n / 2 + bend[-1], y[-1]), (n / 2 + bend[-1] + 14, n * .95)], fill=255, width=11)
    v = Image.new('L', (n, n)); dv = ImageDraw.Draw(v); dv.line([(n / 2 + b, yy) for b, yy in zip(bend, y)], fill=255, width=9)
    for i in range(14, 150, 13):
        for s in (-1, 1): dv.line([(n / 2 + bend[i], y[i]), (n / 2 + bend[i] + s * w[i] * n * .92, y[i] - n * .075)], fill=190, width=4)
    m = np.asarray(m.resize((S, S), Image.LANCZOS)) / 255.; v = np.asarray(v.filter(ImageFilter.GaussianBlur(3)).resize((S, S), Image.LANCZOS)) / 255.
    f = np.fft.fftfreq(S) * S; ff = np.hypot(f[None], f[:, None]); ff[0, 0] = 1; q = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((S, S))) * ff ** -1.3)); q = (q - q.min()) / (q.max() - q.min())
    a, b = [((92, 56, 26), (44, 27, 15)), ((112, 74, 30), (58, 36, 18)), ((78, 50, 28), (36, 24, 16)), ((104, 58, 22), (50, 26, 13))][kind]; c = np.array(a)[None, None] * q[..., None] + np.array(b)[None, None] * (1 - q[..., None]); c = c * (1 + .35 * v[..., None]); return np.dstack([np.clip(c, 0, 255), m * 255])
A = np.vstack([np.hstack([leaf(0), leaf(1)]), np.hstack([leaf(2), leaf(3)])]); rgb = A[..., :3]; A[..., :3] = np.where(A[..., 3:] < 8, rgb.reshape(-1, 3).mean(0), rgb); Image.fromarray(A.astype(np.uint8), 'RGBA').save(out); print('ok')
