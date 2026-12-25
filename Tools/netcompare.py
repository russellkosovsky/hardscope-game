#!/usr/bin/env python3
"""Lays side by side what every Mac of a match believed (the match*.tsv of the scenario NetPlay) and names each difference: when, who, both views.
  python3 -I Tools/netcompare.py <folder of a run> [--lag 60]      the folders p0 (host), p1, p2 ... are in it. Tools/netplay.py calls it by itself."""
import bisect, glob, os, sys
from collections import Counter, defaultdict
class View:
    """One match as one Mac saw it."""
    def __init__(s, path):
        s.path = path; s.by = defaultdict(list); s.pos = defaultdict(list)
        for l in open(path, errors='replace'):
            f = l.rstrip('\n').split('\t')
            if f[0] == 'O': s.pos[int(f[2])].append((float(f[1]), *map(float, f[3:9]), float(f[9]), int(f[10]), int(f[11]), f[12]))  # t x y z vx vy vz health flags stance gun
            elif len(f) > 1: s.by[f[0]].append((float(f[1]), *f[2:]))
        m = s.by['M'][0]; s.mode, s.scene, s.role, s.me = m[1], m[2], int(m[3]), int(m[4]); s.names = {int(r[1]): r[2] for r in s.by['R']}; s.teams = {int(r[1]): r[3] for r in s.by['R']}
        s.left = s.by['Z'][0][0] if s.by['Z'] else 1e18; s.play = next((t for t, p in s.by['F'] if p == 'Playing'), None); s.end = s.by['W'][0][0] if s.by['W'] else s.left; s.title = s.by['W'][-1][1] if s.by['W'] else ''
        s.stalls = [(t, float(x)) for t, x in s.by['T']]; s.alive = defaultdict(list)
        for t, who, a, *p in s.by['A']: s.alive[int(who)].append((t, a == '1'))
    def stalled(s, t, room=0.7, least=0.1): return any(took >= least and at - took - room < t < at + room for at, took in s.stalls)
    def stood(s, a, b):
        """Seconds between a and b in which this game stood still: a busy Mac, not the network."""
        return sum(max(0, min(b, at) - max(a, at - took)) for at, took in s.stalls if took >= 0.1)
    def name(s, n): return s.names.get(n, '?') + f'#{n}'
def best(h):
    """Free-for-all: who has won, by the host's table (kills, then fewer deaths)."""
    return int(max(h.by['P'], key=lambda p: (int(p[2]), -int(p[3])))[1]) if h.by['P'] else 0
def lives(v, who, a, b):
    """[(from, to, alive)] between a and b."""
    e = v.alive.get(who, []); out = []; now = False; at = a
    for t, x in e:
        if t <= a: now = x; continue
        if t >= b: break
        if x != now: out.append((at, t, now)); at, now = t, x
    out.append((at, b, now)); return out
def near(track, times, t0, t1, p):
    """How far p is from where the soldier really was at any time from t0 to t1, and when he was there."""
    i = max(0, bisect.bisect_left(times, t0) - 1); best = (1e9, t0)
    while i < len(track) - 1 and times[i] <= t1:
        a, b = track[i], track[i + 1]
        if b[0] - a[0] < 0.6:
            d = [b[k] - a[k] for k in (1, 2, 3)]; l = sum(x * x for x in d); u = 0 if l < 1e-9 else max(0, min(1, sum((p[k] - a[k + 1]) * d[k] for k in range(3)) / l)); r = sum((a[k + 1] + d[k] * u - p[k]) ** 2 for k in range(3)) ** 0.5
            if r < best[0]: best = (r, a[0] + (b[0] - a[0]) * u)
        i += 1
    return best
def q(v, x): v = sorted(v); return v[min(len(v) - 1, int(len(v) * x))] if v else 0.0
def compare(views, lag=0.0, jitter=0.0):
    """views[0] is the host. Returns (one dict for the table, list of differences in words)."""
    h = views[0]; bad = []; row = dict(mode=h.mode, map=h.scene, players=len(views)); reach = 0.35 + lag / 1000 + jitter / 1000; begin = h.play or 0; slow = 0.5 + 1.5 * lag / 1000
    T = lambda t: f'{t - begin:7.2f} s'
    longest = max((took for v in views for at, took in v.stalls if at > (v.play or 0) and at < v.end), default=0.0); row['longest'] = longest
    if h.play is None: return dict(row, note='the host left before play began' if h.left < 1e17 else 'never began on the host'), [] if h.left < 1e17 else ['the match never began on the host']
    killsH = [(t, int(k[0]), int(k[1]), k[3]) for t, *k in h.by['K'] if t >= begin]; row['kills'] = len(killsH); errs = []; lags = []; delays = []; late = []; dead = 0; claims = refused = wrongkill = 0; worst = 0.0; why = ''; jump = (0, ''); booms = 0
    order = [n for t, n in ((a, r) for a, r, *_ in h.by['R'])]
    for v in views[1:]:
        me = f'Mac {v.me}'; stop = min(v.left, h.left)
        if v.play is None and v.left < 1e17: continue  # went home before it began
        if v.play is None: bad.append(f'{me}: play never began there'); continue
        if abs(v.play - h.play) > 0.5 + lag / 1000: bad.append(f'{me}: play began {v.play - h.play:+.2f} s against the host')
        # the same kills in the same order
        ks = [(t, int(k[0]), int(k[1]), k[3]) for t, *k in v.by['K'] if t >= begin]; want = [k for k in killsH if k[0] < stop - 1]; i = j = 0; wrong = 0
        while i < len(want) or j < len(ks):
            a = want[i] if i < len(want) else None; b = ks[j] if j < len(ks) else None
            if a and b and a[1:] == b[1:]: late.append(b[0] - a[0]); i += 1; j += 1; continue
            if b is None and a is None: break
            if a is None and b[0] >= stop - 1: break
            wrong += 1
            say = lambda k, w: f'{w.name(k[2])} kills {w.name(k[1])} with {k[3]}' if k else 'nothing'
            if a and any(k[1:] == a[1:] and abs(k[0] - a[0]) < 3 for k in ks[j:]) is False: bad.append(f'{me}: kill missing at {T(a[0])}: {say(a, h)}; there next: {say(b, v)}'); i += 1
            elif b: bad.append(f'{me}: kill the host does not have (or not in this order) at {T(b[0])}: {say(b, v)}; host: {say(a, h)}'); j += 1
            else: i += 1
            if wrong > 6: bad.append(f'{me}: ... and more differences among the kills'); break
        # the same score, the same end
        if v.left > 1e17 and h.left > 1e17:
            if h.mode != 'FreeForAll' and v.by['S'] and h.by['S'] and v.by['S'][-1][1:] != h.by['S'][-1][1:]: bad.append(f'{me}: final score {"-".join(v.by["S"][-1][1:])}, host {"-".join(h.by["S"][-1][1:])}')
            sh = {p[1]: p[2:] for p in h.by['P']}; sv = {p[1]: p[2:] for p in v.by['P']}
            for who in sorted(set(sh) | set(sv), key=int):
                if sh.get(who) != sv.get(who): bad.append(f'{me}: table for {h.name(int(who))} (kills deaths assists score headshots best) {" ".join(sv.get(who, ["missing"]))}, host {" ".join(sh.get(who, ["missing"]))}')
            if not v.title: bad.append(f'{me}: no result shown, host says {h.title}')
            elif h.mode != 'FreeForAll':
                w = lambda x: 'draw' if x.title == 'DRAW' else x.teams.get(x.me) if x.title == 'VICTORY' else {'Alpha': 'Bravo', 'Bravo': 'Alpha'}.get(x.teams.get(x.me))
                if w(v) != w(h): bad.append(f'{me}: winner {w(v)} ({v.title}), host {w(h)} ({h.title})')
            elif (v.title == 'VICTORY') != (best(h) == v.me): bad.append(f'{me}: {v.title}, but {h.name(best(h))} is the best on the host')
        # everything that goes off: grenades, rounds, mortars, flashes, smoke
        boom = lambda x, a, b: [(t, int(e[0]), e[1], tuple(map(float, e[2:5]))) for t, *e in x.by['B'] if a < t < b]; last = min(stop, h.end, v.end) - 1; here = boom(v, begin, last + 1); there = boom(h, begin, last + 1); room = 0.6 + 2 * lag / 1000
        for A, B, what in ((there, here, 'not there'), (here, there, 'not on the host')):
            left = list(B); lost = []
            for t, by, gun, at in A:
                k = min((k for k in left if k[1:3] == (by, gun) and abs(k[0] - t) < room), key=lambda k: sum((a - b) ** 2 for a, b in zip(k[3], at)), default=None)
                if k and sum((a - b) ** 2 for a, b in zip(k[3], at)) < (6 if (by, gun) == (0, 'gunship') else 1.5) ** 2:  # a wreck comes down on every Mac for itself
                     left.remove(k); booms += what == 'not there'
                elif begin + 1 < t < last: lost.append(f'{gun} of {h.name(by)} at {T(t)} ({at[0]:.1f} {at[1]:.1f} {at[2]:.1f}){f", there {sum((a - b) ** 2 for a, b in zip(k[3], at)) ** .5:.1f} m away" if k else ""}')
            for l in lost[:3]: bad.append(f'{me}: {len(lost)} blasts {what}: {l}')
        # who is there
        for n in set(h.names) ^ set(v.names):
            if n in h.names and min(a[0] for a in h.alive.get(n) or [(1e18,)]) > stop - 1: continue  # came after this Mac had gone
            if n and not (n >= 200): bad.append(f'{me}: {"does not know" if n in h.names else "alone knows"} {h.names.get(n) or v.names.get(n)}#{n}')
        for n in set(h.names) & set(v.names):
            if n < 200 and (h.names[n], h.teams[n]) != (v.names[n], v.teams[n]): bad.append(f'{me}: #{n} is {v.names[n]} of {v.teams[n]}, host {h.names[n]} of {h.teams[n]}')
        # alive here, dead there
        till = min(stop, h.end, v.end) - 0.05
        for n in set(h.alive) & set(v.alive):
            if n >= 200: continue
            for a, b, x in lives(h, n, begin, till):
                for c, d, y in lives(v, n, begin, till):
                    s, e = max(a, c), min(b, d)
                    if x != y and e - s - max(h.stood(s, e), v.stood(s, e)) > slow: dead += 1; bad.append(f'{me}: {h.name(n)} {"alive" if y else "dead"} there but {"alive" if x else "dead"} on the host for {e - s:.2f} s from {T(s)}')
    # the same place: each soldier against the Mac that moves him
    owners = {v.me: v for v in views}; first = Counter()
    for v in views:
        for n, tr in v.pos.items():
            if n >= 200 or n == v.me: continue
            o = owners.get(n, h if n >= 32 else None)
            if o is None or o is v or n not in o.pos: continue
            real = [p for p in o.pos[n] if p[8] & 1]; times = [p[0] for p in real]; till = min(o.left, v.left, o.end, v.end, h.left) - 0.05; born = [t for t, a in v.alive.get(n, []) if a]; gun = None
            for p in tr:
                t = p[0]
                if t < begin or t > till or not p[8] & 1: continue
                if born and (i := bisect.bisect_right(born, t)) and t - born[i - 1] < 0.6: continue
                if not times or not any(abs(times[k] - t) < 0.8 for k in (max(0, bisect.bisect_left(times, t) - 1), min(len(times) - 1, bisect.bisect_left(times, t)))): continue
                r, at = near(real, times, t - reach - 0.25, t + 0.05, p[1:4])
                if r > 1e8: continue  # their own Mac stood still
                errs.append(r)
                if (p[4] ** 2 + p[6] ** 2) > 4: lags.append(t - at)
                k = min(len(real) - 1, max(0, bisect.bisect_left(times, t - reach / 2)))
                if p[10] != real[k][10]: gun = gun or t
                else: gun = None
                if gun and t - gun > 1.5 + lag / 500: first['gun', v.me] += 1; first['gun', v.me] <= 3 and bad.append(f'Mac {v.me}: {o.name(n)} holds {p[10]} there, {real[k][10]} on their own Mac, since {T(gun)}'); gun = None
                if r > 0.6 and not v.stalled(t) and not o.stalled(t):
                    first['place', v.me, n] += 1; m = real[k]
                    if first['place', v.me, n] <= 2: bad.append(f'Mac {v.me}: {o.name(n)} shown at ({p[1]:.1f} {p[2]:.1f} {p[3]:.1f}) at {T(t)}, {r:.2f} m from their way; on their own Mac ({m[1]:.1f} {m[2]:.1f} {m[3]:.1f})')
        for t, who, how, at in v.by['J']:
            at = float(at)
            if float(how) > jump[0] and int(who) < 200 and int(who) != v.me and not (v.role == 1 and int(who) >= 32) and not any(x.stalled(at, least=0.06) for x in views): jump = (float(how), f'{v.name(int(who))} on Mac {v.me} at {T(at)}')
        seen = Counter()
        for t, what, who, how in (x if len(x) == 4 else (*x, '', '', '')[:4] for x in v.by['X']):
            seen[what] += 1
            if t >= begin and seen[what] <= 3 and not any(x.stalled(t, 1.7) for x in views): bad.append(f'Mac {v.me}: {v.name(int(who or 0))} {what} at {T(t)} ({how})')
        for e in v.by['E'][:5]: bad.append(f'Mac {v.me}: error in the log at {T(e[0])}: {" ".join(e[1:])[:220]}')
        for x in v.by['V']:  # claims, late, refused, unanswered, kill markers taken back, seconds until the host's word, the longest
            if v.role == 1: claims, refused = int(x[1]), int(x[3]); why = x[8]
            else: wrongkill += int(x[5]); delays.append(float(x[6])); worst = max(worst, float(x[7]))
    if jump[0] > 0.6: bad.append(f'jump of {jump[0]:.2f} m: {jump[1]}')
    if refused > max(2, claims * 0.03): bad.append(f'the host refused {refused} of {claims} claimed hits (good late sender dead victim friend weapon amount place rate: {why})')
    if len(killsH) < 5: bad.append(f'only {len(killsH)} kills in the match')
    n = [(float(v.by['N'][0][1]), *map(float, v.by['N'][0][2:])) if v.by['N'] else (1, 1, 0, 0, 0) for v in views]; l = [(int(v.by['L'][0][1]), int(v.by['L'][0][2]), int(v.by['L'][0][3])) if v.by['L'] else (0, 0, 0) for v in views]
    row['booms'] = booms
    row.update(secs=h.end - begin if h.end < 1e17 else 0, score='-'.join(h.by['S'][-1][1:]) if h.by['S'] else '', winner=h.title, late50=q(late, .5), late99=q(late, .99), err50=q(errs, .5), err99=q(errs, .99), errmax=max(errs or [0]), shown=q(lags, .5), claims=claims, conf=refused, mark50=q(delays, .5), mark99=worst, jump=jump[0], up=max((x[1] / a[0] for x, a in list(zip(l, n))[1:]), default=0) / 1024, down=max((x[0] / a[0] for x, a in list(zip(l, n))[1:]), default=0) / 1024, hostup=l[0][1] / n[0][0] / 1024, again=sum(x[2] for x in l), fps=min(a[1] / a[0] for a in n), garbage=max(a[2] for a in n) / 1024, errors=int(sum(a[4] for a in n)), stalls=int(sum(a[3] for a in n)))
    return row, bad
def table(rows):
    print(f'{"match":24}{"Macs":>5}{"secs":>5}{"kills":>6}{"blasts":>7} {"score":>7} {"kill late":>10} {"place off":>12} {"behind":>6} {"refused":>8} {"host word":>10} {"jump":>5} {"KB/s up/down/host":>18} {"again":>5} {"fps":>4} {"KB/f":>5} {"longest":>7} {"wrong":>5}')
    for r, bad in rows:
        if 'note' in r: print(f'{r["mode"][:9]+" "+r["map"][3:]:24} {r["note"]}'); continue
        print(f'{r["mode"][:9]+" "+r["map"][3:]:24}{r["players"]:5}{r["secs"]:5.0f}{r["kills"]:6}{r["booms"]:7} {r["score"]:>7} {r["late50"]*1000:4.0f}/{r["late99"]*1000:4.0f} {r["err50"]:4.2f}/{r["err99"]:4.2f}/{r["errmax"]:4.1f} {r["shown"]*1000:4.0f} {r["conf"]:4}/{r["claims"]:<4} {r["mark50"]*1000:4.0f}/{r["mark99"]*1000:4.0f} {r["jump"]:5.2f} {r["up"]:5.1f}/{r["down"]:5.1f}/{r["hostup"]:5.1f} {r["again"]:5} {r["fps"]:4.0f} {r["garbage"]:5.1f} {r["longest"]:5.2f} s {len(bad):5}')
def run(folder, lag=0.0, jitter=0.0):
    rows = []; names = sorted({os.path.basename(f) for f in glob.glob(f'{folder}/p*/match*.tsv')})
    for n in names:
        fs = sorted(glob.glob(f'{folder}/p*/{n}')); views = sorted((View(f) for f in fs), key=lambda v: v.me)
        if views[0].role != 1: rows.append((dict(mode=n, map='   ', note='the host wrote nothing'), ['no notes from the host'])); continue
        rows.append(compare(views, lag, jitter))
    if rows: table(rows)
    for (r, bad), n in zip(rows, names):
        for b in bad[:40]: print(f'  {n[:-4]}: {b}')
        if len(bad) > 40: print(f'  {n[:-4]}: ... {len(bad) - 40} more')
    return rows
if __name__ == '__main__':
    a = sys.argv[1:]; lag = float(a[a.index('--lag') + 1]) if '--lag' in a else 0.0
    if not a: sys.exit(__doc__)
    sys.exit(1 if any(b for _, b in run(a[0], lag)) else 0)
