"""Tiling painted steel, galvanised steel, grating and signs for DRYDOCK. $VENV/python Tools/maps/drydock/surfaces.py [Name ...]  -> Assets/Game/Maps/Drydock/Surfaces/<Name>"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from weather import *
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')); DIR = ROOT + '/Assets/Game/Maps/Drydock/Surfaces'; want = sys.argv[1:]
def put(name, bc, mas, h, metres, ppm, surface='Metal', n=1.0, png=False):
    d = f'{DIR}/{name}'; os.makedirs(d, exist_ok=True); save(f'{d}/T_{name}', bc, mas, h, ppm, True, nstrength=n); json.dump(dict(name=name, surface=surface, metres=metres, normal=1.0, height=False, source='made here from polyhaven:rusty_metal_02, rusty_metal_04, rust_coarse_01'), open(f'{d}/surface.json', 'w'), indent=1); print('ok', name, flush=True)
def steel(name, paint, seed, wear, grime=0.5, scratches=20):
    if want and name not in want: return
    p = Panel(1024, 1024, 512, paint, seed, wear, None, edge=False, streak=0, grime=grime, wrap=True).scratches(scratches, 0.02, 0.98, 0.2)
    if name.startswith('Hull'):  # plating: weld beads round every 2 x 1 m plate, plates dished between frames, rust starting at the welds
        y, x = np.mgrid[0:1024, 0:1024] / 512; dv = np.minimum(np.abs(y % 1 - .5), 9); bead = np.exp(-((dv) / .010) ** 2) + np.exp(-((np.minimum(x, 2 - x)) / .010) ** 2); p.height += .0045 * bead - .006 * np.abs(np.sin(np.pi * x / .667)) ** .7; near = np.exp(-(dv / .05) ** 2) + np.exp(-((np.minimum(x, 2 - x)) / .05) ** 2); p.rust = np.clip(np.maximum(p.rust, near * ss(.55, .8, p.fine * .6 + p.big * .4) * .9), 0, 1)
    put(name, *p.done(), 2.0, 512)
steel('PaintYellow', (186, 114, 15), 3, 0.42, 0.62); steel('PaintYellowWorn', (176, 106, 15), 4, 0.62, 0.75); steel('PaintBlueGrey', (74, 88, 98), 5, 0.34); steel('PaintRed', (124, 34, 26), 6, 0.45); steel('HullBlack', (26, 30, 36), 7, 0.44, 0.35); steel('HullRed', (112, 38, 30), 8, 0.66, 0.7); steel('PaintWhite', (188, 188, 182), 9, 0.36); steel('PaintGreen', (52, 82, 70), 10, 0.40); steel('PaintOrangeRack', (190, 78, 24), 12, 0.30, 0.45); steel('PaintRackBlue', (28, 48, 82), 13, 0.30, 0.45)
if not want or 'Galvanised' in want:
    p = Panel(1024, 1024, 512, (128, 132, 134), 14, 0.22, None, edge=False, streak=0, grime=0.45, wrap=True); bc, mas, h = p.done(); sp = fbm(1024, 1024, 26, np.random.default_rng(1), 2, wrap=True); bc *= (0.90 + 0.2 * sp)[..., None]; mas[..., 0] = np.maximum(mas[..., 0], 0.75 * (1 - p.rust) * (1 - p.dirt)); mas[..., 3] = np.clip(mas[..., 3] + 0.10 * sp * (1 - p.rust), 0, 1); put('Galvanised', np.clip(bc, 0, 1), mas, h, 2.0, 512)
if not want or 'Grating' in want:  # open steel floor: bearing bars every 34 mm, cross rods every 100 mm; alpha in the PNG colour
    n = 512; m = 0.40; ppm = n / m; y, x = np.mgrid[0:n, 0:n] / ppm; bar = (np.abs((x % (m / 12)) - m / 24) < 0.0032); rod = (np.abs((y % 0.1) - 0.05) < 0.0036); p = Panel(n, n, 512, (112, 114, 114), 15, 0.42, None, edge=False, streak=0, grime=0.6, wrap=True); bc, mas, h = p.done(); a = np.maximum(bar, rod).astype(np.float32); a = nd.gaussian_filter(a, 0.7, mode='wrap'); d = f'{DIR}/Grating'; os.makedirs(d, exist_ok=True)
    Image.fromarray((np.concatenate([bc, a[..., None]], -1) * 255).astype(np.uint8), 'RGBA').save(d + '/T_Grating_BC.png'); print('ok Grating')
if not want or 'FarFacade' in want:  # city blocks seen through half a kilometre of evening air: 32 x 28 m of wall, ten bays by eight floors, a few windows lit
    r = np.random.default_rng(8); n = 1024; y, x = np.mgrid[0:n, 0:n]; bx, by = x / n * 10, y / n * 8; ix, iy = bx.astype(int), by.astype(int); inside = ss(.16, .20, bx % 1) * ss(.16, .20, 1 - bx % 1) * ss(.22, .26, by % 1) * ss(.14, .18, 1 - by % 1); tone = r.random((8, 10))[iy, ix]; lit = (r.random((8, 10)) < .11)[iy, ix]
    wall = .93 + .10 * fbm(n, n, 260, r, 4, wrap=True); c = np.ones((n, n, 3), np.float32) * wall[..., None]; glass = np.stack([.66 + .20 * tone, .68 + .20 * tone, .74 + .20 * tone], -1); glass[lit] = np.array([1.65, 1.12, .62]); c = c * (1 - inside[..., None]) + glass * inside[..., None]; c *= (1 - .10 * (np.exp(-((by % 1) / .05) ** 2)))[..., None]
    Image.fromarray((np.clip(c / 1.7, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).save(ROOT + '/Assets/Game/Maps/Drydock/Decals/T_FarFacade_BC.jpg', quality=92); print('ok FarFacade')
