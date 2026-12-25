"""Data textures for the interface shaders.   <venv>/bin/python -I Tools/ui/textures.py [preview.png]
  T_Tally   4x4 cells of dry-brush strokes: 0-9, four tally strokes, the crossing slash, a smear. R coverage, G place along the stroke (0..1) so it can be drawn on, B grain
  T_Blood   screen-edge blood. R film thickness, G wet edge light, B mottling
  T_Grain   tiling wear for painted lettering. R chips, G fine grain"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.spatial import cKDTree
from draw import flatten
from relief import blur, noise, smooth
OUT = os.path.join(HERE, '..', '..', 'Assets/Game/UI/Art'); os.makedirs(OUT, exist_ok=True)

STROKES = {
    0: ['M56 7 C24 4 12 34 15 58 C18 90 44 97 62 91 C90 80 90 34 76 17 C68 7 54 5 43 11'],
    1: ['M35 24 L55 7 C53 34 56 62 52 95'],
    2: ['M18 28 C20 4 74 0 77 27 C79 50 38 66 16 91 C38 86 60 93 88 87'],
    3: ['M20 14 C48 2 82 8 75 29 C70 43 54 47 40 47 C68 45 90 60 80 79 C68 99 32 95 13 81'],
    4: ['M55 5 C45 28 28 48 11 66 C36 62 62 65 90 61', 'M67 33 C66 56 63 76 64 97'],
    5: ['M80 9 C62 13 46 9 29 12 C28 25 25 36 23 47 C48 36 82 42 81 67 C80 95 40 99 15 82'],
    6: ['M70 5 C40 20 15 46 18 70 C22 99 78 99 82 69 C83 46 38 40 20 67'],
    7: ['M14 13 C38 9 62 15 87 9 C68 36 50 62 42 97'],
    8: ['M63 9 C34 0 14 24 37 41 C58 55 88 62 78 82 C66 101 22 97 21 76 C21 54 80 44 78 22 C76 6 58 4 46 9'],
    9: ['M79 30 C70 56 23 56 21 31 C20 5 76 0 80 29 C82 58 70 80 47 97'],
    10: ['M52 3 C47 34 53 64 48 98'], 11: ['M46 5 C52 36 45 66 51 96'], 12: ['M50 2 C54 32 47 66 52 97'], 13: ['M53 5 C47 38 54 66 47 95'],
    14: ['M2 73 C30 64 66 40 99 24'], 15: ['M6 52 C30 44 64 58 96 47'],
}
def brush(n, subs, width, seed, dry=1.0):
    """Dry-brush mark along the paths. Returns coverage, progress, grain."""
    rng = np.random.default_rng(seed); pts, prog, tang = [], [], []; total = 0; lens = []
    for d in subs:
        p = np.array(flatten(d, 60)[0]); l = np.hypot(*np.diff(p, axis=0).T); lens.append(l.sum())
    whole = sum(lens); start = 0
    for d in subs:
        p = np.array(flatten(d, 60)[0]); l = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; q = np.linspace(0, l[-1], 900); x, y = np.interp(q, l, p[:, 0]), np.interp(q, l, p[:, 1])
        wob = nd.gaussian_filter1d(rng.standard_normal(900), 60) * 6; x, y = x + wob, y + nd.gaussian_filter1d(rng.standard_normal(900), 70) * 5
        t = np.gradient(np.c_[x, y], axis=0); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9; pts.append(np.c_[x, y]); prog.append((start + q) / whole); tang.append(np.c_[t, q / l[-1]]); start += l[-1]
    pts, prog, tang = np.vstack(pts), np.hstack(prog), np.vstack(tang); m = 0.10; yy, xx = np.mgrid[0:n, 0:n]; g = np.c_[xx.ravel(), yy.ravel()] / n * 100 * (1 + 2 * m) - 100 * m
    dist, idx = cKDTree(pts).query(g); v = g - pts[idx]; side = (v[:, 0] * -tang[idx, 1] + v[:, 1] * tang[idx, 0]) / width; along = tang[idx, 2]; pr = prog[idx]
    taper = 0.62 + 0.38 * smooth(along, 0, 0.10) - 0.34 * smooth(along, 0.72, 1.0); lat = np.abs(dist / width) / taper
    # bristles: noise stretched along the stroke, addressed by (side, progress)
    tex = nd.gaussian_filter(rng.standard_normal((512, 512)), (1.4, 26), mode='wrap'); tex /= tex.std(); tex2 = nd.gaussian_filter(rng.standard_normal((512, 512)), (5, 40), mode='wrap'); tex2 /= tex2.std()
    u = (side * 95 + 256) % 511; w = (pr * whole * 5.0) % 511; br = nd.map_coordinates(tex, [u, w], order=1, mode='wrap') * 0.62 + nd.map_coordinates(tex2, [u, w], order=1, mode='wrap') * 0.6
    speck = noise(n, 1.3, seed + 5).ravel(); body = 1.22 - lat ** 2.4 * 1.15 + 0.17 * br - dry * (0.10 + 0.62 * smooth(along, 0.42, 1.0)) * (0.55 + 0.5 * np.tanh(-br)) + 0.07 * speck
    cov = smooth(body, 0.36, 0.60).reshape(n, n); grain = np.clip(0.62 + 0.20 * br + 0.10 * speck - 0.18 * smooth(lat, 0.55, 1), 0, 1).reshape(n, n)
    return cov, np.clip(pr.reshape(n, n), 0, 1), grain

def tally():
    c = 256; ss = 2; A = np.zeros((4 * c, 4 * c, 3), np.float32)
    for k, subs in STROKES.items():
        w = 8.2 if k < 10 else 7.2 if k < 14 else 6.6; cov, pr, gr = brush(c * ss, subs, w, 100 + k, 0.9); cell = np.dstack([cov, pr, gr]); cell = cell.reshape(c, ss, c, ss, 3).mean((1, 3)); r, q = divmod(k, 4); A[r * c:(r + 1) * c, q * c:(q + 1) * c] = cell
    Image.fromarray(np.uint8(A * 255 + 0.5), 'RGB').save(f'{OUT}/T_Tally.png', optimize=True); return A

def blood():
    """Splashes and drops on the screen edge. R says how early a spot shows as health falls: the shader cuts it at a level, so every drop grows from its middle and keeps a crisp edge. G wet edge light, B mottling."""
    W, H = 1024, 640; rng = np.random.default_rng(23); yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); T = np.zeros((H, W), np.float32)
    def nz(s): n = nd.gaussian_filter(rng.standard_normal((H, W)), s); return (n / n.std()).astype(np.float32)
    bend = [nz(11), nz(11), nz(3), nz(3)]
    def edge(x, y): return (abs(x / W * 2 - 1) ** 3 + abs(y / H * 2 - 1) ** 3) ** (1 / 3)  # 1 in the middle of a side, 1.26 in a corner
    def drop(x, y, r, stretch=1.0, turn=None):
        near = min(1.0, (edge(x, y) - 0.70) / 0.42); m = int(r * stretch * 1.8 + 8); x0, x1, y0, y1 = max(0, int(x) - m), min(W, int(x) + m), max(0, int(y) - m), min(H, int(y) + m)
        if near <= 0 or x0 >= x1 or y0 >= y1: return
        a = np.arctan2(H / 2 - y, W / 2 - x) if turn is None else turn; c = np.s_[y0:y1, x0:x1]; f = min(r * 0.07, 2.4)
        dx, dy = xx[c] - x + bend[0][c] * r * 0.17 + bend[2][c] * f, yy[c] - y + bend[1][c] * r * 0.17 + bend[3][c] * f; u, v = (dx * np.cos(a) + dy * np.sin(a)) / stretch, dy * np.cos(a) - dx * np.sin(a)
        T[c] = np.maximum(T[c], (0.40 + 0.60 * near) * np.clip(1 - (u * u + v * v) / (r * r), 0, 1) ** 0.8)
    for _ in range(42):  # splashes: most in the corners and low on the sides, each with drops thrown inwards
        side = rng.integers(4); k = rng.beta(0.55, 0.55); x, y = [(k * W, -6), (k * W, H + 6), (-6, k * H), (W + 6, k * H)][side]; r = rng.uniform(26, 84) * (1.15 if side else 0.65); drop(x, y, r); a = np.arctan2(H / 2 - y, W / 2 - x)
        for _ in range(rng.integers(7, 16)): t = a + rng.normal(0, 0.6); d = r * rng.uniform(0.9, 2.9); drop(x + np.cos(t) * d, y + np.sin(t) * d, 1.2 + 11 * rng.random() ** 4, rng.uniform(1, 2.6), t)
    for _ in range(1100): drop(rng.uniform(0, W), rng.uniform(0, H), 0.9 + 2.6 * rng.random() ** 4)
    soft = blur(T, 1.3); gy, gx = np.gradient(soft); wet = np.clip(0.5 - (gx + 1.4 * gy) * 5, 0, 1)
    A = np.dstack([T, wet, np.clip(0.5 + 0.18 * nz(3), 0, 1)]); Image.fromarray(np.uint8(A * 255 + 0.5), 'RGB').save(f'{OUT}/T_Blood.png', optimize=True); return A

def grain():
    n = 512; chips = 0.55 * noise(n, 5.5, 21) + 0.65 * noise(n, 1.9, 22) + 0.35 * noise(n, 14, 23); scr = np.zeros((n, n), np.float32)
    for k, (a, b) in enumerate(((0.7, 22), (0.6, 30))): s = noise(n, 1, 30 + k, (a, b)); scr = np.maximum(scr, np.clip(s - 1.7, 0, 2))
    c = np.clip(0.5 + 0.17 * chips + 0.20 * scr, 0, 1); f = np.clip(0.5 + 0.2 * noise(n, 0.8, 24), 0, 1); A = np.dstack([c, f, np.zeros_like(c)]); Image.fromarray(np.uint8(A * 255 + 0.5), 'RGB').save(f'{OUT}/T_Grain.png', optimize=True); return A

if __name__ == '__main__':
    T, B, G = tally(), blood(), grain()
    if len(sys.argv) > 1:
        col = np.array([0.62, 0.10, 0.06]); bg = np.array([0.10, 0.11, 0.12]); a = T[..., :1] * (0.55 + 0.45 * T[..., 2:]); t = bg * (1 - a) + col * a; prev = Image.new('RGB', (2100, 1700), (20, 20, 20)); prev.paste(Image.fromarray(np.uint8(t * 255)), (0, 0))
        prev.paste(Image.fromarray(np.uint8(T[..., 1] * T[..., 0] * 255)).resize((512, 512)), (1040, 0)); prev.paste(Image.fromarray(np.uint8(G[..., 0] * 255)), (1560, 0))
        for k, hurt in enumerate((0.25, 0.5, 0.75, 1.0)):
            t = np.clip((B[..., 0] - (1 - hurt) * 0.95) * 1.9, 0, 1)[..., None]; al = (1 - np.exp(-5.5 * t)); c = np.array([0.42, 0.012, 0.008]) * (1 - t) ** 1.5 + np.array([0.045, 0.002, 0.002]); c = c + 0.10 * np.clip(B[..., 1:2] - 0.62, 0, 1) * np.array([1, 0.55, 0.5]); yy = np.linspace(0, 1, B.shape[0])[:, None, None]
            for j, bgc in enumerate((0.30, 0.03)): im = bgc * (1.3 - 0.6 * yy) * (1 - al) + c * al; im = np.clip(im, 0, 1) ** (1 / 2.2); prev.paste(Image.fromarray(np.uint8(im * 255)).resize((512, 320), Image.LANCZOS), (k % 4 * 524, 1040 + 330 * j))
        prev.crop((0, 1040, 2100, 1700)).save(sys.argv[1])
    print('textures done')
