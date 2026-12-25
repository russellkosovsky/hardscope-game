"""Cut the three static faces the interface uses out of the Archivo variable font (OFL 1.1).
  <venv>/bin/python -I Tools/ui/fonts.py        writes Assets/Game/UI/Fonts/*.ttf and records the credit
Needs fontTools: pip install --target $HS_PYLIB fonttools"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', 'assets'))
sys.path.insert(0, os.path.join(HERE, '..')); from where import PYLIB; sys.path.insert(0, PYLIB)
from common import ROOT, RAW, curl, credit
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools import subset
OUT = os.path.join(ROOT, 'Assets/Game/UI/Fonts'); BASE = 'https://raw.githubusercontent.com/google/fonts/main/ofl/archivo/'
SRC = f'{RAW}/fonts/Archivo.ttf'
DIGITS = 'zero one two three four five six seven eight nine'.split()
LATIN = list(range(0x20, 0x7F)) + list(range(0xA0, 0x180)) + [0x2013, 0x2014, 0x2018, 0x2019, 0x201C, 0x201D, 0x2022, 0x2026, 0x2032, 0x2033, 0x2212, 0x00D7, 0x20AC, 0x2122]
FACES = {  # name: (weight, width, tabular figures, characters)
    'HS-Display': (680, 62, False, LATIN),
    'HS-Text': (560, 80, True, LATIN),
    'HS-Numerals': (700, 62, True, [ord(c) for c in ' 0123456789+-−×/.,:%$xsm']),
}
def main():
    if not curl(BASE + 'Archivo%5Bwdth,wght%5D.ttf', SRC): sys.exit('no font')
    curl(BASE + 'OFL.txt', f'{RAW}/fonts/Archivo-OFL.txt'); os.makedirs(OUT, exist_ok=True)
    open(f'{OUT}/OFL.txt', 'w').write(open(f'{RAW}/fonts/Archivo-OFL.txt').read())
    for name, (wght, wdth, tab, chars) in FACES.items():
        f = TTFont(SRC); instancer.instantiateVariableFont(f, {'wght': wght, 'wdth': wdth}, inplace=True)
        if tab:
            for t in f['cmap'].tables:
                for i, d in enumerate(DIGITS):
                    if 0x30 + i in t.cmap: t.cmap[0x30 + i] = d + '.tf'
        o = subset.Options(); o.layout_features = ['kern', 'mark', 'ccmp', 'locl']; o.name_IDs = ['*']; o.notdef_outline = True; o.hinting = False
        s = subset.Subsetter(o); s.populate(unicodes=chars); s.subset(f)
        for r in f['name'].names:
            if r.nameID in (1, 4, 16): r.string = name.replace('-', ' ')
            elif r.nameID == 6: r.string = name
            elif r.nameID in (2, 17): r.string = 'Regular'
        f.save(f'{OUT}/{name}.ttf'); print(name, len(f.getGlyphOrder()), 'glyphs', os.path.getsize(f'{OUT}/{name}.ttf') // 1024, 'KB')
    credit('font:archivo', title='Archivo', author='Omnibus-Type (The Archivo Project Authors)', url='https://github.com/Omnibus-Type/Archivo', license='SIL Open Font License 1.1', source='Google Fonts')
main()
