"""Poses one or more acts of clips_house.py anew and puts them into the .hsb that is there; every other clip in it stays as it is to the byte. For moves posed by hand (act(...)), which need no captured walks: no RAW, no sampled data.
  python one_act.py <body> <act>[,<act>] [preview dir]     e.g. one_act.py burster swell; HS_TRY=1: only the preview (.npz, see preview.py)
Then in Unity: Hardscope/Characters/White House, clips and prefabs (CharacterBuild.HouseMoves)."""
import sys, os, ast; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); import numpy as np, hsb
who, wanted = sys.argv[1], sys.argv[2].split(','); show = sys.argv[3] if len(sys.argv) > 3 else None; path = os.path.join(HERE, '../../Assets/Game/Characters/Source~/Clips', who + '.hsb')
src = open(os.path.join(HERE, 'clips_house.py')).read(); tools = open(os.path.join(HERE, 'clip_tools.py')).read()
sys.argv = [sys.argv[0], '', '', '']; g = {'__file__': os.path.join(HERE, 'clips_house.py'), '__name__': 'acts'}
def run(text, g):
    """Line by line: what needs a captured walk fails and is left out, the poses do not."""
    for node in ast.parse(text).body:
        try: exec(compile(ast.Module([node], []), 'clips', 'exec'), g)
        except Exception as e:
            if os.environ.get('HS_TELL'): print('left out, line', node.lineno, type(e).__name__, e)
run(tools, g)
parts = src.split('# ======')      # one part for each body, after the poses they share
run(parts[0].replace('from clip_tools import *', ''), g); g['finish'] = lambda name: None
for p in parts[1:]:
    g['clips'].clear(); run('# ' + p, g)      # also the bodies before it: some shorthands are theirs
    if f"finish('{who}')" in p: break
h, a = hsb.read(path); a = dict(a)
for n in wanted:
    c = g['clips'][n]; a[n + '.rot'] = np.round(np.array([g['unflip'](c.rot[:, b]) for b in range(g['NA'])]).transpose(1, 0, 2) * 32767).astype('i2'); a[n + '.hips'] = c.hips.astype('f4')
    for e in h['clips']:
        if e['name'] == n: print(n, e['frames'], '->', len(c), 'frames, hit', e['hit'], '->', c.meta.get('hit', 0)); e.update(frames=len(c), hit=float(c.meta.get('hit', 0)))
    if show: os.makedirs(show, exist_ok=True); np.savez(f'{show}/{who}_{n}.npz', rot=c.rot, hips=c.hips)
meta = {k: v for k, v in h.items() if k != 'arrays'}
if not os.environ.get('HS_TRY'): hsb.write(path, a, **meta); print('written', os.path.normpath(path))
