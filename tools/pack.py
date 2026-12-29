#!/usr/bin/env python3
"""Makes the models easier to squeeze, for the builds people download:   tools/pack.py <folder of .bytes> <folder in the build's copy of the project>
BTM1 -> BTM2: the same size on disk, but every number is written as its difference from the one before, low bytes and high bytes apart, which gzip packs 27 % smaller.
Positions keep 14 bits (0.6 mm on a barn), normals 7. Models.cs reads both. Only what has changed is written, so Unity does not import the rest again."""
import glob, os, struct, sys
import numpy as np
def parts(b):
    o = 4 + 4; count = struct.unpack_from('<i', b, o)[0]; o += 4; out = []
    for _ in range(count):
        for _ in 'nm': o += 4 + struct.unpack_from('<i', b, o)[0]
        n, dyed = struct.unpack_from('<ii', b, o); o += 8 + 24; at = o; o += n * (14 if dyed else 10); ni = struct.unpack_from('<i', b, o)[0]; o += 4; out.append((at, n, dyed, ni, o)); o += ni * (4 if n > 65535 else 2)
    assert o == len(b), 'the format has changed'; return out
def halves(a): return a.astype('<u2').view(np.uint8).reshape(-1, 2).T.tobytes()
def steps(a): return np.diff(a, axis=0, prepend=np.zeros((1, a.shape[1]), a.dtype))
def pack(b):
    out = bytearray(b); out[4:8] = b'BTM2'
    for at, n, dyed, ni, io in parts(b):
        if not n: continue
        d = steps(((np.frombuffer(b, '<u2', n * 3, at).reshape(n, 3).astype(np.int64) + 2).clip(0, 65535)) >> 2); z = np.where(d >= 0, d * 2, -d * 2 - 1); out[at:at + n * 6] = b''.join(halves(z[:, k]) for k in range(3))
        m = np.frombuffer(b, np.uint8, n * 4, at + n * 6).reshape(n, 4).astype(np.int64); m[:, :3] = ((m[:, :3] ^ 128) - 128) >> 1; out[at + n * 6:at + n * 10] = (steps(m) & 255).astype(np.uint8).T.tobytes()
        if dyed: out[at + n * 10:at + n * 14] = (steps(np.frombuffer(b, np.uint8, n * 4, at + n * 10).reshape(n, 4).astype(np.int64)) & 255).astype(np.uint8).T.tobytes()
        if ni and n <= 65535:       # how far below the next new corner; the few that jump ahead are negative
            i = np.frombuffer(b, '<u2', ni, io).astype(np.int64); d = np.maximum.accumulate(np.concatenate([[-1], i[:-1]])) + 1 - i; assert np.abs(d).max() < 32768; out[io:io + ni * 2] = halves(np.where(d >= 0, d * 2, -d * 2 - 1))
    return bytes(out)
if __name__ == '__main__':
    src, dst = sys.argv[1:3]; os.makedirs(dst, exist_ok=True); done = 0; want = set()
    for f in glob.glob(src + '/*.bytes'):
        n = os.path.basename(f); want.add(n); g = dst + '/' + n
        if os.path.exists(g) and os.path.getmtime(g) > os.path.getmtime(f) and open(g, 'rb').read(8)[4:] == b'BTM2': continue
        b = open(f, 'rb').read(); open(g, 'wb').write(pack(b) if b[4:8] == b'BTM1' else b); done += 1
    for g in glob.glob(dst + '/*.bytes'):
        if os.path.basename(g) not in want: os.remove(g)
    print('packed', done, 'of', len(want), 'models')
