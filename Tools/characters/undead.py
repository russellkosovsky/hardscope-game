"""Paints death onto a body, in 3D: every texel knows where on the body it sits, so blood runs downward, dirt climbs from the feet and wounds cross seams."""
import os, zlib, numpy as np
from textures import A, img, blur, lum, sat, ramp, noise
from PIL import Image

def rasterize(uv, val, W, H):
    """Spreads per-corner values over the atlas. Returns [H, W, C] and coverage."""
    out = np.zeros((H, W, val.shape[-1]), np.float32); cov = np.zeros((H, W), bool); p = uv * [W, H]; p[..., 1] = H - p[..., 1]
    for t in range(len(uv)):
        a, b, c = p[t]; x0, x1 = int(max(0, np.floor(p[t][:, 0].min() - 1))), int(min(W - 1, np.ceil(p[t][:, 0].max() + 1))); y0, y1 = int(max(0, np.floor(p[t][:, 1].min() - 1))), int(min(H - 1, np.ceil(p[t][:, 1].max() + 1))); d = (b[0]-a[0])*(c[1]-a[1]) - (b[1]-a[1])*(c[0]-a[0])
        if abs(d) < 1e-9 or x1 < x0 or y1 < y0: continue
        yy, xx = np.mgrid[y0:y1+1, x0:x1+1] + 0.5; w1 = ((xx-a[0])*(c[1]-a[1]) - (yy-a[1])*(c[0]-a[0])) / d; w2 = ((b[0]-a[0])*(yy-a[1]) - (b[1]-a[1])*(xx-a[0])) / d; w0 = 1 - w1 - w2; e = 1.2 * np.sqrt(1 / max(abs(d), 1)); m = (w0 > -e) & (w1 > -e) & (w2 > -e)
        if not m.any(): continue
        v = w0[..., None] * val[t, 0] + w1[..., None] * val[t, 1] + w2[..., None] * val[t, 2]; s = out[y0:y1+1, x0:x1+1]; s[m] = v[m]; cov[y0:y1+1, x0:x1+1] |= m
    return out, cov

def pieces(p):
    """For each triangle the number of the connected piece of mesh it belongs to. An eyeball is a piece of its own, lids and lashes are not part of it."""
    k = np.unique(np.round(p.reshape(-1, 3) * 20000).astype(np.int64) @ np.array([1 << 42, 1 << 21, 1]), return_inverse=True)[1].reshape(-1, 3); lab = np.arange(k.max() + 1)
    while True:
        new = lab.copy(); np.minimum.at(new, k.ravel(), np.repeat(lab[k].min(1), 3)); new = new[new]
        if (new == lab).all(): return lab[k[:, 0]]
        lab = new

def eye_light(uv, p, n, eyes, r, size, stored, front):
    """An ember behind a clouded cornea: brightest at the pupil, gone 1.6 r from it, on the eyeballs only (on the skin where a body has none). Returns how much a texel glows, the value for the mask and what is eyeball.
    The shader reads the mask from 0.6 to 0.886. All of the light and a rim around it stay above 0.6, so the smaller mip levels keep it too.
    Both eyeballs often share one patch of the atlas and look slightly apart: the mean of a texel's two places is centred on the pupil of both. (Where the patch is mirrored for the second eye, its left is the first one's right.)"""
    piece = pieces(p); mid = p.mean(1); total = np.zeros((size[1], size[0], 3), np.float32); count = np.zeros((size[1], size[0], 1), np.float32); used = np.zeros(len(p), bool); ball = np.zeros((size[1], size[0]), bool)
    for e in eyes:
        at = (np.hypot(mid[:, 0] - e[0], mid[:, 1] - e[1]) < r) & (mid[:, 2] > front); balls = [q for q in np.unique(piece[at]) if np.ptp(p[piece == q].reshape(-1, 3), axis=0).max() < 0.045]
        t = np.isin(piece, balls) if balls else mid[:, 2] > front; t &= n[..., 2].mean(1) > 0.15; used |= t & (np.hypot(mid[:, 0] - e[0], mid[:, 1] - e[1]) < 2 * r); o, c = rasterize(uv[t].copy(), (p[t] - e).astype(np.float32), *size)
        if balls: ball |= c
        else: c &= np.hypot(o[..., 0], o[..., 1]) < 4 * r
        mirrored = (total[..., 0] * o[..., 0] * c).sum() < 0; total += o * ([-1, 1, 1] if mirrored else [1, 1, 1]) * c[..., None]; count += c[..., None]
    o = total / np.maximum(count, 1); dist = np.where(count[..., 0] > 0, np.hypot(o[..., 0], o[..., 1]), 9); area = lambda a, b: np.linalg.norm(np.cross(a, b), axis=-1).sum(); q, k = p[used], np.pad(uv[used] * stored, ((0, 0), (0, 0), (0, 1)))
    edge = max(0.0015, 2 * np.sqrt(area(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]) / max(1e-9, area(k[:, 1] - k[:, 0], k[:, 2] - k[:, 0])))); end = 1.6 * r; g = np.exp(-(dist / (0.62 * r)) ** 2) * ramp(end - dist, 0, 0.5 * r)     # the mask ends one and a half millimetres further out, or two texels
    return g.astype(np.float32), np.clip(np.where(dist < end, 0.6 + g / 3.5, 0.6 * (1 - (dist - end) / edge)), 0, 1).astype(np.float32), np.where(ball, 1, ramp(end - dist, 0, 0.4 * r)).astype(np.float32)

def smooth_middle(xy, x, cov, r):
    """A normal map mirrored about x = 0 that leans to one side there makes a ridge down the middle of the body. Takes the lean out near that line and keeps the wrinkles: xy minus its own wide mean."""
    def box(a):
        for ax in (0, 1):
            for _ in range(3): c = np.cumsum(np.pad(a, [(r + 1, r) if q == ax else (0, 0) for q in range(a.ndim)]), ax, dtype=np.float64); a = (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax)) / (2 * r + 1)
        return a
    m = cov.astype(np.float64)[..., None]; xy = xy - box(xy * m) / np.maximum(box(m), 1e-3) * np.exp(-(x / 0.030) ** 2)[..., None] * m
    gy, gx = np.gradient(np.where(cov, x, 0)); across = np.stack([gx, -gy], -1); across /= np.maximum(np.linalg.norm(across, axis=-1, keepdims=True), 1e-9); lean = np.sum(xy * across, -1, keepdims=True)      # on the line itself both halves must agree: nothing may lean across it
    return (xy - lean * across * np.exp(-(x / 0.006) ** 2)[..., None] * m).astype(np.float32)

class Noise3:
    """Value noise in space, so patterns flow over seams."""
    def __init__(self, seed): self.g = np.random.default_rng(seed).random((32, 32, 32)).astype(np.float32)
    def one(self, p):
        i = np.floor(p).astype(int); f = p - i; f = f * f * (3 - 2 * f); r = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1): r = r + self.g[(i[..., 0]+dx) & 31, (i[..., 1]+dy) & 31, (i[..., 2]+dz) & 31] * (f[..., 0] if dx else 1-f[..., 0]) * (f[..., 1] if dy else 1-f[..., 1]) * (f[..., 2] if dz else 1-f[..., 2])
        return r
    def __call__(self, p, freq, octaves=4, rough=0.55):
        t = a = 1.0; o = self.one(p * freq); 
        for k in range(1, octaves): a *= rough; o = o + a * self.one(p * freq * 2 ** k + 7.3 * k); t += a
        return o / t

def paint(name, spec, bodies, bc, nm, mas, al):
    u = spec['undead']; H, W = bc.shape[:2]; k = 2 if W > 2048 else 1; h, w = H // k, W // k; d = np.load(f'{bodies}/{name}_paint.npz'); j = d['j']; up = j[0, 1] / 0.8952; P, cov = rasterize(d['uv'].copy(), np.concatenate([d['p'], d['n'], np.load(f'{bodies}/{name}_open.npz')['open']], -1), w, h); N, near_, shut, P = P[..., 3:6], np.where(cov, P[..., 6], 1), np.where(cov, P[..., 7], 1), P[..., :3] / up; J = j / up
    from rig import I; n3 = Noise3(zlib.crc32(name.encode())); big = lambda a: A(img(a).resize((W, H), Image.BICUBIC)); C = np.asarray(Image.fromarray((np.clip(bc, 0, 1) * 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)).astype(np.float32) / 255
    near = lambda q, r: np.exp(-np.sum((P - q) ** 2, -1) / (2 * r * r)); y = P[..., 1]; front = ramp(N[..., 2], -0.1, 0.5); rough, fine, wide = n3(P, 14), n3(P, 60, 3), n3(P, 4, 3); drip = n3(P * [1, 0.18, 1], 26, 3)
    # skin: what is not cloth in the source
    skin = 1 - A(img(mas[..., 2] / 0.45).resize((w, h))) if spec['kind'] == 'rocketbox' else np.full((h, w), float(u.get('bare', 1.0)), np.float32); skin = skin * cov
    head = near(J[I['Head']] + [0, 0.08, 0.02], 0.11); mouth = J[I['Head']] + [u.get('mouth_x', 0), u.get('mouth_y', 0.033), 0.115]; eyes = [J[I['Head']] + [x, u.get('eye_y', 0.099), 0.09] for x in u.get('eye_x', (-0.032, 0.032))]; flat = lambda e: np.sqrt((P[..., 0] - e[0]) ** 2 + (P[..., 1] - e[1]) ** 2)
    skin = skin * np.where((P[..., 1] > J[I['Head'], 1] + 0.03) & (spec['kind'] == 'rocketbox'), ramp(lum(C), 0.09, 0.22), 1).astype(np.float32)      # hair keeps its colour
    M = C.copy(); l = lum(C)[..., None]
    pal = np.array(u.get('skin', (0.47, 0.49, 0.42)), np.float32); a = (skin * u.get('pallor', 0.8))[..., None]; dead = pal * (l / max(0.05, float(np.median(l[skin > 0.5])) if (skin > 0.5).any() else 0.4)) ** 0.9 * (0.82 + 0.36 * rough[..., None]); M = M * (1 - a) + np.clip(dead, 0, 1) * a
    vein = ramp(1 - np.abs(n3(P, 22, 3) - 0.5) * 14, 0.35, 1) * ramp(wide, 0.42, 0.62) * skin * u.get('veins', 0.6); M = M * (1 - vein[..., None] * [0.45, 0.38, 0.22])
    br = ramp(n3(P + 3, 7, 4), 0.55, 0.72) * skin * u.get('bruise', 0.7); M = M * (1 - br[..., None] * [0.35, 0.62, 0.45]); rot = ramp(n3(P + 9, 9, 4), 0.60, 0.72) * skin * u.get('rot', 0.5); M = M * (1 - rot[..., None]) + np.array([0.16, 0.13, 0.06]) * (0.6 + 0.8 * fine[..., None]) * rot[..., None]
    sock = np.clip(sum(np.exp(-(flat(e) / 0.019) ** 2) for e in eyes) * u.get('sockets', 1.0) * 1.25, 0, 1) * (N[..., 2] > 0.0) * (P[..., 2] > J[I['Head'], 2]); M = M * (1 - sock[..., None] * [0.66, 0.76, 0.72])
    # inside the mouth: old teeth, dark gums, and darker the further back
    off = np.sqrt(np.sum((P - mouth) ** 2, -1)); inner = np.maximum((1 - ramp(shut, u.get('shut', 0.08), u.get('shut', 0.08) + 0.22)) * (off < 0.085), (1 - ramp(near_, 0.35, 0.65)) * (off < 0.065) * ramp(mouth[2] - P[..., 2], 0.006, 0.020)) * cov; tooth = ramp(lum(C), 0.36, 0.55) * (1 - ramp(sat(C), 0.28, 0.48)); deep = ramp(mouth[2] - P[..., 2], 0.012, 0.045); gum = np.array([0.115, 0.022, 0.018]) * (0.35 + 1.1 * l); ivory = np.array([0.40, 0.29, 0.15]) * (0.25 + 0.75 * l) * (0.55 + 0.6 * rough[..., None])
    M = M * (1 - inner[..., None]) + (gum * (1 - tooth[..., None]) + ivory * tooth[..., None]) * (1 - 0.92 * deep[..., None]) * inner[..., None]; M = M * (1 - (skin * (1 - inner) * np.clip(1.15 - near_ * 1.15, 0, 1) ** 1.5 * 0.65)[..., None])
    # painted hair is matt, and its strands catch the light one by one. A bandage hides a scalp that has no volume
    top = np.zeros((h, w), np.float32)
    for m, (x, y_, aw, ah) in spec['atlas'].items():
        if m.endswith('_head') and spec['kind'] == 'rocketbox': top[y_ // k:(y_ + ah) // k, x // k:(x + aw) // k] = 1
    hair = top * (P[..., 1] > J[I['Head'], 1] + 0.03) * (1 - ramp(lum(C), 0.10, 0.24)) * cov; wrap = np.zeros((h, w), np.float32); folds = np.zeros((h, w), np.float32)
    if u.get('bandage'):
        q = P - (J[I['Head']] + [0, u['bandage'], 0.09]); s_ = q @ np.array([0.10, 1.0, -0.20]) + (wide - 0.5) * 0.008; turn = s_ / 0.021 + 0.22 * np.sin(np.arctan2(q[..., 0], q[..., 2] + 0.09) * 2 + 1.0); lap = turn - np.floor(turn); wrap = top * ramp(s_, 0, 0.0012) * cov; weave = n3(P * [1, 1, 1], 420, 1)
        folds = wrap * (0.55 * lap + 0.18 * (weave - 0.5) + 0.25 * (n3(P * [1, 3, 1], 45, 2) - 0.5)); gauze = np.array([0.72, 0.675, 0.57]) * (0.72 + 0.36 * rough + 0.22 * (weave - 0.5) - 0.30 * ramp(lap, 0.10, 0.0))[..., None]; old = ramp(n3(P + 17, 16, 4) + 0.35 * ramp(s_, 0.02, 0.0), 0.55, 0.80)[..., None]; gauze = gauze * (1 - old * [0.24, 0.36, 0.52])
        spot = np.clip(near(J[I['Head']] + [0.062, u['bandage'] + 0.012, 0.045], 0.021) * 1.6 * ramp(n3(P + 2, 45, 3), 0.10, 0.55), 0, 1)[..., None]; gauze = gauze * (1 - spot) + np.array([0.13, 0.018, 0.013]) * (0.7 + 0.6 * fine[..., None]) * spot; M = M * (1 - wrap[..., None]) + gauze * wrap[..., None]; skin = skin * (1 - wrap); hair = hair * (1 - wrap)
    # cloth: washed out, stained, torn
    cl = (1 - skin) * cov * (1 - wrap) * (1 - inner); ds = u.get('desat', 0.25); M = np.where(cl[..., None] > 0.5, lum(M)[..., None] * ds + M * (1 - ds), M); stain = ramp(n3(P + 5, 5, 5), 0.48, 0.66) * cl; M = M * (1 - cl[..., None] * (1 - np.array(u.get('cloth', (0.80, 0.76, 0.68))))) * (1 - stain[..., None] * [0.34, 0.40, 0.48])
    mud = ramp(0.55 - y + (rough - 0.5) * 0.55, 0.0, 0.5) * u.get('mud', 0.75); mud = np.maximum(mud, near(J[I['L_Hand']], 0.09) * 0.5 + near(J[I['R_Hand']], 0.09) * 0.5) * cov; M = M * (1 - 0.62 * mud[..., None]) + np.array([0.13, 0.10, 0.07]) * (0.7 + 0.6 * fine[..., None]) * 0.62 * mud[..., None]
    # blood: from the mouth down the chest, on the hands, plus each body's own wounds
    fall = lambda q, wd, ln: np.exp(-((P[..., 0] - q[0]) / wd) ** 2) * ramp(q[1] + 0.02 - y, 0, 0.03) * ramp(y, q[1] - ln, q[1] - ln * 0.35) * front
    b = np.clip(near(mouth, 0.021) * 1.9 * (N[..., 2] > -0.2) * ramp(rough, 0.30, 0.50) + fall(mouth, 0.034, 0.40) * ramp(drip, 0.44, 0.58) * 1.2 + fall(mouth - [0, 0.12, 0], 0.09, 0.30) * ramp(n3(P + 1, 16, 4), 0.50, 0.62), 0, 1) * u.get('mouth', 1.0); hands = np.clip((near(J[I['L_Middle1']], 0.06) + near(J[I['R_Middle1']], 0.06)) * 1.3, 0, 1) * ramp(rough, 0.44, 0.60) * u.get('hands', 1.0); b = np.maximum(b, hands); wet = np.zeros((h, w), np.float32); dig = np.zeros((h, w), np.float32)
    for bone, off, r, side in u.get('wounds', ()):
        q = J[I[bone]] + np.array(off); dist = np.sqrt(np.sum((P - q) ** 2, -1)) / r + (n3(P, 38, 3) - 0.5) * 0.9; dist = np.where(N @ (np.array(side, float) / np.linalg.norm(side)) > -0.15, dist, 9); core = 1 - ramp(dist, 0.55, 0.75); rim = (1 - ramp(dist, 0.75, 1.15)) * (1 - core); fib = n3(P * [1, 3.2, 1], 60, 2)
        meat = np.stack([0.10 + 0.24 * fib, 0.012 + 0.034 * fib, 0.011 + 0.028 * fib], -1) * (0.45 + 0.65 * ramp(dist, 0.05, 0.60))[..., None]; M = M * (1 - core[..., None]) + meat * core[..., None]; M = M * (1 - rim[..., None] * 0.8) + np.array([0.12, 0.035, 0.03]) * rim[..., None] * 0.8; wet = np.maximum(wet, core); dig = np.maximum(dig, core); f = np.exp(-(np.linalg.norm((P - q)[..., [0, 2]], axis=-1) / (r * 0.9)) ** 2) * ramp(q[1] - y, 0, 0.03) * ramp(y, q[1] - 0.5, q[1] - 0.1); b = np.maximum(b, f * ramp(drip, 0.44, 0.60))
    b = np.clip(b * u.get('gore', 1.0), 0, 1) * cov * (1 - inner); dry = np.array([0.185, 0.026, 0.020]) * (0.75 + 0.6 * fine[..., None]); M = M * (1 - b[..., None] * 0.93) + dry * b[..., None] * 0.93
    glow, lamp, ball = eye_light(d['uv'], d['p'] / up, d['n'], eyes, u.get('eye_r', 0.0062), (w, h), (W // 2, H // 2), J[I['Head'], 2] + 0.02); M = M * (1 - ball[..., None]) + (np.array([0.13, 0.075, 0.045]) * (0.45 + 0.75 * n3(P, 180, 3))[..., None] + np.array([0.26, 0.11, 0.03]) * glow[..., None]) * ball[..., None]; b, inner, hair = b * (1 - ball), inner * (1 - ball), hair * (1 - ball)
    # put the change on the full-size picture, keeping its fine detail
    det = np.clip(bc / np.maximum(big(C), 0.02), 0.4, 1.8); det = 1 + (det - 1) * (1 - big(wrap))[..., None]; bc = np.clip(big(M) * det, 0, 1)
    out = mas.copy(); g = big(lamp); bb = big(np.maximum(b, 0)); ww = big(wet); sk = big(skin * u.get('pallor', 0.8)); mm = big(mud); out[..., 0] *= 1 - np.maximum(bb, mm) ; out[..., 3] = out[..., 3] * (1 - 0.5 * mm); out[..., 3] = np.maximum(out[..., 3], sk * 0.36); out[..., 3] = out[..., 3] * (1 - bb) + (0.30 + 0.32 * big(rough)) * bb; out[..., 3] = np.maximum(out[..., 3], ww * 0.72); ib, hb, wb, eb = big(inner), big(hair), big(wrap), big(ball); out[..., 0] = np.maximum(out[..., 0], ib * (1 - big(tooth * (1 - deep))) * (1 - eb)); out[..., 3] *= 0.5 + 0.5 * big(ramp(near_, 0.10, 0.60))      # black metal: the throat must not mirror a lamp that nothing shades it from
    out[..., 3] = out[..., 3] * (1 - hb) + 0.10 * hb; out[..., 3] = out[..., 3] * (1 - wb) + 0.07 * wb; out[..., 3] = out[..., 3] * (1 - ib) + (0.10 + 0.22 * big(tooth)) * ib; out[..., 3] = out[..., 3] * (1 - eb) + 0.52 * eb
    out[..., 2] = np.maximum(out[..., 2] * (1 - ib) * (1 - eb), wb * 0.45 * (1 - eb)); out[..., 2] = np.maximum(out[..., 2], g); out[..., 1] *= (1 - 0.5 * big(sock)) * (0.45 + 0.55 * big(near_)) * (1 - ib * (0.62 + 0.36 * big(deep)))
    hgt = blur(np.clip(0.5 - dig * 0.35 + (n3(P * [1, 2.4, 1], 70, 2) - 0.5) * dig * 0.5 + rot * (fine - 0.5) * 0.25 + folds * 0.40 + hair * (lum(C) - 0.1) * 1.6, 0, 1), 1); gy, gx = np.gradient(hgt); s = 7.0; dn = np.stack([-gx * s, gy * s], -1); nx = nm * 2 - 1; nx = nx.copy(); nx[..., :2] = smooth_middle(nx[..., :2], P[..., 0], cov, 9) if spec.get('mend') and k == 1 else nx[..., :2]; nx[..., :2] += (big(np.clip(dn[..., 0] * 0.5 + 0.5, 0, 1)) * 2 - 1)[..., None] * [1, 0] + (big(np.clip(dn[..., 1] * 0.5 + 0.5, 0, 1)) * 2 - 1)[..., None] * [0, 1]; nx /= np.linalg.norm(nx, axis=-1, keepdims=True); nm = (nx * 0.5 + 0.5).astype(np.float32)
    # torn cloth: dead skin and shadow show through, thickest at cuffs and hems
    if u.get('torn'):
        t = n3(P + 21, 11, 4); low = ramp(np.minimum(np.abs(y - u.get('hem', 0.16)), np.minimum(np.linalg.norm(P - J[I['L_Hand']], axis=-1), np.linalg.norm(P - J[I['R_Hand']], axis=-1)) * 0.8), 0.22, 0.02); f = big((t + low * 0.20) * cl * u['torn'] * (y > 0.11)); hole = ramp(f, 0.695, 0.715)[..., None]; edge = (ramp(f, 0.66, 0.70)[..., None]) * (1 - hole); in_ = ramp(f, 0.70, 0.80)[..., None]; under = pal * 0.72 * (0.7 + 0.6 * big(rough))[..., None] * (0.30 + 0.70 * in_); bc = bc * (1 - hole) + under * hole; bc = bc * (1 - 0.45 * edge); out[..., 3] = out[..., 3] * (1 - hole[..., 0]) + 0.34 * hole[..., 0]; out[..., 2] = np.where((hole[..., 0] > 0.5) & (out[..., 2] < 0.55), 0, out[..., 2]); out[..., 1] *= 1 - 0.45 * hole[..., 0] * (1 - in_[..., 0])
    return bc.astype(np.float32), nm, out.astype(np.float32), al
