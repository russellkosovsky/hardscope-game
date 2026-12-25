"""West Wing, East Wing and what lies below: tables, press room, screens, bunker, cloakroom, cinema, signs.   Blender ... -P Tools/maps/whitehouse/wings.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random
BR, MA, FL, WD, PB, PG, SD, ST = 'Brass', 'Mahogany', 'MahoganyFlame', 'WalnutDark', 'PlasticBlack', 'PlasticGrey', 'SteelDark', 'SteelGrey'
def _tube(p, r, m, n=6): g = Mesh(); g.tube(p, r, m, n); return g
def _box(size, m, b=.002): g = Mesh(); g.box((0, 0, 0), size, m, b); return g
def cell(i, cols, rows, pad=.004): c, r = i % cols, i // cols; return ((c + pad) / cols, 1 - (r + 1 - pad) / rows, (c + 1 - pad) / cols, 1 - (r + pad) / rows)
def screen(m, c, w, h, i, M=None): m.text_quad(c, w, h, 'Screens', M, cell(i, 4, 2)) if i is not None else m.text_quad(c, w, h, 'GlassBlack', M)
# ---------------------------------------------------------------- West Wing
def boat(L, W, mid, n=24):
    """Outline of a conference table: bowed sides, straight ends."""
    f = lambda t: W / 2 * (mid + (1 - mid) * math.cos(math.pi * t / 2) ** 1.0); xs = [L / 2 * (-1 + 2 * i / n) for i in range(n + 1)]; return [(x, -f(2 * x / L)) for x in xs] + [(x, f(2 * x / L)) for x in xs[::-1]]
def longtable(name, L, W, mid, top, wood, legs):
    k = Kit(name, 'Wood'); m = k.m; o = boat(L, W, mid); m.plate(o, .715, .76, top, bevel=.010); m.plate([(x * .965, y * .93) for x, y in o], .640, .716, wood)
    for x in legs: m.box((x, 0, .05), (.42, W * .62, .10), wood, .012); m.box((x, 0, .37), (.30, W * .42, .56), wood, .006); [panel(m, (x, s * -W * .21, .37), .22, .44, wood, R(0 if s > 0 else 180), .03, .007, face=top) for s in (1, -1)]
    m.plate([(x * .86, y * .72) for x, y in o], .7598, .7612, 'LeatherOxblood' if top == FL else 'LeatherBlack'); k.col((0, 0, .72), (L, W * .94, .08)); [k.col((x, 0, .36), (.44, W * .62, .72)) for x in legs]; k.save()
@prop
def TableCabinet(): longtable('TableCabinet', 5.2, 1.6, .66, FL, MA, (-1.7, 0, 1.7))
@prop
def TableSituation(): longtable('TableSituation', 5.6, 1.5, .84, 'LacquerBlack', WD, (-1.9, 0, 1.9))
def swivel(m, cloth, high):
    for i in range(5): a = R(72 * i); m.add(_tube([(0, 0, .11), (0, -.16, .09), (0, -.31, .065)], [.022, .018, .013], 'Chrome', 6), a); m.ball(a @ Vector((0, -.31, .032)), .030, PB, 8, 6)
    m.cyl((0, 0, .09), (0, 0, .42), .024, 'Chrome', 10); m.box((0, 0, .425), (.22, .22, .03), PB, .004); m.cushion((0, -.01, .485), (.53, .52, .13), cloth, .35, 7, flat=True); top = 1.18 if high else .98; H = top - .52
    m.cushion((0, .235, .52 + H / 2), (.50, H, .13), cloth, .30, 8, M=R(-82, 'X') @ R(180)); 
    for s in (-1, 1): m.tube([(s * .24, .13, .46), (s * .30, .10, .50), (s * .305, .02, .68), (s * .30, -.13, .69)], [.014, .014, .015, .020], PB, 7); m.cushion((s * .300, -.04, .70), (.065, .26, .035), cloth, .3, 4)
@prop
def ChairOffice(): k = Kit('ChairOffice', 'Fabric'); swivel(k.m, 'LinenGrey', False); k.col((0, 0, .28), (.56, .56, .56)); k.col((0, .22, .75), (.5, .14, .5)); k.save()
@prop
def ChairExecutive(): k = Kit('ChairExecutive', 'Fabric'); swivel(k.m, 'LeatherBlack', True); k.col((0, 0, .28), (.56, .56, .56)); k.col((0, .22, .85), (.5, .14, .7)); k.save()
def flat(m, i, tilt=-4, at=T((0, 0, 0))):
    g = Mesh(); g.box((0, 0, 0), (.56, .030, .345), PB, .006); g.box((0, .022, -.02), (.30, .022, .20), PB, .006); screen(g, (0, -.0158, .008), .528, .300, i); m.add(g, at @ T((0, 0, .335)) @ R(tilt, 'X')); m.add(_box((.045, .03, .20), PB, .003), at @ T((0, .035, .13))); m.add(_box((.24, .18, .014), PB, .004), at @ T((0, .03, .007)))
@prop
def MonitorOff(): k = Kit('MonitorOff', 'Glass'); flat(k.m, None); k.col((0, 0, .26), (.56, .10, .50)); k.save()
@prop
def MonitorOn(): k = Kit('MonitorOn', 'Glass'); flat(k.m, 1); k.col((0, 0, .26), (.56, .10, .50)); k.save()
@prop
def MonitorNoise(): k = Kit('MonitorNoise', 'Glass'); flat(k.m, 0); k.col((0, 0, .26), (.56, .10, .50)); k.save()
@prop
def DeskSet():
    """What lies on an office desk: keyboard, mouse, papers, mug, pens. 0.8 x 0.4, origin on the table."""
    k = Kit('DeskSet', 'Wood', collider='none'); m = k.m; r = random.Random(3); m.box((0, -.10, .009), (.44, .14, .016), PB, .004)
    for row in range(4): [m.box((-.195 + i * .0285, -.05 - row * .030, .0195), (.024, .025, .006), PG, .0015) for i in range(14)]
    m.cushion((.31, -.10, .016), (.060, .105, .032), PB, .3, 5, flat=True); m.lathe([(.036, 0), (.040, .004), (.041, .095), (.038, .095), (.036, .012), (0, .010)], 'Porcelain', 16, (-.34, .06, 0)); m.lathe([(.037, .072), (0, .072)], WD, 16, (-.34, .06, 0)); m.tube(arc3((-.381, .06, .05), .024), .005, 'Porcelain', 6)
    for i in range(6): m.add(_box((.21, .297, .0012), 'PaperOld' if i % 3 else 'Enamel', 0), T((-.05 + r.uniform(-.06, .06), .16 + r.uniform(-.02, .03), .0015 + .0016 * i)) @ R(r.uniform(-25, 25)))
    for i in range(3): m.add(_tube([(-.07, 0, 0), (.07, 0, 0)], .0040, ('EnamelRed', PB, BR)[i], 6), T((.20 + .05 * i, .06 + .03 * i, .012)) @ R(r.uniform(0, 180)))
    k.save()
def arc3(c, r): return [(c[0] - r * math.cos(a), c[1], c[2] + r * 1.25 * math.sin(a)) for a in [-1.35 + 2.7 * i / 8 for i in range(9)]]
@prop
def Lectern():
    """The speaker's desk of the press room: blue front with our seal, two microphones, papers. Front to the hall (+Z)."""
    k = Kit('Lectern', 'Wood'); m = k.m; m.box((0, 0, .03), (.70, .52, .06), WD, .008); o = [(-.27, -.20), (.27, -.20), (.31, .18), (-.31, .18)]; m.plate(o, .06, 1.05, MA); panel(m, (0, -.2005, .58), .46, .84, MA, edge=.03, rise=.006, frame=BR, face='VelvetBlue'); seal(m, (0, -.208, .70), .175); g = Mesh(); g.box((0, 0, 0), (.72, .52, .035), FL, .008); g.box((0, .235, .024), (.66, .02, .024), MA, .004); [g.add(_box((.21, .297, .0015), 'Enamel', 0), T((x, .02, .0195 + .001 * i)) @ R(a)) for i, (x, a) in enumerate(((-.12, 3), (.12, -4), (.10, 6)))]; m.add(g, T((0, -.01, 1.115)) @ R(-14, 'X') @ R(180))
    for s in (-1, 1): p = bez([(s * .15, -.20, 1.13), (s * .15, -.24, 1.32), (s * .06, -.06, 1.40), (s * .035, .06, 1.36)], 12); m.tube(p, .0045, PB, 6); d = (p[-1] - p[-2]).normalized(); m.tube([p[-1], p[-1] + d * .02, p[-1] + d * .07], [.006, .012, .011], PB, 8); m.lathe([(0, 0), (.022, 0), (.018, .012), (0, .014)], PB, 10, (s * .15, -.20, 1.128))
    k.col((0, 0, .58), (.68, .50, 1.16)); k.save()
def tripod(m, h, r=.52, mat=PB):
    for i in range(3): a = R(120 * i + 30); m.add(_tube([(0, -.05, h - .05), (0, -r * .55, h * .48), (0, -r, .02)], [.020, .017, .013], mat, 7), a); m.add(_tube([(0, -.02, h * .42), (0, -r * .58, h * .44)], .008, SD, 5), a); m.ball(a @ Vector((0, -r, .02)), .022, 'Rubber', 8, 5)
    m.cyl((0, 0, h * .36), (0, 0, h), .020, SD, 10); m.lathe([(.05, 0), (.07, .02), (.07, .05), (.03, .06)], mat, 14, (0, 0, h - .06))
@prop
def TvCamera():
    """Television camera on its tripod, 1.7 m; lens to +Z."""
    k = Kit('TvCamera', 'Metal'); m = k.m; h = 1.22; tripod(m, h); b = Mesh(); b.box((0, .05, .16), (.16, .40, .22), PB, .012); b.box((0, .05, .275), (.10, .32, .016), SD, .004); b.box((.084, .06, .16), (.010, .26, .14), PG, .003); b.box((0, .29, .15), (.13, .10, .17), PG, .010); b.lathe([(.052, 0), (.056, .02), (.056, .10), (.064, .11), (.064, .20), (.070, .21), (.070, .25), (.062, .25), (.058, .236), (0, .232)], PB, 20, M=T((0, -.15, .17)) @ R(90, 'X')); b.lathe([(.056, .2365), (0, .2365)][::1], 'GlassBlack', 20, M=T((0, -.151, .17)) @ R(90, 'X')); b.box((0, -.395, .17), (.19, .05, .16), PB, .006)
    b.tube([(0, -.10, .285), (0, -.09, .34), (0, .15, .34), (0, .17, .285)], .012, PB, 8); b.tube([(.05, -.03, .31), (.12, -.04, .33), (.16, -.04, .33)], .009, PB, 6); b.box((.20, .02, .335), (.09, .17, .08), PB, .008); screen(b, (.20, .1055, .335), .075, .055, 4, R(180)); b.tube([(0, .20, .06), (-.06, .40, .0), (-.09, .62, -.06)], .009, SD, 6); b.tube([(-.085, .58, -.05), (-.095, .70, -.08)], .015, 'Rubber', 7); b.box((-.05, -.135, .285), (.030, .010, .018), 'GlowRed', .002); b.lathe([(.05, -.02), (.06, 0), (.06, .04), (.04, .05)], SD, 12); m.add(b, T((0, 0, h)) @ R(4, 'X')); r = random.Random(1); m.tube([(0, .30, h + .1), (.05, .42, .7), (.1, .45, .06), (.35, .55, .012), (.1, .85, .012), (-.35, .75, .012), (-.2, .45, .012), (.2, .65, .018), (.6, .9, .012)], .008, 'Rubber', 6); k.col((0, 0, .85), (.6, .6, 1.7)); k.save()
@prop
def StudioLight():
    k = Kit('StudioLight', 'Metal'); m = k.m; h = 1.95; tripod(m, h * .55, .46, SD); m.cyl((0, 0, h * .5), (0, 0, h), .012, SD, 8); g = Mesh(); g.box((0, 0, 0), (.24, .16, .24), PB, .012); g.lathe([(.09, 0), (.105, .02), (.10, .03), (.09, .022), (0, .018)], SD, 18, M=T((0, -.08, 0)) @ R(90, 'X')); g.lathe([(.088, .0225), (0, .0245)], 'BulbOff', 18, M=T((0, -.08, 0)) @ R(90, 'X'))
    for a in range(4): g.add(_box((.22, .004, .17), PB, 0), R(90 * a, 'Y') @ T((0, -.15, .16)) @ R(52, 'X'))
    m.add(g, T((0, 0, h + .10)) @ R(16, 'X')); m.tube([(-.14, 0, h + .10), (-.14, 0, h - .04), (.14, 0, h - .04), (.14, 0, h + .10)], .008, SD, 6); k.col((0, 0, 1.0), (.4, .4, 2.0)); k.save()
@prop
def ChairPress():
    """Folding seat of the press room, bolted in rows: 0.55 wide, blue."""
    k = Kit('ChairPress', 'Fabric'); m = k.m; [m.box((s * .255, 0, .30), (.030, .40, .60), PB, .008) or m.box((s * .255, -.02, .615), (.045, .36, .030), WD, .006) for s in (-1, 1)]; m.cushion((0, -.03, .42), (.46, .43, .09), 'VelvetBlue', .3, 6, flat=True); m.cushion((0, .20, .70), (.46, .50, .08), 'VelvetBlue', .3, 6, M=R(-80, 'X') @ R(180)); m.box((0, .246, .70), (.47, .012, .50), PB, .004, R(0)); k.col((0, 0, .24), (.54, .45, .48)); k.col((0, .22, .68), (.5, .08, .54)); k.save()
@prop
def Blinds():
    """Venetian blind for a window 1.4 m wide, 2.2 high, some slats bent. Origin: top middle, hangs down."""
    k = Kit('Blinds', 'Metal', collider='none'); m = k.m; r = random.Random(7); m.box((0, 0, -.02), (1.38, .05, .04), 'Enamel', .003)
    for i in range(44):
        z = -.06 - i * .049; bend = r.random() < .10; g = Mesh(); n = 5 if bend else 1; d = r.uniform(.02, .06); x0 = r.uniform(-.4, .4)
        for j in range(n): a, b = -.68 + 1.36 * j / n, -.68 + 1.36 * (j + 1) / n; f = lambda x: -d * math.exp(-((x - x0) / .16) ** 2) if bend else 0; P = [(a, -.018, f(a) - .010), (b, -.018, f(b) - .010), (b, .018, f(b) + .010), (a, .018, f(a) + .010)]; g.quad(P, [(0, 0)] * 4, 'Enamel'); g.quad([(x, y, q - .0012) for x, y, q in P[::-1]], [(0, 0)] * 4, 'Enamel')
        m.add(g, T((0, 0, z)))
    [m.cyl((x, -.02, -2.2), (x, -.02, -.04), .0015, 'LinenWhite', 4) for x in (-.5, .5)]; m.box((0, 0, -2.215), (1.38, .03, .02), 'Enamel', .003); k.save()
@prop
def ScreensWall():
    """Situation room: 3 x 2 large screens in a black wall, 4.6 x 2.2 m. Some show noise, plans, a face that is not there. Origin: floor, back on the wall."""
    k = Kit('ScreensWall', 'Glass'); m = k.m; m.box((0, -.06, 1.45), (4.6, .12, 1.95), PB, .010); m.box((0, -.16, .25), (4.6, .32, .50), WD, .008); m.box((0, -.17, .51), (4.62, .36, .025), 'LacquerBlack', .004)
    for i in range(6): x = -1.5 + 1.5 * (i % 3); z = 1.94 - .96 * (i // 3); m.box((x, -.125, z), (1.44, .030, .88), PB, .008); screen(m, (x, -.1412, z), 1.38, .80, (2, 3, 0, 5, 1, 6)[i])
    for i in range(16): m.box((-2.1 + .28 * i, -.3215, .30), (.20, .004, .28), PB, .001); m.box((-2.16 + .28 * i, -.3245, .40), (.010, .003, .010), 'GlowGreen' if i % 3 else 'GlowRed', 0)
    k.col((0, -.08, 1.2), (4.6, .16, 2.4)); k.col((0, -.17, .26), (4.6, .36, .52)); k.save()
@prop
def MapBoard():
    """The lit wall map: plan of house and grounds, 3.0 x 1.8 m, in a steel frame. Origin: middle, on the wall."""
    k = Kit('MapBoard', 'Glass', collider='none'); m = k.m; m.box((0, -.015, 0), (3.1, .03, 1.9), PB, .004); m.text_quad((0, -.0315, 0), 3.0, 1.8, 'WallMap'); m.add(moulding(3.0, 1.8, [(0, 0), (.05, 0), (.05, .03), (.03, .036), (0, .012)], SD), T((0, -.030, 0))); k.save()
# ---------------------------------------------------------------- bunker
@prop
def BunkSteel():
    """Two beds, one over the other, grey blankets, 2.0 long along X."""
    k = Kit('BunkSteel', 'Metal'); m = k.m; r = random.Random(2)
    for x in (-.98, .98):
        for y in (-.40, .40): m.tube([(x, y, 0), (x, y, 1.78)], .021, ST, 8); m.ball((x, y, 1.785), .023, ST, 8, 5)
        for z in (.38, .62, 1.30, 1.54, 1.70): m.tube([(x, -.40, z), (x, .40, z)], .014, ST, 6)
    for z in (.36, 1.26):
        for y in (-.40, .40): m.box((0, y, z), (1.96, .030, .045), ST, .004)
        for i in range(12): m.box((-.90 + .164 * i, 0, z - .005), (.03, .78, .006), SD, 0)
        m.cushion((0, 0, z + .085), (1.90, .78, .13), 'LinenWhite', .15, 8, flat=True); m.cushion((-.78, 0, z + .185), (.30, .58, .12), 'LinenWhite', .5, 7); hang = .24 if z < 1 else .16
        def f(u, v, z=z, hang=hang): x, y = -.45 + 1.38 * u, (-.5 + v) * (.80 + 2 * hang); over = max(0, abs(y) - .40); return (x + .02 * math.sin(v * 9), (y - math.copysign(over * .92, y)) + math.copysign(.012, y) * (over > 0), z + .176 + .005 * math.sin(u * 14 + v * 5) + .004 * math.sin(v * 21) - over * (.92 + .1 * math.sin(u * 11)))
        m.cloth(f, 22, 26, 'LinenGrey', (1.4, 1.2), True, .006)
    for i in range(4): m.tube([(.55, -.425, .42 + .26 * i), (.90, -.425, .42 + .26 * i)], .011, ST, 6)
    [m.tube([(x, -.425, .10), (x, -.425, 1.48)], .013, ST, 7) for x in (.55, .90)]; k.col((0, 0, .27), (2.0, .85, .54)); k.col((0, 0, 1.33), (2.0, .85, .36)); [k.col((x, 0, .9), (.06, .85, 1.8)) for x in (-.98, .98)]; k.save()
@prop
def GeneratorBunker():
    """The big diesel: 3.4 long, 1.9 high, on rails, with exhaust, radiator, a panel of dials and lamps to +Z."""
    k = Kit('GeneratorBunker', 'Metal'); m = k.m; P = 'EnamelGreen'; [m.box((0, y, .07), (3.4, .12, .14), 'Iron', .008) for y in (-.45, .45)]; [m.box((x, 0, .15), (.14, 1.0, .06), 'Iron', .006) for x in (-1.3, 0, 1.3)]
    m.box((-.25, 0, .62), (1.70, .62, .80), P, .030); m.box((-.25, 0, 1.10), (1.60, .44, .20), P, .025)
    for i in range(6): x = -.96 + .285 * i; m.lathe([(.105, 0), (.115, .02), (.115, .10), (.095, .13), (.03, .145), (0, .145)], ST, 16, (x, 0, 1.18)); m.tube([(x, -.05, 1.29), (x, -.30, 1.24), (x, -.36, .95)], .014, 'Bronze', 7); m.box((x, .325, .85), (.13, .05, .13), SD, .012); [screw(m, (x + q * .05, -.312, .32), .011, SD) for q in (-1, 1)]; m.box((x, -.318, .60), (.20, .030, .26), P, .012)
    m.tube([(-1.02, .36, .85), (.55, .36, .85), (.80, .30, 1.05), (.85, .10, 1.50), (.85, .05, 1.90)], [.062, .062, .062, .066, .066], 'Iron', 12); m.lathe([(.068, 0), (.12, .02), (.12, .55), (.068, .60)], 'Iron', 18, M=T((-.72, .36, 1.42)) @ R(90, 'Y')) ; m.tube([(-.15, .36, 1.42), (.4, .36, 1.42), (.85, .1, 1.62)], .05, 'Iron', 10)
    m.lathe([(0, 0), (.44, 0), (.46, .03), (.46, .72), (.40, .80), (.12, .84), (.12, .90), (0, .90)], P, 30, M=T((.66, 0, .66)) @ R(90, 'Y')); [m.add(_box((.60, .030, .050), P, .004), T((1.02, 0, .66)) @ R(22.5 * i, 'X') @ T((0, -.465, 0))) for i in range(16)]; [m.box((1.05, y, .22), (.60, .12, .20), P, .012) for y in (-.32, .32)]
    m.box((-1.33, 0, .78), (.16, 1.02, 1.12), 'Iron', .012); [m.box((-1.418, 0, .30 + .048 * i), (.012, .90, .014), SD, 0) for i in range(20)]; m.lathe([(0, 0), (.36, 0), (.36, .05), (0, .06)], SD, 20, M=T((-1.24, 0, .78)) @ R(90, 'Y'))
    m.box((1.02, -.50, 1.42), (.86, .16, .56), ST, .012); m.box((1.02, -.40, 1.12), (.10, .10, .10), 'Iron', .004); f = -.5815; m.box((1.02, f + .002, 1.42), (.80, .008, .50), 'Bakelite', .002)
    for i in range(3): x = .76 + .26 * i; m.lathe([(.070, 0), (.080, 0), (.080, .014), (.068, .018)], BR, 22, M=T((x, f - .001, 1.55)) @ R(90, 'X')); disc(m, (x, f - .006, 1.55), .068, 'Gauge')
    for i in range(6): m.lathe([(0, .016), (.012, .013), (.016, .004), (.016, 0)][::-1], ('GlowRed', 'BulbRedOff', 'GlowGreen')[i % 3], 10, M=T((.70 + .128 * i, f - .002, 1.38)) @ R(90, 'X'))
    for i in range(5): m.box((.72 + .15 * i, f - .010, 1.265), (.032, .024, .055), 'EnamelRed' if i == 4 else PG, .004)
    m.tube([(1.45, -.50, 1.3), (1.62, -.45, 1.1), (1.66, -.2, .3), (1.70, 0, .05)], .028, 'Rubber', 8); m.lathe([(0, 0), (.17, 0), (.17, .55), (0, .57)], 'EnamelRed', 18, (-1.05, -.62, .02)) if False else None; k.col((-.1, 0, .72), (3.0, 1.0, 1.44)); k.col((1.02, -.5, 1.42), (.86, .18, .56)); k.save()
@prop
def ServerRack():
    k = Kit('ServerRack', 'Metal'); m = k.m; r = random.Random(4); m.box((0, 0, 1.0), (.60, .90, 2.0), PB, .010); m.box((0, -.452, 1.02), (.50, .006, 1.84), 'Charcoal', 0)
    for i in range(20):
        z = .14 + i * .0905; t = r.random(); m.box((0, -.459, z), (.482, .014, .082), PG if t < .3 else PB, .003)
        for j in range(r.randint(3, 9)): m.box((-.21 + .024 * j, -.4675, z + .018), (.008, .003, .008), 'GlowGreen' if r.random() < .7 else 'GlowRed' if r.random() < .3 else 'BulbOff', 0)
        for j in range(8): m.box((.03 + .024 * j, -.4675, z - .008), (.016, .003, .040), 'Charcoal', 0)
    for i in range(7): x = r.uniform(-.2, .2); z = r.uniform(.5, 1.7); m.tube([(x, -.468, z), (x + .02, -.52, z - .08), (x + r.uniform(-.1, .1), -.50, z - .35), (x + r.uniform(-.15, .15), -.468, z - .45)], .005, ('EnamelRed', 'VelvetBlue', 'PaintYellow')[i % 3], 5)
    k.col((0, 0, 1.0), (.60, .92, 2.0)); k.save()
def suit(m, at, r):
    """A protective suit hanging from a hook: hood with a window, arms down, boots empty."""
    g = Mesh(); Y = 'HazmatYellow'; g.lathe([(.13, .28), (.20, .30), (.22, .55), (.21, .85), (.235, 1.10), (.20, 1.24), (.10, 1.32), (.115, 1.36), (.145, 1.46), (.14, 1.56), (.09, 1.64), (0, 1.66)], Y, 18, squash=.55)
    for s in (-1, 1): g.tube([(s * .19, 0, 1.18), (s * .27, .01, 1.02), (s * .285, -.02, .78), (s * .27, -.04, .58)], [.070, .070, .060, .052], Y, 10); g.tube([(s * .27, -.04, .59), (s * .268, -.045, .50), (s * .26, -.05, .42)], [.045, .050, .022], 'Rubber', 8); g.tube([(s * .10, 0, .42), (s * .105, .01, .25), (s * .11, 0, .06)], [.095, .085, .080], Y, 10); g.tube([(s * .11, .01, .14), (s * .11, 0, .05), (s * .115, -.10, .035)], [.072, .070, .050], 'Rubber', 9)
    g.cushion((0, -.075, 1.50), (.20, .15, .03), 'GlassBlack', .4, 6, R(90, 'X')); g.box((0, -.128, .95), (.012, .006, .58), PB, .001); g.tube([(0, .02, 1.65), (0, .02, 1.72), (0, .06, 1.75)], .006, SD, 5); m.add(g, T(at) @ R(r))
@prop
def HazmatRail():
    """Four yellow suits on hooks under a shelf with masks, 2.0 wide. Origin: floor, back on the wall."""
    k = Kit('HazmatRail', 'Fabric'); m = k.m; m.box((0, -.02, 1.80), (2.0, .04, .12), WD, .005); m.box((0, -.17, 1.93), (2.0, .32, .025), ST, .003); [m.box((x, -.15, 1.86), (.02, .28, .11), ST, .002) for x in (-.95, 0, .95)]
    for i in range(4): x = -.75 + .5 * i; m.tube([(x, -.03, 1.80), (x, -.10, 1.80), (x, -.14, 1.82)], .007, SD, 6); suit(m, (x, -.20, .02), (-8, 12, 3, -14)[i]) if i != 2 else None
    for i in range(3): c = Vector((-.65 + .55 * i, -.17, 2.02)); m.ball(c, .085, 'Rubber', 12, 8, (.9, 1, 1)); [m.lathe([(.030, 0), (.034, .01), (.026, .012), (0, .010)], 'GlassBlack', 12, M=T(c + Vector((s * .038, -.075, .015))) @ R(90, 'X') @ R(s * 14, 'Y')) for s in (-1, 1)]; m.lathe([(0, 0), (.034, 0), (.036, .05), (0, .055)], ST, 12, M=T(c + Vector((0, -.075, -.045))) @ R(100, 'X'))
    k.col((0, -.2, .9), (2.0, .4, 1.8)); k.save()
@prop
def DeconShower():
    """Decontamination arch to walk through, 1.7 wide inside, 2.4 high, nozzles and yellow stripes."""
    k = Kit('DeconShower', 'Metal'); m = k.m
    for s in (-1, 1):
        for y in (-.5, .5): m.tube([(s * .92, y, 0), (s * .92, y, 2.42)], .030, 'Chrome', 9)
        for z in (.4, .95, 1.5, 2.05): m.tube([(s * .92, -.5, z), (s * .92, .5, z)], .014, 'Chrome', 6); [m.lathe([(.010, 0), (.026, .03), (.026, .04), (0, .038)], BR, 9, M=T((s * .90, y, z)) @ R(-90 * s, 'Y')) for y in (-.25, .25)]
        m.box((s * .92, 0, .06), (.12, 1.2, .12), 'PaintYellow', .006); [m.box((s * .92, -.52 + .26 * i, .1215), (.124, .12, .003), PB, 0) for i in range(5)]
    for y in (-.5, .5): m.tube([(-.92, y, 2.40), (.92, y, 2.40)], .030, 'Chrome', 9)
    for x in (-.55, 0, .55): m.tube([(x, -.5, 2.40), (x, .5, 2.40)], .014, 'Chrome', 6); m.lathe([(.02, .06), (.07, .02), (.075, 0), (0, 0)][::-1], BR, 14, (x, 0, 2.32))
    m.box((0, 0, .012), (1.70, 1.1, .024), SD, .002); [m.box((-.80 + .1 * i, 0, .0255), (.05, 1.0, .003), 'Charcoal', 0) for i in range(17)]; [k.col((s * .92, 0, 1.2), (.12, 1.15, 2.4)) for s in (-1, 1)]; k.save()
def blast(name, s):
    """One leaf of the blast door, 1.295 x 2.5 x 0.30: ribs, stripes, bolts that slide. Origin: floor, middle."""
    k = Kit(name, 'Metal', still=False); m = k.m; w, h = 1.295, 2.5; m.box((0, 0, h / 2), (w, .22, h), ST, .012)
    for f in (-1, 1):
        for z in (.12, .86, 1.64, 2.38): m.box((0, f * .125, z), (w - .02, .05, .16), ST, .010); [screw(m, (x, f * .150, z), .020, 'Iron', R(0 if f < 0 else 180)) for x in (-.52, -.18, .18, .52)]
        for x in (-w / 2 + .07, w / 2 - .07): m.box((x, f * .118, h / 2), (.12, .036, h - .1), ST, .008)
        for i in range(8): g = Mesh(); g.plate([(-.075, -.10), (.015, -.10), (.075, .10), (-.015, .10)], 0, .003, 'PaintYellow' if i % 2 else PB); m.add(g, T((-.56 + .16 * i, f * .1445 if False else f * .112, 1.25)) @ (R(90, 'X') if f < 0 else R(180) @ R(90, 'X')))
        m.tube([(-s * .10, f * .15, .55), (-s * .10, f * .17, .55), (-s * .10, f * .17, 1.95), (-s * .10, f * .15, 1.95)], .022, 'Chrome', 8)
    e = s * (w / 2); [m.lathe([(0, 0), (.045, 0), (.045, .05), (0, .055)], 'Chrome', 14, M=T((e - s * .03, 0, z)) @ R(90 * s, 'Y')) for z in (.5, 1.25, 2.0)]; k.col((0, 0, h / 2), (w, .30, h)); k.save()
@prop
def BlastLeafL(): blast('BlastLeafL', 1)
@prop
def BlastLeafR(): blast('BlastLeafR', -1)
@prop
def AlarmLampRed():
    k = Kit('AlarmLampRed', 'Glass', collider='none'); m = k.m; m.box((0, -.02, 0), (.18, .04, .18), ST, .008); m.lathe([(.062, 0), (.066, .01), (.060, .07), (.04, .105), (0, .115)], 'GlowRed', 16, M=T((0, -.04, 0)) @ R(90, 'X')); [m.add(_tube([(.070, -.04, 0), (.072, -.11, 0), (.045, -.155, 0), (0, -.168, 0)], .004, SD, 5), R(90 * i, 'Y')) for i in range(4)]; m.tube([(.071 * math.cos(a), -.10, .071 * math.sin(a)) for a in [TAU * i / 16 for i in range(16)]], .004, SD, 5, closed=True); k.save()
@prop
def PipeManifold():
    """Pipes with wheels and dials, 2.4 wide, 2.2 high. Origin: floor, back on the wall."""
    k = Kit('PipeManifold', 'Metal'); m = k.m
    for i, (x, r, c) in enumerate(((-1.0, .055, 'EnamelRed'), (-.55, .055, 'EnamelGreen'), (-.1, .09, 'Iron'), (.4, .055, ST), (.85, .075, 'EnamelGreen'))):
        m.tube([(x, -.18, 0), (x, -.18, 2.2)], r, c, 12); [m.lathe([(r, 0), (r * 1.55, 0), (r * 1.55, .035), (r, .035)], c, 14, (x, -.18, z)) for z in (.25, 1.05, 1.95)]
        if i != 2: g = Mesh(); q = .11; g.tube([(q * math.cos(a), 0, q * math.sin(a)) for a in [TAU * j / 18 for j in range(18)]], .010, 'EnamelRed', 7, closed=True); [g.tube([(0, .02, 0), (q * math.cos(a), 0, q * math.sin(a))], .007, 'EnamelRed', 5) for a in (.5, 2.6, 4.7)]; m.add(g, T((x, -.36, 1.40 - .12 * (i % 2)))); m.cyl((x, -.18, 1.40 - .12 * (i % 2)), (x, -.36, 1.40 - .12 * (i % 2)), .014, SD, 8)
    for z in (.62, 1.72): m.tube([(-1.0, -.18, z), (.85, -.18, z)], .042, 'Iron', 10)
    for x, z in ((-.32, 1.72), (.15, 1.72), (.62, .62)): m.cyl((x, -.18, z), (x, -.27, z), .012, BR, 7); m.lathe([(0, 0), (.062, 0), (.066, .02), (.060, .026)], BR, 20, M=T((x, -.27, z)) @ R(90, 'X')); disc(m, (x, -.2945, z), .058, 'Gauge')
    [m.box((x, -.09, z), (.05, .18, .05), 'Iron', .004) for x in (-1.0, -.1, .85) for z in (.45, 1.55)]; k.col((-.05, -.18, 1.1), (2.2, .30, 2.2)); k.save()
# ---------------------------------------------------------------- East Wing
def coat(m, x, y, z, col, r, L=1.05):
    a0 = r.uniform(-9, 9); w = r.uniform(.40, .47); ph = r.uniform(0, 6)
    def f(u, v): t = 1 - v; a = u * TAU; sh = min(1, t / .16) ** .5; rx = (w / 2) * (.10 + .90 * sh) * (1 - .06 * math.sin(t * 6)); ry = .05 + .045 * sh + .02 * t + .018 * math.sin(a * 5 + ph) * t; return (rx * math.cos(a), ry * math.sin(a), -t * L - .02 * math.sin(a * 3 + ph) * t)
    g = Mesh(); g.cloth(f, 22, 9, col, (1, L)); [g.tube([(s * w * .40, 0, -.12), (s * (w * .56), r.uniform(-.02, .02), -.36), (s * w * .55, -.03, -.66)], [.055, .058, .048], col, 9) for s in (-1, 1)]; g.tube([(-w * .22, .02, -.02), (0, -.05, -.10), (w * .22, .02, -.02)], .016, 'LinenGrey' if r.random() < .5 else 'VelvetRed', 6); g.tube([(0, 0, -.03), (0, 0, .04), (0, .02, .06)], .004, 'Chrome', 5); m.add(g, T((x, y, z)) @ R(90 + a0))
def rail(name, n, seed, wall):
    k = Kit(name, 'Fabric', sharp=75); m = k.m; r = random.Random(seed); L = 1.8; [m.tube([(s * L / 2, 0, 0), (s * L / 2, 0, 1.68)], .016, 'Chrome', 8) or m.tube([(s * L / 2, -.28, .03), (s * L / 2, .28, .03)], .016, 'Chrome', 8) for s in (-1, 1)]; m.tube([(-L / 2, 0, 1.68), (L / 2, 0, 1.68)], .016, 'Chrome', 8); C = ('LinenGrey', 'LeatherBlack', 'VelvetBlue', 'WalnutDark', 'VelvetGreen', 'LeatherOxblood', 'LinenGrey')
    for i in range(n): coat(m, -L / 2 + .12 + (L - .24) * (i + r.uniform(.2, .8)) / n, 0, 1.62, C[r.randrange(7)], r, r.uniform(.85, 1.2))
    k.col((0, 0, .85), (1.85, .45, 1.7)); k.save()
@prop
def CoatRailFull(): rail('CoatRailFull', 13, 1, False)
@prop
def CoatRailHalf(): rail('CoatRailHalf', 6, 5, False)
@prop
def CloakCounter():
    k = Kit('CloakCounter', 'Wood'); m = k.m; m.box((0, 0, .50), (2.4, .55, 1.0), MA, .005); m.box((0, -.03, 1.02), (2.5, .68, .045), FL, .010); [panel(m, (-.8 + .8 * i, -.275, .52), .64, .72, MA, face=FL) for i in range(3)]; around(m, 2.4, .55, 0, BASE, MA, .275); m.lathe([(0, 0), (.045, 0), (.045, .008), (.010, .012), (.010, .02)], BR, 14, (.8, -.1, 1.043)); m.lathe([(.042, .014), (.040, .036), (.022, .054), (.006, .060), (.006, .068), (0, .070)], BR, 16, (.8, -.1, 1.043)); [m.box((-.7 + .11 * i, -.12, 1.046), (.06, .10, .003), 'PaperOld', 0) for i in range(5)]; k.col((0, 0, .52), (2.45, .62, 1.04)); k.save()
@prop
def CinemaScreen():
    """Small screen 3.6 x 2.1 between red curtains; it glows a little. Origin: floor, on the wall."""
    k = Kit('CinemaScreen', 'Fabric', sharp=80); m = k.m; m.box((0, -.05, 1.75), (3.7, .06, 2.2), PB, .005); m.text_quad((0, -.082, 1.75), 3.5, 2.0, 'FilmScreen'); m.box((0, -.25, .30), (5.0, .50, .60), WD, .008); m.box((0, -.25, .615), (5.04, .54, .03), MA, .006)
    for s in (-1, 1): m.cloth(lambda u, v, s=s: (s * (1.72 + .78 * u) if s > 0 else -(1.72 + .78 * (1 - u)), -.20 - .045 * math.sin(u * TAU * 5.5 + math.sin(v * 4) * .3), .64 + 2.40 * v), 40, 8, 'VelvetRed', (1.6, 2.4), True, .006)
    m.cloth(lambda u, v: (-2.5 + 5.0 * u, -.27 - .03 * math.sin(u * TAU * 17), 2.72 + .42 * v - .10 * abs(math.sin(u * math.pi * 7)) * (1 - v)), 130, 4, 'VelvetRed', (5, .4), True, .006); m.tube([(-2.5 + 5.0 * i / 84, -.30, 2.71 - .10 * abs(math.sin(i / 84 * math.pi * 7))) for i in range(85)], .012, 'VelvetGold', 5); k.col((0, -.25, .32), (5.0, .5, .64)); k.col((0, -.08, 1.8), (5.0, .16, 2.4)); k.save()
# ---------------------------------------------------------------- signs: rows of the picture T_Signs (4 x 8)
SIGNS = 'CabinetRoom PressRoom OvalOffice StaffOnly CloakRoom Theatre GardenRoom Exchange StateFloor Residence Gallery Silence Shelter Decontamination GeneratorRoom Situation Tunnel NoEntry Danger Power Exit ExitLeft ExitRight Bunks'.split()
def sign(i, n):
    k = Kit('Sign' + n, 'Metal', collider='none'); m = k.m; brass = i < 12; w, h = (.46, .115) if brass else (.80, .20); m.box((0, -.005, 0), (w + .014, .010, h + .014), BR if brass else SD, .002); m.text_quad((0, -.0112, 0), w, h, 'Signs', None, cell(i, 4, 8, .0)); [screw(m, (x * (w / 2 - .012), -.0112, z * (h / 2 - .012)), .004, BR) for x in (-1, 1) for z in (-1, 1)]; k.save()
for i, n in enumerate(SIGNS): ALL['Sign' + n] = (lambda a: lambda: sign(*a))((i, n))
def framed(i, name, w, h):
    k = Kit(name, 'Wood', collider='none'); m = k.m; m.add(moulding(w - .01, h - .01, [(0, .004), (.006, .010), (.022, .016), (.030, .012), (.032, 0), (0, 0)], 'LacquerBlack')); m.text_quad((0, -.006, 0), w, h, 'Newspapers', None, cell(i, 4, 1, .0)); k.save()
for i in range(4): ALL[f'NewspaperFramed{i + 1}'] = (lambda i: lambda: framed(i, f'NewspaperFramed{i + 1}', .44, .60))(i)
if __name__ == '__main__': main()
