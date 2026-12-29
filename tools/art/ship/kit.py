"""Modelling kit for the Ahoy ship. Build in ship space (x starboard, y up, z bow, metres);
mesh() converts to Blender space so an FBX with bake axis conversion OFF lands correctly in Unity."""
import bpy, math, random, zlib, numpy as np

TAU = math.tau
def V(*a): return np.array(a, float)
def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v) + 1e-12)
def curve(p, m=3, w=None):
    """Catmull-Rom through the points; w is an optional value per point carried along"""
    p = np.asarray(p, float); q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); out = []; T = []
    for i in range(1, len(q) - 2):
        for t in np.arange(m) / m: out.append(.5 * (2 * q[i] + (q[i+1] - q[i-1]) * t + (2 * q[i-1] - 5 * q[i] + 4 * q[i+1] - q[i+2]) * t * t + (3 * q[i] - q[i-1] - 3 * q[i+1] + q[i+2]) * t ** 3)); T.append(i - 1 + t)
    out.append(p[-1]); T.append(len(p) - 1.); return np.array(out) if w is None else (np.array(out), np.interp(T, range(len(p)), w))
def smooth(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)
def to_bl(p): p = np.asarray(p, float); return np.stack([-p[..., 0], -p[..., 2], p[..., 1]], -1)
def wob(p, s=1., seed=0.):
    """cheap smooth 3d noise, about -1..1, vector valued"""
    p = np.asarray(p, float) * s
    x, y, z = p[..., 0] + seed, p[..., 1] - seed * 1.7, p[..., 2] + seed * .6
    f = lambda a, b, c: (np.sin(a * 1.7 + 1.3 * np.sin(b * 1.1 + c)) + np.sin(b * 2.3 + 1.1 * np.sin(c * 1.3 + a)) + np.sin(c * 1.9 + 1.2 * np.sin(a * 1.5 + b))) / 3
    return np.stack([f(x, y, z), f(y + 4, z, x), f(z + 9, x, y)], -1)

def rect(w, t, b=.015, seg=1):
    """bevelled rectangle, returns points and face tags"""
    b = min(b, w * .45, t * .45); P = []; T = []; names = iter('sfsf')
    for (cx, cy, a0) in ((w/2-b, t/2-b, 90), (w/2-b, -t/2+b, 0), (-w/2+b, -t/2+b, -90), (-w/2+b, t/2-b, -180)):
        for k in range(seg + 1):
            a = math.radians(a0 - 90 * k / seg); P.append((cx + b * math.cos(a), cy + b * math.sin(a))); T.append('b' if k < seg else next(names))
    return np.array(P), T
def ring(r, n, squash=1., phase=0.):
    a = np.arange(n) / n * TAU + phase
    return np.stack([np.cos(a) * r, -np.sin(a) * r * squash], 1), ['r'] * n

class Kit:
    """collects closed parts. Every loop stores u (metres along grain), v (metres across), f (0..1 inside a trim band)."""
    def __init__(s, name, cut=None):
        s.name = name; s.rng = random.Random(zlib.crc32(name.encode())); s.cut = cut
        s.P = []; s.F = []; s.uv = []; s.mat = []; s.rnd = []; s.tint = []; s.nv = 0; s.parts = 0; s.group = 0; s.grp = []; s.vary = .10; s.bands = {}
    def r(s, a=0., b=1.): return s.rng.uniform(a, b)
    def add(s, P, F, UV, mat, tint=None, isl=None, out=None):
        P = np.asarray(P, float); q = to_bl(P); vol = 0.; c = q.mean(0)
        if out is not None: c = c - to_bl(np.asarray(out, float)) * 5
        for f in F:
            a = q[f[0]] - c
            for i in range(1, len(f) - 1): vol += np.dot(a, np.cross(q[f[i]] - c, q[f[i+1]] - c))
        if vol < 0: F = [f[::-1] for f in F]; UV = [u[::-1] for u in UV]
        if tint is None: k = 1 + s.r(-s.vary, s.vary); h = s.r(-.5, .5) * s.vary; tint = (k * (1 + h), k, k * (1 - h))
        elif not hasattr(tint, '__len__'): tint = (tint,) * 3
        rn = s.r(); s.P.append(q); n0 = s.nv; s.nv += len(q)
        for i, f in enumerate(F):
            s.F.append([j + n0 for j in f]); s.uv.append([(u[0], u[1], u[2], (isl[i] if isl else 0) + s.parts * 64) for u in UV[i]])
            s.mat.append(mat if isinstance(mat, str) else mat[i]); s.rnd.append(rn); s.tint.append(tint); s.grp.append(s.group)
        s.parts += 1
    def shift(s, i, dz):
        """move everything added since part i along the ship"""
        for q in s.P[i:]: q[:, 1] -= dz
    def bh(s, mat): return s.bands.get(mat if isinstance(mat, str) else mat[0], .28)
    def _folds(s, tot, m, bh):
        f = max(2, 2 * round(tot / (2 * bh * .8)))
        while m % f and f > 2: f -= 2
        q = m / f; out = []
        for j in range(m):
            k = int(j // q); a, b = (j - k * q) / q, min(1, (j + 1 - k * q) / q); a, b = (a, b) if k % 2 == 0 else (1 - a, 1 - b); out.append((.1 + .8 * a, .1 + .8 * b))
        return out
    # ------------------------------------------------------------ sweeps
    def sweep(s, path, sec, mat, up=(0, 1, 0), end=None, scale=None, closed=False, tint=None, roll=None, cap=True, wrapv=False):
        pts, tags = sec; path = np.asarray(path, float); n = len(path); m = len(pts)
        T = np.roll(path, -1, 0) - np.roll(path, 1, 0) if closed else np.gradient(path, axis=0)
        T = T / (np.linalg.norm(T, axis=1)[:, None] + 1e-12)
        U = np.broadcast_to(np.asarray(up, float), (n, 3)); S = np.cross(U, T); S = S / (np.linalg.norm(S, axis=1)[:, None] + 1e-9); Nn = np.cross(T, S)
        if roll is not None: r = np.asarray(roll)[:, None]; S, Nn = S * np.cos(r) + Nn * np.sin(r), Nn * np.cos(r) - S * np.sin(r)
        sc = np.ones((n, 2)) if scale is None else np.asarray(scale, float)
        if sc.ndim == 1: sc = np.stack([sc, sc], 1)
        P = (path[:, None] + S[:, None] * (pts[None, :, 0] * sc[:, None, 0])[..., None] + Nn[:, None] * (pts[None, :, 1] * sc[:, None, 1])[..., None]).reshape(-1, 3)
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.concatenate([path, path[:1]]) if closed else path, axis=0), axis=1))])
        per = [np.linalg.norm(pts[(j+1) % m] - pts[j]) for j in range(m)]; cv = np.concatenate([[0], np.cumsum(per)]); tot = cv[-1]
        if tags[0] == 'r': fr = [(j / m, (j + 1) / m) for j in range(m)] if wrapv else s._folds(tot * np.mean(sc), m, s.bh(mat))
        else:
            fr = []; e = 0
            for j, t in enumerate(tags):
                if t == 'b': fr.append((.0, .07) if e % 2 else (1., .93))
                else:
                    e += 1; w = per[j] / s.bh(mat)
                    if w > .5: fr.append((.07, .93))
                    else: a = s.r(.1, .9 - w); fr.append((a, a + w))
        F = []; UV = []; isl = []; off = s.r(0, 3); rows = n if closed else n - 1; ck = 0; start = 0.; mid = tot / 2; w = lambda v, k: mid + (v - mid) * k
        for i in range(rows):
            if s.cut and L[i+1] - start > s.cut and L[i] > start: ck += 1; start = L[i]
            for j in range(m):
                i2 = (i + 1) % n; F.append((i*m + j, i*m + (j+1) % m, i2*m + (j+1) % m, i2*m + j)); k0, k1 = sc[i, 0], sc[i2, 0]
                UV.append([(off + L[i], w(cv[j], k0), fr[j][0]), (off + L[i], w(cv[j+1], k0), fr[j][1]), (off + L[i+1], w(cv[j+1], k1), fr[j][1]), (off + L[i+1], w(cv[j], k1), fr[j][0])]); isl.append(ck)
        mats = [mat] * len(F)
        if cap and not closed:
            lo = pts.min(0); h = max(np.ptp(pts[:, 1]), 1e-3)
            for e, i in ((0, 0), (1, n - 1)):
                if sc[i].max() < 1e-4: continue
                js = list(range(m)); js = js[::-1] if e == 0 else js; k = sc[i]; o2 = s.r(0, 2); fs = min(.86, h * k[1] / s.bh(mat)) / h
                F.append(tuple(i*m + j for j in js)); UV.append([(o2 + pts[j, 0] * k[0], pts[j, 1] * k[1], .07 + (pts[j, 1] - lo[1]) * fs) for j in js]); mats.append(end or mat); isl.append(40 + e)
        s.add(P, F, UV, mats, tint, isl)
    def plank(s, a, b, w, t, mat, up=(0, 1, 0), seg=3, bev=.016, bs=1, warp=.006, end='end', tint=None, taper=.03, sag=0., lift=0.):
        """a bent, slightly uneven board from a to b"""
        a, b = np.asarray(a, float), np.asarray(b, float); n = max(2, seg + 1); x = np.linspace(0, 1, n); p = a + (b - a) * x[:, None]
        side = unit(np.cross(up, b - a)); up = unit(up); ph = s.r(0, 6); w1, w2 = s.r(-1, 1) * warp, s.r(-1, 1) * warp
        p = p + side * (np.sin(x * math.pi * s.r(.8, 1.6) + ph) * w1)[:, None] + up * (np.sin(x * math.pi * s.r(.8, 1.6) + ph * 2) * w2 * .6 - np.sin(x * math.pi) * sag + (abs(2 * x - 1) ** 6) * lift)[:, None]
        sc = np.stack([1 + np.array([s.r(-taper, taper) for _ in x]), np.ones(n)], 1)
        s.sweep(p, rect(w, t, bev, bs), mat, up, end, sc, tint=tint, roll=np.linspace(s.r(-1, 1), s.r(-1, 1), n) * warp * 1.5)
    def box(s, c, size, mat, bev=.016, bs=1, rot=0., end='end', tint=None, axis=None, warp=.004, seg=1):
        """box with grain along its longest side; rot turns it about y"""
        size = np.asarray(size, float); ax = int(np.argmax(size)) if axis is None else axis; c = np.asarray(c, float)
        ca, sa = math.cos(rot), math.sin(rot); R = np.array([[ca, 0, sa], [0, 1, 0], [-sa, 0, ca]]); d = np.zeros(3); d[ax] = size[ax] / 2; d = R @ d
        up = V(0, 1, 0) if ax != 1 else R @ V(0, 0, 1.); w, t = (size[2], size[1]) if ax == 0 else (size[0], size[1]) if ax == 2 else (size[0], size[2])
        s.plank(c - d, c + d, w, t, mat, up, seg, bev, bs, warp, end, tint, .01)
    def lathe(s, prof, base, mat, axis=(0, 1, 0), n=16, squash=1., end=None, tint=None, wrapv=False, up=None, bend=None):
        """prof: list of (radius, height) from bottom to top"""
        pr = np.array(prof, float); axis = unit(axis); base = np.asarray(base, float); h = pr[:, 1]; path = base + axis * h[:, None]
        if bend is not None: path = path + np.array([bend(q) for q in h])
        up = up if up is not None else ((0, 0, 1) if abs(axis[1]) > .7 else (0, 1, 0)); m = n
        S = unit(np.cross(up, axis)); N = np.cross(axis, S); a = np.arange(n) / n * TAU
        P = (path[:, None] + pr[:, None, 0, None] * (np.cos(a)[None, :, None] * S + np.sin(a)[None, :, None] * N * squash)).reshape(-1, 3)
        L = np.concatenate([[0], np.cumsum(np.hypot(np.diff(pr[:, 0]), np.diff(h)))]); R = pr[:, 0].max()
        fr = [(j / n, (j + 1) / n) for j in range(n)] if wrapv else s._folds(TAU * R, n, s.bh(mat)); F = []; UV = []; off = s.r(0, 3); isl = []; v = lambda jj, r: (jj / n - .5) * TAU * max(r, R * .25)
        for i in range(len(pr) - 1):
            if pr[i, 0] < 1e-5 and pr[i+1, 0] < 1e-5: continue
            for j in range(n):
                x, y = fr[j]; F.append((i*n + j, i*n + (j+1) % n, (i+1)*n + (j+1) % n, (i+1)*n + j)); isl.append(0)
                UV.append([(off + L[i], v(j, pr[i, 0]), x), (off + L[i], v(j+1, pr[i, 0]), y), (off + L[i+1], v(j+1, pr[i+1, 0]), y), (off + L[i+1], v(j, pr[i+1, 0]), x)])
        mats = [mat] * len(F)
        for e, i in ((1, 0), (2, len(pr) - 1)):
            r = pr[i, 0]
            if r < 1e-4: continue
            js = list(range(n)); js = js[::-1] if e == 1 else js; F.append(tuple(i*n + j for j in js)); mats.append(end or mat); isl.append(e)
            UV.append([(math.cos(a[j]) * r, math.sin(a[j]) * r, .5 + .42 * math.sin(a[j]) * min(1, 2 * r / s.bh(mat))) for j in js])
        s.add(P, F, UV, mats, tint, isl)
    def _ropeup(s, p):
        p = np.asarray(p, float); t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9
        u = unit(np.cross(t[0], (0.31, .2, .93) if abs(t[0][2]) < .8 else (1, .1, 0))); out = []
        for q in t: u = unit(u - q * np.dot(u, q)); out.append(u)
        return np.array(out)
    def rope(s, path, r, mat='rope', n=7, closed=False, tint=None, scale=None):
        if s.name.split('_')[0] in ('item', 'loose', 'prop') and 2 < len(path) < 9 and not closed and scale is None: path = curve(path, 3)
        s.sweep(path, ring(r, n), mat, up=s._ropeup(path), end=mat, closed=closed, wrapv=True, tint=tint, scale=scale)
    def hang(s, a, b, sag, n=9): a, b = np.asarray(a, float), np.asarray(b, float); x = np.linspace(0, 1, n)[:, None]; return a + (b - a) * x - V(0, 1, 0) * sag * 4 * x * (1 - x)
    def _circ(s, c, r, axis, n, squash):
        axis = unit(axis); u = unit(np.cross(axis, (0, 0, 1) if abs(axis[2]) < .8 else (1, 0, 0))); v = np.cross(axis, u); a = np.arange(n) / n * TAU
        return np.asarray(c, float) + r * (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v * squash)
    def hoop(s, c, r, w, t, mat='iron', axis=(0, 1, 0), n=24, tint=None, squash=1., bev=.005):
        """flat metal band around an axis; w along the axis"""
        s.sweep(s._circ(c, r, axis, n, squash), rect(t, w, bev), mat, up=unit(axis), closed=True, tint=tint)
    def torus(s, c, r, t, mat, axis=(0, 1, 0), n=16, m=8, wrapv=True, tint=None, squash=1.):
        s.sweep(s._circ(c, r, axis, n, squash), ring(t, m), mat, up=unit(axis), closed=True, wrapv=wrapv, tint=tint)
    def ball(s, c, r, mat, n=12, m=8, axis=(0, 1, 0), tint=None, squash=1., flat=1.):
        s.lathe([(max(0, r * math.sin(x)) if 0 < i < m else 0, -r * flat * math.cos(x)) for i, x in enumerate(np.linspace(0, math.pi, m + 1))], c, mat, axis, n, squash, tint=tint)
    def nail(s, p, nrm, r=.014, mat='iron', n=6, h=.4):
        nrm = unit(nrm); u = unit(np.cross(nrm, (0.3, .2, .9) if abs(nrm[2]) < .8 else (1, 0, 0))); v = np.cross(nrm, u); a = np.arange(n) / n * TAU; p = np.asarray(p, float); c = np.cos(a)[:, None] * u + np.sin(a)[:, None] * v
        P = np.concatenate([p + c * r - nrm * .004, p + c * r * .72 + nrm * r * h, [p + nrm * r * h * 1.45]]); F = []; UV = []; k = s.r(.2, .7); z = lambda i, q: (math.cos(a[i % n]) * r * q + k, math.sin(a[i % n]) * r * q, .5 + math.sin(a[i % n]) * r * q / s.bh(mat))
        for i in range(n):
            j = (i + 1) % n; F += [(i, j, n + j, n + i), (n + i, n + j, 2 * n)]; UV += [[z(i, 1), z(j, 1), z(j, .72), z(i, .72)], [z(i, .72), z(j, .72), (k, 0, .5)]]
        s.add(P, F, UV, mat, out=nrm)
    def surf(s, fn, nu, nv, mat, thick=0., closeu=False, tint=None, ulen=1., vlen=1., f=(.05, .95), folds=1):
        """grid surface fn(u,v)->point, u along the grain. thick>0 makes a closed cloth-like slab"""
        U = np.linspace(0, 1, nu + 1); U = U[:-1] if closeu else U; W = np.linspace(0, 1, nv + 1); A = np.array([[fn(u, v) for v in W] for u in U], float); nu_ = len(U); off = s.r(0, 2)
        def uv(i, j, top):
            q = j / nv * folds; k = min(folds - 1, max(0, math.ceil(q - 1e-6) - 1 if top else math.floor(q + 1e-6))); y = q - k; y = 1 - y if k % 2 else y
            return (off + i / nu * ulen, j / nv * vlen, f[0] + (f[1] - f[0]) * y)
        if thick:
            N = np.cross(np.gradient(A, axis=0), np.gradient(A, axis=1)); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9; P = np.concatenate([(A + N * thick / 2).reshape(-1, 3), (A - N * thick / 2).reshape(-1, 3)])
        else: P = A.reshape(-1, 3)
        F = []; UV = []; isl = []; w = nv + 1; I = lambda i, j: (i % nu_) * w + j; h = len(P) // 2
        for i in range(nu):
            for j in range(nv):
                q = [(i, j, 0), (i + 1, j, 0), (i + 1, j + 1, 1), (i, j + 1, 1)]; F.append(tuple(I(x[0], x[1]) for x in q)); UV.append([uv(*x) for x in q]); isl.append(0)
                if thick: F.append(tuple(I(x[0], x[1]) + h for x in q[::-1])); UV.append([uv(*x) for x in q[::-1]]); isl.append(1)
        if thick:
            ed = [((i, 0), (i + 1, 0)) for i in range(nu)] + [((i + 1, nv), (i, nv)) for i in range(nu)]
            if not closeu: ed += [((nu, j), (nu, j + 1)) for j in range(nv)] + [((0, j + 1), (0, j)) for j in range(nv)]
            for a, b in ed: F.append((I(*b), I(*a), I(*a) + h, I(*b) + h)); x, y = uv(*a, 0), uv(*b, 0); UV.append([y, x, (x[0] + thick, x[1] + thick, min(1, x[2] + .02)), (y[0] + thick, y[1] + thick, min(1, y[2] + .02))]); isl.append(2)
        s.add(P, F, UV, mat, tint, isl)
    def poly(s, pts, nrm, thick, mat, end=None, tint=None, grain=(1, 0, 0), bev=0.):
        """extruded flat outline (convex or star shaped), optional chamfer on the front"""
        p = np.asarray(pts, float); nrm = unit(nrm); g = unit(np.asarray(grain, float) - nrm * np.dot(grain, nrm)); hh = np.cross(nrm, g); c = p.mean(0); n = len(p); d = np.linalg.norm(p - c, axis=1)[:, None]
        q = c + (p - c) * (1 - bev / (d + 1e-6)); rows = [p - nrm * thick / 2, p + nrm * (thick / 2 - bev)] + ([q + nrm * thick / 2] if bev else []); P = np.concatenate(rows + [[c - nrm * thick / 2], [c + nrm * thick / 2]]); k = len(rows)
        x, y = (p - c) @ g, (p - c) @ hh; H = max(np.ptp(y), 1e-3); o = s.r(0, 2); fz = min(.9, H / s.bh(mat)) / H; uv = lambda i: (o + x[i % n], y[i % n], .05 + (y[i % n] - y.min()) * fz); uc = (o, 0, .05 - y.min() * fz); F = []; UV = []; isl = []
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.roll(p, -1, 0) - p, axis=1))]); a0 = s.r(.1, .6); f2 = min(.3, thick / s.bh(mat))
        for r in range(k - 1):
            for i in range(n):
                j = (i + 1) % n; F.append((r*n+i, r*n+j, r*n+n+j, r*n+n+i)); t0 = r * thick; t1 = t0 + (thick if r == 0 else bev); UV.append([(o + L[i], t0, a0), (o + L[i+1], t0, a0), (o + L[i+1], t1, a0 + f2), (o + L[i], t1, a0 + f2)]); isl.append(2)
        ns = len(F)
        for i in range(n):
            j = (i + 1) % n; F.append((j, i, k*n)); UV.append([uv(j), uv(i), uc]); isl.append(0); F.append(((k-1)*n + i, (k-1)*n + j, k*n + 1)); UV.append([uv(i), uv(j), uc]); isl.append(1)
        s.add(P, F, UV, [end or mat] * ns + [mat] * (2 * n), tint, isl)
    # ------------------------------------------------------------ carpentry
    def spans(s, a, b, holes, eps=.03):
        out = [(a, b)]
        for h0, h1 in holes:
            nx = []
            for x, y in out:
                if h1 <= x or h0 >= y: nx.append((x, y)); continue
                if h0 - x > eps: nx.append((x, h0))
                if y - h1 > eps: nx.append((h1, y))
            out = nx
        return out
    def cuts(s, p, q, butt):
        c = [p]; z = p + s.r(.35, 1.) * butt
        while z < q - .5: c.append(z); z += butt * s.r(.75, 1.15)
        return c + [q]
    def floor(s, x0, x1, z0, z1, y, mat, w=.28, t=.06, holes=(), clip=None, butt=3.2, gap=.012, nails=True, seg=3, warp=.005, dy=.004, bev=.014, bs=1, lift=.004, nailr=.015):
        """planks along z. y = walking surface. holes: (x0,x1,z0,z1). clip(x)->(z0,z1)"""
        x = x0; ws = []; E = [x0] + sorted(e for h in holes for e in h[:2] if x0 + .08 < e < x1 - .08) + [x1]   # seams run along the edges of every hatch
        for e0, e1 in zip(E[:-1], E[1:]): n = max(1, round((e1 - e0) / w)); q = np.array([s.r(.78, 1.22) for _ in range(n)]); ws += list(q * (e1 - e0) / q.sum())
        for pw in ws:
            a, b = x, x + pw; x = b; c0, c1 = z0, z1
            if clip: q = [clip(a + .02), clip(b - .02)]; c0, c1 = max(z0, max(v[0] for v in q)), min(z1, min(v[1] for v in q))
            if c1 - c0 < .1: continue
            for p, q in s.spans(c0, c1, [(h[2], h[3]) for h in holes if h[0] < b - .02 and h[1] > a + .02]):
                cuts = s.cuts(p, q, butt)
                for i in range(len(cuts) - 1):
                    u, v = cuts[i] + gap * .5, cuts[i+1] - gap * .5; o = s.r(-dy, dy) - dy; c = (a + b) / 2
                    s.plank((c, y - t / 2 + o, u), (c, y - t / 2 + o, v), pw - gap, t, mat, seg=max(1, min(seg, int((v - u) / .5))), warp=warp, lift=lift, taper=.01, bev=bev, bs=bs)
                    if nails:
                        for zz in (u + .07, v - .07):
                            for xx in (a + pw * .24, b - pw * .24): s.nail((xx + s.r(-.01, .01), y + o - .001 + lift * .4, zz + s.r(-.012, .012)), (0, 1, 0), nailr, h=.22)
    def wall(s, org, along, up, length, height, mat, w=.26, t=.05, holes=(), gap=.008, vert=True, seg=2, warp=.006, nails=1, clip=None, jit=.006, bev=.014, butt=None, bs=1):
        """boards over a rectangle org + along*a + up*h. holes (a0,a1,h0,h1). clip(a)->(h0,h1) for vertical boards. nails: 1 both faces, +2 front only, -2 back only"""
        org = np.asarray(org, float); al = unit(along); u = unit(up); nr = np.cross(u, al); A, H = (length, height) if vert else (height, length)
        n = max(1, round(A / w)); ws = np.array([s.r(.75, 1.25) for _ in range(n)]); ws *= A / ws.sum(); x = 0.; d1, d2 = (al, u) if vert else (u, al)
        for pw in ws:
            a, b = x, x + pw; x = b; h0, h1 = 0., H
            if clip: q = [clip(a + .01), clip(b - .01)]; h0, h1 = max(v[0] for v in q), min(v[1] for v in q)
            hs = [(h[2], h[3]) if vert else (h[0], h[1]) for h in holes if (h[0] if vert else h[2]) < b - .02 and (h[1] if vert else h[3]) > a + .02]
            for p, q in s.spans(h0, h1, hs):
                if q - p < .05: continue
                cuts = s.cuts(p, q, butt) if butt else [p, q]
                for i in range(len(cuts) - 1):
                    e, f = cuts[i] + .003, cuts[i+1] - .003; o = nr * s.r(-jit, jit); c = org + d1 * (a + b) / 2 + o
                    s.plank(c + d2 * e, c + d2 * f, pw - gap, t, mat, up=nr, seg=max(1, min(seg, int((f - e) / .4))), warp=warp, bev=bev, taper=.02, bs=bs)
                    if nails and pw > .1 and f - e > .3:
                        for z in (e + .08, f - .08):
                            for sd in {1: (1, -1), 2: (1,), -2: (-1,)}[nails]: s.nail(org + d1 * ((a + b) / 2 + s.r(-.2, .2) * pw) + d2 * z + o + nr * sd * t / 2, nr * sd, .015)
    def window(s, c, w, h, nrm, nx=3, ny=4, frame='trim', glass='glass', fw=.09, d=.12, sill=True, bar=.035):
        c = np.asarray(c, float); nrm = unit(nrm); u = V(0, 1, 0); x = np.cross(u, nrm)
        for i in range(nx if glass else 0): p = c + x * ((i + .5) / nx - .5) * w; s.plank(p - u * h/2, p + u * h/2, w / nx, .02, glass, up=nrm, seg=1, bev=.002, warp=0, end=glass, tint=1, taper=0)
        for i in range(1, nx): p = c + x * (i / nx - .5) * w; s.plank(p - u * h/2, p + u * h/2, bar, .055, frame, up=nrm, seg=1, bev=.01, warp=.003)
        for i in range(1, ny): p = c + u * (i / ny - .5) * h; s.plank(p - x * w/2, p + x * w/2, bar, .06, frame, up=nrm, seg=1, bev=.01, warp=.003)
        for k in (-1, 1): s.plank(c + x * k * (w/2 + fw*.4) - u * (h/2 + fw*.7), c + x * k * (w/2 + fw*.4) + u * (h/2 + fw*.7), fw, d, frame, up=nrm, seg=2, bev=.02, bs=2, warp=.008)
        s.plank(c + u * (h/2 + fw*.45) - x * (w/2 + fw), c + u * (h/2 + fw*.45) + x * (w/2 + fw), fw * 1.15, d * 1.15, frame, up=nrm, seg=2, bev=.022, bs=2, warp=.01)
        s.plank(c - u * (h/2 + fw*.45) - x * (w/2 + fw * 1.3), c - u * (h/2 + fw*.45) + x * (w/2 + fw * 1.3), fw * .95, d * (1.7 if sill else 1), frame, up=nrm, seg=2, bev=.022, bs=2, warp=.008)
    def baluster(s, p, h, mat='trim', r=.055, n=10):
        q = [(.8, 0), (.85, .06), (.45, .10), (.55, .16), (1., .30), (1.05, .38), (.75, .52), (.42, .68), (.4, .78), (.7, .84), (.45, .89), (.75, .94), (.75, 1)]
        s.lathe([(a * r * s.r(.96, 1.04), b * h) for a, b in q], p, mat, (0, 1, 0), n)
    # ------------------------------------------------------------ to Blender
    def mesh(s, sharp=50, name=None):
        import bmesh
        P = np.concatenate(s.P); F = s.F; me = bpy.data.meshes.new(name or s.name); me.from_pydata(P.tolist(), [], F)
        for n_ in ('uvm', 'pack'): me.uv_layers.new(name=n_)
        me.attributes.new('rnd', 'FLOAT', 'FACE'); me.attributes.new('vf', 'FLOAT', 'CORNER'); me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); me.attributes.new('grp', 'INT', 'FACE'); at = me.attributes   # look layers up again: adding one moves the others
        A = np.array([u for f in s.uv for u in f]); me.uv_layers['uvm'].data.foreach_set('uv', A[:, :2].ravel()); at['vf'].data.foreach_set('value', A[:, 2].copy())
        B = A[:, :2].copy(); B[:, 0] += (A[:, 3] % 97) * 7.0; B[:, 1] += np.floor(A[:, 3] / 97) * 7.; me.uv_layers['pack'].data.foreach_set('uv', B.ravel())
        at['rnd'].data.foreach_set('value', np.array(s.rnd)); at['grp'].data.foreach_set('value', np.array(s.grp, np.int32)); C = np.repeat(np.array(s.tint, float), [len(f) for f in F], 0); at['Col'].data.foreach_set('color', np.concatenate([C, np.ones((len(C), 1))], 1).ravel())
        s.names = sorted(set(s.mat)); ix = {m: i for i, m in enumerate(s.names)}; me.update()
        for n_ in s.names: me.materials.append(bpy.data.materials.get("slot_" + n_) or bpy.data.materials.new("slot_" + n_))
        me.polygons.foreach_set('material_index', np.array([ix[m] for m in s.mat], np.int32)); me.update()
        ob = bpy.data.objects.new(name or s.name, me); bpy.context.scene.collection.objects.link(ob)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges); bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='SHORT_EDGE'); bm.to_mesh(me); bm.free()
        me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(sharp)); m = ob.modifiers.new('w', 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 80; m.mode = 'FACE_AREA'
        with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]): bpy.ops.object.modifier_apply(modifier='w')
        return ob
