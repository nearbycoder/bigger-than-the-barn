"""What stands where. First the buildings (they get level ground), then everything on and around them."""
from collections import Counter
from util import *
from kit import *
import land
R = np.random.default_rng(1412)
def pm(k=.08): return float(1 + R.uniform(-k, k))
TAU = np.pi * 2

# ================================================================ buildings: kind, x, z, yaw, and which door people use
def road_side(L, name, t0=0.0, t1=1.0):
    w, p = L['roads'][name]; s = np.linspace(0, 1, len(p)); m = (s >= t0) & (s <= t1); q = p[m]; t = np.gradient(q, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); return w, q, t
def buildings(L):
    B = []; G = Ground(L['land'], L); roads = L['roads']
    allr = np.vstack([np.c_[p[:, :2], np.full(len(p), w)] for w, p in roads.values()])
    def fits(kind, x, z, yaw, gap=1.0, road=.8):
        hx, hz, _ = half(kind); a = np.radians(yaw); c, s = np.cos(a), np.sin(a)
        for u in (-1, 0, 1):
            for v in (-1, 0, 1):
                px, pz = x + u * hx * c + v * hz * s, z - u * hx * s + v * hz * c
                if G.sd(px, pz) < 3: return False
                if (np.hypot(allr[:, 0] - px, allr[:, 1] - pz) - allr[:, 2]).min() < road: return False
        return G.clear(x, z, yaw, hx, hz, gap)
    def put(kind, x, z, yaw, sure=False, gap=1.0, road=.8, soft=8, level=None):
        hx, hz, _ = half(kind)
        if not sure and not fits(kind, x, z, yaw, gap, road): return False
        G.block(x, z, yaw, hx, hz, gap * .5); B.append(dict(kind=kind, x=float(x), z=float(z), yaw=float(yaw), r=max(hx, hz), soft=soft, level=level)); return True
    def row(name, kinds, t0=0, t1=1, step=4.0, sides=(1, -1), gap=1.2, back=1.4, most=99):
        w, q, t = road_side(L, name, t0, t1); done = 0
        for side in sides:
            i = 0
            mine = 0
            while i < len(q) and kinds and mine < most:
                nx, nz = -t[i, 1] * side, t[i, 0] * side; ok = False
                for kind in dict.fromkeys(kinds[:4]):
                    d = w + back + half(kind)[1] + R.uniform(0, .8); x, z = q[i, 0] + nx * d, q[i, 1] + nz * d; yaw = face(-nx, -nz) + R.uniform(-4, 4)
                    if put(kind, x, z, yaw, gap=gap): kinds.remove(kind); ok = True; mine += 1; break
                i += max(1, int((half(kind)[0] * 1.6 if ok else step) / 3))
    # --- the farm
    put('farmhouse', 0, 0, 180, True, level=6.0); put('barn', 62, 28, 222, True, level=6.0); put('shed', -21, 5, 118, True); put('outhouse', -17, 17, 140, True); put('granary', 40, 48, 190, True); put('dovecote', 28, 30, 200, True)
    # --- the big single things
    put('windmill', -262, 193, 150, True, soft=16); put('mill', 336.4, 130, 180, True, soft=5, level=.75); put('gatehouse', 322, -75.5, 268, True, soft=8); put('church', 372, -128, 90, True, soft=12); put('townhall', 596, -122, 292, True, soft=10); put('abbey', -350, -1150, 25, True, soft=20); put('stonering', 900, -350, 10, True, soft=14)
    put('bandstand', 575, -176, 0, True, soft=6); put('viaduct', 1150, 300, 0, True, soft=0, level='none')
    for x, z, y, s in land.BRIDGES: B.append(dict(kind='bridge', x=x, z=z, yaw=y, r=14 * s, soft=0, level='none', scale=s)); G.block(x, z, y, 14 * s, 3.4 * s)
    # --- the castle: a ship of walls with its bow to the west, gate towards the farm
    cx, cz, cy = -732., 684., 104.; a = np.radians(cy)
    def w(lx, lz): return cx + lx * np.cos(a) + lz * np.sin(a), cz - lx * np.sin(a) + lz * np.cos(a)   # lz = out through the gate
    S, D = 58.0, 36.0; corner = [(S, D), (-S, D), (-S, -D), (0, -D - 42.7), (S, -D)]
    def wall_run(p, q, n):
        dx, dz = (q[0] - p[0]), (q[1] - p[1]); l = np.hypot(dx, dz); out = (dz / l, -dx / l); mid = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
        if out[0] * mid[0] + out[1] * (mid[1] + 8) < 0: out = (-out[0], -out[1])
        for i in range(n): t = .5 + (i - (n - 1) / 2) * 20.0 / l; x, z = w(p[0] + dx * t, p[1] + dz * t); put('wall', x, z, cy + face(*out), True, soft=6, level=94.6)
    for i, (lx, lz) in enumerate(corner): x, z = w(lx, lz); put('tower', x, z, cy + face(lx, lz), True, soft=6, level=94.6)
    for lx in (-42.2, -22.2, 22.2, 42.2): x, z = w(lx, D); put('wall', x, z, cy, True, soft=6, level=94.6)
    x, z = w(0, D); put('gatehouse', x, z, cy, True, soft=6, level=94.6); wall_run(corner[1], corner[2], 3); wall_run(corner[4], corner[0], 3); wall_run(corner[2], corner[3], 3); wall_run(corner[3], corner[4], 3); x, z = w(0, -24); put('keep', x, z, cy, True, soft=6, level=94.6)
    for lx, lz, k, y in ((-46, 6, 'townhouse_b', 90), (-46, -10, 'forge', 90), (46, 4, 'granary', 270), (45, -13, 'townhouse_a', 270)): x, z = w(lx, lz); put(k, x, z, cy + y, True, soft=4, level=94.6)
    CAS = dict(w=w, yaw=cy)
    for lx, lz, k, y in ((62, 58, 'watchtower', 20), (-66, 70, 'watchtower', -30)): x, z = w(lx, lz); put(k, x, z, cy + y, True, soft=5, level=94.4)
    for lx, lz, y in ((-34, 92, 8), (-52, 88, 14), (38, 90, -10), (54, 80, -16)): x, z = w(lx, lz); put('trebuchet', x, z, cy + y, True, soft=5, level=94.2)
    for x, z, y, k in ((-236, -52, 60, 'watchtower'), (246, -330, 70, 'watchtower'), (860, 268, 200, 'watchtower')): put(k, x, z, y, True, soft=8)
    # --- the town
    for x, z, y, k in ((566, -62, 184, 'inn'), (432, -99, 4, 'inn'), (520, -62, 180, 'townhouse_c'), (536, -61, 178, 'townhouse_a'), (586, -61, 186, 'townhouse_c'), (570, -122, 270, 'x')):
        if k != 'x': put(k, x, z, y, True)
    for x, z, y, k in ((529, -98, 60, 'townhouse_a'), (523, -112, 88, 'townhouse_b'), (524, -126, 92, 'townhouse_c'), (577, -146, 330, 'townhouse_a'), (562, -150, 270, 'townhouse_b')): put(k, x, z, y)
    pool = ['townhouse_a'] * 14 + ['townhouse_c'] * 11 + ['townhouse_b'] * 14; R.shuffle(pool); pool = list(pool)
    row('farm-town', pool, .80, .97, gap=.4, most=3); row('quay-north', pool, .10, .9, gap=.5, most=5); row('quay-east', pool, .1, 1, gap=.5, most=3); row('market-lane', pool, .30, .66, gap=.4, most=4); row('quay-south', pool, .15, 1, gap=.4, most=4); row('church-lane', pool, .2, 1, gap=.6, most=2); row('high-street', pool, .52, .98, gap=.4, most=4); row('north-town', pool, .45, .95, gap=.6, most=3); row('east-lane', pool, .10, .4, gap=.6, most=3); row('mill-lane-2', pool, .80, 1, gap=.6, most=3)
    print('  town houses that found no room:', len(pool)); put('forge', 494, 66, 200)
    row('mill-lane-2', ['cottage', 'forge', 'cottage', 'cottage', 'cottage'], .3, .85, gap=3, back=3, step=16); row('market-lane', ['cottage'] * 5, .55, .92, gap=2.5, back=2.5, step=12); row('farm-town', ['cottage'] * 4, .62, .86, gap=6, back=3, step=26); row('viaduct-road', ['cottage'] * 3, .0, .7, gap=4, back=3, step=16)
    # --- hamlets and the farms next door
    row('west-road', ['cottage', 'granary', 'cottage', 'cottage', 'dovecote', 'cottage'], .56, .78, gap=4, back=3, step=14); row('sw-road', ['cottage', 'cottage', 'cottage', 'dovecote', 'cottage'], .22, .55, gap=4, back=3, step=16); row('abbey-road', ['cottage'] * 4, .80, .97, gap=4, back=3, step=18); row('abbey-west', ['cottage', 'cottage'], .2, .9, gap=6, back=3, step=30)
    row('north-road', ['cottage', 'cottage', 'cottage', 'cottage', 'dovecote'], .55, 1, gap=5, back=3, step=16); row('viaduct-road-2', ['cottage', 'cottage', 'dovecote', 'cottage'], .15, .6, gap=5, back=3, step=20); row('viaduct-road-3', ['cottage', 'cottage', 'granary', 'cottage'], .25, .75, gap=6, back=3, step=30); row('shore-road', ['cottage', 'cottage', 'cottage', 'dovecote'], .35, 1, gap=4, back=3, step=18); row('lake-west', ['cottage'] * 4, .5, 1, gap=4, back=3, step=18); row('castle-road', ['cottage'] * 2, .02, .2, gap=3, back=2.5, step=10)
    FARMS = []
    for x, z, y in ((-196, 34, 180), (152, -96, 10), (-300, -372, 40), (760, -150, 300), (-470, 120, 170), (260, 250, 200)):
        for dx, dz in ((0, 0), (20, 10), (-20, 12), (10, -26), (-24, -20), (30, 30), (-36, 30), (0, 44), (44, -10)):
            a = np.radians(y); bx, bz = x + dx, z + dz; hx, hz = bx + 24 * np.cos(a) + 6 * np.sin(a), bz - 24 * np.sin(a) + 6 * np.cos(a)
            if fits('barn', bx, bz, y, 2, 3) and fits('cottage', hx, hz, y - 40, 2, 3): put('barn', bx, bz, y, True, 2, soft=12); put('cottage', hx, hz, y - 40, True, 2); FARMS.append((bx, bz, y)); break
    put('windmill', -520, -552, 60, True, soft=16); put('windmill', 902, 524, 220, True, soft=16); put('windmill', 420, 240, 200, soft=16); put('church', -640, 118, 90, True, soft=14)
    L['castle'] = CAS; L['farms'] = FARMS; print('  buildings', dict(Counter(b['kind'] for b in B))); return B

def pads(land_, sd, B):
    """Level ground under every building."""
    h = land_.copy(); built = np.zeros_like(h)
    for b in B:
        if b['level'] == 'none': continue
        r = b['r'] + 1.0; o = r + b['soft']; i0, i1 = int(grid(b['x'] - o - 8)), int(grid(b['x'] + o + 8)) + 2; j0, j1 = int(grid(b['z'] - o - 8)), int(grid(b['z'] + o + 8)) + 2; sl = np.s_[max(0, j0):j1, max(0, i0):i1]; d = np.hypot(X[sl] - b['x'], Z[sl] - b['z'])
        y = b['level'] if b['level'] is not None else float(h[sl][d < max(r, 5)].mean()); b['y'] = y; w = 1 - ss(r + 1.5, o + 2, d); h[sl] = lerp(h[sl], y, w); built[sl] = np.maximum(built[sl], 1 - ss(r + 1, r + 7, d))
    return h, built

# ================================================================ everything else
def everything(L, H, B, F, log=print):
    G = Ground(H, L); rng = R; places, doors = {}, []; IT = {}
    def P(id, x, z, r, yaw=0, y=None): places[id] = (id, x, G.h(x, z) if y is None else y, z, r, yaw % 360)
    # braziers first: they are counted in the order they stand here
    cw = L['castle']['w']; vp = [(-232, 214), (36, -300), (cw(70, 30)), (cw(-70, 96)), (930, -322), (-566, -520), (655, -985), (-390, -1118), (1086, 322), (-800, -130), (925, 498), (-560, 1230), (360, 1480), (-1290, -800)]
    for i, (x, z) in enumerate(vp): G.put('brazier', x, z, rng.uniform(0, 360), 1.0, force=True, r=2.2); P('brazier%d' % i, x, z, 6)
    # buildings
    for b in B:
        s = b.get('scale', 1.0); hx, hz, _ = half(b['kind']); G.block(b['x'], b['z'], b['yaw'], hx * s, hz * s, .3)
        y = {'bridge': 0.0, 'viaduct': 0.0}.get(b['kind'], b.get('y', 0)); y = 0.0 if b['kind'] in ('bridge', 'viaduct') else G.h(b['x'], b['z']); it = G.add(b['kind'], b['x'], y - (.05 if b['kind'] not in ('bridge', 'viaduct') else 0), b['z'], b['yaw'], s); IT.setdefault(b['kind'], []).append(it)
        dr = {'farmhouse': (1.8, 5.2), 'cottage': (.35, 3.3), 'inn': (0, hz + .8), 'townhouse_a': (0, hz + .8), 'townhouse_b': (0, hz + .8), 'townhouse_c': (0, hz + .8), 'mill': (0, hz + 1), 'church': (0, hz + 1.5), 'townhall': (0, hz + 1), 'forge': (0, hz + 1), 'gatehouse': (0, hz + 3)}.get(b['kind'])
        if dr: q = G.at(it, dr[0], 0, dr[1]); doors.append((b['kind'], q[0], G.h(q[0], q[2]), q[2], 1.2, b['yaw'] % 360)); G.take(q[0], q[2], 1.1)
    for k, (x, z, yaw, s) in land.DENS.items(): P(k, x, z, [8, 42, 300][int(k[3])], yaw, land.DEN_Y[k]); a = np.radians(yaw); G.take(x, z, 5.6 * s); [G.take(x + np.sin(a) * d * s, z + np.cos(a) * d * s, 4.2 * s) for d in (5, 9, 13)]
    fh, barn = IT['farmhouse'][0], IT['barn'][0]
    # roads stay clear
    rd_free = lambda x, z, w=.6: float(pick(F.roadd, np.array([float(x)]), np.array([float(z)]))[0]) > w

    # ------------------------------------------------ act 1: round the farmhouse
    a1 = lambda it, kind, x, z, y=None, yaw=None, s=None: G.on(it, kind, x, z, y, yaw, s or pm())
    zs = 3.08; sill = G.at(fh, -1.25, 1.1, zs + .02); places['sill'] = ('sill', sill[0], sill[1], sill[2], 2.5, 180.)
    a1(fh, 'spoon', -1.25, zs + .02, 1.1, 78, 1.0); a1(fh, 'pie', -.74, zs, 1.1); a1(fh, 'teacup', -1.72, zs + .05, 1.1); a1(fh, 'thimble', -1.52, zs + .14, 1.1)
    a1(fh, 'pie', 4.55, zs, 1.1); a1(fh, 'jam', 4.95, zs + .05, 1.1); a1(fh, 'eggcup', 5.18, zs + .10, 1.1); a1(fh, 'spoon', 5.42, zs, 1.1, 85)
    a1(fh, 'bread', -5.55, 2.28, 1.1, 90); a1(fh, 'jam', -5.12, 2.30, 1.1); a1(fh, 'cheese', -4.94 - .02, 2.12, 1.1) if False else None; a1(fh, 'spoon', -5.32, 2.44, 1.1, 88)
    for x, ks in ((-1.25, ('candle', 'key')), (1.80, ('teddy', 'thimble')), (4.85, ('book', 'spectacles'))):
        for i, k in enumerate(ks): a1(fh, k, x + (-.26, .27)[i], zs - .06, 3.6, 0 if k == 'teddy' else None)
    # porch and doorstep
    for k, x, z, y in (('boot', 1.05, 4.35, .06), ('boot', 1.32, 4.72, .06), ('hat', 2.62, 4.2, .06), ('yarn', 2.45, 4.72, .06), ('key', 1.62, 3.42, .06)): a1(fh, k, x, z, y)
    def tab(kind, x, z, yaw=None, s=1.0, lean=0): it = G.put(kind, x, z, yaw, s, lean, force=True); return it
    def lay(it, items, spread=.30):
        """Things side by side on top of one other thing."""
        n = len(items); hx, hz, h = half(it[0]); h = {'birdbath': .98, 'stump': .5, 'crate': .73}.get(it[0], h)
        if it[0] in ('woodpile', 'chest'): return [G.put(k, *[G.at(it, (i - .5) * .5, 0, .95)[c] for c in (0, 2)], None, pm(), .7, force=True) for i, k in enumerate(items)]
        for i, k in enumerate(items): u = 0 if n == 1 else (i / (n - 1) - .5) * 2 * max(.05, hx - .16) * .95; a1(it, k, u, (.35 if i % 2 else -.35) * max(0, hz - .12), h)
    # the garden table: planks on two crates, two benches, tea for whoever comes
    gx, gz = -10.5, -11.5; c1 = tab('crate', gx - .54, gz, 2); c2 = tab('crate', gx + .54, gz, -3); lay(c1, ['teapot', 'teacup']); lay(c2, ['cheese', 'spoon']); b1 = tab('bench', gx, gz - 1.5, 0); b2 = tab('bench', gx, gz + 1.5, 180)
    sit = .46; a1(b1, 'cushion', -.45, .05, sit * (top('bench') / .9)); a1(b1, 'spectacles', .4, .05, sit * (top('bench') / .9)); a1(b2, 'hat', .4, .05, sit * (top('bench') / .9)); a1(b2, 'book', -.35, .05, sit * (top('bench') / .9))
    b3 = tab('barrel', gx + 2.7, gz + .8); lay(b3, ['candle']); b4 = tab('barrel', gx - 2.6, gz - .6); lay(b4, ['pan'])
    # washing day
    for x, z, y in ((-14, 11.5, 24), (-11, 14.5, 20)): G.put('laundry', x, z, y, pm(), force=True)
    for k, x, z in (('sock', -14.6, 10.4), ('sock', -12.7, 10.7), ('sock', -11.6, 13.4), ('sock', -9.6, 13.6), ('cushion', -15.6, 12.2), ('teddy', -12.6, 12.9), ('basket', -13.4, 12.9), ('hat', -9.3, 15.2), ('sock', -13.2, 14.6), ('yarn', -10.4, 11.9)): G.put(k, x, z, None, pm(), .8, force=True)
    # the picnic under the apple trees, everybody has gone to look at the river
    px, pz = 22, -42; P('picnic', px, pz, 7)
    for i, k in enumerate(('cushion', 'pie', 'cheese', 'bread', 'jam', 'apple', 'teacup', 'spoon', 'cushion', 'teapot', 'book', 'apple', 'eggcup', 'teacup', 'watch', 'hat')): a = i * 2.4; q = .55 + .30 * np.sqrt(i) * 1.15; G.put(k, px + np.cos(a) * q, pz + np.sin(a) * q, None, pm(), .8, force=True)
    G.put('basket', px + .1, pz + .05, 30, 1.2, force=True); G.take(px, pz, 2.6)
    for x, z in ((18.5, -46), (27, -45.5), (17.5, -38)): G.put('appletree', x, z, None, pm(), force=True, r=2)
    # on the shed roof: boys, a kite, and nobody owning up
    sh = IT['shed'][0]; rz = 1.88
    for k, x, z in (('teddy', -1.2, .5), ('boot', .3, .9), ('yarn', 1.3, .55), ('sock', .9, -.6), ('watch', -.4, 1.15), ('apple', -1.6, -.8)):
        a = np.radians(sh[4]); nz = .70 * np.sign(z); ny = .714; up = (nz * np.sin(a), ny, nz * np.cos(a)); G.on(sh, k, x, z, 3.62 - .24 * (1 - (x / 2.25) ** 2) - abs(z) * 1.005, None, pm(), up)
    ob = tab('crate', -23.6, 1.6, 30); lay(ob, ['candle', 'key']); wp = tab('woodpile', -19.6, 9.6, 28); lay(wp, ['boot', 'pan']); st = tab('stump', -25.5, 8.8); lay(st, ['spectacles'])
    oh = IT['outhouse'][0]; a1(oh, 'book', .15, .92, .1); a1(oh, 'candle', -.38, .9, .1)
    # the well, the bird bath, the gate, and a trail from the hollow oak
    w1 = G.put('well', 14.5, -9.5, 200, 1.0, force=True); G.put('pan', 13.0, -8.6, None, pm(), force=True); G.put('teacup', 15.8, -10.8, None, pm(), force=True); bb = tab('birdbath', -4.6, -9.2); lay(bb, ['key']); bb = tab('birdbath', 7.6, -8.4); lay(bb, ['watch'])
    for k, x, z in (('apple', -36.8, -29.8), ('thimble', -33.6, -27.0), ('apple', -30.8, -25.4), ('sock', -27.0, -22.4), ('spoon', -22.6, -19.4), ('eggcup', -18.4, -16.8), ('yarn', -15.2, -14.6), ('apple', -7.0, -8.0), ('thimble', -4.4, -6.4)): G.put(k, x, z, None, pm(), .8, force=True)
    # crates and barrels along the barn and the lane, each with something left on it
    for k, x, z, y, its in (('crate', 44.5, 14.5, 20, ['cheese', 'jam']), ('barrel', 46.2, 16.4, 0, ['watch']), ('crate', 34.0, 21.0, 60, ['bread', 'eggcup']), ('trough', 31.5, 9.5, 40, []), ('crate', 9.5, 9.5, 10, ['teapot', 'jam']), ('stump', 5.2, 12.8, 0, ['candle']), ('bench', -4.6, 6.4, 0, ['cushion', 'yarn']), ('barrel', 10.8, 3.6, 0, ['pie']), ('milestone', 9.4, -23.2, 20, []), ('stump', -31, -3, 0, ['hat']), ('woodpile', 12.4, 12.6, 100, ['teddy']), ('barrel', -8.6, 4.8, 0, ['pan']), ('crate', 52, -28, 15, ['apple', 'cheese']), ('stump', 40, -24, 0, ['book']), ('crate', -40, 18, 40, ['pie', 'spoon']), ('bench', 30, -20, 220, ['spectacles', 'bread']), ('stump', -28, 34, 0, ['teapot']), ('chest', 48.6, 38.6, 210, ['key', 'spectacles'])):
        it = tab(k, x, z, y)
        if its: lay(it, its) if k != 'bench' else [a1(it, q, (-.4, .4)[i], .05, .46 * top('bench') / .9) for i, q in enumerate(its)]
    # ------------------------------------------------ act 2: the yard
    def many(kind, pts, s=None, lean=.7, yaw=None, **k):
        for p in pts: G.put(kind, p[0], p[1], p[2] if len(p) > 2 else yaw, s or pm(), lean, **k)
    def scatter(kind, n, x, z, r0, r1, lean=.7, tries=14, scale=.08, wild=False, cond=None, yaw=None, gap=1.0, road=.6):
        got = 0
        for _ in range(n * tries):
            if got >= n: break
            a, q = rng.uniform(0, TAU), np.sqrt(rng.uniform(r0 ** 2, r1 ** 2)); u, v = x + np.cos(a) * q, z + np.sin(a) * q
            if not rd_free(u, v, road) or (cond and not cond(u, v)): continue
            hx, hz, _ = half(kind)
            if G.put(kind, u, v, yaw, pm(scale), lean, r=max(hx, hz) * gap): got += 1
        return got
    many('barrow', [(33, 5, 200), (50, 9, 120), (-26, 24, 60)]); many('cart', [(41, 27, 250), (70, 8, 30)]); many('churn', [(47.5, 11.5), (48.6, 12.2), (47.9, 13.0), (13.5, 5.5), (14.4, 6.3)]); many('barrel', [(52.3, 13.2), (53.2, 14.2), (17.5, 14.2)]); many('hay', [(58, 10, 20), (59.6, 11, 95), (61.5, 9.6, 40), (73, 40, 10), (74.6, 41.4, 60), (72.6, 42.6, 120), (55, 45, 0)], .9 + .1)
    many('trough', [(25, 14, 100), (84, 12, 60)]); many('plough', [(78, 20, 40), (-34, 40, 200)]); many('skep', [(-33, 50), (-35.6, 51.4), (-38, 53), (-41, 55.2)]); many('scarecrow', [(-30, 27, 170)]); scatter('pumpkin', 9, -31, 25, 1.4, 7); many('laundry', [(24, 38, 60), (-46, 30, 100)]); scatter('hen', 8, 24, -2, 3, 14); scatter('hen', 3, -10, 1, 7, 14); many('pig', [(80, 34), (82.5, 36), (79, 37.6), (84, 33)]); scatter('sheep', 7, -70, -70, 5, 34); scatter('cow', 5, 86, -40, 5, 34); scatter('goblet', 0, 0, 0, 1, 2)
    hb = half('barn'); q = G.at(barn, 0, top('barn') - .15, 0); G.add('weathervane', q[0], q[1], q[2], 40, pm()); q = G.at(fh, 1.8, 8.95, 0); G.add('weathervane', q[0], q[1], q[2], 120, .92); q = G.at(IT['granary'][0], 0, top('granary') - .1, 0); G.add('weathervane', q[0], q[1], q[2], 200, .95)
    for i, (x, z) in enumerate(((46.5, 20.5), (54.8, 9.2))): c = tab('crate', x, z, 30 * i + 12, 1.0); lay(c, [('lantern', 'cake')[i]])
    for x, z, k in ((3.6, -7.6, 'lantern'), (-6.6, -6.4, 'lantern'), (36.6, 12.4, 'lantern')): c = tab('barrel', x, z); lay(c, [k])
    c = tab('bench', 6.8, -12.2, 160); a1(c, 'cake', -.3, .05, .46 * top('bench') / .9); a1(c, 'goblet', .35, .05, .46 * top('bench') / .9)
    P('give0', *cw(0, 62), 60, L['castle']['yaw']); P('give1', 418, -72, 40); P('give2', 62, 28, 30, 222); P('give3', 549, -103, 34); P('give4', 24, -4, 34); places['give5'] = ('give5',) + places['sill'][1:]
    P('farmhouse', 0, 0, 40, 180); P('farmyard', 24, -4, 60); P('barn', 62, 28, 24, 222)
    # neighbours' farms
    for n, (bx, bz, y) in enumerate(L['farms']):
        scatter('hay', 4, bx, bz, 11, 24); scatter('hen', 3, bx, bz, 10, 22); scatter('churn', 2, bx, bz, 10, 18); scatter('barrel', 2, bx, bz, 10, 18); scatter('sheep' if n % 2 else 'cow', 5, bx, bz, 26, 60); scatter('pig', 2, bx, bz, 14, 30); scatter('pumpkin', 3, bx, bz, 14, 30); scatter('barrow', 1, bx, bz, 12, 24); scatter('cart', 1, bx, bz, 13, 26); scatter('scarecrow', 1, bx, bz, 26, 60); scatter('skep', 2, bx, bz, 18, 36); scatter('trough', 1, bx, bz, 12, 20); scatter('crate', 2, bx, bz, 11, 18); scatter('sack', 3, bx, bz, 11, 18); scatter('woodpile', 1, bx, bz, 12, 22)
        q = G.at(next(i for i in IT['barn'] if abs(i[1] - bx) < 1 and abs(i[3] - bz) < 1), 0, top('barn') - .15, 0); G.add('weathervane', q[0], q[1], q[2], rng.uniform(0, 360), pm())
        scatter('laundry', 1, bx, bz, 14, 30)
    # cottages: sills, steps, and what grandmothers leave to cool
    A1 = ['pie', 'bread', 'cheese', 'teapot', 'candle', 'jam', 'spoon', 'book', 'yarn', 'cushion', 'pan', 'teacup', 'apple', 'boot', 'hat', 'sock', 'teddy', 'watch', 'key', 'spectacles', 'eggcup', 'thimble']; j = 0; A2 = ['lantern', 'goblet', 'cake', 'churn', 'pumpkin', 'barrel', 'skep', 'barrow']; jj = 0
    IT['cottage'].sort(key=lambda i: np.hypot(i[1], i[3]))
    for n, it in enumerate(IT['cottage']):
        for sx in (-2.0, 2.35):
            if rng.random() < (.95 if n < 14 else .5): k = A1[j % 22]; j += 1; a1(it, k, sx + rng.uniform(-.2, .2), 2.66, .96)
        for (dx, dz) in ((-.75, 3.35), (1.5, 3.5)):
            if rng.random() < (.8 if n < 14 else .35): k = A1[j % 22]; j += 1; p = G.at(it, dx, 0, dz); G.put(k, p[0], p[2], None, pm(), .8, force=True)
        if n % 2 == 0: k = A2[jj % 8]; jj += 1; p = G.at(it, 3.4, 0, 4.2); G.put(k, p[0], p[2], None, pm(), .7, force=True)
        if n % 3 == 0: p = G.at(it, -3.0, 0, 4.4); G.put('bench', p[0], p[2], it[4], 1, force=True)
        if n % 4 == 1: p = G.at(it, -5.8, 0, 2.0); G.put('woodpile', p[0], p[2], it[4] + 90, 1, force=True)
        for _ in range(5): p = G.at(it, rng.uniform(-4.4, 4.4), 0, rng.choice([3.6, 4.0])); G.put(('flowers_a', 'flowers_b')[rng.integers(2)], p[0], p[2], None, pm(.2), .8)
        scatter('bush', 2, it[1], it[3], 6, 10, scale=.25)

    # ------------------------------------------------ act 3: the town
    sq = (549, -103); P('square', sq[0], sq[1], 22); P('town', 470, -80, 170); P('church', 386, -128, 24); P('mill', 336.4, 130, 18, 180); P('bridge', 470, -80, 18, 0, 5.0); P('square2', 418, -72, 18); G.put('statue', 541, -96, 200, 1.0, force=True); G.put('fountain', 556, -106, 0, 1.0, force=True)
    for i in range(22):
        a = i * 2.39996; q = 7.5 + 2.7 * np.sqrt(i); x, z = 549 + np.cos(a) * q, -105 + np.sin(a) * q * .9
        if rd_free(x, z, -.4): G.put('stall', x, z, face(549 - x, -105 - z) + 180, pm(), r=2.4)
    for x, z, y in ((512, -88, 0), (448, -88, 180), (424, -72, 180), (638, -78, 60), (492, -30, 90), (418, -90, 0), (548, -190, 90), (612, -30, 90)): G.put('stall', x, z, y, pm())
    many('carriage', [(533, -88, 100), (590, -92, 80), (400, -88, 95), (612, -100, 20), (610, 24, 5), (446, 8, 60)], lean=.3); cs = cw(12, 58); G.put('carriage', cs[0], cs[1], 104, pm(), force=True); cs = cw(-14, 8); G.put('carriage', cs[0], cs[1], 40, pm(), force=True)
    many('maypole', [(584, -190), (-585, 66), (300, 720), (1058, -600)], lean=0); many('bandstand', [(615, -395), (-600, 84), (1040, 250)], lean=0); many('statue', [(410, -112, 60), (-572, 78, 160)], lean=0); cs = cw(16, 14); G.put('statue', cs[0], cs[1], 104, 1, force=True); G.put('fountain', 415, -60, 0, 1); cs = cw(-16, 18); G.put('fountain', cs[0], cs[1], 0, 1, force=True); G.put('fountain', -320, -1108, 0, 1)
    many('well', [(560, -196), (432, -62), (494, -20), (-575, 40), (-262, -326), (-318, -1010), (320, 690), (890, 190), (1064, -560), (60, -740), (1385, 120)], lean=0)
    for kind in ('inn', 'forge', 'townhouse_b', 'townhouse_a'):
        for it in IT.get(kind, [])[:3 if kind != 'inn' else 2]: hx, hz, _ = half(kind); p = G.at(it, hx - .9, 0, hz + .6); G.add('signboot', p[0], p[1] + (2.6 if kind != 'forge' else 0), p[2], it[4], pm())
    chs = IT['church']; p = G.at(chs[0], 0, 0, half('church')[1] + 4)
    for it in chs: q = G.at(it, 5.5, 0, half('church')[1] + 2.4); G.put('bell', q[0], q[2], it[4] + 10, pm(), force=True)
    for x, z in ((-368, -1136), (600, -106), cw(20, 26)): G.put('bell', x, z, None, pm(), force=True)
    it = IT['mill'][0]; q = G.at(it, -5, 0, half('mill')[1] + 2); scatter('sack', 6, q[0], q[2], .5, 4); scatter('barrel', 3, q[0], q[2], 1, 6); scatter('goblet', 0, 0, 0, 1, 2)
    for kind, x, z in (('goblet', 545, -92), ('goblet', 560, -112), ('cake', 566, -100), ('lantern', 532, -104), ('goblet', 404, -118), ('goblet', -330, -1130), ('goblet', -345, -1126)): c = G.put('crate', x, z, None, 1, force=True); lay(c, [kind])
    cs = cw(9, 22); c = G.put('crate', cs[0], cs[1], None, 1, force=True); lay(c, ['goblet']); cs = cw(-7, 20); c = G.put('crate', cs[0], cs[1], None, 1, force=True); lay(c, ['cake', 'goblet'])
    # floating: boats, barges, a jetty for each shore
    def float_(kind, x, z, yaw, y=0.0, s=None): G.take(x, z, max(half(kind)[:2]) * .9); return G.add(kind, x, y, z, yaw, s or pm())
    def shore(x0, z0, dx, dz, want=0.0):
        """Walks from land to where the water starts."""
        l = np.hypot(dx, dz); dx, dz = dx / l, dz / l
        for t in np.arange(0, 260, 1.0):
            if G.sd(x0 + dx * t, z0 + dz * t) < want: return x0 + dx * t, z0 + dz * t
        return x0, z0
    J = [shore(x, z, dx, dz) + (dx, dz) for x, z, dx, dz in ((604, -400, 0, -1), (640, -400, .3, -1), (80, -905, 1, .05), (1075, -760, -1, -.2), (180, 150, .4, 1), (236, -250, -.1, -1), (655, -940, -.3, -1))]
    for i, (x, z, dx, dz) in enumerate(J):
        l = np.hypot(dx, dz); dx, dz = dx / l, dz / l; yaw = face(dx, dz); float_('jetty', x + dx * 3.4, z + dz * 3.4, yaw, 0, 1.0); float_('rowboat', x + dx * 6.5 - dz * 2.6, z + dz * 6.5 + dx * 2.6, yaw + 8, -.18)
        if i < 4: float_('rowboat', x + dx * 11 + dz * 3.4, z + dz * 11 - dx * 3.4, yaw + 64, -.18)
    places['jetty'] = ('jetty', J[0][0], .8, J[0][1], 8, 180.)
    for x, z, y in ((474, -112, 5), (451, -10, 30), (216, 158, 60), (500, -760, 100), (770, -820, 30), (420, -1040, 70)): float_('rowboat', x, z, y, -.18)
    for x, z, y in ((388, -218, 60), (462, -38, 12), (640, -640, 50), (330, -760, 120), (120, 300, 50), (790, -1060, 160)): float_('barge', x, z, y, -.75)
    # castle: camp outside the gate, colours everywhere
    P('castle', cw(0, 0)[0], cw(0, 0)[1], 170, L['castle']['yaw']); c0 = cw(0, 82); P('camp', c0[0], c0[1], 40, L['castle']['yaw'])
    for lx, lz in [(a, b) for a in range(-84, 85, 11) for b in (62, 76, 104)]:
        if abs(lx) > 9 and rng.random() < .7: x, z = cw(lx + rng.uniform(-2, 2), lz + rng.uniform(-3, 3)); G.sd(x, z) > 20 and G.h(x, z) > 90 and G.put('tent', x, z, L['castle']['yaw'] + rng.uniform(-40, 40), pm(.12), r=3.4)
    for lz in range(46, 118, 12):
        for lx in (-6.5, 6.5): x, z = cw(lx, lz); G.h(x, z) > 88 and G.put('banner', x, z, L['castle']['yaw'], pm(), force=True)
    for lx, lz in ((-13, 20), (13, 20), (-30, 24), (30, 24)): x, z = cw(lx, lz); G.put('banner', x, z, L['castle']['yaw'], 1, force=True)
    for lx, lz in ((-20, 84), (24, 74), (60, 100), (-74, 58), (14, 110)): x, z = cw(lx, lz); G.h(x, z) > 90 and (scatter('crate', 2, x, z, 1, 6), scatter('barrel', 2, x, z, 1, 6), scatter('hay', 1, x, z, 1, 7))
    many('catapult', [cw(-14, 98) + (110,), cw(22, 96) + (100,)], lean=0)
    # act 5
    P('mother', 150, 1400, 660, 180); P('lake', 560, -900, 450); P('abbey', -350, -1150, 34, 25); P('viaduct', 1150, 300, 48); P('stonering', 900, -350, 22); P('windmill', -262, 193, 16); P('snowcap', -1450, -900, 90); P('island', land.ISLAND[0], land.ISLAND[1], 60); P('orchard', *ORCH[0][:2], 30)
    def big(kind, x, z, yaw=None, dy=0, y=None, s=1.0): r = max(half(kind)[:2]); G.take(x, z, r * .8); G.add(kind, x, (G.h(x, z) if y is None else y) + dy, z, rng.uniform(0, 360) if yaw is None else yaw, s)
    big('snowcap', -1450, -900, dy=-3); big('crag', -1010, -620, dy=-4); big('crag', 1300, 600, dy=-4, s=.95); big('grove', -640, -760, dy=-2); big('grove', 640, 480, dy=-2, s=1.05); big('fieldroll', -176, -900, 40, dy=-.5); big('hill', 1200, -640, dy=-3); big('lakemoon', 420, -960, y=.06); big('cloud', 180, 40, 30, y=205); big('cloud', -520, -260, 100, y=250, s=1.04)
    # the mother: head, claws, wing and the plates down her spine
    big('mother_head', 560, 1010, 180, dy=-1.5); places['mother_head'] = ('mother_head', 560., G.h(560, 1010) - 1.5, 1010., 70., 180.); big('mother_wing', 246, 1058, 180, dy=-4); big('mother_claw', 372, 948, 185, dy=-2); big('mother_claw', -392, 770, 172, dy=-2, s=.8)
    for x, z, s, y in land.spines(): G.add('mother_spine', x, G.h(x, z) - 5 * s, z, y + 180, s, (0, 1, 0)); G.take(x, z, 9 * s)

    # ------------------------------------------------ along the lanes
    for (x, z) in ((12, -20), (-14, -22), (-96, -350), (545, -84), (640, 130), (-700, 30), (380, 196), (-338, -1070), (652, -170), (604, -430), (-262, 168), (-150, -520), (1108, 296), (900, -318)): scatter('signpost', 1, x, z, 3.2, 6, lean=0, road=.3, tries=60)
    for n, (w, p) in L['roads'].items():
        for i in range(20, len(p) - 10, 70): scatter('milestone', 1, p[i, 0], p[i, 1], w + .8, w + 1.6, lean=.2, road=.3)
    lamp = 0
    for n in ('high-street', 'quay-north', 'quay-east', 'market-lane', 'church-lane', 'quay-south', 'farm-town', 'north-town', 'east-lane'):
        w, p = L['roads'][n]; side = 1; t = np.gradient(p, axis=0)
        for i in range(3, len(p), 6):
            if np.hypot(p[i, 0] - 480, p[i, 1] + 85) > 168: continue
            l = np.hypot(*t[i]); x, z = p[i, 0] - t[i, 1] / l * (w + .7) * side, p[i, 1] + t[i, 0] / l * (w + .7) * side; side = -side; lamp += G.put('lamppost', x, z, face(p[i, 0] - x, p[i, 1] - z), 1.0, r=.5) is not None
    for n, dens in (('high-street', 5), ('market-lane', 7), ('quay-north', 9), ('farm-town', 7)):   # flags across the street
        w, p = L['roads'][n]
        for i in range(4, len(p) - 2, dens):
            if np.hypot(p[i, 0] - 500, p[i, 1] + 95) < 120: t = p[i + 1] - p[i]; q = G.add('bunting', p[i, 0], G.h(p[i, 0], p[i, 1]), p[i, 1], face(t[0], t[1]), 1.0)
    for a in range(8): an = a * TAU / 8; x, z = 549 + 13 * np.cos(an), -105 + 11 * np.sin(an); G.add('bunting', x, G.h(x, z), z, -np.degrees(an) + 90, 1.0)
    for x, z, y in ((534, -112, 90), (552, -92, 180), (563, -98, 250), (408, -100, 0), (510, -146, 40), (585, -168, 200), (612, -412, 180), (590, -416, 180), (66, -905, 90)): G.put('bench', x, z, y, 1.0)
    for it in chs:
        for i in range(8):
            for k in range(4): q = G.at(it, half('church')[0] + 4 + k * 3.1 + rng.uniform(-.3, .3), 0, -9 + i * 2.7 + rng.uniform(-.3, .3)); G.sd(q[0], q[2]) > 4 and rd_free(q[0], q[2], 1) and rng.random() < .85 and G.put('grave', q[0], q[2], it[4] + 90 + rng.uniform(-8, 8), pm(.15), .5)
    for i in range(16): q = (-388 + rng.uniform(-22, 22), -1186 + rng.uniform(-14, 14)); G.put('grave', *q, rng.uniform(-10, 10) + 25, pm(.2), .6)
    return G, places, doors, dict(shore=J, IT=IT, scatter=scatter, rd_free=rd_free)
from fields import ORCHARDS as ORCH
