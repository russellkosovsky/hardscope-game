#!/usr/bin/env python3
"""Puts a sound on the review page: a piece of a recording, a drawn wave as its picture, and what the page needs to know. Only what macOS and Python bring along.
  python3 -I Tools/review/sound.py S01 mix.m4a "The horde" "Do you hear each warning?" --from 14:24 --to 14:47.7 --moments "0:04 Wailer, 0:08 Burster" [folder]
S01 is its number (chapter S, Sound), then the recording, a title and the question to whoever listens. Without --from and --to all of it is taken. --moments: words that stand on the wave, their times counted from the start of the piece.
It writes S01.m4a, S01.jpg and S01.json into the folder (a new one in Review/reels without one). The ends are faded, so nothing clicks."""
import argparse, array, json, math, os, re, struct, subprocess, sys, tempfile, time, wave, zlib
REPO = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../..'); WIDE, HIGH, RATE = 1600, 1034, 48000
def seconds(t): return sum(float(x) * 60 ** i for i, x in enumerate(reversed(t.split(':'))))
def tool(*command):
    r = subprocess.run(command, capture_output=True, text=True)
    if r.returncode: sys.exit(f'{os.path.basename(command[0])} did not work: {(r.stderr or r.stdout).strip()[-400:]}')
def samples(path, start, end):
    """How many channels, and the 16 bit values between two moments. (The module wave of Python 3.9 does not read the WAV that afconvert writes.)"""
    with open(path, 'rb') as f:
        f.seek(12); name, size = struct.unpack('<4sI', f.read(8)); many = 1
        while name != b'data': data = f.read(size + size % 2); many = struct.unpack('<H', data[2:4])[0] if name == b'fmt ' else many; name, size = struct.unpack('<4sI', f.read(8))
        f.seek(int(start * RATE) * 2 * many, 1); return many, array.array('h', f.read(int((end - start) * RATE) * 2 * many if end else -1))
def drawn(s, path):
    """The wave from left to right: the highest and lowest value of every column dark, what one hears of it (the root of the mean square) bright."""
    top = max(1, max(s), -min(s)); n = len(s) // WIDE; mid = HIGH // 2; tall = HIGH * .40; rows = [bytearray(b'\x12' * WIDE * 3) for _ in range(HIGH)]
    for x in range(WIDE):
        c = s[x * n:(x + 1) * n]; loud = math.sqrt(sum(v * v for v in c) / max(1, len(c))) / top * tall; a, b = min(c) / top * tall, max(c) / top * tall
        for y in range(int(mid - max(b, loud, 1)), int(mid - min(a, -loud, -1)) + 1): rows[y][x * 3:x * 3 + 3] = b'\xec\xe9\xe1' if abs(y - mid) <= max(1, loud) else b'\x77\x77\x74'
    part = lambda kind, data: struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    with open(path, 'wb') as f: f.write(b'\x89PNG\r\n\x1a\n' + part(b'IHDR', struct.pack('>IIBBBBB', WIDE, HIGH, 8, 2, 0, 0, 0)) + part(b'IDAT', zlib.compress(b''.join(b'\0' + bytes(r) for r in rows), 6)) + part(b'IEND', b''))
def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter); [p.add_argument(x) for x in ('number', 'recording', 'title', 'question')]; p.add_argument('folder', nargs='?'); p.add_argument('--from', dest='start', default='0'); p.add_argument('--to'); p.add_argument('--moments', default=''); o = p.parse_intermixed_args()
    if not re.fullmatch(r'S\d\d', o.number): sys.exit('The number is S and two digits, like S01')
    to = o.folder or f'{REPO}/Review/reels/{time.strftime("%Y-%m-%d")}_sound'; os.makedirs(to, exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        tool('/usr/bin/afconvert', '-f', 'WAVE', '-d', f'LEI16@{RATE}', o.recording, f'{work}/all.wav')
        many, s = samples(f'{work}/all.wav', seconds(o.start), seconds(o.to) if o.to else None); frames = len(s) // many
        for k in range(0, min(frames // 2, int(.02 * RATE))): s[k * many:(k + 1) * many] = array.array('h', (int(v * k / (.02 * RATE)) for v in s[k * many:(k + 1) * many]))
        out = min(frames // 2, int(.9 * RATE))
        for k in range(out): i = (frames - 1 - k) * many; s[i:i + many] = array.array('h', (int(v * k / out) for v in s[i:i + many]))
        with wave.open(f'{work}/piece.wav', 'wb') as w: w.setnchannels(many); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(s.tobytes())
        tool('/usr/bin/afconvert', '-f', 'm4af', '-d', 'aac', '-b', '192000', '-q', '127', f'{work}/piece.wav', f'{to}/{o.number}.m4a')
        drawn(array.array('h', (sum(s[i:i + many]) // many for i in range(0, len(s), many))), f'{work}/wave.png'); tool('/usr/bin/sips', '-s', 'format', 'jpeg', '-s', 'formatOptions', '85', f'{work}/wave.png', '--out', f'{to}/{o.number}.jpg')
    moments = [[seconds(t), words] for t, words in re.findall(r'(\d[\d:.]*)\s+([^,]+)', o.moments)]; long = round(frames / RATE, 2)
    about = dict(number=o.number, title=o.title, look=o.question, kind='sound', file=f'{o.number}.m4a', small=f'{o.number}.m4a', poster=f'{o.number}.jpg', shot=time.strftime('%Y-%m-%dT%H:%M:%S', time.localtime(os.path.getmtime(o.recording))), seconds=long, pictures=round(long * 10), width=WIDE, height=HIGH, moments=[[t, w.strip()] for t, w in moments])
    with open(f'{to}/{o.number}.json', 'w', encoding='utf-8') as f: json.dump(about, f, indent=1, ensure_ascii=False); f.write('\n')
    print(f'{o.number}: {long:.1f} s, {to}')
main()
