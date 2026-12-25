#!/usr/bin/env python3
"""Is the Mac's own click really gone while the game asks for silence, and really back afterwards? Only a finger can tell.
For the owner, in the Terminal: spoken, with questions answered by the keys y and n, about a minute and a half.
  python3 -I hand_test.py              stop at any time with ctrl-C or by closing the window: the click comes back
  python3 -I hand_test.py --pretend    the same on a stand-in switch, without voice, vibration or questions, to test this script; --pretend 4 answers the fourth question wrong, --pretend 0 never answers
Nobody but the owner starts it without --pretend. It needs the folders real/ and fake/ (from build.sh) and the game's vibration plugin beside it."""
import csv, ctypes as C, fcntl, os, re, select, signal, subprocess, sys, termios, time, tty
HERE = os.path.dirname(os.path.abspath(__file__)); PRETEND = '--pretend' in sys.argv; WRONG = int(sys.argv[sys.argv.index('--pretend') + 1]) if PRETEND and len(sys.argv) > sys.argv.index('--pretend') + 1 else -1
if not PRETEND and not (sys.stdin.isatty() and sys.stdout.isatty()): sys.exit("This test needs the owner's finger on the trackpad and is only started by them, in the Terminal.")
BUILD = HERE + ('/fake' if PRETEND else '/real'); HELP, BODY = BUILD + '/Helpers/hs_clickhelper', BUILD + '/MacOS/click_test'
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import WORK as SCRATCH; LOGS = f"{SCRATCH}/wt/clickguard/.swarm/live" if os.path.isdir(SCRATCH + '/wt/clickguard') else HERE + '/logs'
DIR = f"{LOGS}/{'pretend' if PRETEND else 'hand'}-{time.strftime('%m%d-%H%M%S')}"; os.makedirs(DIR); os.environ.update(HS_CLICK_TRACE=DIR + '/trace', HS_FAKE_CLICK=DIR + '/switch')
if PRETEND: open(DIR + '/switch', 'w').write('100 1\n')
LOG = open(DIR + '/log.txt', 'w'); games, dogs, asked = [], [], 0; maclog = None
class Stop(Exception): pass

def show(text): # the window may be gone: nothing that brings the click back may depend on it
    try: print(text, flush=True)
    except (OSError, ValueError): pass
def note(text):
    show(text)
    try: LOG.write(time.strftime('%H:%M:%S ') + text + '\n'); LOG.flush()
    except (OSError, ValueError): pass
def say(text):
    note(text)
    try: PRETEND or subprocess.run(['/usr/bin/say', text], stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=30)
    except (OSError, subprocess.SubprocessError): pass
def helper(what): # never raises: the last steps of this script depend on it
    try: return subprocess.run([HELP, what], stdin=subprocess.DEVNULL, capture_output=True, text=True, timeout=20).stdout.strip().replace('\n', '; ') or 'nothing'
    except (OSError, subprocess.SubprocessError) as e: return f'not readable now ({e.__class__.__name__})'
def status(): return helper('--status')
def normal(): s = status(); return 'on (normal)' in s and 'OFF' not in s and 'not readable' not in s
def reads(on, most):
    t = time.time()
    while time.time() - t < most:
        if normal() if on else 'OFF' in status(): break
        time.sleep(0.05)
    note('     the switch reads: ' + status())
    if not (normal() if on else 'OFF' in status()): raise Stop('The switch does not read ' + ('on' if on else 'off') + ' as it should.')
def dog(seconds): # a process of its own that turns the click on after so many seconds, whatever happens to everybody else
    f = f'{DIR}/dog-{len(dogs)}'; p = subprocess.Popen([BODY, 'dog', str(seconds)], stdout=open(f, 'w'), start_new_session=True); dogs.append(p); t = time.time()
    while 'armed' not in open(f).read():
        if time.time() - t > 10: raise Stop('The safety program does not start.')
        time.sleep(0.02)
    return p
def game(): p = subprocess.Popen([BODY, 'game', DIR, '300'], stdout=open(f'{DIR}/game-{len(games)}', 'w')); games.append(p); return p
def silence(): d = dog(60); g = game(); reads(False, 8); return g, d
def fresh(old): new = dog(60); old.kill(); return new # no question lasts longer than a dog: 40 s for the answer and the spoken words
def clicks(since): # what the system itself wrote down: every press, every click it played, every click it dropped
    if not maclog: return ''
    time.sleep(1.2); rows = [l for l in open(DIR + '/maclog.txt', errors='replace').read().splitlines() if l[11:19] >= since]
    return f"the Mac's own log: {sum('Button event(mask=1)' in l for l in rows)} presses, {sum('was requested' in l and 'id=2' in l for l in rows)} clicks played on pressing, {sum('Dropping actuation' in l for l in rows)} dropped"
def key_of(keys, seconds):
    old = termios.tcgetattr(0); key = None
    try:
        tty.setcbreak(0); termios.tcflush(0, termios.TCIFLUSH); end = time.time() + seconds
        while time.time() < end and key not in keys:
            if select.select([0], [], [], 0.2)[0]:
                b = os.read(0, 1)
                if not b: break # the window is gone
                key = b.decode(errors='replace').lower()
    finally: termios.tcsetattr(0, termios.TCSADRAIN, old)
    return key if key in keys else None
def ask(question, want): # want: the answer that means all is well
    global asked; asked += 1; since = time.strftime('%H:%M:%S'); say(question); show('     press y or n')
    if PRETEND: time.sleep(0.3); key = None if WRONG == 0 and asked == 3 else want if asked != WRONG else 'n' if want == 'y' else 'y'
    else: key = key_of(('y', 'n'), 40)
    note(f"     answer: {key or 'none'}   the switch reads: {status()}   {clicks(since)}")
    if not key: raise Stop('No answer.')
    return key == want
def must_click(question):
    if not ask(question, 'y'): raise Stop('You do not feel the click, although the switch reads on.')

def game_clicks(): # through the game's own plugin, as in play
    cs = lambda n, f: type(n, (C.Structure,), {'_fields_': f}); Tone = cs('Tone', [('a', C.c_float), ('d', C.c_float), ('n', C.c_float), ('f', C.c_float), ('w', C.c_int32)]); Shape = cs('Shape', [('base', C.c_float), ('ms', C.c_float), ('tones', C.c_int32), ('preset', C.c_int32), ('t', Tone * 5)])
    Pulse = cs('Pulse', [('at', C.c_double), ('s', C.c_float), ('shape', C.c_int16), ('lane', C.c_uint8), ('rank', C.c_uint8), ('flags', C.c_uint8), ('pad', C.c_uint8 * 7)]); hh = C.CDLL(HERE + '/HSHaptics'); names = []
    for m in re.finditer(r'/\* (\w+)\s*\*/ new\((.*)\),', open(HERE + '/PadShape.cs').read()):
        n = lambda s: float(s.strip().rstrip('f')); h = m.group(2).split(','); s = Shape(n(h[0]), n(h[1]), 0, int(re.match(r'\s*\d+', h[2]).group())); names.append(m.group(1))
        for t in re.findall(r'PadTone\(([^)]*)\)', m.group(2)): v = t.split(','); s.t[s.tones] = Tone(*[n(x) for x in v[:4]], 2 if 'Square' in t else 3 if 'Saw' in t else 1); s.tones += 1
        hh.hh_define(len(names) - 1, C.byref(s))
    tape = [Pulse(float(r['at']) + 0.02, float(r['strength']), names.index(r['shape']), int(r['lane']), int(r['rank']), 0) for r in csv.DictReader(open(HERE + '/tapes.csv')) if (r['group'], r['name']) == ('moment', 'TriggerBreak')]
    def beat(sec):
        t = time.time()
        while time.time() - t < sec: hh.hh_beat(1); time.sleep(0.004)
    try:
        hh.hh_start(); beat(0.3)
        for _ in range(4): hh.hh_submit((Pulse * len(tape))(*tape), len(tape), 0); beat(0.6)
    finally: hh.hh_clear(0xffffffff); hh.hh_stop()

def test():
    global maclog
    note('Logs: ' + DIR)
    if not normal(): raise Stop('The click does not read as on before the test: ' + status())
    if not PRETEND: maclog = subprocess.Popen(['/usr/bin/log', 'stream', '--style', 'compact', '--predicate', 'subsystem == "com.apple.Multitouch" AND (eventMessage CONTAINS "ctuation" OR eventMessage CONTAINS "Button event")'], stdout=open(DIR + '/maclog.txt', 'w'), stderr=subprocess.DEVNULL); time.sleep(1)
    dog(400); note('Safety: a separate program turns the click on after 400 seconds, and one more does so 60 seconds after each switching off, whatever happens.')
    say('Trackpad test. Keep the pointer on this Terminal window all the time, so that pressing does not bring another window to the front. Answer each question with the key Y for yes, or N for no. Press Y when you are ready.')
    if not PRETEND and key_of(('y',), 120) != 'y': raise Stop('Not started. Nothing was switched.')
    note('1  the normal click'); note('     the switch reads: ' + status()); must_click('Press the trackpad a few times. That is the normal click. Do you feel it?')
    note('2  switched off'); g, d = silence(); gone = ask('Now the click of the Mac is switched off. Press again. Do you feel a click?', 'n')
    note("3  the game's own click, while the Mac's is off"); d = fresh(d); say('Now the game clicks four times by itself. Do not press.')
    try: PRETEND or game_clicks()
    except Exception as e: note(f'     the vibration plugin did not play: {e!r}')
    ours = ask('Did you feel the four clicks of the game?', 'y')
    note('4  back to normal, as in the pause menu'); os.kill(g.pid, signal.SIGUSR1); reads(True, 5); must_click('It is switched on again. Press. Do you feel the click?'); g.kill(); g.wait(); d.kill()
    note('5  the game is killed while the click is off'); g, d = silence(); say('Switched off again. Now the game is killed.'); g.kill(); g.wait(); reads(True, 5); must_click('Press again. Do you feel the click?'); d.kill()
    note('6  the game freezes while the click is off'); g, d = silence(); say('Switched off once more. Now the game freezes.'); os.kill(g.pid, signal.SIGSTOP); reads(True, 6); must_click('Press again. Do you feel the click?'); g.kill(); g.wait(); d.kill()
    note(''); note('Result: the click came back every time.' + ('' if gone else ' But it was NOT gone while switched off.') + ('' if ours else " The game's own click was not felt while the Mac's was off."))

def interrupted(*_): raise KeyboardInterrupt
for s in (signal.SIGINT, signal.SIGHUP, signal.SIGTERM): signal.signal(s, interrupted)
lock = open(SCRATCH + '/pad.lock' if os.path.isdir(SCRATCH) else DIR + '/lock', 'a'); end = time.time() + 60; code = 1
while not PRETEND:
    try: fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB); break
    except OSError:
        if time.time() > end: sys.exit('Another program is using the trackpad, try again in a minute.')
        time.sleep(1)
try: test(); code = 0
except Stop as e: note(''); say(f'I stop here. {e}')
except KeyboardInterrupt: note(''); note('Stopped.')
except Exception as e: note(''); note(f'The test itself failed: {e!r}')
finally:
    for s in (signal.SIGINT, signal.SIGHUP, signal.SIGTERM): signal.signal(s, signal.SIG_IGN) # from here on nothing interrupts
    for p in games: p.poll() is None and (p.kill(), p.wait())
    t = time.time()
    while time.time() - t < 4 and not normal(): time.sleep(0.1)
    note('     before restoring by hand the switch reads: ' + status()); helper('--restore'); note('     after restoring by hand the switch reads: ' + status())
    if maclog: maclog.kill()
    if normal():
        for p in dogs: p.poll() is None and p.kill()
        say("Finished. The trackpad's click is on. Normal." if code == 0 else "The trackpad's click reads on, normal. If you do not feel it, restart the Mac.")
    else: say(f'The click does NOT read as on. A separate program goes on trying. If it stays away, restart the Mac, or run: {HELP} --restore')
sys.exit(code)
