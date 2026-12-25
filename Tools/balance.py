#!/usr/bin/env python3
"""Adds up matches of bots written down by the scenario DominationBalance: is the map fair, does the lead change, and if not, why?
  python3 -I Tools/app.py play DominationBalance .swarm/bal --seconds 4000 -- -hsMap MP_Outpost,MP_Drydock -hsMatches 10
  python3 -I Tools/app.py play DominationBalance .swarm/tdm --seconds 9000 -- -hsMap MP_Highline -hsMode TeamDeathmatch -hsSkill Regular -hsMatches 12
  python3 -I Tools/balance.py .swarm/bal[,.swarm/more] [MP_Outpost]      results and the reasons behind them, per map
-hsPairs 1 plays every draw of names and guns twice, the second time with changed ends: a lucky draw then helps each end once. Here "Alpha" and "Bravo" are always the ENDS of the map, whoever starts there.
"""
import collections, glob, os, sys
SIDES = ('Alpha', 'Bravo'); OTHER = dict(Alpha='Bravo', Bravo='Alpha')
def num(x):
    try: return float(x)
    except ValueError: return x
def mean(l): l = list(l); return sum(l) / len(l) if l else float('nan')
def mid(l): l = sorted(l); return l[len(l) // 2] if l else float('nan')

class Game:
    def __init__(s, path):
        s.rows = collections.defaultdict(list)
        for line in open(path).read().split('\n')[:-1]:  # the last line of a running match may be half written
            v = [num(x) for x in line.strip().split(',')]; s.rows[v[0]].append(v[1:])
        s.changed = bool(s.rows['changed'])
        if s.changed:
            other = {**OTHER, 'SpawnAlpha': 'SpawnBravo', 'SpawnBravo': 'SpawnAlpha'}
            for kind, rows in s.rows.items(): s.rows[kind] = [[other.get(x, x) if isinstance(x, str) else x for x in r] for r in rows]
            for r in s.rows['end']: r[1], r[2] = r[2], r[1]
            for r in s.rows['on']: r[5], r[6] = r[6], r[5]
        s.done = bool(s.rows['end']); s.length, s.a, s.b = s.rows['end'][0] if s.done else (max([r[0] for r in s.rows['pos']] or [0]), 0, 0)
        s.flags = [r[0] for r in s.rows['flag']]; own = dict.fromkeys(s.flags, 'None'); t0 = 0; s.spans = []
        for t, f, o, *_ in s.rows['own']:
            if t > t0: s.spans.append((t0, t, dict(own)))
            own[f] = o; t0 = t
        s.spans.append((t0, s.length, dict(own)))
    def held(s, own, side): return sum(o == side for o in own.values())
    def at(s, t):
        for a, b, own in s.spans:
            if a <= t < b: return own
        return s.spans[-1][2]
    def standing(s, t, side): own = s.at(t); d = s.held(own, side) - s.held(own, OTHER[side]); return 'ahead' if d > 0 else 'behind' if d < 0 else 'level'
    def leads(s):
        """Score at every tick of three seconds, worked out from who held what."""
        a = b = n = 0; last = None; t = 3.0
        while t <= s.length + 0.1:
            own = s.at(t); a += s.held(own, 'Alpha'); b += s.held(own, 'Bravo'); t += 3; now = a > b and 'Alpha' or b > a and 'Bravo' or None
            if now and last and now != last: n += 1
            last = now or last
        return n
    def reigns(s):
        """Stretches during which one side held more flags than the other."""
        out = []
        for a, b, own in s.spans:
            d = s.held(own, 'Alpha') - s.held(own, 'Bravo'); who = 'Alpha' if d > 0 else 'Bravo' if d < 0 else None
            if who is None: continue
            if out and out[-1][0] == who: out[-1][2] = b
            else: out.append([who, a, b])
        return out
    def tries(s):
        """Somebody stands on a flag that is not theirs: how long, how many, and what came of it."""
        out = []
        for f in s.flags:
            cur = {}
            for r in [r for r in s.rows['on'] if r[1] == f]:
                t, _, owner, _, _, ia, ib = r
                for side, n, foes in (('Alpha', ia, ib), ('Bravo', ib, ia)):
                    if n > 0 and owner != side:
                        c = cur.get(side)
                        if c and t - c['to'] < 2.5: c['to'] = t; c['most'] = max(c['most'], n); c['foes'] = max(c['foes'], foes)
                        else: cur[side] = c = dict(flag=f, side=side, frm=t, to=t, most=n, foes=foes, owner=owner); out.append(c)
        turns = [(t, f, o) for t, f, o, *_ in s.rows['own']]
        for c in out: c['won'] = any(f == c['flag'] and o == c['side'] and c['frm'] - 0.1 <= t <= c['to'] + 2 for t, f, o in turns)
        return out

def report(name, games):
    done = [g for g in games if g.done]; print(f'\n================ {name}: {len(done)} matches'); 
    print('  scores (Alpha-Bravo): ' + ', '.join(f'{g.a:.0f}-{g.b:.0f}' for g in done)); wins = dict(Alpha=sum(g.a > g.b for g in done), Bravo=sum(g.b > g.a for g in done))
    ratio = [min(g.a, g.b) / max(g.a, g.b) for g in done]; lead = [g.leads() for g in done]
    print(f"  Alpha won {wins['Alpha']}, Bravo {wins['Bravo']}, draws {len(done) - sum(wins.values())}; loser's share of the winner's points: median {mid(ratio):.0%}, above 60 % in {sum(r > 0.6 for r in ratio)} of {len(done)}; lead changes {' '.join(map(str, lead))}, median {mid(lead)}, twice or more in {sum(l >= 2 for l in lead)}; length {mean(g.length for g in done) / 60:.1f} min ({max(g.length for g in done) / 60:.1f} longest)")
    total = sum(g.length for g in done); between = {(r[0], r[1]): r[2] for r in done[0].rows['between']}; print('  way between flags: ' + ', '.join(f'{a}-{b} {l:.0f} m' for (a, b), l in between.items() if a < b))
    for side in SIDES:
        m = [r for r in done[0].rows['marker'] if r[0] == 'Spawn' + side]; print(f'  {side} home spawns: ' + ', '.join(f'to {f} {mean(r[4 + i] for r in m if r[4 + i] >= 0):.0f} m' for i, f in enumerate(done[0].flags)))
    for i, f in enumerate(done[0].flags):
        hold = {s: sum(b - a for g in done for a, b, o in g.spans if o[f] == s) for s in SIDES}; turns = {s: sum(1 for g in done for t, x, o, *_ in g.rows['own'] if x == f and o == s) for s in SIDES}
        first = {s: [min([t for t, x, o, *_ in g.rows['own'] if x == f and o == s] or [9999]) for g in done] for s in SIDES}
        tries = {s: [c for g in done for c in g.tries() if c['flag'] == f and c['side'] == s and c['owner'] == OTHER[s]] for s in SIDES}
        print(f'  flag {f}: ' + '; '.join(f"{s} held it {hold[s] / total:.0%}, took it {turns[s] / len(done):.1f} times a match, first after {mid(first[s]):.0f} s, tries on the enemy's flag {len(tries[s]) / len(done):.1f}, won {mean(c['won'] for c in tries[s]):.0%}" for s in SIDES))
    shape = collections.Counter()
    for g in done:
        for a, b, o in g.spans: shape[(g.held(o, 'Alpha'), g.held(o, 'Bravo'))] += b - a
    print('  flags held, Alpha to Bravo: ' + ', '.join(f'{a}:{b} {t / total:.0%}' for (a, b), t in shape.most_common(8)))
    reigns = [r for g in done for r in g.reigns()]; ends = {s: [r[2] - r[1] for g in done for r in g.reigns()[:-1] if r[0] == s] for s in SIDES}
    print(f"  more flags than the other side: changes hands every {total / max(1, sum(len(g.reigns()) - 1 for g in done)):.0f} s; a stretch lasts " + ', '.join(f'{s} {mean(ends[s]):.0f} s (longest {max([r[2] - r[1] for r in reigns if r[0] == s] or [0]):.0f})' for s in SIDES) + '; share of time ' + ', '.join(f'{s} {sum(r[2] - r[1] for r in reigns if r[0] == s) / total:.0%}' for s in SIDES))
    # Why an attempt on the enemy's flag comes to nothing: shot there, or walked off with nobody hurt.
    fate = collections.Counter(); long = collections.defaultdict(list); there = collections.Counter()
    for g in done:
        spot = {r[0]: (r[1], r[3], r[4]) for r in g.rows['flag']}
        for c in g.tries():
            if c['owner'] != OTHER[c['side']]: continue
            x, z, rad = spot[c['flag']]; died = any(r[1] == c['side'] and (r[2] - x) ** 2 + (r[4] - z) ** 2 < (rad + 1.5) ** 2 and c['frm'] - 0.5 <= r[0] <= c['to'] + 1.5 for r in g.rows['kill']); how = 'taken' if c['won'] else 'shot there' if died else 'left'
            fate[how] += 1; fate[how, 'alone'] += c['most'] == 1; fate[how, 'foe in the ring'] += c['foes'] > 0; long[how].append(c['to'] - c['frm'] + 1)
        for r in g.rows['pos']:
            for f, (x, z, rad) in spot.items():
                if (r[2] - x) ** 2 + (r[4] - z) ** 2 < rad ** 2 and g.at(r[0])[f] == OTHER.get(r[1]): there[r[5]] += 1
    n = sum(fate[h] for h in ('taken', 'shot there', 'left')); print('  attempts on an enemy flag: ' + '; '.join(f"{h} {fate[h] / max(1, n):.0%} (after {mean(long[h]):.0f} s, alone {fate[h, 'alone'] / max(1, fate[h]):.0%}, foe in the ring {fate[h, 'foe in the ring'] / max(1, fate[h]):.0%})" for h in ('taken', 'shot there', 'left')) + '; busy there with ' + ', '.join(f'{k} {v / max(1, sum(there.values())):.0%}' for k, v in there.most_common(5)))
    for state in ('ahead', 'behind'):
        for s in SIDES:
            secs = sum(b - a for g in done for a, b, o in g.spans if g.standing(a, s) == state); sp = [(g, r) for g in done for r in g.rows['spawn'] if r[1] == s and r[0] > 1 and g.standing(r[0], s) == state]
            near = collections.Counter(g.flags[min(range(3), key=lambda i: r[6 + i] if r[6 + i] >= 0 else 999)] for g, r in sp); goal = [min([r[6 + i] for i, f in enumerate(g.flags) if g.at(r[0])[f] != s and r[6 + i] >= 0] or [0]) for g, r in sp]
            kills = sum(1 for g in done for r in g.rows['kill'] if r[7] == s and r[1] != s and g.standing(r[0], s) == state); deaths = sum(1 for g in done for r in g.rows['kill'] if r[1] == s and r[7] != s and g.standing(r[0], s) == state)
            pos = [(g, r) for g in done for r in g.rows['pos'] if r[1] == s and g.standing(r[0], s) == state]; ticks = len({(id(g), r[0]) for g, r in pos}) or 1; going = collections.Counter(r[6] for g, r in pos if r[5] == 'Objective')
            print(f"  {s:5} {state:6} {secs / total:4.0%} of the time: kills per death {kills / max(1, deaths):.2f}; comes back nearest to " + ' '.join(f'{f} {near[f] / max(1, len(sp)):.0%}' for f in g.flags) + f', {mean(goal):.0f} m from a flag to take, {mean(r[5] for g, r in sp):.0f} m from an enemy; alive {len(pos) / ticks:.1f}, going for ' + ' '.join(f'{f} {going[f] / ticks:.1f}' for f in g.flags))

STREAKS = ('mortar', 'gunship', 'nuke')
def kills(name, games):
    """Modes that count kills. Places are told as the way across: 0 = the middle of a side's own home spawns, 10 = the middle of the other side's."""
    done = [g for g in games if g.done]; n = len(done); print(f'\n================ {name}: {n} matches decided by kills'); lead = []
    for g in done:
        m = {s: [r for r in g.rows['marker'] if r[0] == 'Spawn' + s] for s in SIDES}; g.home = {s: (mean(r[1] for r in m[s]), mean(r[3] for r in m[s])) for s in SIDES}
        score = dict(Alpha=0, Bravo=0); last = None; c = 0
        for r in g.rows['kill']:
            if r[7] != r[1]: score[r[7]] += 1
            now = max(SIDES, key=score.get) if score['Alpha'] != score['Bravo'] else last; c += now != last and last is not None; last = now
        lead.append(c)
    def across(g, side, x, z): (ax, az), (bx, bz) = g.home[side], g.home[OTHER[side]]; dx, dz = bx - ax, bz - az; return 10 * ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)
    a, b = [g.a for g in done], [g.b for g in done]; d = [y - x for x, y in zip(a, b)]; spread = (sum((x - mean(d)) ** 2 for x in d) / max(1, n - 1) / n) ** 0.5
    print('  scores (Alpha-Bravo): ' + ', '.join(f'{x:.0f}-{y:.0f}' for x, y in zip(a, b)) + f"\n  Alpha won {sum(x < 0 for x in d)}, Bravo {sum(x > 0 for x in d)}, draws {sum(x == 0 for x in d)}; on average {mean(a):.0f}-{mean(b):.0f}, Bravo {mean(d):+.1f} (chance alone \u00b1{spread:.1f}); a match is won by {mean(map(abs, d)):.0f}; lead changes {' '.join(map(str, lead))}; length {mean(g.length for g in done) / 60:.1f} min")
    print(f"  Alpha's home around x {done[0].home['Alpha'][0]:.0f}, z {done[0].home['Alpha'][1]:.0f}, Bravo's around x {done[0].home['Bravo'][0]:.0f}, z {done[0].home['Bravo'][1]:.0f}")
    for s in SIDES:
        k = [(g, r) for g in done for r in g.rows['kill'] if r[7] == s and r[1] != s]; first = [(g, r) for g, r in k if r[0] < 40]; back = [(g, r) for g in done for r in g.rows['spawn'] if r[1] == s and r[0] > 1]; pos = [(g, r) for g in done for r in g.rows['pos'] if r[1] == s]
        died = collections.Counter(min(9, max(0, int(across(g, s, r[2], r[4])))) for g in done for r in g.rows['kill'] if r[1] == s); at = collections.Counter(min(9, max(0, int(across(g, s, r[2], r[4])))) for g, r in pos); half = [min([r[0] for r in g.rows['pos'] if r[1] == s and across(g, s, r[2], r[4]) > 5] or [999]) for g in done]
        print(f"  {s}: kills a match by guns {sum(r[13] not in STREAKS for g, r in k) / n:.1f}, by streaks {' '.join(f'{w} {sum(r[13] == w for g, r in k) / n:.1f}' for w in STREAKS)}; in the first 40 s {len(first) / n:.1f}; someone past the middle after {mid(half):.0f} s; comes back {mean(r[5] for g, r in back):.0f} m from an enemy, {mean(across(g, s, r[2], r[4]) for g, r in back):.1f} of the way across" + '\n     lives at  ' + ' '.join(f'{at[i] / max(1, len(pos)):4.0%}' for i in range(10)) + '\n     dies at   ' + ' '.join(f'{died[i] / max(1, sum(died.values())):4.0%}' for i in range(10)))

if len(sys.argv) < 2: sys.exit(__doc__)
found = collections.defaultdict(list)
for d in sys.argv[1].split(','):
    for p in sorted(glob.glob(os.path.join(d, '*_[0-9][0-9].csv'))): found[os.path.basename(p)[:-7]].append(Game(p))
for name, games in found.items():
    if len(sys.argv) < 3 or name == sys.argv[2]: (report if any(g.rows['own'] for g in games) else kills)(name, games)
