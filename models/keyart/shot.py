"""Composes key art out of the game's own models and writes it as a .shot file for keyart.blood.
    python models/keyart/shot.py hero|herotall|icon|flap0..5|sit|cut:<model>[,yaw,pitch] out.shot [out.mask.shot]
Axes are Bloodshot's: metres, +Y up, +Z the front of a model, +X its own left. Needs numpy."""
import json, math, os, struct, sys
import numpy as np
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); MODELS = os.environ.get('MODELS', R + '/build/models')
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
rgb = lambda h: lin(np.array([(h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255]))
MATS = {}
for l in open(R + '/docs/mats.txt'):
    q = l.split('#')[0].split()
    if len(q) >= 7: MATS[q[0]] = dict(layer=q[1], rgb=rgb(int(q[2], 16)), smooth=float(q[3]), metal=float(q[4]), glow=float(q[5]), trans=float(q[6]))
THIN = {'membrane', 'leaves', 'leaves_gold', 'needles', 'blades', 'petal', 'cloth', 'linen'}
def shipped(name):
    """The same from the file the game carries, for when the workshop's own is not here."""
    b = open(f'{R}/game/Assets/Resources/Models/{name}.bytes', 'rb').read(); o = 8; out = []; assert b[4:8] == b'BTM1'
    def u():
        nonlocal o; v = struct.unpack_from('<I', b, o)[0]; o += 4; return v
    def t():
        nonlocal o; n = u(); s = b[o:o + n].decode(); o += n; return s
    for _ in range(u()):
        node, mat = t(), t(); n, dyed = u(), u(); lo = np.frombuffer(b, '<f4', 3, o); size = np.frombuffer(b, '<f4', 3, o + 12); o += 24; p = np.frombuffer(b, '<u2', n * 3, o).reshape(n, 3) / 65535 * size + lo; o += 6 * n; nn = np.frombuffer(b, 'i1', n * 4, o).reshape(n, 4)[:, :3] / 127; o += 4 * n; M = MATS.get(mat, MATS['plain']); c = np.tile(np.asarray(M['rgb'], float), (n, 1))
        if dyed: d = np.frombuffer(b, 'u1', n * 4, o).reshape(n, 4) / 255; o += 4 * n; c = c * (1 - d[:, 3:]) + lin(d[:, :3]) * d[:, 3:]
        m = u(); wide = n > 65535; i = np.frombuffer(b, '<u4' if wide else '<u2', m, o).astype('u4'); o += m * (4 if wide else 2)
        if m: out.append(dict(node=node, mat=mat, p=p.astype(float), n=nn.astype(float), c=c, i=i))
    return out
def load(name):
    if not os.path.exists(f'{MODELS}/{name}.bsm'): return shipped(name)
    b = open(f'{MODELS}/{name}.bsm', 'rb').read(); o = 0
    def u():
        nonlocal o; v = struct.unpack_from('<I', b, o)[0]; o += 4; return v
    def t():
        nonlocal o; n = u(); s = b[o:o + n].decode(); o += n; return s
    t(); out = []
    for _ in range(u()):
        node, mat = t(), t(); n = u(); a = np.frombuffer(b, dtype=[('p', '<f4', 3), ('n', '<f4', 3), ('d', '<u4')], count=n, offset=o); o += 28 * n
        m = u(); i = np.frombuffer(b, '<u4', m, o).copy(); o += 4 * m; d = a['d']; k = (d >> 24)[:, None] / 255; M = MATS.get(mat, MATS['plain'])
        c = np.stack([lin((d >> s & 255) / 255) for s in (16, 8, 0)], 1); out.append(dict(node=node, mat=mat, p=a['p'].astype(float), n=a['n'].astype(float), c=M['rgb'] * (1 - k) + c * k, i=i))
    return out
def rot(axis, deg):
    a = np.array(axis, float); a /= np.linalg.norm(a); t = math.radians(deg); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]]); return np.eye(3) + math.sin(t) * K + (1 - math.cos(t)) * K @ K
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
def euler(yaw=0, pitch=0, roll=0): return rot(Y, yaw) @ rot(X, pitch) @ rot(Z, roll)
def box(parts): P = np.concatenate([q['p'] for q in parts]); return P.min(0), P.max(0)

# ---------------------------------------------------------------- the dragon's bones (docs/CONTRACT.md), and a way to bend it
J = dict(pelvis=(None, (0, 0, -.06)), chest=('pelvis', (0, .01, .08)), neck1=('chest', (0, .04, .15)), neck2=('neck1', (0, .085, .21)), head=('neck2', (0, .12, .27)), jaw=('head', (0, .095, .285)))
prev = 'pelvis'
for k, z in enumerate((-.12, -.22, -.33, -.44, -.54)): J[f'tail{k}'] = (prev, (0, 0, z)); prev = f'tail{k}'
for s, e in ((1, 'a'), (-1, 'b')):
    for n, par, x, y, z in (('sho', 'chest', .055, .05, .10), ('elb', 'sho', .20, .07, .06), ('wri', 'elb', .36, .08, .13), ('hip', 'pelvis', .05, -.03, -.07), ('kne', 'hip', .075, -.08, -.04), ('ank', 'kne', .07, -.13, -.09), ('fsh', 'chest', .045, -.03, .09), ('fel', 'fsh', .06, -.08, .06)): J[n + e] = (par if par in ('chest', 'pelvis') else par + e, (s * x, y, z))
ENDS = dict(pelvis=(0, .01, .08), chest=(0, .04, .15), neck1=(0, .085, .21), neck2=(0, .12, .27), head=(0, .105, .40), jaw=(0, .08, .39), tail0=(0, 0, -.22), tail1=(0, 0, -.33), tail2=(0, 0, -.44), tail3=(0, 0, -.54), tail4=(0, 0, -.60))
for s, e in ((1, 'a'), (-1, 'b')): ENDS.update({'sho' + e: (s * .20, .07, .06), 'elb' + e: (s * .36, .08, .13), 'hip' + e: (s * .075, -.08, -.04), 'kne' + e: (s * .07, -.13, -.09), 'ank' + e: (s * .07, -.15, -.03), 'fsh' + e: (s * .06, -.08, .06), 'fel' + e: (s * .055, -.125, .10)})
FING = [(.72, .07, .06), (.64, .06, -.14), (.47, .05, -.24)]
RAD = dict(pelvis=.05, chest=.055, neck1=.035, neck2=.03, head=.05, jaw=.02); [RAD.update({f'tail{k}': .03 - .004 * k}) for k in range(5)]
def seg(p, a, b): a, b = np.array(a), np.array(b); d = b - a; t = np.clip(((p - a) @ d) / max(1e-9, d @ d), 0, 1); return np.linalg.norm(p - a - t[:, None] * d, axis=1)
def weights(q):
    p, node = q['p'], q['node']; names = list(J); W = np.zeros((len(p), len(names))); at = names.index
    if node in ('jaw',): W[:, at('jaw')] = 1; return W
    if node in ('eye_l', 'eye_r', 'lid_l', 'lid_r'): W[:, at('head')] = 1; return W
    side = np.where(p[:, 0] >= 0, 'a', 'b')
    if node.startswith('wing'):
        for e, s in (('a', 1), ('b', -1)):
            m = side == e; r = p[m].copy(); r[:, 0] *= s; g = np.zeros((m.sum(), 4))
            # how far along the arm a corner is, measured across the membrane: root .055, elbow .20, wrist .36; the hand is everything outside the line from the wrist to the third finger's tip
            x = r[:, 0]; w3 = np.array([.36, .13]); f3 = np.array([.47, -.24]); d = f3 - w3; out = ((r[:, [0, 2]] - w3) @ np.array([-d[1], d[0]])) / np.linalg.norm(d)
            sm = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
            hand = sm(-.05, .03, out); fore = sm(.14, .26, x) * (1 - hand); root = 1 - sm(.045, .085, x); up = np.clip(1 - hand - fore, 0, 1); W[np.ix_(m, [at('chest')])] = (up * root)[:, None]; W[np.ix_(m, [at('sho' + e)])] = (up * (1 - root))[:, None]; W[np.ix_(m, [at('elb' + e)])] = fore[:, None]; W[np.ix_(m, [at('wri' + e)])] = hand[:, None]
        return W / np.maximum(1e-9, W.sum(1, keepdims=True))
    for k, n in enumerate(names):
        if n[:3] in ('sho', 'elb', 'wri') or n == 'jaw': continue
        d = seg(p, J[n][1], ENDS[n]); leg = n[:3] in ('hip', 'kne', 'ank', 'fsh', 'fel'); r = .018 if leg else RAD.get(n, .03); w = np.exp(-(np.maximum(d - r * .6, 0) / (.014 if leg else .024)) ** 2 * .7) * (1 if not leg else np.clip((-.02 - p[:, 1]) / .03, 0, 1) * (np.sign(p[:, 0]) == (1 if n[-1] == 'a' else -1))); W[:, k] = w
    if node == 'horns': up = (p[:, 2] > .06) & (p[:, 1] > .10) & (np.abs(p[:, 0]) > .013) | (p[:, 2] > .26) & (p[:, 1] > .1); W[up] = 0; W[up, at('head')] = 1
    z = W.sum(1) < 1e-6
    if z.any(): D = np.stack([seg(p[z], J[n][1], ENDS.get(n, J[n][1])) if n[:3] not in ('sho', 'elb', 'wri') and n != 'jaw' else np.full(z.sum(), 9.) for n in names], 1); W[np.where(z)[0], D.argmin(1)] = 1
    return W / W.sum(1, keepdims=True)
def bend(parts, pose):
    """pose: {joint: 3x3 rotation about that joint}. Joints ending in a are on the model's left (+x), b on its right."""
    G = {}
    for n, (par, at) in J.items(): Rm = pose.get(n, np.eye(3)); at = np.array(at, float); A = np.eye(4); A[:3, :3] = Rm; A[:3, 3] = at - Rm @ at; G[n] = (G[par] if par else np.eye(4)) @ A
    M = np.stack([G[n] for n in J]); out = []
    for q in parts: W = weights(q); T = np.einsum('vj,jab->vab', W, M); p = np.einsum('vab,vb->va', T[:, :3, :3], q['p']) + T[:, :3, 3]; n = np.einsum('vab,vb->va', T[:, :3, :3], q['n']); n /= np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)); out.append({**q, 'p': p, 'n': n})
    return out, G
def both(pose, n, f): pose[n + 'a'] = f(1); pose[n + 'b'] = f(-1)
def wings(pose, lift, fold=0, sweep=0, hand=0):
    """lift: degrees up at the shoulder. fold: how far the hand comes back in. sweep: whole wing back."""
    both(pose, 'sho', lambda s: rot(Z, s * lift) @ rot(Y, s * sweep)); both(pose, 'elb', lambda s: rot(Z, s * hand * .4) @ rot(Y, -s * fold * .6)); both(pose, 'wri', lambda s: rot(Z, s * hand) @ rot(Y, s * fold)); return pose

# ---------------------------------------------------------------- pictures
class Pic:
    def __init__(s): s.h = [0.] * 64; s.lamps = []; s.th = []; s.cam((0, 1, 5), (0, 0, 0)); s.trace(48); s.grade(); s.h[19] = 1.
    def cam(s, eye, aim, focal=.05, sensor=.024, stop=0, focus=None): s.h[0:3] = eye; s.h[3:6] = aim; s.h[6] = focal if False else sensor; s.h[7] = focal; s.h[8] = stop; s.h[9] = focus or float(np.linalg.norm(np.array(eye) - np.array(aim)))
    def trace(s, spp, bounces=6, denoise=3): s.h[20:23] = [spp, bounces, denoise]
    def dome(s, low, high): s.h[23:26] = low; s.h[26:29] = high
    def sky(s, elev, azim, turb=3.4, dust=1.3, exposure=1., cover=.3, dens=1., scale=1., cirrus=.3): s.h[10:19] = [exposure, elev, azim, turb, dust, cover, dens, scale, cirrus]
    def fog(s, density, fall, base, start, most, color, sun=0, g=.6): s.h[30:40] = [density, fall, base, start, most, *color, sun, g]
    def grade(s, contrast=1.02, at=1.2, bloom=.05, radius=22, vignette=.0): s.h[40:45] = [contrast, at, bloom, radius, vignette]
    def sun(s, elev, azim, power, color=(1, .72, .42), soft=1.2): e, a = math.radians(elev), math.radians(azim); to = np.array([math.sin(a) * math.cos(e), math.sin(e), math.cos(a) * math.cos(e)]); s.lamps.append((0, (0, 0, 0), tuple(-to), soft, 0, tuple(np.array(color) * power))); return to
    def panel(s, at, aim, w, h, flux): s.lamps.append((1, at, aim, w, h, flux))
    def bulb(s, at, power, r=.02): s.lamps.append((2, at, (0, 0, 0), r, 0, power))
    def put(s, parts, at=(0, 0, 0), size=1., turn=None, places=None, finish=None, only=None, tint=None):
        """parts from load() or bend(). places: many (at, size, turn) instead of one."""
        P = places or [(at, size, turn)]; T = [np.concatenate([((np.eye(3) if t is None else t) * z).T.ravel(), a]) for a, z, t in P]
        for q in parts:
            if only and not only(q): continue
            M = dict(MATS.get(q['mat'], MATS['plain'])); f = dict(rough=max(.04, 1 - .9 * M['smooth']), metal=M['metal'], through=0, deep=0, glow=(0, 0, 0), coat=0, bump=.35, mottle=.45, scale=14 / max(1e-6, P[0][1]), sheen=0)
            if q['mat'] in THIN: f['through'] = min(.7, M['trans'] * .62)
            elif M['trans'] > .25: f['deep'] = .0012 * M['trans']
            if M['glow'] > 0: f['glow'] = tuple(M['rgb'] ** 1.7 * M['glow'] * 5)
            if M['metal'] > .5: f.update(mottle=.18, bump=.05)
            if q['mat'] in ('glass', 'eye', 'pupil', 'porcelain', 'glaze', 'fruit'): f.update(coat=.7, mottle=.05, bump=0)
            if finish: f.update(finish(q) or {})
            s.th.append((f, q, T, tint))
    def write(s, path, mask=False):
        h = list(s.h)
        if mask: h[10] = 0; h[23:29] = [0] * 6; h[30] = 0; h[20:23] = [32, 1, 0]; h[19] = 1; h[40:45] = [1, 9, 0, 1, 0]
        o = open(path, 'wb'); o.write(struct.pack('<64f', *h)); L = [] if mask else s.lamps; o.write(struct.pack('<I', len(L)))
        for k, p, a, w, hh, c in L: o.write(struct.pack('<I11f', k, *p, *a, w, hh, *c))
        o.write(struct.pack('<I', len(s.th)))
        for f, q, T, tint in s.th:
            g = (4, 4, 4) if mask else f['glow']; o.write(struct.pack('<12f', f['rough'], 0 if mask else f['metal'], 0 if mask else f['through'], 0 if mask else f['deep'], *g, 0 if mask else f['coat'], 0 if mask else f['bump'], 0 if mask else f['mottle'], f['scale'], f['sheen'])); c = q['c'] * (tint if tint is not None else 1); c = np.clip(c * (0 if mask else 1), 0, 1)
            nn = q['n'] / np.maximum(1e-6, np.linalg.norm(q['n'], axis=1, keepdims=True)); nn[np.linalg.norm(q['n'], axis=1) < 1e-6] = (0, 1, 0); a = np.concatenate([q['p'], nn, c], 1).astype('<f4'); o.write(struct.pack('<I', len(a))); o.write(a.tobytes()); o.write(struct.pack('<I', len(q['i']))); o.write(q['i'].astype('<u4').tobytes()); o.write(struct.pack('<I', len(T))); o.write(np.array(T, '<f4').tobytes())
        o.close(); print(f'{path}: {sum(len(q["i"]) // 3 * len(T) for _, q, T, _ in s.th)} triangles', file=sys.stderr)

def shape(p, n, c, i, mat='plain', node='body'): return dict(node=node, mat=mat, p=np.array(p, float), n=np.array(n, float), c=np.broadcast_to(np.array(c, float), (len(p), 3)).copy(), i=np.array(i, 'u4'))
def field(x0, x1, z0, z1, nx, nz, height, colour, mat='turf'):
    """A piece of ground: height(x, z) and colour(x, z, h) take arrays."""
    xs = np.linspace(x0, x1, nx); zs = np.linspace(z0, z1, nz); gx, gz = np.meshgrid(xs, zs); h = height(gx, gz); p = np.stack([gx, h, gz], -1).reshape(-1, 3); dx = np.gradient(h, xs, axis=1); dz = np.gradient(h, zs, axis=0); n = np.stack([-dx, np.ones_like(h), -dz], -1).reshape(-1, 3); n /= np.linalg.norm(n, axis=1, keepdims=True)
    a = np.arange(nx * nz).reshape(nz, nx); q = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, :-1], a[1:, 1:], a[:-1, 1:]], -1).ravel(); s = shape(p, n, (1, 1, 1), q, mat); s['c'] = colour(gx, gz, h).reshape(-1, 3); return s
def noise(x, z, k, seed=0):
    r = np.random.default_rng(seed); v = 0
    for o in range(5): a, b, c, d = r.uniform(0, 6.28, 4); f = k * 1.9 ** o; v = v + np.sin(x * f * math.cos(a) + z * f * math.sin(a) + b + 1.3 * np.sin(z * f * .7 * math.cos(c) - x * f * .6 + d)) * .55 ** o
    return v / 1.8

DRAGON_FINISH = lambda q: dict(bump=.7, mottle=.35, scale=58 / DS[0], sheen=1) if q['mat'] in ('scales', 'belly') else dict(through=.72, rough=.42, bump=.25, scale=26 / DS[0]) if q['mat'] == 'membrane' else dict(mottle=.2)
DS = [1.]
def dragon(pose): return bend(load('dragon'), pose)[0]
def have(n): return os.path.exists(f'{MODELS}/{n}.bsm')
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pictures.py')).read())

if __name__ == '__main__':
    what, out = sys.argv[1:3]; name, *a = what.split(':'); p, size = PICTURES[name](*a); p.write(out)
    if len(sys.argv) > 3: p.write(sys.argv[3], True)
    if hasattr(p, 'info'): json.dump(p.info, open(out.replace('.shot', '.json'), 'w'))
    print(f'{size[0]}x{size[1]}')
