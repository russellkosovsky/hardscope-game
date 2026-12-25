#!/usr/bin/env python3
"""Lays out the window of a mounted, writable disk image without opening it in Finder:  python3 -I Tools/dmg/layout.py <mount point> <picture inside the image> <width>x<height> "name:x,y" ...
Writes the .DS_Store file Finder reads: window size, icon size, icon places and the picture behind them. Checked by reading it back (the last line printed)."""
import ctypes, plistlib, struct, sys

def alias(path):
    """An old-style alias record, which is how Finder remembers a background picture."""
    cs = ctypes.CDLL('/System/Library/Frameworks/CoreServices.framework/CoreServices'); ref = ctypes.create_string_buffer(80); h = ctypes.c_void_p()
    if cs.FSPathMakeRef(path.encode(), ref, None) != 0 or cs.FSNewAlias(None, ref, ctypes.byref(h)) != 0: sys.exit('no alias for ' + path)
    cs.GetAliasSize.restype = ctypes.c_long; cs.GetAliasSize.argtypes = [ctypes.c_void_p]; n = cs.GetAliasSize(h); a = ctypes.string_at(ctypes.cast(h, ctypes.POINTER(ctypes.c_void_p))[0], n)
    # The system adds where the image file itself lies on this Mac, and whose Mac it is. Keep only the parts that name the volume and the file.
    at = {2: 150, 3: 58}[struct.unpack('>H', a[6:8])[0]]; keep = a[:at]
    while (tag := struct.unpack('>h', a[at:at + 2])[0]) != -1:
        size = struct.unpack('>H', a[at + 2:at + 4])[0]; end = at + 4 + size + size % 2
        if tag in (0, 1, 2, 14, 15, 16, 17, 18, 19): keep += a[at:end]
        at = end
    keep += struct.pack('>hH', -1, 0); return keep[:4] + struct.pack('>H', len(keep)) + keep[6:]

def blob(b): return b'blob' + struct.pack('>I', len(b)) + b
def record(name, code, value): return struct.pack('>I', len(name)) + name.encode('utf-16-be') + code + value

def store(records):
    """One leaf is plenty: a handful of icons. Layout: header, 32-byte tree header at 32, bookkeeping at 2048, the leaf at 4096."""
    records = sorted(records, key=lambda r: (r[0].lower(), r[1])); leaf = struct.pack('>II', 0, len(records)) + b''.join(record(*r) for r in records)
    if len(leaf) > 4096: sys.exit('window layout does not fit one page')
    offsets = [2048 | 11, 32 | 5, 4096 | 12]; book = struct.pack('>II', 3, 0) + b''.join(struct.pack('>I', o) for o in offsets) + bytes(4 * 253) + struct.pack('>I', 1) + b'\x04DSDB' + struct.pack('>I', 1)
    for i in range(32): free = [1 << i] if 6 <= i <= 10 or 13 <= i <= 30 else []; book += struct.pack('>I', len(free)) + b''.join(struct.pack('>I', o) for o in free)
    f = bytearray(4 + 8192); f[0:4] = struct.pack('>I', 1); f[4:36] = b'Bud1' + struct.pack('>III', 2048, 2048, 2048) + bytes.fromhex('0000100c0000008700002000 0000100b'.replace(' ', '')); f[36:56] = struct.pack('>IIIII', 2, 0, len(records), 1, 4096); f[4 + 2048:4 + 2048 + len(book)] = book; f[4 + 4096:4 + 4096 + len(leaf)] = leaf
    return bytes(f)

def read(data):
    at = 4 + 4096 + 8; n = struct.unpack('>I', data[at - 4:at])[0]; got = []
    for _ in range(n):
        k = struct.unpack('>I', data[at:at + 4])[0]; name = data[at + 4:at + 4 + 2 * k].decode('utf-16-be'); at += 4 + 2 * k; code, kind = data[at:at + 4], data[at + 4:at + 8]; at += 8
        if kind == b'blob': size = struct.unpack('>I', data[at:at + 4])[0]; at += 4 + size
        else: at += 4
        got.append(f'{name}/{code.decode()}')
    return got

mount, picture, size = sys.argv[1:4]; w, h = map(int, size.split('x')); h += 28 # title bar
window = {'ShowStatusBar': False, 'ShowPathbar': False, 'ShowToolbar': False, 'ShowTabView': False, 'ShowSidebar': False, 'ContainerShowSidebar': False, 'SidebarWidth': 0, 'WindowBounds': f'{{{{240, 160}}, {{{w}, {h}}}}}'}
view = {'viewOptionsVersion': 1, 'backgroundType': 2, 'backgroundImageAlias': alias(picture), 'backgroundColorRed': 1.0, 'backgroundColorGreen': 1.0, 'backgroundColorBlue': 1.0, 'gridOffsetX': 0.0, 'gridOffsetY': 0.0, 'gridSpacing': 100.0, 'arrangeBy': 'none', 'showIconPreview': False, 'showItemInfo': False, 'labelOnBottom': True, 'textSize': 13.0, 'iconSize': 96.0, 'scrollPositionX': 0.0, 'scrollPositionY': 0.0}
recs = [('.', b'bwsp', blob(plistlib.dumps(window, fmt=plistlib.FMT_BINARY))), ('.', b'icvp', blob(plistlib.dumps(view, fmt=plistlib.FMT_BINARY))), ('.', b'vSrn', b'long' + struct.pack('>I', 1))]
for item in sys.argv[4:]: name, at = item.rsplit(':', 1); x, y = map(int, at.split(',')); recs.append((name, b'Iloc', blob(struct.pack('>IIII', x, y, 0xffffffff, 0xffff0000))))
data = store(recs); open(mount + '/.DS_Store', 'wb').write(data); print('window laid out:', ', '.join(read(data)))
