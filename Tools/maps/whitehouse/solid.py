"""Free models often say "see-through" or "glowing" where their pictures hold neither. Makes such materials of a prop solid: .png without holes -> .jpg, black glow maps away.   solid.py <folder of the prop> ..."""
import json, os, sys, numpy as np
from PIL import Image
for d in sys.argv[1:]:
    f = d + '/prop.json'; j = json.load(open(f))
    for m in j['materials']:
        b = m.get('bc', ''); e = m.get('e')
        if b.endswith('.png') and m.get('color', [1] * 4)[3] == 1 and (im := Image.open(f'{d}/{b}').convert('RGBA')).getextrema()[3][0] >= 250: im.convert('RGB').save(f'{d}/{b[:-4]}.jpg', quality=93); [os.path.exists(x) and os.remove(x) for x in (f'{d}/{b}', f'{d}/{b}.meta')]; m.update(bc=b[:-4] + '.jpg', alpha='OPAQUE')
        if e and np.asarray(Image.open(f'{d}/{e}')).max() < 12: [os.path.exists(x) and os.remove(x) for x in (f'{d}/{e}', f'{d}/{e}.meta')]; m.pop('e'); m.pop('emission', None)
    json.dump(j, open(f, 'w'), indent=1)
