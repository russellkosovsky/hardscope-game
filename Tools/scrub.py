#!/usr/bin/env python3
"""Takes this Mac's traces out of a finished app, then looks for any that are left.  python3 -I Tools/scrub.py Build/HARDSCOPE.app [--check] [--skip name]
The compiler writes the full path of the project into every library. Paths are blanked at the same length, so nothing moves; sign the app afterwards (make_dmg.sh does).
Fails if the login name's home folder, the owner's name, mail address or the Mac's name is still in any file."""
import os, re, subprocess, sys
app = os.path.abspath(sys.argv[1]); check = '--check' in sys.argv; skip = sys.argv[sys.argv.index('--skip') + 1] if '--skip' in sys.argv else None; root = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); home = os.path.expanduser('~')
def out(*a):
    try: return subprocess.run(a, capture_output=True, text=True, timeout=10).stdout.strip()
    except (OSError, subprocess.TimeoutExpired): return ''
paths = sorted({p for r in (root, home) for p in (r, r.removeprefix('/private'))}, key=len, reverse=True)
names = {out('id', '-F'), out('git', '-C', root, 'config', 'user.email'), out('scutil', '--get', 'ComputerName'), out('scutil', '--get', 'LocalHostName')}; names |= {w for n in list(names) for w in re.split(r'[\s@]+', n) if len(w) > 5 and '.' not in w}
generic = {'macbook', 'laptop', 'studio', 'iphone'}; names = {n for n in names if len(n) > 5 and n.lower() not in generic}
def forms(s): return (s.encode(), s.encode('utf-16-le'))
elsewhere = re.compile(rb'/(?:Users|private|Volumes)/[\x20-\x7e]{1,300}?(?=/Library/Bee/)') # built in another copy of the project
blanked = 0; left = []
for d, dirs, files in os.walk(app):
    dirs[:] = [x for x in dirs if x != skip]
    for f in files:
        p = os.path.join(d, f)
        if os.path.islink(p): continue
        data = open(p, 'rb').read(); new = data
        if not check:
            for s in paths:
                blank = '/' + '-' * (len(s) - 1)
                for a, b in zip(forms(s), forms(blank)): blanked += new.count(a); new = new.replace(a, b)
            new, n = elsewhere.subn(lambda m: b'/' + b'-' * (len(m[0]) - 1), new); blanked += n
            if new != data:
                with open(p, 'r+b') as h: h.write(new)
        if elsewhere.search(new): left.append((os.path.relpath(p, app), 'a project path'))
        low = new.lower()
        for s in paths + ([] if '/Contents/Frameworks/' in p else sorted(names)): # Unity's own libraries name their authors
            if any(x in low for x in forms(s.lower())): left.append((os.path.relpath(p, app), s))
print(f'{blanked} paths blanked; ' + ('no trace of this Mac or its owner left' if not left else f'{len(left)} traces LEFT'))
for p, s in left[:20]: print('  ', p, '<-', s)
sys.exit(1 if left else 0)
