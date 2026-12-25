#!/usr/bin/env python3
"""Gives the main program of a built game a number of its own.  python3 -I Tools/dmg/identity.py <app>
Every game made with this version of Unity carries the same LC_UUID in its main program, and macOS uses that number to remember who may use the local network: with two programs of one number it "may behave weirdly" (Apple, TN3179).
So the number is made from ours: name, version, commit, processor. Changes 16 bytes for each processor; sign afterwards."""
import glob, hashlib, plistlib, struct, sys
def slices(d):
    """Where each processor's program begins."""
    magic = struct.unpack('>I', d[:4])[0]
    if magic in (0xcafebabe, 0xcafebabf):
        wide = magic == 0xcafebabf; n = struct.unpack('>I', d[4:8])[0]
        return [struct.unpack('>Q' if wide else '>I', d[8 + i * (32 if wide else 20) + 8:][:8 if wide else 4])[0] for i in range(n)]
    return [0]
def places(d):
    """(processor, where its number stands) for each processor."""
    out = []
    for base in slices(d):
        magic, cpu, _, _, n = struct.unpack('<5I', d[base:base + 20])
        if magic != 0xfeedfacf: sys.exit(f'not a 64 bit program at {base}')
        at = base + 32
        for _ in range(n):
            cmd, size = struct.unpack('<2I', d[at:at + 8])
            if cmd == 0x1b: out.append((cpu, at + 8))
            at += size
    return out
def main(app):
    info = plistlib.load(open(app + '/Contents/Info.plist', 'rb')); path = f'{app}/Contents/MacOS/{info["CFBundleExecutable"]}'; d = bytearray(open(path, 'rb').read()); found = places(d)
    if len(found) != len(slices(d)): sys.exit(f'{path}: {len(found)} numbers for {len(slices(d))} processors')
    commit = ''.join(open(f).read().strip() for f in glob.glob(app + '/Contents/Resources/Data/StreamingAssets/commit.txt'))
    for cpu, at in found:
        h = bytearray(hashlib.sha256(f'{info["CFBundleIdentifier"]} {info["CFBundleShortVersionString"]} {commit} {cpu:x}'.encode()).digest()[:16]); h[6] = h[6] & 0x0f | 0x50; h[8] = h[8] & 0x3f | 0x80; d[at:at + 16] = h
    with open(path, 'r+b') as f: f.write(d)
    print(f'{len(found)} programs in {info["CFBundleExecutable"]} have a number of their own')
if __name__ == '__main__':
    if len(sys.argv) != 2: sys.exit(__doc__)
    main(sys.argv[1])
