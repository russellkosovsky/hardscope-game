#!/usr/bin/env python3
"""Runs a scenario in the finished game, several games at once, and catches one that stops answering for good: takes its stacks (sample) and stops it.
  python3 -I Tools/app.py make                                                  first: this copy's code in the finished game
  python3 -I Tools/hangwatch.py <Scenario> <outdir> [--games 6] [--minutes 20] [--quiet 30] [--nice 8] [-- extra game args]
The scenario must write a file "beat" to its -hsOut while it is alive (see Heartbeat.cs). A game without a beat for --quiet seconds counts as hung: <outdir>/<n>/hang.txt has its stacks."""
import fcntl, os, re, signal, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT); sys.path.insert(0, ROOT + '/Tools'); from where import WORK as S; EXE = '.swarm/app/HARDSCOPE.app/Contents/MacOS/HARDSCOPE'
def opt(a, k, d):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d
def slot():
    """A place for a running game, shared with Tools/app.py. None: all taken, or somebody measures."""
    try:
        if float(open(f'{S}/quiet').read().split()[1]) > time.time(): return None
    except (OSError, ValueError, IndexError): pass
    try: n = int(open(f'{S}/slots/apps_at_once').read())
    except (OSError, ValueError): n = 2
    for i in range(n):
        f = open(f'{S}/slots/app{i}', 'a')
        try: fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB); return f
        except OSError: f.close()

a = sys.argv[1:]; extra = []
if '--' in a: i = a.index('--'); extra = a[i + 1:]; a = a[:i]
games, minutes, quiet = int(opt(a, '--games', '6')), float(opt(a, '--minutes', '20')), float(opt(a, '--quiet', '30')); nice = int(opt(a, '--nice', '8'))
if len(a) < 2: sys.exit(__doc__)
name, out = a[0], os.path.abspath(a[1]); end = 0; run = {}  # the clock starts with the first game, not with the wait for a place
more = lambda: n < games and (not end or time.time() < end); n = hung = 0; bad = 0
def frozen(g):
    """A waiting thread stands in the kernel, a working one moves. One that does neither has been stopped from outside: the garbage collector does that to all threads that ever ran C#."""
    txt = open(g['out'] + '/hang.txt', errors='replace').read() if os.path.exists(g['out'] + '/hang.txt') else ''; most = int((re.search(r'^\s+(\d+) Thread_', txt, re.M) or [0, 0])[1]); top = txt.split('Sort by top of stack')[-1].split('Binary Images')[0]
    names = [m[1].strip() for m in re.finditer(r'^\s+(.+?)\s+\(in (?!libsystem_kernel)[^)]*\)\s+(\d+)$', top, re.M) if int(m[2]) >= most > 0]; return ', frozen in ' + ', '.join(names) if names else ''
def report(p, how): txt = open(p['out'] + '/player.log', errors='replace').read() if os.path.exists(p['out'] + '/player.log') else ''; last = re.findall(r'^\[HS\] (?:tally|RESULT).*', txt, re.M)[-2:]; beat = open(p['out'] + '/beat').read() if os.path.exists(p['out'] + '/beat') else 'no beat'; print(f"game {p['n']}: {how} after {time.time() - p['t']:.0f} s | {beat} | {' | '.join(last)}", flush=True)
try:
    while run or more():
        if more() and (lock := slot()):
            end = end or time.time() + minutes * 60
            d = f'{out}/{n}'; os.makedirs(d, exist_ok=True)
            for f in ('beat', 'hang.txt', 'player.log', 'report.txt'):
                if os.path.exists(f'{d}/{f}'): os.remove(f'{d}/{f}')
            p = subprocess.Popen([EXE, '-batchmode', '-scenario', name, '-hsOut', d, '-hsSeconds', str(int(minutes * 60)), '-hsFixed', '60', '-logFile', d + '/player.log'] + extra, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True, preexec_fn=lambda: os.nice(nice))
            run[n] = dict(p=p, out=d, t=time.time(), n=n, lock=lock); n += 1
        for k, g in list(run.items()):
            rc = g['p'].poll(); beat = max(g['t'] + 60, os.path.getmtime(g['out'] + '/beat') if os.path.exists(g['out'] + '/beat') else 0)
            if rc is not None: report(g, f'ended with {rc}'); bad += rc != 0
            elif time.time() - beat > quiet:
                hung += 1; subprocess.run(['/usr/bin/sample', str(g['p'].pid), '1', '-file', g['out'] + '/hang.txt'], capture_output=True, timeout=120); stands = frozen(g); report(g, f"HUNG ({g['out']}/hang.txt{stands})" if os.path.exists(g['out'] + '/hang.txt') else 'NO BEAT, but no stacks either (disk full? then the beat could not be written)'); os.killpg(g['p'].pid, signal.SIGKILL); g['p'].wait()
            else: continue
            g['lock'].close(); del run[k]
        time.sleep(1)
finally:
    for g in run.values(): os.killpg(g['p'].pid, signal.SIGKILL)
print(f'== {n} games, {hung} hung, {bad} failed'); sys.exit(1 if hung or bad else 0)
