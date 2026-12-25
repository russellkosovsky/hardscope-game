"""Packs the baked passes into BC / N / MAS files next to each model. Run with the venv python."""
import glob, os, sys, numpy as np; from PIL import Image
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); T = ROOT + '/.swarm/zmart'
for f in glob.glob(T + '/*_bc.png'):
    n = os.path.basename(f)[:-7]; d = f'{ROOT}/Assets/Game/Zombies/Art/{n}'
    out = f'{d}/T_{n}_MAS.png'
    if os.path.exists(out) and os.path.getmtime(out) > os.path.getmtime(f'{T}/{n}_ao.png'): continue
    Image.open(f).convert('RGB').save(f'{d}/T_{n}_BC.jpg', quality=92); Image.open(f'{T}/{n}_n.png').convert('RGB').save(f'{d}/T_{n}_N.png', optimize=True); g = lambda t: np.asarray(Image.open(f'{T}/{n}_{t}.png').convert('L'))
    m, r, a = g('metal'), g('rough'), g('ao'); Image.fromarray(np.dstack([m, (a.astype(float) ** .9 * 255 ** .1).clip(0, 255).astype('uint8'), np.zeros_like(m), 255 - r])).save(f'{d}/T_{n}_MAS.png', optimize=True); print('packed', n)
