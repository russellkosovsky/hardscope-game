#!/usr/bin/env python3
"""Does anybody come back to life in an enemy's face? (SpawnWatch says what is counted.)
  python3 -I Tools/bots/spawns.py <dir> [--play] [--modes FreeForAll,GunGame] [--maps MP_Drydock,MP_Outpost,MP_Highline] [--matches 2] [--seed 201] [--jobs 3] [--as new] [-v 10]
--play first plays that many bots-only matches of twelve for every map and mode (scenario SpawnFair in the finished game with this copy's code, a minute or two each, --jobs at once, each in its turn like Tools/app.py), then the table is printed.
--as new puts the game together in a folder of its own (.swarm/app_new), so that two states of the code can play at the same time. -v 10 lists the ten worst lives. Several dirs with a comma between them are added up.
Columns: lives; share with an enemy's clear line within 30 m; share nearer than 8 m to an enemy; either of the two; share where such an enemy also looks this way; share killed within two seconds; nearest enemy ever; seconds from death to life, mean and longest; share within 5 m of one of the last two places of the same person; choices by force; share that breaks the rule of the modes with sides (an enemy within 12 m, or a clear line from any distance). More modes: TeamDeathmatch, Domination, SnipersOnly."""
import collections, concurrent.futures, fcntl, glob, os, re, subprocess, sys, time
a = sys.argv[1:]
def opt(k, d):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d
modes, maps = opt('--modes', 'FreeForAll,GunGame').split(','), opt('--maps', 'MP_Drydock,MP_Outpost,MP_Highline').split(',')
many, seed, jobs, worst = (int(opt(*x)) for x in (('--matches', '2'), ('--seed', '201'), ('--jobs', '3'), ('-v', '0')))
name = opt('--as', ''); extra = a[a.index('--') + 1:] if '--' in a else []; a = a[:a.index('--')] if '--' in a else a; play = '--play' in a; a = [x for x in a if x != '--play']
if len(a) != 1: sys.exit(__doc__)
if play:
    app = {'__file__': os.path.abspath('Tools/app.py')}; exec(open('Tools/app.py').read().split('\na = sys.argv[1:]')[0], app)   # its make() and turn(): one rule for everybody who runs games
    if name: app['ME'] = f'.swarm/app_{name}'; app['APP'] = app['ME'] + '/HARDSCOPE.app'; app['DATA'] = app['APP'] + '/Contents/Resources/Data'
    lock = open(f'.swarm/app_{name}.lock' if name else '.swarm_app.lock', 'w'); fcntl.flock(lock, fcntl.LOCK_EX); app['make']()
    def one(job):
        n, mode, m = job; out = os.path.abspath(f'{a[0]}/{m}_{mode}_{n}'); os.makedirs(out, exist_ok=True); report = out + '/report.txt'; os.path.exists(report) and os.remove(report); mine = app['turn'](); t = time.time()
        p = subprocess.Popen([app['APP'] + '/Contents/MacOS/HARDSCOPE', '-batchmode', '-scenario', 'SpawnFair', '-hsOut', out, '-hsSeconds', '300', '-hsFixed', '60', '-logFile', out + '/player.log', '-hsMap', m, '-hsMode', mode, '-hsSeed', str(n)] + extra, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True, preexec_fn=lambda: os.nice(8))
        # Long, because all test games sleep while the owner plays. A game that has written its report but hangs in the engine's own shutdown is ended.
        while p.poll() is None and time.time() - t < 5400:
            time.sleep(1)
            if os.path.exists(report) and time.time() - os.path.getmtime(report) > 25: break
        if p.poll() is None: p.kill(); p.wait()
        mine.close(); print(m, mode, n, f'{time.time() - t:.0f} s', open(report).read().strip().splitlines()[-1] if os.path.exists(report) else 'NO REPORT', flush=True)
    with concurrent.futures.ThreadPoolExecutor(jobs) as pool: list(pool.map(one, [(seed + k, mode, m) for k in range(many) for mode in modes for m in maps]))
Life = collections.namedtuple('Life', 'map mode seed at who x y z near open faced waited back seconds'); lives = collections.defaultdict(list); games = collections.Counter(); forced = collections.Counter(); strict = collections.Counter()
for d in a[0].split(','):
    for f in sorted(glob.glob(d + '/*/report.txt')):
        for l in open(f, errors='replace'):
            if l.startswith('[HS] LIFE|'): v = l.strip().split('|')[1:]; v = Life(*v[:3], float(v[3]), v[4], *map(float, v[5:])); lives[v.mode, v.map].append(v)
            elif l.startswith('[HS] SPAWNS|'): k = l.split('|'); games[k[2], k[1]] += 1; now = k[2], k[1]; forced[now] += last[1]; strict[now] += last[0]
            elif (m := re.search(r'bad (\d+), forced (\d+)', l)): last = int(m[1]), int(m[2])
if not lives: sys.exit('no lives in ' + a[0])
def row(name, ls, keys):
    c = lambda t: f'{100 * sum(map(t, ls)) / len(ls):5.1f} %'
    print(f'{name:<24}{sum(games[k] for k in keys):>3}{len(ls):>6}{c(lambda l: l.open < 30):>9}{c(lambda l: l.near < 8):>9}{c(lambda l: l.near < 8 or l.open < 30):>9}{c(lambda l: l.faced < 30):>9}{c(lambda l: 0 <= l.seconds < 2):>9}{min(l.near for l in ls):>8.1f} m{sum(l.waited for l in ls) / len(ls):>7.2f}{max(l.waited for l in ls):>6.2f}{c(lambda l: l.back < 5):>9}{sum(forced[k] for k in keys):>7}{100 * sum(strict[k] for k in keys) / len(ls):>9.1f} %')
print(f'{"":<24}{"n":>3}{"lives":>6}{"in view":>9}{"< 8 m":>9}{"either":>9}{"faced":>9}{"dead 2 s":>9}{"nearest":>10}{"wait":>7}{"max":>6}{"same":>9}{"forced":>7}{"12 m rule":>11}')
for k in sorted(lives): row(' '.join(k), lives[k], [k])
for mode in sorted({k[0] for k in lives}): row(mode + ' together', [l for k in lives if k[0] == mode for l in lives[k]], [k for k in lives if k[0] == mode])
if worst:
    print('worst: ' + '|'.join(Life._fields))
    for l in sorted((l for v in lives.values() for l in v), key=lambda l: min(l.near / 8, l.open / 30))[:worst]: print('|'.join(map(str, l)))
