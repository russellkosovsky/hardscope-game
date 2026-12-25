#!/usr/bin/env python3
"""Runs a scenario in the finished game with THIS copy's code in it: no editor, no Unity slot, ready in seconds, a quarter of the memory. For changes to code.
  python3 -I Tools/app.py play <Scenario> <outdir> [--seconds 60] [--scene MP_Drydock] [--fixed 60] [--timeout 1800] [--base <commit>] [--reel] [--only G01,G07] [-- extra game args]
        --reel: films and stills (t.Film, t.Still) go to the owner's review page instead of <outdir>; --only: just these numbers. See docs/REVIEW_REEL.md
  python3 -I Tools/app.py make                only put the game together (.swarm/app/HARDSCOPE.app), for Tools/matrix.sh --app or a look
Same arguments, output and pictures as `Tools/u.py play`, so try this first and keep the editor for what it cannot do:
  - Scenes, prefabs, materials, shaders, textures and sounds are those of the base build (the newest in S/builds). It lists what this copy changed of them: that is NOT in the run.
  - New or changed saved fields of components and assets (public or [SerializeField]) do not fit the built data. The run says "saved fields": then use Tools/u.py.
  - Unit tests: Tools/quicktest (no engine) or Tools/u.py test."""
import fcntl, glob, json, os, re, shutil, signal, subprocess, sys, time
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT)
sys.path.insert(0, ROOT + '/Tools'); from where import WORK as S, main_repo; ME = '.swarm/app'; APP = f'{ME}/HARDSCOPE.app'; DATA = f'{APP}/Contents/Resources/Data'
def at_once():
    try: return int(open(f'{S}/slots/apps_at_once').read())  # the lead turns this up and down
    except (OSError, ValueError): return 2  # each holds about 2 GB
def git(*a): return subprocess.run(['git', *a], capture_output=True, text=True)
def opt(a, k, d=None):
    if k in a: i = a.index(k); v = a[i + 1]; del a[i:i + 2]; return v
    return d

def base(want):
    """The newest build whose commit this copy knows."""
    all_ = [d for d in glob.glob(f'{S}/builds/*') if os.path.isdir(d + '/HARDSCOPE.app/Contents/Resources/Data/Managed')]
    if want: all_ = [d for d in all_ if os.path.basename(d).startswith(want)]
    for d in sorted(all_, key=os.path.getmtime, reverse=True):
        c = os.path.basename(d)
        if git('cat-file', '-e', c + '^{commit}').returncode and git('fetch', '-q', 'origin').returncode | git('cat-file', '-e', c + '^{commit}').returncode: continue
        return c, d + '/HARDSCOPE.app'
    sys.exit('No finished build in S/builds that this copy knows. Use Tools/u.py play.')

def around(src):
    """Returns a function: position in the source -> the class around it."""
    marks = []; stack = []; coming = None
    for m in re.finditer(r'//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\])\'|\b(?:class|struct|interface|record)\s+(\w+)|[{};]', src, re.S):
        if m.group(1): coming = m.group(1)
        elif m.group(0) == '{': stack.append(coming); coming = None; marks.append((m.end(), next((x for x in reversed(stack) if x), None)))
        elif m.group(0) == '}' and stack: stack.pop(); marks.append((m.end(), next((x for x in reversed(stack) if x), None)))
        elif m.group(0) == ';': coming = None
    def find(at):
        name = None
        for pos, n in marks:
            if pos > at: break
            name = n
        return name
    return find

INIT = re.compile(r'\[RuntimeInitializeOnLoadMethod(?:\((?:RuntimeInitializeLoadType\.)?(\w+)\))?\]((?:\s*\[[^\]]*\])*)\s*(?:(?:public|private|internal|static|async|unsafe)\s+)+[\w<>\[\].]+\s+(\w+)\s*\(')
WHEN = dict(AfterSceneLoad=0, BeforeSceneLoad=1, AfterAssembliesLoaded=2, BeforeSplashScreen=3, SubsystemRegistration=4)
def starters(names):
    """Methods the engine calls by itself at start. The finished game has them in a list, so new ones must be written into it."""
    dirs = {os.path.dirname(p): json.load(open(p))['name'] for p in glob.glob('Assets/**/*.asmdef', recursive=True)}; found = []
    for f in glob.glob('Assets/**/*.cs', recursive=True):
        src = open(f, encoding='utf-8', errors='replace').read()
        if 'RuntimeInitializeOnLoadMethod' not in src: continue
        d = os.path.dirname(f)
        while d and d not in dirs: d = os.path.dirname(d)
        if dirs.get(d) not in names: continue
        src = re.sub(r'#if UNITY_EDITOR\b.*?(#else|#endif)', '', src, flags=re.S); ns = re.search(r'^\s*namespace\s+([\w.]+)', src, re.M)
        inside = around(src)
        for m in INIT.finditer(src):
            name = inside(m.start())
            if name: found.append(dict(assemblyName=dirs[d], nameSpace=ns.group(1) if ns else '', className=name, methodName=m.group(3), loadTypes=WHEN.get(m.group(1) or 'AfterSceneLoad', 0), isUnityClass=False))
    return found

def make(want=None):
    commit, app = base(want); note = f'{ME}/base.txt'; os.makedirs(ME, exist_ok=True)
    if not os.path.exists(APP) or not os.path.exists(note) or open(note).read() != commit:
        shutil.rmtree(APP, ignore_errors=True); subprocess.run(['/bin/cp', '-Rc', app, APP], check=True); open(note, 'w').write(commit)  # a clone: takes no room
    info = f'{APP}/Contents/Info.plist'
    if b'LSUIElement' not in open(info, 'rb').read(): subprocess.run(['/usr/bin/plutil', '-replace', 'LSUIElement', '-bool', 'true', info], check=True)  # no icon in the Dock of whoever works at this Mac
    managed = f'{app}/Contents/Resources/Data/Managed'
    r = subprocess.run([sys.executable, '-I', 'Tools/compile.py', '--dll', f'{ME}/dll', '--player', managed], capture_output=True, text=True)
    if r.returncode: print('\n'.join(l for l in r.stdout.splitlines() if not l.startswith('ok')) + r.stderr[-1500:]); sys.exit('Does not compile for the finished game.')
    names = {os.path.basename(f)[:-4] for f in glob.glob(f'{managed}/Hardscope.*.dll')}; changed = []
    for n in sorted(names):
        src, dst = f'{ME}/dll/{n}.dll', f'{DATA}/Managed/{n}.dll'
        if not os.path.exists(src): continue
        if os.path.exists(dst) and open(src, 'rb').read() == open(dst, 'rb').read(): continue
        shutil.copyfile(src, dst + '.new'); os.replace(dst + '.new', dst); changed.append(n[10:])
    mine = starters(names); path = f'{DATA}/RuntimeInitializeOnLoads.json'; there = json.load(open(f'{app}/Contents/Resources/Data/RuntimeInitializeOnLoads.json'))['root']
    key = lambda x: (x['assemblyName'], x['className'], x['methodName']); old = {key(x) for x in there if x['assemblyName'] in names}; new = {key(x) for x in mine}
    json.dump(dict(root=[x for x in there if x['assemblyName'] not in names or key(x) in new] + [x for x in mine if key(x) not in old]), open(path, 'w'))
    for x in sorted(new - old): print('starts by itself, new:', *x)
    for x in sorted(old - new): print('no longer starts by itself:', *x)
    diff = [f for f in (git('diff', '--name-only', commit, '--', 'Assets', 'ProjectSettings', 'Packages').stdout + git('ls-files', '-o', '--exclude-standard', '--', 'Assets').stdout).splitlines()
            if not re.search(r'\.(cs|asmdef|md|txt)(\.meta)?$|/Editor/|/Tests/|/Highline/', f) and not (f.endswith('.meta') and os.path.isdir(f[:-5]))]
    fresh = [n for n in (json.load(open(p))['name'] for p in glob.glob('Assets/**/*.asmdef', recursive=True) if not json.load(open(p)).get('includePlatforms')) if n not in names]
    code = f'{git("rev-parse", "--short", "HEAD").stdout.strip()}{" + uncommitted" if git("status", "--porcelain", "--", "Assets").stdout.strip() else ""}'; print(f'the game of {commit} with the code of this copy ({code})')
    os.makedirs(f'{DATA}/StreamingAssets', exist_ok=True); open(f'{DATA}/StreamingAssets/commit.txt', 'w').write(f'{code} in the game of {commit}')  # as BuildCommit.cs does for a whole build
    if diff: print(f'NOT in this run, {len(diff)} changed assets: ' + ', '.join(os.path.basename(f) for f in diff[:8]) + (' ...' if len(diff) > 8 else ''))
    if fresh: print('NOT in this run, assemblies the build does not have: ' + ', '.join(fresh[:8]))
    return commit

def places():
    """Asks for one of the few places for running games: None as long as there is none, then the place, once. First come, first served, as in u.py; nobody starts while somebody measures (S/quiet), or when the disk is nearly full."""
    # A ticket is locked for as long as somebody waits with it. A new one gets its name only when it is locked, else others would take it for a dead one
    line = f'{S}/slots/app_queue'; os.makedirs(line, exist_ok=True); name = f'{line}/{time.time_ns()}-{os.getpid()}'; mine = open(f'{S}/slots/app_ticket-{os.getpid()}', 'w'); fcntl.flock(mine, fcntl.LOCK_EX); os.rename(mine.name, name)
    def first():
        for t in sorted(os.listdir(line)):
            if f'{line}/{t}' == name: break
            try:
                with open(f'{line}/{t}') as o: fcntl.flock(o, fcntl.LOCK_EX | fcntl.LOCK_NB)
                os.remove(f'{line}/{t}')  # who waited with it is gone
            except BlockingIOError: return False
            except OSError: pass  # its owner has just got a place
        return True
    while True:
        try: hush = float(open(f'{S}/quiet').read().split()[1]) > time.time()
        except (OSError, ValueError, IndexError): hush = False
        if not hush and shutil.disk_usage(ROOT).free > 8e9 and first():
            for i in range(at_once()):
                f = open(f'{S}/slots/app{i}', 'a')
                try: fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
                except OSError: f.close(); continue
                if os.path.exists(name): os.remove(name)
                mine.close(); yield f; return
        yield None

def turn():
    """Waits for a place."""
    if os.environ.get('HS_ALONE'): return open(f'{S}/slots/lead', 'a')  # the lead's films, and whoever measures in a quiet window
    said = False
    for place in places():
        if place: return place
        if not said: print('waiting for my turn (somebody measures, or enough games run)...', flush=True); said = True
        time.sleep(1.5)

def film(a, build):
    """What Assets/Game/Harness/Reel.cs needs: the film tool, and where the pictures go. With --reel to the owner's review page."""
    if subprocess.run(['Tools/review/film'], capture_output=True, text=True).stderr.count('error:'): sys.exit('Tools/review/film.swift does not compile')
    commit = git('rev-parse', '--short', 'HEAD').stdout.strip() + ('+' if git('status', '--porcelain', '--', 'Assets').stdout.strip() else ''); args = ['-hsFilm', f'{ROOT}/Tools/review/film', '-hsCommit', commit, '-hsBuild', build]
    if a: args += ['-hsReel', f'{main_repo()}/Review/reels/{time.strftime("%Y-%m-%d")}_{commit}']
    return args

def patient(p, limit):
    """p.wait(limit), but the time in which the owner plays and our jobs are asleep (S/owner.asleep) does not count."""
    t = time.time()
    while True:
        try: return p.wait(min(5, limit))
        except subprocess.TimeoutExpired:
            now = time.time(); limit -= 0 if os.path.exists(S + '/owner.asleep') else now - t; t = now
            if limit <= 0: raise
def play(a, extra):
    reel = '--reel' in a; a = [x for x in a if x != '--reel']; only = opt(a, '--only')
    sec, scene, fixed, to = opt(a, '--seconds', '60'), opt(a, '--scene', ''), opt(a, '--fixed', '60'), float(opt(a, '--timeout', '1800')); want = opt(a, '--base')
    if len(a) < 2: sys.exit(__doc__)
    name, out = a[0], os.path.abspath(a[1]); os.makedirs(out, exist_ok=True); report = f'{out}/report.txt'; log = f'{out}/player.log'
    lock = open(f'{ROOT}/.swarm_app.lock', 'w'); fcntl.flock(lock, fcntl.LOCK_EX); extra = film(reel, make(want)) + (['-hsReelOnly', only] if only else []) + extra; mine = turn()
    for f in (report, log):
        if os.path.exists(f): os.remove(f)
    t = time.time(); p = subprocess.Popen([f'{APP}/Contents/MacOS/HARDSCOPE', '-batchmode', '-scenario', name, '-hsOut', out, '-hsSeconds', sec, '-hsFixed', fixed, '-logFile', log] + (['-hsScene', scene] if scene else []) + extra, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True, preexec_fn=None if os.environ.get('HS_ALONE') else lambda: os.nice(8))  # polite: whoever compiles goes first
    try: rc = patient(p, to)
    except subprocess.TimeoutExpired:
        os.killpg(p.pid, signal.SIGTERM); time.sleep(3); rc = 'TIMEOUT'
        if p.poll() is None: os.killpg(p.pid, signal.SIGKILL)
    except BaseException: os.killpg(p.pid, signal.SIGTERM); raise
    mine.close(); txt = open(log, errors='replace').read().splitlines() if os.path.exists(log) else []; seen = set()
    for i, l in enumerate(txt):
        if l in seen or not re.search(r'^\[HS\]|Exception:|Exception$|Shader error|Crash|serialization layout|missing script|is missing!', l): continue
        seen.add(l); print(l[:400])
        if 'Exception' in l and not l.startswith('[HS]'): print(*('      ' + m.strip()[:200] for m in txt[i + 1:i + 5] if m.strip()), sep='\n')
        if len(seen) > 120: print('... more in the log'); break
    if any('serialization layout' in l for l in seen): print('SAVED FIELDS: this copy changed what components or assets save, so the built data does not fit. Do not trust this run; use Tools/u.py play.')
    if not os.path.exists(report): print('NO REPORT: it crashed, hung or never found the scenario'); rc = rc or 1
    elif rc == -signal.SIGALRM:  # the report was written, only the engine's own shutdown took too long, as it does on a Mac without free memory: QuitInTime ended it. The verdict is the scenario's
        rc = 0 if 'RESULT PASS' in open(report, errors='replace').read() else 1; print('(quitting took longer than QuitInTime allows, the system ended the game; the report is complete)')
    print(f'== app {name}: exit {rc} in {time.time() - t:.0f}s. Log {log}'); return 0 if rc == 0 else 1

if __name__ == '__main__':  # Tools/netplay.py uses the same game
    a = sys.argv[1:]; extra = []
    if '--' in a: i = a.index('--'); extra = a[i + 1:]; a = a[:i]
    if a[:1] == ['play']: sys.exit(play(a[1:], extra))
    elif a[:1] == ['make']: make(opt(a, '--base'))
    else: sys.exit(__doc__)
