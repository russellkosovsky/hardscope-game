"""The waiter's black waistcoat becomes a white jacket, like his sleeves: folds, dirt and blood stay. Works on the finished picture (T_Dead_Waiter_BC.jpg), so nothing has to be painted anew; run it once after textures.py has made that picture.
  python white_jacket.py"""
import os, numpy as np
from PIL import Image
from scipy import ndimage as nd
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Game/Characters/Bodies/Dead_Waiter/T_Dead_Waiter_BC.jpg'); im = np.asarray(Image.open(P).convert('RGB')).astype(float) / 255; a = im[:2048, :2048]; S = 2048
lin = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4); lum = lin @ [0.2126, 0.7152, 0.0722]; yy, xx = np.mgrid[0:S, 0:S] / S
if lum[int(0.7 * S):int(0.78 * S), int(0.60 * S):int(0.66 * S)].mean() > 0.2: raise SystemExit('he wears it already')
where = ((xx > 0.283) & (xx < 0.722) & (yy > 0.066) & (yy < 0.852)).astype(float)
# the shoes and the padding beside them are not his; white strips and the shirt in the opening are white already
dark = np.clip((0.16 - nd.gaussian_filter(lum, 1.5)) / 0.06, 0, 1); blood = np.clip((lin[..., 0] - np.maximum(lin[..., 1], lin[..., 2]) * 1.35 - 0.006) * 34, 0, 1); shirt = ((np.abs(xx - 0.5) < 0.075 * np.clip((0.70 - yy) / 0.13, 0, 1)) & (yy > 0.545)).astype(float); shirt = nd.gaussian_filter(shirt, 3)
m = nd.gaussian_filter(where, 1.2) * dark * (1 - shirt); near = nd.gaussian_filter(lum, 46) + 1e-4; fold = np.clip(lum / near, 0.25, 1.9)
rng = np.random.default_rng(4); blot = sum(nd.zoom(rng.random((n, n)), S / n, order=3)[:S, :S] * w for n, w in ((9, 0.6), (23, 0.3), (60, 0.1))); blot = np.clip((blot - 0.50) * 3.2, 0, 1)[..., None]; cloth = np.array([0.66, 0.64, 0.58]) * (0.46 + 0.54 * fold ** 0.8)[..., None]; cloth = cloth * (1 - 0.42 * blot * np.array([0.7, 0.9, 1.2])); hem = np.clip((yy - 0.79) / 0.06, 0, 1)[..., None] * 0.35; cloth *= 1 - hem
red = np.clip(lin * 1.7, 0, 1) * [1.0, 0.75, 0.75]; new = cloth * (1 - blood[..., None]) + (red * 0.85 + cloth * [0.15, 0.03, 0.03]) * blood[..., None]; out = lin * (1 - m[..., None]) + new * m[..., None]
# five brass buttons where his small dark ones are
for y in (0.622, 0.657, 0.692, 0.727, 0.762): d = np.hypot(xx - 0.5535, yy - y) * S; b = np.clip((9.5 - d) / 1.5, 0, 1)[..., None]; out = out * (1 - b) + np.array([0.42, 0.29, 0.10]) * (0.6 + 0.7 * np.clip((4 - d) / 6 + 0.5, 0, 1))[..., None] * b
srgb = np.where(out <= 0.0031308, out * 12.92, 1.055 * np.clip(out, 1e-6, 1) ** (1 / 2.4) - 0.055); full = im.copy(); full[:2048, :2048] = srgb; Image.fromarray((np.clip(full, 0, 1) * 255 + 0.5).astype('u1')).save(P, quality=93); print('white', os.path.normpath(P))
