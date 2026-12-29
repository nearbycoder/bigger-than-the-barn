"""Noise, curves and distances on the valley's grid."""
import numpy as np
from scipy.spatial import cKDTree
import ctypes, os, subprocess
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
def lib(name):
    so = os.path.join(ROOT, 'build', 'valley_%s.so' % name); c = os.path.join(HERE, name + '.c'); os.makedirs(os.path.dirname(so), exist_ok=True)
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(c): subprocess.run(['gcc', '-O3', '-march=native', '-fno-math-errno', '-shared', '-fPIC', c, '-o', so, '-lm'], check=True)
    return ctypes.CDLL(so)
FAST = lib('fast'); _p, _l, _i, _d = ctypes.c_void_p, ctypes.c_long, ctypes.c_int, ctypes.c_double; FAST.perlin.argtypes = [_p, _p, _p, _l, _d, _d, _d, _d, _i]; FAST.nearest.argtypes = [_p, _p, _p, _p, _l, _p, _i]
N, C, HALF = 1025, 4.0, 2048.0
ax = -HALF + C * np.arange(N); X, Z = np.meshgrid(ax, ax)            # arrays are [z][x]
M = 1024; am = -HALF + C * (np.arange(M) + .5); MX, MZ = np.meshgrid(am, am)

def sat(v): return np.clip(v, 0, 1)
def ss(a, b, v): t = sat((v - a) / (b - a)); return t * t * (3 - 2 * t)
def lerp(a, b, t): return a + (b - a) * t
def smax(a, b, k): h = sat(.5 + .5 * (a - b) / k); return b + (a - b) * h + k * h * (1 - h)
def smin(a, b, k): return -smax(-a, -b, k)

def perlin(x, z, seed, scale=1.0, ox=0.0, oz=0.0):
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); x, z = np.ascontiguousarray(x), np.ascontiguousarray(z); o = np.empty(x.shape, np.float32); FAST.perlin(x.ctypes.data, z.ctypes.data, o.ctypes.data, x.size, scale, scale, ox, oz, int(seed)); return o
def fbm(x, z, size, octaves, seed, gain=.5):
    o, a, s = 0, 1, 0
    for i in range(octaves): f = 2.03 ** i / size; o = o + a * perlin(x, z, seed + i, f, 17.3 * i, -9.1 * i); s += a; a *= gain
    return o / s
def ridged(x, z, size, octaves, seed, gain=.5):
    o, a, s, w = 0, 1, 0, 1
    for i in range(octaves): f = 2.05 ** i / size; r = (1 - np.abs(perlin(x, z, seed + i, f, 7.7 * i, 3.1 * i))) ** 2 * w; w = sat(r * 1.4); o = o + a * r; s += a; a *= gain
    return o / s
def cells(x, z, size, seed):
    """Distance to the border between neighbouring scales, in sizes, and each one's own number."""
    r = np.random.default_rng(seed); n = int(5000 / size) + 4; g = np.stack(np.meshgrid(np.arange(n), np.arange(n)), -1).reshape(-1, 2).astype(float); g[:, 0] += .5 * (g[:, 1] % 2); p = (g + r.uniform(-.22, .22, g.shape)) * size - 2500
    d, i = cKDTree(p).query(np.stack([x.ravel(), z.ravel()], -1), k=2, workers=-1); return ((d[:, 1] - d[:, 0]) / size).reshape(x.shape), (i[:, 0] * .61803 % 1).reshape(x.shape)

def curve(pts, step=3.0):
    """A smooth line through control points (x, z, and anything else), a point every step metres."""
    p = np.array(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]; n = max(2, int(np.hypot(*(c - b)[:2]) / (step * .5))); t = np.linspace(0, 1, n, endpoint=False)[:, None]
        k = [0]; 
        for q, r in ((a, b), (b, c), (c, d)): k.append(k[-1] + max(1e-3, np.hypot(*(r - q)[:2])) ** .5)
        T = k[1] + t * (k[2] - k[1]); A1 = (k[1] - T) / (k[1] - k[0]) * a + (T - k[0]) / (k[1] - k[0]) * b; A2 = (k[2] - T) / (k[2] - k[1]) * b + (T - k[1]) / (k[2] - k[1]) * c; A3 = (k[3] - T) / (k[3] - k[2]) * c + (T - k[2]) / (k[3] - k[2]) * d
        B1 = (k[2] - T) / (k[2] - k[0]) * A1 + (T - k[0]) / (k[2] - k[0]) * A2; B2 = (k[3] - T) / (k[3] - k[1]) * A2 + (T - k[1]) / (k[3] - k[1]) * A3; out.append((k[2] - T) / (k[2] - k[1]) * B1 + (T - k[1]) / (k[2] - k[1]) * B2)
    q = np.vstack(out + [p[-2:-1]]); s = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(q[:, :2], axis=0).T))]); m = max(2, int(round(s[-1] / step)) + 1); u = np.linspace(0, s[-1], m); return np.stack([np.interp(u, s, q[:, k]) for k in range(q.shape[1])], -1)
def near(line, x=X, z=Z):
    """Distance to a line and the number of the nearest point on it."""
    x, z = np.ascontiguousarray(np.asarray(x, float)), np.ascontiguousarray(np.asarray(z, float)); p = np.ascontiguousarray(line[:, :2].astype(float)); d = np.empty(x.shape, np.float32); i = np.empty(x.shape, np.int32); FAST.nearest(x.ctypes.data, z.ctypes.data, d.ctypes.data, i.ctypes.data, x.size, p.ctypes.data, len(p)); return d, i
def grid(p): return (np.asarray(p, float) + HALF) / C

def height(H, x, z):
    """The same Catmull-Rom surface as Valley.Height."""
    fx, fz = np.clip(grid(x), 0, N - 1.0001), np.clip(grid(z), 0, N - 1.0001); i, j = fx.astype(int), fz.astype(int); t, u = fx - i, fz - j
    def w(t): t2, t3 = t * t, t * t * t; return -.5 * t3 + t2 - .5 * t, 1.5 * t3 - 2.5 * t2 + 1, -1.5 * t3 + 2 * t2 + .5 * t, .5 * (t3 - t2)
    a, b = w(t), w(u); o = 0
    for m in range(4):
        for k in range(4): o = o + b[m] * a[k] * H[np.clip(j + m - 1, 0, N - 1), np.clip(i + k - 1, 0, N - 1)]
    return o
def normal(H, x, z, s=2.0): n = np.stack([height(H, x - s, z) - height(H, x + s, z), 2 * s + 0 * np.asarray(x, float), height(H, x, z - s) - height(H, x, z + s)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
def pick(A, x, z):
    """Nearest value of a grid map (1025 or 1024 wide)."""
    if A.shape[0] == N: i, j = np.rint(grid(x)), np.rint(grid(z))
    else: i, j = np.floor(grid(x)), np.floor(grid(z))
    return A[np.clip(j, 0, A.shape[0] - 1).astype(int), np.clip(i, 0, A.shape[1] - 1).astype(int)]
