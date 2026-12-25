"""Extended magazines, made from each gun's own: a slice of the body is repeated and the floor plate moves down, so ribs, scratches and colour carry on. Run with Blender:
  Blender -b --factory-startup --disable-autoexec -P Tools/weapons/mags.py        writes Assets/Game/Weapons/Models/gear/SM_mags.fbx ({gun}_LOD0, _LOD1, in the gun's own space, for the gun's own material)
build.py takes the same magazine for the far world model. Metres, axes as in guns.py; heights run along the magazine, up from the middle of its floor plate."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np

# floor: y, z of the middle of the floor plate; lean: degrees the lower end leans forward; the slice between low and high is repeated `times`. bend: the magazine is an arc, radius in metres.
CUT = {
    'carbine': dict(part='gun_clip', floor=(-.1492, -.0499), lean=16.3, low=.010, high=.033, times=2), 'smg9': dict(part='gun_mag', floor=(-.189, -.1125), lean=0, low=.012, high=.060, times=1),
    'ak': dict(part='gun_mag', floor=(-.2059, -.0938), lean=30.8, low=.012, high=.040, times=2, bend=True), 'smg45': dict(part='gun_clip', floor=(-.2536, -.1101), lean=12.9, low=.012, high=.057, times=1),
    'lmg': dict(part='gun_mag', floor=(-.2206, .0022), lean=0, low=.047, high=.065, times=2), 'longbow': dict(part='gun_mag', floor=(-.0414, -.0305), lean=0, low=.014, high=.050, times=1),
    'warden': dict(part='gun_clip', floor=(-.1441, .0124), lean=0, low=.015, high=.049, times=1), 'reaper': dict(part='gun_mag', floor=(.1157, -.0621), lean=0, low=.012, high=.056, times=1),
    'p9': dict(part='gun_clip', floor=(-.085, -.0303), lean=-20, low=.010, high=.048, times=1),
}

class Long:
    """The same shape as rig.Mesh: triangles that share no corners."""
    def __init__(s, name, mat, corners): n = len(corners); s.name, s.mat, s.co, s.tris, s.uv, s.nor, s.weights = name, mat, corners[..., :3].reshape(-1, 3), np.arange(n * 3).reshape(-1, 3), corners[..., 3:5], corners[..., 5:8], []

def clip(tri, point, normal):
    """The part of the triangles on the side the normal points to; what lies on the plane is cut there."""
    out = []; d = (tri[..., :3] - point) @ normal
    for t, h in zip(tri, d):
        if (h >= 0).all(): out.append(t); continue
        if (h <= 0).all(): continue
        p = []
        for i in range(3):
            a, b, u, v = t[i], t[(i + 1) % 3], h[i], h[(i + 1) % 3]
            if u >= 0: p.append(a)
            if u * v < 0: p.append(a + (b - a) * (u / (u - v)))
        out += [np.stack((p[0], p[i], p[i + 1])) for i in range(1, len(p) - 1)]
    return np.array(out).reshape(-1, 3, 8)

def turn(tri, angle, about):
    """Turned about the x axis through a point (y, z)."""
    c, s = math.cos(angle), math.sin(angle); R = np.array([[1, 0, 0], [0, c, -s], [0, s, c]]); o = np.array([0, *about]); q = tri.copy(); q[..., :3] = (tri[..., :3] - o) @ R.T + o; q[..., 5:8] = tri[..., 5:8] @ R.T; return q

def centre(co, tris, floor):
    """Middle of the circle a bent magazine follows: fitted to its rear and front edge."""
    rows = []
    for z in np.linspace(floor[1] + .035, floor[1] + .13, 9):
        y = [a[1] + (b[1] - a[1]) * (z - a[2]) / (b[2] - a[2]) for t in co[tris] for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])) if (a[2] - z) * (b[2] - z) < 0]; rows += [(max(y), z, 1, 0), (min(y), z, 0, 1)]
    r = np.array(rows); x = np.linalg.lstsq(np.stack([2 * r[:, 0], 2 * r[:, 1], r[:, 2], r[:, 3]], 1), (r[:, :2] ** 2).sum(1), rcond=None)[0]; return x[:2]

def longer(gun, meshes):
    k = CUT[gun]; m = next(x for x in meshes if x.name == k['part']); tri = np.concatenate([m.co[m.tris], m.uv, m.nor], -1); a = math.radians(k['lean']); floor = np.array([0, *k['floor']])
    if k.get('bend'):
        c = centre(m.co, m.tris, k['floor']); mid = floor[1:] - c; radius = np.linalg.norm(mid); at = lambda h: (lambda t: (np.array([0, *(c + radius * np.array([math.cos(t), math.sin(t)]))]), np.array([0, -math.sin(t), math.cos(t)])))(math.atan2(mid[1], mid[0]) + sign * h / radius)
        sign = 1 if np.dot([-mid[1], mid[0]], [math.sin(a), math.cos(a)]) > 0 else -1; step = sign * (k['high'] - k['low']) / radius; move = lambda t, i: turn(t, -step * i, c); up = lambda h: (at(h)[0], at(h)[1] * sign)
    else:
        way = np.array([0, math.sin(a), math.cos(a)]); up = lambda h: (floor + way * h, way); step = k['high'] - k['low']
        def move(t, i): q = t.copy(); q[..., :3] -= way * step * i; return q
    (p, n), (q, w) = up(k['low']), up(k['high']); body, foot = clip(tri, p, n), clip(tri, p, -n); part = clip(body, q, -w); return Long(m.name, m.mat, np.concatenate([body] + [move(part, i) for i in range(1, k['times'] + 1)] + [move(foot, k['times'])]))

if __name__ == '__main__':
    import build, rig, scene
    from guns import G
    made = []
    for gun in CUT: r = rig.load(G[gun]['uid'], still=True); m = longer(gun, r.meshes); lo = m.co.min(0); print(f'[HS] {gun}: magazine {len(m.tris)} triangles, now down to {1000 * lo[2]:.0f} mm, forward to {-1000 * lo[1]:.0f}'); made.append((gun, m))
    scene.reset(); objs = []
    for gun, m in made:
        for lod, ratio in enumerate((1, .4)): o = scene.mesh(f'{gun}_LOD{lod}', 'Gun', m.co, m.tris, m.uv, m.nor, []); scene.reduce(o, ratio); objs.append(o)
    os.makedirs(f'{build.OUT}/gear', exist_ok=True); scene.fbx(f'{build.OUT}/gear/SM_mags.fbx', objs, False)
