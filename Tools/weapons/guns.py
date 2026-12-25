"""What to make from each raw model. Frames are the author's (30 fps). Points are metres in the gun's own space, Blender axes: +X left, -Y muzzle, +Z up, origin near the grip.
  cam    hip camera: x, y, z, pitch down, yaw toward the gun
  sight  centre of the rear sight or optic; front = point the eye lines it up with (tip of the front post), omit for optics
  own    slot and gun part that disappears when an attachment takes its place
  lens   material of the glass and kind of sight; or kind, radius and middle, where the glass is only painted on the tube
  clips  name -> function(take) returning a Clip;  moments: clip -> {name: source frame, or a tuple of them}"""

import numpy as np
import arms, hands, rig, takes

SLEEVES = 'a8cdd6c2e936484aaf67e1786c8320d9'              # the p9 has the arms everyone wears
def sleeves(r): arms.transplant(r, SLEEVES)
def gun(**k): return k

def shown(clip, magazine, hand, lift, about=(0, -0.02, 0.01), later=0):
    """A magazine change the player can watch: the hand takes the magazine a higher way to the pouch and back, out of the picture only for a moment, and the gun is held up and leaned over meanwhile.
    Both come on top of the author's motion, see Clip.carry. later: frames between the change the keys were made for and this one."""
    move = lambda keys: {f + later: v for f, v in keys.items()}
    return clip.carry(move(hand), ['L_arm', magazine], about=magazine).carry(move(lift), about=about)

def bore(old, new, outer, back):
    """Thin walls for a dot sight, so that the housing takes little of the view: its tube grows from radius old to new, the outside stays. Everything in between moves in order, so nothing crosses.
    back = metres the glass moves toward the eye, to just inside the rear edge."""
    def prepare(r):
        part = {m.name: m for m in r.meshes}; tube, glass = part['gun_scope'], part['gun_lens']; lo, hi = glass.co.min(0), glass.co.max(0); c = (lo + hi) / 2; along = np.array([0., 1, 0])
        d = (tube.co - c) * (1, 0, 1); q = np.linalg.norm(d, axis=1); out = d / np.maximum(q, 1e-9)[:, None]; inside, near = q < old, q < outer
        to = np.where(inside, q * new / old, new + (q - old) * (outer - new) / (outer - old)); slope = np.where(inside, new / old, (outer - new) / (outer - old))
        n, u, k = tube.nor, out[tube.tris], near[tube.tris][..., None]; t = np.cross(along, u); part_of = lambda v: (n * v).sum(-1, keepdims=True)      # normals lean with the surface
        turned = u * part_of(u) / slope[tube.tris][..., None] + t * part_of(t) * (q / np.maximum(to, 1e-9))[tube.tris][..., None] + along * part_of(along)
        tube.nor = np.where(k, turned / (np.linalg.norm(turned, axis=-1, keepdims=True) + 1e-12), n); tube.co = np.where(near[:, None], tube.co + out * (to - q)[:, None], tube.co)
        glass.co = c + (glass.co - c) * (new + 0.0004) / ((hi[2] - lo[2]) / 2) + along * back      # its edge sits in the wall
    return prepare

def swung(t, keys, left=None, far=1):
    """The gun put away or brought up from the pose it is held in, the right hand always on it. Keys as for Clip.carry, but 0 to 1 of the time the weapon takes for it. left: the way of the left arm on top of that. far: share of the way; a short gun has left the picture sooner, and it must not be gone long before the next one comes."""
    keys = {u: tuple(x * far for x in v[:3]) + tuple(v[3:]) for u, v in keys.items()}; c = t.hold(0, 40); c.src = np.linspace(0, 1, 41); c = c.carry(left, ['L_arm']) if left else c; return c.carry(keys, about=(0, -0.02, 0.01))
# A rifle turns over on its side and goes down to the hip. It comes up muzzle first, a touch too far, and drops level into the left hand.
RIFLE_AWAY = {0: (0,) * 6, .13: (.3, .5, .2, -1.5, .5, -3), .66: (5, -5, -3, 6, -10, -28), 1.06: (12, -25, -8, 13, -22, -50)}
RIFLE_UP = {-.12: (9, -41, -9, -24, -14, -22), .5: (.5, -1.7, -.3, -6, -1, -4), .66: (0, .35, .3, 1.5, 0, 1.2), .82: (0, -.12, 0, -.4, 0, -.3), 1: (0,) * 6}
RIFLE_LEFT = {0: (-5, -13, -7, 0, 0, 0), .3: (-4, -9, -5, 0, 0, 0), .64: (0,) * 6}
# A pistol goes into the holster at the right hip and comes out of it with a turn of the wrist.
PISTOL_AWAY = {0: (0,) * 6, .14: (0, .5, .3, -3, 0, -3), .66: (2.6, -3.4, -2.4, 8, 3, 23), 1.05: (9, -17, -10, 26, 8, 48)}
PISTOL_UP = {-.3: (9, -18, -9, 15, 10, 78), .18: (3.4, -5.8, -3.2, 6, 4, 41), .52: (.6, -.9, -.3, 1, 1, 14), .7: (0, .35, .4, -2.5, 0, -4), .85: (0, -.1, 0, .6, 0, 1), 1: (0,) * 6}

def fastest(*more): return (('L_wrist', (0, 0, 0)), ('L_point3', (0, 0, 0)), ('gun_base', (0.2, -0.2, 0.08))) + more                  # what the eye follows in a reload; the gun beside its barrel, or a roll would not count

G = {}

REST = (0,) * 6
CARBINE = dict(magazine='gun_clip',
    hand={24: REST, 28: (-3, 11, 1, 0, 0, -14), 31.5: (-4, 12, 5, 0, 0, -14), 35.5: (-3, 12, 1, 0, 0, -14), 41: REST},
    lift={9: REST, 18: (-2.5, 3.5, 0, -3, 0, -12), 45: (-2.5, 3.5, 0, -3, 0, -12), 55: (-1, .5, 0, -1, 0, -5), 68: REST})
G['carbine'] = gun(own=('Sight', 'gun_scope'), uid='62977bb4c53047a185b9f3a0cdf56b87', prepare=bore(0.0104, 0.0128, 0.0153, 0.0185), cam=(0.105, 0.185, 0.243, 0, 4.5), skin='carbine', lens=('lens', 'reddot'),
    sight=(0, -0.0385, 0.1858), muzzle_part='gun_base', eject=(-0.014, -0.115, 0.128), bolt='gun_bolt', drop=(),
    clips=dict(
        Idle=lambda t: t.idle(178, 204, 3.2, 0.35),
        Fire=lambda t: t.cut(0.5, 7),
        FireLast=lambda t: t.cut(0.5, 7).lock(['gun_bolt', 'gun_boltcatch'], 2),
        IdleEmpty=lambda t: t.idle(178, 204, 3.2, 0.35).lock(['gun_bolt', 'gun_boltcatch'], 2),
        Reload=lambda t: shown(t.cut(9, 47), **CARBINE).then(shown(t.cut(60, 68), **CARBINE), 11).lock(['gun_bolt', 'gun_boltcatch', 'gun_release'], 0).soften(1.6),
        ReloadEmpty=lambda t: shown(t.cut(9, 68).lock(['gun_bolt', 'gun_boltcatch'], 30, until=53), **CARBINE).soften(1.6),
        Draw=lambda t: swung(t, RIFLE_UP, RIFLE_LEFT),
        Holster=lambda t: swung(t, RIFLE_AWAY, far=.6),
        Melee=lambda t: t.cut(205, 222),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(150, 177), 16).soften(1.6)),
    moments=dict(Reload=dict(magout=23, magin=44), ReloadEmpty=dict(magout=23, magin=44, bolt=54), Inspect=dict(bolt=158)))

G['longbow'] = gun(action=('gun_bolt', 'gun_boltback'), uid='eae1ba5b43ae4bc89b0647fb5d8a2d27', prepare=sleeves, cam=(0.105, 0.235, 0.215, 1, 4), skin='sniper', lens=('lens', 'scope'), drop=('gun_reticle', 'gun_scoperender'),
    sight=(0, 0.118, 0.1448), muzzle_part='gun_base', eject=(-0.02, -0.04, 0.085), bolt='gun_boltback',
    clips=dict(
        Idle=lambda t: t.idle(143, 165, 3.6, 0.6),
        Fire=lambda t: t.cut(0.5, 11),
        Rechamber=lambda t: t.cut(12, 60).soften(1.4),
        Reload=lambda t: t.cut(61, 115).soften(1.6),
        ReloadEmpty=lambda t: t.cut(61, 115).then(t.cut(12, 60)).soften(1.6),
        Draw=lambda t: t.eased(127, 116, 0.5),
        Holster=lambda t: t.cut(116, 127),
        Melee=lambda t: t.cut(166, 195),
        Inspect=lambda t: t.cut(116, 119).then(t.cut(130, 142), 14).soften(1.6)),
    moments=dict(Rechamber=dict(bolt=22), Reload=dict(magout=74, magin=97), ReloadEmpty=dict(magout=74, magin=97, bolt=22)))

G['p9'] = gun(own=('Muzzle', 'gun_muzzlebreak'), muzzle=(0, -0.361, 0.122), one_hand=True, uid='a8cdd6c2e936484aaf67e1786c8320d9', cam=(0.085, 0.215, 0.215, 1, 5), skin='Mat_0', drop=(),
    sight=(0, -0.095, 0.1454), front=(0, -0.285, 0.1454), muzzle_part='gun_base', eject=(-0.012, -0.17, 0.13), bolt='gun_slide',
    clips=dict(
        Idle=lambda t: t.idle(178, 204, 3.2, 0.7),
        Fire=lambda t: t.cut(225.5, 234),
        FireLast=lambda t: t.cut(0.5, 9),
        IdleEmpty=lambda t: t.idle(178, 204, 3.2, 0.7).lock(['gun_slide', 'gun_lid', 'gun_slidecatch'], 9),
        Reload=lambda t: t.cut(65, 99).then(t.cut(55, 64), 12).lock(['gun_bullet'], 0, start=0, until=64).lock(['gun_slide', 'gun_lid', 'gun_slidecatch'], 0).soften(1.4),              # a round is still in the chamber: the slide has no reason to move
        ReloadEmpty=lambda t: t.cut(9, 64).soften(1.4),
        Draw=lambda t: swung(t, PISTOL_UP, far=.7),
        Holster=lambda t: swung(t, PISTOL_AWAY, far=.55),
        Melee=lambda t: t.cut(205, 224),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(148, 177), 14).soften(1.4)),
    moments=dict(Reload=dict(magout=73, magin=97), ReloadEmpty=dict(magout=17, magin=41, bolt=50), Inspect=dict(bolt=155)))

G['ak'] = gun(uid='b0b1bae40337449189483f6187cf7af7', cam=(0.105, 0.185, 0.232, 0, 4.5), skin='ak74', drop=(),
    sight=(0, -0.195, 0.1588), front=(0, -0.55, 0.1588), muzzle_part='gun_base', eject=(-0.02, -0.15, 0.13), bolt='gun_bolt',
    clips=dict(
        Idle=lambda t: t.idle(199, 221, 3.2, 0.6),
        Fire=lambda t: t.cut(0.5, 8),
        Reload=lambda t: t.cut(98, 152).soften(1.6),
        ReloadEmpty=lambda t: t.cut(8, 97).soften(1.6),
        Draw=lambda t: t.eased(163, 153, 0.45).early(6),
        Holster=lambda t: t.cut(153, 163),
        Melee=lambda t: t.cut(222, 243),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(171, 198), 16).soften(1.6)),
    moments=dict(Reload=dict(magout=113, magin=138), ReloadEmpty=dict(magout=23, magin=48, bolt=70), Inspect=dict(bolt=177)))

G['smg45'] = gun(uid='ea3dad7478624495a5a46f40127b0579', cam=(0.10, 0.165, 0.245, 0, 4.5), skin='smg45', drop=(),
    sight=(0, -0.065, 0.1755), front=(0, -0.37, 0.1769), muzzle_part='gun_base', eject=(-0.015, -0.19, 0.118), bolt='gun_bolt',
    clips=dict(
        Idle=lambda t: t.idle(186, 214, 3.2, 0.6),
        Fire=lambda t: t.cut(0.5, 7),
        Reload=lambda t: t.cut(81, 129).soften(1.6),
        ReloadEmpty=lambda t: t.cut(8, 81).soften(1.6),
        Draw=lambda t: t.eased(140, 130, 0.4).early(7),
        Holster=lambda t: t.cut(130, 140),
        Melee=lambda t: t.cut(215, 234),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(146, 177), 16).soften(1.6)),
    moments=dict(Reload=dict(magout=94, magin=112), ReloadEmpty=dict(magout=21, magin=39, bolt=57), Inspect=dict(bolt=148)))

G['smg9'] = gun(own=('Sight', 'gun_scope'), uid='e77e2cd81dc048b998fd4652da644eb0', prepare=bore(0.0074, 0.0107, 0.0134, 0.0125), cam=(0.095, 0.165, 0.225, 0, 4.5), skin='smg9', lens=('lens2', 'reddot'), drop=(),
    sight=(0, -0.037, 0.1573), muzzle_part='gun_base', eject=(-0.014, -0.185, 0.11), bolt='gun_bolt',
    clips=dict(
        Idle=lambda t: t.idle(178, 204, 3.2, 0.6),
        Fire=lambda t: t.cut(0.5, 6),
        Reload=lambda t: t.cut(78, 131).soften(1.6),
        ReloadEmpty=lambda t: t.cut(6, 77).soften(1.6),
        Draw=lambda t: t.eased(142, 132, 0.38),
        Holster=lambda t: t.cut(132, 142),
        Melee=lambda t: t.cut(205, 221),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(149, 177), 16).soften(1.6)),
    moments=dict(Reload=dict(magout=91, magin=114), ReloadEmpty=dict(magout=19, magin=42, bolt=60), Inspect=dict(bolt=157)))

def warden_reload(t, empty):
    """Bolt up and back, the old magazine out and looked at, a new one from below, seated and tapped home, bolt forward and down. Two channels of the author's take at once: his magazine change (frames 49 to 97, left hand and gun) and his bolt (10 to 48, right hand).
    Written on the clock of the shorter reload; the empty one takes longer over the case that flies out and the look into the magazine."""
    slow = (0, .44, .76, .95, 1.26, 1.67, 1.92, 2.15, 2.5), (0, .56, .98, 1.22, 1.72, 2.22, 2.52, 2.81, 3.25); T = lambda x: float(np.interp(x, *slow)) if empty else x; on = lambda keys: {T(x): v for x, v in keys.items()}; run = lambda keys: t.timed({T(x) - T(min(keys)): f for x, f in keys.items()})
    left = run({0: 49, .36: 50.5, .68: 61.5, .75: 62.6, .93: 66.6, 1.26: 66.9, 1.38: 70.5, 1.44: 72.5, 1.59: 78.4, 1.70: 82, 1.98: 84, 2.5: 97})
    bolt = run({0: 10, .16: 18, .23: 20, .33: 24, .43: 26, .50: 28}).then(run({.50: 42.5, .66: 46, .76: 48}), 11).then(run({.76: 48, 1.80: 48})).then(run({1.80: 30.5, 2.03: 31.5}), 13).then(run({2.03: 31.5, 2.14: 36, 2.24: 40, 2.30: 42.5, 2.40: 46, 2.5: 48}))
    n = min(len(left), len(bolt)); c, b = (takes.Clip(t, x.p[:n], x.q[:n], x.src[:n]) for x in (left, bolt)); k = np.arange(n) / 60; open_ = t.at(np.array([28.])); back = (k > T(.46)) & (k < T(2.03))      # it stays open meanwhile
    for part in ('gun_bolt', 'gun_boltrear'): i = t.index[part]; b.p[back, i], b.q[back, i] = open_.p[0, i], open_.q[0, i]
    c = c.graft(b, 'R_arm', 'gun_base', ('gun_bolt', 'gun_boltrear'), on({0: 1, .76: 1, .92: 0, 1.68: 0, 1.80: 1, 2.5: 1})).soften(1.2)
    if empty: i = t.index['gun_bullet']; c.p[k < T(1.43), i, 2] -= .03                                                                                                                                         # nothing left to see in the old one
    c.carry(on({.90: REST, 1.05: (-.6, 6, .2, -36, 0, 20), 1.14: (-1, 5.5, .3, -42, 6, 26), 1.24: (-.6, 6, 0, -34, -4, 16), 1.41: (-3, 5, 0, 0, 0, -20), 1.50: (-2, 5, 1, -12, 0, 2), 1.60: REST}), ['L_arm', 'gun_clip'], about='gun_clip', clock=True)
    c.carry(on({1.62: REST, 1.68: (0, -.4, 0, 0, 0, 0), 1.915: (0, -.4, 0, 0, 0, 0), 1.935: REST}), ['gun_clip'], about='gun_clip', clock=True)                                                                 # not quite home until the tap
    c.carry(on({1.71: REST, 1.83: (-1, -5.5, -.5, 6, 0, 0), 1.92: (0, -.3, 0, 0, 0, 0), 1.97: (0, -.6, 0, 0, 0, 0), 2.06: REST}), ['L_arm'], about='L_wrist', clock=True)
    c.carry(on({0: REST, .22: (0, .6, 0, -1, 0, 0), .32: (.2, 1, -.2, -1.5, 0, 2.5), .44: (0, 1, -1.8, -3, 0, 1), .56: (-.8, 1.6, -.2, -2, 0, -4), .74: (-2, 2.5, 0, -3, 0, -12), .82: (-2, 2.1, 0, -2.4, 0, -13.5), 1.02: (-2, 2.5, 0, -3, 0, -12), 1.63: (-2, 2.4, 0, -3, 0, -12), 1.70: (-2, 3.2, 0, -4.2, 0, -11),
        1.83: (-2, 2.5, 0, -3, 0, -12), 1.94: (-1.9, 3.5, 0, -4.8, 0, -9), 2.04: (-1.2, 2, -.4, -3, 0, -4), 2.15: (-.6, 1.2, 1.2, -1, 0, 0), 2.24: (0, .5, .3, -.4, 0, 3), 2.36: (0, .3, 0, 0, 0, .6), 2.5: REST}), about=(0, -0.02, 0.01), clock=True)
    return c.mark(**{name: round(T(x), 3) for name, x in dict(boltup=.31, boltback=.43, magout=.78, magin=1.67, tap=1.92, bolthome=2.14, boltdown=2.23).items()})
G['warden'] = gun(action=('gun_bolt', 'gun_boltrear'), uid='b48999a250b2433da59f705c371a49b2', cam=(0.105, 0.20, 0.215, 1, 4.5), skin='sniper', lens=('lens', 'scope'), drop=('gun_silencer',),
    sight=(0, -0.029, 0.15), muzzle_part='gun_base', eject=(-0.015, -0.14, 0.085), bolt='gun_boltrear',
    clips=dict(
        Idle=lambda t: t.idle(149, 180, 3.6, 0.6),
        Fire=lambda t: t.cut(0.5, 9),
        Rechamber=lambda t: t.cut(10, 48).soften(1.4),
        Reload=lambda t: warden_reload(t, False),
        ReloadEmpty=lambda t: warden_reload(t, True),
        Draw=lambda t: t.eased(107, 98, 0.45),
        Holster=lambda t: t.cut(98, 107),
        Melee=lambda t: t.cut(181, 200),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(114, 147), 16).soften(1.6)),
    moments=dict(Rechamber=dict(bolt=22), Inspect=dict(bolt=120)))

REAPER = dict(magazine='gun_mag',
    hand={101: REST, 105: (-2, 9, 0, 0, 0, -20), 108: (-3, 12, 2, 0, 0, -25), 110.5: (-3, 9, 4, 0, 0, -20), 113: (-3, 12, 2, 0, 0, -20), 116: REST},
    lift={83: REST, 95: (-3, 6, 0, -2, 0, -14), 121: (-3, 6, 0, -2, 0, -14), 132: REST})
G['reaper'] = gun(uid='8f9b2ed393f7445995dbb02ff40d462f', cam=(0.115, 0.19, 0.285, 1, 4.5), skin='material', lens=('scope', 0.0157, (0, -0.0702, 0.2138)), drop=(),
    sight=(0, -0.018, 0.2138), muzzle_part='gun_base', eject=(-0.02, 0.06, 0.10), bolt='gun_bolt',
    clips=dict(
        Idle=lambda t: t.idle(176, 200, 3.6, 0.6),
        Fire=lambda t: t.cut(0.5, 11),
        Reload=lambda t: shown(t.cut(83, 132), **REAPER).soften(1.6),
        ReloadEmpty=lambda t: shown(t.cut(12, 82), **REAPER, later=-71).soften(1.6),
        Draw=lambda t: t.eased(143, 133, 0.55),
        Holster=lambda t: t.cut(133, 143),
        Melee=lambda t: t.cut(201, 217),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(148, 174), 16).soften(1.6)),
    moments=dict(Reload=dict(magout=99, magin=117), ReloadEmpty=dict(magout=28, magin=46, bolt=64), Inspect=dict(bolt=156)))

PUMP = {13: REST, 17.5: (-.2, -.8, 0, -1, -2.5, 8), 20.3: (0, -1.6, -1.4, -2, -3.5, 11), 22: (0, -1.6, -.9, -1.5, -3.5, 11), 24.6: (0, -1.5, -.6, -1.5, -3, 10), 28: (0, -.5, .6, 0, -.8, 3), 30.5: REST, 34: REST}
# The author swings the shotgun back over the shoulder while he works the pump (10 cm back, 17 degrees over). Here it stays in the shoulder: it dips and leans over a little, a shove back when the pump comes, a shove forward when it is home.
PATCH = (0, -8, -4, 0, 0, 0)                                   # the hand goes down only as far as it must to leave the picture
def a_shell(t):
    """One shell for the shotgun. The author repeats these 26 frames without a hair's difference, so they loop without a seam. At both ends the hand is out of the picture: there the next shell gets into it."""
    return t.cut(48, 74).carry({48: PATCH, 53: REST, 66: REST, 74: PATCH}, ['L_arm']).pace(fastest()).soften(3, but=['gun_slug'], loop=True).held('gun_slug', 'L_point3', 53, 57)
G['spx'] = gun(action=('gun_pump',), uid='226237e0f49c4f69a9fc5a78df6a236c', cam=(0.105, 0.20, 0.225, 0, 4.5), skin='shotgun', drop=(),
    sight=(0, -0.24, 0.1525), front=(0, -0.645, 0.1519), muzzle_part='gun_base', eject=(-0.02, -0.17, 0.105), bolt='gun_pump',
    clips=dict(
        Idle=lambda t: t.idle(128, 159, 3.4, 0.6),
        Fire=lambda t: t.cut(0.5, 13).calm(0.2, 0.4, rest=0),
        Rechamber=lambda t: t.cut(13, 34).calm(0, 0).carry(PUMP).soften(1.0),
        ReloadStart=lambda t: t.cut(35, 47).carry({41: REST, 47: PATCH}, ['L_arm']).pace(fastest()).soften(3, but=['gun_slug']).into(a_shell(t).lock(['gun_slug'], 0), 10),
        ReloadLoop=a_shell,
        ReloadEnd=lambda t: a_shell(t).lock(['gun_slug'], 0).only(74, 74).then(t.cut(80, 88).carry({80: PATCH, 84: REST}, ['L_arm']), 6).pace(fastest()).soften(3, but=['gun_slug']),
        Draw=lambda t: t.eased(98, 89, 0.45),
        Holster=lambda t: t.cut(89, 98),
        Melee=lambda t: t.cut(160, 180),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(106, 127), 14).soften(1.4)),
    moments=dict(Rechamber=dict(bolt=19), ReloadLoop=dict(shell=56), Inspect=dict(bolt=111)))

G['sawnoff'] = gun(uid='806f8327bed34fc3b0e3911d01f0566d', cam=(0.095, 0.215, 0.155, 0, 4.5), skin='sawnoff', drop=(),
    sight=(0, -0.10, 0.0685), front=(0, -0.43, 0.0645), muzzle=(0, -0.43, 0.046), eject=(0, -0.11, 0.055), bolt='gun_front', muzzle_part='gun_front',
    clips=dict(
        Idle=lambda t: t.idle(221, 249, 3.2, 0.6),
        Fire=lambda t: t.cut(0.5, 13),
        Reload=lambda t: t.cut(14, 105).soften(1.6),
        ReloadEmpty=lambda t: t.cut(106, 193).soften(1.6),
        Draw=lambda t: t.eased(204, 194, 0.38),
        Holster=lambda t: t.cut(194, 204),
        Melee=lambda t: t.cut(251, 270),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(209, 219), 12).soften(1.6)),
    moments=dict(Reload=dict(bolt=(36, 96), magout=52, magin=80), ReloadEmpty=dict(bolt=(128, 184), magout=145, magin=166)))

ROUNDS = tuple(f'gun_bullet{k}' for k in range(10))
def belt(r):
    """A tenth round under the nine, so that one can always be on its way up inside the box while another leaves through the gun (Core/AmmoBelt.cs), and two of the ten are tracers: steel case, red tip. Among brass the eye can follow them into the gun.
    Their colours are borrowed from the same picture: the steel of the bolt, the red of a primer."""
    part = {m.name: m for m in r.meshes}; low, down = part['gun_bullet0'], np.array([0, 0, -.0139]); n = 'gun_bullet9'
    r.meshes.append(rig.Mesh(n, low.mat, low.co + down, low.tris, low.uv.copy(), low.nor, [(v, n, x) for v, _, x in low.weights])); r.bones.append(n); r.gun.append(n); r.parent[n] = r.parent['gun_bullet0']
    step = np.eye(4); step[:3, 3] = down; r.world[n] = r.world['gun_bullet0'] @ np.linalg.inv(r.world['gun_bullet0'][0]) @ step @ r.world['gun_bullet0'][0]; r.rest[n] = r.world[n][0].copy()
    steel, red = np.array([1330, 1207.]), np.array([1292, 2013.5])
    for m in [part['gun_bullet3'], part['gun_bullet8']]:
        px = m.uv * 2048; x, y = px.mean(1).T; inside = lambda x0, x1, y0, y1: (x > x0) & (x < x1) & (y > y0) & (y < y1)
        for island, to, size in ((inside(262, 344, 1960, 1987), steel, None), (inside(1814, 1900, 1759, 1794), steel, None), (inside(1279, 1305, 2000, 2028), steel, 20), (inside(1895, 1960, 1896, 1932), red, 5), (inside(1237, 1265, 1999, 2028), red, 5)):
            assert island.any(); u = px[island]; lo, hi = u.reshape(-1, 2).min(0), u.reshape(-1, 2).max(0); m.uv[island] = ((u - (lo + hi) / 2) * (size / (hi - lo).max() if size else 1) + to) / 2048

def hammering(t):
    """The author's push of the whole gun. The belt stays where it is, the game draws it on; the bolt is back and home again within the tenth of a second to the next shot."""
    c = t.cut(0.5, 11).lock(ROUNDS, 0); b = t.index['gun_bolt']; back = np.interp(np.arange(len(c)), range(7), (.012, .054, .072, .050, .024, .006, 0)); c.p[:, b] = t.p[0, b] + back[:, None] * np.array([0, 1, 0]); return c

G['lmg'] = gun(uid='c02dc6663f344008a502148e751c9974', prepare=belt, cam=(0.115, 0.19, 0.265, 0, 4.5), skin='material', drop=(),
    sight=(0, -0.04, 0.1982), front=(0, -0.557, 0.1985), muzzle_part='gun_base', eject=(-0.03, -0.20, 0.115), bolt='gun_bolt',
    clips=dict(
        Idle=lambda t: t.idle(218, 249, 3.4, 0.6),
        Fire=hammering,
        Reload=lambda t: t.hold(0, 1).then(t.cut(44, 146), 16).lock(['gun_bolt'], 0, start=0).then(t.cut(174, 183), 14).soften(1.8),
        ReloadEmpty=lambda t: t.cut(11, 183).soften(1.8),
        Draw=lambda t: t.eased(194, 184, 0.55),
        Holster=lambda t: t.cut(184, 194),
        Melee=lambda t: t.cut(251, 275),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(204, 217), 14).soften(1.6)),
    moments=dict(Reload=dict(magout=73, belt=88, magin=99, bolt=129), ReloadEmpty=dict(bolt=(26, 129), magout=73, belt=88, magin=99)))      # belt: out of the picture the old box turns into the new one

ROUNDS = [f'gun_bullet{i}' for i in range(1, 7)]
FASTEST = fastest(('gun_cylinder', (0.03, 0, 0.03)))
LOWER = (0, -4.5, 0, 0, 0, 0)                                  # the revolver is loaded a little lower, so the way to the pouch is shorter and the view is free
POUCH = (8, 1.8, 6, 0, 0, 0)                                  # and the hand goes only as far as it must to leave the picture
CALM = 0.45                                                    # of the author's lean to one side and flick to the other when he shuts it
def a_round(t):
    """One round for the revolver, the second. The author repeats these 23 frames for all six without a hair's difference, so they loop without a seam. At both ends the hand is at the pouch, out of the picture, with the round in it."""
    c = t.cut(74, 97).carry({74: POUCH, 79: REST, 90: REST, 97: POUCH}, ['L_arm']).pace(FASTEST).soften(3, but=ROUNDS, loop=True).lock([b for b in ROUNDS if b != 'gun_bullet2'], 0).held('gun_bullet2', 'L_point3', 80, 83); return c.carry({74: LOWER, 97: LOWER})
G['r357'] = gun(one_hand=True, uid='a34b6d0ddc774744bc3567d6afc0878f', cam=(0.085, 0.27, 0.185, 1, 5), skin='revolver', drop=(),
    sight=(0, -0.03, 0.1137), front=(0, -0.26, 0.1137), muzzle=(0, -0.264, 0.079), eject=(-0.02, -0.07, 0.065), bolt='gun_cylinder', muzzle_part='gun_base',
    clips=dict(
        Idle=lambda t: t.idle(269, 295, 3.2, 0.6),
        Fire=lambda t: t.cut(0.5, 2).then(t.cut(2, 14).soften(2.5)),
        ReloadStart=lambda t: t.cut(14, 50).carry({44: REST, 50: POUCH}, ['L_arm']).carry({14: REST, 45: LOWER}).pace(FASTEST).soften(3, but=ROUNDS).into(a_round(t).lock(ROUNDS, 0), 10),
        ReloadLoop=a_round,
        ReloadEnd=lambda t: a_round(t).lock(ROUNDS, 0).only(74, 74).then(t.cut(188, 222).calm(0.5, CALM).carry({188: POUCH, 200: REST}, ['L_arm']).carry({188: LOWER, 206: LOWER, 216: REST}), 16).pace(FASTEST, 5).soften(4, but=ROUNDS),
        Draw=lambda t: t.cut(233, 223).pace(FASTEST, 2, arrive=2).soften(1.5),
        Holster=lambda t: t.cut(223, 233),
        Melee=lambda t: t.cut(296, 320),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(241, 268), 14).soften(1.4)),
    moments=dict(ReloadStart=dict(magout=32), ReloadLoop=dict(shell=86), ReloadEnd=dict(bolt=204)))

G['gl6'] = gun(uid='f05bbd6934c84c1eac6053e0513e3b16', cam=(0.12, 0.225, 0.275, 1, 5), skin='glauncher', lens=('lens', 'ring'), drop=(),
    sight=(0, -0.175, 0.1895), muzzle=(0, -0.522, 0.106), eject=(-0.05, -0.2, 0.07), bolt='gun_casing', muzzle_part='gun_front', sight_bone='gun_front',
    clips=dict(
        Idle=lambda t: t.idle(266, 285, 3.4, 0.6),
        Fire=lambda t: t.cut(1.5, 14),
        ReloadStart=lambda t: t.cut(14, 39).soften(1.6),
        ReloadLoop=lambda t: t.cut(39, 65).close(12).soften(1.0),
        ReloadEnd=lambda t: t.hold(39, 1).then(t.cut(194, 213), 14).soften(1.6),
        Draw=lambda t: t.eased(224, 214, 0.5),
        Holster=lambda t: t.cut(214, 224),
        Melee=lambda t: t.cut(286, 302),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(236, 265), 14).soften(1.6)),
    moments=dict(ReloadStart=dict(bolt=19, magout=27), ReloadLoop=dict(shell=56), ReloadEnd=dict(bolt=208)))

G['inferno'] = gun(uid='642643c436914386b7f4c662246a9cd9', cam=(0.10, 0.21, 0.235, 0, 4), skin='flamer', drop=(),
    sight=(0.03, -0.18, 0.18), front=(0.03, -0.80, 0.16), muzzle_part='gun_base', eject=(-0.03, -0.1, 0.1), bolt='gun_canister', level='base',
    clips=dict(
        Idle=lambda t: t.idle(145, 173, 3.0, 0.6),
        Fire=lambda t: t.cut(3, 15).close(6),
        Reload=lambda t: t.cut(19, 88).soften(1.6),
        Draw=lambda t: t.eased(99, 89, 0.5).early(8),
        Holster=lambda t: t.cut(89, 99),
        Melee=lambda t: t.cut(174, 195),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(107, 145), 16).soften(1.6)),
    moments=dict(Reload=dict(magout=38, magin=70)))

def arc_gun(r):
    """The ARC-9 body on the p9's bones, half its raw size, grip in the same hand."""
    d = rig.load('ad563e0f84734e9890a69869e39ec4bc'); part = dict(gun_base='gun_base', gun_slide='gun_slide', gun_mag='gun_clip', gun_trigger='gun_trigger'); k = 0.52; shift = np.array([0, -0.115, 0.0485])
    r.meshes = [m for m in r.meshes if m.name == 'arms']
    for m in d.meshes:
        if m.name in part: b = part[m.name]; r.meshes.append(rig.Mesh(b, 'SFpistol', m.co * k + shift, m.tris, m.uv, m.nor, [(i, b, 1.0) for i in range(len(m.co))]))
    r.gun = [b for b in r.gun if b in ('gun_BPpistol', 'gun_base', 'gun_slide', 'gun_clip', 'gun_trigger')]; r.bones = [b for b in r.bones if not b.startswith('gun_') or b in r.gun]

# The slide goes back when the magazine leaves (the owner loves that) and stays there until the new one is in: then the other hand reaches over, pulls it and lets it snap home.
G['arc'] = gun(one_hand=True, uid=G['p9']['uid'], prepare=arc_gun, texture_uid='ad563e0f84734e9890a69869e39ec4bc', cam=(0.085, 0.235, 0.22, 1, 5), skin='SFpistol', drop=(),
    sight=(0, -0.08, 0.1455), front=(0, -0.32, 0.1455), muzzle=(0, -0.35, 0.115), eject=(-0.015, -0.17, 0.13), bolt='gun_slide',
    clips=dict({k: v for k, v in G['p9']['clips'].items() if k not in ('FireLast', 'IdleEmpty', 'Reload', 'ReloadEmpty', 'Inspect')},
        Reload=lambda t: t.cut(65, 77.5, 0.86).then(t.cut(84, 98, 0.85), 8).then(t.cut(98, 111, 1.35)).then(t.cut(117, 130, 1.3), 4).soften(1.4, but=['gun_slide']).lock(['gun_slide'], 100, start=98, until=119).lock(['gun_slide'], 0, start=120),
        ReloadEmpty=lambda t: t.cut(65, 130).soften(1.4).lock(['gun_slide'], 100, until=119).lock(['gun_slide'], 0, start=120),
        Inspect=lambda t: t.hold(0, 1).then(t.cut(148, 177), 14).soften(1.4)),
    moments=dict(Reload=dict(magout=73, magin=97, bolt=119), ReloadEmpty=dict(magout=73, magin=97, bolt=119), Inspect=dict(bolt=155)))

KNIFE = (-0.02, 0.17, 0.165, 2, 0)
RELAXED = dict(point=(22, 28, 18), middle=(30, 36, 24), ring=(36, 42, 28), pink=(40, 44, 28), thumb=(4, 16, 24))
def free(c):
    """The hand without the knife: the author's open claw becomes a loose fist."""
    v = (0, -1, 0, 0, 0, 30); return hands.curl(c, 'L', RELAXED).carry({-1e6: v, 1e6: v}, ['L_arm'], about='L_wrist')
REST_AT = (14, -10.8, 27.5)
# The stab: the knife turns over in the hand while the fist goes up beside the head, then it comes down and forward with the shoulder behind it, stops, and goes back. The blow lands 0.12 s after the key (MeleeHit).
STAB = dict(frames={0: 81, .035: 82.1, .065: 83.2, .085: 83.9, .12: 85.2, .15: 85.8, .2: 88, .24: 96.5, .29: 98.5, .33: 99.05, .4: 100, .46: 101.3, .5: 102, .52: 102},
    wrist={0: REST_AT, .035: (15.5, -6.5, 25), .065: (17.5, 0, 20.5), .085: (18, 2, 19), .12: (7.5, -1, 37), .145: (5, -3, 42), .2: (4.6, -3.6, 41), .25: (5.5, -6, 37.5), .38: (8.5, -10.5, 32.5), .46: (13.4, -10.8, 28), .52: REST_AT},
    turn={0: (0, 0, 0), .065: (0, 0, 0), .12: (-14, 0, 0), .2: (-14, 0, 0), .3: (0, 0, 0), .52: (0, 0, 0)})
# The slash: out to the right, across the picture to the left, and back.
SLASH = dict(frames={0: 61, .04: 62, .07: 62.8, .12: 64.4, .155: 65, .22: 67, .28: 73, .36: 76, .45: 79, .5: 80, .52: 80},
    wrist={0: REST_AT, .04: (20, -7, 24), .075: (22.5, -3.5, 25), .12: (7, -4, 41), .155: (-9, -10, 38), .2: (-14, -14, 33), .3: (-8, -13.5, 30), .42: (8, -11.3, 28), .5: REST_AT, .52: REST_AT})
def struck(t, way): return free(hands.driven(t, .52, eye=hands.Eye(KNIFE), also=['gun_knife'], **way))
G['knife'] = gun(uid='f3140db917cc43389c14b5b2536c1dc8', cam=KNIFE, skin='knife', drop=(),
    sight=(-0.07, -0.16, 0.07), muzzle=(0.06, -0.2, 0.12), eject=(-0.07, -0.16, 0.07), bolt='gun_knife', level='long', muzzle_part='gun_knife', sight_bone='gun_knife',
    clips=dict(
        Idle=lambda t: free(t.idle(1, 40, 3.0, 0.8)),
        Fire=lambda t: struck(t, STAB),
        Melee=lambda t: struck(t, SLASH),
        Draw=lambda t: free(t.cut(135, 145)),
        Holster=lambda t: free(t.cut(125, 133)),
        Inspect=lambda t: t.cut(103, 124).soften(1.2)),
    moments=dict())

def palm(w, side):
    """Where a round thing lies in a hand: one matrix per sample, its third axis up through the fuze, its second one toward the player. w: bone -> world matrices."""
    P = lambda b: w[f'{side}_{b}'][:, :3, 3]; across = arms.unit(P('point1') - P('pink1')); along = arms.unit(P('middle1') - P('wrist')); k = 1 if side == 'R' else -1; back = np.cross(along, across) * k; fwd = arms.unit(np.cross(across, back)) * k
    m = np.zeros_like(w[f'{side}_wrist']); m[:, :3, 0], m[:, :3, 1], m[:, :3, 2] = np.cross(-fwd, across), -fwd, across; m[:, :3, 3] = P('wrist') + along * 0.078 - back * 0.062; m[:, 3, 3] = 1; return m
def throwing(r):
    """Sleeved arms, and one bone in the right palm for what it holds. The author throws with the right hand; in the game that one keeps the gun, so the left hand does here what his right hand did.
    The right hand itself, as it holds something round, is still needed: it drinks (Player/DrinkPose.cs, with the Idle clip)."""
    sleeves(r); arms.mirror(r, 'R', 'L'); m = palm(r.world, 'R'); r.bones.append('gun_hold'); r.gun.append('gun_hold'); r.parent['gun_hold'] = None; r.world['gun_hold'] = m; r.rest['gun_hold'] = m[0].copy()

COCKED = (-18.5, -6.5, 30, 2, 68, 38)                          # arm back, grenade beside the head but still in the picture: here it waits as long as the key is held
FETCH = {0: (-8, -40, 28, 20, 10, 80), .08: (-7, -29, 31, 22, 14, 85), .175: (-3, -11.5, 36, 28, 18, 98), .205: (-2, -11, 36.5, 28, 18, 98), .24: (-8, -9, 34, 15, 34, 80), .32: COCKED}
TOSS = {0: COCKED, .045: (-19.5, -2, 25, -3, 82, 30), .1: (-9, 4, 43, 10, 36, 12), .15: (-2, -4, 45, 32, 12, -4), .24: (1, -16, 41, 42, -4, -12), .33: (-3, -35, 34, 40, -15, -12), .42: (-8, -50, 28, 34, -20, -10)}
ARM = {0: (-13, -17, -12), .045: (-13, -17, -12), .1: (-11, -25, -9), .15: (-10, -29, -7), .42: (-10, -42, -8)}     # his shoulder comes along, as in the author's throw
def with_grenade(t, keys, seconds, opens=None):
    """The left arm along its way. opens: from when to when the fingers let go."""
    c = hands.blank(t, 20, seconds); o = np.zeros(len(c)) if opens is None else np.clip((c.src - opens[0]) / (opens[1] - opens[0]), 0, 1)[:]; o = (o * o * (3 - 2 * o))[:, None]
    hands.fingers(c, 'L', [20, 9], np.hstack([1 - o, o])); hands.path(c, 'L', hands.Eye(np.zeros(5)), keys, ARM if keys is TOSS else ARM[0], (-.75, -.65, -.1), 20); hands.park(c, 'R'); w = takes.world_of(t.at(np.array([20.0]))); return hands.lies(c, 'gun_hold', 'L_wrist', np.linalg.inv(w['L_wrist'][0]) @ palm(w, 'L')[0])
G['throw'] = gun(uid='1f9a5c717aae4d0f9b77232b7da4b875', prepare=throwing, cam=(0, 0, 0, 0, 0), skin=None, drop=(), sight=(0, 0, 0), muzzle=(0, 0, 0), eject=(0, 0, 0), bolt='gun_hold', sight_bone='gun_hold', muzzle_part='',
    clips=dict(
        Idle=lambda t: t.hold(20, 6),                          # the right hand with something round in it, for drinking
        ThrowStart=lambda t: with_grenade(t, FETCH, .3167),
        ThrowEnd=lambda t: with_grenade(t, TOSS, .4167, (.085, .13))),
    moments=dict(ThrowStart=dict(pin=.205), ThrowEnd=dict(release=.1)))

# How guns leave and come, for all of them at once. Guns whose raise the owner loves (KR-74, SMG-45, Inferno, ARC-9) keep it, without the pictures in which nothing was to be seen yet (early); the revolver and the shotgun have their own. HMG-60 and Warden leave as the author made it, that fills the time already.
for name, far in dict(longbow=.9, ak=.65, smg45=.55, smg9=.5, reaper=.55, spx=.7, sawnoff=.6, gl6=.5, inferno=.8).items(): G[name]['clips']['Holster'] = lambda t, far=far: swung(t, RIFLE_AWAY, far=far)
for name, far in dict(r357=.6, arc=.55).items(): G[name]['clips']['Holster'] = lambda t, far=far: swung(t, PISTOL_AWAY, far=far)
for name, far in dict(smg9=.65, reaper=1.1, sawnoff=.85, gl6=.9).items(): G[name]['clips']['Draw'] = lambda t, far=far: swung(t, RIFLE_UP, RIFLE_LEFT, far)
G['longbow']['clips']['Draw'] = lambda t: swung(t, {**RIFLE_UP, -.12: (8, -38, -9, -12, -10, -22)}, RIFLE_LEFT)           # a barrel that long would stand in the middle of the picture at once
