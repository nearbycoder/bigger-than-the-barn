"""Everything that grows, and what divides it: hedges, woods, reeds, flowers, stones."""
from util import *
from kit import *
from fields import *
TAU = np.pi * 2

def sample(prob, step, rng, limit):
    """Places on a loose grid where prob (0..1, a grid map) says yes; the nearest to the farm first, never more than limit."""
    n = int(4000 / step); g = (np.arange(n) + .5) * step - 2000; x, z = np.meshgrid(g, g); x = x.ravel() + rng.uniform(-.42, .42, n * n) * step; z = z.ravel() + rng.uniform(-.42, .42, n * n) * step; p = pick(prob, x, z); k = p > 0; x, z, p = x[k], z[k], p[k]
    if p.sum() > limit: p = p * (limit / p.sum())
    m = rng.random(len(p)) < p; return x[m], z[m]

def grow(G, F, L, H, places):
    rng = np.random.default_rng(909); sd, far = L['sd'], np.hypot(X, Z); near_ = ss(1700, 700, far); count = {}
    def note(k, n=1): count[k] = count.get(k, 0) + n
    # ---- what stands between the fields
    gates = 0
    for line, a, b in F.borders():
        d0 = np.hypot(line[:, 0], line[:, 1]).min(); mid = line[len(line) // 2]; hi = float(pick(H, mid[:1], mid[1:])[0]); u = rng.random(); kind = 'fieldwall' if u < .16 + (.4 if hi > 34 else 0) else 'fence' if u < .36 + (.4 if hi > 34 else 0) else 'hedge'
        if d0 < 170: kind = ('fence', 'fieldwall', 'hedge', 'hedge')[rng.integers(4)]
        if d0 > 620 and rng.random() < .30: continue
        sc = {'hedge': 1.3 if d0 < 220 else 1.95 if d0 < 560 else 2.4, 'fence': 1.0 if d0 < 300 else 1.55, 'fieldwall': 1.0 if d0 < 300 else 1.6}[kind]; step = 3.0 * sc * (.97 if kind != 'hedge' else .95); s = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(line, axis=0).T))]); n = int(s[-1] / step)
        if n < 2: continue
        off = (s[-1] - n * step) / 2; gap = rng.integers(1, n) if n > 5 and rng.random() < .75 else -1; t = off + (np.arange(n + 1)) * step; px, pz = np.interp(t, s, line[:, 0]), np.interp(t, s, line[:, 1]); mx, mz = (px[1:] + px[:-1]) / 2, (pz[1:] + pz[:-1]) / 2; ok = (pick(sd, mx, mz) > 9) & (pick(F.roadd, mx, mz) > 1.6) & (pick(F.slope, mx, mz) < .42) & (pick(F.dense, mx, mz) < .5) & (pick(L['built'], mx, mz) < .3) & (np.hypot(mx, mz) > 58)
        ha, hb = G.hs(px[:-1], pz[:-1]), G.hs(px[1:], pz[1:]); hm = G.hs(mx, mz)
        for i in range(n):
            if not ok[i]: continue
            dx, dz = px[i + 1] - px[i], pz[i + 1] - pz[i]; l = np.hypot(dx, dz); yaw = -np.degrees(np.arctan2(dz, dx)); k, ss_ = kind, sc
            if i == gap: k, ss_ = 'gate', min(sc, 1.55); gates += 1
            if not G.free(mx[i], mz[i], .7): continue
            r = (hb[i] - ha[i]) / l; up = np.array([-r * dx / l, 1, -r * dz / l]); up /= np.linalg.norm(up); y = (ha[i] + hb[i]) / 2 if k != 'hedge' else min(hm[i], (ha[i] + hb[i]) / 2) - .06; G.add(k, mx[i], y, mz[i], yaw + (180 if rng.random() < .5 and k == 'hedge' else 0), ss_ * (1 + rng.uniform(-.07, .1) if k == 'hedge' else 1), tuple(up)); note(k)
            for q in (-.25, .25): G.take(mx[i] + dx * q, mz[i] + dz * q, .9)
        if kind == 'hedge' and rng.random() < .8:   # a tree let stand in the hedge
            for i in range(rng.integers(1, 3)): j = rng.integers(0, len(line)); x, z = line[j]; pick(L['built'], line[j:j + 1, 0], line[j:j + 1, 1])[0] < .2 and np.hypot(x, z) > 60 and pick(F.roadd, line[j:j + 1, 0], line[j:j + 1, 1])[0] > 3 and G.put(('oak', 'oak', 'birch', 'bush')[rng.integers(4)], x, z, None, rng.uniform(.85, 1.3), r=1.0) and note('hedge tree')
    # ---- the big old oak over the first den, and orchards
    a = np.radians(51); G.put('oak', -42 - np.sin(a) * 6.2, -34 - np.cos(a) * 6.2, 40, 1.45, force=True, r=2.5, dy=-.15); G.put('oak', 34, 60, 0, 1.3); G.put('oak', -30, -58, 0, 1.2); G.put('willow', 176, 178, 0, 1.1)
    for x, z, r in ORCHARDS:
        k = 0
        for i in range(-6, 7):
            for j in range(-6, 7):
                u, v = i * 8.6 * .94 - j * 8.6 * .34, i * 8.6 * .34 + j * 8.6 * .94
                if np.hypot(u, v) < r and k < 16: k += G.sd(x + u, z + v) > 8 and pick(F.roadd, np.array([x + u]), np.array([z + v]))[0] > 3 and G.put('appletree', x + u + rng.uniform(-.7, .7), z + v + rng.uniform(-.7, .7), None, float(1 + rng.uniform(-.08, .08)), r=2.3) is not None
        note('appletree', k)
    # ---- haystacks and bales in the stubble
    ids = [q for q in np.flatnonzero(F.use) if F.kind[q] in (STUBBLE, WHEAT)]; ids.sort(key=lambda q: np.hypot(*F.p[q])); hs = 0
    for q in ids:
        x0, z0 = unwarp(F.p[q:q + 1, 0], F.p[q:q + 1, 1]); x0, z0 = x0[0], z0[0]; an = F.angle[q]
        for i in range(-2, 3):
            for j in range(-1, 2):
                if F.kind[q] == STUBBLE: u, v = i * 15, j * 21; x, z = x0 + u * np.cos(an) - v * np.sin(an), z0 + u * np.sin(an) + v * np.cos(an); big = (i + j) % 3 == 0 and hs < 26; skip = not big and (np.hypot(x, z) > 620 or rng.random() < .5); w, bd, _ = F.edge(np.array([x]), np.array([z])); not skip and w[0] == q and bd[0] > 5 and pick(F.ok, w * 0 + x, w * 0 + z)[0] and G.put('haystack' if big else 'hay', x, z, np.degrees(-an) + rng.uniform(-12, 12), 1 + rng.uniform(-.08, .08), .3 if big else .8) and (note('haystack' if big else 'hay field')); hs += big
    # animals in the meadows
    for q in [q for q in np.flatnonzero(F.use) if F.kind[q] == MEADOW][:26]:
        x0, z0 = unwarp(F.p[q:q + 1, 0], F.p[q:q + 1, 1]); kind = ('sheep', 'cow')[rng.integers(2)]
        for _ in range(rng.integers(2, 5)): x, z = x0[0] + rng.uniform(-28, 28), z0[0] + rng.uniform(-28, 28); w, bd, _ = F.edge(np.array([x]), np.array([z])); w[0] == q and bd[0] > 4 and G.put(kind, x, z, None, 1 + rng.uniform(-.08, .08), .6) and note(kind)
    # ---- woods
    den = F.dense * near_ ** .5 * .92 + .10 * ss(.0, .16, F.wood) * near_; x, z = sample(den * ss(1930, 1840, np.maximum(np.abs(X), np.abs(Z))), 11.5, rng, 4500); h = G.hs(x, z); dn = pick(F.dense, x, z); no = fbm(x, z, 170, 3, 501); mm = pick(L['mother'], x, z); sdv = pick(sd, x, z)
    for i in range(len(x)):
        r = np.hypot(x[i], z[i]); hi = h[i] > 96 + 40 * no[i] or mm[i] > 12; k = 'pine' if hi or (no[i] < -.42) else 'birch' if (no[i] > .22 or (dn[i] < .45 and rng.random() < .4)) else 'oak'; s = rng.uniform(.8, 1.3) * (1.0 if k != 'oak' else 1.12) * (1 + .35 * ss(900, 1600, r)); G.put(k, x[i], z[i], None, s, r=1.6 if k != 'oak' else 2.2, dy=-.12) and note(k)
    # undergrowth: at the edges, and near where a small dragon goes
    e = ss(.02, .16, F.wood) * ss(.75, .35, F.dense) * ss(1100, 350, far); x, z = sample(e, 9, rng, 620)
    for u, v in zip(x, z): G.put(('bush', 'bush', 'fern', 'stump', 'log')[int(rng.choice(5, p=[.55, .17, .2, .04, .04]))], u, v, None, rng.uniform(.8, 1.7), .4) and note('bush')
    e = F.dense * ss(520, 120, far); x, z = sample(e, 7, rng, 520)
    for u, v in zip(x, z): G.put(('fern', 'mushroom', 'fern', 'log', 'tallgrass', 'mushroom')[rng.integers(6)], u, v, None, rng.uniform(.8, 1.5), .6, r=.3) and note('fern')
    # ---- water's edge
    x, z = sample(((sd > 5) & (sd < 15)) * (F.roadd > 4) * (H > .3) * ss(-.05, .3, fbm(X, Z, 120, 2, 511)) * ss(170, 220, np.hypot(X - 470, Z + 80)) * ss(1500, 1200, far), 11, rng, 170)
    for u, v in zip(x, z): G.put('willow', u, v, None, rng.uniform(.8, 1.25), r=2.8) and note('willow')
    shal = ((H > -.75) & (H < .10)) * ss(.0, .28, fbm(X, Z, 70, 3, 521)) * ss(1500, 1100, far) * ss(6, 20, np.minimum.reduce([np.hypot(X - b[0], Z - b[1]) for b in L['bridges']])); x, z = sample(shal * 1.0, 3.4, rng, 900)
    for u, v in zip(x, z): hh = G.h(u, v); -1.0 < hh < .25 and G.free(u, v, .4) and (G.take(u, v, .4), G.add('reeds', u, hh - .05, v, rng.uniform(0, 360), rng.uniform(.75, 1.35)), note('reeds'))
    x, z = sample(((H > -1.5) & (H < -.45)) * ss(.08, .36, fbm(X, Z, 60, 3, 531)) * ss(1500, 1100, far) * (np.hypot(X - 470, Z + 80) > 60) * 1.0, 3.0, rng, 330)
    for u, v in zip(x, z): G.h(u, v) < -.3 and G.free(u, v, .5) and (G.take(u, v, .5), G.add('lily', u, .0, v, rng.uniform(0, 360), rng.uniform(.8, 1.6)), note('lily'))
    # ---- flowers in drifts, never evenly
    dr = ss(.18, .5, fbm(X, Z, 46, 3, 541)) * ss(.02, .2, fbm(X, Z, 260, 2, 545) + .1) * (sd > 5) * (F.roadd > .5) * (F.dense < .3) * ss(900, 120, far) * (F.slope < .4) * (H < 120); x, z = sample(dr, 3.1, rng, 1150); wh, bd, _ = F.edge(x, z); crop = F.use[wh] & np.isin(F.kind[wh], (WHEAT, GREEN, PLOUGH, STUBBLE)) & (bd > 3); tone = fbm(x, z, 90, 2, 551)
    for i in range(len(x)):
        if crop[i] and not (F.kind[wh[i]] == WHEAT and rng.random() < .25): continue
        G.put('flowers_a' if tone[i] > .05 or crop[i] else 'flowers_b', x[i], z[i], None, rng.uniform(.8, 1.5), .5, r=.35) and note('flowers')
    for u, v, r, n in ((0, -8, 9, 22), (-10, -11, 6, 10), (22, -42, 8, 18), (-40, -30, 9, 20), (0, 0, 60, 60)):
        for _ in range(n): a, q = rng.uniform(0, TAU), r * np.sqrt(rng.random()); x, z = u + np.cos(a) * q, v + np.sin(a) * q; pick(F.roadd, np.array([x]), np.array([z]))[0] > .3 and G.put(('flowers_b', 'flowers_a', 'tuft', 'flowers_b')[rng.integers(4)], x, z, None, rng.uniform(.8, 1.4), .5, r=.3) and note('flowers')
    # ---- stones: under cliffs, on the heights, along the river
    st = np.clip(ss(.55, .95, F.slope) * .5 + ss(.35, .8, F.slope) * ss(20, 60, L['mother']) * .25 + ss(22, 60, L['crag']) * ss(150, 70, L['crag']) * .8 * (L['crag'] > 0), 0, 1) * ss(1650, 1100, far) * (sd > 3) * (F.roadd > 3) * (1 - L['built']); x, z = sample(st, 13, rng, 520)
    for u, v in zip(x, z): k = ('boulder', 'rock_b', 'rock_a', 'boulder')[rng.integers(4)]; G.put(k, u, v, None, rng.uniform(.8, 2.0) if k != 'boulder' else rng.uniform(.6, 1.8), .8, dy=-.15) and note('rocks')
    x, z = sample(((sd > -5) & (sd < 7)) * ss(.05, .4, fbm(X, Z, 60, 3, 561)) * ss(1300, 500, far), 6, rng, 300)
    for u, v in zip(x, z): G.free(u, v, .5) and (G.take(u, v, .5), G.add(('rock_a', 'rock_b', 'rock_c')[rng.integers(3)], u, G.h(u, v) - .12, v, rng.uniform(0, 360), rng.uniform(.7, 1.7), tuple(G.n(u, v))), note('river stones'))
    # tall grass by walls and in rough corners near the farm
    x, z = sample(ss(.1, .4, fbm(X, Z, 34, 2, 571)) * ss(330, 60, far) * (F.roadd > 1) * (sd > 4) * (F.dense < .4), 5, rng, 240)
    for u, v in zip(x, z): G.put('tallgrass', u, v, None, rng.uniform(.8, 1.3), .5, r=.4) and note('tallgrass')
    for _ in range(26): a, q = rng.uniform(0, TAU), rng.uniform(20, 48); x, z = 655 + np.cos(a) * q, -985 + np.sin(a) * q; G.put(('birch', 'pine', 'bush', 'rock_b', 'willow')[rng.integers(5)], x, z, None, rng.uniform(.7, 1.1), r=1.4)
    return count
