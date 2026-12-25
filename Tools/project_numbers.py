#!/usr/bin/env python3
"""Counts what the project is made of, from the repository itself:  python3 -I Tools/project_numbers.py"""
import collections, datetime, json, os, re, subprocess
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
def git(*a): return subprocess.run(['git', *a], capture_output=True, text=True, errors='replace').stdout
files = [f for f in git('ls-files').split('\n') if f and os.path.isfile(f)]; when = [datetime.datetime.fromisoformat(l) for l in git('log', '--format=%aI').split()]
def lines(match): n = [sum(1 for l in open(f, encoding='utf-8', errors='replace') if l.strip()) for f in files if match(f)]; return len(n), sum(n)
code = lambda f: f.endswith('.cs') and f.startswith('Assets/'); editor = lambda f: '/Editor/' in f; test = lambda f: re.search(r'/(Tests|Scenarios|Gallery|Review|Harness)/', f) is not None
hours = sorted({w.astimezone().replace(minute=0, second=0, microsecond=0) for w in when})
print(f'commits            {len(when)}, first {min(when):%Y-%m-%d %H:%M}, last {max(when):%Y-%m-%d %H:%M} ({(max(when) - min(when)).total_seconds() / 3600:.1f} hours apart, in {len(hours)} different clock hours)')
for name, m in (('game code', lambda f: code(f) and not editor(f) and not test(f)), ('content builders', lambda f: code(f) and editor(f)), ('tests, scenarios', lambda f: code(f) and test(f) and not editor(f)), ('shaders', lambda f: f.startswith('Assets/') and f.endswith(('.shader', '.hlsl', '.compute'))), ('native code', lambda f: f.startswith('Tools/') and f.endswith(('.m', '.c', '.h', '.mm'))), ('Python and shell', lambda f: f.startswith('Tools/') and f.endswith(('.py', '.sh')))): n, l = lines(m); print(f'{name:18} {n} files, {l} lines that are not empty')
unit = sum(len(re.findall(r'\[(?:Test|TestCase|UnityTest)\b', open(f, encoding='utf-8', errors='replace').read())) for f in files if code(f)); scen = sum(len(re.findall(r'class \w+ : Scenario\b', open(f, encoding='utf-8', errors='replace').read())) for f in files if code(f))
print(f'checks             {unit} unit test cases, {scen} scripted runs of the real game'); kind = collections.Counter(os.path.splitext(f)[1].lower() for f in files if f.startswith('Assets/'))
print(f'assets             {kind[".fbx"]} models, {kind[".png"] + kind[".jpg"]} pictures, {kind[".wav"] + kind[".ogg"]} sounds, {kind[".prefab"]} prefabs, {kind[".mat"]} materials, {sum(1 for f in files if f.endswith(".unity") and "/Dev/" not in f)} scenes; {sum(os.path.getsize(f) for f in files) / 1e9:.2f} GB in all')
w = json.load(open('Tools/assets/credits.json', encoding='utf-8')); lic = collections.Counter(x['license'] for x in w.values()); print(f'works of others    {len(w)} by {len({x["author"] for x in w.values()})} authors: ' + ', '.join(f'{n} {l}' for l, n in lic.most_common()))
mods = collections.Counter(f.split('/')[2] for f in files if code(f)); print('modules            ' + ', '.join(f'{m} {n}' for m, n in mods.most_common()))
