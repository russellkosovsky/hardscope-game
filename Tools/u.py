#!/usr/bin/env python3
"""Run Unity headless without stepping on anyone. At most HS_SLOTS (6) editors run on this Mac at once; extra calls wait for a slot.
  python3 -I Tools/u.py import                         import new assets and compile
  python3 -I Tools/u.py method Namespace.Class.Method [--timeout 900] [-- extra unity args]
  python3 -I Tools/u.py shots <scene.unity> <outdir> [--views "name:x,y,z,yaw,pitch[,fov];..."] [--size 1600x900]
  python3 -I Tools/u.py perf <scene> [--views "..."] [--levels 0,1,2,3] [--size 1728x1117]     render time per view (default level 2 = High)
  python3 -I Tools/u.py play <scenario> <outdir> [--seconds 60] [--scene MP_Drydock] [--fixed 60]
  python3 -I Tools/u.py test [EditMode|PlayMode] [--filter Name]
Prints compile errors, exceptions and every log line starting with [HS]. Full log: Logs/u_<label>.log"""
import shutil, fcntl, os, re, signal, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
UNITY = '/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity'
SLOTS = int(os.environ.get('HS_SLOTS', '6')); sys.path.insert(0, ROOT + '/Tools'); from where import folder; SD = folder('slots')
def opt(a, k, d=None):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d
def slot():
    """First come, first served: take a ticket, and only try for a slot once no older ticket is still waiting."""
    if os.environ.get('HS_ALONE'): return None # inside a quiet window for measurements, see quiet.py in the scratchpad
    q = SD + '/queue'; os.makedirs(q, exist_ok=True); t0 = time.time(); said = low = False; mine = f'{time.time_ns()}-{os.getpid()}'; open(f'{q}/{mine}', 'w').close()
    def alive(t):
        try: os.kill(int(t.split('-')[1]), 0); return True
        except (OSError, ValueError, IndexError): return False
    try:
        while True:
            line = sorted(os.listdir(q)); first = next((t for t in line if t == mine or alive(t)), mine)
            for t in line:
                if t < first and not alive(t):
                    try: os.remove(f'{q}/{t}')
                    except OSError: pass
            if first == mine and shutil.disk_usage(ROOT).free < 8e9: # never fill the owner's disk: wait here instead of failing
                if not low: print('under 8 GB of disk left, waiting until there is room again (delete your own old builds and downloads)...', flush=True); low = True
                time.sleep(5); continue
            if first == mine:
                for i in range(SLOTS):
                    f = open(f'{SD}/slot{i}', 'w')
                    try:
                        fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
                        if said: print(f'(waited {time.time() - t0:.0f}s for a Unity slot)')
                        return f
                    except OSError: f.close()
            if not said: print(f'waiting for a free Unity slot, {sum(alive(t) for t in line if t < mine)} ahead...', flush=True); said = True
            time.sleep(2)
    finally:
        try: os.remove(f'{q}/{mine}')
        except OSError: pass
def patient(p, limit):
    """p.wait(limit), but the time in which the owner plays and our jobs are asleep (S/owner.asleep) does not count."""
    t = time.time()
    while True:
        try: return p.wait(min(5, limit))
        except subprocess.TimeoutExpired:
            now = time.time(); limit -= 0 if os.path.exists(os.path.dirname(SD) + '/owner.asleep') else now - t; t = now
            if limit <= 0: raise
def run(label, args, timeout):
    lock = os.path.join(ROOT, 'Temp', 'UnityLockfile')
    pl = open(os.path.join(ROOT, '.swarm_unity.lock'), 'w'); fcntl.flock(pl, fcntl.LOCK_EX)  # one editor per project copy
    s = slot(); log = os.path.join(ROOT, 'Logs', f'u_{label}.log'); os.makedirs(os.path.dirname(log), exist_ok=True)
    if os.path.exists(log): os.remove(log)
    t = time.time()
    p = subprocess.Popen([UNITY, '-batchmode', '-projectPath', ROOT, '-logFile', log] + args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
    try: rc = patient(p, timeout)
    except subprocess.TimeoutExpired:
        os.killpg(p.pid, signal.SIGTERM); time.sleep(3)
        if p.poll() is None: os.killpg(p.pid, signal.SIGKILL)
        rc = 'TIMEOUT'
    txt = open(log, errors='replace').read() if os.path.exists(log) else ''
    seen = set(); lines = txt.splitlines(); shown = 0
    for i, l in enumerate(lines):
        if re.search(r'error CS\d+|: error:|Shader error|^\[HS\]|Exception:|Exception$|Assertion failed|Scripts have compiler errors|^Error |Aborting batchmode', l) and l not in seen and 'Licensing' not in l:
            seen.add(l); print(l[:400]); shown += 1
            if 'Exception' in l and not l.startswith('[HS]'):
                for m in lines[i + 1:i + 5]:
                    if m.strip(): print('      ' + m.strip()[:200])
            if shown > 120: print('... more in the log'); break
    print(f'== {label}: exit {rc} in {time.time() - t:.0f}s. Log {log}')
    return 0 if rc == 0 else 1
a = sys.argv[1:]
if not a: sys.exit(__doc__)
extra = []
if '--' in a: i = a.index('--'); extra = a[i + 1:]; a = a[:i]
to = int(opt(a, '--timeout', '900')); cmd = a[0]; M = '-executeMethod'
if cmd == 'import': rc = run('import', ['-quit'] + extra, to)
elif cmd == 'method': rc = run(a[1].split('.')[-2] + '_' + a[1].split('.')[-1], ['-quit', M, a[1]] + extra, to)
elif cmd == 'shots':
    v = opt(a, '--views', ''); sz = opt(a, '--size', '1600x900'); out = os.path.abspath(a[2]); os.makedirs(out, exist_ok=True)
    rc = run('shots', ['-quit', M, 'Hardscope.EditorTools.Shots.Run', '-hsScene', a[1], '-hsOut', out, '-hsViews', v, '-hsSize', sz] + extra, to)
elif cmd == 'perf':
    v = opt(a, '--views', ''); lv = opt(a, '--levels', '2'); sz = opt(a, '--size', '1728x1117')
    rc = run('perf', ['-quit', M, 'Hardscope.EditorTools.Shots.Perf', '-hsScene', a[1], '-hsViews', v, '-hsLevels', lv, '-hsSize', sz] + extra, to)
elif cmd == 'play':
    sec = opt(a, '--seconds', '60'); sc = opt(a, '--scene', ''); fx = opt(a, '--fixed', '60'); out = os.path.abspath(a[2]); os.makedirs(out, exist_ok=True)
    if os.path.exists(old := os.path.join(out, 'report.txt')): os.remove(old) # a hung run must not pass on last time's report
    rc = run('play_' + a[1], [M, 'Hardscope.EditorTools.PlayRunner.Run', '-scenario', a[1], '-hsOut', out, '-hsSeconds', sec, '-hsScene', sc, '-hsFixed', fx] + extra, to)
elif cmd == 'test':
    mode = a[1] if len(a) > 1 and not a[1].startswith('--') else 'EditMode'; f = opt(a, '--filter'); res = os.path.join(ROOT, 'Logs', 'test_' + mode + '.xml')
    if os.path.exists(res): os.remove(res)
    rc = run('test_' + mode, ['-runTests', '-testPlatform', mode, '-testResults', res] + (['-testFilter', f] if f else []) + extra, to)
    if os.path.exists(res):
        x = open(res).read(); print(re.search(r'<test-run[^>]*', x).group(0)[:300])
        for m in re.finditer(r'<test-case[^>]*fullname="([^"]+)"[^>]*result="Failed".*?<message><!\[CDATA\[(.*?)\]\]>', x, re.S): print('FAILED', m.group(1), '-', m.group(2).strip()[:300])
else: sys.exit(__doc__)
sys.exit(rc)
