#!/usr/bin/env python3
"""How far do people get on a Zombies map? Plays many nights in the finished game with this copy's code, each to its first real death, and adds them up.
  python3 -I Tools/zombies/nights.py play <outdir> [--map ZM_WhiteHouse] [--nights 20] [--hands average] [--shop careless,normal,best] [--rounds 14] [--healed] [--real] [--jobs 1] [--instead <outdir>] [--first 1] [-- more game args, e.g. -hsRules /abs/Rules.json -hsWay west]
  python3 -I Tools/zombies/nights.py sum <outdir> [outdir ...]      only the tables again
  python3 -I Tools/zombies/nights.py curve <outdir> [outdir ...]    round by round: what it costs, how long, how low; for healed nights
A night is the scenario ZmNight with -hsMortal 1 (real player, NightHands, sensible shopping); its seed is its number, and with --shop every seed is played once each way of shopping (White House). Nights that did not finish are counted apart, never as deaths. --healed: a deadly blow is counted and healed, so every night gives every round; compare two versions with it, it does not say how far people get. --jobs 1: one game at a time, and a second one only while nobody else has waited for a place for five minutes (--jobs 1! never a second). --instead: waits for a place while your older run there goes on, then stops that one. --real: by the clock instead of as fast as the Mac can (each picture a sixtieth of a second either way), to see that this changes nothing."""
import glob, os, re, shutil, signal, statistics, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); os.chdir(ROOT); sys.path.insert(0, ROOT + '/Tools'); import app
opt = app.opt

def hush():
    """Somebody measures: no new night now, not even in a place that is still ours."""
    try: return float(open(f'{app.S}/quiet').read().split()[1]) > time.time()
    except (OSError, ValueError, IndexError): return False

def play(a, extra):
    healed = '--healed' in a; real = '--real' in a; a = [x for x in a if x not in ('--healed', '--real')]
    out = os.path.abspath(a[0]); where, nights, hands, rounds, most, first, shops = opt(a, '--map', 'ZM_WhiteHouse'), int(opt(a, '--nights', '20')), opt(a, '--hands', 'average'), opt(a, '--rounds', '14'), opt(a, '--jobs', '1'), int(opt(a, '--first', '1')), opt(a, '--shop', '').split(',')
    os.makedirs(out, exist_ok=True); app.make(opt(a, '--base')); game = f'{out}/HARDSCOPE.app'; shutil.rmtree(game, ignore_errors=True); subprocess.run(['/bin/cp', '-Rc', app.APP, game], check=True)  # a clone, so that the next change in this copy does not reach running nights
    own = f'{ROOT}/Assets/Game/Zombies/Resources/Zm/Rules_{where}.json'
    if '-hsRules' not in extra and os.path.exists(own): shutil.copyfile(own, out + '/Rules.json'); extra = extra + ['-hsRules', out + '/Rules.json']  # this copy's numbers: the finished game has those of its own day
    instead = opt(a, '--instead'); dark = ['-nographics'] if '-hsBlind' in extra and '--real' not in sys.argv else []
    signal.signal(signal.SIGTERM, lambda *_: sys.exit('stopped'))  # so that the games end too, below
    todo = [(w, n) for n in range(first, first + nights) for w in shops]; jobs = int(most.rstrip('!')); others = time.time(); busy = {}; free = []; asks = None; began = time.time()  # free: places still ours, with the time since when: a place serves several short nights, twenty minutes at most, then others get their turn. asks: we stand in the same queue as everybody (app.places)
    try:
        while todo or busy:
            line_ = f'{app.S}/slots/app_queue'; waits = [t for t in (os.listdir(line_) if os.path.isdir(line_) else []) if not t.endswith(f'-{os.getpid()}')]  # somebody else is waiting
            if waits: others = time.time()
            alone = most == '1' and time.time() - others > 300
            while free and len(busy) + len(free) > (2 if alone else jobs): free.pop()[0].close()  # the second place goes back as soon as somebody wants one
            while todo and len(busy) < (2 if alone else jobs) and not hush():
                seat = None
                if not free:
                    asks = asks or app.places(); seat = next(asks)
                    if not seat: break
                    asks = None
                    if instead: subprocess.run(['pkill', '-TERM', '-f', f'nights.py play {instead} ']); time.sleep(3); instead = None
                w, n = k = todo.pop(0); d = f'{out}/{w + "_" if w else ""}{hands}_{n:03}'; shutil.rmtree(d, ignore_errors=True); os.makedirs(d); place, since = free.pop() if free else (seat, time.time())
                p = subprocess.Popen([f'{game}/Contents/MacOS/HARDSCOPE', '-batchmode', *dark, '-scenario', 'ZmNight', '-hsMap', where, '-hsMortal', '0' if healed else '1', '-hsHands', hands, '-hsRounds', str(min(int(rounds), dict(careless=17, normal=25).get(w, 99))) if healed else rounds, '-hsSeed', str(n), '-hsFixed', '0' if real else '60', '-hsSeconds', '900', '-hsTier', '0', '-hsOut', d, '-logFile', d + '/player.log', *(['-hsShop', w] if w else []), *extra], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True, preexec_fn=lambda: os.nice(8)); busy[k] = (p, place, time.time(), d, since)
            if asks and len(busy) >= (2 if alone else jobs): asks.close(); asks = None  # who wants no place now must not stand in the line: nobody behind him would get one
            for k, (p, place, t, d, since) in list(busy.items()):
                if p.poll() is None and time.time() - t > 3600 and not os.path.exists(app.S + '/owner.asleep'): p.kill()
                if p.poll() is not None:
                    if todo and time.time() - since < 1200: free.append((place, since))
                    else: place.close()
                    del busy[k]; print(line(d), f'({time.time() - t:.0f} s)', flush=True)
            time.sleep(1)
    finally:
        for p, *_ in busy.values(): p.kill()
        shutil.rmtree(game, ignore_errors=True)
    print(f'{(time.time() - began) / 60:.0f} min'); total([out])

def nights(o):
    """All nights below a folder: one a report, or several in one of ZmNights, where only those count that are over."""
    for d in sorted(glob.glob(o + '/*_[0-9][0-9][0-9]')): yield read(d)
    for f in sorted(glob.glob(o + '/many_*/player.log')):
        lines = [l.rstrip('\n').removeprefix('[HS] ') for l in open(f, errors='replace') if l.startswith('[HS] ')]; at = [i for i, l in enumerate(lines) if l.startswith('NIGHT\t')] + [len(lines)]; seen = set()  # the log tells everything once more at its end
        for a, b in zip(at, at[1:]):
            _, shop, hands, seed = lines[a].split('\t')[:4]
            if 'NIGHT OVER' in lines[a:b] and (shop, seed) not in seen: seen.add((shop, seed)); yield read(f'{shop}_{hands}_{int(seed):03}', lines[a:lines.index('NIGHT OVER', a)])
def read(d, lines=None):
    """One night out of its report."""
    f = d + '/report.txt'; n = dict(name=os.path.basename(d), rows=[], new=[], zones=[], gaps=[], died=None, done=lines is not None or os.path.exists(f), bad=[], hurt=[], boss=[], felt={})
    for l in lines if lines is not None else open(f, errors='replace') if n['done'] else []:
        l = l.rstrip('\n').removeprefix('[HS] '); c = l.split('\t')
        if c[0] == 'ROW' and c[1].isdigit(): n['rows'].append(c)
        elif c[0] == 'NEW': n['new'].append((int(c[1]), int(c[2]), c[3], c[4]))
        elif c[0] == 'ZONE': n['zones'].append((c[1], int(c[2].split()[0]), int(c[3].split()[0]), int(c[4].split()[0])))
        elif c[0] == 'GAP': n['gaps'].append(l)
        elif c[0] == 'HURT': n['hurt'].append((int(c[1]), c[2], int(c[3]), float(c[4])))
        elif c[0] == 'BOSS': n['boss'].append(c)
        elif c[0] == 'FELT': n['felt'][int(c[1])] = [float(x) for x in c[2:]]
        elif c[0] == 'DIED' and not n['died']: n['died'] = c
        elif l.startswith(('FAIL', 'ERROR')) and 'RenderTexture' not in l: n['bad'].append(l)  # without a screen nobody can paint
    n['reached'] = int(n['died'][1]) if n['died'] else int(n['rows'][-1][1]) + 1 if n['rows'] else 0; return n
def line(d):
    n = read(d); c = n['died']
    return f"{n['name']}: " + ('NO REPORT' if not n['done'] else f"died in round {c[1]} after {int(c[2]) // 60} min in {c[3]} by {c[5]}; {c[6]}" if c else f"alive at the end of round {n['reached'] - 1}") + ''.join('\n   ' + b[:200] for b in n['bad'][:3])

def curve(dirs):
    """Does it press harder every round? The middle of the nights would hide the bad moments, so these are averages; the last column goes over three horde rounds."""
    every = [n for o in dirs for n in nights(o)]
    for h in sorted({n['name'].rsplit('_', 1)[0] for n in every}):
        ns = [n for n in every if n['name'].startswith(h + '_') and n['rows']]; print(f'\n==== {h}: {len(ns)} nights\n round  kind   undead  seconds  damage  healths lost  below half  below a quarter  downs+deaths a night  power-ups  healths a minute'); last = []
        for r in range(1, max(int(c[1]) for n in ns for c in n['rows']) + 1):
            w = [(c, n['felt'].get(r)) for n in ns for c in n['rows'] if int(c[1]) == r and r in n['felt']]
            if not w: continue
            mean = lambda f: sum(f(c, x) for c, x in w) / len(w); sec = mean(lambda c, x: float(c[5])); lost = mean(lambda c, x: x[5] if len(x) > 5 else float(c[12]) / 150); kind = max({c[2] for c, _ in w}, key=[c[2] for c, _ in w].count); boss = {b[2] for n in ns for b in n['boss'] if int(b[1]) == r}
            print(f"  {r:3}   {kind:6} {mean(lambda c, x: float(c[3])):5.0f}  {sec:6.0f}  {mean(lambda c, x: float(c[12])):7.0f}  {lost:9.2f}  {100 * mean(lambda c, x: x[0]) / max(1, sec):9.0f} %  {100 * mean(lambda c, x: x[1]) / max(1, sec):10.0f} %  {mean(lambda c, x: int(c[13]) + int(c[14])):14.2f}  {mean(lambda c, x: x[3]):14.1f}  {60 * lost / max(1, sec):13.2f}   {', '.join(sorted(boss))} ({len(w)})")

def total(dirs):
    every = [n for o in dirs for n in nights(o)]; hands = sorted({n['name'].rsplit('_', 1)[0] for n in every})
    for h in hands:
        all_ = [n for n in every if n['name'].startswith(h + '_')]; ns = [n for n in all_ if n['done'] and (n['rows'] or n['died'])]; N = len(ns); print(f'\n==== {h}: {N} nights' + (f', {len(all_) - N} without a result' if N < len(all_) else ''))
        if not N: continue
        top = max(max([n['reached']] + [int(c[1]) for c in n['rows']]) for n in ns); print('reach round  ' + '  '.join(f'{r}:{100 * sum(n["reached"] >= r for n in ns) / N:.0f}%' for r in range(2, top + 1))); died = [n['died'] for n in ns if n['died']]
        print(f'median round {statistics.median(n["reached"] for n in ns):g}' + (f'; {len(died)} died, after {statistics.median(int(c[2]) for c in died) / 60:.0f} min in the middle' if died else ''))
        if any(int(c[14]) for n in ns for c in n['rows'][:-1]):  # healed nights: how many would still be alive, from the share of rounds that went by without a deadly blow
            alive = 1.; text = []
            for r in range(1, top + 1):
                w = [int(c[14]) == 0 for n in ns for c in n['rows'] if int(c[1]) == r]; alive *= (sum(w) + .25) / (len(w) + .25) if w else 1; text.append(f'{r}:{100 * alive:.0f}%')
            print('healed nights, still alive after round (estimate): ' + '  '.join(text))
        when = {}
        for n in ns:
            for r, s, z, what in n['new']: when.setdefault(what, []).append((r, s))
        print('for the first time (share of nights, round: middle, earliest to latest, minute)')
        for what, w in sorted(when.items(), key=lambda k: statistics.median(x[1] for x in k[1])):
            r = sorted(x[0] for x in w); print(f'  {what:28} {100 * len(w) / N:3.0f} %  round {statistics.median(r):g} ({r[0]} to {r[-1]})  {statistics.median(x[1] for x in w) / 60:.0f} min')
        def count(i, f=lambda s: s):
            k = [f(c[i]) for c in died]; return ', '.join(f'{x} {k.count(x)}' for x in sorted(set(k), key=lambda x: -k.count(x)))
        print('died in: ' + count(3)); print('by: ' + count(5, lambda s: re.sub(r'\d+x ', '', s))); print('while: ' + count(6, lambda s: s.split(',')[0])); z = {}
        for n in ns:
            for name, s, b, d in n['zones']: x = z.setdefault(name, [0, 0]); x[0] += s; x[1] += d
        print('where the time goes (minutes a night / damage a minute): ' + ', '.join(f'{k} {v[0] / 60 / N:.1f} / {v[1] * 60 / max(1, v[0]):.0f}' for k, v in sorted(z.items(), key=lambda k: -k[1][0])))
        for r in sorted({int(c[1]) for c in died}):
            k = [re.sub(r'\d+x ', '', c[5]) for c in died if int(c[1]) == r]; print(f'  died in round {r:2}: ' + ', '.join(f'{x} {k.count(x)}' for x in sorted(set(k), key=lambda x: -k.count(x))))
        w = {}
        for n in ns:
            for r, who, b, d in n['hurt']: x = w.setdefault((r - 1) // 5, {}).setdefault(who, [0, 0]); x[0] += b; x[1] += d
        for g in sorted(w): print(f'  hurt by, rounds {g * 5 + 1:2} to {g * 5 + 5:2}: ' + ', '.join(f'{k} {v[1] / sum(x[1] for x in w[g].values()):.0%}' for k, v in sorted(w[g].items(), key=lambda k: -k[1][1])[:7]))
        fights = {}
        for n in ns:
            for c in n['boss']: fights.setdefault((int(c[1]), c[2]), []).append(c)
        for (r, who), w in sorted(fights.items()): print(f'  round {r:2} {who}: {len(w)} fights, ' + ', '.join(f'{c[3]} {c[4]} s' for c in w[:8]))
        took = [sum(n['felt'][r][k] for r in n['felt']) for n in ns for k in (3, 4)]; print(f'power-ups a night: {sum(took[1::2]) / N:.1f} dropped, {sum(took[::2]) / N:.1f} taken') if any(n['felt'] for n in ns) else None
        gaps = sorted((g for n in ns for g in n['gaps']), key=lambda g: -int(g.split('\t')[1].split()[0])); print(f'more than two minutes without anything new: {len(gaps)} times in {N} nights'); print('\n'.join('  ' + g.replace('\t', ' ') for g in gaps[:8]))
        points = lambda w, i: f'{statistics.median(float(c[i]) for c in w):.0f}'
        def ammo(r, ns):
            # what of all that was spent in this round went into ammunition
            spent = [(int(x), 'ammo' in b) for n in ns for c in n['rows'] if int(c[1]) == r and len(c) > 18 for b, x in re.findall(r'([^,]*?) (\d+)(?:,|$)', c[18])]; return f', {sum(x for x, a in spent if a) / sum(x for x, a in spent):.0%} of {sum(x for x, a in spent) / len(w):.0f} spent on ammunition' if spent else ''
        print('a round (middle of all nights): undead, seconds, nobody to shoot, earned, blows, damage; pressed = seconds of a minute with somebody within 5 m')
        for r in range(1, top + 1):
            w = [c for n in ns for c in n['rows'] if int(c[1]) == r and c[2] == 'horde']
            low = [(n['felt'][r][0], n['felt'][r][1], float(c[5])) for n in ns for c in n['rows'] if int(c[1]) == r and r in n['felt']]; felt = f", {100 * sum(x[0] for x in low) / max(1, sum(x[2] for x in low)):.0f} % of the time below half health, {100 * sum(x[1] for x in low) / max(1, sum(x[2] for x in low)):.0f} % below a quarter" if low else ''
            if w: m = lambda i: f'{statistics.median(float(c[i]) for c in w):.0f}'; print(f'  {r:2}: {m(3):>3} {m(5):>4} {m(6):>4} {m(9):>5} {m(11):>3} {m(12):>5} {60 * statistics.median(float(c[8]) / max(1, float(c[5])) for c in w):3.0f} pressed {sum(int(c[13]) + int(c[14]) for c in w) / len(w):4.1f} down or dead{felt}, {points(w, 10)} points left{ammo(r, ns)}   ({len(w)} nights)')

if __name__ == '__main__':
    a = sys.argv[1:]; extra = []
    if '--' in a: i = a.index('--'); extra = a[i + 1:]; a = a[:i]
    if len(a) < 2 or a[0] not in ('play', 'sum', 'curve'): sys.exit(__doc__)
    play(a[1:], extra) if a[0] == 'play' else (curve if a[0] == 'curve' else total)(a[1:])
