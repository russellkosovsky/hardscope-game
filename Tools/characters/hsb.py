"""Tiny binary container read by the Unity importer: 'HSB1', header length, JSON header, then 16-byte aligned arrays."""
import json, struct, numpy as np
KIND = {'float32': 'f4', 'uint8': 'u1', 'uint16': 'u2', 'int32': 'i4', 'uint32': 'u4', 'int16': 'i2'}
def write(path, arrays, **meta):
    items, off, blobs = [], 0, []
    for n, a in arrays.items():
        a = np.ascontiguousarray(a); items.append(dict(name=n, type=KIND[a.dtype.name], shape=list(a.shape), offset=off)); b = a.tobytes(); b += b'\0' * (-len(b) % 16); blobs.append(b); off += len(b)
    h = json.dumps(dict(arrays=items, **meta)).encode(); h += b' ' * (-(len(h) + 8) % 16)
    with open(path, 'wb') as f: f.write(b'HSB1' + struct.pack('<i', len(h)) + h + b''.join(blobs))
def read(path):
    d = open(path, 'rb').read(); n = struct.unpack('<i', d[4:8])[0]; h = json.loads(d[8:8+n]); base = 8 + n; out = {}
    for a in h['arrays']:
        t = np.dtype({v: k for k, v in KIND.items()}[a['type']]); c = int(np.prod(a['shape'])); out[a['name']] = np.frombuffer(d, t, c, base + a['offset']).reshape(a['shape'])
    return h, out
