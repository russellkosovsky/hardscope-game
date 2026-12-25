#!/usr/bin/env python3
"""Is a gun choppy? Reads what ReelG notes for every picture of its films (number.csv) and says how far gun and hands jump from one picture to the next.
  python3 -I Tools/review/jumps.py <dir> [G04 G10 ...] [--all]
Columns: clip, pictures, then for gun, left and right hand the largest step in mm and the largest change of step (that is what the eye sees as a jerk), for the gun also degrees (a grenade: the arm that throws as well),
and how far the sight gets from the middle of the picture while aiming (% of its height). --all prints every picture. For comparison, the owner loves G06 and G08."""
import csv, math, os, sys
def read(path):
    pics = []
    for r in csv.DictReader(open(path)):
        if r['part'] == 'gun_base' or not pics or r['part'] in pics[-1]: pics.append(dict(clip=r['clip'], ads=float(r['ads'])))
        pics[-1][r['part']] = [float(r[k]) for k in ('x', 'y', 'z', 'qx', 'qy', 'qz', 'qw', 'right', 'up')]
    return pics
def steps(pics, part):
    v = [p.get(part) for p in pics]; d = [[(b[i] - a[i]) * 1000 for i in range(3)] if a and b else [0, 0, 0] for a, b in zip(v, v[1:])]
    size = lambda x: math.sqrt(sum(c * c for c in x)); step = [0] + [size(x) for x in d]; jerk = [0, 0] + [size([q - p for p, q in zip(a, b)]) for a, b in zip(d, d[1:])]
    turn = [0] + [math.degrees(2 * math.acos(min(1, abs(sum(x * y for x, y in zip(a[3:7], b[3:7])))))) if a and b else 0 for a, b in zip(v, v[1:])]; return step, jerk, turn
def tell(path, every):
    pics = read(path); s = {k: steps(pics, k) for k in ('gun_base', 'L_wrist', 'R_wrist', 'throw')}; print(os.path.basename(path)[:-4]); a = 0
    off = [math.hypot((p['sight'][7] - .5) * 1600 / 1034, p['sight'][8] - .5) * 100 if 'sight' in p else 0 for p in pics]
    for i in range(1, len(pics) + 1):
        if i < len(pics) and pics[i]['clip'] == pics[a]['clip']: continue
        r = range(max(a, 1), i); g, l, h, a4 = s['gun_base'], s['L_wrist'], s['R_wrist'], s['throw']; top = lambda x: max((x[k] for k in r), default=0); aimed = [off[k] for k in r if pics[k]['ads'] > .98]
        print(f"  {a:4}-{i - 1:<4}{pics[a]['clip']:12} gun {top(g[0]):4.0f} mm {top(g[2]):4.1f} deg, change {top(g[1]):4.0f} | left {top(l[0]):4.0f}, change {top(l[1]):4.0f} | right {top(h[0]):4.0f}, change {top(h[1]):4.0f}" + (f' | throwing hand {top(a4[0]):4.0f}, change {top(a4[1]):4.0f}' if any('throw' in pics[k] for k in r) else '') + (f' | aimed: sight up to {max(aimed):3.0f} % off the middle' if aimed else ''))
        if every: print('       ' + ' '.join(f'{g[0][k]:.0f}/{g[2][k]:.0f}/{l[0][k]:.0f}' for k in r))
        a = i
if __name__ == '__main__':
    args = [x for x in sys.argv[1:] if x != '--all']
    for f in sorted(os.listdir(args[0])):
        if f.endswith('.csv') and (len(args) == 1 or f[:-4] in args[1:]): tell(os.path.join(args[0], f), '--all' in sys.argv)
