"""Putting things down: sizes of the models, what is already taken, and the list itself."""
import struct, os, glob, re
from util import *
MODELS = os.path.join(ROOT, 'game', 'Assets', 'Resources', 'Models')
# half width x, half depth z, height: used until the model has been built
GUESS = dict(farmhouse=(7.5,4.6,9.8), barn=(8.5,7,13), cottage=(4.6,3.9,7.5), shed=(2.4,1.9,3.5), outhouse=(.9,1,2.4), townhouse_a=(4.6,4.6,12), townhouse_b=(4.6,4.6,11), townhouse_c=(4.4,4.8,14), inn=(7.5,5.5,10), mill=(7.5,6,11), bridge=(14,3.4,6.4), church=(7,12,28), windmill=(6,6,19), dovecote=(2.8,2.8,8), townhall=(10,7,20), barge=(3,7.5,4), catapult=(2,3.5,4), watchtower=(3.4,3.4,18), granary=(4.5,3.4,6), forge=(4.5,4,5.5), keep=(16,16,46), gatehouse=(12,8,24), wall=(10,2.2,13), tower=(6.5,6.5,32), abbey=(26,13,24), viaduct=(42,5,34), stonering=(13,13,5), tent=(3,3,4), trebuchet=(3,7,12), banner=(.6,.6,6), brazier=(1,1,3.2), crag=(18,18,60), grove=(31,31,34), fieldroll=(36,14,28), hill=(47,47,30), snowcap=(60,60,50), cloud=(45,26,30), lakemoon=(21,21,.4),
 stall=(1.7,1.5,3), rowboat=(.8,1.85,.8), statue=(1,1,4.2), bell=(.8,.8,1.6), signboot=(.8,.5,1.9), carriage=(1.1,2.2,2.6), well=(1.1,1.1,3), haystack=(2.2,2.2,4), appletree=(2.6,2.6,5.5), bandstand=(3.7,3.7,6), maypole=(2,2,8), fountain=(2.4,2.4,3.4), lamppost=(.3,.3,3.2), bench=(.85,.3,.9), signpost=(.7,.3,2.6), bunting=(4,.2,3.4),
 crate=(.5,.4,.72), sack=(.3,.3,.8), basket=(.25,.2,.35), barrel=(.36,.36,.95), hay=(.65,.4,.45), trough=(.9,.35,.55), churn=(.3,.3,.95), chest=(.45,.3,.6), stump=(.5,.5,.55), log=(1.2,.3,.45), woodpile=(.9,.4,1), birdbath=(.35,.35,1.1), milestone=(.25,.15,.9), grave=(.35,.12,.9), jetty=(1.1,4.5,1), cart=(.95,1.7,1.5), barrow=(.4,.8,.7), laundry=(1.5,.3,2), plough=(.5,1,.9), skep=(.35,.35,.8), scarecrow=(.8,.3,2.1), cow=(.5,1.25,1.6), sheep=(.35,.67,1), pig=(.4,.67,.85), hen=(.15,.24,.4), pumpkin=(.32,.32,.5), hedge=(1.5,.5,1.5), fieldwall=(1.5,.3,1.1), fence=(1.5,.12,1.1), gate=(1.5,.15,1.3),
 oak=(3.6,3.6,9), birch=(2.2,2.2,11), pine=(2.4,2.4,16), willow=(4,4,10), bush=(.7,.7,1.2), boulder=(2.5,2.1,3), rock_a=(.6,.5,.7), rock_b=(.8,.6,.8), rock_c=(.35,.3,.4), reeds=(.5,.5,1.9), lily=(.35,.35,.1), fern=(.35,.35,.5), mushroom=(.08,.08,.16), flowers_a=(.3,.3,.45), flowers_b=(.3,.3,.35), tuft=(.25,.25,.4), tallgrass=(.4,.4,.9), wheat=(.4,.4,1), mother_head=(38,65,60), mother_claw=(28,35,26), mother_spine=(3,16,45), mother_wing=(130,24,110))
_box = {}
def box(kind):
    """(lo, hi) of the model as the game sees it, or None while it is not there."""
    if kind in _box: return _box[kind]
    p = os.path.join(MODELS, kind + '.bytes'); r = None
    if os.path.exists(p):
        try:
            b = open(p, 'rb').read(); o = 0
            def u():
                nonlocal o; v = struct.unpack_from('<i', b, o)[0]; o += 4; return v
            def st():
                nonlocal o; n = u(); v = b[o:o + n]; o += n; return v
            assert st() == b'BTM1'; lo, hi = np.full(3, 1e9), np.full(3, -1e9)
            for _ in range(u()):
                st(); st(); n = u(); d = u(); f = np.array(struct.unpack_from('<6f', b, o)); o += 24 + n * 10 + (n * 4 if d else 0)
                if n: lo = np.minimum(lo, f[:3]); hi = np.maximum(hi, f[:3] + f[3:])
                k = u(); o += k * (4 if n > 65535 else 2)
            if hi[0] > lo[0] and (hi - lo).max() > .01: r = (lo, hi)
        except Exception as e: print('  cannot read', kind, e)
    _box[kind] = r; return r
def half(kind):
    b = box(kind)
    if b is not None: return max(abs(b[0][0]), abs(b[1][0])), max(abs(b[0][2]), abs(b[1][2])), b[1][1]
    return GUESS.get(kind, (.3, .3, .5))
def top(kind): return half(kind)[2]
def names(): return set(re.sub(r'\.bytes$', '', os.path.basename(p)) for p in glob.glob(MODELS + '/*.bytes'))
def face(dx, dz): return float(np.degrees(np.arctan2(dx, dz)))

class Ground:
    """The list of everything, and which places are taken."""
    def __init__(s, H, L): s.H, s.L, s.out, s.g, s.rng = H, L, [], {}, np.random.default_rng(5)
    def h(s, x, z): return float(height(s.H, np.array([float(x)]), np.array([float(z)]))[0])
    def hs(s, x, z): return height(s.H, np.asarray(x, float), np.asarray(z, float))
    def sd(s, x, z): return float(pick(s.L['sd'], np.array([float(x)]), np.array([float(z)]))[0])
    def n(s, x, z, k=1.0): v = normal(s.H, np.array([float(x)]), np.array([float(z)]))[0] * [k, 1, k]; return v / np.linalg.norm(v)
    def _c(s, x, z, r):
        for i in range(int((x - r) // 16), int((x + r) // 16) + 1):
            for j in range(int((z - r) // 16), int((z + r) // 16) + 1): yield i, j
    def take(s, x, z, r):
        for c in s._c(x, z, r): s.g.setdefault(c, []).append((x, z, r))
    def free(s, x, z, r):
        for c in s._c(x, z, r):
            for a, b, q in s.g.get(c, ()):
                if (a - x) ** 2 + (b - z) ** 2 < (q + r) ** 2: return False
        return True
    def block(s, x, z, yaw, hx, hz, pad=.0):
        """Takes an oblong as a row of circles."""
        a = np.radians(yaw); m, l = min(hx, hz) + pad, max(hx, hz) + pad; n = max(1, int(np.ceil(l / m)))
        for t in ([0] if n == 1 else np.linspace(-(l - m), l - m, n)): dx, dz = (np.cos(a), -np.sin(a)) if hx >= hz else (np.sin(a), np.cos(a)); s.take(x + dx * t, z + dz * t, m * 1.05)
    def clear(s, x, z, yaw, hx, hz, pad=.0):
        a = np.radians(yaw); m, l = min(hx, hz) + pad, max(hx, hz) + pad; n = max(1, int(np.ceil(l / m)))
        for t in ([0] if n == 1 else np.linspace(-(l - m), l - m, n)):
            dx, dz = (np.cos(a), -np.sin(a)) if hx >= hz else (np.sin(a), np.cos(a))
            if not s.free(x + dx * t, z + dz * t, m * 1.0): return False
        return True
    def add(s, kind, x, y, z, yaw=0, scale=1.0, up=(0, 1, 0)): s.out.append((kind, float(x), float(y), float(z), float(yaw) % 360, float(scale), up)); return s.out[-1]
    def put(s, kind, x, z, yaw=None, scale=1.0, lean=0.0, r=None, dy=0.0, force=False, take=True):
        """On the ground, if there is room. lean: how far it follows the slope (0 upright .. 1)."""
        hx, hz, _ = half(kind); rr = (r if r is not None else max(hx, hz) * .9) * scale
        if not force and (not s.free(x, z, rr) or s.sd(x, z) < rr * .6 + .4): return None
        if take: s.take(x, z, rr)
        yaw = s.rng.uniform(0, 360) if yaw is None else yaw; return s.add(kind, x, s.h(x, z) + dy, z, yaw, scale, tuple(s.n(x, z, lean)) if lean else (0, 1, 0))
    def at(s, it, bx, by, bz):
        """A place on a model given in the workshop's own axes (x to its left), out in the world."""
        k = it[5]; a = np.radians(it[4]); x, z = -bx * k, bz * k; return it[1] + x * np.cos(a) + z * np.sin(a), it[2] + by * k, it[3] - x * np.sin(a) + z * np.cos(a)
    def on(s, it, kind, bx=0.0, bz=0.0, y=None, yaw=None, scale=1.0, up=(0, 1, 0)):
        """On top of something, or on a sill of it."""
        p = s.at(it, bx, top(it[0]) if y is None else y, bz); return s.add(kind, p[0], p[1], p[2], s.rng.uniform(0, 360) if yaw is None else yaw + it[4], scale, up)
