"""What the page Now knows (now.html): the finished games in Build/, what has landed lately, the free disk. The lines of the lead stand in Review/now.json (serve.py --now "text")."""
import functools, glob, os, plistlib, re, shutil, subprocess, time
from share import REPO, much, read

# No spoilers: whoever plays the White House wants to find its secret alone. A landing that touches it, or whose words come near it, shows only "Easter egg work" until somebody asks for it.
PLACES = 'Assets/Game/Zombies/Quest/', 'docs/WHITEHOUSE.md'
WORDS = re.compile(r"\b(secrets?|easter|quests?|1814|oath\w*|embers?|hearths?|eagles?|lanterns?|finales?|portraits?|braziers?|switchboard|feathers?|waltz|music box(es)?|good ?boy|last dance|walled|ash|ashes|kennel|nursery|spoilers?|(?-i:General|GENERAL)|WHITEHOUSE\.md)\b", re.I)
NEAR = re.compile(r"\b(clocks?|desk|letters?|telephone|phone|watch|keys?|valves?|standards?|paintings?|eyes|morning|vault|medals?|guide|fountain|plates?|steps?|story|collar|bowl|writings?|chalk|operator|end|credits)\b", re.I)  # harmless anywhere else, not when it is about this house
HOUSE = re.compile(r'White ?House|\bhouse\b|Zombie|Dread|Whiteout|(?-i:\bZm|\bNight|\bWh[A-Z])', re.I)
def hidden(text, files): return any(f.startswith(PLACES) for f in files) or bool(WORDS.search(text)) or bool(NEAR.search(text) and (HOUSE.search(text) or any('WhiteHouse' in f for f in files)))

def run(*command):
    try: return subprocess.run(command, capture_output=True, text=True, errors='replace').stdout
    except OSError: return ''  # no git here
def weight(folder):
    """What a folder holds, in bytes."""
    sizes = 0
    for d, _, files in os.walk(folder):
        for f in files:
            try: sizes += os.lstat(f'{d}/{f}').st_size
            except OSError: pass  # gone meanwhile
    return sizes
def first(text):
    """The first sentence, and not all of it when it is a long one."""
    s = re.split(r'(?<=[.!?])\s+(?=[A-Z“"(])', text, maxsplit=1)[0]; return s if len(s) < 190 else s[:180].rsplit(' ', 1)[0].rstrip(',;:') + ' ...'

@functools.lru_cache(maxsize=2)
def history(head, count):
    out = []
    for one in run('git', '-C', REPO, 'log', f'-n{count}', '--format=%x1e%h%x1f%ct%x1f%s%x1f%b%x1f', '--name-only', head).split('\x1e')[1:]:
        commit, when, title, more, files = one.split('\x1f'); files = files.split('\n'); more = re.sub(r'(?m)^[\w-]+: https?://\S+$|^(Co-Authored|Signed-off)-[Bb]y:.*$', '', more).strip()
        out.append(dict(commit=commit, time=int(when), hidden=hidden(f'{title} {more}', files), text=first(title), whole=title + ('\n' + more if more else '')))
    return out
def landings(count=60):
    """The newest first. Of the hidden ones only that they are there: their words are asked for one by one (landing)."""
    head = run('git', '-C', REPO, 'rev-parse', 'HEAD').strip()
    return [{k: v for k, v in l.items() if k not in ('text', 'whole') or not l['hidden']} for l in history(head, count)] if head else []
def landing(commit): return next((l for l in history(run('git', '-C', REPO, 'rev-parse', 'HEAD').strip(), 1000) if l['commit'] == commit), None)

@functools.lru_cache(maxsize=64)
def build(app, changed):
    with open(f'{app}/Contents/Info.plist', 'rb') as f: about = plistlib.load(f)
    try: commit = read(f'{app}/Contents/Resources/Data/StreamingAssets/commit.txt').split()[0]
    except (OSError, IndexError): commit = ''
    return dict(name=os.path.basename(app)[:-4], version=about.get('CFBundleShortVersionString', ''), commit=commit, time=int(changed), size=much(weight(app)))
def builds():
    """The finished games, the newest first. running: with a window. testing: one that plays by itself without a window."""
    going = run('/bin/ps', '-axww', '-o', 'command=').splitlines(); out = []
    for app in glob.glob(f'{REPO}/Build/*.app'):
        mine = ['-batchmode' in l for l in going if f'{app}/Contents/MacOS/' in l]
        try: out.append(dict(build(app, os.path.getmtime(app)), running=False in mine, testing=True in mine))
        except (OSError, ValueError, plistlib.InvalidFileException): pass  # just being built or copied
    return sorted(out, key=lambda b: b['time'], reverse=True)
def play(name, opener):
    """Opens one of them, and nothing else: the name has to be in Build/."""
    b = next((b for b in builds() if b['name'] == name), None)
    if not b: raise ValueError('This game is not in the folder Build any more')
    r = subprocess.run([opener, *(['-n'] if b['testing'] and not b['running'] else []), f'{REPO}/Build/{name}.app'], capture_output=True, text=True)  # -n: a second one, else macOS would only point at the one without a window
    if r.returncode: raise ValueError(f'macOS did not open it: {r.stderr.strip()[-300:]}')
    return dict(said='It was running already, and is in front now' if b['running'] else 'It is starting. The first picture takes a few seconds')
def state(lines, count): return dict(lines=lines, builds=builds(), landings=landings(count), total=int(run('git', '-C', REPO, 'rev-list', '--count', 'HEAD').strip() or 0), hour=len(run('git', '-C', REPO, 'log', '--since=1 hour ago', '--format=%h').split()), disk=much(shutil.disk_usage(REPO).free), clock=int(time.time()))
