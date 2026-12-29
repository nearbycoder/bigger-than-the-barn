"""The shape of the ground: water first, then hills, the sleeping mountain, the rim, rain, the crag, roads."""
import ctypes, time
from util import *
T0 = time.time()
def tick(s): print('  %5.1f s  %s' % (time.time() - T0, s), flush=True)
SEED = 20261229

# ---------------------------------------------------------------- water: x, z, half width
RIVER = curve([(-2300,2150,26),(-2040,1960,24),(-1790,1750,22),(-1530,1500,21),(-1420,1240,23),(-1340,1000,25),(-1235,770,22),(-1070,585,20),(-890,440,18),(-700,382,17),(-570,398,14),(-470,405,9.5),(-370,425,15),(-230,452,24),(-70,425,21),(62,352,18),(152,252,16),(205,172,15),(258,122,10),(285,108,7.5),(312,98,9),(352,88,13),(420,46,12),(462,-28,10.5),(470,-80,9.5),(466,-124,10.5),(430,-192,14),(345,-248,17),(255,-282,18),(206,-338,19),(214,-412,19),(285,-468,18),(395,-498,24),(480,-560,34)])
OUTLET = curve([(700,-1240,30),(780,-1360,22),(890,-1520,18),(965,-1710,20),(1070,-1950,22),(1130,-2300,26)])
BROOK = curve([(1300,1000,8),(1262,850,7),(1225,700,7),(1172,560,8),(1150,410,8),(1150,300,8),(1128,195,8),(1020,96,8),(890,52,8),(815,50,6.5),(745,58,8),(640,84,9),(545,62,9),(452,18,11)])
RACE = curve([(396,174,9),(368,164,8),(348,150,4.2),(341.4,136,3.4),(341.2,120,3.4),(343,98,5)])
LAKE = (560, -900, 450); ISLAND = (655, -985)
BRIDGES = [(470, -80, 0, 1.0), (-470, 405, 90, 1.0), (285, 108, 0, .70), (815, 50, 0, .62)]   # x, z, yaw (filled in below), scale
def _yaw(line, x, z): d, i = near(line, np.array([x]), np.array([z])); i = int(i[0]); t = line[min(i + 3, len(line) - 1), :2] - line[max(i - 3, 0), :2]; t /= np.hypot(*t); return float(np.degrees(np.arctan2(-t[0], -t[1])) % 180)  # model x lies across the stream
BRIDGES = [(x, z, _yaw(BROOK if i == 3 else RIVER, x, z), s) for i, (x, z, _, s) in enumerate(BRIDGES)]

def water(x=X, z=Z):
    """Signed distance to the shore: below 0 is wet. Second: how deep the middle may get. Third: how far the bank takes to rise."""
    sd = np.full(np.shape(x), 1e9); deep = np.full(np.shape(x), 3.5)
    for line in (RIVER, OUTLET, BROOK, RACE):
        d, i = near(line, x, z); wob = 2.2 * perlin(x / 34, z / 34, 5) * ss(8, 14, line[i, 2]); s = d - line[i, 2] - wob; along = i * 3.0; dp = 3.4 + 2.2 * np.sin(along / 95) + 1.2 * np.sin(along / 41 + 2); dp = np.where(line[i, 2] < 10, np.minimum(dp, 2.4), dp)
        deep = np.where(s < sd, np.clip(dp, 1.5, 6), deep); sd = smin(sd, s, 9)
    a = np.arctan2(z - LAKE[1], x - LAKE[0]); r = np.hypot(x - LAKE[0], z - LAKE[1]); rr = LAKE[2] * (1 + .085 * np.sin(2 * a + .6) + .065 * np.sin(3 * a + 1.9) + .045 * np.sin(5 * a + .4) + .028 * np.sin(8 * a) + .016 * np.sin(13 * a + 1)) + 26 * fbm(x, z, 150, 4, 11)
    lk = r - rr; deep = lerp(deep, 9.0, ss(10, -60, lk)); sd = smin(sd, lk, 26)
    isl = 58 + 13 * np.sin(2 * a * 0 + 3 * np.arctan2(z - ISLAND[1], x - ISLAND[0])) + 8 * fbm(x, z, 50, 3, 12) - np.hypot(x - ISLAND[0], z - ISLAND[1]); sd = smax(sd, isl, 8)
    tarn = np.hypot(x - 1300, z - 1010) - 42 - 8 * fbm(x, z, 40, 2, 13); sd = smin(sd, tarn, 12)
    bank = np.full(np.shape(x), 46.0)
    def zone(cx, cz, r0, r1, v): nonlocal bank; bank = lerp(v, bank, ss(r0, r1, np.hypot(x - cx, z - cz)))
    zone(185, 205, 40, 120, 85); zone(590, -455, 90, 190, 95)        # beaches: by the farm, and where the town goes swimming
    zone(470, -80, 95, 190, 9); zone(-700, 382, 150, 260, 20); zone(150, -330, 60, 130, 30)
    zone(340, 130, 16, 40, 5)
    for bx, bz, _, s in BRIDGES: zone(bx, bz, 18 * s + 4, 44, 6.5 * s + .5)
    for cx, cz, r0, d in ((190, 190, 95, 1.5), (430, -190, 60, 1.6), (590, -470, 150, 1.8), (205, -380, 60, 1.7)): deep = lerp(d, deep, ss(r0 * .5, r0, np.hypot(x - cx, z - cz)))
    return sd, deep, bank

# ---------------------------------------------------------------- the mother
BODY = curve([(-420,1300,165,215),(-300,1410,235,330),(-60,1495,262,372),(180,1520,265,398),(400,1470,245,420),(570,1410,195,378),(690,1350,150,310),(800,1260,118,236),(832,1165,98,180),(772,1092,82,132),(676,1076,66,92),(580,1088,52,64)], 6)
TAIL = curve([(-380,1290,168,235),(-575,1345,122,172),(-760,1318,94,122),(-925,1245,76,92),(-1050,1135,60,68),(-1092,1005,46,48),(-1035,905,32,31),(-935,862,17,14)], 6)
WING = curve([(400,1330,155,335),(200,1225,150,318),(-20,1168,148,285),(-200,1185,140,262),(-330,1230,120,235)], 6)          # folded along her side: the long cliff
FINGER = [curve(p, 6) for p in ([(150,1190,92,262),(118,1060,66,190),(104,930,50,122),(92,800,38,58),(84,735,26,22)],)]
LEG = [curve(p, 6) for p in ([(-330,1180,130,250),(-395,1050,82,138),(-420,930,58,72),(-408,820,42,36),(-392,765,28,16)], [(420,1260,100,190),(392,1140,66,104),(372,1040,50,52),(362,960,38,24)])]
def tube(line, x, z, p=.62, crest=0.0):
    d, i = near(line, x, z); q = d / line[i, 2]; h = line[i, 3] * np.maximum(0, 1 - q * q) ** p; return h + crest * line[i, 3] * np.exp(-(q / .13) ** 2), d, i
def join(a, b, k): return smax(a, b, np.minimum(k, np.maximum(a, b) + 1e-3))   # soft where two swellings meet, nothing where there is none
def mother(x, z):
    wx, wz = x + 16 * fbm(x, z, 150, 4, 41), z + 16 * fbm(x, z, 150, 4, 51)
    body, db, ib = tube(BODY, wx, wz, .66, .055); tail, dt, it = tube(TAIL, wx, wz, .6, .06); wing, dw, iw = tube(WING, wx, wz, .30)
    ribs = np.abs(np.sin(iw * 6 / 62.0 * np.pi + .5 * np.sin(wz / 70))); wing = wing * (1 - .085 * (1 - ribs) ** 2.2)
    def ell(cx, cz, rx, rz, h, p=.6): return h * np.maximum(0, 1 - ((wx - cx) / rx) ** 2 - ((wz - cz) / rz) ** 2) ** p
    h = join(body, tail, 14); h = join(h, wing, 10); h = join(h, ell(-335, 1225, 205, 185, 318), 9); h = join(h, ell(455, 1335, 178, 160, 372), 9)
    for l in FINGER: h = join(h, tube(l, wx, wz, .42)[0], 7)
    for l in LEG: h = join(h, tube(l, wx, wz, .5)[0], 10)
    f, who = cells(wx, wz, 46, 7); on = ss(22, 80, h) * (.35 + .65 * ss(-.25, .3, fbm(x, z, 210, 2, 9))); h = h + on * (4.2 * ss(.0, .4, f) - 2.6 + 6 * (who - .5)); h = h + ss(10, 90, h) * (30 * (ridged(x, z, 190, 5, 10) - .42) + 10 * fbm(x, z, 60, 4, 15)); foot = ss(0, 30, h) * ss(120, 30, h); h = h + 0 * foot
    from scipy.ndimage import gaussian_filter
    if np.shape(h) == X.shape: b = gaussian_filter(h, 11); h = join(h, np.maximum(0, .80 * b - 10) * ss(150, 40, h), 12)
    return h
# where each spine plate stands: x, z, scale, yaw along the ridge
def spines():
    out = []
    for line, s0, first, last in ((BODY, 1.55, 14, len(BODY) - 12), (TAIL, 1.05, 14, len(TAIL) - 10)):
        i = first
        while i < last: w = line[i, 2]; t = line[min(i + 2, len(line) - 1), :2] - line[i - 2, :2]; s = s0 * (w / (265 if line is BODY else 168)) ** .8; out.append((line[i, 0], line[i, 1], max(.22, s), float(np.degrees(np.arctan2(t[0], t[1]))))); i += max(3, int(round(50 * max(.3, s) / 6)))
    return out

# ---------------------------------------------------------------- hills with names
HILLS = [(-262,192,150,24),(900,-352,190,30),(-350,-1155,210,34),(88,-392,118,50),(150,-398,70,20),(-60,-62,42,4.5),(-520,-560,300,52),(-820,-120,320,60),(330,640,230,36),(900,520,260,64),(1060,330,95,30),(1262,318,120,36),(1180,-200,260,46),(60,-900,240,44),(-140,-640,170,18),(-900,-700,300,72),(1000,-700,150,26),(-330,640,150,22),(640,300,170,26)]
CASTLE = (-720, 680)
def crag(x, z):
    a = np.arctan2(z - CASTLE[1], x - CASTLE[0]); r = np.hypot(x - CASTLE[0], z - CASTLE[1]); rim = 172 + 11 * np.sin(3 * a + 1) + 8 * np.sin(5 * a + 4) + 26 * fbm(x, z, 110, 4, 61); d = r - rim
    steps = 5.0 * np.abs(perlin(x / 26, z / 26, 63)); top = 95 - 1.2 * ss(-60, 0, d); cliff = lerp(top, 40, ss(0, 30 + steps, d)); return np.where(d < 0, top, cliff - 40 * ss(20, 150 + 70 * fbm(x, z, 90, 3, 64), d) ** .8 + 9 * ss(12, 50, d) * ss(190, 80, d) * (ridged(x, z, 60, 3, 65) - .4)), d

def rim(x, z):
    r = np.hypot(x, z); a = np.arctan2(z, x); m = np.maximum(np.abs(x), np.abs(z)); q = .06 * m + .94 * r + 330 * fbm(x, z, 640, 4, 21); up = ss(1440, 2060, q)
    big = 190 + 400 * ridged(x + 60 * fbm(x, z, 300, 2, 23), z, 620, 6, 22) ** 1.25; north = np.exp(-((a - np.pi / 2) / .36) ** 2); big *= 1 - .60 * north
    cap = np.hypot(x + 1450, z + 900); return up ** 1.35 * big, cap

def smooth_line(y, sigma):
    from scipy.ndimage import gaussian_filter1d; return gaussian_filter1d(y, sigma, mode='nearest')

# ---------------------------------------------------------------- roads: half width, points
ROADS = {
 'farm-town': (2.6, [(1.8,-9),(12,-20),(40,-34),(90,-46),(160,-56),(240,-66),(330,-76),(400,-79),(456,-80)]),
 'high-street': (3.2, [(484,-80),(520,-82),(560,-84),(605,-76),(650,-52),(692,-24)]),
 'farm-north': (2.2, [(12,-20),(-14,-22),(-24,-6),(-30,22),(-52,70),(-110,120),(-190,160),(-262,170),(-340,235),(-420,320),(-468,382)]),
 'castle-road': (2.8, [(-472,428),(-452,480),(-412,548),(-420,640),(-466,712),(-428,784),(-464,850),(-538,838),(-552,776),(-586,734),(-612,712),(-632,706)]),
 'barn-lane': (2.4, [(12,-20),(30,-6),(44,12),(50,22)]),
 'mill-lane': (2.2, [(50,20),(96,36),(170,62),(232,72),(270,88),(280,97)]),
 'mill-lane-2': (2.2, [(290,119),(298,138),(312,158),(340,186),(380,204),(470,190),(560,150),(640,130),(700,118)]),
 'north-town': (2.2, [(640,130),(625,60),(610,0),(604,-60)]),
 'abbey-road': (2.3, [(12,-20),(10,-60),(-10,-120),(-52,-220),(-96,-350),(-150,-520),(-232,-740),(-302,-930),(-338,-1080)]),
 'west-road': (2.2, [(-14,-22),(-60,-10),(-130,-6),(-240,10),(-400,30),(-560,56),(-700,30),(-860,-40)]),
 'sw-road': (2.1, [(-96,-350),(-200,-330),(-330,-300),(-440,-320),(-560,-260),(-640,-120),(-700,30)]),
 'church-lane': (2.4, [(400,-79),(392,-110),(396,-150),(420,-176)]),
 'quay-north': (2.6, [(440,-79),(438,-46),(414,2),(372,36),(338,62)]),
 'quay-east': (2.6, [(500,-81),(496,-40),(484,2),(500,30)]),
 'market-lane': (2.8, [(545,-84),(545,-128),(548,-172),(560,-214),(586,-280),(600,-360),(602,-430)]),
 'east-lane': (2.4, [(605,-76),(620,-116),(652,-170),(720,-230),(800,-290),(880,-335)]),
 'quay-south': (2.4, [(545,-128),(510,-140),(492,-160),(468,-206)]),
 'viaduct-road': (2.4, [(692,-24),(740,-4),(790,20),(806,33)]),
 'viaduct-road-2': (2.4, [(824,68),(850,120),(910,200),(990,270),(1060,300),(1108,300)]),
 'viaduct-road-3': (2.4, [(1192,300),(1250,306),(1330,262),(1390,180),(1400,60),(1340,-60),(1240,-160),(1100,-250),(960,-330),(900,-318)]),
 'shore-road': (2.0, [(652,-170),(780,-300),(900,-420),(1010,-520),(1062,-640),(1080,-780)]),
 'lake-west': (2.0, [(-150,-520),(-60,-600),(20,-690),(70,-800),(80,-900)]),
 'abbey-west': (2.0, [(-338,-1080),(-450,-1040),(-600,-960),(-760,-900),(-900,-860)]),
 'north-road': (2.0, [(380,196),(340,300),(300,420),(270,540),(262,650),(300,740)]),
}
GATE = (-590, 740)
def roads():
    return {k: (w, curve([(x, z) for x, z in p], 3.0)) for k, (w, p) in ROADS.items()}

DEN_Y = {'den0': 6.05, 'den1': 3.3, 'den2': 27.0}
DENS = {'den0': (-42., -34., 51., .45), 'den1': (150., -330., 51., 4.0), 'den2': (-120., 900., 180., 34.)}

def build():
    from scipy.ndimage import gaussian_filter
    sd, deep, bank = water(); rng = np.random.default_rng(SEED)
    tick('water'); far = ss(120, 720, sd); r0 = np.hypot(X, Z)
    h = 3.6 + 2.6 * ss(10, 210, sd) + far * (12 + 46 * fbm(X, Z, 690, 5, 1) + 26 * (ridged(X, Z, 520, 4, 2) - .35)) + 26 * ss(700, 1350, r0) * ss(200, 600, sd) + 1.1 * fbm(X, Z, 90, 3, 3) * ss(30, 160, sd)
    for x, z, r, y in HILLS: k = int(x * 3 + z) & 1023; d = np.hypot(X - x + .5 * r * fbm(X, Z, r * 1.3, 3, k), Z - z + .5 * r * fbm(X, Z, r * 1.3, 3, k + 9)) * (1 + .3 * fbm(X, Z, r * .7, 3, k + 5)); h += y * np.exp(-(d / (r * .62)) ** 2.2)
    mt = mother(X, Z); rm, cap = rim(X, Z); cw = np.hypot(X + 1450 + 40 * fbm(X, Z, 160, 3, 33), Z + 900 + 40 * fbm(X, Z, 160, 3, 34)); snow = 372 * np.exp(-(np.maximum(0, cw - 26) / 215) ** 1.15) * (.72 + .42 * ridged(X, Z, 240, 5, 31)) * lerp(1.1, 1, ss(20, 80, cap)); snow = lerp(388, snow, ss(24, 70, cap)); rm = smax(rm, snow, 30)
    # the rim opens where the river comes in and where it leaves
    gap = np.minimum(near(RIVER)[0], near(OUTLET)[0]); rm *= lerp(.05, 1, ss(28, 330, gap)); calm = ss(1500, 1200, np.hypot(X - 150, Z - 1400) * 1.5 + 0) * ss(0, 60, mt); rm *= 1 - .8 * calm
    h = h * (1 - .7 * ss(20, 120, mt)); h = smax(h + rm, mt + .25 * h, 26)
    tick('hills'); 
    # terraces: old field steps on the gentle slopes
    g = np.hypot(*np.gradient(gaussian_filter(h, 3), C)); step = 5.5; wob = h + 2.4 * fbm(X, Z, 170, 3, 71); q = wob / step; f = q - np.floor(q); t = (np.floor(q) + ss(.62, 1, f)) * step - (wob - h); on = ss(.05, .11, g) * ss(.34, .2, g) * ss(14, 24, h) * ss(120, 90, h) * ss(.05, .25, fbm(X, Z, 420, 2, 73) + .22) * ss(300, 420, np.hypot(X - 150, Z + 330)); h = lerp(h, t, .72 * on)
    # rain
    er = lib('erode'); F = np.ctypeslib.ndpointer(np.float32, flags='C'); er.rain.argtypes = [F, F, F, ctypes.c_int, ctypes.c_float, ctypes.c_int, ctypes.c_int, ctypes.c_float]
    e = np.ascontiguousarray(h.astype(np.float32)); wear = np.zeros_like(e); hard = np.ascontiguousarray(np.clip(.25 + .55 * ss(40, 5, h) + .22 * ss(20, 90, mt) * (1 - .4 * ss(.2, .8, fbm(X, Z, 200, 3, 81) + .4)), 0, .95).astype(np.float32)); er.rain(e, hard, wear, N, C, 900000, SEED, 1.6)
    dlt = e - h; lim = lerp(1.5, 60, ss(18, 110, h)); h = h + np.clip(dlt, -lim, lim * .6)
    tick('rain')
    # crag, with the talus growing out of whatever is there
    cr, cd = crag(X, Z); w = ss(190, 20, cd); h = np.where(cd < 30, cr, lerp(h, np.maximum(cr + 4, h * .8), w)) if False else smax(h * (1 - .75 * w), cr + 5 * w, 3); h = np.where(cd < -2, 95 - 1.2 * ss(-60, 0, cd), h)
    # farm: flat and kind; a bank for the first den; the bluff of the second; the bowl of the third
    fd = np.hypot(X - 14, (Z + 4)); fl = 6 + .5 * fbm(X, Z, 70, 2, 91); h = lerp(fl, h, ss(84, 190, fd)); tw = np.hypot((X - 470), (Z + 80)); h = lerp(5.2 + .010 * np.maximum(0, tw - 40), h, ss(130, 250, tw))
    h = den_banks(h); land = np.maximum(h, 2.4 + 1.2 * ss(20, 120, sd))
    rd = {}
    # roads lie in the slope: each has its own smooth line of heights
    R = roads(); tot = np.zeros_like(h); acc = np.zeros_like(h); mind = np.full_like(h, 1e9)
    for k, (w, p) in R.items():
        y = height(land, p[:, 0], p[:, 1]); y = smooth_line(y, 14 if k != 'castle-road' else 10)
        if k == 'castle-road': s = np.linspace(0, 1, len(p)); y = 5.4 + (94.5 - 5.4) * np.clip(s / .88, 0, 1) ** 1.04
        for (bx, bz, _, bs) in BRIDGES + [(1150, 300, 0, 3.0)]: d = np.hypot(p[:, 0] - bx, p[:, 1] - bz); hit = 5 * bs if bs < 2 else VIADUCT_DECK; y = lerp(hit, y, ss(16 * bs if bs < 2 else 46, 70 if bs < 2 else 150, d))
        rd[k] = y; d, i = near(p); ww = 1 - ss(w + 1.5, w + (15 if k != 'castle-road' else 11), d); ww = ww ** 1.2; acc += ww * y[i]; tot += ww; mind = np.minimum(mind, np.where(ww > 0, d, 1e9))
    m = np.minimum(tot, 1); land = np.where(tot > 0, lerp(land, acc / np.maximum(tot, 1e-6), m), land)
    tick('roads'); return dict(land=land, sd=sd, deep=deep, bank=bank, mother=mt, crag=cd, wear=wear, roads=R, roady=rd)
VIADUCT_DECK = 24.0   # models/castle/church.blood

def den_banks(h):
    from scipy.ndimage import gaussian_filter
    for k, (x, z, yaw, s) in DENS.items():
        a = np.radians(yaw); f = (X - x) * np.sin(a) + (Z - z) * np.cos(a); r = (X - x) * np.cos(a) - (Z - z) * np.sin(a)   # in front of it, to its right
        low = min(.8, .06 * s); fl = DEN_Y[k]; ragged = fbm(X, Z, 60, 3, 95)
        if k == 'den0':
            hill = 4.4 * np.exp(-((f + 10) / 7.5) ** 2 - (r / 13) ** 2); w = ss(5.5, 3.2, np.abs(r)) * ss(-4.5, -2.6, f) * ss(9, 5, f); h = np.maximum(h, 5.9) + hill * ss(-2, -6.5, f); h = lerp(h, fl - low, w)
        elif k == 'den1':
            w = ss(27.5, 20, np.abs(r)) * ss(-23, -17.5, f) * ss(44, 24, f); wall = 36 * np.exp(-((f + 36) / 25) ** 2 - (r / 62) ** 2) + 30 * np.exp(-((np.abs(r) - 40) / 15) ** 2 - ((f + 9) / 19) ** 2); h = np.maximum(h, wall + 4); h = lerp(h, fl - low, w); h = lerp(h, np.minimum(h, fl + .15 * np.maximum(0, np.abs(r) - 20)), ss(12, 22, f) * ss(90, 40, np.abs(r)) * ss(120, 60, f))
        else:
            # The cave is 286 m high: the hill comes up around its sides and its back, so that it is a hole in a mountain and not a box on a plain.
            side = 225 * np.exp(-((np.abs(r) - 305) / 105) ** 2 - ((f + 70) / 185) ** 2); back = 250 * np.exp(-((f + 285) / 120) ** 2 - (r / 330) ** 2); rough = 1 + .22 * fbm(X, Z, 130, 5, 96) + .10 * ridged(X, Z, 70, 4, 97); wall = np.maximum(side, back); h = lerp(h, smax(h, fl + wall * rough - 14, 24), ss(12, 60, wall))
            w = ss(212, 174, np.abs(r)) * ss(-190, -152, f) * ss(300, 165, f + 60 * ragged); h = lerp(h, fl - low, w); apron = fl - .085 * np.maximum(0, f - 150) + 5 * ragged; h = lerp(h, np.minimum(h, apron + .3 * np.maximum(0, np.abs(r) - 170)), ss(120, 190, f) * ss(270, 120, np.abs(r) + 90 * ragged) * ss(430, 280, f + 90 * ragged))
    return h

def finish(land, sd, deep, bank):
    """Lays the water into the finished land."""
    t = np.maximum(0, sd) / bank; dry = land * (1 - np.exp(-(1.9 * t) ** 1.15)); dry = np.where(sd > bank * 3, land, dry); dry = np.maximum(dry, .06 * np.minimum(np.maximum(sd, 0), 14))
    w = np.maximum(0, -sd); wet = -(.75 * (1 - np.exp(-w / 5)) + (deep - .75) * ss(3, 5 + 3.2 * deep, w)); return np.where(sd > 0, dry, wet)
