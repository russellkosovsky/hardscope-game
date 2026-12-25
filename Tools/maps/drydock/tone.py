"""Pulls over-bright scans back to working-port colours. Run once after props.sh / surface.py (it marks what it did). $VENV/python Tools/maps/drydock/tone.py"""
import json, os, glob
import numpy as np
from PIL import Image
R = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')) + '/Assets/Game/'
J = {  # file pattern: saturation, tint
    'Environment/Props/PalletTubs/T_*1_BC.jpg': (.26, (.66, .72, .76)), 'Environment/Props/PlasticTub/T_*_BC.jpg': (.26, (.66, .72, .76)), 'Environment/Props/PalletSacks/T_*1_BC.jpg': (.55, (.80, .78, .74)), 'Environment/Props/CementBag/T_*_BC.jpg': (.55, (.80, .78, .74)),
    'Environment/Props/PalletCartons*/T_*1_BC.jpg': (.72, (.86, .84, .82)), 'Environment/Props/CardboardBox/T_*_BC.jpg': (.72, (.86, .84, .82)), 'Environment/Props/Forklift/T_*_BC.jpg': (.80, (.88, .84, .80)), 'Environment/Props/OceanBuoy/T_*_BC.jpg': (.72, (.86, .82, .80)), 'Environment/Props/RoadBarrier/T_*_BC.jpg': (.85, (.92, .92, .92)),
    'Maps/Drydock/Surfaces/CladdingGreen/T_*_BC.jpg': (.10, (.62, .76, .82)), 'Maps/Drydock/Surfaces/PlywoodWorn/T_*_BC.jpg': (.60, (.62, .60, .56)) }
for pat, (sat, tint) in J.items():
    for f in glob.glob(R + pat):
        mark = os.path.dirname(f) + ('/prop.json' if '/Props/' in f else '/surface.json'); j = json.load(open(mark)); done = j.setdefault('toned', [])
        if os.path.basename(f) in done: continue
        a = np.asarray(Image.open(f).convert('RGB')).astype(np.float32) / 255; g = (a @ np.array([.3, .59, .11], np.float32))[..., None]; a = (g + (a - g) * sat) * np.array(tint, np.float32); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f, quality=92); done.append(os.path.basename(f)); json.dump(j, open(mark, 'w'), indent=1); print('toned', os.path.relpath(f, R))
