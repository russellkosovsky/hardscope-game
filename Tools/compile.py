#!/usr/bin/env python3
"""Fast compile check without opening Unity (a few seconds). Usage: python3 -I Tools/compile.py [--dll DIR] [AssemblyName ...]
Mirrors the command line Unity itself uses. Compiles every asmdef under Assets in dependency order; prints errors; exit 1 on failure.
What compiled once, in any copy, is not compiled again: results are kept under a hash of everything that went in (sources, options, the public side of each reference).
Only the public side is kept. With --dll the complete libraries are left in DIR as well, up to date, for whoever wants to run them (Tools/quicktest).
--player MANAGED compiles as for the finished game instead: against that app's Managed folder, only the assemblies that are in it, optimised (Tools/app.py)."""
import glob, hashlib, json, os, re, shutil, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT)
E = '/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Resources/Scripting'
# Player builds leave their own copy of this file; use the editor's.
rsps = sorted((f for f in glob.glob('Library/Bee/artifacts/*.dag/Unity.AI.Navigation.rsp') if '-define:UNITY_EDITOR\n' in open(f).read()), key=os.path.getmtime)
if not rsps: sys.exit('Open the project in Unity once first (Tools/u.py import)')
tpl = open(rsps[-1]).read().splitlines()
defines = [l for l in tpl if l.startswith('-define:')]
engine = [l for l in tpl if l.startswith('-r:"/Applications/')]
PLAYER = os.path.abspath(sys.argv.pop(sys.argv.index('--player') + 1)) if '--player' in sys.argv else None
if PLAYER:
    sys.argv.remove('--player'); editor = 'DEBUG ENABLE_BURST_AOT ENABLE_PROFILER ENABLE_UNITY_COLLECTIONS_CHECKS TRACE UNITY_ASSERTIONS UNITY_AUTOSTATICS_CLEANUP_ANALYSIS_ENABLED UNITY_EDITOR UNITY_EDITOR_64 UNITY_EDITOR_OSX UNITY_ENABLE_CHECKS UNITY_INCLUDE_INSTRUMENTATION UNITY_INCLUDE_TESTS UNITY_TEAM_LICENSE'.split()
    defines = [d for d in defines if d[8:] not in editor]; engine = [l for l in engine if '/NetStandard/' in l or '/BCLExtensions/' in l] + [f'-r:"{f}"' for f in sorted(glob.glob(E.split('/Unity.app/')[0] + '/PlaybackEngines/MacStandaloneSupport/Variations/mono/Managed/*.dll'))]
CSC = glob.glob(E + '/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll')[0]
sys.path.insert(0, ROOT + '/Tools'); from where import folder; CACHE = folder('compile_cache')
OUT = os.path.join(tempfile.gettempdir(), 'hs_compile_' + re.sub(r'\W', '_', ROOT)); os.makedirs(OUT, exist_ok=True)
FULL = os.path.abspath(sys.argv.pop(sys.argv.index('--dll') + 1)) if '--dll' in sys.argv else None
if FULL: sys.argv.remove('--dll'); os.makedirs(FULL, exist_ok=True)
asm = {}
for p in glob.glob('Assets/**/*.asmdef', recursive=True):
    d = json.load(open(p)); asm[d['name']] = dict(dir=os.path.dirname(p), refs=d.get('references', []), pre=d.get('precompiledReferences', []), defs=d.get('defineConstraints', []), files=[])
guid = {}
for n, a in asm.items():
    for m in glob.glob(a['dir'] + '/*.asmdef.meta'):
        g = re.search(r'guid: (\w+)', open(m).read()); guid['GUID:' + g.group(1)] = n
dirs = {a['dir']: n for n, a in asm.items()}
for f in glob.glob('Assets/**/*.cs', recursive=True):
    d = os.path.dirname(f)
    while d and d not in dirs: d = os.path.dirname(d)
    if d: asm[dirs[d]]['files'].append(f)
    else: print('WARNING: script outside any asmdef:', f)
# Unity only keeps a component's script reference when the class lives in a file of the same name.
lint = 0
for a in asm.values():
    for f in a['files']:
        src = re.sub(r'//.*|/\*.*?\*/', '', open(f, encoding='utf-8', errors='replace').read(), flags=re.S if False else 0)
        for m in re.finditer(r'^\s*(?:\[[^\n]*\]\s*)*((?:public|internal|sealed|partial|abstract|static)\s+)*class\s+(\w+)\s*:\s*(MonoBehaviour|ScriptableObject|Actor|SoldierVisual|UndeadVisual|VolumeComponent|ScriptableRendererFeature)\b', src, re.M):
            if 'abstract' in m.group(0) or m.group(2) == os.path.splitext(os.path.basename(f))[0]: continue
            print(f'LINT {f}: class {m.group(2)} must be in its own file {m.group(2)}.cs, or scenes and prefabs lose it'); lint += 1
def sym():
    s = os.path.join('ProjectSettings', 'ProjectSettings.asset')
    m = re.search(r'scriptingDefineSymbols:\n((?:    .*\n)*)', open(s).read()) if os.path.exists(s) else None
    r = re.search(r'Standalone: (.*)', m.group(1)) if m else None
    return ['-define:' + x for x in r.group(1).split(';') if x] if r else []
SYM = sym()
def sha(*parts):
    h = hashlib.sha256()
    for x in parts: x = x if isinstance(x, bytes) else x.encode(); h.update(len(x).to_bytes(8, 'little')); h.update(x)
    return h.hexdigest()
def build(n):
    """Returns (good, output, compiled now). out[n] is then the reference assembly of n: its public side only, so a change inside a method does not reach the modules that use it."""
    a = asm[n]
    if not a['files']: return True, '', False
    refs = []
    for r in a['refs']:
        r = guid.get(r, r)
        if r in asm:
            if not asm[r]['files']: continue
            if r not in out: return False, f'error: not checked, {r} does not compile', False
            refs.append(out[r])
        elif PLAYER and os.path.exists(f'{PLAYER}/{r}.dll'): refs.append(f'{PLAYER}/{r}.dll')
        elif os.path.exists(f'Library/ScriptAssemblies/{r}.dll'): refs.append(f'Library/ScriptAssemblies/{r}.dll')
        else: return False, f'{a["dir"]}: error: unknown assembly reference "{r}"', False
    if any('nunit' in x for x in a['pre']): refs += glob.glob('Library/PackageCache/com.unity.ext.nunit*/net*/unity-custom/nunit.framework.dll')[:1]
    tmp = tempfile.mkdtemp(dir=OUT); os.mkdir(tmp + '/ref')
    lines = ['-target:library', f'-out:"{tmp}/{n}.dll"', f'-refout:"{tmp}/ref/{n}.dll"', '-langversion:9.0', '/unsafe+', '/deterministic', '/optimize+' if PLAYER else '/optimize-', '/debug-', '/nologo', '/nowarn:0169,0649,0282,1701,1702,0414,0067', '/utf8output', '/preferreduilang:en-US'] + defines + SYM + engine + [f'-r:"{r}"' for r in refs] + [f'"{f}"' for f in a['files']]
    options = [l for l in lines if not l.startswith(('-out:', '-refout:', '-r:"' + CACHE, '-r:"Library/', *(['-r:"' + PLAYER] if PLAYER else []))) and l.strip('"') not in a['files']]
    key = sha('1', n, CSC, *options, *(x for f in sorted(a['files']) for x in (f, open(f, 'rb').read())), *(x for r in sorted(refs, key=os.path.basename) for x in (os.path.basename(r), open(r, 'rb').read())))
    kept = f'{CACHE}/{key}'; whole = f'{FULL}/{n}.dll'; note = whole + '.key'; have = not FULL or os.path.exists(whole) and os.path.exists(note) and open(note).read() == key
    if os.path.exists(kept) and have: shutil.rmtree(tmp); out[n] = f'{kept}/ref/{n}.dll'; os.utime(kept); return True, open(kept + '/log', encoding='utf-8').read(), False
    rsp = f'{tmp}/rsp'; open(rsp, 'w').write('\n'.join(lines))
    # No /shared: the compiler server cannot start here and each call would wait 20 s for it.
    with open(f'{tmp}/log', 'w+') as log:
        r = subprocess.run([E + '/DotNetSdk/dotnet', 'exec', CSC, '/noconfig', '@' + rsp], stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT, timeout=400)
        log.seek(0); text = log.read()
    if r.returncode: shutil.rmtree(tmp); return False, text or f'error: the compiler ended with {r.returncode}', True
    if FULL: os.replace(f'{tmp}/{n}.dll', whole); open(note, 'w').write(key)
    else: os.remove(f'{tmp}/{n}.dll')
    try: os.rename(tmp, kept)
    except OSError: shutil.rmtree(tmp) # another copy was faster with the same thing
    out[n] = f'{kept}/ref/{n}.dll'; return True, text, True
def deps(n): return [guid.get(r, r) for r in asm[n]['refs'] if guid.get(r, r) in asm]
want = sys.argv[1:] or ([n for n in asm if os.path.exists(f'{PLAYER}/{n}.dll')] if PLAYER else list(asm))
need = []
def visit(n, stack=()):
    if n in stack: sys.exit('Circular asmdef reference: ' + ' -> '.join(stack + (n,)))
    for d in deps(n): visit(d, stack + (n,))
    if n not in need: need.append(n)
for n in want: visit(n)
ok = True; out = {}; jobs = {}; fresh = 0
def job(n):
    for d in deps(n): jobs[d].result()
    return build(n)
with ThreadPoolExecutor(6) as ex: # need is in dependency order and jobs start in that order, so whoever waits, waits for one that runs
    for n in need: jobs[n] = ex.submit(job, n)
    for n in need:
        good, text, now = jobs[n].result(); ok &= good; fresh += now
        errs = sorted({l for l in text.splitlines() if 'error' in l}); warns = [l for l in text.splitlines() if 'warning CS' in l]
        print(f'{"ok  " if good else "FAIL"} {n} ({len(asm[n]["files"])} files{", " + str(len(warns)) + " warnings" if warns else ""})')
        for l in errs[:40]: print('   ', l)
print(f'{len(need)} assemblies, {fresh} compiled now, the rest unchanged')
def age(e):
    try: return e.stat().st_mtime
    except OSError: return 0.0  # the cache belongs to all copies: another one has just swept this away
old = sorted(os.scandir(CACHE), key=age)[:-4000]
for e in old: shutil.rmtree(e.path, ignore_errors=True)
sys.exit(0 if ok and not lint else 1)
