"""Turn a downloaded model into a game-ready prop: textures packed, real-world size, pivot at bottom centre, LODs, collider choice.
  $VENV/python Tools/assets/prop.py sketchfab:<uid> <Name> [options]      (downloads it if needed; CC0/CC-BY only)
  $VENV/python Tools/assets/prop.py polyhaven:<id>  <Name> [options]
  $VENV/python Tools/assets/prop.py path/model.glb  <Name> [options]
Options: --height M | --length M (longest horizontal side) | --size W,H,D | --scale F     real size; ALWAYS check the printed size
         --yaw DEG --pitch DEG --roll DEG                                  turn it so its front faces +Z
         --tris N (4000) --lods N (3)   --tex PX (1024)   --surface Metal|Wood|... (Concrete)   --collider box|convex|mesh|none (box)
         --only REGEX / --drop REGEX (source mesh or material names)       --center (keep pivot at the middle)   --list (print the parts and stop)
         --dir Assets/Game/Maps/<Map>/Props   (for things only one map uses)
         --origin KEY (when the source is a file made from somebody's model: its key in credits.json, or "own")
         --share PROP (use the materials of that prop, made earlier from the same source, in the same folder; no textures are written)
Then run in Unity:  python3 -I Tools/u.py method Hardscope.EditorTools.PropBuilder.BuildAll   -> P_<Name>.prefab
VENV=$(dirname $(python3 -I Tools/where.py python))"""
import json, os, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import ROOT, RAW, BLENDER
from gltf_textures import Doc, pack
BL = BLENDER
def main():
    a = sys.argv[1:]
    if len(a) < 2: sys.exit(__doc__)
    o = dict(tris=4000, lods=3, tex=1024, surface='Concrete', collider='box'); pos = []; i = 0
    while i < len(a):
        if a[i] in ('--center', '--list'): o[a[i][2:]] = True
        elif a[i].startswith('--'): o[a[i][2:]] = a[i + 1]; i += 1
        else: pos.append(a[i])
        i += 1
    src, name = pos
    here = os.path.dirname(os.path.abspath(__file__))
    if src.startswith('sketchfab:'):
        u = src[10:]; p = f'{RAW}/objaverse/{u}/model.glb'
        if not os.path.exists(p): subprocess.run([sys.executable, here + '/objaverse.py', 'get', u], check=True)
    elif src.startswith('polyhaven:'):
        u = src[10:]; p = f'{RAW}/polyhaven/model/{u}/{u}.gltf'
        if not os.path.exists(p): subprocess.run([sys.executable, here + '/polyhaven.py', 'model', u, '--res', '2k'], check=True)
    else: p = os.path.abspath(src)
    out = f"{ROOT}/{o.get('dir', 'Assets/Game/Environment/Props')}/{name}"; os.makedirs(out, exist_ok=True); job = dict(src=p, out=out, name=name, **{k: v for k, v in o.items()}); jf = f'{out}/.job.json'; json.dump(job, open(jf, 'w'))
    r = subprocess.run([BL, '-b', '--factory-startup', '--disable-autoexec', '-P', here + '/prop_blender.py', '--', jf], capture_output=True, text=True); os.remove(jf)
    for l in (r.stdout + r.stderr).splitlines():
        if l.startswith('@@') or 'Error' in l and 'glTF' not in l or 'Traceback' in l: print(l)
    if o.get('list'): return
    rj = f'{out}/.result.json'
    if not os.path.exists(rj): sys.exit('Blender step failed:\n' + r.stdout[-1500:] + r.stderr[-1500:])
    res = json.load(open(rj)); os.remove(rj)
    if 'share' in o:
        json.dump(dict(name=name, surface=o['surface'], collider=o['collider'], size=res['size'], tris=res['tris'], source=o.get('origin', src), share=o['share'], materials=[dict(name=f'M_{name}' + (f'_{k}' if len(res['materials']) > 1 else '')) for k in range(len(res['materials']))]), open(f'{out}/prop.json', 'w'), indent=1)
        print(f"{name}: size {res['size'][0]:.2f} x {res['size'][1]:.2f} x {res['size'][2]:.2f} m, tris {res['tris']}, materials of {o['share']}"); return
    doc = Doc(p); mats = []; many = len(res['materials']) > 1
    for k, idx in enumerate(res['materials']):
        d = pack(doc, idx, f'{out}/T_{name}' + (f'_{k}' if many else ''), int(o['tex'])); d['name'] = f'M_{name}' + (f'_{k}' if many else ''); mats.append(d)
    json.dump(dict(name=name, surface=o['surface'], collider=o['collider'], size=res['size'], tris=res['tris'], source=o.get('origin', src), materials=mats), open(f'{out}/prop.json', 'w'), indent=1)
    print(f"{name}: size {res['size'][0]:.2f} x {res['size'][1]:.2f} x {res['size'][2]:.2f} m (w x h x d), tris {res['tris']}, {len(mats)} material(s) -> {out}")
main()
