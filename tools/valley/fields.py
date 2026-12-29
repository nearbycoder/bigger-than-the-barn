"""The patchwork: fields, their borders, what grows, where the woods are, and the two maps the ground is painted from."""
from scipy.spatial import cKDTree, Voronoi
from util import *
import land
MEADOW, WHEAT, GREEN, PLOUGH, STUBBLE, ORCHARD = range(6)
ORCHARDS = [(-38, 62, 34), (205, -40, 34), (-330, -262, 40), (720, -96, 40), (-566, 104, 36), (300, 210, 34)]
def warp(x, z): return x + 15 * fbm(x, z, 210, 2, 201), z + 15 * fbm(x, z, 210, 2, 211)
def unwarp(x, z):
    a, b = x, z
    for _ in range(4): u, w = warp(a, b); a, b = a - (u - x), b - (w - z)
    return a, b

class Fields:
    def __init__(s, L, H, build_r):
        rng = np.random.default_rng(77); s.L, s.H = L, H; size = 118.0; c, k = np.cos(.38), np.sin(.38); n = 22; g = np.stack(np.meshgrid(np.arange(-n, n + 1), np.arange(-n, n + 1)), -1).reshape(-1, 2) * [size * 1.12, size * .92]; g[:, 0] += .5 * size * (np.arange(len(g)) // (2 * n + 1) % 2); g = g + rng.uniform(-.30, .30, g.shape) * size; g = np.stack([g[:, 0] * c - g[:, 1] * k, g[:, 0] * k + g[:, 1] * c], -1); s.p = g[(np.abs(g) < 2300).all(1)]
        s.roadd = np.full(X.shape, 1e9)
        for w, p in L['roads'].values(): s.roadd = np.minimum(s.roadd, near(p)[0] - w)
        sd = L['sd']; gz, gx = np.gradient(H, C); s.slope = np.hypot(gx, gz); farm = np.hypot(X, Z); town = np.hypot(X - 470, Z + 80); cast = np.hypot(X + 720, Z - 680)
        s.wood = np.clip(1.5 * fbm(X, Z, 330, 4, 301) + .30 * ss(60, 170, H) - .06 + .5 * ss(.35, .7, s.slope) - .7 * ss(400, 210, farm) - .5 * ss(330, 190, town) - 1.0 * ss(330, 260, cast) + .3 * ss(1000, 1300, np.hypot(X, Z)), -1, 1)
        for x, z, r, v in ((-215, -205, 125, .9), (-420, 215, 120, .8), (80, -455, 90, .55), (655, -985, 60, .2), (-520, -560, 210, .7), (900, 520, 190, .7), (70, 560, 150, .8), (-900, 330, 180, .7), (1230, -420, 200, .7), (120, 340, 0, 0), (-900, -420, 220, .7), (-20, -950, 180, .6)):
            if r: s.wood = np.maximum(s.wood, v * ss(r, r * .55, np.hypot(X - x, Z - z) * (1 + .75 * fbm(X, Z, 130, 4, 305))))
        s.wood *= ss(6, 16, sd) * ss(3, 9, s.roadd) * ss(1.15, .8, s.slope) * ss(330, 235, H) * ss(4, 22, L['mother'] * 0 + 30) * (1 - build_r); s.wood[(L['mother'] > 15) & (H > 210)] *= .35
        s.dense = ss(.16, .42, s.wood)
        ok = (sd > 16) & (s.slope < .30) & (s.dense < .35) & (town > 178) & (cast > 330) & (L['mother'] < 5) & (H < 110)
        for d in land.DENS.values(): ok &= np.hypot(X - d[0], Z - d[1]) > 13 * max(1, d[3])
        s.ok = ok & (farm > 60); near_folk = np.minimum(farm - 60, np.minimum(town - 170, np.minimum(np.hypot(X + 480, Z + 90), np.minimum(np.hypot(X - 900, Z - 20), np.hypot(X + 420, Z + 860)) * 1.15) * 1.0)); wx, wz = warp(X, Z); s.wx, s.wz = wx, wz
        d, i = cKDTree(s.p).query(np.stack([wx.ravel(), wz.ravel()], -1), k=1); i = i.reshape(X.shape); cnt = np.bincount(i.ravel(), minlength=len(s.p)); good = np.bincount(i.ravel(), ok.ravel() * 1., minlength=len(s.p)) / np.maximum(cnt, 1); reach = np.bincount(i.ravel(), near_folk.ravel(), minlength=len(s.p)) / np.maximum(cnt, 1); sl = np.bincount(i.ravel(), s.slope.ravel(), minlength=len(s.p)) / np.maximum(cnt, 1)
        s.use = (good > .5) & (reach < 560) & (sl < .22) & (cnt > 60); s.kind = np.zeros(len(s.p), int); s.tint = rng.random(len(s.p)); ids = np.flatnonzero(s.use); tree = cKDTree(s.p)
        want = [.20, .30, .18, .15, .17]; have = np.zeros(5)
        for q in ids[np.argsort(np.hypot(*s.p[ids].T))]:   # neighbours should differ; keep to the shares
            nb = [s.kind[j] for j in tree.query(s.p[q], k=6)[1] if s.use[j] and have.sum() and j != q]; sc = [(have[m] + 1) / want[m] + 9 * nb.count(m) + rng.random() * 4 + (30 if m == PLOUGH and sl[q] > .15 else 0) for m in range(5)]; s.kind[q] = int(np.argmin(sc)); have[s.kind[q]] += 1
        for x, z, r in ORCHARDS:
            u, w = warp(np.array([float(x)]), np.array([float(z)])); q = tree.query([u[0], w[0]])[1]; s.kind[q] = ORCHARD if not s.use[q] else s.kind[q]
        gz2, gx2 = gx, gz; dirx = np.bincount(i.ravel(), gz2.ravel(), minlength=len(s.p)); dirz = np.bincount(i.ravel(), gx2.ravel(), minlength=len(s.p)); s.angle = np.mod(np.arctan2(dirx, dirz) + np.pi / 2 + rng.normal(0, .25, len(s.p)), np.pi)   # rows run along the slope
        s.have = have
    def edge(s, x, z):
        """Which field, how far to its border, and whose border that is."""
        wx, wz = warp(x, z); d, i = cKDTree(s.p).query(np.stack([np.ravel(wx), np.ravel(wz)], -1), k=4); a = s.p[i[:, :1]]; b = s.p[i[:, 1:]]; q = (d[:, 1:] ** 2 - d[:, :1] ** 2) / (2 * np.linalg.norm(a - b, axis=-1)); j = q.argmin(1); return i[:, 0].reshape(np.shape(x)), q.min(1).reshape(np.shape(x)), i[np.arange(len(i)), j + 1].reshape(np.shape(x))
    def borders(s):
        """Straight-ish lines between two fields: list of (points, field a, field b)."""
        v = Voronoi(s.p); out = []
        for (a, b), r in zip(v.ridge_points, v.ridge_vertices):
            if -1 in r or not (s.use[a] or s.use[b]): continue
            p, q = v.vertices[r[0]], v.vertices[r[1]]; l = np.hypot(*(q - p))
            if l < 14 or l > 400: continue
            t = np.linspace(0, 1, max(2, int(l / 2)))[:, None]; e = p + (q - p) * t; x, z = unwarp(e[:, 0], e[:, 1]); out.append((np.stack([x, z], -1), a, b))
        return out

def maps(F, L, H, town_ground):
    x, z = MX, MZ; h = height(H, x, z); u = lambda A: .25 * (A[:-1, :-1] + A[1:, :-1] + A[:-1, 1:] + A[1:, 1:]); sd, slope, dense, rd, mt = u(L['sd']), u(F.slope), u(F.dense), u(F.roadd), u(L['mother'])
    who, bd, _ = F.edge(x, z); n1, n2 = fbm(x, z, 14, 3, 401), fbm(x, z, 60, 4, 402); use = F.use[who]; kind = F.kind[who]; ok = u(F.ok * 1.0)
    field = (use & (kind != MEADOW) & (kind != ORCHARD)) * ss(1.6, 4.6, bd + 1.2 * n1) * ss(.35, .75, ok) * ss(4, 8, rd) * ss(.5, .2, dense)
    road = ss(1.8, -.8, rd + 1.3 * n1); farm = np.hypot(x - 14, z + 4); road = np.maximum(road, .72 * ss(46, 20, np.hypot((x - 24) * .8, (z + 4) * 1.15) + 9 * n1)); road = np.maximum(road, town_ground[:-1, :-1])
    for d in land.DENS.values(): road = np.maximum(road, .8 * ss(8.5 * d[3], 4.2 * d[3], np.hypot(x - d[0], z - d[1]) + 5 * d[3] * n2))
    rock = np.maximum(ss(.62, .95, slope + .22 * n1 + .1 * n2), ss(215, 330, h + 60 * n2)) * ss(2, 8, sd); rock = np.where(mt > 25, np.maximum(ss(.72, 1.25, slope + .45 * n2 + .2 * n1), .8 * ss(300, 400, h + 90 * n2)), rock); rock = np.maximum(rock, .35 * ss(.1, .5, n2) * ss(.3, .5, slope))
    beach = np.maximum(ss(130, 60, np.hypot(x - 595, z + 470)), np.maximum(ss(80, 40, np.hypot(x - 185, z - 205)), ss(90, 50, np.hypot(x - 206, z + 350)))); wide = 5 + 15 * beach; sand = ss(wide, wide * .35, sd + 5 * n2) * (sd > -400); sand = np.where(sd < 0, 1, sand); road = road * ss(0, 3, sd)
    g = np.stack([road, field * (1 - road), rock * (1 - road * .7), sand * (1 - road)], -1); g = np.rint(np.clip(g, 0, 1) * 255).astype(np.uint8)
    c = np.stack([np.where(use | (kind == ORCHARD), kind, 0) * 51, np.rint(F.angle[who] / np.pi * 255) % 256, np.rint(F.tint[who] * 255), np.rint(np.clip(dense * ss(2, 8, rd), 0, 1) * 255)], -1).astype(np.uint8); return g, c
