#!/usr/bin/env python3
"""How often do bots stand about in the open for no reason? (StillWatch says what counts as a reason.)
  python3 -I Tools/bots/still.py <dir> [--play] [--modes TeamDeathmatch,Domination] [--levels Recruit,Regular,Hardened,Veteran] [--maps MP_Outpost,MP_Drydock,MP_Highline] [-v 20]
--play first plays one bots-only match for every map, level and mode (scenario StillBots in the finished game, a minute or two each), always with the same names and classes; then the sums are printed. -v 20 lists the twenty longest stops.
Two dirs with a comma between them are added up. Per group: stops over 2 s / over 4 s / over 8 s, and the longest."""
import collections, glob, os, subprocess, sys
a = sys.argv[1:]
def opt(k, d):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d
modes, levels, maps, many = opt('--modes', 'TeamDeathmatch').split(','), opt('--levels', 'Recruit,Regular,Hardened,Veteran').split(','), opt('--maps', 'MP_Outpost,MP_Drydock,MP_Highline').split(','), int(opt('-v', '0'))
play = '--play' in a; a = [x for x in a if x != '--play']
if len(a) != 1: sys.exit(__doc__)
if play:
    seed = 100
    for mode in modes:
        for level in levels:
            for m in maps:
                seed += 1; r = subprocess.run([sys.executable, '-I', 'Tools/app.py', 'play', 'StillBots', f'{a[0]}/{m}_{mode}_{level}', '--seconds', '300', '--', '-hsMap', m, '-hsMode', mode, '-hsBots', level, '-hsSeed', str(seed)], capture_output=True, text=True)
                print(m, mode, level, 'played' if r.returncode == 0 else 'FAILED\n' + r.stdout[-600:], flush=True)
stops, sums = [], []
for d in a[0].split(','):
    for f in sorted(glob.glob(f'{d}/*/report.txt')):
        for l in open(f):
            if l.startswith('[HS] STOP|'): stops.append(l.strip().split('|')[1:])
            elif l.startswith('[HS] STILL|'): sums.append(l.strip().split('|')[1:])
if not sums: sys.exit('no reports in ' + a[0])
hours = sum(float(s[8]) for s in sums) / 60; n = [sum(int(s[k]) for s in sums) for k in (4, 5, 6)]
print(f'{len(sums)} matches, {hours:.1f} hours of life: {n[0]} stops over 2 s, {n[1]} over 4 s, {n[2]} over 8 s ({n[0] / hours:.1f} / {n[1] / hours:.1f} / {n[2] / hours:.1f} an hour), longest {max(float(s[7]) for s in sums):.1f} s')
for name, k in dict(why=12, goal=7, level=2, map=0, mode=1, style=6, gun=14).items():
    g = collections.defaultdict(list)
    for s in stops: g[s[k]].append(float(s[11]))
    print(f'{name}: ' + ', '.join(f'{x} {len(v)}/{sum(t > 4 for t in v)}/{sum(t > 8 for t in v)} max {max(v):.0f}' for x, v in sorted(g.items(), key=lambda z: -len(z[1]))[:12]))
if many: print('map|mode|level|seed|second|who|style|goal|x|y|z|seconds|why|metres to the enemy|gun|share aimed|shots|metres to go|seconds by why')
for s in sorted(stops, key=lambda s: -float(s[11]))[:many]: print('|'.join(s))
