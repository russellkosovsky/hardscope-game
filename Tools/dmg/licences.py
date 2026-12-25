#!/usr/bin/env python3
"""Writes the licence texts that must travel with the game, and the full list of works, into the app:  python3 -I Tools/dmg/licences.py Build/HARDSCOPE.app/Contents/Resources/Licences.txt
The same list is in the game under Credits. Fails if a work has no author, licence or link."""
import collections, json, os, sys, textwrap
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); works = json.load(open(f'{root}/Tools/assets/credits.json', encoding='utf-8'))
bare = [k for k, w in works.items() if not all(w.get(f) for f in ('title', 'author', 'license', 'url'))]
if bare: sys.exit(f'{len(bare)} works without title, author, licence or link: {bare[:5]}')
LINKS = {'CC BY 4.0': 'https://creativecommons.org/licenses/by/4.0/', 'CC BY 3.0': 'https://creativecommons.org/licenses/by/3.0/', 'CC0 1.0': 'https://creativecommons.org/publicdomain/zero/1.0/', 'Apache 2.0': 'https://www.apache.org/licenses/LICENSE-2.0', 'MIT': '', 'SIL OFL 1.1': 'https://openfontlicense.org', 'SIL Open Font License 1.1': 'https://openfontlicense.org'}
new = {w['license'] for w in works.values()} - set(LINKS)
if new: sys.exit(f'licences this script does not know, check that they allow sharing: {new}')
rule = '\n' + '=' * 78 + '\n'; out = ['HARDSCOPE: licences and credits', '', *textwrap.wrap('The game is a private test build. It is made with Unity (https://unity.com/legal). Everything below was made by others and is used under the licence it stands under. The works are provided as they are, without warranties. None of their authors endorses this game.', 78)]
MIT = 'Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.'
MIT = '\n\n'.join('\n'.join(textwrap.wrap(p, 78)) for p in MIT.split('\n\n'))
notices = {'rocketbox': 'Copyright (c) 2020 Microsoft'}; unknown = [k for k, w in works.items() if w['license'] == 'MIT' and k not in notices]
if unknown: sys.exit(f'add the copyright line of these MIT works to this script: {unknown}')
for k, line in notices.items():
    if k in works: out += [rule, f"{works[k]['title']} (MIT License)", '', line, '', MIT]
for what, where in (('Archivo, the typeface of the menus', 'UI/Fonts'), ('IM Fell English, the typeface of old print in Zombies', 'Zombies/Quest/Art')): out += [rule, what, '', open(f'{root}/Assets/Game/{where}/OFL.txt', encoding='utf-8').read().strip()]   # the two that travel as type; of all others only painted letters are in the game
groups = collections.defaultdict(list)
for w in works.values(): groups[w['license']].append(w)
for lic in sorted(groups, key=lambda l: (0 if l.startswith('CC BY') else 2 if l.startswith('CC0') else 1, l)):
    out += [rule, lic + ('   ' + LINKS[lic] if LINKS[lic] else ''), '']
    for w in sorted(groups[lic], key=lambda w: (w['author'].lower(), w['title'].lower())): out += [f"{w['title']}, by {w['author']}", f"    {w['url']}"] + ([f"    changes: {w.get('changes', 'modified for this game')}"] if lic.startswith('CC BY') else [])
open(sys.argv[1], 'w', encoding='utf-8').write('\n'.join(out) + '\n'); print(f'licences: {len(works)} works by {len({w["author"] for w in works.values()})} authors')
