"""The things of the secret: Resources/Zm/Quest_<Name>, loaded by name in Assets/Game/Zombies/Quest. Children that turn are named as that code asks; it brings its own colliders.
  Blender -b --factory-startup --disable-autoexec -P Tools/maps/whitehouse/quest.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random
def Q(name, surface='Wood', **k): return Kit(name, surface, prefab=f'Resources/Zm/{name}.prefab', still=False, collider='none', **k)
FL, MA, BR = 'MahoganyFlame', 'Mahogany', 'Brass'
def hand(L, w, m, tail=.18, spade=True):
    """A clock hand pointing up from its axis, lying in the plane of the dial."""
    g = Mesh(); t = .0016; o = [(-w * .5, -L * tail), (w * .5, -L * tail), (w * .28, 0), (w * .35, L * .55)] + ([(w * 1.7, L * .66), (w * 1.5, L * .76), (w * .4, L * .84)] if spade else []) + [(0, L)]; o = o + [(-x, y) for x, y in o[::-1] if x > 0 and y > -L * .1]
    n = len(o); c = (0, L * .3); g2 = lambda x, y, d: (x, -d, y)
    for i in range(n):
        a, b = o[i], o[(i + 1) % n]; g.quad([g2(*c, t * 1.6), g2(*a, t), g2(*b, t)], [c, a, b], m); g.quad([g2(*a, 0), g2(*b, 0), g2(*b, t), g2(*a, t)][::1], [a, b, b, a], m)
    g.lathe([(w * 1.0, 0), (w * 1.0, t * 1.6), (w * .5, t * 3), (0, t * 3)], BR, 14, M=R(90, 'X')); return g
@prop
def Quest_Clock():
    k = Q('Quest_Clock'); m = k.m; y0 = -.012
    m.box((0, -.185, .05), (.56, .35, .10), MA, .006); around(m, .56, .35, .10, OGEE, MA, -.010); m.box((0, -.185, .335), (.50, .31, .45), MA, .006); panel(m, (0, -.340, .335), .40, .34, MA, frame=BR, face=FL)
    for x in (-1, 1): panel(m, (x * .25, -.185, .335), .22, .34, MA, R(90 * x), face=FL)
    around(m, .50, .31, .56, CORNICE, MA, -.03); around(m, .40, .25, .616, BASE, MA, -.05)
    for x in (-1, 1): m.box((x * .175, -.175, 1.02), (.05, .25, .82), MA, .004); m.leg((x * .200, -.297, .66), .76, MA, .013, 'turned', 10); m.lathe([(.017, 0), (.017, .02), (.012, .03)], BR, 10, (x * .200, -.297, .655)); m.lathe([(.012, 0), (.019, .012), (.019, .03)], BR, 10, (x * .200, -.297, 1.40))
    m.box((0, -.060, 1.02), (.31, .02, .82), 'WalnutDark', 0); m.box((0, -.175, .665), (.31, .25, .07), MA, .003); m.box((0, -.175, 1.405), (.31, .25, .07), MA, .003); m.add(moulding(.23, .60, [(0, 0), (.045, 0), (.045, .012), (.030, .016), (.010, .016), (0, .008)], MA), T((0, -.292, 1.035))); m.box((0, -.293, 1.035), (.232, .003, .602), 'GlassClear', 0)
    for x in (-.075, .075): m.lathe([(0, 0), (.026, 0), (.028, .01), (.028, .16), (.022, .17), (.006, .18), (.004, .2)], BR, 14, (x, -.13, .78 + (.10 if x > 0 else 0))); m.cyl((x, -.13, .96 + (.10 if x > 0 else 0)), (x, -.13, 1.40), .0016, BR, 4)
    around(m, .42, .27, 1.43, CORNICE, MA, -.04); z = 1.486; m.box((0, -.185, z + .03), (.54, .33, .06), MA, .005)
    for x in (-1, 1): m.box((x * .235, -.165, z + .29), (.05, .27, .48), MA, .004); m.leg((x * .238, -.325, z + .06), .46, MA, .017, 'turned', 12); [m.lathe([(.020, 0), (.022, .01), (.022, .022), (.016, .03)], BR, 12, (x * .238, -.325, q)) for q in (z + .06, z + .495)]; m.box((x * .262, -.165, z + .29), (.004, .16, .34), BR, .0005)
    m.box((0, -.165, z + .29), (.44, .24, .48), 'WalnutDark', 0); m.box((0, -.292, 1.775), (.424, .012, .424), BR, .002); disc(m, (0, -.3005, 1.775), .187, 'ClockDial'); m.lathe([(.186, 0), (.206, 0), (.208, .008), (.200, .016), (.190, .010), (.186, .001)], BR, 40, M=T((0, -.298, 1.775)) @ R(90, 'X'))
    for x in (-1, 1):
        for q in (-1, 1):
            for j in range(3): a = 45 * 1 if x * q > 0 else -45; feather(m, T((x * .194, -.300, 1.775 + q * .194)) @ R((math.degrees(math.atan2(x, q)) + 180 if q < 0 else math.degrees(math.atan2(x, q)) + 0) * 1 + (j - 1) * 28 + (0 if q > 0 else 0), 'Y'), .052, .022, BR, .1, False, 3)
    m.box((0, -.185, z + .555), (.56, .35, .05), MA, .004); around(m, .56, .35, z + .58, CORNICE, MA, -.01)
    # broken pediment with two scrolls
    T0 = z + .634
    for x in (-1, 1):
        path = [Vector((x * .30, -.352, T0))] + [Vector((x * p.x, -.352, p.y)) for p in bez([(.30, T0 + .02), (.20, T0 + .03), (.17, T0 + .15), (.085, T0 + .155)], 9)] ; P = [(p.x, p.z) for p in path] + [(x * .055, T0 + .14), (x * .050, T0 + .10), (x * .075, T0)]
        if x > 0: P = P[::1]
        o = P if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(P, P[1:] + P[:1])) > 0 else P[::-1]; m.plate(o, 0, .018, FL, T((0, -.336, 0)) @ R(90, 'X'))
        rim = [Vector((x * p.x, -.345, p.y)) for p in bez([(.30, T0 + .02), (.20, T0 + .03), (.17, T0 + .15), (.085, T0 + .155)], 9)]; m.tube(rim, .010, MA, 8); m.lathe([(0, 0), (.024, 0), (.026, .010), (.020, .018), (.010, .016), (0, .022)], BR, 14, M=T((x * .075, -.352, T0 + .135)) @ R(90, 'X')); m.lathe([(0, 0), (.016, 0), (.010, .012), (.024, .035), (.027, .05), (.018, .07), (.006, .08), (.008, .09), (0, .115)], BR, 14, (x * .262, -.32, T0))
    m.box((0, -.33, T0 + .04), (.06, .045, .08), MA, .004); m.lathe([(0, 0), (.022, 0), (.012, .016), (.030, .045), (.034, .064), (.022, .09), (.008, .10), (.011, .115), (.004, .13), (0, .175)], BR, 16, (0, -.33, T0 + .08))
    for x in (-.2, .2): m.box((x, -.17, .010), (.13, .33, .02), MA, .003)
    k.part('Hour', hand(.108, .010, 'LacquerBlack'), (0, -.3035, 1.775)); k.part('Minute', hand(.165, .0075, 'LacquerBlack', spade=False), (0, -.3090, 1.775))
    p = Mesh(); p.box((0, 0, -.27), (.012, .003, .54), BR, .0005); p.lathe([(0, 0), (.070, .001), (.074, .005), (.060, .010), (0, .014)], BR, 28, M=T((0, 0, -.56)) @ R(90, 'X')); p.lathe([(0, .012), (.03, .0115), (.032, .0125), (0, .0165)], 'Silver', 20, M=T((0, 0, -.56)) @ R(90, 'X')); k.part('Pendulum', p, (0, -.215, 1.40)); k.save()
@prop
def Quest_Watch():
    k = Q('Quest_Watch', 'Tile'); m = k.m; W, F, B = 'MarbleWhiteDirty', 'WhiteStoneSoot', 'MarbleBlack'; c = -.195
    m.box((0, c, .05), (.34, .34, .10), B, .006); ring4(m, .30, .30, .10, grow(BASE, .8), F, (0, c)); m.box((0, c, .50), (.28, .28, .84), F, .004)
    for a in (0, 90, 180, 270): panel(m, tuple(T((0, c, .50)) @ R(a) @ Vector((0, -.140, 0))), .19, .70, F, R(a), .012, .004, frame='Bronze')
    ring4(m, .28, .28, .90, OGEE, W, (0, c)); m.box((0, c, 1.02), (.34, .34, .17), F, .004); m.box((0, c - .1705, 1.02), (.30, .006, .11), BR, .002); [screw(m, (x * .138, c - .1735, 1.02 + q * .043), .005, 'Bronze') for x in (-1, 1) for q in (-1, 1)]; m.box((0, c, 1.118), (.36, .36, .026), B, .006)
    m.lathe([(0, 0), (.165, 0), (.165, .014), (.150, .022), (0, .022)], 'LacquerBlack', 36, (0, c, 1.131)); m.lathe([(.146, 0), (.146, .16), (.138, .205), (.112, .245), (.070, .272), (.025, .285), (0, .286)], 'GlassClear', 32, (0, c, 1.153)); m.lathe([(0, 0), (.006, .002), (.006, .008), (.013, .018), (.012, .028), (0, .034)], BR, 12, (0, c, 1.438))
    # Three weeks ago somebody struck the glass with his ring and held on to it with a bloody hand. Cracks and blood are thin opaque skins on the glass, nothing clear over something clear
    dome = [(.146, 0), (.146, .16), (.138, .205), (.112, .245), (.070, .272), (.025, .285), (0, .286)]; rng = random.Random(1814)
    def on(a, h, off=.0007):
        h = max(0, min(.2845, h)); (r0, z0), (r1, z1) = next((p, q) for p, q in zip(dome, dome[1:]) if h <= q[1]); t = (h - z0) / (z1 - z0); r = r0 + (r1 - r0) * t + off; a = round(math.degrees(a) / 11.25, 4); f = a - math.floor(a); p, q = (math.radians((math.floor(a) + i) * 11.25) for i in (0, 1)); return Vector(((math.sin(p) * (1 - f) + math.sin(q) * f) * r, c - (math.cos(p) * (1 - f) + math.cos(q) * f) * r, 1.153 + h))      # the glass has 32 flat sides
    def skin(L, w, mt):
        """A ribbon on the glass along (angle, height); w(t) = half its width."""
        for i in range(len(L) - 1):
            (a0, h0), (a1, h1) = L[i], L[i + 1]; dx, dy = (a1 - a0) * .14, h1 - h0; l = math.hypot(dx, dy) or 1; nx, ny = -dy / l / .14, dx / l; e, g = w(i / (len(L) - 1)), w((i + 1) / (len(L) - 1)); P = [on(a0 - nx * e, h0 - ny * e), on(a0 + nx * e, h0 + ny * e), on(a1 + nx * g, h1 + ny * g), on(a1 - nx * g, h1 - ny * g)]; u = [(0, 0), (.01, 0), (.01, .01), (0, .01)]; m.quad(P[::-1], u[::-1], mt)      # outwards: the game draws no backs
    A, H = math.radians(-50), .150; rays = []      # beside the dial, seen from the front: the hands of the watch must stay readable, so the blood keeps to the other side
    for i in range(10):
        d = TAU * i / 10 + rng.uniform(-.34, .34); a, h = A, H; L = [(a, h)]
        for _ in range(rng.randint(4, 9)): d += rng.uniform(-.62, .62); s_ = rng.uniform(.009, .026); a += math.cos(d) * s_ / .14; h += math.sin(d) * s_; L.append((a, h))
        rays.append(L); skin([p for p in L if 0 < p[1] < .283], lambda t: .00075 * (1.1 - t), 'Porcelain')
        if i % 3 == 0: a, h = L[len(L) // 2]; d += 1.1; skin([(a + math.cos(d) * .018 * j / .14, min(.28, max(.004, h + math.sin(d) * .018 * j))) for j in range(4)], lambda t: .00055 * (1.1 - t), 'Porcelain')
    for n, i, many in ((1, 1, 2), (2, 7, 1), (3, 4, 1)): skin([rays[j % 10][n] for j in range(i, i + many + 1)], lambda t: .0005, 'Porcelain')      # broken arcs: a whole ring would be a cobweb
    skin([(A - .006 / .14, H + .001), (A - .001 / .14, H - .001), (A + .005 / .14, H + .002)], lambda t: .0045 - .002 * t, 'Porcelain')
    for a, h, l, w in ((.80, .196, .052, .0072), (.97, .208, .078, .0078), (1.13, .200, .064, .0070), (1.28, .172, .036, .0058), (.72, .080, .040, .0092)): skin([(a + .05 * math.sin(3 * t) * t, h - l * t) for t in [i / 12 for i in range(13)]], lambda t, w=w: w * (math.sin(math.pi * min(1, t * 3.2) / 2) ** .5 if t < .31 else 1.05 - .75 * (t - .31) ** .8 + .10 * math.sin(t * 31)), 'BloodWet')
    # the stand under the glass and the watch on it, tilted to the eye
    m.lathe([(0, 0), (.045, 0), (.042, .006), (.012, .014), (.008, .04), (0, .04)], BR, 18, (0, c + .02, 1.153)); m.tube([(0, c + .02, 1.19), (0, c + .025, 1.215)], .006, BR, 8)
    dial = Mesh(); r = .082; black = 'Charcoal'; dial.lathe([(0, -.020), (r * .8, -.019), (r * 1.06, -.010), (r * 1.10, -.002), (r * 1.06, .006), (r * .99, .007), (r * .98, .0006)], black, 40, M=R(90, 'X')); disc(dial, (0, -.0008, 0), r * .985, 'WatchDial'); dial.lathe([(r * .985, .0005), (r * .985, .0065), (r * 1.02, .0085), (r * 1.06, .0062)], 'Bronze', 40, M=R(90, 'X'))
    dial.lathe([(.007, 0), (.011, .004), (.011, .016), (.008, .020)], black, 12, (0, .004, r * 1.08)); dial.tube([(.017 * math.cos(a), .004, r * 1.08 + .036 + .017 * math.sin(a)) for a in [TAU * i / 14 for i in range(14)]], .0028, black, 6, closed=True)
    k.part('Dial', dial, (0, c - .008, 1.232), euler=(-50, 0, 0)); k.part('Hour', hand(.040, .0048, 'LacquerBlack'), (0, -.0032, 0), 'Dial'); k.part('Minute', hand(.066, .0036, 'LacquerBlack', spade=False), (0, -.0062, 0), 'Dial')
    chain(m, (.05, c - .06, 1.156), (.115, c + .03, 1.156), black, .011, .0013); k.save()
@prop
def Quest_Lantern():
    """Hangs from its ring: 33 cm, six panes, a crown pierced for the smoke, a live ember in an iron cup."""
    k = Q('Quest_Lantern', 'Metal'); m = k.m; I = 'Iron'; six = lambda r, a=0: [(r * math.cos(math.radians(60 * i + a)), r * math.sin(math.radians(60 * i + a))) for i in range(6)]; zb = -.330
    m.tube([(.016 * math.cos(a), 0, -.016 + .016 * math.sin(a)) for a in [TAU * i / 14 for i in range(14)]], .0030, I, 7, closed=True); m.tube(bez([(-.052, 0, -.110), (-.064, 0, -.060), (-.030, 0, -.0265), (0, 0, -.0355)], 7) + bez([(0, 0, -.0355), (.030, 0, -.0265), (.064, 0, -.060), (.052, 0, -.110)], 7)[1:], .0030, I, 7)
    m.lathe([(0, 0), (.066, 0), (.068, .004), (.064, .010), (.058, .013), (.058, .022), (0, .022)], I, 6, (0, 0, zb), smooth=False); m.lathe([(.060, 0), (.066, .003), (.066, .008), (.055, .014), (.050, .014)], BR, 6, (0, 0, zb + .020), smooth=False)
    for x, y in six(.054): m.box((x, y, -.215), (.0065, .0065, .176), I, .0012, None); m.ball((x * 1.12, y * 1.12, zb - .002), .0065, BR, 8, 5)
    m.lathe([(.050, 0), (.064, .002), (.066, .008), (.058, .012)], BR, 6, (0, 0, -.136), smooth=False); m.lathe([(.070, 0), (.072, .003), (.050, .026), (.036, .036), (.034, .037)], I, 6, (0, 0, -.127), smooth=False); m.lathe([(.034, 0), (.030, .004), (.030, .022), (.036, .026), (.024, .038), (.006, .044), (.005, .050)], BR, 16, (0, 0, -.092))
    for i in range(12): a = TAU * i / 12; m.box((.0305 * math.cos(a), .0305 * math.sin(a), -.079), (.002, .006, .012), 'Charcoal', 0, None) if False else m.add(_box((.0024, .0056, .012), 'Charcoal'), T((0, 0, -.079)) @ R(360 * i / 12) @ T((.0305, 0, 0)))
    for x, y in six(.0505, 30):
        a = math.degrees(math.atan2(y, x)) + 90; q = T((x * .97, y * .97, -.215)) @ R(a)
        for s in (-1, 1): m.add(_tube([(s * .024, 0, .070), (s * .010, 0, .045), (0, 0, .070)], .0013, I), q)
    m.lathe([(0, 0), (.030, 0), (.034, .010), (.030, .024), (.024, .022), (0, .014)], I, 14, (0, 0, zb + .022)); g = Mesh(); random.seed(4)
    for i in range(16): a = random.uniform(0, TAU); r = random.uniform(0, .021); g.ball((r * math.cos(a), r * math.sin(a), zb + .044 + random.uniform(0, .010) * (1 - r / .022)), random.uniform(.006, .010), 'GlowEmber' if i % 3 else 'Charcoal', 6, 4, (1, .8, .7))
    m.add(g); f = Mesh(); f.flame((0, 0, 0), .058); f.add(_flame(.040), T((.007, .003, 0)) @ R(14, 'Y')); f.add(_flame(.036), T((-.007, -.004, 0)) @ R(-16, 'Y')); k.part('Flame', f, (0, 0, zb + .055))
    p = Mesh(); P = six(.0505)
    for i in range(6): a, b = P[i], P[(i + 1) % 6]; w = math.dist(a, b); p.quad([(*a, -.304), (*b, -.304), (*b, -.130), (*a, -.130)], [(0, 0), (w, 0), (w, .174), (0, .174)], 'GlassLantern')
    k.part('Glass', p); k.save()
def _box(size, m, b=.0005): g = Mesh(); g.box((0, 0, 0), size, m, b); return g
def _tube(p, r, m, n=6): g = Mesh(); g.tube(p, r, m, n); return g
def _flame(h): g = Mesh(); g.flame((0, 0, 0), h); return g
@prop
def Quest_Portrait():
    """The big picture of the Cross Hall: origin on the floor, canvas 1.8 x 2.4 from 0.9 m up. The frame is hollow, behind the canvas is the wall's niche."""
    k = Q('Quest_Portrait'); m = k.m; G = 'GoldLeaf'; W, H, zc = 1.8, 2.4, 2.1; at = lambda y: T((0, y, zc))
    m.add(moulding(W - .02, H - .02, [(0, .010), (.020, .016), (.030, .034), (.050, .036), (.062, .052), (.085, .058), (.110, .078), (.140, .084), (.156, .076), (.168, .050), (.176, .020), (.176, 0), (0, 0)], G), at(-.002))
    def leaves(L, w, step, off, y, bend):
        for sx, sz, ln, rot in ((0, 1, W, 0), (0, -1, W, 180), (1, 0, H, 90), (-1, 0, H, -90)):
            n = int(ln / step)
            for i in range(n): t = (i + .5) / n * ln - ln / 2; c = (t, y, zc + sz * (H / 2 + off)) if sz else (sx * (W / 2 + off), y, zc + t); feather(m, T(c) @ R(rot, 'Y') @ R(180, 'Y') @ T((0, 0, L * .5)) @ R(-14, 'X'), L, w, G, bend, False, 2)
    leaves(.062, .040, .046, .040, -.052, .15); random.seed(1)
    for sx in (-1, 1):
        for sz in (-1, 1):
            c = Vector((sx * (W / 2 + .075), -.082, zc + sz * (H / 2 + .075))); m.lathe([(0, .02), (.05, .016), (.085, .0), (.05, -.02)], G, 18, M=T(c) @ R(90, 'X'))
            for i in range(9): feather(m, T(c) @ R(math.degrees(math.atan2(sx, sz)) + (i - 4) * 27, 'Y') @ T((0, -.006 - .004 * (i % 2), -.02)), .15 if i % 2 == 0 else .20, .060, G, .22, False, 4)
            for d in ((-sx, 0), (0, -sz)): P = [Vector((c.x + d[0] * (.10 + t * .26), -.088 + .012 * math.sin(t * 9), c.z + d[1] * (.10 + t * .26) + (sz * .03 * math.sin(t * 6) if d[0] else 0))) for t in [i / 8 for i in range(9)]]; m.tube(P, [.016 * (1 - .75 * i / 8) for i in range(9)], G, 7)
    # a crest with our eagle above, a small plate below, empty
    seal(m, (0, -.092, zc + H / 2 + .13), .115, rim=G)
    for s in (-1, 1):
        for i in range(5): feather(m, T((s * .10, -.078, zc + H / 2 + .10)) @ R(s * (118 + i * 13), 'Y'), .26 - i * .025, .062, G, .16, False, 4)
    m.box((0, -.090, zc - H / 2 - .085), (.34, .014, .060), BR, .004); [screw(m, (s * .155, -.097, zc - H / 2 - .085), .005, 'Bronze') for s in (-1, 1)]; c = Mesh(); c.text_quad((0, 0, 0), W, H, 'Art_Host'); k.part('Canvas', c, (0, -.022, zc)); k.save()
@prop
def Quest_Eagle():
    k = Q('Quest_Eagle', 'Concrete'); m = k.m; St = 'StoneGrey'; c = -.45; random.seed(11)
    m.box((0, c, .06), (.80, .80, .12), St, .012); ring4(m, .70, .70, .12, grow(BASE, 1.2), St, (0, c)); m.box((0, c, .41), (.66, .66, .60), St, .010); seal(m, (0, c - .331, .42), .19, rim='Bronze')
    for a in (90, 270, 180): panel(m, tuple(T((0, c, .42)) @ R(a) @ Vector((0, -.330, 0))), .50, .44, St, R(a), .03, .008)
    ring4(m, .66, .66, .69, grow(CORNICE, 1.3), St, (0, c)); m.box((0, c, .785), (.72, .72, .05), St, .010); m.lathe([(0, 0), (.27, 0), (.28, .02), (.26, .045), (.20, .075), (.12, .10), (0, .105)], St, 18, (0, c, .808), squash=.95)
    ax = lambda z: c + .045 - .11 * (z - 1.0) + (.05 * max(0, z - 1.5) / .3); prof = [(.0, .93), (.10, .95), (.165, 1.03), (.198, 1.13), (.212, 1.24), (.205, 1.34), (.180, 1.43), (.142, 1.51), (.112, 1.57), (.098, 1.62), (.100, 1.67), (.098, 1.715), (.080, 1.757), (.045, 1.785), (0, 1.793)]
    def rad(z):
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
            if z0 <= z <= z1: return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
        return .05
    body = Mesh(); body.lathe([(max(0, r - .006), z) for r, z in prof], St, 20)
    body.v = [(x * .94, y * (1.0 if z < 1.6 else 1.12) + ax(z), z) for x, y, z in body.v]; m.add(body); z = 1.0; row = 0
    while z < 1.70:
        r = rad(z); big = .5 + .5 * min(1, max(0, (1.55 - z) / .4)); L, w = .112 * big + .02, .078 * big + .012; n = max(9, int(TAU * r / (w * .82)))
        for i in range(n):
            a = 360 * (i + .5 * (row % 2)) / n + random.uniform(-2, 2); slope = math.degrees(math.atan2(rad(z + .02) - rad(z - .02), .04)); p = Vector((0, 0, 0)); q = T((0, ax(z), z)) @ S(.94, 1.0 if z < 1.6 else 1.12, 1) @ R(a) @ T((0, -r + .002, 0)) @ R(slope - 7, 'X'); feather(m, q, L * random.uniform(.92, 1.08), w, St, .10, False, 2, .5, .16)
        z += .052 * big + .008; row += 1
    # head: brow, bill, crown swept back
    hy, hz = ax(1.70), 1.70; bill = [Vector((0, hy + y, z)) for y, z in ((-.060, 1.705), (-.110, 1.716), (-.152, 1.708), (-.184, 1.682), (-.198, 1.645), (-.192, 1.612))]; g = Mesh(); g.tube(bill, [.046, .045, .040, .031, .018, .002], St, 12); g.v = [(x * .70, y, z) for x, y, z in g.v]; m.add(g); g = Mesh(); g.tube([Vector((0, hy + y, z)) for y, z in ((-.07, 1.660), (-.12, 1.663), (-.162, 1.650))], [.027, .022, .006], St, 8); m.add(g)
    for s in (-1, 1):
        m.tube([(s * .020, hy - .118, 1.738), (s * .052, hy - .098, 1.742), (s * .084, hy - .050, 1.732), (s * .092, hy + .005, 1.712)], [.009, .015, .015, .006], St, 7)
        for i in range(5): feather(m, T((s * (.012 + .016 * i), hy - .055 + .004 * i * i, 1.775 - .006 * i)) @ R(s * (8 + 13 * i), 'Z') @ R(66 + 6 * i, 'X'), .12, .034, St, -.05, False, 3)
        # legs and claws
        m.lathe([(0, 0), (.040, .01), (.075, .09), (.082, .16), (.05, .22), (0, .24)], St, 12, (s * .088, c - .03, .915))
        for i in range(9): feather(m, T((s * .088, c - .03, 1.09 - .035 * (i % 3))) @ R(i * 40) @ T((0, -.066, 0)) @ R(8, 'X'), .11, .055, St, .06, False, 2, .5)
        for a in (-26, 0, 26): p = [T((s * .088, c - .055, .915)) @ R(a + s * 6) @ Vector(v) for v in ((0, 0, .02), (0, -.045, .028), (0, -.085, .012), (0, -.112, -.012), (0, -.122, -.040))]; m.tube(p, [.022, .021, .018, .012, .002], St, 8)
        m.tube([T((s * .088, c - .02, .915)) @ Vector(v) for v in ((0, 0, .02), (0, .05, .02), (0, .08, -.004), (0, .085, -.03))], [.02, .017, .011, .002], St, 7)
    for i in range(7): a = (i - 3); feather(m, T((a * .020, c + .135 - .004 * abs(a), 1.13)) @ R(180) @ R(a * -4.5, 'Y') @ R(16, 'X'), .42 - .014 * abs(a), .070, St, .04, True, 4, .8)
    e = Mesh(); [e.ball((s * .066, hy - .078, 1.716), .0125, 'EagleEyes', 10, 7) for s in (-1, 1)]; k.part('Eyes', e); k.part('Beak', None, (0, hy - .198, 1.630))
    for s, name in ((-1, 'WingL'), (1, 'WingR')):
        g = Mesh(); F = lambda x, y, z, turn, lean, L, w, b=.05: feather(g, T((s * x, y, z)) @ R(s * 90) @ R(turn * s, 'Y') @ R(lean, 'X'), L, w, St, b, True, 4, .72, .14)
        # folded: long feathers inside, two rows over them, a round shoulder on top; the wing's face looks outwards
        for i in range(10): t = i / 9; F(.036 - .012 * t, .150 - .215 * t, -.06 - .10 * (1 - t) * .3, 17 - 15 * t, 3, .66 - .24 * t, .068)
        for i in range(9): t = i / 8; F(.052, .130 - .225 * t, .0 - .04 * (1 - t), 14 - 16 * t, 5, .38 - .09 * t, .062)
        for i in range(8): t = i / 7; F(.066, .105 - .215 * t, .045 - .02 * abs(t - .5), 11 - 18 * t, 7, .22 - .03 * t, .058)
        for i in range(6): t = i / 5; F(.074, .075 - .17 * t, .085 - .05 * abs(t - .5), 8 - 18 * t, 10, .13, .056)
        g.tube([(s * .02, .13, .0), (s * .046, .085, .065), (s * .056, .01, .092), (s * .054, -.065, .070), (s * .030, -.115, .01), (s * .02, -.12, -.08)], [.018, .036, .046, .044, .032, .012], St, 10); turned = Mesh(); turned.add(g, R(-32 * s)); k.part(name, turned, (s * .150, c + .035, 1.43))
    k.save()
@prop
def Quest_Switchboard():
    k = Q('Quest_Switchboard'); m = k.m; W, D = 1.56, 'WalnutDark'; blk = 'Bakelite'; yf = -.235
    for x in (-1, 1): m.box((x * (W / 2 - .025), -.13, 1.0), (.05, .23, 1.9), D, .005); m.box((x * (W / 2 - .025), -.36, .41), (.05, .24, .80), D, .005); m.leg((x * (W / 2 - .03), -.455, .05), .72, MA, .020, 'turned', 10); m.box((x * (W / 2 - .025), -.25, .03), (.07, .50, .06), D, .006)
    m.box((0, -.03, 1.0), (W - .1, .02, 1.88), D, 0); m.box((0, -.13, .42), (W - .1, .02, .72), D, 0); [panel(m, (x, -.140, .42), .44, .56, D, face=FL) for x in (-.49, 0, .49)]
    m.box((0, -.27, .790), (W + .02, .50, .034), MA, .006); m.box((0, -.300, .8095), (W - .14, .32, .004), blk, .001); m.box((0, -.125, .89), (W - .1, .19, .14), D, .003); m.box((0, yf + .010, 1.375), (W - .1, .02, .85), blk, .001); m.box((0, -.13, 1.855), (W - .1, .20, .11), D, .003); m.box((0, -.13, 1.91), (W + .02, .25, .035), MA, .004); around(m, W + .02, .25, 1.927, CORNICE, MA, -.005); m.add(moulding(W - .14, .81, [(0, 0), (.02, 0), (.02, .008), (.01, .012), (0, .008)], BR), T((0, yf, 1.375)))
    m.box((0, yf - .003, 1.852), (.46, .008, .065), BR, .002); [screw(m, (s * .21, yf - .007, 1.852), .005, 'Bronze') for s in (-1, 1)]
    for z in (1.51, 1.215): m.box((0, yf - .002, z - .008), (W - .15, .006, .010), BR, .001)
    for i in range(12):
        x = -.45 + .3 * (i % 4); z = 1.65 - .3 * (i // 4); q = Mesh(); q.lathe([(.010, 0), (.026, 0), (.027, .004), (.022, .009), (.0125, .010), (.0115, .004), (.0115, -.018), (0, -.018)], BR, 20, M=R(90, 'X')); q.lathe([(.0112, .001), (0, .001)], 'Charcoal', 12, M=R(90, 'X')); k.part(f'Socket{i}', q, (x, yf - .001, z)); p = Mesh(); p.text_quad((0, 0, 0), .13, .13, 'PlateBlank'); k.part(f'Plate{i}', p, (x, yf - .0065, z + .105)); m.box((x, yf - .003, z + .105), (.142, .005, .142), BR, .0015); l = Mesh(); l.lathe([(0, .014), (.006, .0125), (.0095, .007), (.0100, 0)][::-1], 'JewelLamp', 12, M=R(90, 'X')); k.part(f'Lamp{i}', l, (x - .095, yf - .003, z)); m.lathe([(.010, 0), (.015, 0), (.015, .004), (.0105, .0055)], BR, 14, M=T((x - .095, yf - .0005, z)) @ R(90, 'X')); m.box((x + .095, yf - .002, z), (.022, .004, .030), 'Ivory', .001)
    random.seed(5)
    for i in range(12):  # cords waiting on the shelf, keys in front of them
        x = -.62 + i * .1127
        if i not in (4, 5, 6): m.add(_plug(), T((x, -.262, .8115)) @ R(random.uniform(0, 360)))
        else: m.lathe([(.012, 0), (.012, .003), (.006, .003)], BR, 12, (x, -.262, .811))
        m.lathe([(.013, 0), (.013, .003), (.008, .0035)], BR, 10, (x, -.395, .811)); m.tube([(x, -.395, .812), (x, -.393 + .012 * (i % 3 - 1), .842)], [.0035, .0045], 'Ivory' if i % 2 else blk, 6)
    # headset on its hook, a lamp arm above
    m.tube([(.79, -.20, 1.44), (.83, -.20, 1.44), (.845, -.20, 1.455)], .005, BR, 6); P = arc((.835, 1.37), .085, 0, 180, 12); m.tube([(.838, -.20 + (p[0] - .835), p[1]) for p in P], .004, 'Chrome', 6)
    for s in (-1, 1): m.lathe([(0, 0), (.032, 0), (.034, .010), (.022, .020), (0, .022)], blk, 16, M=T((.838, -.20 + s * .088, 1.365)) @ R(90 * s, 'X'))
    m.tube(bez([(.838, -.285, 1.34), (.87, -.30, 1.05), (.80, -.42, .95), (.74, -.40, .812)], 14), .0035, 'VelvetGreen', 6); k.save()
def _plug():
    """A plug standing on its weight: brass tip up, red sleeve."""
    g = Mesh(); g.lathe([(.0095, 0), (.0100, .004), (.0095, .030), (.0065, .036)], 'EnamelRed', 12); g.lathe([(.0062, .034), (.0062, .052), (.0040, .053), (.0040, .056), (.0060, .058), (.0052, .066), (0, .070)], BR, 10); return g
@prop
def Quest_Cord():
    """One plug in its socket, the cord hanging out of it. Origin: middle of the socket."""
    k = Q('Quest_Cord', 'Metal'); m = k.m; m.lathe([(.0110, 0), (.0110, .006), (.0085, .007), (.0085, .010)], BR, 14, M=R(90, 'X')); m.lathe([(.0125, .010), (.0135, .014), (.0125, .060), (.0085, .070), (.0060, .074)], 'EnamelRed', 14, M=R(90, 'X')); m.tube(bez([(0, -.070, 0), (0, -.125, .002), (.004, -.135, -.06), (.012, -.115, -.17), (.0, -.075, -.30)], 18), .0055, 'VelvetGreen', 8); m.lathe([(.0075, 0), (.0075, .012), (.006, .014)], BR, 10, M=T((0, -.075, -.305))); k.save()
def house(m, k=1.):
    """The house itself, 74 cm wide: middle with round portico, colonnades, two wings; below it the cellar, cut open, and a small door that is on no plan. Origin: ground, middle."""
    W, D = 'WhitePaint', 'Charcoal'
    def block(x, y, z, w, d, h, nx, ny, wf=.012, hf=.022):
        m.box((x, y, z + h / 2), (w, d, h), W, .0015); ring4(m, w, d, z + h - .004, [(0, 0), (.005, .002), (.007, .006), (0, .008)], W, (x, y))
        for i in range(nx):
            for j in range(ny): px, pz = x - w / 2 + (i + .5) * w / nx, z + (j + .5) * h / ny; m.box((px, y - d / 2 - .0004, pz), (wf, .003, hf), D, 0); m.box((px, y - d / 2 - .0012, pz + hf / 2 + .002), (wf * 1.35, .004, .003), W, 0)
    block(0, 0, 0, .30, .15, .150, 9, 3); m.box((0, 0, .156), (.26, .115, .012), W, .001); [m.box((x, .02, .172), (.018, .03, .028), W, .001) for x in (-.09, .09)]
    m.lathe([(0, 0), (.068, 0), (.068, .010), (0, .010)], W, 24, (0, -.070, 0)); m.lathe([(0, 0), (.070, 0), (.072, .010), (.066, .013), (.060, .016), (0, .017)], W, 24, (0, -.070, .132)); m.lathe([(0, 0), (.058, 0), (.058, .004), (0, .004)], W, 24, (0, -.070, .072)) 
    for a in range(200, 341, 28): x, y = .061 * math.cos(math.radians(a)), .061 * math.sin(math.radians(a)); m.lathe([(.0055, 0), (.0055, .004), (.0042, .006), (.0038, .114), (.0055, .118), (.0055, .122)], W, 8, (x, y - .070, .010))
    for s in (-1, 1):
        block(s * .285, .010, 0, .150, .10, .060, 5, 2, .009, .013); m.box((s * .180, .02, .024), (.066, .05, .048), W, .001); [m.lathe([(.003, 0), (.0025, .040)], W, 6, (s * (.157 + i * .015), -.010, 0)) for i in range(4)]; m.box((s * .180, -.006, .043), (.066, .016, .006), W, .0005)
    m.box((0, 0, -.006), (.76, .24, .012), 'EnamelGreen', .001)
    m.box((0, .03, -.095), (.74, .17, .012), 'Brick1814', 0); m.box((0, .11, -.05), (.74, .012, .09), 'Brick1814', 0); m.box((0, .02, -.014), (.74, .19, .006), 'Brick1814', 0)
    for x in (-.37, -.19, -.075, .075, .19, .37): m.box((x, .03, -.052), (.012, .16, .080), 'Brick1814', 0)
    for a, b in ((-.19, -.075), (-.075, .075), (.075, .19), (-.37, -.19), (.19, .37)):
        n = 8; c, r = (a + b) / 2, (b - a) / 2 - .006; h = min(r, .030)
        for i in range(n): p, q = math.pi * i / n, math.pi * (i + 1) / n; x0, x1, z0, z1 = c + r * math.cos(p), c + r * math.cos(q), -.050 + h * math.sin(p), -.050 + h * math.sin(q); m.quad([(x1, -.052, z1), (x0, -.052, z0), (x0, -.052, -.016), (x1, -.052, -.016)], [(x1, z1), (x0, z0), (x0, 0), (x1, 0)], 'Brick1814'); m.quad([(x0, -.052, z0), (x1, -.052, z1), (x1, .10, z1), (x0, .10, z0)], [(x0, 0), (x1, 0), (x1, .15), (x0, .15)], 'Brick1814')
    m.box((0, .101, -.062), (.040, .006, .054), 'GlowEmber', 0); m.add(moulding(.040, .054, [(0, 0), (.008, 0), (.008, .005), (0, .005)], 'Iron'), T((0, .099, -.062))); m.box((0, .097, -.062), (.022, .004, .048), 'Iron', 0)
@prop
def Quest_Desk():
    """Our own desk: back edge at the origin, the front that opens looks along +Z. Two pedestals with reeded corners, the seal in the middle panel, a silver lock."""
    k = Q('Quest_Desk', sharp=34); m = k.m; W, D, H = 1.80, .90, .78; y1 = -.02; yf = y1 - D + .04
    m.box((0, -D / 2, H - .016), (W + .04, D, .032), MA, .008); ring4(m, W - .02, D - .06, H - .062, grow(OGEE, 1.0), MA, (0, -D / 2)); m.box((0, -D / 2, H + .0010), (W - .16, D - .20, .003), 'LeatherOxblood', .0008); m.add(_flat_loop(W - .20, D - .24, .006, 'GoldLeaf'), T((0, -D / 2, H + .0031)))
    m.box((0, -D / 2, H - .066), (W - .05, D - .08, .070), MA, .003)
    for s in (-1, 1):
        cx = s * (W / 2 - .265); w = .45; m.box((cx, -D / 2, .39), (w, D - .12, .62), MA, .004); m.box((cx, -D / 2, .045), (w + .03, D - .09, .09), MA, .006); ring4(m, w, D - .12, .09, grow(OGEE, .8), MA, (cx, -D / 2))
        yy = -D + .060; panel(m, (cx, yy, .40), .33, .50, MA, face=FL); [m.leg((cx + q * .195, yy - .002, .10), .60, MA, .022, 'reeded', 14) for q in (-1, 1)]; panel(m, (s * (W / 2 - .040), -D / 2, .40), .62, .50, MA, R(90 * s), face=FL)
        for z in (.60, .44, .25): h = .13 if z > .3 else .20; panel(m, (cx, -.060, z), .36, h, MA, R(180), .012, .010, face=FL); [m.tube([(cx + q, -.045, z + .005), (cx + q, -.026, z), (cx + q * .3, -.022, z - .012)], .004, BR, 6) for q in (-.05, .05)]
        for z in (.60, .44, .25): m.lathe([(0, 0), (.012, 0), (.010, .004), (0, .005)], BR, 10, M=T((cx, -.050, z + .012)) @ R(-90, 'X'))
    # the hollow behind the front: dark, lined, a floor for the model
    m.box((0, -D / 2 - .01, .105), (.86, D - .16, .02), 'WalnutDark', 0); m.box((0, -.44, .40), (.86, .02, .60), 'WalnutDark', 0)
    for s in (-1, 1): m.box((s * .428, -.62, .40), (.012, .40, .60), 'WalnutDark', 0)
    m.box((0, -D + .075, .070), (.86, .05, .06), MA, .003)
    f = Mesh(); f.box((0, .012, .300), (.846, .024, .600), MA, .003); 
    for s in (-1, 1): panel(f, (s * .315, .0, .30), .17, .50, MA, face=FL)
    panel(f, (0, 0, .30), .42, .50, MA, face=FL); seal(f, (0, -.008, .315), .150); f.box((0, -.0095, .110), (.050, .005, .070), 'Silver', .002); f.lathe([(.0075, 0), (.0075, .0015), (0, .0015)], 'Charcoal', 12, M=T((0, -.0120, .118)) @ R(90, 'X')); f.box((0, -.0126, .100), (.006, .0015, .026), 'Charcoal', 0); k.part('Front', f, (0, -D + .052, .105))
    h = Mesh(); house(h); k.part('House', h, (0, -D + .28, .225))
    for i in range(3): s = Mesh(); s.box((0, 0, .001), (.062, .018, .006), BR, .0015); s.box((0, 0, .0038), (.046, .006, .002), 'Charcoal', 0); k.part(f'Slot{i + 1}', s, (-.075 + .075 * i, .0 if i != 1 else -.0, .163), 'House')
    k.save()
def _flat_loop(w, d, t, m):
    g = Mesh(); a, b = w / 2, d / 2; O = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0)]; I = [(-a + t, -b + t, 0), (a - t, -b + t, 0), (a - t, b - t, 0), (-a + t, b - t, 0)]
    for i in range(4): q = [O[i], O[(i + 1) % 4], I[(i + 1) % 4], I[i]]; g.quad(q, [(p[0], p[1]) for p in q], m)
    return g
@prop
def Quest_Brazier():
    k = Q('Quest_Brazier', 'Metal'); m = k.m; I = 'Iron'
    m.lathe([(0, .70), (.07, .70), (.17, .725), (.265, .79), (.305, .86), (.325, .865), (.325, .885), (.295, .885), (.255, .81), (.16, .752), (0, .735)], I, 28)
    for i in range(16): a = 360 * i / 16; m.add(_box((.030, .014, .040), I, .003), R(a) @ T((0, -.322, .905)))
    for i in range(3):
        a = R(120 * i + 60); P = [a @ Vector((0, p[0], p[1])) for p in bez([(-.27, .82), (-.40, .72), (-.10, .45), (-.16, .22), (-.34, .10)], 14)]; m.tube(P, [.020 - .004 * math.sin(math.pi * j / 14) for j in range(15)], I, 9); m.add(_tube([(0, -.34, .10), (0, -.375, .055), (0, -.385, .02)], [.022, .026, .018], I, 9), a)
        for q in (-1, 0, 1): m.add(_tube([(q * .012, -.38, .035), (q * .022, -.42, .022), (q * .024, -.435, .004)], [.013, .010, .003], I, 7), a)
        m.lathe([(0, 0), (.032, .004), (.026, .014), (.012, .018), (0, .026)], 'Bronze', 12, M=a @ T((0, -.312, .82)) @ R(90, 'X')); m.add(_tube([(0, -.335 - .034 * math.sin(t), .775 - .034 * math.cos(t) + .02) for t in [TAU * j / 12 for j in range(12)]], .005, 'Bronze', 6), a)
    m.lathe([(.175, .215), (.190, .213), (.190, .233), (.175, .235), (.175, .215)], I, 28); m.lathe([(0, .30), (.02, .31), (.014, .34), (.03, .40), (.014, .46), (.016, .66), (.06, .70)], I, 12); random.seed(3)
    for i in range(44): a, r = random.uniform(0, TAU), .24 * random.random() ** .6; g = Mesh(); g.box((0, 0, 0), [random.uniform(.03, .07) for _ in range(3)], 'GlowEmber' if i % 6 == 0 else 'Charcoal', .006); m.add(g, T((r * math.cos(a), r * math.sin(a), .80 + .055 * (1 - r / .24) + random.uniform(0, .03))) @ R(random.uniform(0, 360)) @ R(random.uniform(0, 90), 'X'))
    for i in range(4): m.add(_log(.34, .026), T((0, 0, .90 + .02 * i)) @ R(47 * i + 10) @ R(random.uniform(-14, 14), 'Y'))
    k.part('Bowl', None, (0, 0, .90)); k.save()
def _log(L, r):
    g = Mesh(); n = 7; g.tube([(L * (i / n - .5), .006 * math.sin(i * 2.1), .005 * math.cos(i * 1.7)) for i in range(n + 1)], [r * (1 + .14 * math.sin(i * 3.1)) for i in range(n + 1)], 'Charcoal', 8); return g
@prop
def Quest_Oathstone():
    """Two steps, a drum with thirteen pillars, on top a ring cut into the stone where the lantern stands. Origin: middle, floor."""
    k = Q('Quest_Oathstone', 'Concrete'); m = k.m; St = 'StoneGrey'; oct = lambda r: [(r * math.cos(math.radians(45 * i + 22.5)), r * math.sin(math.radians(45 * i + 22.5))) for i in range(8)]
    m.plate(oct(1.02), 0, .09, St, bevel=.012); m.plate(oct(.84), .088, .18, St, bevel=.012); m.lathe([(.56, 0), (.56, .05), (.53, .075), (.49, .09), (.47, .11), (.45, .115), (.45, .60), (.47, .605), (.49, .63), (.53, .65), (.57, .69), (.57, .755), (.555, .77)], St, 40, (0, 0, .18))
    for i in range(13):
        a = R(360 * i / 13); m.add(_pillar(St), a @ T((0, -.462, .295))); g = Mesh(); r = .030; o = [(math.sin(math.pi * j / 5) * (r if j % 2 == 0 else r * .42), math.cos(math.pi * j / 5) * (r if j % 2 == 0 else r * .42)) for j in range(10)][::-1]; g.plate(o, 0, .010, 'Bronze'); m.add(g, R(360 * (i + .5) / 13) @ T((0, -.568, .905)) @ R(90, 'X'))
    z = .95; m.lathe([(.555, z), (.49, z), (.485, z - .012), (.455, z - .012), (.45, z), (.40, z), (.397, z - .014), (.355, z - .014), (.352, z), (.13, z), (.125, z - .02), (.0, z - .02)], St, 52); m.lathe([(.483, z - .010), (.457, z - .010)], 'GoldLeaf', 52)
    for i in range(13): g = Mesh(); r = .021; g.plate([(math.sin(math.pi * j / 5) * (r if j % 2 == 0 else r * .42), math.cos(math.pi * j / 5) * (r if j % 2 == 0 else r * .42)) for j in range(10)][::-1], 0, .005, 'Bronze'); m.add(g, R(360 * i / 13) @ T((0, .376, z - .0145)))
    # the key of the seal, inlaid
    m.add(_box((.012, .16, .004), 'Bronze', .001), T((-.24, 0, z + .0005))); m.add(_box((.040, .012, .004), 'Bronze', .001), T((-.224, -.07, z + .0005))); m.add(_box((.030, .012, .004), 'Bronze', .001), T((-.228, -.045, z + .0005))); m.lathe([(.022, 0), (.034, 0), (.034, .003), (.022, .003)], 'Bronze', 20, (-.24, .108, z)); 
    for i in range(3): m.tube([Vector(p) for p in ((.30, .02 - i * .012, z - .001), (.36, .10 - i * .01, z + .0004), (.47, .13, z + .0004))], .0022, 'Charcoal', 4)
    k.part('Rest', None, (0, 0, z - .018)); k.part('Ring', None, (0, 0, z + .004)); k.save()
def _pillar(m):
    g = Mesh(); g.box((0, 0, .012), (.056, .056, .024), m, .003); g.lathe([(.024, .024), (.026, .03), (.019, .045), (.017, .33), (.019, .345), (.027, .36), (.027, .37)], m, 12); g.box((0, 0, .382), (.056, .056, .024), m, .003); return g
@prop
def Quest_Valve():
    k = Q('Quest_Valve', 'Metal'); m = k.m; I, B = 'Iron', 'Bronze'
    m.lathe([(0, 0), (.21, 0), (.21, .022), (.13, .030), (.105, .045), (.095, .08), (.092, .50), (.115, .52), (.115, .55), (.092, .565), (.105, .62), (.128, .69), (.128, .76), (.100, .82), (.060, .84), (.060, .865), (.030, .875), (0, .875)], I, 24); [m.add(_hex(.020, .018, B), R(60 * i) @ T((0, -.168, .022))) for i in range(6)]; [m.add(_hex(.011, .010, B), R(45 * i) @ T((0, -.104, .55))) for i in range(8)]
    m.cyl((0, 0, .87), (0, 0, .945), .014, 'Silver', 12); m.lathe([(.060, 0), (.072, .0), (.072, .02), (.050, .03)], I, 18, M=T((0, -.09, .70)) @ R(90, 'X')); m.tube([(0, -.10, .70), (0, -.17, .70), (0, -.225, .685), (0, -.245, .640), (0, -.248, .60)], [.052, .050, .048, .046, .050], I, 14, caps=False); m.lathe([(.050, 0), (.058, 0), (.058, -.02), (.044, -.02), (.044, .0)][::-1], B, 18, (0, -.248, .60)); m.lathe([(.044, 0), (0, 0)][::1], 'Charcoal', 14, (0, -.248, .612), M=R(180, 'X'))
    disc(m, (0, -.1265, .715), .001, B); m.lathe([(.045, 0), (.052, 0), (.054, .012), (.046, .022), (.040, .020)], B, 20, M=T((.105, 0, .70)) @ R(90, 'Y')); m.add(_gauge(), T((.128, 0, .70)) @ R(90)); w = Mesh(); red = 'EnamelRed'; w.tube([(.185 * math.cos(a), .185 * math.sin(a), 0) for a in [TAU * i / 28 for i in range(28)]], .0155, red, 9, closed=True); w.lathe([(0, -.02), (.034, -.02), (.036, .012), (.022, .020), (0, .020)], red, 16)
    for i in range(5): a = TAU * i / 5; w.tube([(.03 * math.cos(a), .03 * math.sin(a), 0), (.10 * math.cos(a + .10), .10 * math.sin(a + .10), -.012), (.178 * math.cos(a), .178 * math.sin(a), 0)], .0105, red, 8)
    w.add(_hex(.014, .016, B), T((0, 0, .020))); k.part('Wheel', w, (0, 0, .955)); k.part('Spout', None, (0, -.248, .585))
    random.seed(8)
    for i in range(7): a = random.uniform(-1.2, 1.2); L = random.uniform(.04, .13); m.lathe([(0, -L), (.004, -L * .6), (.008, 0)], 'Ice', 6, (.05 * math.sin(a), -.248 - .05 * math.cos(a), .582))
    k.save()
def _hex(r, h, m): g = Mesh(); g.lathe([(r, 0), (r, h * .8), (r * .8, h), (0, h)], m, 6, smooth=False); return g
def _gauge(): g = Mesh(); disc(g, (0, -.020, 0), .042, 'Enamel', n=20); g.box((.010, -.0215, .010), (.004, .001, .044), 'EnamelRed', 0, R(45, 'Y')) if False else g.add(_box((.004, .001, .044), 'EnamelRed', 0), T((.010, -.0215, .010)) @ R(45, 'Y')); return g
@prop
def Quest_Standard():
    """Pole of 2.6 m rammed into the ground, a torn cloth hanging from a cross bar, burning along its lower edge. The fire itself is the game's."""
    k = Q('Quest_Standard'); m = k.m; random.seed(2); m.tube([(0, 0, 0), (.006, 0, 1.3), (0, 0, 2.56)], [.026, .024, .020], 'WalnutDark', 10); m.lathe([(0, 0), (.028, 0), (.028, .05), (.018, .07), (.03, .10), (.012, .13), (.010, .15), (.030, .20), (.012, .27), (0, .32)], 'Bronze', 12, (0, 0, 2.54)); m.tube([(-.44, -.03, 2.42), (.44, -.03, 2.42)], .013, 'WalnutDark', 8); [m.ball((s * .45, -.03, 2.42), .025, 'Bronze', 10, 7) for s in (-1, 1)]; m.tube([(.03 * math.cos(t * 2.4), .03 * math.sin(t * 2.4) - .012, 2.38 + .008 * t) for t in range(11)], .006, 'LinenGrey', 5)
    for s in (-1, 1): m.tube(bez([(s * .43, -.03, 2.42), (s * .2, -.03, 2.60), (0, -.02, 2.60)], 6), .005, 'GoldLeaf', 5)
    low = [random.uniform(0, .20) + (.22 if i in (3, 4, 9) else 0) for i in range(15)]
    def f(u, v): x = (u - .5) * .80; e = low[min(14, int(u * 14))] * (1 - v); return (x * (1 - .06 * (1 - v)), -.045 - .045 * math.sin(u * 17 + (1 - v) * 1.5) * (1 - v) ** .6 - .02 * math.sin(u * 7), 2.415 - (1 - v) * 1.45 + e)
    def add(mat, v0, v1, off): m.cloth(lambda u, v: Vector(f(u, v0 + (v1 - v0) * v)) + Vector((0, off, 0)), 28, 8 if v1 - v0 > .3 else 3, mat, (.8, 1.45 * (v1 - v0)), True, .003)
    add('VelvetRed', .24, 1, 0); add('Charcoal', .06, .24, 0); add('GlowEmber', 0, .06, 0); seal(m, (0, -.100, 1.97), .17, rim='GoldLeaf')
    for i in range(9): a = TAU * i / 9; m.add(_clod(random), T((.09 * math.cos(a), .09 * math.sin(a), .012)))
    k.save()
def _clod(r): g = Mesh(); g.ball((0, 0, 0), r.uniform(.03, .055), 'FrozenSoil', 7, 5, (1, .8, .6)); return g
@prop
def Quest_Lever():
    """On the wall at 1.2 m, origin = its middle on the wall. Mover: arm along +Z, at rest tipped 50 degrees up, thrown 100 degrees down."""
    k = Q('Quest_Lever', 'Metal'); m = k.m; G = 'SteelGrey'; m.box((0, -.012, 0), (.36, .024, .56), 'Iron', .004); m.box((0, -.060, -.01), (.28, .085, .42), G, .010); [screw(m, (x * .155, -.024, z * .245), .011, 'Bronze') for x in (-1, 1) for z in (-1, 1)]; m.box((0, -.1045, -.01), (.200, .006, .34), 'Iron', .002); m.box((0, -.1085, -.01), (.046, .003, .30), 'Charcoal', 0); [m.box((s * .034, -.118, 0), (.018, .034, .12), G, .003) for s in (-1, 1)]; m.cyl((-.052, -.130, 0), (.052, -.130, 0), .013, 'Bronze', 12)
    for i in range(6): m.box((s_ := -.075 + .030 * i, -.1082, .168), (.016, .003, .030), 'PaintYellow' if i % 2 == 0 else 'Charcoal', 0, None)
    m.lathe([(.040, 0), (.046, 0), (.046, .02), (.032, .035), (.032, .055)], G, 18, M=T((0, -.03, .28)) @ R(90, 'X')); m.tube([(0, -.05, -.22), (0, -.05, -.40), (0, -.045, -.70)], .020, 'Iron', 10); m.lathe([(.028, 0), (.028, .03)], 'Bronze', 12, (0, -.05, -.245)); [m.box((0, -.034, z), (.070, .060, .016), 'Iron', .002) for z in (-.42, -.64)]
    a = Mesh(); a.tube([(0, 0, 0), (0, -.10, 0), (0, -.215, 0)], [.017, .015, .015], 'Chrome', 10); a.lathe([(0, -.022), (.024, -.022), (.024, .022), (0, .022)], G, 16, M=R(90, 'Y')); a.lathe([(.013, -.080), (.021, -.076), (.024, -.04), (.021, 0), (.024, .04), (.021, .076), (.013, .080), (0, .080)][::1], 'EnamelRed', 14, M=T((0, -.225, 0)) @ R(90, 'Y')); a.lathe([(0, -.080), (.013, -.080)], 'EnamelRed', 14, M=T((0, -.225, 0)) @ R(90, 'Y')); k.part('Mover', a, (0, -.130, 0), euler=(-50, 0, 0)); k.save()
@prop
def Quest_Feather():
    """Bronze, 30 cm, hangs from its quill down -Y."""
    k = Q('Quest_Feather', 'Metal', sharp=30); m = k.m; B = 'Bronze'; n = 26; ax = lambda t: Vector((.030 * math.sin(t * 2.2) * t, -.020 * math.sin(t * math.pi), -.30 * t)); m.tube([ax(i / 14) for i in range(15)], [.0042 * (1 - .85 * i / 14) for i in range(15)], BR, 7)
    for s in (-1, 1):
        for i in range(n):
            t = .22 + .76 * i / (n - 1); L = .046 * math.sin(math.pi * min(1, (t - .16) / .84) ** .62) ** .7 + .006; a = 34 + 14 * (1 - t); g = Mesh(); w = .0068; d = Vector((s * math.sin(math.radians(a)), 0, -math.cos(math.radians(a)))); q = Vector((d.z, 0, -d.x)) * w; p = ax(t); e = p + d * L + Vector((0, .004, 0)); mid = p + d * L * .55 + Vector((0, -.004, 0)); P = [p - q, p + q, mid + q, mid - q]
            for A in ([p - q, p + q, mid + q * .9, mid - q * .9], [mid - q * .9, mid + q * .9, e]):
                A = [Vector((v.x, v.y - .0006 * (i % 2), v.z)) for v in A]; no = (A[1] - A[0]).cross(A[2] - A[0]); A = A if no.y < 0 else A[::-1]; uv = [(v.x, v.z) for v in A]; m.quad(A, uv, B); m.quad([v + Vector((0, .0018, 0)) for v in A[::-1]], uv[::-1], B)
    for i in range(5): a = R((i - 2) * 40, 'Z'); feather(m, T(ax(.17)) @ a, .035, .012, B, .3, True, 3)
    k.save()
@prop
def Quest_Key():
    k = Q('Quest_Key', 'Metal'); m = k.m; S_ = 'Silver'; m.cyl((0, 0, .008), (.12, 0, .008), .0052, S_, 12); m.tube([(-.020 + .020 * math.cos(a), .020 * math.sin(a), .008) for a in [TAU * i / 20 for i in range(20)]], .0040, S_, 8, closed=True)
    for a in range(0, 360, 90): m.ball((-.020 + .020 * math.cos(math.radians(a)), .020 * math.sin(math.radians(a)), .008), .0062, S_, 8, 6)
    [m.lathe([(.0052, -.003), (.0085, 0), (.0052, .003)], S_, 12, M=T((x, 0, .008)) @ R(90, 'Y')) for x in (.006, .018, .084)]; m.box((.104, .013, .008), (.024, .022, .0036), S_, .0006); m.box((.095, .026, .008), (.006, .008, .0036), S_, .0004); m.box((.113, .026, .008), (.006, .008, .0036), S_, .0004)
    m.tube(bez([(-.040, 0, .008), (-.060, .006, .004), (-.070, -.02, .004), (-.082, -.018, .002)], 8), .0010, 'LinenWhite', 5); g = Mesh(); g.plate([(-.045, -.020), (.036, -.020), (.046, -.010), (.046, .010), (.036, .020), (-.045, .020)], 0, .0012, 'PaperOld'); m.add(g, T((-.122, -.022, .0005)) @ R(12)); k.save()
if __name__ == '__main__': main()
