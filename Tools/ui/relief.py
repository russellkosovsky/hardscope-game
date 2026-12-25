"""Turns flat masks into small pieces of struck metal and enamel: height field -> normals -> studio reflections, grime and wear."""
import numpy as np
from PIL import Image
from scipy import ndimage as nd

def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def blur(a, r): return nd.gaussian_filter(a, r)
def noise(n, scale, seed, stretch=(1, 1)):
    r = np.random.default_rng(seed).standard_normal((n, n)).astype(np.float32); a = nd.gaussian_filter(r, (scale * stretch[0], scale * stretch[1]), mode='wrap'); return a / (a.std() + 1e-6)
def bevel(mask, width, n):
    """0..1 height with a rounded shoulder of the given width (in 0..100 units) inside the mask."""
    d = nd.distance_transform_edt(mask > 0.5) / (n / 100); return np.sin(np.clip(d / width, 0, 1) * np.pi / 2) * (mask > 0.5)

def env(rx, ry, rz, rough):
    """Reflection of a dark studio: a big softbox above left, a strip on the right, a low bounce. rough widens the lights."""
    def lobe(x, y, z, sharp, power): l = np.array([x, y, z]) / np.linalg.norm([x, y, z]); d = rx * l[0] + ry * l[1] + rz * l[2]; k = sharp * (1 - 0.86 * rough); return power * (1 - 0.45 * rough) * np.exp(k * (d - 1))
    e = 0.10 + 0.22 * smooth(-ry, -0.9, 0.9)
    e = e + lobe(-0.50, -0.72, 0.62, 12, 2.5) + lobe(0.85, -0.10, 0.45, 26, 1.1) + lobe(0.1, 0.9, 0.35, 12, 0.30) + lobe(-0.12, -0.30, 1, 16, 0.42)
    return e

METALS = {  # linear reflectance, roughness
    'steel': ((0.62, 0.63, 0.62), 0.34), 'dark': ((0.105, 0.110, 0.112), 0.50), 'gun': ((0.27, 0.28, 0.285), 0.40), 'black': ((0.030, 0.032, 0.033), 0.62), 'brass': ((0.83, 0.56, 0.25), 0.33), 'amber': ((1.0, 0.60, 0.13), 0.30), 'copper': ((0.80, 0.42, 0.26), 0.36), 'rust': ((0.16, 0.055, 0.022), 0.95),
}

def shade(height, layers, seed=1, relief=1.0, wear=0.5, alpha=None, grime=0.75):
    """layers: list of (mask, material) painted in order. material is a METALS key, or ('enamel', (r,g,b)) in linear light."""
    n = height.shape[0]; px = n / 100
    dome = -0.0011 * ((np.mgrid[0:n, 0:n][0] / px - 50) ** 2 + (np.mgrid[0:n, 0:n][1] / px - 50) ** 2) * px
    h = height * px * relief + dome + noise(n, 0.7, seed) * 0.03 * px * wear * 0.35 + noise(n, 7, seed + 1) * 0.035 * px * wear
    scr = noise(n, 1.0, seed + 2, (0.45, 26)); scr = np.clip(scr - 2.0, 0, 2) * 0.10 * wear; ang = 23 + seed * 17 % 60; h = h - nd.rotate(scr, ang, reshape=False, order=1, mode='wrap') * px * 0.35
    gy, gx = np.gradient(h); nz = 1 / np.sqrt(gx * gx + gy * gy + 1); nx, ny = -gx * nz, -gy * nz
    rx, ry, rz = 2 * nz * nx, 2 * nz * ny, 2 * nz * nz - 1
    base = np.zeros((n, n, 3), np.float32); rough = np.full((n, n), 0.5, np.float32); enamel = np.zeros((n, n), np.float32)
    for m, mat in layers:
        m = np.clip(m, 0, 1)[..., None]
        if isinstance(mat, tuple): c, r, e = np.array(mat[1]), 0.16, 1.0
        else: c, r, e = np.array(METALS[mat][0]), METALS[mat][1], 0.0
        base = base * (1 - m) + c * m; rough = rough * (1 - m[..., 0]) + r * m[..., 0]; enamel = enamel * (1 - m[..., 0]) + e * m[..., 0]
    rough = np.clip(rough + 0.07 * noise(n, 3, seed + 3) * wear, 0.12, 1)
    cav = np.clip((blur(h, 2.6 * px) - h) / (1.6 * px), 0, 1); edge = np.clip((h - blur(h, 1.1 * px)) / (0.55 * px), 0, 1)
    occ = 1 - grime * cav
    light = env(rx, ry, rz, rough); diff = 0.30 + 0.85 * np.clip(-0.45 * nx - 0.62 * ny + 0.64 * nz, 0, 1)
    metal = base * light[..., None] * (1 + 0.55 * edge[..., None]); fres = 0.045 + 0.5 * (1 - nz) ** 3
    paint = base * diff[..., None] + (fres * env(rx, ry, rz, 0.05) * 1.1)[..., None]
    e = enamel[..., None]; c = (metal * (1 - e) + paint * e) * occ[..., None]
    c = c * (1.02 - 0.16 * np.linspace(0, 1, n)[:, None, None]); c = c / (1 + 0.32 * c) * 1.22
    srgb = np.where(c <= 0.0031308, 12.92 * c, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - 0.055)
    a = alpha if alpha is not None else np.ones((n, n)); out = np.dstack([np.clip(srgb, 0, 1), np.clip(a, 0, 1)])
    return Image.fromarray(np.uint8(out * 255 + 0.5), 'RGBA')

def finish(im, size):
    """Downsample with premultiplied alpha so edges stay clean."""
    a = np.asarray(im, np.float32) / 255; p = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]]); k = im.width // size
    q = p.reshape(size, k, size, k, 4).mean((1, 3)); rgb = np.where(q[..., 3:] > 1e-4, q[..., :3] / np.maximum(q[..., 3:], 1e-4), 0)
    # bleed colour outwards so bilinear filtering never picks up black
    al = q[..., 3]; idx = nd.distance_transform_edt(al < 0.02, return_distances=False, return_indices=True); rgb = rgb[idx[0], idx[1]]
    return Image.fromarray(np.uint8(np.dstack([rgb, al]) * 255 + 0.5), 'RGBA')
