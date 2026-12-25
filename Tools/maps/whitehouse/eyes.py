"""Quest_EyePortrait1 to 6: faces larger than life without eyes, for the small secret "the eyes" (whquest puts living ones in). EyeL is the left one for who stands before it (Unity +X); scale of EyeL, EyeR = width of the eye in metres.
1 to 5: origin on the floor below, canvas 1.0 x 1.25, lower edge 1.1 m. 6: Door = frame and picture, hinge at its left edge seen from the front; Shelf in the niche behind.   Blender ... -P eyes.py [-- Name ...]"""
import json, os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *; from art import STY
for n in list(ALL): del ALL[n]
WHERE = json.load(open(os.path.dirname(os.path.abspath(__file__)) + '/eyes.json'))  # written by sitters.py: both eyes, 0 to 1 from the lower left of the picture
def frame(g, w, h, c, style): g.add(moulding(w - .012, h - .012, STY[style], 'GoldLeaf' if style != 'dark' else 'WalnutDark'), T(c)); g.box((c[0], -STY[style][-4][1] - .002, c[2] - h / 2 - .045), (.15, .004, .026), 'Brass', .001)
def eyes(k, i, w, h, c, parent=None):
    for name, (x, y) in zip(('EyeL', 'EyeR'), sorted(WHERE[f'eye{i}'])): k.part(name, None, (c[0] + (x - .5) * w, c[1] - .014, c[2] + (y - .5) * h), parent); k.scales[name] = round(.030 * h / .504, 4)
def one(i, style):
    k = Kit(f'Quest_EyePortrait{i}', 'Wood', prefab=f'Resources/Zm/Quest_EyePortrait{i}.prefab', still=False, collider='none'); k.scales = {}; w, h, c = 1.0, 1.25, (0, 0, 1.725); frame(k.m, w, h, c, style); p = Mesh(); p.text_quad((0, 0, 0), w, h, f'Art_Eye{i}'); k.part('Canvas', p, (0, -.010, c[2])); eyes(k, i, w, h, c); k.save()
for i, st in enumerate(('rich', 'plain', 'dark', 'rich', 'plain'), 1): ALL[f'Quest_EyePortrait{i}'] = (lambda a: lambda: one(*a))((i, st))
@prop
def Quest_EyePortrait6():
    k = Kit('Quest_EyePortrait6', 'Wood', prefab='Resources/Zm/Quest_EyePortrait6.prefab', still=False, collider='none'); k.scales = {}; w, h, z = .80, 1.0, 1.40; hinge = -(w / 2 + .128); d = Mesh(); frame(d, w, h, (-hinge, 0, 0), 'rich'); d.box((-hinge, -.004, 0), (w + .02, .006, h + .02), 'WalnutDark', 0); d.text_quad((-hinge, -.010, 0), w, h, 'Art_Eye6'); [d.cyl((0, -.006, s * .36 - .05), (0, -.006, s * .36 + .05), .009, 'Brass', 8) for s in (-1, 1)]; k.part('Door', d, (hinge, 0, z)); eyes(k, 6, w, h, (-hinge, 0, 0), 'Door'); k.part('Shelf', None, (0, .125, 1.02)); k.save()
if __name__ == '__main__': main()
