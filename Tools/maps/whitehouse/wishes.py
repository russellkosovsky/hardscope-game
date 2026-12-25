"""What the dressers asked for: heaps of coats, cello and violin, cold platters, a lost hat, what is left of the guards, rose bushes.   Blender ... -P Tools/maps/whitehouse/wishes.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random
def heap(m, at, w, d, h, turn, mat, r):
    """A coat that somebody let fall: a low mound with folds running outwards."""
    p = [r.uniform(0, TAU) for _ in range(6)]
    def f(u, v): a = u * TAU; q = v; R_ = 1 + .16 * math.sin(a * 2 + p[0]) + .11 * math.sin(a * 3 + p[1]) + .05 * math.sin(a * 7 + p[2]); fold = math.sin(a * 6 + p[3] + q * 2.5) * .5 + math.sin(a * 10 + p[4]) * .28; z = h * (1 - q ** 1.7) * (1 + .22 * math.sin(a * 2 + p[5] + q * 4)) + .030 * fold * math.sin(math.pi * min(1, q * 1.05)) ** .7 + .006; return (w / 2 * q * R_ * math.cos(a), d / 2 * q * R_ * math.sin(a), max(.004, z if q < .97 else .004))
    g = Mesh(); g.cloth(lambda u, v: f(u, 1 - v), 44, 9, mat, (w * 1.6, .7)); s = r.uniform(0, 360)
    for k in (0, 1): a = math.radians(s + 150 * k); b = Vector((math.cos(a), math.sin(a), 0)); n = Vector((-b.y, b.x, 0)); g.tube([b * w * .20 + Vector((0, 0, h * .75)), b * w * .40 + Vector((0, 0, h * .42)) + n * .05, b * w * .56 + Vector((0, 0, .045)) + n * .02, b * w * .72 + Vector((0, 0, .035)) - n * .07], [.050, .062, .056, .046], mat, 10)
    m.add(g, T(at) @ R(turn))
@prop
def CoatHeapA(): k = Kit('CoatHeapA', 'Fabric', collider='none', sharp=80); r = random.Random(1); heap(k.m, (-.16, .06, 0), .86, .66, .15, 10, 'LeatherBlack', r); heap(k.m, (.22, -.08, .035), .74, .58, .16, 60, 'Fur', r); heap(k.m, (.02, .16, .085), .50, .42, .13, 130, 'VelvetBlue', r); k.save()
@prop
def CoatHeapB(): k = Kit('CoatHeapB', 'Fabric', collider='none', sharp=80); r = random.Random(4); heap(k.m, (.14, .04, 0), .90, .64, .14, -20, 'LinenGrey', r); heap(k.m, (-.24, -.08, .030), .70, .56, .17, 40, 'VelvetRed', r); k.save()
def fiddle(m, L, mat):
    """Violin or cello lying on its back, head to +X; L = length of the body."""
    W = L * .29; f = lambda t: W * max(.80 * math.exp(-((t - .22) / .26) ** 4) + .66 * math.exp(-((t - .80) / .20) ** 4), .64 if .2 < t < .8 else 0); g = lambda t: max(.02 * L, f(t) * (1 - .30 * math.exp(-((t - .52) / .085) ** 2))) if 0 < t < 1 else .02 * L
    n = 40; up = [(L * i / n, -g(i / n) * min(1, (min(i, n - i) / 2.2 + .25)) ** .5) for i in range(n + 1)]; o = up + [(x, -y) for x, y in up[::-1]]; h = L * .115; G = Mesh(); G.plate(o, 0, h, mat, bevel=L * .008)
    for i in range(9): t = i / 8; G.quad([(L * .1, 0, 0)] * 3, [(0, 0)] * 3, mat) if False else None
    G.cloth(lambda u, v: (L * (.02 + .96 * u), (v * 2 - 1) * g(.02 + .96 * u) * .94, h + L * .035 * math.sin(math.pi * u) ** .5 * (1 - (v * 2 - 1) ** 2)), 26, 8, mat, (L, W * 2)); top = h + L * .035
    G.plate([(L * .70, -L * .035), (L * 1.42, -L * .024), (L * 1.42, L * .024), (L * .70, L * .035)], top + L * .012, top + L * .030, 'LacquerBlack', bevel=L * .003); G.tube([(L * .96, 0, h * .72), (L * 1.10, 0, h * 1.02), (L * 1.42, 0, top)], [L * .040, L * .034, L * .030], mat, 10); G.box((L * 1.52, 0, top - L * .004), (L * .24, L * .058, L * .05), mat, L * .006)
    G.tube([Vector(p) for p in scroll((L * 1.66, 0, top - L * .02), L * .055, 100, 1.4, 20, .2, -1)], [L * .024 - L * .012 * i / 20 for i in range(21)], mat, 7); [G.tube([(L * (1.46 + .045 * i), s * L * .03, top), (L * (1.46 + .045 * i), s * L * .10, top)], [L * .008, L * .014], 'LacquerBlack', 7) for i, s in enumerate((1, -1, 1, -1))]
    G.box((L * .52, 0, top + L * .035), (L * .012, L * .17, L * .085), 'Ivory' if L < .5 else MA_, L * .002); G.plate([(L * .02, -L * .014), (L * .30, -L * .05), (L * .30, L * .05), (L * .02, L * .014)], top + L * .012, top + L * .026, 'LacquerBlack', bevel=L * .002)
    for i in range(4): y = (i - 1.5) * L * .035; [G.tube([a, b], max(.0005, L * .0014), 'Silver', 4) for a, b in (((L * .28, y, top + L * .022), (L * .52, y * 1.1, top + L * .080)), ((L * .52, y * 1.1, top + L * .080), (L * 1.44, y * .5, top + L * .034)))]
    for s in (-1, 1): G.tube([(L * (.44 + .16 * t), s * L * (.125 - .03 * math.sin(t * math.pi * 2 - 1.2)), top - L * .004 - L * .008 * abs(t - .5)) for t in [i / 8 for i in range(9)]], L * .0055, 'Charcoal', 4)
    m.add(G)
MA_ = 'Mahogany'
def bow(m, L, M): g = Mesh(); g.tube([(0, 0, .010), (L * .3, 0, .014), (L * .65, 0, .013), (L, 0, .008)], [.0045, .0042, .0038, .0032], 'MahoganyFlame', 6); g.box((L * .03, 0, .000), (.035, .012, .020), 'LacquerBlack', .002); g.box((L * .5, 0, -.004), (L * .92, .009, .0012), 'Ivory', 0); g.box((L * .985, 0, .000), (.012, .010, .018), 'Ivory', .002); m.add(g, M)
@prop
def Violin(): k = Kit('Violin', 'Wood', collider='none'); fiddle(k.m, .355, 'MahoganyFlame'); bow(k.m, .74, T((-.02, -.17, .008)) @ R(9)); k.m.v = [(x - .30, y, z) for x, y, z in k.m.v]; k.save()
@prop
def Cello():
    """On its side, head to one end of X, spike out, the bow beside it."""
    k = Kit('Cello', 'Wood', collider='none'); g = Mesh(); fiddle(g, .75, 'MahoganyFlame'); g.tube([(.01, 0, .045), (-.26, 0, .045)], [.008, .004], 'SteelDark', 7); M = R(62, 'X'); g.v = [tuple(M @ Vector(v)) for v in g.v]; z = min(v[2] for v in g.v); k.m.add(g, T((-.52, 0, -z))); bow(k.m, .71, T((-.40, -.42, .008)) @ R(-13)); k.save()
def platter(m): m.v += []; g = Mesh(); g.lathe([(0, .004), (.80, .004), (.86, .010), (1.0, .055), (1.03, .058), (1.0, .066), (.84, .020), (0, .012)], 'Silver', 34); g.v = [(x * .275, y * .175, z * .55) for x, y, z in g.v]; m.add(g); [m.tube([(s * .270, -.05, .032), (s * .315, -.03, .040), (s * .315, .03, .040), (s * .270, .05, .032)], .006, 'Silver', 6) for s in (-1, 1)]
@prop
def PlatterRoast():
    k = Kit('PlatterRoast', 'Metal', collider='none', sharp=70); m = k.m; platter(m); r = random.Random(3); g = Mesh(); g.ball((0, 0, 0), 1, 'RoastCold', 18, 12); g.v = [(x * .155 * (1 + .10 * math.sin(z * 5 + y * 3)), y * .098 * (1 + .12 * math.sin(x * 4)), z * .070 * (1 + .10 * math.sin(x * 6 + 1))) for x, y, z in g.v]; m.add(g, T((-.02, 0, .072)))
    for s in (-1, 1): m.tube([(.08, s * .055, .075), (.155, s * .070, .085), (.205, s * .062, .120)], [.040, .028, .012], 'RoastCold', 10); m.ball((.212, s * .061, .128), .015, 'Ivory', 8, 6)
    for i in range(16): a = TAU * i / 16; m.ball((.215 * math.cos(a), .128 * math.sin(a), .030), r.uniform(.017, .026), ('PaintOlive', 'PotatoCold', 'Bark')[i % 3], 8, 5, (1, 1, .75))
    [feather(m, T((.19 * math.cos(a), .115 * math.sin(a), .035)) @ R(math.degrees(a) + 90) @ R(100, 'X'), .06, .035, 'PaintOlive', .3, True, 2) for a in [r.uniform(0, TAU) for _ in range(12)]]; k.save()
@prop
def PlatterFruit():
    k = Kit('PlatterFruit', 'Metal', collider='none', sharp=70); m = k.m; platter(m); r = random.Random(7); C = ('EnamelRed', 'PaintOlive', 'PotatoCold', 'LeatherOxblood', 'Bark')
    for i, (x, y, z, q) in enumerate(((-.13, -.03, .050, .040), (-.05, .05, .050, .042), (-.04, -.06, .048, .038), (.05, -.01, .050, .043), (.12, .055, .046, .037), (.13, -.05, .046, .036), (-.07, 0, .108, .036), (.03, .035, .106, .036), (.045, -.05, .104, .034), (-.01, -.005, .155, .034))): m.ball((x, y, z), q, C[i % 5], 12, 8, (1, 1, .9)); m.tube([(x, y, z + q * .85), (x + .004, y, z + q * 1.2)], .002, 'Bark', 4)
    for i in range(26): t = i / 26; m.ball((.13 + .09 * t + r.uniform(-.018, .018), .01 + r.uniform(-.028, .028), .085 - .045 * t + r.uniform(-.012, .012)), .0125, 'GrapeCold', 7, 5)
    k.save()
@prop
def HatTop(): k = Kit('HatTop', 'Fabric', collider='none'); g = Mesh(); g.lathe([(.108, 0), (.158, .010), (.160, .014), (.106, .010), (.102, .060), (.108, .150), (0, .152)], 'LacquerBlack', 30); g.lathe([(.1035, .014), (.1030, .042)], 'VelvetBlue', 30); g.lathe([(0, .145), (.104, .145), (.098, .06), (.104, .006)], 'VelvetRed', 30); g.v = [(x * .92, y * 1.05, z) for x, y, z in g.v]; k.m.add(g); k.save()
# ---------------------------------------------------------------- the last stand of the guards, the frozen garden
@prop
def ShieldGuard():
    """Ballistic shield, 0.55 x 0.95, slit of thick glass, scratched, hit. Origin: lower edge, front +Z."""
    k = Kit('ShieldGuard', 'Metal', sharp=50); m = k.m; r = random.Random(1); y = lambda x: .055 * (x / .275) ** 2; f = lambda x, z, d: (x, y(x) + d - .06, z); n = 10
    edge = lambda x: .06 * max(0, abs(x) / .275 - .72) / .28
    for side, d in ((1, 0.), (-1, .012)):
        def g(u, v): x = -.275 + .55 * u; e = edge(x); return f(x, e + (.95 - 2 * e) * v, d)
        P = [[g(i / n, j / 6) for j in range(7)] for i in range(n + 1)]
        for i in range(n):
            for j in range(6): q = [P[i][j], P[i + 1][j], P[i + 1][j + 1], P[i][j + 1]]; m.quad(q if side > 0 else q[::-1], [(p[0], p[2]) for p in (q if side > 0 else q[::-1])], 'GuardBlack', True)
    rim = [f(-.275 + .55 * i / n, edge(-.275 + .55 * i / n), .006) for i in range(n + 1)] + [f(.275 - .55 * i / n, .95 - edge(.275 - .55 * i / n), .006) for i in range(n + 1)]; m.tube(rim, .009, 'Rubber', 6, closed=True)
    m.box((0, -.066, .735), (.34, .016, .115), 'Gunmetal', .006); m.box((0, -.0755, .735), (.29, .004, .072), 'GlassBlack', .001); [screw(m, (s * .157, -.074, .735 + q * .042), .007, 'SteelDark') for s in (-1, 1) for q in (-1, 1)]
    for i in range(7): x, z = r.uniform(-.2, .2), r.uniform(.12, .62); m.lathe([(.016, 0), (.012, .003), (.005, -.001), (0, -.002)], 'SteelDark', 9, M=T(f(x, z, -.001)) @ R(90, 'X'))
    for i in range(16): x, z, a, l = r.uniform(-.22, .22), r.uniform(.06, .9), r.uniform(-.6, .6), r.uniform(.03, .13); p, q = Vector(f(x, z, -.0012)), Vector(f(max(-.26, min(.26, x + l * math.sin(a))), min(.93, z + l * math.cos(a)), -.0012)); m.tube([p, q], .0011, 'SteelDark', 3, caps=False)
    m.tube([(-.10, -.045, .50), (-.10, .035, .50), (.10, .035, .50), (.10, -.045, .50)], .013, 'Rubber', 7); m.box((0, .0, .33), (.26, .10, .035), 'Rubber', .006) ; k.col((0, -.03, .475), (.55, .08, .95)); k.save()
def shell(g, r, mat):
    def f(u, v): a = u * TAU; e = v * (1.62 + .20 * math.cos(a * 2) * -1 * 0 + (.28 if abs(math.sin(a)) > .55 else 0) * smooth(.75, 1, v)); return (r * .94 * math.sin(e) * math.sin(a), -r * 1.14 * math.sin(e) * math.cos(a), r * 1.0 * math.cos(e))
    g.cloth(lambda u, v: f(1 - u, v), 28, 9, mat, (.8, .3), True, .012)
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
@prop
def HelmetGuard():
    k = Kit('HelmetGuard', 'Metal', collider='none', sharp=60); g = Mesh(); shell(g, .132, 'GuardBlack'); g.box((0, -.150, .055), (.052, .012, .050), 'Gunmetal', .004); [g.box((s * .127, 0, .005), (.008, .13, .022), 'Gunmetal', .003) for s in (-1, 1)]; [g.tube([(s * .112, -.05, -.05), (s * .10, -.075, -.12), (s * .03, -.09, -.165), (0, -.092, -.170)], .0055, 'Rubber', 5) for s in (-1, 1)]; [g.tube([(s * .110, .07, -.05), (s * .10, .0, -.10), (s * .10, -.075, -.12)], .0055, 'Rubber', 5) for s in (-1, 1)]; g.cushion((0, 0, .02), (.19, .23, .10), 'LinenGrey', .5, 6)
    M = R(24) @ R(38, 'Y'); g.v = [tuple(M @ Vector(v)) for v in g.v]; k.m.add(g, T((0, 0, -min(v[2] for v in g.v)))); k.save()
@prop
def VestGuard():
    """Armour vest on its back, front torn open so that the plate shows."""
    k = Kit('VestGuard', 'Fabric', collider='none', sharp=60); m = k.m; B = 'GuardCloth'
    def f(u, v): x, y = (u - .5), (v - .5); w = .50 - .10 * smooth(.62, 1, v) + .03 * math.sin(v * 9); return (x * w * 1.06, y * .60, .016 + .098 * (1 - (2 * abs(x)) ** 4) * (1 - (2 * abs(y)) ** 6) ** .6 + .006 * math.sin(x * 21 + y * 13))
    m.cloth(f, 16, 16, B, (.55, .6)); [m.tube([(s * .15, .27, .05), (s * .165, .33, .075), (s * .16, .345, .02)], [.034, .030, .024], B, 8) for s in (-1, 1)]; g = Mesh(); g.plate([(-.13, -.15), (.13, -.15), (.13, .10), (.085, .16), (-.085, .16), (-.13, .10)], 0, .016, 'SteelDark', bevel=.004); m.add(g, T((-.03, .05, .106)) @ R(9) @ R(5, 'Y'))
    for i in range(3): m.box((-.14 + .14 * i, -.155, .112), (.10, .15, .035), B, .010); m.box((-.14 + .14 * i, -.115, .134), (.102, .075, .008), 'Rubber', .003)
    r = random.Random(2)
    for i in range(9): x = -.16 + .035 * i + r.uniform(-.01, .01); m.quad([(x, .20, .112), (x + .034, .205, .112), (x + .02 + r.uniform(-.02, .02), .20 + r.uniform(.03, .08), .125 + r.uniform(0, .03))], [(0, 0), (.03, 0), (.015, .05)], B); m.quad([(x + .02, .25, .127), (x + .034, .205, .111), (x, .20, .111)], [(0, 0), (.03, 0), (.015, .05)], B)
    [m.box((s * .265, -.05 + .1 * q, .035), (.05, .055, .045), B, .008) for s in (-1, 1) for q in (-1, 0, 1)]; k.save()
@prop
def GuardSpill():
    k = Kit('GuardSpill', 'Metal', collider='none'); m = k.m; r = random.Random(9)
    for i in range(28): a, q = r.uniform(0, TAU), .45 * r.random() ** .6; g = Mesh(); g.lathe([(0, 0), (.0052, 0), (.0052, .034), (.0036, .040), (.0036, .046), (.0028, .046), (.0028, .02), (0, .02)], 'Brass', 8); m.add(g, T((q * math.cos(a), q * math.sin(a), .0054)) @ R(r.uniform(0, 360)) @ R(90, 'X'))
    for x, y, a in ((-.18, .10, 30), (.22, -.12, 115)):
        g = Mesh(); P = [(-.090, 0), (-.03, .004), (.03, .013), (.085, .028)]; [g.add(_seg((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, math.hypot(q[0] - p[0], q[1] - p[1]) + .004, math.degrees(math.atan2(q[1] - p[1], q[0] - p[0])))) for p, q in zip(P, P[1:])]; m.add(g, T((x, y, .0125)) @ R(a))
    g = Mesh(); g.box((0, 0, .019), (.062, .125, .036), 'PlasticBlack', .006); g.box((0, .015, .038), (.042, .032, .004), 'GlassBlack', .001); [g.box((-.014 + .014 * (i % 3), -.018 - .015 * (i // 3), .038), (.009, .008, .004), 'PlasticGrey', .001) for i in range(6)]; g.tube([(.020, .062, .020), (.020, .175, .022)], [.007, .005], 'Rubber', 7); m.add(g, T((.03, .22, 0)) @ R(-38)); k.save()
def _seg(x, y, L, a): g = Mesh(); g.box((0, 0, 0), (L, .058, .024), 'Gunmetal', .003); h = Mesh(); h.add(g, T((x, y, 0)) @ R(a)); return h
@prop
def RoseBush():
    """Bare rose bush, thorns, snow on the twigs, three dead blooms."""
    k = Kit('RoseBush', 'Grass', collider='none', sharp=80); m = k.m; r = random.Random(6); tips = []
    for i in range(9):
        a = TAU * i / 9 + r.uniform(-.25, .25); d = Vector((math.cos(a), math.sin(a), 0)); h = r.uniform(.55, .86); w = r.uniform(.14, .34); P = [d * .03, d * w * .35 + Vector((0, 0, h * .4)), d * w * .75 + Vector((r.uniform(-.04, .04), r.uniform(-.04, .04), h * .75)), d * w + Vector((0, 0, h))]; m.tube(P, [.010, .008, .006, .003], 'Bark', 5, caps=False); tips.append(P[-1])
        for j in range(3): t = r.uniform(.35, .92); q = P[1].lerp(P[3], t); e = q + (d * r.uniform(-.1, 1) + Vector((-d.y, d.x, 0)) * r.uniform(-1, 1)).normalized() * r.uniform(.08, .18) + Vector((0, 0, r.uniform(.05, .14))); m.tube([q, e], [.005, .002], 'Bark', 4, caps=False); s_ = Vector((0, 0, .008)); side = (e - q).cross(Vector((0, 0, 1))).normalized() * .009; m.quad([q + s_ - side, q + s_ + side, e + s_], [(0, 0)] * 3, 'Snow'); m.quad([q + s_ + side, q + s_ - side, e + s_], [(0, 0)] * 3, 'Snow') if False else None
        for j in range(4): q = P[0].lerp(P[2], r.uniform(.2, 1)); v = Vector((r.uniform(-1, 1), r.uniform(-1, 1), .4)).normalized(); m.quad([q + Vector((0, 0, .006)), q - Vector((0, 0, .006)), q + v * .020], [(0, 0)] * 3, 'Bark'); m.quad([q - Vector((0, 0, .006)), q + Vector((0, 0, .006)), q + v * .020], [(0, 0)] * 3, 'Bark')
        c = P[2].lerp(P[3], .5); m.ball(c + Vector((0, 0, .008)), .022, 'Snow', 6, 3, (1.3, 1.3, .5))
    for i in (0, 3, 7): c = tips[i]; [feather(m, T(c) @ R(72 * j + 36 * l) @ R(140 - 34 * l, 'X'), .036, .036, 'RoseDead', -.6, True, 1) for l in range(2) for j in range(5)]
    m.lathe([(.20, 0), (.14, .035), (0, .05)], 'Snow', 12); k.save()
if __name__ == '__main__': main()
