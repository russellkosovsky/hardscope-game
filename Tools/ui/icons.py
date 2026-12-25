"""Flat white pictograms for the HUD, menus and trackpad hints. Packed by art.py."""
from draw import Ink
import glyphs
SHARP = {'check', 'chevron', 'blip_dot'}
def render():
    out = {}
    for g in glyphs.HUD:
        i = Ink(128)
        with i.scale(0.94): g(i)
        out[g.__name__] = (i if g.__name__ in SHARP else i.round(0.7)).rgba()
    for g in glyphs.PAD: i = Ink(128, 8, 1.5); g(i); out[g.__name__] = i.round(0.7).rgba()
    return out
