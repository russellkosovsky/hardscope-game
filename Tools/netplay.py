#!/usr/bin/env python3
"""Several games on this Mac play together, without windows and without the real network (127.0.0.1 only), in made-up weather. At the end what each of them saw is compared (Tools/netcompare.py).
  python3 -I Tools/netplay.py <outdir> [options]
    --plan "tdm@MP_Drydock;ffa@MP_Outpost;snipers@MP_Highline"   matches, one after the other   (or --mode tdm --map MP_Drydock [--matches 3])
    --guests 3      1 to 3, the host comes on top; at most 4 games run at once
    --bots 6        soldiers a side, people included      --score 40  --time 240   when a match is over
    --lag 60 --jitter 10 --loss 2     milliseconds there and back, largest extra delay, percent lost each way
    --leave k:s     guest k (0 = the host) goes by the menu, s seconds after play has begun; k:class while the class is picked, k:countdown before play
    --kill k:s      the same by SIGKILL: a Mac that vanishes
    --late k        guest k comes only when the first match is running, and is in for the second
    --crowd 10      so many pretend guests on top (whole guests on the wire, without a game round them), for matches of up to twelve; --churn 12  every so many seconds one of them goes or falls silent, and comes in again
    --friends       everybody on one side, against bots
    --grant 6       every six seconds the host gives somebody a killstreak     --nuke 40  the last guest gets the nuke after so many seconds
    --find          guests find the game in the list by themselves instead of being given the address
    --rubbish k     game k feeds its own match with spoilt messages for half a minute; nothing is compared, but no game may stumble
    --arms gl6      everybody carries this gun too, and flashes or smoke in plenty
    --plan "zm@ZM_Blackridge" --from 5     a night of Zombies (scenario NetNight, test hands on every Mac) from this round on, for --time seconds; alone in its plan. --mortal: whoever falls is down, else health comes back; with --clumsy they are struck down in turn, and help each other; --house: guest 1 walks round the house and uses everything; --falls: down, helped, out and back by a script; --drops: every power-up, picked up by the host and by guests; --full: hounds and Brutes too; --slow k:90: guest k has its map in so late; --meter 28: nobody shoots, and the host's picture is timed from 28 of the dead on (p0/meter.txt), the guests draw nothing
    --pictures 2    a match and game     --fps 60     --port 47900     --base <commit>     --no-make  use the game as it was put together last time
Uses the finished game with this copy's code in it, like Tools/app.py. Stops only what it has started."""
import fcntl, glob, json, os, re, signal, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); sys.path.insert(0, ROOT + '/Tools')
import app, netcompare
def status(out):
    try: return open(f'{out}/status.txt').read()
    except OSError: return ''
def pair(s): k, t = s.split(':'); return int(k), t if t in ('class', 'countdown') else float(t)
def stood(out):
    """The longest time a game stood still between the first and the last second of play: such a Mac says nothing about the network. The second in which all bodies are made, before play, is not in it."""
    worst = 0.0
    for f in glob.glob(f'{out}/p*/match*.tsv') + glob.glob(f'{out}/p*/night*.tsv'):
        lines = [l.rstrip('\n').split('\t') for l in open(f, errors='replace') if l[:2] in ('T\t', 'F\t', 'W\t')]; begin = min((float(l[1]) for l in lines if l[0] == 'F' and l[2] == 'Playing'), default=1e18); end = min((float(l[1]) for l in lines if l[0] == 'W'), default=1e18)
        worst = max([worst] + [float(l[2]) for l in lines if l[0] == 'T' and begin < float(l[1]) < end])
    return worst
def main(a):
    o = lambda k, d=None: app.opt(a, k, d); find = '--find' in a; friends = '--friends' in a; ready = '--no-make' in a; meter = o('--meter'); a[:] = [x for x in a if x not in ('--find', '--no-make', '--friends')]
    mode, where, n = o('--mode', 'tdm'), o('--map', 'MP_Drydock'), int(o('--matches', '1')); plan = o('--plan') or ';'.join([f'{mode}@{where}'] * n); guests = int(o('--guests', '3')); lag, jitter, loss = float(o('--lag', '5')), float(o('--jitter', '0')), float(o('--loss', '0'))
    arms = o('--arms'); crowd, churn = int(o('--crowd', '0')), o('--churn'); rubbish = o('--rubbish'); bots, score, length, fps, port, pics, base = o('--bots', '6'), o('--score'), float(o('--time', '240')), o('--fps', '60'), o('--port', str(20000 + os.getpid() % 20000)), o('--pictures', '0'), o('--base'); leave, kill, late, grant, nuke = o('--leave'), o('--kill'), o('--late'), o('--grant'), o('--nuke')
    dark = plan.startswith('zm@'); level = o('--from', '1'); more = [x for k, x in (('--mortal', '-hsMortal'), ('--house', '-hsHouse'), ('--falls', '-hsFalls'), ('--drops', '-hsDrops'), ('--full', '-hsFull'), ('--clumsy', '-hsClumsy')) if k in a]; a[:] = [x for x in a if x not in ('--mortal', '--house', '--falls', '--drops', '--full', '--clumsy')]
    if dark and ';' in plan: sys.exit('one night at a time')
    slow = o('--slow'); slow = pair(slow) if slow else None
    if len(a) != 1 or a[0].startswith('-') or not 1 <= guests <= 3: sys.exit(__doc__)
    out = os.path.abspath(a[0]); os.makedirs(out, exist_ok=True); lock = open(f'{ROOT}/.swarm_app.lock', 'w'); fcntl.flock(lock, fcntl.LOCK_EX); ready or app.make(base); turn = app.turn(); matches = plan.count(';') + 1
    leave = pair(leave) if leave else None; kill = pair(kill) if kill else None; late = int(late) if late else None; games = {}; killed = {}; began = time.time(); slept = 0.0
    def start(k):
        d = f'{out}/p{k}'; subprocess.run(['/bin/rm', '-rf', d], check=True); os.makedirs(d)
        args = [f'{app.APP}/Contents/MacOS/HARDSCOPE', '-batchmode', '-scenario', 'NetPlay', '-hsOut', d, '-hsSeconds', str(int(matches * (length + 120))), '-hsFixed', '0', '-logFile', f'{d}/player.log', '-hsNetLocal', '-hsNetPort', port, '-hsNetAddress', f'127.0.0.1:{port}',
                '-hsNetRole', 'guest' if k else 'host', '-hsNetNumber', str(k), '-hsNetPeople', str(guests + 1 + crowd - (late is not None)), '-hsNetPlan', plan, '-hsNetBots', bots, '-hsNetTime', str(length), '-hsNetFps', fps, '-hsNetPictures', pics, '-hsNetLag', str(lag), '-hsNetJitter', str(jitter), '-hsNetLoss', str(loss)]
        if dark: args[args.index('NetPlay')] = 'NetNight'; args += ['-hsNotes', '-hsMap', plan[3:], '-hsFrom', level] + [y for x in more for y in (x, '1')]
        if meter: args += ['-hsGentle', '1'] + (['-nographics'] if k else ['-hsMeter', meter, '-force-gfx-jobs', 'native'])
        if meter and k == 0: args[args.index('-hsNetFps') + 1] = '1000'
        if slow and slow[0] == k: args += ['-hsNetSlow', str(slow[1])]
        if score: args += ['-hsNetScore', score]
        if grant: args += ['-hsNetGrant', grant]
        if nuke: args += ['-hsNetNuke', nuke]
        if arms: args += ['-hsNetArms', arms]
        if crowd and k == 0: args += ['-hsNetCrowd', str(crowd)] + (['-hsNetChurn', churn] if churn else [])
        if find: args += ['-hsNetFind', '1']
        if friends: args += ['-hsNetFriends', '1']
        if late is not None and k == 0: args += ['-hsNetPeople1', str(guests + 1 + crowd)]
        if late == k: args += ['-hsNetLate', '1']
        if leave and leave[0] == k: args += ['-hsNetLeave' if isinstance(leave[1], float) else '-hsNetLeaveIn', str(leave[1])]
        if rubbish == str(k): args += ['-hsNetRubbish', '1']
        games[k] = subprocess.Popen(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True, preexec_fn=None if os.environ.get('HS_ALONE') else lambda: os.nice(8))  # as app.py: polite, but not when the lead has given us the Mac
    def stop(p, how):
        if p.poll() is None:
            try: os.killpg(p.pid, how)
            except ProcessLookupError: pass
    try:
        start(0)
        while 'open' not in status(f'{out}/p0') and games[0].poll() is None and time.time() - began < 90: time.sleep(0.5)
        for k in range(1, guests + 1):
            if k != late: start(k); time.sleep(0.4)
        limit = 900 + matches * (length + 240); given = False; played = None; tick = time.time()
        while any(p.poll() is None for p in games.values()):
            time.sleep(0.5); now = time.time()
            if os.path.exists(app.S + '/owner.asleep') or now - tick > 5: slept += now - tick  # the owner plays and our jobs rest, or the whole Mac has been asleep
            tick = now
            if played is None and (' playing' if dark else 'match 0 playing') in status(f'{out}/p0'): played = now
            if played and late is not None and late not in games and now - played > 6: start(late)
            if played and kill and kill[0] not in killed and now - played > kill[1]: killed[kill[0]] = True; stop(games[kill[0]], signal.SIGKILL)
            if now - began - slept > limit: print(f'given up after {limit:.0f} s'); given = True; break
    finally:
        for p in games.values(): stop(p, signal.SIGTERM)
        time.sleep(1)
        for p in games.values(): stop(p, signal.SIGKILL)
        for p in games.values(): p.wait()
        turn.close()
    print(f'== {plan}, {guests} guests, {lag:g} ms, {jitter:g} ms jitter, {loss:g} % loss: {time.time() - began:.0f} s{f", everything rested for {slept:.0f} s of it (the owner played, or the Mac slept): do not trust this run" if slept else ""}. {out}'); wrong = 0
    for k, p in sorted(games.items()):
        d = f'{out}/p{k}'; r = open(f'{d}/report.txt', errors='replace').read() if os.path.exists(f'{d}/report.txt') else None; fails = [l for l in (r or '').splitlines() if 'FAIL' in l and 'RESULT' not in l or 'ERROR' in l]
        if k in killed: print(f'  game {k}: killed on purpose'); continue
        if r is None: wrong += 1; print(f'  game {k}: NO REPORT (exit {p.returncode}), last: {status(d).strip().splitlines()[-1:]}'); print(*('      ' + l[:200] for l in dict.fromkeys(l for l in open(f'{d}/player.log', errors='replace').read().splitlines() if 'Exception' in l)), sep='\n') if os.path.exists(f'{d}/player.log') else None
        for l in fails[:12]: wrong += 1; print(f'  game {k}: {l[5:330]}')
    if 0 in killed: rows = []; print('  the host was killed: nothing to compare, the guests say how it went')
    elif rubbish: rows = [None] * matches
    else: rows = netcompare.run(out, lag, jitter); wrong += sum(len(b) for _, b in rows)
    if len(rows) < matches and not (leave and leave[0] == 0) and not (kill and kill[0] == 0): wrong += 1; print(f'  only {len(rows)} of {matches} matches were written')
    json.dump([(r, b) for r, b in rows if r], open(f'{out}/rows.json', 'w')) if rows and rows[0] else None
    long = stood(out)
    if given: print(f'NOT JUDGED: stopped by this tool after {limit:.0f} s, before the games were through ({wrong} things wrong). A busy Mac, or a game that hangs: look at status.txt'); return 3
    if long > 1 or slept: print(f'NOT COUNTED: a game stood still for {long:.1f} s{f", everything rested for {slept:.0f} s" if slept else ""}, this Mac is too busy or asleep ({wrong} things wrong)'); return 3
    print(f'GREEN, longest frame {long:.2f} s' if not wrong else f'RED: {wrong} things wrong, longest frame {long:.2f} s'); return 1 if wrong else 0
if __name__ == '__main__': sys.exit(main(sys.argv[1:]))
