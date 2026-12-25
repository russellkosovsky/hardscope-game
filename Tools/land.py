#!/usr/bin/env python3
"""Commit, rebase on main, fill in missing .meta files, compile-check and push to the landing repo.
  python3 -I Tools/land.py "message"      land everything in this copy
  python3 -I Tools/land.py --sync         only bring in what others have landed"""
import fcntl, glob, hashlib, os, re, subprocess, sys
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); os.chdir(ROOT)
sys.path.insert(0, ROOT + '/Tools'); from where import ask, folder, main_repo; MAIN = main_repo()
TRAILER = ask('HS_TRAILER')
CODE = re.compile(r'\.(cs|asmdef|asmref|rsp|dll)(\.meta)?$|^(Packages|ProjectSettings)/|^Tools/compile\.py$')
if ROOT == MAIN: sys.exit('Run this from your own copy, not from the landing repo.')
import atexit; arrived = []
atexit.register(lambda: arrived or print('NOT LANDED, see above. Nothing of this reached main.', file=sys.stderr, flush=True))  # the last line tells the truth, whoever looks only at that one
def git(*a, check=True):
    r = subprocess.run(['git', *a], capture_output=True, text=True)
    if check and r.returncode: sys.exit(f'git {" ".join(a)} failed:\n{(r.stdout + r.stderr)[-3000:]}')
    return r
FOLDER = 'fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
SCRIPT = 'fileFormatVersion: 2\nguid: {g}\n'
ASMDEF = 'fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
def metas():
    missing = []
    for d, sub, files in os.walk('Assets'):
        sub[:] = [s for s in sub if not s.startswith('.') and not s.endswith('~')]
        for n in sub + files:
            p = os.path.join(d, n)
            if n.startswith('.') or n.endswith(('.meta', '~', '.tmp')) or os.path.exists(p + '.meta'): continue
            g = hashlib.md5(p.encode()).hexdigest()
            if os.path.isdir(p): open(p + '.meta', 'w').write(FOLDER.format(g=g))
            elif n.endswith('.cs'): open(p + '.meta', 'w').write(SCRIPT.format(g=g))
            elif n.endswith('.asmdef'): open(p + '.meta', 'w').write(ASMDEF.format(g=g))
            else: missing.append(p)
        sub[:] = [s for s in sub if not s.endswith('.bundle')]  # a native plugin is one asset to Unity, nothing inside has a .meta
    # stale metas whose asset is gone
    for m in glob.glob('Assets/**/*.meta', recursive=True):
        if not os.path.exists(m[:-5]): os.remove(m)
    if missing: sys.exit('These assets have no .meta yet. Run "python3 -I Tools/u.py import" first:\n  ' + '\n  '.join(missing[:20]))
def rebase():
    git('fetch', '-q', 'origin', 'main')
    r = git('rebase', 'origin/main', check=False)
    if r.returncode:
        st = git('diff', '--name-only', '--diff-filter=U', check=False).stdout
        sys.exit('Rebase conflict in:\n' + st + 'Fix the files, `git add` them, `git -c core.editor=true rebase --continue`, then run land.py again. (`git rebase --abort` to back out.)')
def tidy():
    """One landing, one commit with a real title: what earlier syncs saved as "WIP" is folded into it."""
    titles = git('log', '--reverse', '--format=%s', 'origin/main..HEAD').stdout.splitlines()
    if not any(t.startswith('WIP') for t in titles) or not git('diff', '--name-only', 'origin/main', 'HEAD').stdout: return
    rest = ''.join('\n- ' + t for t in titles if not t.startswith('WIP') and t != msg)
    git('reset', '--soft', 'origin/main'); git('commit', '-q', '-m', msg + ('\n' + rest if rest else '') + '\n\n' + TRAILER)
def staged():
    """Refuse what must never reach main: links (they replace real folders in every other copy), working folders, and files too large for a public git host."""
    bad = [l.split('\t', 1)[1] + ' is a link' for l in git('ls-files', '-s').stdout.splitlines() if l.startswith('120000')]
    bad += [f + ' is a working file' for f in git('ls-files', '--', 'Library', 'Temp', 'Logs', 'Build', 'obj', '.swarm').stdout.splitlines()[:5]]
    for f in git('diff', '--cached', '--name-only', '--diff-filter=AM', '-z').stdout.split('\0'):
        if f and os.path.isfile(f) and os.path.getsize(f) > 95e6 and 'filter: lfs' not in git('check-attr', 'filter', '--', f).stdout: bad.append(f'{f} has {os.path.getsize(f) / 1e6:.0f} MB and is not in LFS')
    if bad: git('reset', '-q'); sys.exit('Not committed, this must not reach main:\n  ' + '\n  '.join(bad))
def maps():
    """Refuse a map scene that a stopped or running build left half finished (see MapSceneCheck.cs)."""
    bad = [f'{open(n).read()} is still being built, or its build was stopped ({n})' for n in glob.glob('Logs/building_*.txt')]
    for p in glob.glob('Assets/Game/Maps/*/*.unity'):
        t = open(p, errors='replace').read()
        for want, key in (('minimap', r'^  minimap: (.*)$'), ('navmesh', r'^  m_NavMeshData: (.*)$')):
            guids = [g for v in re.findall(key, t, re.M) for g in re.findall(r'guid: (\w+)', v)]
            if not guids: bad.append(f'{p}: the {want} reference is empty')
    if bad: sys.exit('Not landed, a map would not be playable:\n  ' + '\n  '.join(bad) + '\nLet the build finish, or restore the last good files with `git checkout origin/main -- <the map scene, its _Geometry.asset, NavMesh and Minimap>` and delete the note in Logs.')
def check():
    # Text, art and scenes cannot break the build of the code.
    if any(CODE.search(f) for f in git('diff', '--name-only', '-z', 'origin/main', 'HEAD').stdout.split('\0')):
        r = subprocess.run([sys.executable, '-I', 'Tools/compile.py'], capture_output=True, text=True)
        if r.returncode: sys.exit('Not landed, it does not compile on top of main:\n' + (r.stdout + r.stderr)[-4000:])
def swallowed():
    """Refuse code that a comment in the middle of a joined line switches off: on 23 December that silenced a whole reel of films and two test limits."""
    bad = []
    for f in git('diff', '--name-only', '--diff-filter=AM', '-z', 'origin/main', 'HEAD').stdout.split('\0'):
        if not f.endswith('.cs') or not os.path.isfile(f): continue
        for n, l in enumerate(open(f, errors='replace'), 1):
            m = re.match(r'((?:[^"/]|"(?:\\.|[^"\\])*"|/(?!/))*)//(.*)$', l)
            if m and m.group(1).strip() and re.search(r'[;{}]\s*$', m.group(2)): bad.append(f'{f}:{n}: //{m.group(2)[:150]}')
    if bad: sys.exit('Not landed, a comment in the middle of the line switches off the code behind it (move the comment to the end, or end it without ; { }):\n  ' + '\n  '.join(bad[:10]))
def glow():
    """Refuse a material that has an emission colour but would not glow: URP drops _EMISSION from new materials unless their flags contain RealtimeDirectEmission (8). See MaterialCare.cs."""
    own = lambda p: not re.search(r'#pragma\s+(shader_feature|multi_compile)\S*[^\n]*\b_EMISSION\b', open(p, errors='replace').read())
    free = {g for p in glob.glob('Assets/**/*.shader', recursive=True) if own(p) for g in re.findall(r'guid: (\w+)', open(p + '.meta').read())}  # our shaders without that switch
    bad = []
    for p in glob.glob('Assets/**/*.mat', recursive=True):
        t = open(p, errors='replace').read(); c = re.search(r'- _EmissionColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+)', t)
        if not c or max(map(float, c.groups())) < .001 or re.search(r'm_Shader: .*guid: (\w+)|$', t).group(1) in free: continue
        if '  - _EMISSION\n' not in t.split('m_InvalidKeywords')[0] or not int(re.search(r'm_LightmapFlags: (\d+)', t).group(1)) & 8 or '    - _Emission: 0\n' in t: bad.append(p)
    if bad: sys.exit('Not landed, these have an emission colour but would not glow:\n  ' + '\n  '.join(bad[:30]) + '\nIn the script that makes them use material.Glow(colour), or repair all at once: python3 -I Tools/u.py method Hardscope.EditorTools.MaterialCare.Apply')
sync = '--sync' in sys.argv
if not sync and (len(sys.argv) != 2 or sys.argv[1].startswith('-') or len(sys.argv[1].split()) < 3): sys.exit(__doc__ + '\nNothing landed. The message must say in at least three words what changed.')
if not sync: maps(); glow()
metas()
msg = 'WIP before sync' if sync else (sys.argv[1] if len(sys.argv) > 1 else sys.exit(__doc__))
if git('status', '--porcelain').stdout.strip(): git('add', '-A'); staged(); git('commit', '-q', '-m', msg + '\n\n' + TRAILER)
if sync: rebase(); arrived.append(1); print('in sync with main at', git('rev-parse', '--short', 'origin/main').stdout.strip()); sys.exit()
rebase(); swallowed(); check() # the slow part before the lock: under it, only what others landed meanwhile is compiled
with open(folder('') + 'land.lock', 'w') as lk:
    fcntl.flock(lk, fcntl.LOCK_EX); rebase(); tidy(); maps(); glow()
    check()
    git('push', '-q', 'origin', 'HEAD:main'); arrived.append(1); print('landed', git('log', '-1', '--format=%h %s').stdout.strip())
