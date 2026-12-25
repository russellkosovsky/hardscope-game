#!/usr/bin/env python3
"""Makes the settings saved on this Mac the ones every new player starts with.
  python3 -I Tools/house_settings.py           show what new players get now and what this would change
  python3 -I Tools/house_settings.py --write   write Assets/Game/Core/Resources/HouseSettings.json, then build the game
Set everything to your liking in the game, close the settings page (it saves then), run this. A player who already has settings keeps them.

Left out, because it belongs to one finger, one Mac or one player: the calibrated forces (a custom firmness becomes the named step next to it), the picture
quality (the game picks it for each Mac), the pointing device, progress, records, custom classes, and gold on a gun, which has to be earned."""
import json, os, plistlib, re, subprocess, sys
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); OUT = f'{ROOT}/Assets/Game/Core/Resources/HouseSettings.json'
FINGER = {'trackpadFireForce', 'trackpadReleaseForce', 'trackpadAimForce', 'trackpadAimReleaseForce', 'trackpadRestForce', 'trackpadPressForce'}
MAC = {'quality', 'autoQuality', 'autoStepped', 'renderScale', 'pointer'}
PLAYER = {'trackpadIntroDone', 'selectedClass', 'zmBestRound', 'zmBestScore', 'zmRecords', 'zmSecrets', 'totalKills', 'totalQuickscopes', 'totalHeadshots', 'xp', 'gunHeadshots', 'playerName'}
SPARE = {'tactical': '<Keyboard>/g', 'lethal': '<Keyboard>/g'}  # a key for what has none on this Mac: others may want to use it
def saved():
    r = subprocess.run(['defaults', 'export', 'com.hardscope.game', '-'], capture_output=True); d = plistlib.loads(r.stdout) if r.returncode == 0 and r.stdout else {}
    s = d.get('hardscope.settings.v1') or sys.exit('No settings are saved on this Mac yet: open the game and change something first.')
    return json.loads(s)
def step(force):
    """The named firmness next to a calibrated force."""
    t = open(f'{ROOT}/Assets/Game/Trackpad/Aim/ForceTrigger.cs').read(); click = float(re.search(r'DefaultClick = ([\d.]+)f', t).group(1)); shares = [float(x) for x in re.findall(r'([\d.]+)f', re.search(r'Shares = \{(.*?)\}', t).group(1))]
    return min(range(len(shares)), key=lambda i: abs(shares[i] * click - force))
def house(d):
    h = {k: round(v, 4) if isinstance(v, float) else v for k, v in d.items() if k not in FINGER | MAC | PLAYER}
    for k, f in (('trackpadFirmness', 'trackpadFireForce'), ('trackpadAimFirmness', 'trackpadAimForce')):
        if h.get(k) == 4: h[k] = step(d[f])
    if h.get('bindings'):
        b = json.loads(h['bindings']); used = {p for e in b['list'] for p in e['path'].split('|')}
        for e in b['list']:
            if not e['path'] and not e['pad'] and SPARE.get(e['id']) not in used | {None}: e['path'] = SPARE[e['id']]; used.add(e['path'])
        h['bindings'] = json.dumps(b, separators=(',', ':'))
    h['classes'] = d.get('classes', [])[:5]  # the default ones; what stands behind them belongs to this player
    for c in h['classes']:
        for g in ('primaryGear', 'secondaryGear'):
            if c.get(g, {}).get('camo') == 'gold': c[g]['camo'] = ''
    return h
new = house(saved()); old = json.load(open(OUT)) if os.path.exists(OUT) else {}
for k in sorted(new.keys() | old.keys()):
    if k == 'classes':
        for i, c in enumerate(new.get(k, [])):
            if c != (old.get(k) or [{}] * 5)[i]: print(f'class {i + 1}: {json.dumps(c)}')
    elif new.get(k) != old.get(k): print(f'{k}: {old.get(k, "not set")} -> {new.get(k, "not set")}')
if new == old: print('New players already start with these settings.')
elif '--write' in sys.argv:
    if new.get('bindings') != old.get('bindings'): print('The keys changed: they are also written in README.md, docs/DESIGN.md, docs/publish/README.md and Tools/dmg/Read me first.txt.')
    os.makedirs(os.path.dirname(OUT), exist_ok=True); open(OUT, 'w').write(json.dumps(new, indent=1) + '\n'); print('Written to', os.path.relpath(OUT, ROOT))
else: print('Nothing written yet, add --write.')
