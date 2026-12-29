# The pictures themselves. Read by shot.py, which has the tools. Every function returns (Pic, (width, height)).
WARM = (1, .80, .56)
def frame(pic, parts_world, yaw, pitch, far=5.0, long=1200, pad=1.03, focal=None):
    """Points the camera at a set of parts so that they just fill the picture. Returns the size in pixels and pixels per metre."""
    P = np.concatenate(parts_world); lo, hi = P.min(0), P.max(0); mid = (lo + hi) / 2; r = np.linalg.norm(hi - lo) / 2; y, p = math.radians(yaw), math.radians(pitch); d = np.array([math.sin(y) * math.cos(p), math.sin(p), math.cos(y) * math.cos(p)]); fw = -d; ri = np.cross(fw, (0, 1, 0)); ri /= np.linalg.norm(ri); up = np.cross(ri, fw); aim = mid.copy(); dist = far * r
    for _ in range(4):
        eye = aim + d * dist; q = P - eye; z = q @ fw; u, v = (q @ ri) / z, (q @ up) / z; aim = aim + (ri * (u.min() + u.max()) / 2 + up * (v.min() + v.max()) / 2) * dist
    eye = aim + d * dist; q = P - eye; z = q @ fw; u, v = (q @ ri) / z, (q @ up) / z; w, h = (u.max() - u.min()) * pad, (v.max() - v.min()) * pad; s = long / max(w, h); size = (max(16, int(w * s / 2 + .5) * 2), max(16, int(h * s / 2 + .5) * 2)); pic.cam(eye, aim, focal=1, sensor=size[1] / s, stop=0)
    g = np.array([mid[0], 0, mid[2]]) - eye; zz = g @ fw; ppm = s / dist; pic.info = dict(w=size[0], h=size[1], ppm=float(ppm), ground=float((.5 - (g @ up) / zz / (size[1] / s)) * size[1]), cx=float((.5 + (g @ ri) / zz / (size[0] / s)) * size[0])); return size
def studio(pic, r, mid):
    """Late sun from the left and behind the camera, sky for fill, a warm card from below, and a rim from behind."""
    pic.dome((.62, .55, .44), (.44, .52, .66)); pic.sun(34, -48, 3.3, (1, .86, .64), 2.5); pic.sun(22, 150, 2.2, (1, .70, .40), 2.0); pic.grade(1.06, 2.5, .02, 14); pic.h[19] = 1.12
CUTS = dict(spoon=(20, 62), pan=(25, 42), colander=(28, 14), goggles=(24, 10), collar=(24, 12), crownhat=(24, 12), key=(10, 70), watch=(10, 50), cat=(-52, 6), hen=(-55, 6), sheep=(-58, 6), cow=(-60, 6), pig=(-58, 6), barn=(32, 5), farmhouse=(-26, 5), church=(-34, 4), keep=(-30, 4), windmill=(24, 5), mother_head=(-24, 6))
def cut(name, yaw=None, pitch=None):
    d = CUTS.get(name, (30, 8)); yaw = float(yaw) if yaw else d[0]; pitch = float(pitch) if pitch else d[1]; P = Pic(); parts = load(name); lo, hi = box(parts); r = np.linalg.norm(hi - lo) / 2; P.put(parts, finish=lambda q: dict(scale=22 / (2 * r))); size = frame(P, [q['p'] for q in parts], yaw, pitch, long=1300 if name in ('barn', 'spoon') else 760); studio(P, r, (lo + hi) / 2); P.trace(96, 6, 3); return P, size

def stand(look=0, up=0, wing=48, open_=0):
    """Standing, neck up in an S, wings half raised."""
    p = {}; p['neck1'] = rot(X, -34); p['neck2'] = rot(X, -10); p['head'] = rot(Y, look) @ rot(X, 34 - up); p['jaw'] = rot(X, open_); p['tail1'] = rot(X, -8) @ rot(Y, 14); p['tail2'] = rot(Y, 22); p['tail3'] = rot(Y, 26) @ rot(X, 10); p['tail4'] = rot(Y, 24) @ rot(X, 14); return wings(p, wing, fold=16, sweep=8, hand=-6)
def flying(k):
    lift, hand, body = [(52, 14, -3), (24, 4, -1), (-8, -10, 1), (-34, -24, 3), (-14, 22, 1), (24, 34, -2)][k]; p = {}; p['neck1'] = rot(X, -10 - body); p['neck2'] = rot(X, 4); p['head'] = rot(X, 8); wings(p, lift, fold=[0, 0, 0, 6, 26, 22][k], hand=hand); p['tail1'] = rot(X, body * 2); p['tail3'] = rot(X, -body * 3)
    both(p, 'hip', lambda s: rot(X, 62)); both(p, 'kne', lambda s: rot(X, 22)); both(p, 'fsh', lambda s: rot(X, 48)); both(p, 'fel', lambda s: rot(X, -30)); return p
def flap(k):
    k = int(k); DS[0] = 1.; P = Pic(); allp = [dragon(flying(j)) for j in range(6)]; P.put(allp[k], finish=DRAGON_FINISH); size = frame(P, [q['p'] for a in allp for q in a], -62, 14, long=760); studio(P, .5, 0); P.trace(96, 6, 3); return P, size
def sit():
    DS[0] = 1.; P = Pic(); a = dragon(stand(look=-18, up=6, wing=56)); lift(a); P.put(a, finish=DRAGON_FINISH); size = frame(P, [q['p'] for q in a], -58, 7, long=1200); studio(P, .5, 0); P.trace(128, 6, 3); return P, size
def lift(parts):
    y = min(q['p'][:, 1].min() for q in parts)
    for q in parts: q['p'][:, 1] -= y
PICTURES = dict(cut=cut, flap=flap, sit=sit)

# ---------------------------------------------------------------- the windowsill
def slab(lo, hi, r=.006, colour=(.5, .4, .3), mat='wood_x'):
    """A box with softened edges."""
    lo, hi = np.array(lo, float), np.array(hi, float); c = (lo + hi) / 2; h = (hi - lo) / 2; P, N, I = [], [], []
    for ax in range(3):
        for s in (-1, 1):
            u, v = [(1, 2), (2, 0), (0, 1)][ax]; g = 7; ts = np.array([-1, -1 + 1e-3, -.98, 0, .98, 1 - 1e-3, 1]); b = len(P)
            for a in ts:
                for d in ts:
                    q = np.zeros(3); q[ax] = s * h[ax]; q[u] = a * h[u]; q[v] = d * h[v]; core = np.clip(q, -(h - r), h - r); n = q - core; k = np.linalg.norm(n); n = n / k if k > 1e-9 else np.eye(3)[ax] * s; P.append(c + core + n * r); N.append(n)
            for i in range(g - 1):
                for j in range(g - 1): a0 = b + i * g + j; f = [a0, a0 + g, a0 + g + 1, a0, a0 + g + 1, a0 + 1]; I += f if s > 0 else f[::-1]
    return shape(P, N, colour, I, mat)
def move(parts, t=(0, 0, 0), R_=None, size=1.):
    R_ = np.eye(3) if R_ is None else R_; return [{**q, 'p': (q['p'] * size) @ R_.T + np.array(t), 'n': q['n'] @ R_.T} for q in parts]
def along(parts, axis):
    """Turns a long thin model so that its long side lies along an axis, its middle at the origin."""
    lo, hi = box(parts); parts = move(parts, -(lo + hi) / 2); k = int(np.argmax(hi - lo)); a = np.eye(3)[k]; b = np.array(axis, float); b /= np.linalg.norm(b); c = np.cross(a, b); s = np.linalg.norm(c); return parts if s < 1e-6 else move(parts, R_=rot(c, math.degrees(math.atan2(s, a @ b))))
def joint(G, n, p): return (G[n] @ np.array([*p, 1.]))[:3]
def scatter(n, x0, x1, z0, z1, size, seed, height, keep=lambda x, z: True):
    r = np.random.default_rng(seed); out = []
    while len(out) < n:
        x, z = r.uniform(x0, x1), r.uniform(z0, z1)
        if keep(x, z): s = size * r.uniform(.7, 1.35); out.append(((x, float(height(np.array(x), np.array(z))), z), s, rot(Y, r.uniform(0, 360))))
    return out
def yard(P):
    """Everything behind the sill: the yard, the barn, fields, hills, the sun."""
    ground = lambda x, z: .10 * noise(x, z, .12, 3) * np.clip((-z - 2) / 6, 0, 1) + np.clip((-z - 90) / 260, 0, 1) ** 1.4 * (34 + 26 * noise(x, z, .009, 8)) + .02 * noise(x, z, .9, 5)
    def paint(x, z, h):
        a = noise(x, z, .05, 1)[..., None]; b = noise(x, z, .5, 2)[..., None]; far = np.clip((-z - 80) / 60, 0, 1)[..., None]; c = np.array([.27, .22, .055]) + a * np.array([.055, .03, .0]) + b * np.array([.02, .014, .004]); path = np.exp(-((x - 5.5 - z * .045 + 1.2 * np.sin(z * .09)) / 1.6) ** 2)[..., None] * (1 - far); c = c * (1 - path) + np.array([.40, .27, .13]) * path; strips = (np.sin(x * .05 + np.floor(h / 7) * 2.1) > 0)[..., None] * far; return np.clip(c + strips * np.array([.12, .07, .0]), .01, 1)
    P.put([field(-60, 60, -92, 2, 260, 220, ground, paint)]); P.put([field(-420, 420, -520, -90, 260, 170, ground, paint)])
    put = lambda n, x, z, yaw, s=1.: have(n) and P.put(load(n), (x, float(ground(np.array(x), np.array(z))) - .02, z), s, rot(Y, yaw))
    put('barn', 9.8, -66, -24); put('oak', 27, -58, 30, 1.5); put('oak', -34, -120, 80, 1.6); put('oak', -52, -150, 10, 1.9); put('haystack', -8.5, -52, 0); put('cart', 3.0, -34, 60); put('hay', 4.9, -22, 25); put('hay', 6.0, -23, -40); put('barrow', -3.4, -17, 30); put('scarecrow', -13, -40, 10); put('cow', -9, -38, 70); put('cow', -15, -47, 110)
    if have('fence'): P.put(load('fence'), places=[((-24 + i * 3.35, float(ground(np.array(-24. + i * 3.35), np.array(-45.))), -45), 1., None) for i in range(8)])
    if have('tuft'): P.put(load('tuft'), places=scatter(2600, -26, 22, -46, -3, 1.0, 4, ground, lambda x, z: abs(x) < 3 - z * .55 and abs(x - 5.5 - z * .045 + 1.2 * math.sin(z * .09)) > 1.7), finish=lambda q: dict(through=.45), tint=np.array([1.35, 1.05, .5]))
    if have('flowers_a'): P.put(load('flowers_a'), places=scatter(90, -9, 3, -22, -4, 1.0, 9, ground))
    if have('hen'): [P.put(load('hen'), (x, float(ground(np.array(x), np.array(z))), z), 1., rot(Y, y)) for x, z, y in ((-1.6, -9.5, 40), (.6, -12, -70), (-2.7, -13, 150))]
def perch(P, spoon=True):
    """The sill, what stands on it, and the dragon."""
    oak_, pale = (.30, .17, .075), (.80, .70, .52); P.put([slab((.0, 1.045, -1.98), (.50, 1.10, -.45), .010, (.42, .26, .13), 'wood_z')], finish=lambda q: dict(mottle=.9, bump=.8, scale=16, rough=.62)); P.put([slab((.03, 1.01, -1.95), (.5, 1.045, -.5), .006, (.24, .13, .06), 'wood_z')])
    P.put([slab((.36, -.2, -2.02), (.8, 1.02, .3), .01, pale, 'plaster'), slab((.36, 1.0, -2.06), (.8, 2.6, -1.72), .012, pale, 'plaster'), slab((.36, 1.0, -.74), (.8, 2.6, .3), .012, pale, 'plaster')], finish=lambda q: dict(mottle=.6, bump=1.2, scale=5, rough=.9))
    P.put([slab((.335, 1.10, -1.74), (.45, 1.95, -1.655), .008, oak_, 'wood_y'), slab((.335, 1.10, -.80), (.45, 1.95, -.715), .008, oak_, 'wood_y'), slab((.40, 1.10, -1.245), (.44, 1.95, -1.215), .004, oak_, 'wood_y'), slab((.40, 1.46, -1.7), (.44, 1.49, -.75), .004, oak_, 'wood_z')], finish=lambda q: dict(mottle=.8, bump=.8, scale=14, rough=.55)); P.put([slab((.52, 1.0, -1.8), (.55, 2.0, -.7), .004, (.9, .5, .18), 'plain')], finish=lambda q: dict(glow=(.55, .26, .07)))
    for n, x, z, yaw, s in (('pie', .23, -1.78, 20, .95), ('teacup', .085, -1.62, 60, 1.), ('jam', .335, -.86, 10, .9)): have(n) and P.put(load(n), (x, 1.10, z), s, rot(Y, yaw))
    if have('spoon'): P.put(move(along(load('spoon'), (.35, 0, 1)), (.20, 1.106, -.90)))
    k = .42; DS[0] = k; pose = stand(look=10, up=2, wing=50, open_=9); parts, G = bend(load('dragon'), pose); y = min(q['p'][:, 1].min() for q in parts); T = rot(Y, -58); at = np.array([.20, 1.10 - y * k, -1.26]); P.put(parts, tuple(at), k, T, finish=DRAGON_FINISH)
    if spoon and have('spoon'): m = joint(G, 'jaw', (0, .098, .365)); s = move(along(load('spoon'), (1, .10, .12)), m, size=1 / k * .8); P.put(s, tuple(at), k, T)
    return at + T @ (np.array([0, .12, .2]) * k)
def cat_below(P, look):
    at = np.array([-.15, .79, -1.40]); d = np.array(look) - at - np.array([0, .4, 0]); yaw = math.degrees(math.atan2(d[0], d[2])); have('barrel') and P.put(load('barrel'), (at[0], at[1] - .95 * .84, at[2]), .84); parts = load('cat'); n = [q for q in parts if q['node'] == 'head']
    if n: lo, hi = box(n); piv = np.array([0, lo[1] + .02, (lo[2] + hi[2]) / 2 - .02]); Rh = rot(X, -26); parts = [({**q, 'p': (q['p'] - piv) @ Rh.T + piv, 'n': q['n'] @ Rh.T} if q['node'] == 'head' else q) for q in parts]
    P.put(parts, tuple(at), 1.0, rot(Y, yaw - 10))
def golden(P):
    P.sky(5.2, 180 + 4.0, turb=3.6, dust=1.5, exposure=1.5, cover=.34, dens=.8, scale=1.2, cirrus=.5); P.sun(5.2, 180 + 4.0, 52.0, (1, .62, .28), 1.0); P.fog(.0016, .03, 0, 8, .72, (1.5, .86, .34), .10, .7)
    P.panel((-1.6, 2.2, 1.4), (.1, 1.25, -1.3), 1.6, 1.4, (15, 13, 10.5)); P.grade(1.05, 1.3, .06, 30, .10); P.trace(160, 6, 2)
def hero(): P = Pic(); yard(P); look = perch(P); cat_below(P, look); golden(P); P.cam((-.015, 1.215, -.13), (-.02, 1.262, -1.25), focal=.050, stop=6.3, focus=1.10); P.h[19] = 1.0; return P, (2560, 1440)
def herotall(): P = Pic(); yard(P); look = perch(P); cat_below(P, look); golden(P); P.cam((-.10, 1.215, .10), (.155, 1.43, -1.25), focal=.034, stop=6.3, focus=1.36); P.h[19] = 1.0; return P, (1440, 2560)
def icon():
    """His head, the spoon, the sun. Has to read at 32 pixels."""
    P = Pic(); k = 1.; DS[0] = 1.; parts, G = bend(load('dragon'), stand(look=6, up=0, wing=62, open_=10)); T = rot(Y, -40); P.put(parts, turn=T, finish=DRAGON_FINISH); h = T @ joint(G, 'head', (0, .115, .33)); m = joint(G, 'jaw', (0, .098, .37)); P.put(move(along(load('spoon'), (1, .16, .1)), m, size=1.75), turn=T)
    c = h + np.array([-.02, .02, -1.0]); t = np.linspace(0, 2 * math.pi, 129)[:-1]; ring = np.stack([c[0] + .47 * np.cos(t), c[1] + .47 * np.sin(t), np.full(128, c[2])], 1); P.put([shape(np.vstack([[c], ring]), np.tile((0, 0, 1.), (129, 1)), (1, .8, .3), [k for i in range(128) for k in (0, 1 + i, 1 + (i + 1) % 128)])], finish=lambda q: dict(glow=(2.3, 1.45, .42), mottle=0, bump=0))
    P.dome((.80, .24, .035), (.95, .34, .06)); P.sun(30, 150, 12, (1, .72, .38), 2.5); P.sun(38, -36, 7, (1, .93, .8), 4); P.panel(h + np.array([.6, -.5, 1.0]), h, .8, .8, (2.6, 2.2, 1.6)); P.cam(h + np.array([0, .10, 1.35]), h + np.array([.015, -.01, 0]), focal=.068, stop=0); P.grade(1.1, 1.8, .04, 26, 0); P.trace(200, 6, 2); return P, (1024, 1024)
PICTURES.update(hero=hero, herotall=herotall, icon=icon)
