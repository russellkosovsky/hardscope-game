#!/usr/bin/env python3
"""Proves that the Mac's click always comes back.
  python3 -I guard_test.py <build>/fake fake            every case on a stand-in switch (a file)
  python3 -I guard_test.py <build>/fake random [n]      n games on a slow, late and unreliable stand-in that die, hang or lose their helper at random moments
  python3 -I guard_test.py <build>/fake minute          a switch that does not move for more than a minute: the helper never gives up
  python3 -I guard_test.py <build>/fake app             the same helper inside a real app that macOS started, killed while the switch is very slow
  python3 -I guard_test.py <build>/fake hand            the owner's hand test in its pretend mode: right and wrong answers, no answer, window closed, killed
  python3 -I guard_test.py <build>/real read            only reads the real switch
  python3 -I guard_test.py <build>/real live <log folder> [seconds to wait] [rounds]
      the real switch. Only after 30 s without any input and with less than 6 GB of swap in use; stops at once when input arrives. Before anything is silenced in a case,
      a separate process is armed that turns the click on after 5 s whatever happens; it is only dismissed once the click was read back as normal. Every log stays in the folder."""
import atexit, ctypes, fcntl, os, random, re, shutil, signal, subprocess, sys, tempfile, threading, time
BUILD, MODE, ARGS = os.path.abspath(sys.argv[1]), sys.argv[2], sys.argv[3:]; LIVE = MODE == 'live'; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import folder; LOCK = folder('') + 'pad.lock'
now = lambda: time.clock_gettime_ns(time.CLOCK_UPTIME_RAW) / 1e9
idle = ctypes.CDLL('/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics').CGEventSourceSecondsSinceLastEventType; idle.restype = ctypes.c_double; idle.argtypes = [ctypes.c_int32, ctypes.c_uint32]
quiet = lambda: idle(1, 0xFFFFFFFF)
swap = lambda: float(re.search(r'used = ([\d.]+)M', subprocess.run(['sysctl', '-n', 'vm.swapusage'], capture_output=True, text=True).stdout).group(1)) / 1024
class Touched(Exception): pass
class Failed(Exception): pass
def wait(s, until=None):
    t = now()
    while now() - t < s:
        if LIVE and quiet() < 0.5: raise Touched()
        if until and until(): return True
        time.sleep(0.01)
    return until is None
def ok(name, good, note=''):
    print(('PASS ' if good else 'FAIL ') + name + (': ' + note if note else ''), flush=True)
    if not good: raise Failed(name)
libc = ctypes.CDLL(None)
def running(): # every process of this build, told by its file: also one that has not written a word yet
    p = (ctypes.c_int * 20000)(); n = libc.proc_listpids(1, 0, p, ctypes.sizeof(p)) // 4; b = ctypes.create_string_buffer(4096); mine = os.path.realpath(BUILD) + '/'
    return [i for i in p[:n] if i > 0 and libc.proc_pidpath(i, b, 4096) > 0 and b.value.decode(errors='replace').startswith(mine)]
def kill(pid, sig=signal.SIGKILL):
    try: os.kill(pid, sig)
    except ProcessLookupError: pass

class Rig:
    """One folder with its own switch, note, trace, game and helper."""
    all = []
    def __init__(s, helper=None, folder=None, **harsh):
        s.keep = folder is not None; s.dir = folder or tempfile.mkdtemp(prefix='clickguard'); os.makedirs(s.dir, exist_ok=True); build = BUILD
        s.note, s.switch, s.log, s.starts, s.tracefile = (s.dir + '/' + x for x in ('trackpad-click-is-off.txt', 'switch', 'game', 'starts', 'trace'))
        if helper is not None: # a copy whose helper is this script, or missing if ''
            os.makedirs(s.dir + '/b/MacOS'); os.makedirs(s.dir + '/b/Helpers'); shutil.copy2(build + '/MacOS/click_test', s.dir + '/b/MacOS/'); build = s.dir + '/b'
            if helper: open(build + '/Helpers/hs_clickhelper', 'w').write('#!/bin/sh\necho $$ >> "$HS_STARTS"\n' + helper + '\n'); os.chmod(build + '/Helpers/hs_clickhelper', 0o755)
        s.help, s.body = build + '/Helpers/hs_clickhelper', build + '/MacOS/click_test'; s.calm = dict(os.environ, HS_FAKE_CLICK=s.switch); s.env = dict(s.calm, HS_STARTS=s.starts, HS_CLICK_TRACE=s.tracefile, **{'HS_FAKE_' + k: str(v) for k, v in harsh.items()})
        s.watch = None; s.games = []; s.dogs = []; Rig.all.append(s); atexit.register(s.end)
    def put(s, *v): open(s.switch + '.new', 'w').write(''.join(f'{100 + i} {x}\n' for i, x in enumerate(v))); os.rename(s.switch + '.new', s.switch)
    def raw(s): return [int(l.split()[1]) for l in open(s.switch) if l.strip()]
    def status(s): return subprocess.run([s.help, '--status'], capture_output=True, text=True, timeout=20, env=s.calm).stdout.strip().replace('\n', '; ')
    def normal(s): t = s.status(); return 'on (normal)' in t and 'OFF' not in t and 'not readable' not in t
    def game(s, seconds, *more, **env): p = subprocess.Popen([s.body, 'game', s.dir, str(seconds), *more], stdout=open(s.log, 'w'), env=dict(s.env, **env)); s.games.append(p); return p
    def state(s): l = [x for x in open(s.log).read().split('\n')[:-1] if ' state ' in x]; return int(l[-1].split()[2]) if l else None
    def said(s, state): return f'state {state}\n' in open(s.log).read()
    def trace(s, since=0): return [(float(t), int(p), w) for t, p, w in (l.split(' ', 2) for l in (open(s.tracefile).read().split('\n')[:-1] if os.path.exists(s.tracefile) else [])) if float(t) >= since]
    def did(s, what, since=0): return any(what in w for _, _, w in s.trace(since))
    def helpers(s): return [p for p in {p for _, p, w in s.trace() if w == 'helper: starts'} if subprocess.run(['ps', '-o', 'ucomm=', '-p', str(p)], capture_output=True, text=True).stdout.strip().startswith('hs_clickhelper')]
    def noted(s): return os.path.exists(s.note)
    def look(s): s.eye = open(s.dir + '/watch', 'w+'); s.watch = subprocess.Popen([s.body, 'watch'], stdout=s.eye, env=s.calm); wait(5, s.lines)
    def lines(s): return [(float(l.split()[0]), l.split()[1:]) for l in open(s.dir + '/watch').read().split('\n')[:-1] if l.strip()]
    def off(s): return any(v.endswith('=0') for v in s.lines()[-1][1])
    def on(s): return bool(s.lines()[-1][1]) and all(v.endswith('=1') for v in s.lines()[-1][1])
    def timeline(s, since, title='', until=9e9):
        rows = [(t, w) for t, _, w in s.trace(since) if t < until] + [(t, 'seen from outside: ' + ' '.join(v)) for t, v in (s.lines() if s.watch else []) if since <= t < until]
        print(f'     {title}  ' + ', '.join(f'{(t - since) * 1000:.0f} ms {w}' for t, w in sorted(rows)), flush=True)
    def end(s):
        if s not in Rig.all: return
        Rig.all.remove(s)
        for p in s.games: p.poll() is None and (p.kill(), p.wait())
        if s.watch: s.watch.kill(); s.watch.wait(); s.watch = None
        if s.keep: return
        time.sleep(0.05); [kill(p) for p in s.helpers()]; shutil.rmtree(s.dir, ignore_errors=True)
    def explain(s):
        print(f'     {s.dir}: helpers {s.helpers()}, note {s.noted()}, now {s.status()}\n     game said: ' + (open(s.log).read().replace('\n', ' | ') if os.path.exists(s.log) else '-')); s.timeline(0 if not s.trace() else s.trace()[-60:][0][0], 'timeline:')

class Case:
    """Starts and ends normal. On the real pad the dead man's switch is armed before anything else."""
    def __init__(s, r, name): s.r, s.name, s.dog = r, name, None
    def __enter__(s):
        r = s.r; ok(f'{s.name}: starts normal', r.normal() and r.on() and not r.noted()); s.t = now()
        if LIVE:
            f = f'{r.dir}/dog-{len(r.dogs)}'; s.dog = subprocess.Popen([r.body, 'dog', '5'], stdout=open(f, 'w'), env=r.env, start_new_session=True); r.dogs.append(s.dog)
            ok(f"{s.name}: dead man's switch armed", wait(4, lambda: 'armed, 1 pads' in open(f).read()))
        return s
    def silent(s): ok(f'{s.name}: silent, note on disk', wait(8, s.r.off) and s.r.noted())
    def back(s, since, most, by=''):
        r = s.r; good = wait(most + 3, r.on); t = [x[0] for x in r.lines() if x[0] >= since and all(v.endswith('=1') for v in x[1])]; dt = (t[-1] - since) if t else 0
        ok(f'{s.name}: back', good and dt <= most, f'{dt * 1000:.0f} ms{by}' if good else 'NOT BACK')
    def __exit__(s, kind, e, tb):
        if kind: return
        r = s.r
        for p in r.games: p.poll() is None and (p.kill(), p.wait())
        ok(f'{s.name}: no helper left', wait(8, lambda: not r.helpers())); ok(f'{s.name}: reads normal, note gone', r.normal() and not r.noted())
        if s.dog: ok(f"{s.name}: the dead man's switch had nothing to do", not r.did('dog: finds it OFF', s.t), 'its 5 s were over and it found the click on' if r.did('dog:', s.t) else 'dismissed'); s.dog.kill(); s.dog.wait()

def steps(r):
    began = now(); first = r.look() or r.status(); print('     ' + first)
    with Case(r, 'c one second') as c:
        g = r.game(1.3); c.silent(); t = now(); g.wait(12); c.back(t, 2.5); L = r.lines(); a = [x[0] for x in L if any(v.endswith('=0') for v in x[1])][0]; print(f'     silent for {(L[-1][0] - a) * 1000:.0f} ms in all; ' + open(r.log).read().splitlines()[-1].split(' ', 1)[1]); r.timeline(c.t)
    with Case(r, 'd game killed') as c: g = r.game(30); c.silent(); t = now(); g.kill(); g.wait(); c.back(t, 1.5); r.timeline(t, 'since the kill:')
    with Case(r, 'e game hangs') as c: g = r.game(30); c.silent(); t = now(); kill(g.pid, signal.SIGSTOP); c.back(t, 4); r.timeline(t, 'since it stopped:')
    with Case(r, 'e game hangs and wakes') as c: g = r.game(30); c.silent(); kill(g.pid, signal.SIGSTOP); ok(f'{c.name}: back', wait(5, r.on)); kill(g.pid, signal.SIGCONT); ok(f'{c.name}: silent again', wait(4, r.off)); t = now(); g.kill(); g.wait(); c.back(t, 1.5)
    with Case(r, 'f game and helper both killed') as c:
        g = r.game(30); c.silent(); h = r.helpers(); kill(g.pid, signal.SIGSTOP); [kill(p) for p in h]; g.kill(); g.wait(); wait(0.2); ok(f'{c.name}: nobody left, click still off, note there', r.off() and r.noted() and not r.helpers(), 'as expected')
        t = now(); g = r.game(0.09); c.back(t, 2.5); g.wait(12); r.timeline(t, 'since the next start:')
    with Case(r, 'g helper killed') as c: g = r.game(30, 'once'); c.silent(); h = r.helpers(); t = now(); [kill(p) for p in h]; c.back(t, 2.5); ok(f'{c.name}: a new one is there', wait(4, lambda: [p for p in r.helpers() if p not in h])); r.timeline(t, 'since the kill:')
    with Case(r, 'h helper killed three times') as c:
        g = r.game(30)
        for k in (1, 2, 3):
            c.silent(); h = r.helpers(); t = now(); [kill(p) for p in h]
            if k < 3: ok(f'{c.name}, {k}: read back as on, then the game went on with a new one', wait(5, lambda: r.did('helper: reads off', t)) and any('reads on' in w for _, _, w in r.trace(t)[:-1])); r.timeline(t, f'since kill {k}:')
        c.back(t, 2.5, ', by the game itself'); wait(0.4); ok(f'{c.name}: no more silence this session', r.on() and not r.helpers() and r.state() == -2); r.timeline(t, 'since kill 3:'); wait(2.2); ok(f'{c.name}: note gone after the second look', not r.noted())
    with Case(r, 'i helper frozen, the game wants it back') as c:
        g = r.game(30); c.silent(); h = r.helpers()[0]; kill(h, signal.SIGSTOP); t = now(); kill(g.pid, signal.SIGUSR1); c.back(t, 3.5, ', by the game itself'); r.timeline(t, 'since it was wanted back:'); kill(h, signal.SIGCONT); ok(f'{c.name}: silent again after the pause', wait(3, lambda: r.state() == 0) and (kill(g.pid, signal.SIGUSR1), wait(4, r.off))[1]); kill(g.pid, signal.SIGUSR2); g.wait(12)
    with Case(r, 'j helper frozen, the game plays on') as c:
        g = r.game(30); c.silent(); h = r.helpers()[0]; t = now(); kill(h, signal.SIGSTOP); c.back(t, 5, ', by the game itself'); r.timeline(t, 'since it froze:'); kill(h, signal.SIGCONT)
    with Case(r, 'k helper frozen, the game ends') as c:
        g = r.game(30); c.silent(); h = r.helpers()[0]; kill(h, signal.SIGSTOP); t = now(); kill(g.pid, signal.SIGUSR2); g.wait(12); c.back(t, 2.5, ', by the game itself'); r.timeline(t, 'since the end:'); kill(h, signal.SIGCONT)
    ok('all cases', r.normal() and r.status() == first, f'{now() - began:.0f} s, reads as before: {r.status()}')

def fakes():
    for v in ((1,), (1, 1)): r = Rig(); r.put(*v); steps(r); r.end()
    for v in ((0,), (1, 0)): r = Rig(); r.put(*v); g = r.game(0.09); ok('off without a note at the start: on at once', wait(2, lambda: 0 not in r.raw())); g.wait(12); ok('off without a note at the start: normal', wait(6, lambda: not r.helpers()) and 0 not in r.raw() and not r.noted()); r.end()
    r = Rig(helper=''); r.put(0); g = r.game(0.09); g.wait(12); ok('off without a note, and no helper: on at once', wait(1, lambda: r.raw() == [1])); r.end()
    r = Rig(); r.put(1, -1); g = r.game(1.2); g.wait(12); ok('a macOS without the switch: not supported, nothing touched, nobody stays', r.raw() == [1, -1] and r.said(-2) and not r.said(1) and not r.noted() and wait(3, lambda: not r.helpers())); r.end()
    r = Rig(); r.put(1, -2); g = r.game(1.2); g.wait(12); ok('a pad that does not answer: nothing silenced', r.raw() == [1, -2] and not r.said(1) and not r.noted() and wait(3, lambda: not r.helpers())); r.end()
    r = Rig(); r.put(); g = r.game(1.2); g.wait(12); ok('a Mac without such a pad: not supported, nobody stays', r.said(-2) and not r.said(1) and not r.noted() and wait(3, lambda: not r.helpers())); r.end()
    r = Rig(); r.put(1); g = r.game(30, HS_TEST_HOLD='1'); ok("game killed while another program holds its end of the socket: silent", wait(6, lambda: r.raw() == [0])); t = now(); g.kill(); g.wait(); ok('game killed while another program holds its end of the socket: back', wait(1, lambda: r.raw() == [1]), f'{(now() - t) * 1000:.0f} ms'); r.end()
    r = Rig(LATE=2500, HOLD=1); r.put(1); g = r.game(30, 'once'); ok("helper killed while another program holds its end: caught in the act", wait(8, lambda: r.did('turns it off'))); t = now(); [kill(p) for p in r.helpers()]; ok('helper killed while another program holds its end: noticed at once', wait(0.5, lambda: r.did('game: the helper is gone')), f'{(now() - t) * 1000:.0f} ms'); wait(2.7); ok('helper killed while another program holds its end: on again and stays', wait(9, lambda: r.raw() == [1] and not r.noted())); r.end()
    r = Rig(); r.put(1); g = r.game(2, 'back'); ok('settings button: silent before, back after', wait(6, lambda: r.raw() == [0]) and wait(3, lambda: r.raw() == [1]) and g.poll() is None); g.wait(12); ok('settings button: normal', wait(5, lambda: not r.helpers()) and r.raw() == [1] and not r.noted()); r.end()
    r = Rig(); r.put(1); g = r.game(30); ok('a kill by name does not reach both', wait(6, lambda: r.raw() == [0]) and str(g.pid) in (l := subprocess.run(['pgrep', '-f', os.path.basename(r.dir)], capture_output=True, text=True).stdout.split()) and str(r.helpers()[0]) not in l); r.end()
    r = Rig(); r.put(1); g = r.game(30); ok('switch sticks: silent', wait(6, lambda: r.raw() == [0])); open(r.switch + '.stuck', 'w').close(); g.kill(); g.wait(); wait(1.5); ok('switch sticks: the helper keeps trying, the note stays', r.helpers() and r.noted() and r.raw() == [0]); os.remove(r.switch + '.stuck'); ok('switch sticks: back once it moves', wait(3, lambda: r.raw() == [1] and not r.noted() and not r.helpers())); r.end()
    r = Rig(); r.put(1); g = r.game(30); ok('pads vanish: silent', wait(6, lambda: r.raw() == [0])); r.put(); g.kill(); g.wait(); wait(1.5); ok('pads vanish: no pad proves nothing, the helper keeps trying, the note stays', r.helpers() and r.noted()); r.put(0); ok('pads vanish: back on when it returns off', wait(3, lambda: r.raw() == [1] and not r.noted() and not r.helpers())); r.end()
    r = Rig(); r.put(1, 1); g = r.game(30); ok('one pad leaves: silent', wait(6, lambda: r.raw() == [0, 0])); r.put(0); g.kill(); g.wait(); ok('one pad leaves: the other is back, the note stays for the next start', wait(5, lambda: not r.helpers()) and r.raw() == [1] and r.noted()); r.put(1, 0); r.game(0.09).wait(12); ok('one pad leaves: next start repairs both', wait(6, lambda: not r.helpers()) and r.raw() == [1, 1] and not r.noted()); r.end()
    r = Rig(); r.put(1); a = r.game(6); ok('second copy: silent', wait(6, lambda: r.raw() == [0])); b = subprocess.run([r.body, 'game', r.dir, '1.5'], capture_output=True, text=True, env=r.env).stdout; ok('second copy: gets no silence', 'state 1\n' not in b); a.wait(20); ok('second copy: normal when both are gone', wait(6, lambda: not r.helpers()) and r.raw() == [1] and not r.noted()); r.end()
    r = Rig(); r.put(1); g = r.game(30, 'once'); ok('helper told to quit: silent', wait(6, lambda: r.raw() == [0])); t = now(); kill(r.helpers()[0], signal.SIGTERM); ok('helper told to quit: gives back first', wait(2, lambda: r.raw() == [1]) and [w for _, _, w in r.trace(t) if 'reads on' in w or 'gone' in w][0] == 'helper: reads on'); g.kill(); g.wait(); ok('helper told to quit: normal', wait(5, lambda: not r.helpers()) and r.raw() == [1] and not r.noted()); r.end()
    r = Rig(); r.put(1); g = r.game(30, 'once'); ok('note deleted by hand: silent', wait(6, lambda: r.raw() == [0])); os.remove(r.note); [kill(p) for p in r.helpers()]; ok('note deleted by hand, helper killed: back all the same', wait(3, lambda: r.raw() == [1])); g.kill(); g.wait(); ok('note deleted by hand: normal', wait(6, lambda: not r.helpers()) and r.raw() == [1]); r.end()
    for i in range(6): # the last message of a helper that is killed while it waits for the system is carried out later
        r = Rig(LATE=1500); r.put(1); g = r.game(30, 'once') if i < 4 else r.game(1.2); ok(f'late message {i + 1}: helper caught in the act', wait(8, lambda: r.did('turns it off'))); [kill(p) for p in r.helpers()]; g.wait(12) if i > 3 else None
        wait(1.7); ok(f'late message {i + 1}: on again and stays' + (', although the game has ended' if i > 3 else ''), wait(9, lambda: r.raw() == [1] and not r.noted()) and (wait(1), r.raw() == [1])[1]); r.end()
    count = lambda r: len(open(r.starts).readlines()) if os.path.exists(r.starts) else 0
    for name, script in (('missing', ''), ('refused', 'exit 1'), ('killed by macOS', 'kill -9 $$')):
        r = Rig(helper=script); r.put(0); open(r.note, 'w').write('old'); g = r.game(3.5); ok(f'helper {name}: an old note is repaired by the game at once', wait(1.5, lambda: r.raw() == [1])); g.wait(20)
        ok(f'helper {name}: not supported, asked for once', r.raw() == [1] and not r.noted() and r.state() == -2 and not r.said(1) and count(r) == (1 if script else 0), open(r.log).read().splitlines()[-1].split(' ', 1)[1]); r.end()
    r = Rig(helper='exec sleep 6'); r.put(0); open(r.note, 'w').write('old'); g = r.game(3); ok('helper never speaks: the game repairs an old note itself and does not wait', wait(1.5, lambda: r.raw() == [1])); g.wait(12); ok('helper never speaks: never silent', not r.said(1) and not r.said(0) and count(r) == 1, open(r.log).read().splitlines()[-1].split(' ', 1)[1]); r.end()

def randoms(n, **harsh):
    bad, both, lock = [], [], threading.Lock()
    def one(seed):
        q = random.Random(seed); r = Rig(**harsh); pads = q.choice((1, 1, 2)); r.put(*([1] * pads)); story = []
        try:
            for turn in range(q.choice((1, 2, 3))):
                g = r.game(q.uniform(0.2, 3)); late = False
                for _ in range(q.choice((1, 1, 2, 3))):
                    time.sleep(q.uniform(0, 1)); what = q.choice(('game KILL', 'game STOP', 'game TERM', 'helper KILL', 'helper KILL', 'helper TERM', 'helper STOP', 'both KILL', 'nothing')); story.append(what); who, _, sig = what.partition(' ')
                    for p in ([g.pid] if who in ('game', 'both') and g.poll() is None else []) + (r.helpers() if who in ('helper', 'both') else []): late |= sig == 'KILL' and p != g.pid and g.poll() is not None; kill(p, getattr(signal, 'SIG' + sig))
                time.sleep(q.uniform(0, 0.5))
                if g.poll() is None and q.random() < 0.6: g.kill()
                try: g.wait(9)
                except subprocess.TimeoutExpired: g.kill(); g.wait()
                ended = g.returncode == 0 and not late; story.append('ended' if ended else 'ended, then the helper was killed' if late else 'died')
            alive = r.helpers(); [kill(p, signal.SIGCONT) for p in alive]; t = now() # from here on nobody is killed: whoever is left must bring it back
            while r.helpers() and now() - t < 60: time.sleep(0.05)
            time.sleep(0.05 + harsh.get('LATE', 0) / 1000); left, noted = r.raw(), r.noted(); survivor = bool(alive) or ended
            fine = not r.helpers() and all(x == 1 for x in left) if survivor else all(x == 1 for x in left) or noted # on although the note is still there is fine: the next start looks once more
            g = r.game(0.6); g.wait(60); t = now()
            while r.helpers() and now() - t < 60: time.sleep(0.05)
            fine = fine and all(x == 1 for x in r.raw()) and len(r.raw()) == pads and not r.noted()
            with lock:
                if 0 in left: both.append(1)
                if not fine: bad.append((seed, story, 'survivor' if survivor else 'all killed', left, noted, r.raw(), r.noted(), r.trace()[-40:]))
        except Exception as e:
            with lock: bad.append((seed, story, repr(e)))
        finally: r.end()
    seeds = list(range(n)); base = int(time.time()) % 100000 * 1000
    def work():
        while True:
            with lock:
                if not seeds or len(bad) > 4: return
                s = seeds.pop()
            one(base + s)
    ts = [threading.Thread(target=work) for _ in range(6)]; [t.start() for t in ts]; [t.join() for t in ts]
    for b in bad[:5]: print('     ', *b, sep='\n        ')
    ok(f'{n} random endings {harsh or ""}: whoever survives brings it back; if all were killed, a note and on again at the next start', not bad, f'{len(both)} times all were killed while it was off')

def app(): # started by macOS like the game, and killed while every write takes seconds: does the helper live long enough?
    r = Rig(LATE=4000); r.put(1); a = r.dir + '/GuardTest.app/Contents'; [shutil.copytree(f'{BUILD}/{x}', f'{a}/{x}') for x in ('MacOS', 'Helpers')]
    open(a + '/Info.plist', 'w').write('<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>CFBundleExecutable</key><string>click_test</string><key>CFBundleIdentifier</key><string>game.hardscope.guardtest</string><key>CFBundlePackageType</key><string>APPL</string><key>LSBackgroundOnly</key><true/></dict></plist>')
    subprocess.run(['codesign', '-s', '-', '-f', a + '/Helpers/hs_clickhelper', os.path.dirname(a)], capture_output=True)
    for sig in ('KILL', 'TERM', 'KILL', 'TERM'):
        subprocess.run(['/usr/bin/open', '-n', '-g', *sum((['--env', f'{k}={r.env[k]}'] for k in ('HS_FAKE_CLICK', 'HS_FAKE_LATE', 'HS_CLICK_TRACE')), []), os.path.dirname(a), '--args', 'game', r.dir, '60'], check=True)
        ok('app: silent', wait(20, lambda: r.raw() == [0])); pid = [p for _, p, w in r.trace() if w == 'game: starts a helper'][-1]; t = now(); kill(pid, getattr(signal, 'SIG' + sig)); ok(f'app ended by SIG{sig}: the helper outlives it and brings the click back', wait(20, lambda: r.raw() == [1] and not r.noted()) and wait(5, lambda: not r.helpers())); r.timeline(t, 'since the kill:')
    r.end()

def gone(): # the pad is unplugged while its click is off, and does not come back
    r = Rig(); r.put(1); g = r.game(300); ok('pad gone for good: silent', wait(6, lambda: r.raw() == [0])); r.put(); g.kill(); g.wait(); wait(2); ok('pad gone for good: the helper waits for it', len(r.helpers()) == 1)
    for i in range(3): subprocess.run([r.body, 'game', r.dir, '1.5'], stdout=subprocess.DEVNULL, env=r.env); ok(f'pad gone for good: start {i + 1} meanwhile leaves nobody behind', wait(6, lambda: len(r.helpers()) == 1) and r.noted())
    t = now(); ok('pad gone for good: after a minute the helper leaves, the note stays', wait(75, lambda: not r.helpers()) and r.noted() and r.did("the pad is gone"), f'{now() - t:.0f} s later'); r.put(0); r.game(0.09).wait(12); ok('pad gone for good: if it ever came back off, the next start repairs it', wait(6, lambda: not r.helpers()) and r.raw() == [1] and not r.noted()); r.end()
    r = Rig(); r.put(); open(r.note, 'w').write('old\n'); g = r.game(120); ok('old note, no pad, game runs on: no silence', wait(75, lambda: r.did("the pad is gone")) and not r.said(1)); r.put(1); ok('old note, no pad: works again when a pad comes', wait(20, lambda: r.said(1))); g.kill(); g.wait(); ok('old note, no pad: normal at the end', wait(6, lambda: not r.helpers()) and r.raw() == [1]); r.end()

def hand(): # hand_test.py on the stand-in: whatever happens to it, the click must be on in the end
    here = tempfile.mkdtemp(prefix='hand'); atexit.register(shutil.rmtree, here, True); shutil.copytree(BUILD, here + '/fake'); shutil.copy2(os.path.dirname(os.path.abspath(__file__)) + '/hand_test.py', here); src = open(here + '/hand_test.py').read(); open(here + '/hand_test.py', 'w').write(src.replace("SCRATCH = '/private", "SCRATCH = '/nowhere/private")) # its logs stay in here
    def run(*a, **k): return subprocess.Popen([sys.executable, '-I', here + '/hand_test.py', '--pretend', *a], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, start_new_session=True, **k)
    def after(name, expect='', most=30):
        d = here + '/logs/' + sorted(os.listdir(here + '/logs'), key=lambda x: os.stat(here + '/logs/' + x).st_ctime)[-1]; switch = lambda: open(d + '/switch').read().split()[1::2]
        good = wait(most, lambda: switch() == ['1'] and not os.path.exists(d + '/trackpad-click-is-off.txt')); wait(1); log = open(d + '/log.txt').read(); ok(f'hand test, {name}', good and switch() == ['1'] and expect in log, (log.strip().splitlines() or ['-'])[-1])
        for x in os.listdir(d):
            if x.startswith('dog-') and 'pid' in (t := open(f'{d}/{x}').read()): p = int(t.split('pid ')[1].split()[0]); 'click_test' in subprocess.run(['ps', '-o', 'comm=', '-p', str(p)], capture_output=True, text=True).stdout and kill(p)
        os.rename(d, here + '/done-' + os.path.basename(d) + name.replace(' ', '-')); time.sleep(1.1)
    for name, a, expect in (('all answers right', [], 'Result: the click came back every time.\n'), ('no click felt after the fourth question', ['4'], 'I stop here. You do not feel the click'), ('still felt while silent', ['2'], 'it was NOT gone'), ('no answer', ['0'], 'I stop here. No answer')):
        p = run(*a); p.communicate(timeout=120); after(name, expect)
    p = run(); [p.stdout.readline() for _ in range(9)]; p.stdout.close(); p.wait(120); after('window output closed in the middle', 'Result: the click came back every time.')
    def silent(): return wait(30, lambda: os.path.isdir(here + '/logs') and any(open(f'{here}/logs/{x}/switch').read().split()[1::2] == ['0'] for x in os.listdir(here + '/logs') if os.path.exists(f'{here}/logs/{x}/switch')))
    for name, sig, group in (('terminal closed while silent', signal.SIGHUP, False), ('ctrl-C while silent', signal.SIGINT, True), ('killed while silent', signal.SIGKILL, False)):
        p = run(); ok(f'hand test, {name}: was silent', silent()); os.killpg(p.pid, sig) if group else p.send_signal(sig); p.stdout.close(); p.wait(60); after(name, '' if sig == signal.SIGKILL else 'Stopped.')

def live():
    folder, most, rounds = os.path.abspath(ARGS[0]), float((ARGS + ['500'])[1]), int((ARGS + ['500', '1'])[2]); os.makedirs(folder, exist_ok=True); lock = open(LOCK, 'w'); t = time.time(); why = ''
    while True: # wait without the lock, so that nobody else is held up by a busy owner
        if time.time() - t > most: print(f'NOT RUN: never idle for 30 s with little swap while the pad was free ({why})'); return 3
        why = f'idle {quiet():.0f} s, swap {swap():.1f} GB'
        if quiet() >= 30 and swap() < 6:
            try: fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB); break
            except OSError: why += ', the pad is taken'
        time.sleep(1)
    print(f'{time.strftime("%Y-%m-%d %H:%M:%S")}: {why}, load {os.getloadavg()[0]:.0f}', flush=True); r = None; done = 0
    print('files: ' + ', '.join(subprocess.run(['shasum', BUILD + x], capture_output=True, text=True).stdout[:10] + ' ' + os.path.basename(x) for x in ('/Helpers/hs_clickhelper', '/MacOS/click_test')), flush=True)
    maclog = subprocess.Popen(['/usr/bin/log', 'stream', '--style', 'compact', '--predicate', 'subsystem == "com.apple.Multitouch"'], stdout=open(folder + '/maclog.txt', 'w'), stderr=subprocess.DEVNULL) # every click the system plays or drops
    try:
        for i in range(rounds):
            if quiet() < 30 or swap() >= 6: print(f'stops after {done} rounds: idle {quiet():.0f} s, swap {swap():.1f} GB'); break
            r = Rig(folder=f'{folder}/round-{i + 1}'); ok(f'round {i + 1}: the pad reads normal', r.normal(), r.status()); steps(r); done += 1; r.end()
        print(f'all passed, {done} rounds' if done else 'NOT RUN'); return 0 if done else 3
    except Touched: print('STOPPED: somebody is using the Mac'); return 4
    except Failed: r.explain(); return 1
    finally:
        for p in (r.games if r else []): p.poll() is None and (p.kill(), p.wait())
        time.sleep(0.5); s = subprocess.run([BUILD + '/Helpers/hs_clickhelper', '--status'], capture_output=True, text=True).stdout.strip(); print('state before restoring by hand:', s)
        print('restored by hand:', subprocess.run([BUILD + '/Helpers/hs_clickhelper', '--restore'], capture_output=True, text=True).stdout.strip(), flush=True); time.sleep(1); maclog.kill()

def leftovers(): # nobody may be left behind: on the real switch that is a failure, on the stand-in the ones whose folder was deleted are ended here, and counted again
    for r in list(Rig.all): r.end()
    t = now()
    while running() and now() - t < (10 if LIVE else 1): time.sleep(0.1)
    left = running(); [kill(p) for p in left if not LIVE]; time.sleep(0.3 if left else 0); still = running(); print(f'processes left behind: {len(still)}' + (f' (ended {len(left) - len(still)} whose folder was gone)' if len(left) > len(still) else ''), flush=True)
    if still: print('FAIL', still); os._exit(1)
code = 0
try:
    if MODE == 'fake': fakes(); hand(); randoms(40); print('the same on a slow, late and unreliable stand-in'); randoms(60, SLOW=120, LATE=400, FLAKY=10); print('all passed')
    elif MODE == 'random': randoms(int((ARGS + ['300'])[0]), SLOW=120, LATE=400, FLAKY=10)
    elif MODE == 'minute': r = Rig(); r.put(1); g = r.game(30); ok('silent', wait(6, lambda: r.raw() == [0])); open(r.switch + '.stuck', 'w').close(); g.kill(); g.wait(); wait(75); ok('still trying after 75 s', r.helpers() and r.noted()); os.remove(r.switch + '.stuck'); ok('back once it moves', wait(7, lambda: r.raw() == [1] and not r.noted() and not r.helpers())); r.end(); gone()
    elif MODE == 'app': app()
    elif MODE == 'hand': hand()
    elif MODE == 'read': print(Rig().status())
    elif LIVE: code = live()
except Failed:
    for r in list(Rig.all): r.explain()
    code = 1
leftovers(); sys.exit(code)
