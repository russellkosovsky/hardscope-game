"""The hound's skin: burnt black, split open over embers.  python hound_tex.py <RAW> <bodies> <out>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hound_rig; from rig import I; import numpy as np; from textures import *; from undead import rasterize, Noise3
raw, bodies, out = sys.argv[1:4]; t = raw + '/rocketbox/Assets/Animals/Dog_GermanShepard_01/Textures/shepherd_dog_'; W = 2048; w = 1024
c = A(Image.open(t + 'color.tga').convert('RGB')); bump = A(Image.open(t + 'bump.tga').convert('RGB')); d = np.load(bodies + '/Hound_paint.npz'); P, cov = rasterize(d['uv'].copy(), np.concatenate([d['p'], d['n']], -1), w, w); N, P = P[..., 3:], P[..., :3]; J = d['j']; n = Noise3(77); big = lambda a: A(img(a).resize((W, W), Image.BICUBIC))
near = lambda q, r: np.exp(-np.sum((P - q) ** 2, -1) / (2 * r * r)); warp = np.stack([n(P + 3, 9), n(P + 5, 9), n(P + 8, 9)], -1) * 0.06; Q = P + warp
def cells(p, f):
    """Distance to the border between cells: 0 on a crack."""
    q = p * f; b = np.floor(q); d1 = np.full(q.shape[:-1], 9.0); d2 = d1.copy(); r = np.random.default_rng(5).random((16, 16, 16, 3))
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1):
                o = b + [x, y, z]; i = o.astype(int) & 15; dd = np.linalg.norm(o + r[i[..., 0], i[..., 1], i[..., 2]] - q, axis=-1); d2 = np.where(dd < d1, d1, np.minimum(d2, dd)); d1 = np.minimum(d1, dd)
    return d2 - d1
cr = cells(Q, 17); fine = cells(Q + 4, 46); wide = n(P + 1, 5, 4); heat = np.clip(ramp(wide, 0.47, 0.68) + 0.55 * near([0, 0.45, 0.12], 0.16) + 0.5 * near(J[I['Neck1']], 0.09), 0, 1); crack = (1 - ramp(cr, 0.02, 0.10 + 0.05 * heat)) * heat; ember = (1 - ramp(cr, 0.0, 0.012 + 0.035 * ramp(n(P + 6, 13, 3), 0.42, 0.66))) * ramp(heat, 0.40, 0.95) * (0.35 + 0.65 * ramp(n(P + 13, 26, 2), 0.35, 0.6))
away = np.where(np.abs(P[..., 0]) > 0.015, np.sqrt((P[..., 1] - 0.711) ** 2 + (P[..., 2] - 0.612) ** 2), 9); eyes = (np.exp(-(away / 0.0080) ** 2) * ramp(0.0140 - away, 0, 0.003)).astype(np.float32); fur = big(np.clip(lum(np.asarray(Image.fromarray((c * 255).astype(np.uint8)).resize((w, w))).astype(np.float32) / 255), 0, 1)); det = lum(c) / np.maximum(blur(lum(c), 5), 0.03)
char = np.array([0.105, 0.095, 0.088]) * (0.55 + 0.9 * big(n(P, 34, 3)))[..., None] * np.clip(det, 0.5, 1.6)[..., None]; flesh = np.array([0.40, 0.075, 0.045]) * (0.6 + 0.8 * big(n(P * [1, 1, 3], 50, 2)))[..., None]; raww = big(np.clip(ramp(n(P + 11, 8, 4), 0.60, 0.70) * (1 - ember), 0, 1))[..., None]
M = char * (1 - raww) + flesh * raww; M = M * (1 - 0.6 * big(np.clip(1 - ramp(fine, 0, 0.06), 0, 1))[..., None]); k = big(np.clip(crack, 0, 1))[..., None]; M = M * (1 - k) + np.array([0.30, 0.06, 0.02]) * k; ash = big(ramp(N[..., 1], 0.4, 0.9) * ramp(n(P + 2, 20, 3), 0.45, 0.7))[..., None] * 0.5; M = M * (1 - ash) + np.array([0.33, 0.31, 0.30]) * ash
mouth = near(J[I['Jaw']] + [0, -0.01, 0.10], 0.035); b = big(np.clip(mouth * 1.6 * ramp(n(P, 20), 0.35, 0.55), 0, 1))[..., None]; M = M * (1 - b * 0.9) + np.array([0.13, 0.015, 0.012]) * b * 0.9
g = np.maximum(big(np.clip(ember, 0, 1)), big(eyes)); H = big(np.clip(0.5 + 0.45 * ramp(cr, 0, 0.16) * 0.8 - 0.3 * crack + 0.10 * ramp(fine, 0, 0.12), 0, 1)) + 0.10 * lum(bump); gy, gx = np.gradient(blur(np.clip(H, 0, 1), 1)); nm = np.stack([-gx * 9, gy * 9, np.ones_like(gx)], -1); nm /= np.linalg.norm(nm, axis=-1, keepdims=True)
mas = np.stack([0 * g, 0.45 + 0.55 * big(ramp(cr, 0, 0.12)), np.where(g > 0.02, 0.6 + 0.4 * g, 0), 0.20 + 0.42 * raww[..., 0] + 0.35 * b[..., 0]], -1); save('Hound', out, np.clip(M, 0, 1).astype(np.float32), (nm * 0.5 + 0.5).astype(np.float32), mas.astype(np.float32))
