"""Marquee outlines shared by the sign painter and the modeller. Points in a 2:1 box, x -1..1, y -0.5..0.5, counter-clockwise."""
import math
def arc(cx, cy, r, a0, a1, n): return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
def _deadeye():
    """An open eye: two lids that meet in points."""
    r = (0.98 ** 2 + 0.47 ** 2) / (2 * 0.47); a = math.degrees(math.asin(0.98 / r)); return arc(0, 0.47 - r, r, 90 - a, 90 + a, 28)[:-1] + arc(0, r - 0.47, r, 270 - a, 270 + a, 28)[:-1]
SHAPES = {
    'ironhide': [(-0.96, -0.3), (-0.8, -0.46), (0.8, -0.46), (0.96, -0.3), (0.96, 0.24), (0.74, 0.36), (0.3, 0.38), (0, 0.49), (-0.3, 0.38), (-0.74, 0.36), (-0.96, 0.24)],
    'quickhands': [(0.97 * math.cos(math.tau * i / 48), 0.48 * math.sin(math.tau * i / 48)) for i in range(48)],
    'hairtrigger': [(-0.98, 0), (-0.72, -0.44), (0.72, -0.44), (0.98, 0), (0.72, 0.44), (-0.72, 0.44)],
    'secondwind': arc(0.52, 0, 0.45, -90, 90, 20) + arc(-0.52, 0, 0.45, 90, 270, 20),
    'fleetfoot': [(-0.98, -0.42), (0.6, -0.42), (0.98, 0.44), (-0.52, 0.44), (-0.6, 0.24), (-0.76, 0.22), (-0.8, 0.02), (-0.92, 0), (-0.95, -0.2)],
    'deadeye': _deadeye(),
}
ORDER = ['ironhide', 'quickhands', 'hairtrigger', 'secondwind', 'fleetfoot', 'deadeye']
S = 2048
# pixel boxes (x0, y0, x1, y1), y down
RECTS = {**{k: (i % 2 * 1024, i // 2 * 512, i % 2 * 1024 + 1024, i // 2 * 512 + 512) for i, k in enumerate(ORDER)}, **{'label_' + k: (i * 256, 1536, i * 256 + 256, 2048) for i, k in enumerate(ORDER)},
    'rules': (1536, 1536, 2048, 1746), 'breaker': (1536, 1746, 2048, 1890), 'forge': (1536, 1890, 2048, 2048)}
