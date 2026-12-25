"""What they carried and left: suitcases, clothes, shoes, papers, tins, candles, water; the wishes of deast; gun cage, ammunition locker and gun stand for wharms.   Blender ... -P Tools/maps/whitehouse/carried.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *; from ruin import stick, lump, _box; from wishes import heap as coat; from camp import low, _tube
for n in list(ALL): del ALL[n]
import random
MA, FL, WD, I, PO, SD = 'Mahogany', 'MahoganyFlame', 'WalnutDark', 'Iron', 'PaintOlive', 'SteelDark'
def case(m, w, d, h, mat): m.box((0, 0, h / 2), (w, d, h), mat, .016); [m.box((s * w * .30, 0, h / 2), (.022, d + .006, h + .006), WD, .002) for s in (-1, 1)]; [m.box((x * w / 2.05, y * d / 2.05, z), (.035, .035, .035), 'Brass', .006) for x in (-1, 1) for y in (-1, 1) for z in (.016, h - .016)]
@prop
def SuitcaseShut():
    k = Kit('SuitcaseShut', 'Fabric', sharp=50); m = k.m; case(m, .70, .20, .46, 'LeatherOxblood'); m.tube([(-.07, 0, .465), (-.06, 0, .50), (.06, 0, .50), (.07, 0, .465)], .010, WD, 6); g = Mesh(); case(g, .55, .17, .36, 'LeatherBlack'); m.add(low(g, R(88, 'X')), T((.18, -.42, 0)) @ R(24)); k.col((0, 0, .23), (.70, .22, .46)); k.save()
@prop
def SuitcaseOpen():
    k = Kit('SuitcaseOpen', 'Fabric', sharp=60); m = k.m; r = random.Random(3); L = 'LeatherOxblood'; w, d, h = .70, .46, .13
    for M in (T((0, 0, 0)), T((0, d + .02, .07)) @ R(-14, 'X')):
        g = Mesh(); g.box((0, 0, .008), (w, d, .016), L, .004); g.box((0, 0, .018), (w - .04, d - .04, .004), 'SilkGold', 0)
        for s in (-1, 1): g.box((s * (w / 2 - .008), 0, h / 2), (.016, d, h), L, .003); g.box((0, s * (d / 2 - .008), h / 2), (w - .034, .016, h), L, .003)
        m.add(g, M)
    for i, c in enumerate(('LinenWhite', 'VelvetBlue', 'LinenGrey', 'SilkRed')): coat(m, (r.uniform(-.18, .18), r.uniform(-.10, .10), .04 + .025 * i), .34, .26, .07, r.uniform(0, 360), c, r)
    [m.add(_box((.10, .14, .002), 'PaperOld', 0), T((r.uniform(-.6, .6), r.uniform(-.6, -.27), .002 + .003 * i)) @ R(r.uniform(0, 360))) for i in range(7)]; k.col((0, .2, .07), (.70, .9, .14)); k.save()
def shoe(m, M, mat, L=.28):
    g = Mesh(); s = L / .28; g.tube([(0, 0, .055), (.05, 0, .050), (.11, 0, .040), (.18, 0, .032), (.235, 0, .028), (.268, 0, .024)], [.040, .040, .040, .043, .037, .012], mat, 9); g.v = [(x, y, max(.012, z)) for x, y, z in g.v]; g.tube([(.012, 0, .05), (.016, 0, .10)], [.038, .042], mat, 9, caps=False); g.lathe([(.034, .101), (0, .085)], 'Charcoal', 9, (.016, 0, 0)); g.box((.12, 0, .008), (.27, .072, .014), 'Rubber', .005); m.add(g, M @ S(s))
@prop
def ShoesPile():
    k = Kit('ShoesPile', 'Fabric', collider='none', sharp=60); r = random.Random(5); C = ('LeatherBlack', 'LeatherOxblood', WD, 'LinenWhite', 'VelvetRed')
    for i in range(17): q = abs(r.gauss(0, .26)); a = r.uniform(0, TAU); g = Mesh(); shoe(g, T((0, 0, 0)), C[r.randrange(5)], r.uniform(.17, .29)); k.m.add(low(g, R(r.choice((0, 90, 75, 180, 0)), 'X')), T((q * math.cos(a), q * math.sin(a), max(0, .10 - q * .4) * (i % 3 > 0))) @ R(r.uniform(0, 360)))
    k.save()
@prop
def ClothesPile():
    k = Kit('ClothesPile', 'Fabric', collider='none', sharp=80); r = random.Random(12); [coat(k.m, (r.gauss(0, .22), r.gauss(0, .20), .020 * i), r.uniform(.45, .75), r.uniform(.40, .6), r.uniform(.07, .13), r.uniform(0, 360), c, r) for i, c in enumerate(('LinenGrey', 'LinenWhite', 'VelvetGreen', 'LeatherBlack', 'SilkBlueGold'))]; k.save()
@prop
def CoatHeap():
    """Cloakroom: winter coats, a scarf, a top hat, 1.3 x 0.35 x 1.0."""
    k = Kit('CoatHeap', 'Fabric', collider='none', sharp=80); m = k.m; r = random.Random(14); [coat(m, (x, y, z), w, w * .75, .16, r.uniform(0, 360), c, r) for x, y, z, w, c in ((-.2, .1, 0, .85, 'LinenGrey'), (.25, -.05, .03, .80, 'LeatherBlack'), (-.05, -.18, .08, .70, 'VelvetGreen'), (.05, .12, .14, .62, 'VelvetBlue'))]; m.tube([(-.45, -.2, .10), (-.2, -.28, .20), (.05, -.10, .30), (.3, .05, .26), (.5, -.15, .10), (.62, -.3, .02)], .035, 'VelvetRed', 7); g = Mesh(); g.lathe([(.108, 0), (.158, .010), (.160, .014), (.106, .010), (.102, .060), (.108, .150), (0, .152)], 'LacquerBlack', 26); m.add(low(g, R(68, 'X')), T((.42, .28, .06)) @ R(30)); k.save()
@prop
def PapersScatter():
    k = Kit('PapersScatter', 'Fabric', collider='none'); m = k.m; r = random.Random(16)
    for i in range(46):
        x, y, a = r.gauss(0, .36), r.gauss(0, .32), r.uniform(0, 6.28); c = r.uniform(0, .05) if r.random() < .5 else 0
        def f(u, v, x=x, y=y, a=a, c=c, i=i): p, q = (2 * u - 1) * .105, (2 * v - 1) * .148; return (x + p * math.cos(a) - q * math.sin(a), y + p * math.sin(a) + q * math.cos(a), .002 + .0007 * i + c * (2 * u - 1) ** 2 * (u > .5))
        m.cloth(f, 3 if c else 1, 1, ('PaperOld', 'PaperOld', 'Enamel')[i % 3], (.2, .3), True, .0006)
    [lump(m, (r.gauss(0, .4), r.gauss(0, .35), .03), .055, 'PaperOld', r, 1) for _ in range(7)]; k.save()
@prop
def TinsScatter():
    k = Kit('TinsScatter', 'Metal', collider='none'); m = k.m; r = random.Random(17)
    for i in range(15):
        q = r.uniform(.034, .05); h = r.uniform(.05, .12); g = Mesh(); g.lathe([(0, .002), (q, 0), (q, h), (q * .94, h), (q * .94, .01), (0, .01)], (SD, 'EnamelRed', PO, 'Bronze')[i % 4], 14)
        if i % 3 == 0: g.lathe([(0, 0), (q * .96, .002)], SD, 12, M=T((0, q, h)) @ R(70, 'X') @ T((0, -q, 0)))
        m.add(low(g, R(90, 'X') if i % 5 > 1 else T((0, 0, 0))), T((r.gauss(0, .24), r.gauss(0, .22), 0)) @ R(r.uniform(0, 360)))
    k.save()
@prop
def CandlesFloor():
    """Eleven candles in their own wax, some still burning."""
    k = Kit('CandlesFloor', 'Metal', collider='none'); m = k.m; r = random.Random(18)
    for i in range(11): a, q = r.uniform(0, TAU), r.uniform(0, .26); at = (q * math.cos(a), q * math.sin(a), 0); m.lathe([(r.uniform(.035, .06), 0), (.030, .004), (.018, .006)], 'Wax', 11, at); m.candle(at, r.uniform(.03, .17), r.uniform(.011, .019), i % 3 != 0)
    k.save()
@prop
def WaterCans():
    k = Kit('WaterCans', 'Metal'); m = k.m
    for x, y, a, t, c in ((-.22, 0, 4, 0, PO), (.10, .04, -8, 0, 'VelvetBlue'), (.36, -.22, 40, 88, PO)): g = Mesh(); g.box((0, 0, .21), (.17, .34, .42), c, .025); [g.box((s * .0855, 0, .20), (.004, .24, .26), c, .001) for s in (-1, 1)]; [g.tube([(q, -.07, .42), (q, -.06, .465), (q, .08, .465), (q, .09, .42)], .008, c, 5) for q in (-.04, 0, .04)]; g.lathe([(.028, 0), (.030, .05), (0, .055)], SD, 10, (0, -.13, .41)); m.add(low(g, R(t, 'Y')), T((x, y, 0)) @ R(a))
    k.col((-.06, 0, .23), (.54, .38, .46)); k.save()
# ---------------------------------------------------------------- deast
@prop
def OakBarrel():
    k = Kit('OakBarrel', 'Wood', sharp=50); m = k.m; O = 'OakOld'; m.lathe([(.245, 0), (.262, .04), (.290, .22), (.302, .45), (.290, .68), (.262, .86), (.245, .90), (.232, .90), (.232, .875), (0, .875)], O, 26); m.lathe([(0, .02), (.232, .02), (.232, 0), (.245, 0)], O, 26)
    for z, r0, r1 in ((.05, .267, .272), (.20, .290, .294), (.66, .294, .290), (.81, .272, .267)): m.lathe([(r0 - .003, z), (r0 + .004, z), (r1 + .004, z + .045), (r1 - .003, z + .045)], I, 26)
    m.lathe([(.034, 0), (.030, .018), (0, .02)], WD, 12, M=T((0, -.300, .45)) @ R(90, 'X')); k.col((0, 0, .45), (.53, .53, .90)); k.save()
@prop
def ChainShackle():
    """Hangs from a ring plate on the wall, 0.9 m, an open shackle at its end. Origin: plate, on the wall."""
    k = Kit('ChainShackle', 'Metal', collider='none'); m = k.m; m.box((0, -.008, 0), (.15, .016, .15), I, .003); [screw(m, (x * .055, -.016, z * .055), .010, 'Bronze') for x in (-1, 1) for z in (-1, 1)]; m.tube([(.034 * math.cos(a), -.045, .034 * math.sin(a) - .02) for a in [TAU * i / 14 for i in range(14)]], .009, I, 7, closed=True); chain(m, (0, -.045, -.045), (.02, -.05, -.86), I, .062, .0085, sides=6); m.tube([(.055 * math.cos(a) + .02, -.05, .055 * math.sin(a) - .93) for a in [math.radians(75 - 290 * i / 14) for i in range(15)]], .013, I, 7); [m.box((.02 + s * .017, -.05, -.878), (.02, .03, .03), I, .003) for s in (-1, 1)]; k.save()
@prop
def FilmReels():
    k = Kit('FilmReels', 'Metal', collider='none'); m = k.m; r = random.Random(20); can = lambda x, y, z, q=.18: m.lathe([(0, 0), (q, 0), (q, .032), (q * .97, .036), (0, .036)], SD, 28, (x, y, z)); can(-.08, .06, 0); can(-.07, .05, .037); can(-.09, .07, .074); m.lathe([(.18, 0), (.18, .030), (.175, .030), (.172, .004), (0, .004)], SD, 28, (.18, -.10, 0)); m.lathe([(.14, .005), (.14, .022), (.05, .022)], 'LacquerBlack', 28, (.18, -.10, 0)); P = []
    for i in range(120): t = i / 120; a = t * TAU * 5.5; q = .05 + .17 * abs(math.sin(t * 7)); P.append(Vector((.16 + .10 * math.sin(t * 5) + q * math.cos(a), -.14 + q * math.sin(a) * .8, .020 + .035 * abs(math.sin(a * 1.3)) + .05 * math.sin(t * math.pi) * r.uniform(.6, 1))))
    for a, b in zip(P, P[1:]): h = Vector((0, 0, .008)); q = [a - h, b - h, b + h, a + h]; m.quad(q, [(0, 0)] * 4, 'FilmStrip'); m.quad(q[::-1], [(0, 0)] * 4, 'FilmStrip')
    k.save()
# ---------------------------------------------------------------- wharms: loaded by name
def Z(n, s='Metal', **q): return Kit(n, s, prefab=f'Resources/Zm/{n}.prefab', still=False, collider='none', **q)
@prop
def GunCage():
    """Steel cage in front of a gun on the wall, 1.5 x 0.8 x 0.35. Origin: middle of its back. Door turns about Y, hinge at Unity x -0.72."""
    k = Z('GunCage'); m = k.m; W, H, D = 1.5, .8, .35
    for s in (-1, 1): m.box((0, -D / 2, s * (H / 2 - .018)), (W, D, .036), I, .003); m.box((s * (W / 2 - .018), -D / 2, 0), (.036, D, H - .07), I, .003)
    m.box((0, -.004, 0), (W - .07, .006, H - .07), 'Charcoal', 0)
    for x in (-1, 1):
        for z in (-1, 1): m.box((x * (W / 2 + .02), -.01, z * .3), (.06, .02, .08), I, .003); screw(m, (x * (W / 2 + .028), -.02, z * .3), .010, 'Bronze')
    d = Mesh(); w = 1.43; [d.box((-w / 2, 0, s * .345), (w, .022, .040), I, .003) for s in (-1, 1)]; [d.box((x, 0, 0), (.040, .022, .65), I, .003) for x in (-.02, -w + .02)]; [d.cyl((-.11 * i - .06, 0, -.33), (-.11 * i - .06, 0, .33), .0085, SD, 8) for i in range(1, 12)]; d.box((-w / 2, -.002, 0), (w - .06, .010, .030), I, .002); [d.cyl((.004, 0, s * .25 - .05), (.004, 0, s * .25 + .05), .013, SD, 8) for s in (-1, 1)]
    x = -w + .02; d.box((x, -.022, 0), (.07, .022, .11), I, .004); d.tube([(x + .020 * math.cos(a), -.045, -.055 + .026 * math.sin(a)) for a in [math.pi * i / 8 for i in range(9)]], .0055, 'Chrome', 6); d.box((x, -.045, -.092), (.062, .024, .062), 'Brass', .006); d.lathe([(.007, 0), (0, .001)], 'Charcoal', 8, M=T((x, -.0572, -.092)) @ R(90, 'X')); k.part('Door', d, (.72, -D - .008, 0)); k.save()
@prop
def AmmoLocker():
    """1.1 x 1.7 x 0.45, open in front. Origin: back edge on the floor, middle."""
    k = Z('AmmoLocker', sharp=40); m = k.m; W, H, D = 1.1, 1.7, .45; G = 'SteelGrey'; r = random.Random(21); [m.box((s * (W / 2 - .012), -D / 2, H / 2), (.024, D, H), G, .002) for s in (-1, 1)]; m.box((0, -.010, H / 2), (W - .05, .02, H), G, 0); [m.box((0, -D / 2, z), (W - .05, D - .01, .024), G, .002) for z in (.06, .46, .86, 1.24, H - .013)]; m.box((0, -D - .001, H - .10), (W, .012, .16), G, .003); m.text_quad((0, -D - .0085, H - .10), .92, .12, 'AmmoSign')
    def tin(x, z, w, h): m.box((x, -D / 2 - .02, z + h / 2), (w, .30, h), PO, .006); m.box((x, -D / 2 - .02, z + h - .012), (w + .012, .312, .024), PO, .004); m.tube([(x - .05, -D / 2 - .02, z + h), (x - .05, -D / 2 - .02, z + h + .03), (x + .05, -D / 2 - .02, z + h + .03), (x + .05, -D / 2 - .02, z + h)], .006, SD, 5); m.box((x, -D / 2 - .1725, z + h * .5), (w * .5, .005, h * .25), 'PaintYellow', 0)
    for z in (.072, .472, .872):
        x = -.50
        while x < .38: w, h = r.uniform(.12, .17), r.uniform(.17, .22); (tin(x + w / 2, z, w, h) if r.random() < .88 else None); x += w + .025
    for i in range(9): m.add(_box((.022, .17, .055), 'Gunmetal', .004), T((-.46 + .045 * i, -.24, 1.285)) @ R(r.uniform(-8, 8)) @ R(r.uniform(-6, 6), 'X'))
    for i in range(34): j = i // 17; t = (i % 17) / 16; m.lathe([(0, 0), (.0055, 0), (.0055, .045), (.003, .056), (0, .058)], 'Brass', 6, M=T((.12 + .34 * t, -D + (.07 if j == 0 else -.004), 1.262 - .16 * math.sin(math.pi * t) * j)) @ R(90 if j == 0 else 76, 'X'))
    m.lathe([(0, -.03), (.034, -.03), (.05, -.02), (.05, 0)], SD, 12, (0, -D / 2, H - .024)); m.ball((0, -D / 2, H - .085), .036, 'GlowBulb', 10, 7, (1, 1, 1.2)); [m.add(_tube([(0, -.046, -.02), (0, -.050, -.08), (0, -.028, -.125), (0, 0, -.132)], .003, SD, 4), T((0, -D / 2, H - .02)) @ R(60 * i)) for i in range(6)]; k.save()
@prop
def GunStand():
    """Two posts in the snow, four planks to hang a gun on, a storm lantern. Planks' face at z 0. Origin: ground, middle."""
    k = Z('GunStand', 'Wood', sharp=40); m = k.m; r = random.Random(22); [stick(m, (s * .62, .075, -.25), (s * .62 + r.uniform(-.03, .03), .085, 1.78 + .05 * s), .09, .09, 'BarkWood', r, .10) for s in (-1, 1)]
    for i in range(4): z = 1.05 + .185 * i; stick(m, (-.75 + r.uniform(-.05, .05), .013, z + r.uniform(-.012, .012)), (.75 + r.uniform(-.05, .05), .013, z + r.uniform(-.012, .012)), .022, .165, 'PlankRaw', r, .05); [screw(m, (s * .62 + r.uniform(-.015, .015), -.001, z + q * .04), .007, I) for s in (-1, 1) for q in (-1, 1)]
    m.tube([(.66, .03, 1.66), (.80, -.02, 1.70), (.82, -.04, 1.66)], .007, I, 6); at = Vector((.82, -.05, 1.40)); m.tube([at + Vector((.055 * math.cos(a), 0, .15 + .10 * math.sin(a))) for a in [math.pi * i / 8 for i in range(9)]], .003, SD, 5); m.lathe([(0, 0), (.062, 0), (.066, .03), (.045, .05), (.040, .055)], 'EnamelRed', 16, at); m.lathe([(.036, .055), (.046, .085), (.040, .125), (.028, .14)], 'GlassClear', 14, at); m.lathe([(0, .058), (.012, .07), (.008, .10), (0, .12)], 'GlowBulb', 8, at); m.lathe([(.034, .14), (.050, .145), (.030, .175), (.026, .20), (0, .205)], 'EnamelRed', 14, at); [m.tube([at + Vector((s * .058, 0, .03)), at + Vector((s * .058, 0, .15))], .004, SD, 5) for s in (-1, 1)]
    for s in (-1, 1): m.lathe([(.22, -.03), (.16, .05), (.05, .09), (0, .09)], 'Snow', 12, (s * .62, .08, 0))
    k.save()
if __name__ == '__main__': main()
