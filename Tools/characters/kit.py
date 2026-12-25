"""Paints the enemy's kit: worn slate cloth, black nylon, rubber, leather and plastic, each with its own colour and shine. What a spot is comes from the finished mesh (atlas.py), folds and seams from the normal map,
shade from the bake (shade.py: <bodies>/<name>_ao.npy). Skin, eyes and faces are not touched. Called by textures.py for bodies with `kit`."""
import os, numpy as np
from PIL import Image, ImageDraw
import atlas
HOME = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Characters', 'Source~', 'Bodies')
#          colour (sRGB), light and dark of the original that stays, gloss from .. to, share that counts as cloth (hue held, little mirror), worn edges, dust
PLAIN = dict(cloth=((65, 69, 74), 0.8, .05, .13, 1, 0, .55), legs=((59, 62, 66), 0.8, .05, .13, 1, 0, 1), knee=((30, 31, 33), 0.6, .18, .30, .3, .3, .5), vest=((36, 37, 39), 0.7, .11, .20, .8, .7, .35), pack=((41, 41, 41), 0.7, .11, .20, .8, .7, .35), pouch=((32, 32, 34), 0.7, .13, .24, .7, .8, .35),
             strap=((26, 26, 28), 0.5, .20, .32, .2, .7, .3), buckle=((21, 21, 22), 0.4, .42, .56, 0, .8, .1), mag=((36, 36, 35), 0.25, .32, .46, 0, .2, .2), knit=((33, 34, 38), 0.8, .03, .08, 1, 0, .1), glove=((31, 31, 33), 0.7, .16, .34, 0, .5, .3), boot=((33, 31, 30), 0.8, .24, .46, 0, .6, .7), sole=((24, 23, 22), 0.5, .10, .18, 0, 0, 1))
NONE = ('skin', 'none')
def soft(a, r):
    """Gaussian blur of numbers of any size."""
    h, w = a.shape; f = np.exp(-2 * (np.pi * r) ** 2 * (np.fft.fftfreq(h)[:, None] ** 2 + np.fft.rfftfreq(w)[None] ** 2)); return np.fft.irfft2(np.fft.rfft2(a) * f, (h, w)).astype(np.float32)
def noise3(p, size, seed):
    """Smooth noise 0..1 in space, so that a pattern runs on across seams. size: metres per blot, along x, y, z."""
    q = p / np.array(size) + 100.5; i = np.floor(q).astype(np.int64); f = (q - i).astype(np.float32); f = f * f * (3 - 2 * f); r = np.random.default_rng(seed).random((64, 64, 64), np.float32); o = 0
    for c in range(8): d = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); j = (i + d) & 63; o = o + r[j[..., 0], j[..., 1], j[..., 2]] * np.prod(np.where(d, f, 1 - f), -1)
    return o
def kinds(m, spec):
    """The name of every piece of a body that came as glb: which tile of the atlas it uses, then its place and shape."""
    W, H = spec['size']; out = []
    for i, (lo, hi, n) in enumerate(m.boxes()):
        u = m.U[m.t[m.piece == i]].reshape(-1, 2).mean(0); x, y = u[0] * W, (1 - u[1]) * H; tile = next((k for k, (a, b, w, h) in spec['atlas'].items() if a <= x < a + w and b <= y < b + h), 'none'); s = hi - lo
        k = {'mask': 'knit', 'gloves': 'glove', 'face': 'skin', 'eyes': 'skin', 'pouch': 'pouch', 'pouch.002': 'pouch', 'lambert1.003': 'mag'}.get(tile, 'none')
        if tile == 'boots': k = 'sole' if s[1] < 0.07 else 'boot'
        if tile == 'uniform': k = 'cloth' if s[0] > .8 else 'legs' if lo[1] < .3 else 'vest' if s[0] > .3 and s[1] > .15 or lo[1] > 1.44 and s[0] > .09 else 'pack' if hi[2] < -.12 and s[0] > .2 else 'buckle' if s.max() < .085 else 'pouch' if s.min() > .04 and s.max() < .28 else 'strap'
        out.append(k)
    return out
def police(who, P, W, H):
    """Rocketbox officer: one mesh for everything, so the place in the picture and on the body decide."""
    y, x = np.mgrid[0:H, 0:W]; u, v = x / 2048, y / 2048; k = np.full((H, W), 'none', 'U6'); body = (u < 1) & (v < 1); side = np.abs(u - .5) > .27; k[body] = 'vest'; k[body & side & (v < .42)] = 'cloth'; k[body & side & (v >= .40) & (v < .83)] = 'legs'
    k[body & ~side & (v > .74) & (P[..., 1] < .40)] = 'legs'; k[body & ~side & (v > .74) & (P[..., 1] < .25)] = 'boot'; k[body & (P[..., 1] < .035)] = 'sole'; k[body & (np.abs(P[..., 0]) > .56)] = 'glove'; k[body & ~side & (P[..., 1] > .40) & (P[..., 1] < .918)] = 'legs'; k[body & (np.abs(P[..., 1] - .955) < .037) & (np.abs(P[..., 0]) < .26)] = 'strap'
    k[(u >= 1) & (u < 1.5) & (v < .5)] = 'knit'; k[(u >= 1) & (u < 1.75) & (v >= .5) & (v < .875)] = 'pouch'; k[(u >= 1) & (v >= .5) & (v < .875) & (P[..., 1] > 1.5)] = 'buckle'; k[(u >= 1.75) & (v >= .5) & (v < .75)] = 'mag'; return np.where(who >= 0, k, 'none')
def paint(name, spec, bodies, bc, nm, mas):
    from textures import lum, noise, ramp
    H, W = bc.shape[:2]; m = atlas.Mesh(f'{HOME}/{name}.hsb'); XY = np.stack([m.U[:, 0] * W, (1 - m.U[:, 1]) * H], -1); who, (P, N) = atlas.fill(XY, m.P[:, 2] * 0, m.t, W, H, m.P, m.N); on = who >= 0; flat = nm * 2 - 1; flat[~on] = 0
    who, (P, N, v) = atlas.grow(who, P, N, flat, px=12); on = who >= 0; rec = {**PLAIN, **spec['kit']}
    kind = police(who, P, W, H) if spec['kind'] == 'rocketbox' else np.where(on, np.array(kinds(m, spec))[m.piece[who]], 'none'); old = lum(bc); red = bc[..., 0] - bc[..., 2]
    if spec['kind'] == 'rocketbox': kind[red > .07] = 'skin'
    else: x, y, w, h = spec['atlas']['uniform']; pad = np.zeros((H, W), bool); pad[y:y+h, x:x+w] = np.asarray(Image.fromarray(np.uint8(knees(spec) * 255)).resize((w, h), Image.BILINEAR)) > 127; kind[pad & (kind == 'legs')] = 'knee'; r = soft((kind == 'knee').astype(np.float32), 2.2); nm = emboss(nm, r * (3.0 + .5 * np.sin(np.mgrid[0:H, 0:W][0] * (2 * np.pi / 17))))
    def ridge(r): d = (np.gradient(soft(v[..., 0], r), axis=1) - np.gradient(soft(v[..., 1], r), axis=0)); return np.clip(d / (2.2 * np.std(d[on]) + 1e-6), -1, 1)
    fine, fold, big = ridge(1.3), ridge(5), ridge(16); ao = np.asarray(Image.fromarray(np.load(f'{bodies}/{name}_ao.npy')).resize((W, H), Image.BICUBIC)).astype(np.float32) / 255; ao = np.where(on, np.clip(soft(np.where(on, ao, .6), 1.5), 0, 1), 1)
    pic = Image.new('L', (W, H)); d = ImageDraw.Draw(pic)
    thin = {i for i in range(m.piece.max() + 1) if np.ptp(XY[m.t[m.piece == i]].reshape(-1, 2), 0).min() < 16}      # pieces that sit on a sliver of the picture would be nothing but edge
    for i, a, b in atlas.edges(m):
        if m.piece[i] not in thin: d.line([(a[0] * W, (1 - a[1]) * H), (b[0] * W, (1 - b[1]) * H)], fill=255, width=4)
    edge = np.clip(soft(np.asarray(pic).astype(np.float32) / 255, 1.8) * 1.6, 0, 1); rough = noise(H, W, 60, 21, 4); cloudy = noise3(P, (.16, .20, .16), 5); spots = noise3(P, (.035, .05, .035), 6); up = np.clip(N[..., 1], 0, 1)
    low = ramp(-P[..., 1], -.52, -.06); knee = np.exp(-((P[..., 1] - .50) / .09) ** 2) * ramp(N[..., 2], .1, .8); elbow = np.exp(-(((np.abs(P[..., 0]) - .38) / .07) ** 2)) * ramp(-N[..., 2], -.2, .7); seat = np.exp(-((P[..., 1] - .86) / .08) ** 2) * ramp(-N[..., 2], .2, .9); dusty = np.clip(low * .75 + knee * .7 + elbow * .5 + seat * .5 + up * .12, 0, 1) * ramp(spots * .5 + cloudy * .3 + rough * .35, .32, .75)
    if 'iris' in spec['kit']: x, y, w, h = spec['atlas']['eyes']; e = bc[y:y+h, x:x+w]; k = ramp(e[..., 2] - e[..., 0], .02, .10)[..., None]; e[:] = e * (1 - k) + lum(e)[..., None] * np.array(spec['kit']['iris'], np.float32) * k
    camo = camouflage(P, bc, kind, spec['kit'].get('camo'))
    for k in set(np.unique(kind)) - set(NONE):
        q = kind == k; to, keep, lo, hi, cloth, worn, dust = rec[k]; l = np.maximum(old[q], .01); shade = np.clip((l / np.median(l)) ** keep, .5, 1.9); soft_ = k in ('cloth', 'legs', 'knit', 'vest', 'pack'); amp = 1 if soft_ else .7
        c = np.array(to, np.float32)[None] / 255 * (shade[:, None] if not (camo is not None and k in ('cloth', 'legs')) else 1); c = camo[q] if camo is not None and k in ('cloth', 'legs') else c
        light = np.exp(amp * (.08 * fine[q] + .15 * fold[q] + .09 * big[q]) + .16 * (cloudy[q] - .5) + (.12 * up[q] if soft_ else 0)) * (.62 + .38 * ao[q]); c = c * light[:, None]
        w = (edge[q] * ramp(rough[q], .35, .7) * worn)[:, None]; c = c + (np.array([.36, .355, .35]) - c) * w * .55
        s = np.clip(dusty[q] * dust * (.55 + .45 * np.clip(.5 - fold[q] * .5 + up[q] * .4, 0, 1)), 0, 1)[:, None] * .32; c = c * (1 - s) + np.array([.37, .35, .32]) * s
        g = mas[..., 3][q]; a, b = np.percentile(g, (5, 95)); t = np.clip((g - a) / max(b - a, 1e-3), 0, 1) * .5 + .25 + .25 * rough[q]; gloss = (lo + (hi - lo) * t) * (1 - .5 * s[:, 0]) + .10 * w[:, 0] * (0 if soft_ else 1)
        bc[q] = np.clip(c, 0, 1); mas[q] = np.stack([np.where(k in ('mag',), .35, 0) * np.ones(q.sum()), np.clip(np.minimum(mas[..., 1][q], 1) * (.25 + .75 * ao[q]), 0, 1), np.full(q.sum(), .45 * cloth), gloss], -1)
    return bc, nm, mas
def knees(spec):
    """The two reinforced patches on the trousers of the glb bodies (they are lighter in the picture the bodies came with)."""
    pic = Image.new('L', (1024, 1024)); d = ImageDraw.Draw(pic); d.rounded_rectangle((170, 746, 262, 876), 26, fill=255); d.rounded_rectangle((303, 767, 382, 902), 24, fill=255); return np.asarray(pic).astype(np.float32) / 255
def emboss(nm, height):
    v = nm * 2 - 1; gy, gx = np.gradient(height); v[..., 0] -= gx; v[..., 1] += gy; return v / np.linalg.norm(v, axis=-1, keepdims=True) * .5 + .5
def camouflage(P, bc, kind, how):
    if how is None: return None
    if how[0] == 'print':      # the printed pattern of the original in new colours: dark, middle, light
        from textures import lum, ramp
        q = np.isin(kind, ('cloth', 'legs')); l = lum(bc); a, b, c = (np.array(x, np.float32) / 255 for x in how[1:]); lo, mid, hi = np.percentile(l[q], (8, 50, 97)); t = ramp(l, lo, mid)[..., None]; u = ramp(l, mid + (hi - mid) * .35, hi - (hi - mid) * .25)[..., None]; return (a * (1 - t) + b * t) * (1 - u) + c * u
    a, b, c, d = (np.array(x, np.float32) / 255 for x in how[1:]); warp = noise3(P, (.05, .05, .05), 11)[..., None] * .05 + noise3(P, (.013, .010, .013), 12)[..., None] * .010; Q = P + warp; blot = lambda s, n, cut: np.clip((noise3(Q, s, n) - cut) * 28 + .5, 0, 1)[..., None]      # brush strokes: long sideways, short up and down
    o = np.broadcast_to(a, P.shape).copy(); k = blot((.15, .060, .15), 31, .52); o = o * (1 - k) + b * k; k = blot((.13, .045, .13), 32, .61); o = o * (1 - k) + c * k; k = blot((.085, .024, .085), 33, .71); return o * (1 - k) + d * k
