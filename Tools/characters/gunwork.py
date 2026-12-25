"""The hand that works a gun, taken from the first-person clips and written down relative to the gun, so that soldiers do outside what the player sees in his own hands.
  Blender -b --factory-startup --disable-autoexec -P Tools/characters/gunwork.py
Writes Assets/Game/Characters/GunTakes.cs. Every key: wrist (3) and its turn (4), pump or bolt back (1) and turned (1), the gun in the hands: turn as axis x degrees (3).
A change of magazine also says when the magazine leaves the gun and when it is back, as shares of the clip, and where in the gun it sits: Magazine.cs cuts it out of the gun's mesh there."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', 'weapons'))
import numpy as np
import build, rig, takes
from guns import G

C = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float)            # the author's axes to Unity's
WANT = [('spx', 'Rechamber', 'L', 'gun_pump', 3), ('spx', 'ReloadStart', 'L', 'gun_slug', 4), ('spx', 'ReloadLoop', 'L', 'gun_slug', 4), ('spx', 'ReloadEnd', 'L', 'gun_slug', 4),
        ('longbow', 'Rechamber', 'R', 'gun_bolt', 5), ('warden', 'Rechamber', 'R', 'gun_bolt', 4),
        ('r357', 'ReloadStart', 'L', 'gun_bullet1', 6), ('r357', 'ReloadLoop', 'L', 'gun_bullet1', 4), ('r357', 'ReloadEnd', 'L', 'gun_bullet1', 6),
        ('gl6', 'ReloadStart', 'L', 'gun_slug1', 6), ('gl6', 'ReloadLoop', 'L', 'gun_slug1', 5), ('gl6', 'ReloadEnd', 'L', 'gun_slug1', 6), ('sawnoff', 'Reload', 'L', 'gun_slug1', 6)]
MAGAZINE = {'carbine': 'gun_clip', 'ak': 'gun_mag', 'smg9': 'gun_mag', 'smg45': 'gun_clip', 'lmg': 'gun_mag', 'longbow': 'gun_mag', 'warden': 'gun_clip', 'reaper': 'gun_mag', 'p9': 'gun_clip', 'arc': 'gun_clip', 'inferno': 'gun_canister'}
# Longbow and Warden: an empty reload is the short one and then the bolt. HMG-60: the right hand works the bolt before and after.
WANT += [(n, c, 'L', p, 6 if n == 'lmg' else 4) for n, p in MAGAZINE.items() for c in ('Reload', 'ReloadEmpty') if not (c == 'ReloadEmpty' and n in ('longbow', 'warden', 'arc', 'inferno'))] + [('lmg', 'ReloadEmpty', 'R', 'gun_mag', 6)]

def quat(m):
    q = np.array([m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1], 1 + np.trace(m)])
    if q[3] < 1e-3: w, v = np.linalg.eigh((m + m.T) / 2); q = np.append(v[:, -1], 0)
    return q / np.linalg.norm(q)
def frame(f, u): z = build.unit(f); x = build.unit(np.cross(u, z)); return np.stack([x, np.cross(z, x), z], 1)
def num(x, d):
    s = f'{x:.{d}f}'; s = s.rstrip('0').rstrip('.') if '.' in s else s; return '0' if s == '-0' else s.replace('0.', '.', 1) if s.lstrip('-').startswith('0.') else s

out = []; rigs = {}; boxes = []
for name, clip, side, part, step in WANT:
    g = G[name]
    if name not in rigs:
        r = rig.load(g['uid'])
        if 'prepare' in g: g['prepare'](r)
        build.tidy(r); rigs[name] = r, takes.Take(r.bones, r.parent, r.world)
    r, take = rigs[name]; idle = {b: r.world[b][0] for b in r.bones}; fingers = [idle[b][:3, 3] for b in idle if b.startswith('R_') and b not in ('R_arm', 'R_elbow')]; grip = np.mean(fingers, 0); grip[0] = 0
    body = [m for m in r.meshes if m.mat == g['skin'] and m.name not in g['drop'] and m.name not in g.get('hidden', ()) and 'bullet' not in m.name]; M = C @ build.level(g, idle, body)
    w = takes.world_of(g['clips'][clip](take)); n = len(w['gun_base']); keys = []; last = None; when = ''
    if part == MAGAZINE.get(name) and side == 'L':
        seated = idle['gun_base'] @ np.linalg.inv(w['gun_base']) @ w[part]; off = np.flatnonzero(np.linalg.norm(seated[:, :3, 3] - idle[part][:3, 3], axis=1) > 0.001); when = f', {num((off[0] - 1) / (n - 1), 3)}f, {num((off[-1] + 1) / (n - 1), 3)}f'
        if clip == 'Reload': co = np.concatenate([(m.co - grip) @ M.T for m in r.meshes if m.name == part and m.mat == g['skin']]); lo, hi = co.min(0), co.max(0); boxes.append(f'            ("{name}", new Vector3(' + ', '.join(num(x, 4) + 'f' for x in lo) + '), new Vector3(' + ', '.join(num(x, 4) + 'f' for x in hi) + ')),')
    for i in np.linspace(0, n - 1, int(np.ceil((n - 1) / step)) + 1).round().astype(int):
        still = idle['gun_base'] @ np.linalg.inv(w['gun_base'][i]); at = {b: still @ w[b][i] for b in w}
        p, f, u = build.hand({b: at[b][None] for b in at}, side); q = quat(frame(M @ f, M @ u)); q = q if last is None or q @ last > 0 else -q; last = q
        moved = M @ (at[part][:3, 3] - idle[part][:3, 3]); turned = M @ at[part][:3, :3] @ idle[part][:3, :3].T @ M.T; t = quat(M @ w['gun_base'][i][:3, :3] @ idle['gun_base'][:3, :3].T @ M.T); a = 2 * np.degrees(np.arccos(np.clip(abs(t[3]), 0, 1))); v = t[:3] * np.sign(t[3] or 1); v = v / (np.linalg.norm(v) + 1e-9) * a
        loose = part in ('gun_slug', 'gun_slug1', 'gun_bullet1', MAGAZINE.get(name)); keys += [num(x, 3) for x in M @ (p - grip)] + [num(x, 3) for x in q] + ['0' if loose else num(moved[2], 3), '0' if loose else num(np.degrees(np.arctan2(turned[1, 0], turned[0, 0])), 0)] + [num(x, 1) for x in v]
    keys = [k + 'f' if '.' in k else k for k in keys]; rows = [', '.join(keys[i:i + 12]) for i in range(0, len(keys), 12)]
    out.append(f'            new("{name}", "{clip}", {num((n - 1) / 60, 2)}f, {str(side == "R").lower()}, new float[] {{ ' + ',  '.join(rows) + ' }' + when + '),'); print(name, clip, n, len(rows), 'keys')
open(os.path.join(HERE, '..', '..', 'Assets', 'Game', 'Characters', 'GunTakes.cs'), 'w').write('''using UnityEngine;

namespace Hardscope
{
    /// <summary>Written by Tools/characters/gunwork.py out of the first-person clips. Do not edit.</summary>
    static class GunTakes
    {
        public static readonly GunTake[] All =
        {
''' + '\n'.join(out) + '''
        };
        /// <summary>Where a gun's magazine sits, in the gun's own space: the corners of the box around it.</summary>
        public static readonly (string Gun, Vector3 Low, Vector3 High)[] Magazines =
        {
''' + '\n'.join(boxes) + '''
        };
    }
}
''')
