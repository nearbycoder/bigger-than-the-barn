#!/usr/bin/env python3
"""
Makes the valley of Bigger Than the Barn: heights, what the ground is made of, and everything that stands on it.
  ~/idle8/bttb-venv/bin/python tools/valley.py            (needs numpy, scipy, pillow and gcc; about half a minute)
Out: game/Assets/Resources/World/{heights,ground,crops,spots}.bytes, read by Scripts/World/Valley.cs, and docs/valley.png to look at.
Same input, same valley. Sizes come from the models in Resources/Models where they exist, so run it again when a building changes its footprint.
Parts, in tools/valley/: land.py (shape), fields.py (patchwork and paint), places.py (buildings, loot, clutter), green.py (what grows), kit.py (putting things down), draw.py (pictures).
"""
import os, sys, struct, re, time
if __name__ == '__main__' and 'MALLOC_TOP_PAD_' not in os.environ:   # big arrays are reused, not handed back: twice as fast
    os.environ.update(MALLOC_MMAP_THRESHOLD_='2000000000', MALLOC_TRIM_THRESHOLD_='8000000000', MALLOC_TOP_PAD_='300000000'); os.execv(sys.executable, [sys.executable] + sys.argv)
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'valley'))
from collections import Counter
from util import *
import land, places as pl, fields, green, draw
OUT = os.path.join(ROOT, 'game', 'Assets', 'Resources', 'World'); os.makedirs(OUT, exist_ok=True)

def shape():
    """The bare land. Kept in build/ until one of its sources changes."""
    import pickle; c = os.path.join(ROOT, 'build', 'valley_land.pkl'); src = [os.path.join(HERE, f) for f in ('land.py', 'util.py', 'erode.c', 'fast.c')]
    if os.path.exists(c) and os.path.getmtime(c) > max(map(os.path.getmtime, src)): return pickle.load(open(c, 'rb'))
    L = land.build(); pickle.dump(L, open(c, 'wb'), 4); return L

def content():
    """Item id -> act, straight from the game's own table."""
    t = open(os.path.join(ROOT, 'game', 'Assets', 'Rules', 'Content.cs')).read(); return {m[1]: int(m[0]) for m in re.findall(r'\bI\((\d), "(\w+)"', t)}

def write(H, ground, crops, G, places, doors, L):
    q = np.clip(np.rint((H + 20) * 100), 0, 65535).astype(np.int64); a = np.zeros((N + 1, N + 1), np.int64); a[1:, 1:] = q; d = (a[1:, 1:] - a[1:, :-1] - a[:-1, 1:] + a[:-1, :-1]) & 0xffff; open(OUT + '/heights.bytes', 'wb').write((d & 255).astype(np.uint8).tobytes() + (d >> 8).astype(np.uint8).tobytes())
    open(OUT + '/ground.bytes', 'wb').write(ground.tobytes()); open(OUT + '/crops.bytes', 'wb').write(crops.tobytes())
    S = lambda s: struct.pack('B', len(s)) + s.encode(); I = lambda v: struct.pack('<i', int(v)); mm = lambda *v: b''.join(I(round(float(x) * 1000)) for x in v); o = G.out; kinds = sorted({s[0] for s in o}); assert len(kinds) < 256; num = {k: i for i, k in enumerate(kinds)}; b = S('BTV1') + I(len(kinds)) + b''.join(map(S, kinds)) + I(len(o)); v = np.array([s[1:4] for s in o])
    for c in range(3): b += np.rint(v[:, c] * 1000).astype('<i4').tobytes()
    b += (np.rint(np.array([s[4] for s in o]) / 360 * 65536).astype(np.int64) & 65535).astype('<u2').tobytes() + np.clip(np.rint(128 + 40 * np.log2([s[5] for s in o])), 0, 255).astype(np.uint8).tobytes()
    for c in (0, 2): b += np.rint(np.array([s[6][c] for s in o]) * 127).astype(np.int8).tobytes()
    b += np.array([num[s[0]] for s in o], np.uint8).tobytes(); b += I(len(places)) + b''.join(S(p[0]) + mm(*p[1:6]) for p in places.values()) + I(len(doors)) + b''.join(S(p[0]) + mm(*p[1:6]) for p in doors); P = []
    for k, (w, p) in L['roads'].items():
        q = p[::3]; y = height(H, q[:, 0], q[:, 1])
        for bx, bz, _, s in L['bridges']: y = np.where(np.hypot(q[:, 0] - bx, q[:, 1] - bz) < 15 * s, np.maximum(y, 5 * s), y)
        P.append(np.c_[q[:, 0], y, q[:, 1]])
    for x, z, yaw, s in L['bridges']: a = np.radians(yaw); t = np.linspace(-17, 17, 7) * s; P.append(np.c_[x + t * np.cos(a), np.full(7, 5 * s), z - t * np.sin(a)])
    b += I(len(P)) + b''.join(I(len(p)) + b''.join(mm(*c) for c in p) for p in P); r = np.vstack([land.RIVER[::4], land.OUTLET[::4]]); r = r[(np.abs(r[:, :2]) < HALF).all(1)]; b += I(len(r)) + b''.join(mm(c[0], c[2], c[1]) for c in r); open(OUT + '/spots.bytes', 'wb').write(b)

def table(G):
    acts = content(); c = Counter(s[0] for s in G.out); near_ = Counter(s[0] for s in G.out if np.hypot(s[1], s[3]) < 70); bad = []; need = {1: 5, 2: 5, 3: 3, 4: 2, 5: 1}; one = {'keep': 1, 'gatehouse': 1, 'mill': 1, 'viaduct': 1}
    for a in range(1, 6): ks = [k for k in acts if acts[k] == a]; print('  act %d: %4d things%s   %s' % (a, sum(c[k] for k in ks), ' (%d within 70 m of the farmhouse)' % sum(near_[k] for k in ks) if a < 3 else '', ' '.join('%s %d' % (k, c[k]) for k in ks))); bad += [(k, c[k]) for k in ks if c[k] < one.get(k, need[a])]
    print('  scenery:', ' '.join('%s %d' % (k, n) for k, n in sorted(c.items(), key=lambda t: -t[1]) if k not in acts)); print('  %d things in all' % len(G.out)); return bad

def check(G, H, L):
    acts = content(); wet = []; far = []; o = G.out; h = height(H, np.array([s[1] for s in o]), np.array([s[3] for s in o])); ok = {'rowboat', 'barge', 'jetty', 'bridge', 'viaduct', 'reeds', 'lily', 'lakemoon', 'cloud', 'rock_a', 'rock_b', 'rock_c'}
    for s, y in zip(o, h):
        if y < .05 and s[0] not in ok: wet.append((s[0], round(s[1]), round(s[3])))
        if s[2] < y - 9 * s[5] - 3: far.append((s[0], round(s[1]), round(s[3]), round(s[2] - y, 1)))
    return wet, far

if __name__ == '__main__':
    L = shape(); L['bridges'] = land.BRIDGES; B = pl.buildings(L); ld, L['built'] = pl.pads(L['land'], L['sd'], B); H = land.finish(ld, L['sd'], L['deep'], L['bank']); H = np.round((H + 20) * 100) / 100 - 20; land.tick('level ground for %d buildings' % len(B))
    F = fields.Fields(L, H, L['built']); land.tick('%d fields: meadow, wheat, green, ploughed, stubble = %s' % (F.use.sum(), F.have.astype(int))); G, places, doors, X_ = pl.everything(L, H, B, F); land.tick('places'); n = green.grow(G, F, L, H, places); land.tick('growing: ' + str(n))
    td = np.hypot(X - 500, Z + 88); town = .50 * ss(150, 60, td + 22 * fbm(X, Z, 40, 3, 601)); town = np.maximum(town, .95 * ss(30, 22, np.hypot((X - 549) * .92, Z + 105) + 3 * fbm(X, Z, 12, 2, 603))); a = np.hypot(X + 700, Z - 676); town = np.maximum(town, .55 * ss(84, 40, a + 18 * fbm(X, Z, 30, 3, 607))); town = np.maximum(town, .5 * L['built'] * ss(-.2, .4, fbm(X, Z, 16, 2, 609))); ground, crops = fields.maps(F, L, H, town); land.tick('paint')
    write(H, ground, crops, G, places, doors, L); bad = table(G); wet, deep = check(G, H, L); print('  standing in water:', wet[:12], len(wet)); print('  sunk:', deep[:12], len(deep)); col = draw.colour(H, ground, crops); draw.sheet(H, col, G, places, L, F); land.tick('pictures')
    for w in ('sill', 'farmhouse', 'town', 'castle', 'mother', 'den0', 'den1', 'den2'): p = places[w]; print('  %-10s %8.2f %7.2f %8.2f  yaw %.0f' % (w, *p[1:4], p[5]))
    if bad: print('TOO FEW:', bad); sys.exit(1)
    assert 9000 <= len(G.out) <= 14000, len(G.out)
