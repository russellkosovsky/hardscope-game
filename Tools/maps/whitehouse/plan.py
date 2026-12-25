#!/usr/bin/env python3
"""Draws doors, ways in, machines and quest markers on the cut-open storeys that WhiteHouseCheck.Plan wrote.   plan.py <dir>  ->  <dir>/map_ground.png, map_upper.png, map_deep.png"""
import json, math, sys
from PIL import Image, ImageDraw, ImageFont
D = sys.argv[1]; X0, Z1, PX = -72, 22, 16; M = json.load(open(D + '/plan.json'))
Z = {'hall': '#ffd84d', 'dining': '#ff7a5c', 'east_room': '#8bd450', 'lawn': '#e8f0ff', 'rose': '#ff9ad5', 'west_wing': '#5cb8ff', 'oval_office': '#c9a2ff', 'east_wing': '#4fe0c0', 'bunker': '#ffb347', 'situation': '#6fa8ff', 'tunnel': '#b8b8b8', 'vault': '#ff5050', 'oath': '#ff30c0', 'upstairs': '#f3e6a0', 'balcony': '#ffffff'}
S = 2; font = ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', 11 * S)
def level(y): return 'upper' if y > 3.5 else 'deep' if y < -3 else 'ground'
for lv in ('ground', 'upper', 'deep'):
    im = Image.open(f'{D}/plan_{lv}.png').convert('RGB'); im = im.resize((im.width * S, im.height * S), Image.LANCZOS); im = Image.blend(im, Image.new('RGB', im.size, '#20242c'), 0.35); d = ImageDraw.Draw(im)
    def P(x, z): return ((x - X0) * PX * S, (Z1 - z) * PX * S)
    for m in M:
        if level(m['y']) != lv: continue
        t = m['type']; c = Z.get(m['zone'].split(',')[0], '#fff'); x, y = P(m['x'], m['z']); a = math.radians(m['yaw']); f = (math.sin(a), -math.cos(a)); r = (math.cos(a), math.sin(a)); u = PX * S
        def quad(w, z0, z1): return [(x + r[0] * sx * w / 2 * u + f[0] * z * u, y + r[1] * sx * w / 2 * u + f[1] * z * u) for sx, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))]
        def say(s, dy=0): d.text((x + 6, y - 7 * S + dy), s, fill='#fff', font=font, stroke_width=2, stroke_fill='#000')
        if t in ('ZmDoor',) or t == 'ZmQuest' and ',' in m['zone']: d.polygon(quad(m['w'], -.25, .25), fill='#ff2020' if not m['param'] else '#ff9900', outline='#fff'); say(f"{m['id']} {m['cost'] or m['param']}")
        elif t == 'ZmBarrier':
            d.polygon(quad(m['w'], -.3, .3), fill=c, outline='#000'); say(m['id'])
            for q in m['from']: qx, qy = P(*q); d.line((qx, qy, x, y), fill=c, width=2); d.ellipse((qx - 6, qy - 6, qx + 6, qy + 6), fill=c)
        elif t in ('ZmPerk', 'ZmForge', 'ZmBox', 'ZmPower'): d.polygon(quad(m['w'], -m['d'] / 2, m['d'] / 2), fill={'ZmPerk': '#30d0ff', 'ZmForge': '#ff40ff', 'ZmBox': '#3070ff', 'ZmPower': '#ffff00'}[t], outline='#fff'); d.line((x, y, x + f[0] * u, y + f[1] * u), fill='#fff', width=3); say(m['id'] if t != 'ZmBox' else 'crate')
        elif t == 'ZmWallBuy': d.polygon(quad(1.3, 0, .15), fill='#fff'); d.line((x, y, x + f[0] * u * .7, y + f[1] * u * .7), fill='#fff', width=2); say('$' + m['id'])
        elif t == 'ZmTrap': d.polygon(quad(m['w'], -m['d'] / 2, m['d'] / 2), outline='#ff0', width=3); say('trap ' + m['id'])
        elif t == 'ZmQuest': d.ellipse((x - 9, y - 9, x + 9, y + 9), fill='#ff30c0', outline='#fff'); d.line((x, y, x + f[0] * u * .8, y + f[1] * u * .8), fill='#ff30c0', width=3); say(m['id'])
        elif t == 'ZmBoss': d.ellipse((x - m['r'] * u, y - m['r'] * u, x + m['r'] * u, y + m['r'] * u), outline='#a00', width=2); say('BOSS ' + m['id'])
        elif t == 'ZmPlayerSpawn': d.ellipse((x - 8, y - 8, x + 8, y + 8), fill='#0f0')
        elif t == 'ZmRiser': d.rectangle((x - 5, y - 5, x + 5, y + 5), fill=c, outline='#000'); m['param'] and say(m['param'])
        elif t == 'ZmHoundSpawn': d.polygon([(x, y - 8), (x + 8, y + 6), (x - 8, y + 6)], fill=c, outline='#000')
    d.multiline_text((10, 10), lv, fill='#fff', font=ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', 40)); im.save(f'{D}/map_{lv}.png')
