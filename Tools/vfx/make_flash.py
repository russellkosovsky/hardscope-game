#!/usr/bin/env python3
"""Draws the muzzle flashes, our own art, no source pictures: T_FxFlash, one channel of heat (1 = white-hot gas at the bore, 0 = nothing), 4 x 4 cells of 512.
  <venv>/bin/python -I Tools/vfx/make_flash.py      about half a minute, always the same result
Row 0 cage: pointed petals from the slots of a flash hider. Row 1 short: small ragged burst of a bare barrel. Row 2, cells 0-1 brake: two fans out of the sides of a muzzle brake. Row 2, cells 2-3 ball: shotgun.
Row 3 tongue: seen from the side, bore at the bottom, going up. Hardscope/Fx/Flash turns heat into colour."""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
N, SS = 512, 2; M = N * SS
Y, X = np.mgrid[0:M, 0:M].astype(np.float32); X = (X + 0.5) / M * 2 - 1; Y = 1 - (Y + 0.5) / M * 2; R = np.hypot(X, Y); T = np.arctan2(Y, X)

class Field:
    """Smooth random values, sampled anywhere, about -1 to 1."""
    def __init__(s, rng, size=256, blur=1.0): a = nd.gaussian_filter(rng.standard_normal((size, size)), blur, mode='wrap').astype(np.float32); s.a = a / a.std() * 0.6; s.n = size
    def __call__(s, u, v): return nd.map_coordinates(s.a, [np.mod(v * 8, s.n), np.mod(u * 8, s.n)], order=1, mode='grid-wrap')

def warp(rng, x, y, amount, scale):
    """Gas does not go straight: the further out, the more it curls."""
    a, b, c = Field(rng), Field(rng), Field(rng); r = np.hypot(x, y); k = amount * np.clip(r * 1.6, 0, 1)
    dx = a(x * scale, y * scale) + 0.5 * a(x * scale * 2.3 + 3, y * scale * 2.3) + 0.25 * c(x * scale * 5, y * scale * 5); dy = b(x * scale, y * scale) + 0.5 * b(x * scale * 2.3, y * scale * 2.3 + 5) + 0.25 * c(x * scale * 5 + 9, y * scale * 5); return x + dx * k, y + dy * k

def jet(rng, x, y, angle, length, width, sharp=1.0):
    """One tongue of gas from the middle outwards: narrow at the bore, widest a third of the way, drawn out to a point, combed into threads along its way."""
    c, s = np.cos(angle), np.sin(angle); u = x * c + y * s; v = -x * s + y * c; f, g = Field(rng), Field(rng, blur=0.8); k = u / length
    v = v + width * 0.55 * np.clip(k, 0, 1) * f(u * 3.0 / length, v * 0.8 / width)
    w = width * (0.22 + 2.3 * np.clip(k, 0, 1) ** 0.8) * np.clip(1 - k, 0, 1) ** (1.05 * sharp) + 1e-4
    threads = 0.5 + 0.5 * g(v / width * 1.7, k * 0.75); long = k + 0.20 * g(v / width * 2.6 + 7, 0 * k)   # some threads reach further than others
    h = np.exp(-np.abs(v / w) ** 2.0) * np.clip(1.06 - long, 0, 1) ** 1.05 * np.clip(u / 0.02 + 1, 0, 1); return np.clip(h * (0.58 + 0.55 * np.clip(threads, 0, 1)), 0, 1)

def blend(*hs):
    o = np.ones_like(X)
    for h in hs: o *= 1 - np.clip(h, 0, 1)
    return 1 - o
def core(x, y, r, ragged, rng):
    f = Field(rng); t = np.arctan2(y, x); edge = r * (1 + ragged * (f(np.cos(t) * 2.1 + 4, np.sin(t) * 2.1) + 0.6 * f(np.cos(t) * 6, np.sin(t) * 6 + 3))); return np.exp(-(np.hypot(x, y) / np.maximum(edge, 0.01)) ** 2.6)
def threads(rng, x, y, count, near, far, thin, bright):
    """Burning grains flung out: hair-thin straight lines."""
    o = np.zeros_like(x)
    for _ in range(count):
        a = rng.uniform(0, 2 * np.pi); c, s = np.cos(a), np.sin(a); u = x * c + y * s; v = np.abs(-x * s + y * c); l0 = rng.uniform(near, (near + far) / 2); l1 = rng.uniform(l0 + 0.08, far); k = (u - l0) / (l1 - l0)
        o = np.maximum(o, np.exp(-(v / (thin * rng.uniform(0.6, 1.3))) ** 2) * np.clip(k * 6, 0, 1) * np.clip(1 - k, 0, 1) ** 0.7 * bright * rng.uniform(0.5, 1))
    return o

def cage(rng):
    x, y = warp(rng, X, Y, 0.035, 1.0); up = np.pi / 2; js = []
    for a, l, w in ((up, 0.86, 0.105), (up + 1.13, 0.80, 0.10), (up - 1.13, 0.80, 0.10), (up + 2.25, 0.62, 0.085), (up - 2.25, 0.62, 0.085)): js.append(jet(rng, x, y, a + rng.normal(0, 0.13), l * rng.uniform(0.62, 1.05), w * rng.uniform(0.8, 1.2)))
    for _ in range(5): js.append(0.75 * jet(rng, x, y, rng.uniform(0, 2 * np.pi), rng.uniform(0.24, 0.42), rng.uniform(0.03, 0.05)))
    return blend(*js, core(x, y, 0.135, 0.16, rng), 0.42 * core(x, y, 0.24, 0.25, rng), threads(rng, X, Y, 9, 0.30, 0.90, 0.0035, 0.45))
def short(rng):
    x, y = warp(rng, X, Y, 0.05, 1.3); n = rng.integers(6, 9); a0 = rng.uniform(0, 2 * np.pi)
    js = [jet(rng, x, y, a0 + i * 2 * np.pi / n + rng.normal(0, 0.16), rng.uniform(0.40, 0.90), rng.uniform(0.055, 0.095)) for i in range(n)]
    return blend(*js, core(x, y, 0.18, 0.20, rng), 0.45 * core(x, y, 0.34, 0.28, rng), threads(rng, X, Y, 7, 0.35, 0.92, 0.004, 0.45))
def brake(rng):
    x, y = warp(rng, X, Y, 0.035, 1.0); js = []
    for side in (0, np.pi):
        for a, l, w in ((0.0, 0.93, 0.105), (0.30, 0.78, 0.085), (-0.27, 0.74, 0.08)): js.append(jet(rng, x, y, side + (a if side == 0 else -a) + rng.normal(0, 0.05), l * rng.uniform(0.84, 1.03), w * rng.uniform(0.85, 1.15)))
    js.append(0.8 * jet(rng, x, y, np.pi / 2 + rng.normal(0, 0.15), rng.uniform(0.34, 0.46), 0.07)); js.append(0.7 * jet(rng, x, y, -np.pi / 2 + rng.normal(0, 0.2), rng.uniform(0.24, 0.34), 0.06))
    return blend(*js, core(x, y * 1.15, 0.14, 0.14, rng), 0.42 * core(x * 0.7, y * 1.2, 0.26, 0.25, rng), threads(rng, X, Y, 12, 0.35, 0.95, 0.003, 0.45))
def ball(rng):
    x, y = warp(rng, X, Y, 0.075, 1.4); n = 17; js = [jet(rng, x, y, i * 2 * np.pi / n + rng.normal(0, 0.15), rng.uniform(0.50, 0.92), rng.uniform(0.055, 0.105)) for i in range(n)]
    f = Field(rng, blur=1.3); cells = np.clip(0.62 + 0.55 * f(x * 2.4, y * 2.4) + 0.25 * f(x * 6, y * 6 + 2), 0, 1)
    return blend(0.92 * blend(*js), 0.60 * core(x, y, 0.55, 0.22, rng) * cells, core(x, y, 0.20, 0.22, rng), threads(rng, X, Y, 22, 0.40, 0.97, 0.0035, 0.6))
def tongue(rng):
    # The bore sits at the bottom edge; the cell is as long as the flame.
    x = X * 1.0; y = (Y + 0.96) / 1.9; wx, wy = warp(rng, x, y, 0.045, 1.2); up = np.pi / 2; js = [jet(rng, wx, wy, up + rng.normal(0, 0.03), rng.uniform(0.86, 0.98), rng.uniform(0.115, 0.15))]
    for side in (-1, 1): js.append(jet(rng, wx, wy, up + side * rng.uniform(0.16, 0.34), rng.uniform(0.48, 0.78), rng.uniform(0.06, 0.09)))
    for _ in range(4): js.append(0.7 * jet(rng, wx, wy, up + rng.uniform(-0.65, 0.65), rng.uniform(0.2, 0.42), 0.045))
    t = np.zeros_like(X)
    for _ in range(9):
        a = up + rng.uniform(-0.32, 0.32); u = x * np.cos(a) + y * np.sin(a); v = np.abs(-x * np.sin(a) + y * np.cos(a)); l0 = rng.uniform(0.3, 0.6); l1 = rng.uniform(l0 + 0.1, 0.99); k = (u - l0) / (l1 - l0); t = np.maximum(t, np.exp(-(v / 0.0035) ** 2) * np.clip(k * 6, 0, 1) * np.clip(1 - k, 0, 1) ** 0.7 * rng.uniform(0.25, 0.5))
    return blend(*js, core(wx, (wy - 0.075) * 0.6, 0.062, 0.12, rng), t) * np.clip((wy + 0.005) / 0.05, 0, 1)

def rim(a):
    """Nothing touches the border of its cell."""
    d = np.minimum(np.minimum(X + 1, 1 - X), np.minimum(Y + 1, 1 - Y)); return a * np.clip(d / 0.05, 0, 1)
def small(a): return a.reshape(N, SS, N, SS).mean((1, 3))
def main():
    rows = [[cage] * 4, [short] * 4, [brake, brake, ball, ball], [tongue] * 4]; seeds = [[11, 12, 13, 14], [21, 22, 23, 24], [31, 32, 41, 42], [51, 52, 53, 54]]
    sheet = np.vstack([np.hstack([small(rim(f(np.random.default_rng(s)))) for f, s in zip(r, q)]) for r, q in zip(rows, seeds)]); sheet = np.clip(sheet, 0, 1)
    Image.fromarray((np.sqrt(sheet) * 255 + 0.5).astype(np.uint8), 'L').save(os.path.join(ROOT, 'Assets/Game/Vfx/Textures/T_FxFlash.png'), optimize=True); print('T_FxFlash', sheet.shape, sheet.mean())   # square root: more steps for the faint edges
    return sheet
if __name__ == '__main__': main()
