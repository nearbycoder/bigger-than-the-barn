#!/usr/bin/env python3
"""Makes a model's coarser copies again from the fine one, without holes:   tools/relod.py barrel hay sack ...      ONLY=_l1 for one of the two
Leaves and petals stay as they are. Each part is welded, simplified by quadric error to as many triangles as the old copy had (MORE=1.3 for more), and gets its hard edges, colours and shade back from the nearest place on the fine model. Needs numpy, scipy, fast-simplification."""
import os, struct, sys
import numpy as np
from scipy.spatial import cKDTree
import fast_simplification as fs
M = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'game/Assets/Resources/Models/'); MORE = float(os.environ.get('MORE', '1.1'))
def read(name):
    b = open(M + name + '.bytes', 'rb').read(); assert b[4:8] == b'BTM1'; o = 8; out = []
    def u():
        nonlocal o; v = struct.unpack_from('<I', b, o)[0]; o += 4; return v
    def t():
        nonlocal o; n = u(); s = b[o:o + n]; o += n; return s
    for _ in range(u()):
        node, mat = t(), t(); n, dyed = u(), u(); lo = np.frombuffer(b, '<f4', 3, o); size = np.frombuffer(b, '<f4', 3, o + 12); o += 24
        p = np.frombuffer(b, '<u2', n * 3, o).reshape(n, 3) / 65535 * size + lo; o += 6 * n; nn = np.frombuffer(b, 'i1', n * 4, o).reshape(n, 4).copy(); o += 4 * n; d = None
        if dyed: d = np.frombuffer(b, 'u1', n * 4, o).reshape(n, 4).copy(); o += 4 * n
        m = u(); wide = n > 65535; i = np.frombuffer(b, '<u4' if wide else '<u2', m, o).astype(int); o += m * (4 if wide else 2); out.append([node, mat, p, nn, d, i])
    return out
def write(name, parts):
    s = [struct.pack('<I', 4), b'BTM1', struct.pack('<I', len(parts))]
    for node, mat, p, nn, d, i in parts:
        lo = p.min(0) if len(p) else np.zeros(3); size = np.maximum(p.max(0) - lo, 1e-9) if len(p) else np.ones(3); s += [struct.pack('<I', len(node)), node, struct.pack('<I', len(mat)), mat, struct.pack('<II', len(p), int(d is not None)), lo.astype('<f4').tobytes(), size.astype('<f4').tobytes(), np.rint((p - lo) / size * 65535).clip(0, 65535).astype('<u2').tobytes(), nn.astype('i1').tobytes()]
        if d is not None: s.append(d.astype('u1').tobytes())
        s += [struct.pack('<I', len(i)), i.astype('<u4' if len(p) > 65535 else '<u2').tobytes()]
    open(M + name + '.bytes', 'wb').write(b''.join(s))
def shells(tri, n):   # which connected piece every triangle belongs to
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    e = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]]]); _, l = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)), directed=False); return l[tri[:, 0]]
def thin(part, want):
    node, mat, p, nn, d, i = part; tri = i.reshape(-1, 3); span = np.ptp(p, axis=0).max(); key = np.rint(p / max(span, 1e-6) * 20000).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); W = p[first]; T = inv[tri]; T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
    if len(T) > want and want >= 4:
        # every closed piece keeps its share and at least the 12 triangles of a box, so nothing comes apart; the smallest go first when there is no room
        L = shells(T, len(W)); ids, cnt = np.unique(L, return_counts=True); ext = np.array([np.ptp(W[np.unique(T[L == k])], axis=0).max() for k in ids]); order = np.argsort(-ext); room = want; goal = {}; share = want / len(T)
        for k in order:
            g = int(min(cnt[k], max(12, round(cnt[k] * share)))); goal[ids[k]] = g if room > 0 else 0; room -= g
        P, F, at = [], [], 0
        for k in ids:
            g = goal[k]
            if g == 0: continue
            t = T[L == k]; used, r = np.unique(t, return_inverse=True); v = W[used]; t = r.reshape(-1, 3)
            for agg in (3, 5, 7, 9):   # gently first; some shapes need a firmer hand to get down to size
                if len(t) <= g * 1.1: break
                v2, t2 = fs.simplify(v.astype(np.float32), t.astype(np.int32), target_count=g, agg=agg)
                if len(t2) >= 4: v, t = v2, t2
            P.append(v); F.append(t + at); at += len(v)
        W, T = np.concatenate(P).astype(float), np.concatenate(F).astype(int)
    fn = np.cross(W[T[:, 1]] - W[T[:, 0]], W[T[:, 2]] - W[T[:, 0]]); area = np.linalg.norm(fn, axis=1); keep = area > 1e-12; T, fn, area = T[keep], fn[keep], area[keep]; unit = fn / area[:, None]; near = [[] for _ in W]
    for f, t in enumerate(T):
        for v in t: near[v].append(f)
    P, Nn, I, seen = [], [], [], {}
    for f, t in enumerate(T):
        for v in t:
            g = [q for q in near[v] if unit[q] @ unit[f] > .72]; n = fn[g].sum(0); n /= max(np.linalg.norm(n), 1e-12); k = (int(v), *np.rint(n * 20).astype(int)); j = seen.get(k)
            if j is None: j = seen[k] = len(P); P.append(W[v]); Nn.append(n)
            I.append(j)
    P, Nn = np.array(P), np.array(Nn); tree = cKDTree(np.c_[p / span, nn[:, :3] / 127 * .06]); _, w = tree.query(np.c_[P / span, Nn * .06]); return [node, mat, P, np.c_[np.rint(Nn * 127), nn[w, 3]].astype('i1'), None if d is None else d[w], np.array(I)]
THIN = {b'membrane', b'leaves', b'leaves_gold', b'needles', b'blades', b'petal', b'grass'}
for name in sys.argv[1:]:
    fine = read(name)
    for l in os.environ.get('ONLY', '_l1 _l2').split():
        was = read(name + l); old = {}; new = [q for q in was if q[1] in THIN]
        for q in was: old[q[0], q[1]] = old.get((q[0], q[1]), 0) + len(q[5]) // 3
        full = {}
        for q in fine: full[q[0], q[1]] = full.get((q[0], q[1]), 0) + len(q[5]) // 3
        for q in fine:
            if q[1] in THIN: continue
            w = int(old.get((q[0], q[1]), 0) * MORE * (len(q[5]) // 3) / max(1, full[q[0], q[1]]))
            if w >= 4 and len(q[5]):
                r = thin(q, w); new += [r] if len(r[5]) // 3 <= w * 1.5 + 24 else [o for o in was if (o[0], o[1]) == (q[0], q[1]) and not any(o is n for n in new)]
        write(name + l, new); print(name + l, sum(old.values()), '->', sum(len(q[5]) // 3 for q in new), 'triangles')
