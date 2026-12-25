#!/usr/bin/env python3
"""Do the credits name exactly the works that are in the project, no more and no less? Compares credits.json with every model, picture, sound and font under Assets/Game.
  python3 -I Tools/assets/check_credits.py             says what does not fit; exit code 1 if anything is wrong
  python3 -I Tools/assets/check_credits.py --repair    first takes out the works that nothing was made from (git keeps them) and writes the credits page anew
Where a file comes from says: prop.json and surface.json beside it, Tools/audio/used.json for recordings, Tools/assets/origins.txt for all the rest.
A work needs title, author, link and a licence that lets an open source game pass it on; those under CC BY must say on the credits page that they were changed."""
import collections, fnmatch, json, os, re, subprocess, sys
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); os.chdir(ROOT); HOME = 'Assets/Game/'; LIST = 'Tools/assets/credits.json'; PAGE = HOME + 'UI/Resources/Credits.txt'
GOOD = {'CC0 1.0', 'CC BY 4.0', 'CC BY 3.0', 'MIT', 'SIL OFL 1.1', 'SIL Open Font License 1.1', 'Apache 2.0'}
ART = re.compile(r'\.(png|jpe?g|tga|tiff?|psd|exr|hdr|fbx|glb|gltf|obj|blend|ttf|otf|wav|ogg|mp3|flac|hsb)$|Characters/Clips/.*\.asset$', re.I)

def braces(p):
    """a/{b,c}/* to a/b/* and a/c/*"""
    m = re.search(r'\{([^{}]*)\}', p); return [q for x in m[1].split(',') for q in braces(p[:m.start()] + x + p[m.end():])] if m else [p]
def works(): return json.load(open(LIST, encoding='utf-8'))
def named(text, d):
    """The works a prop or surface names: 'polyhaven:a, b' or 'made here from polyhaven:a, b'."""
    if text in d: return {text}
    hit = {k for k in d if re.search(r'(?<![\w:-])(?:' + re.escape(k.split(':')[0]) + r':)?' + re.escape(k.split(':')[-1]) + r'(?![\w-])', text)}
    return hit or ({'own'} if text.startswith(('own', 'made here')) else {text})

def origins(d):
    """File -> the works it was made from. An empty set: nobody has said."""
    files = [f[len(HOME):] for f in subprocess.run(['git', 'ls-files', '-co', '--exclude-standard', HOME], capture_output=True, text=True).stdout.split('\n') if f.startswith(HOME) and ART.search(f) and os.path.exists(f)]
    beside = {}
    for f in subprocess.run(['git', 'ls-files', '-co', '--exclude-standard', HOME], capture_output=True, text=True).stdout.split('\n'):
        if os.path.basename(f) in ('prop.json', 'surface.json') and os.path.exists(f): beside[os.path.dirname(f)[len(HOME):]] = named(str(json.load(open(f)).get('source')), d)
    lines = []
    for l in open('Tools/assets/origins.txt', encoding='utf-8'):
        l = l.split('#')[0]
        if ' : ' in l: p, w = l.split(' : ', 1); lines += [(re.compile(fnmatch.translate(q)), {x.strip() for x in w.split(',')}, q) for q in braces(p.strip())]
    heard = json.load(open('Tools/audio/used.json')); out = {}; idle = {q for _, _, q in lines}
    for f in files:
        got = set(beside.get(os.path.dirname(f), ()))
        for rx, w, q in lines:
            if rx.match(f): got |= w; idle.discard(q)
        if f.startswith('Audio/Clips/'): got |= {'freesound:' + i for i in heard.get(f[len('Audio/Clips/'):], ())}
        out[f] = got
    return out, idle

def page(d):
    """The text of the credits page, the same as CreditsBaker.cs writes before every build."""
    src = open(HOME + 'UI/Editor/CreditsBaker.cs', encoding='utf-8').read(); mine = re.search(r'AppendLine\("(Every model.*?)"\)', src)[1]
    terms = {m[1]: (m[2], (m[3] or '').replace('\\"', '"') or None) for m in re.finditer(r'"([^"]+)" => \("(http[^"]+)", (?:null|"((?:[^"\\]|\\.)*)")\)', src)}; g = lambda w, k, o='': w.get(k) or o; out = ['# HARDSCOPE', mine]
    by = collections.defaultdict(list)
    for w in d.values(): by[g(w, 'license', 'Licence not recorded').replace('SIL OFL', 'SIL Open Font License')].append(w)
    for lic, ws in sorted(by.items(), key=lambda x: (0 if x[0].startswith('CC BY') else 2 if x[0].startswith('CC0') else 1, -len(x[1]))):
        out.append('# ' + lic); link, notice = terms.get(lic, (None, None)); out += [x for x in (link, notice) if x]; people = collections.defaultdict(list)
        for w in ws: people[g(w, 'author', 'Unknown')].append(w)
        for a in sorted(people, key=str.upper):
            out.append('@ ' + a)
            if lic.startswith('CC0'): out.append(', '.join(sorted({g(w, 'title').replace('_', ' ') for w in people[a]}, key=str.upper))); continue
            for w in sorted(people[a], key=lambda w: g(w, 'title').upper()):
                made = g(w, 'changes', 'modified for this game' if lic.startswith('CC BY') else ''); out.append(g(w, 'title') + '    ' + (f'({made.rstrip(".")})    ' if made else '') + g(w, 'url'))
    return '\n'.join(out) + '\n'

def main():
    d = works(); made, idle = origins(d); used = set().union(*made.values()) - {'own'}; bad = []
    spare = sorted(k for k in d if k not in used)
    if '--repair' in sys.argv and spare:
        for k in spare: del d[k]
        json.dump(d, open(LIST, 'w', encoding='utf-8'), indent=1, sort_keys=True, ensure_ascii=False); print(f'{len(spare)} works taken out of the list'); spare = []
    if '--repair' in sys.argv: open(PAGE, 'w', encoding='utf-8').write(page(d))
    bad += [f'no origin: {f}' for f, w in made.items() if not w] + [f'not in the credits: {k}, but {next(f for f, w in made.items() if k in w)} is made from it' for k in sorted(used - set(d))] + [f'nothing is made from it: {k} ({d[k].get("title")})' for k in spare]
    bad += [f'a line of origins.txt fits no file: {q}' for q in sorted(idle)]
    for k, w in d.items():
        bad += [f'{k} has no {x}' for x in ('title', 'author', 'url', 'license') if not w.get(x)]
        if w.get('license') not in GOOD: bad.append(f'{k}: {w.get("license")} does not let an open source game pass it on')
    text = open(PAGE, encoding='utf-8').read(); lic = ''; have = collections.Counter()
    for l in text.split('\n'):
        if l.startswith('# '): lic = l[2:]
        elif lic.startswith('CC BY') and '    ' in l and not re.search(r'    \([^)]+.*\)    http', l): bad.append('the page does not say that it was changed: ' + l[:80])
    gone = [w['title'] for w in d.values() if (w['url'] if not w['license'].startswith('CC0') else w['title'].replace('_', ' ')) not in text]; links = {w['url'] for w in d.values()}; more = [l for l in text.split('\n') if (m := re.search(r'    (https?://\S+)$', l)) and m[1] not in links]
    bad += [f'missing on the credits page: {t}' for t in gone] + [f'too much on the credits page: {l[:90]}' for l in more]
    print(f'{len(made)} files from {len(used)} works, {len(d)} works in the list, {sum(w == {"own"} for w in made.values())} files are our own')
    for b in bad[:60]: print('  ', b)
    print('the credits fit' if not bad else f'{len(bad)} things do not fit'); return 1 if bad else 0
if __name__ == '__main__': sys.exit(main())
