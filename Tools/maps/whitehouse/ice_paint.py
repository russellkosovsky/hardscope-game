"""Dark ice of the fountain, T_FountainIce_BC / _N: 3.4 m to a tile, can be repeated. Clear and nearly black with a cold tone, a trace of a red-brown cloud frozen into it (more of it, and a mirror as smooth as 0.52, and from 8 m it was mud: the horizon is brown), cracks with a white breath on one side, chains of bubbles, frost.
  S/venv/bin/python Tools/maps/whitehouse/ice_paint.py"""
import os, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree
TEX = os.path.dirname(os.path.abspath(__file__)) + '/../../../Assets/Game/Maps/WhiteHouse/Textures/'; N = 1024; r = np.random.default_rng(7); y, x = np.mgrid[0:N, 0:N].astype(float); fx = np.fft.fftfreq(N)[None] * N; fy = np.fft.fftfreq(N)[:, None] * N
sm = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
def cloud(beta, lo=1):
    """Noise that joins at its edges, 0 to 1, spread evenly."""
    f = np.hypot(fx, fy); a = np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * np.where(f >= lo, 1 / np.maximum(f, 1) ** beta, 0)).real; return a.ravel().argsort().argsort().reshape(N, N) / N / N
def mix(a, b, k): return a * (1 - k[..., None]) + np.asarray(b) * k[..., None]
def cracks(n, bend, wide, seed):
    """Edges between cells whose borders are bent and fade in and out, so that no net of closed cells is seen; second value: the side on which the crack leans under the ice."""
    q = np.random.default_rng(seed); p = q.random((n, 2)) * N; P = np.concatenate([p + [i * N, j * N] for i in (-1, 0, 1) for j in (-1, 0, 1)]); a, b = (cloud(1.5) - .5) * bend, (cloud(1.5) - .5) * bend; a2, b2 = (cloud(1.0, 12) - .5) * 14, (cloud(1.0, 12) - .5) * 14
    d, i = cKDTree(P).query(np.stack([(y + a + a2).ravel(), (x + b + b2).ravel()], 1), k=2); e = (d[:, 1] - d[:, 0]).reshape(N, N); side = ((i[:, 0] % n) * 7 % 5 > (i[:, 1] % n) * 7 % 5).reshape(N, N); gone = sm(.42, .58, cloud(1.4, 2)); return np.exp(-(e / wide) ** 1.4) * gone, np.exp(-e / (wide * 13)) * side * gone, e
c = np.ones((N, N, 3)) * (.044, .072, .098); c = c * (.65 + .8 * cloud(1.6))[..., None]; red = sm(.52, .95, cloud(1.9)); c = mix(c, (.125, .040, .032), red * .22)
milk = sm(.60, .98, cloud(1.5, 2)); c = mix(c, (.21, .27, .31), milk * .42)
l1, h1, e1 = cracks(9, 150, 2.1, 3); l2, h2, e2 = cracks(34, 80, 1.1, 4); c = mix(c, (.40, .47, .51), np.clip(h1 * .52 + h2 * .20, 0, 1)); c = mix(c, (.72, .79, .83), np.clip(l1 * .95 + l2 * .50, 0, 1))
b = np.zeros((N, N))
for _ in range(26):      # gas that froze on its way up: small white discs in strings
    cy, cx = r.random(2) * N
    for _ in range(r.integers(3, 12)): cy, cx, q = cy + r.normal(0, 11), cx + r.normal(0, 11), r.uniform(1.2, 4.2); yy, xx = np.ogrid[-6:7, -6:7]; i = np.ix_((np.arange(-6, 7) + int(cy)) % N, (np.arange(-6, 7) + int(cx)) % N); d = np.hypot(yy, xx); b[i] = np.maximum(b[i], np.exp(-(d / q) ** 4) * (.35 + .65 * np.exp(-((d - q * .8) / 1.0) ** 2)))
c = mix(c, (.55, .62, .66), b * .60); frost = sm(.62, .90, cloud(1.2, 3)) * (.35 + .65 * cloud(.6, 40)); c = mix(c, (.50, .56, .61), frost * .40); c *= (.94 + .12 * cloud(.5, 60))[..., None]
Image.fromarray((np.clip(c, 0, 1) ** (1 / 1.25) * 255).astype('u1')).save(TEX + 'T_FountainIce_BC.jpg', quality=93)
h = -3.2 * l1 - 1.3 * l2 + 5.0 * cloud(2.2) + 1.0 * frost * cloud(.7, 30); g = lambda ax: (np.roll(h, -1, ax) - np.roll(h, 1, ax)) * .5; n = np.stack([-g(1) * .55, g(0) * .55, np.ones((N, N))], 2); n /= np.linalg.norm(n, axis=2)[..., None]; Image.fromarray(((n * .5 + .5) * 255).astype('u1')).save(TEX + 'T_FountainIce_N.png'); print('T_FountainIce')
