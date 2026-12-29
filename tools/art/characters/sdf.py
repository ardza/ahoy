"""Small numpy sculpting kit: signed-distance shapes blended together, then turned into a mesh.
Space everywhere in these tools: x = the character's left, y = up, z = forward, metres."""
import numpy as np

A = lambda *a: np.array(a, float)
def nrm(v): v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-12)
def sstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * .25
def smax(a, b, k): return -smin(-a, -b, k)

def euler(rx=0, ry=0, rz=0):
    cx, sx, cy, sy, cz, sz = np.cos(rx), np.sin(rx), np.cos(ry), np.sin(ry), np.cos(rz), np.sin(rz)
    X = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]); Y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return Y @ X @ Z

class Prim:
    def __init__(s, f, mn, mx, k=None, sub=False, tag=None, col=None):
        s.f, s.mn, s.mx, s.k, s.sub, s.tag, s.col = f, np.asarray(mn, float), np.asarray(mx, float), k, sub, tag, col
    def at(s, M, t):
        """Same shape moved by rotation-scale M (uniform scale) and translation t."""
        sc = np.cbrt(abs(np.linalg.det(M))); I = np.linalg.inv(M); f = s.f
        c = np.array([[x, y, z] for x in (s.mn[0], s.mx[0]) for y in (s.mn[1], s.mx[1]) for z in (s.mn[2], s.mx[2])]) @ M.T + t
        return Prim(lambda P: f((P - t) @ I.T) * sc, c.min(0), c.max(0), None if s.k is None else s.k * sc, s.sub, s.tag, s.col)

def ell(c, r, rot=None, **o):
    c = np.asarray(c, float); r = np.asarray(r, float); R = r.max() * 1.02; M = euler(*rot) if rot is not None else None
    def f(P):
        q = P - c
        if M is not None: q = q @ M
        k0 = np.sqrt(((q / r) ** 2).sum(1)); k1 = np.sqrt(((q / r ** 2) ** 2).sum(1))
        return np.where(k1 < 1e-6, -r.min(), k0 * (k0 - 1) / np.maximum(k1, 1e-9))
    return Prim(f, c - R, c + R, **o)

def cap(a, b, ra, rb=None, flat=None, **o):
    """Round cone. flat=(axis, factor) squashes the section along an axis."""
    a = np.asarray(a, float); b = np.asarray(b, float); rb = ra if rb is None else rb; d = b - a; L = max(d @ d, 1e-12); R = max(ra, rb)
    if flat is not None: ax = nrm(np.asarray(flat[0], float)); ff = 1 / flat[1] - 1
    def f(P):
        q = P - a; h = np.clip(q @ d / L, 0, 1); e = q - h[:, None] * d
        if flat is not None: e = e + (e @ ax)[:, None] * ax * ff
        return (np.sqrt((e ** 2).sum(1)) - (ra + (rb - ra) * h)) * (1 if flat is None else flat[1] ** .5)
    return Prim(f, np.minimum(a, b) - R, np.maximum(a, b) + R, **o)

def box(c, h, r=.02, rot=None, **o):
    c = np.asarray(c, float); h = np.asarray(h, float); R = np.linalg.norm(h); M = euler(*rot) if rot is not None and np.ndim(rot) == 1 else rot
    def f(P):
        q = P - c
        if M is not None: q = q @ M
        q = np.abs(q) - h + r
        return np.sqrt((np.maximum(q, 0) ** 2).sum(1)) + np.minimum(q.max(1), 0) - r
    return Prim(f, c - R, c + R, **o)

def spline(pts, n, closed=False):
    """Catmull-Rom through points (any number of columns)."""
    p = np.asarray(pts, float); m = len(p); out = []
    if m == 2 and not closed: return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    seg = m if closed else m - 1; ts = np.linspace(0, seg, n, endpoint=not closed)
    for t in ts:
        i = min(int(t), seg - 1); u = t - i
        g = (lambda j: p[j % m]) if closed else (lambda j: p[j] if 0 <= j < m else (2 * p[0] - p[1] if j < 0 else 2 * p[-1] - p[-2]))
        a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        out.append(.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3))
    return np.array(out)

def path(pts, radii, n=None, flat=None, **o):
    """Smooth tapering strand through points; radii as a list per point or (start, end)."""
    pts = np.asarray(pts, float); radii = np.asarray(radii, float)
    if len(radii) != len(pts): radii = np.interp(np.linspace(0, 1, len(pts)), np.linspace(0, 1, len(radii)), radii)
    q = spline(np.c_[pts, radii], n or (len(pts) - 1) * 18 + 1); q[:, 3] = np.maximum(q[:, 3], .002)
    P0, P1, R = q[:-1, :3], q[1:, :3], q[:, 3]; o.setdefault('k', None); rm = R.max()
    caps = [cap(P0[i], P1[i], R[i], R[i + 1], flat=flat) for i in range(len(P0))]
    def f(P):
        d = caps[0].f(P)
        for c in caps[1:]: d = np.minimum(d, c.f(P))
        return d
    return Prim(f, q[:, :3].min(0) - rm, q[:, :3].max(0) + rm, **o)

def fold(prims, P, k):
    d = np.full(len(P), 1e3)
    for p in prims:
        kk = p.k if p.k is not None else k; pad = kk + .02
        m = np.all((P >= p.mn - pad) & (P <= p.mx + pad), 1)
        if not m.any(): continue
        q = p.f(P[m]); d[m] = smax(d[m], -q, kk) if p.sub else smin(d[m], q, kk)
    return d

class Shape:
    """prims blended with k, then optional post(P, d) for shells, cuts and folds."""
    def __init__(s, prims, k=.03, post=None): s.prims, s.k, s.post = prims, k, post
    def d(s, P):
        out = np.empty(len(P))
        for i in range(0, len(P), 400000):
            q = P[i:i + 400000]; d = fold(s.prims, q, s.k); out[i:i + 400000] = s.post(q, d) if s.post else d
        return out
    def raw(s, P): return fold(s.prims, P, s.k)
    def near(s, P, key='col'):
        """For each point, the given property of the closest solid shape."""
        best = np.full(len(P), 1e9); idx = np.zeros(len(P), int); ps = [p for p in s.prims if not p.sub]
        for i, p in enumerate(ps):
            m = np.all((P >= p.mn - .05) & (P <= p.mx + .05), 1)
            q = np.full(len(P), 1e8); q[m] = p.f(P[m]); b = q < best; best[b] = q[b]; idx[b] = i
        return idx, [getattr(p, key) for p in ps]
    def tagd(s, P, tag):
        d = np.full(len(P), 1e3)
        for p in s.prims:
            if not p.sub and p.tag == tag: d = np.minimum(d, p.f(P))
        return d
    def bounds(s):
        ps = [p for p in s.prims if not p.sub]; return np.min([p.mn for p in ps], 0), np.max([p.mx for p in ps], 0)
    def grad(s, P, e=.0015):
        g = np.stack([s.d(P + v) - s.d(P - v) for v in np.eye(3) * e], 1); return g / np.maximum(np.linalg.norm(g, axis=1), 1e-9)[:, None]

def mesh(shape, cell, clip=None, snap=2):
    """Surface nets: returns vertices and quads."""
    mn, mx = shape.bounds(); mn = mn - cell * 3 - .012; mx = mx + cell * 3 + .012
    if clip is not None: mn = np.maximum(mn, clip[0]); mx = np.minimum(mx, clip[1])
    n = np.ceil((mx - mn) / cell).astype(int) + 1; ax = [mn[i] + np.arange(n[i]) * cell for i in range(3)]
    # coarse pass first so only cells near the surface are evaluated finely
    g = np.full(n, 1e3); s = 4; co = [a[::s] for a in ax]; G = np.stack(np.meshgrid(*co, indexing='ij'), -1).reshape(-1, 3)
    c = shape.d(G).reshape([len(a) for a in co]); near = np.abs(c) < cell * s * 1.9 + .012
    big = np.repeat(np.repeat(np.repeat(c, s, 0), s, 1), s, 2)[:n[0], :n[1], :n[2]]; g[:] = big
    nn = near.copy()
    for a in range(3):
        nn |= np.roll(near, 1, a) | np.roll(near, -1, a)
    M = np.repeat(np.repeat(np.repeat(nn, s, 0), s, 1), s, 2)[:n[0], :n[1], :n[2]]; I = np.argwhere(M)
    g[M] = shape.d(np.stack([ax[i][I[:, i]] for i in range(3)], 1)); g[g == 0] = 1e-9
    q = [g[a:n[0] - 1 + a, b:n[1] - 1 + b, d:n[2] - 1 + d] for a in (0, 1) for b in (0, 1) for d in (0, 1)]
    neg = sum((x < 0).astype(int) for x in q); act = np.argwhere((neg > 0) & (neg < 8)); C = np.stack([x[tuple(act.T)] for x in q], 1)
    acc = np.zeros((len(act), 3)); cnt = np.zeros(len(act)); off = np.array([[a, b, d] for a in (0, 1) for b in (0, 1) for d in (0, 1)])
    for i in range(8):
        for j in range(i + 1, 8):
            if np.abs(off[i] - off[j]).sum() != 1: continue
            m = (C[:, i] < 0) != (C[:, j] < 0); t = np.where(m, C[:, i] / np.where(m, C[:, i] - C[:, j], 1), 0)
            acc[m] += off[i] + (off[j] - off[i]) * t[m, None]; cnt[m] += 1
    V = mn + (act + acc / cnt[:, None]) * cell; ids = np.full(n, -1); ids[tuple(act.T)] = np.arange(len(act)); F = []
    neg = g < 0
    for a in range(3):
        b, c = (a + 1) % 3, (a + 2) % 3; sl = [slice(1, -1)] * 3; sl[a] = slice(0, -1); s2 = list(sl); s2[a] = slice(1, None)
        x = np.argwhere(neg[tuple(sl)] != neg[tuple(s2)]); base = np.array([1, 1, 1]); base[a] = 0; x = x + base
        inside = neg[tuple(x.T)]; eb = np.zeros(3, int); eb[b] = 1; ec = np.zeros(3, int); ec[c] = 1
        f = np.stack([ids[tuple((x - eb - ec).T)], ids[tuple((x - ec).T)], ids[tuple(x.T)], ids[tuple((x - eb).T)]], 1)
        f[~inside] = f[~inside][:, ::-1]; F.append(f)
    F = np.concatenate(F); F = F[(F >= 0).all(1)]
    for _ in range(snap):   # pull the points exactly onto the surface
        N = shape.grad(V); V = V - N * np.clip(shape.d(V), -cell, cell)[:, None] * .8
    return V, F

def sweep(pts, ra, rb=None, seg=12, n=None, up=(0, 0, 1), section=None, caps=True, closed=False):
    """Tube along a curve. ra/rb: half widths along 'side' and 'up'. Returns V, quads/tris list, and (u,v) of each point."""
    pts = np.asarray(pts, float); k = len(pts); ra = np.broadcast_to(np.asarray(ra, float), (k,)) if np.ndim(ra) == 0 or len(ra) == k else np.interp(np.linspace(0, 1, k), np.linspace(0, 1, len(ra)), ra)
    rb = ra if rb is None else (np.broadcast_to(np.asarray(rb, float), (k,)) if np.ndim(rb) == 0 or len(rb) == k else np.interp(np.linspace(0, 1, k), np.linspace(0, 1, len(rb)), rb))
    upv = np.broadcast_to(np.asarray(up, float), (k, 3)); q = np.c_[pts, ra, rb, upv]
    q = spline(q, n or k, closed) if n else q; P = q[:, :3]; m = len(P)
    T = np.roll(P, -1, 0) - np.roll(P, 1, 0) if closed else np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]
    S = np.cross(q[:, 5:8], T); S /= np.linalg.norm(S, axis=1)[:, None]; U = np.cross(T, S)
    a = np.arange(seg) / seg * 2 * np.pi; sec = np.stack([np.cos(a), np.sin(a)], 1) if section is None else np.asarray(section, float); seg = len(sec)
    V = (P[:, None] + S[:, None] * (sec[:, 0] * q[:, 3:4])[..., None] + U[:, None] * (sec[:, 1] * q[:, 4:5])[..., None]).reshape(-1, 3); F = []
    for i in range(m if closed else m - 1):
        for j in range(seg):
            a0, a1 = i * seg + j, i * seg + (j + 1) % seg; b = ((i + 1) % m) * seg; F.append((a0, a1, b + (j + 1) % seg, b + j))
    uv = np.stack(np.meshgrid(np.arange(m) / max(m - 1, 1), np.arange(seg) / seg, indexing='ij'), -1).reshape(-1, 2)
    if caps and not closed:
        V = np.r_[V, P[:1], P[-1:]]; uv = np.r_[uv, [[0, 0]], [[1, 0]]]; c0, c1 = len(V) - 2, len(V) - 1; e = (m - 1) * seg
        for j in range(seg): F.append((c0, (j + 1) % seg, j)); F.append((c1, e + j, e + (j + 1) % seg))
    return V, F, uv
