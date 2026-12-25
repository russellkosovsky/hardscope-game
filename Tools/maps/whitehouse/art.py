"""Framed pictures: P_Painting<Name>. Origin: middle of the picture, on the wall.   Blender ... -P Tools/maps/whitehouse/art.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
STY = dict(rich=[(0, .006), (.012, .012), (.018, .030), (.034, .030), (.044, .046), (.066, .050), (.090, .070), (.112, .066), (.124, .040), (.128, 0), (0, 0)], plain=[(0, .006), (.010, .014), (.030, .018), (.044, .036), (.070, .042), (.080, .030), (.084, 0), (0, 0)], dark=[(0, .006), (.014, .020), (.050, .034), (.074, .034), (.086, .022), (.088, 0), (0, 0)])
def painting(name, w, h, style):
    k = Kit('Painting' + name, 'Wood', collider='none'); m = k.m; F = 'GoldLeaf' if style != 'dark' else 'WalnutDark'; m.add(moulding(w - .012, h - .012, STY[style], F)); m.text_quad((0, -.010, 0), w, h, 'Art_' + name); e = STY[style][-3][0]
    if style == 'dark': m.add(moulding(w - .012, h - .012, [(0, .007), (.009, .007), (.009, .0215), (.005, .023), (0, .016)], 'GoldLeaf'))
    if style == 'rich':
        for sx in (-1, 1):
            for sz in (-1, 1):
                c = Vector((sx * (w / 2 + .050), -.060, sz * (h / 2 + .050)))
                for i in range(7): feather(m, T(c) @ R(math.degrees(math.atan2(sx, sz)) + (i - 3) * 34, 'Y') @ T((0, -.004 * (i % 2), -.008)), .088 if i % 2 == 0 else .115, .040, F, .2, False, 3)
        for sx, sz in ((0, 1), (0, -1)): c = Vector((0, -.062, sz * (h / 2 + .062))); [feather(m, T(c) @ R(90 * s + s * (i - 1) * 22, 'Y'), .10, .036, F, .15, False, 3) for s in (-1, 1) for i in range(3)]; m.ball(c, .020, F, 8, 5)
    m.box((0, -STY[style][-4][1] - .002, -h / 2 - .045), (.15, .004, .026), 'Brass', .001); k.save()
for n, w, h, st in (('Senator', .82, 1.02, 'rich'), ('Captain', .82, 1.02, 'plain'), ('Widow', .70, .875, 'dark'), ('Merchant', .82, 1.02, 'dark'), ('Bride', .82, 1.02, 'rich'), ('Judge', .96, 1.20, 'rich'), ('General', .96, 1.20, 'rich'), ('Poet', .70, .875, 'plain'), ('Governess', .60, .75, 'plain'), ('Doctor', .70, .875, 'dark'), ('Envoy', .96, 1.20, 'plain'), ('Singer', .82, 1.02, 'rich'), ('River', 1.50, 1.03, 'rich'), ('Harbour', 1.30, .894, 'plain'), ('Falls', 1.30, .894, 'rich'), ('Winter', 1.10, .756, 'dark'), ('Storm', 1.30, .894, 'dark'), ('Burning', 1.80, 1.238, 'rich'), ('Still', .90, .693, 'plain')): ALL['Painting' + n] = (lambda a: lambda: painting(*a))((n, w, h, st))
if __name__ == '__main__': main()
