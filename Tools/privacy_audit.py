#!/usr/bin/env python3
"""Before anything is published: looks for home folders, account names, mail addresses, keys and links to private sessions in every file of the repository (binary ones too), in file names and in the history.
  python3 -I Tools/privacy_audit.py            prints what it finds, exit code 1 if anything is left"""
import collections, getpass, os, re, subprocess, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
def out(*a):
    try: return subprocess.run(a, capture_output=True, text=True, errors='replace', timeout=60).stdout.strip()
    except (OSError, subprocess.TimeoutExpired): return ''
login = getpass.getuser(); person = {w.lower() for n in (out('id', '-F'), out('git', 'config', 'user.name')) for w in n.split() if len(w) > 4}; mail = out('git', 'config', 'user.email').lower()
machine = {n.lower() for n in (out('scutil', '--get', 'ComputerName'), out('scutil', '--get', 'LocalHostName')) if len(n) > 5}; drives = {d.lower() for d in os.listdir('/Volumes') if os.path.ismount('/Volumes/' + d) and d not in ('Macintosh HD', 'Recovery')} if os.path.isdir('/Volumes') else set()
plain = {'home folder': [f'/users/{login}', f'c:\\users\\{login}'], 'temporary folder': ['/private/tmp/claude'], 'owner': sorted(person) + ([mail] if mail else []), 'this Mac': sorted(machine | {d for d in drives if len(d) > 4}), 'private session': ['claude.ai/code/session', 'claude.ai/chat/']}
word = re.compile(rb'(?<![a-z0-9])' + re.escape(login.encode()) + rb'(?![a-z0-9])'); keys = re.compile(rb'sk-[A-Za-z0-9_-]{24,}|gh[pousr]_[A-Za-z0-9]{30,}|AKIA[0-9A-Z]{16}|BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY|xox[bap]-[0-9A-Za-z-]{10,}')
# Words that are in the world for other reasons: authors of credited works, Unity's own build paths.
credits = open('Tools/assets/credits.json', 'rb').read().lower() if os.path.exists('Tools/assets/credits.json') else b''
found = collections.defaultdict(list); files = [f for f in out('git', 'ls-files').split('\n') if os.path.isfile(f) and f != 'Tools/privacy_audit.py']   # this file names what it looks for
def look(name, data, text):
    low = data.lower()
    for kind, words in plain.items():
        for w in words:
            for enc in ('utf-8', 'utf-16-le'):
                n = low.count(w.encode(enc))
                if n and not (kind == 'owner' and w.encode() in credits): found[kind].append((name, n, w)); break
    if text and (m := word.search(low)): found['login name'].append((name, len(word.findall(low)), low[max(0, m.start() - 25):m.end() + 25].decode(errors='replace').replace('\n', ' ')))
    if m := re.search(rb'/var/folders/[a-z0-9_]{2}/', low): found['temporary folder'].append((name, 1, m[0].decode()))
    if m := keys.search(data): found['key?'].append((name, 1, m[0][:12].decode(errors='replace') + '...'))
for f in files: d = open(f, 'rb').read(); look(f, d, b'\0' not in d[:4096])
for f in files:
    if any(p in f.lower() for p in person) or re.search(rf'(?<![a-z0-9]){re.escape(login)}(?![a-z0-9])', f.lower()): found['file name'].append((f, 1, ''))
who = collections.Counter(out('git', 'log', '--format=%an <%ae>').split('\n')); trail = out('git', 'log', '--format=%B').count('claude.ai/code/session')
print(f'{len(files)} files looked at, {sum(who.values())} commits by {len(who)} name(s); {trail} commit messages link to a private session')
for kind, hits in found.items():
    print(f'\n{kind}: {len(hits)} files')
    for name, n, w in hits[:60]: print(f'  {name}  ({n}x {w})')
sys.exit(1 if found else 0)
