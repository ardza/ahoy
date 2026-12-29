"""Building blocks shared by the crew: face, hands, boots, trousers, hair. Every block returns Part objects."""
import numpy as np
from sdf import *
from kit import lin

def swap(k): return k.replace('_L', '_R') if '_L' in k else k.replace('_R', '_L')
MX = np.array([-1, 1, 1.])

class Part:
    def __init__(s, name, V, F, kind, col, prop, w, lowmesh=None, flow=None, dens=1., tris=None, cage=.006):
        n = len(V); s.name, s.V, s.F, s.kind, s.w = name, V, F, kind, w; s.col = np.broadcast_to(lin(col) if isinstance(col, str) else col, (n, 3)).copy(); s.prop = np.broadcast_to(prop, (n, 3)).copy()
        s.flow = V if flow is None else flow; s.dens, s.tris, s.low, s.cage = dens, tris, lowmesh, cage
    def flip(s):
        """Mirror to the other side."""
        q = Part.__new__(Part); q.__dict__.update(s.__dict__); q.name = swap(s.name); q.V = s.V * MX; q.F = [tuple(f)[::-1] for f in s.F]; q.low = None if s.low is None else (s.low[0] * MX, [tuple(f)[::-1] for f in s.low[1]])
        q.w = right(s.w); return q

def right(fn): return lambda P: {swap(k): v for k, v in fn(P * MX).items()}
def one(b): return lambda P: {b: np.ones(len(P))}
def line(P, a, b): d = b - a; return (P - a) @ d / (d @ d)
def hinge(P, j, n, w): return sstep(-w, w, (P - j) @ nrm(n))      # 0 before a joint, 1 after it
def blend(a, b, k): return a * (1 - np.asarray(k)[:, None]) + b * np.asarray(k)[:, None]
def paint(shape, V, default):
    """Colour by nearest shape."""
    i, c = shape.near(V); return np.array([lin(x or default) for x in c])[i]
def blush(col, a, C): return blend(col, lin(C['blush']), np.clip(a, 0, 1) * .6)

# ------------------------------------------------------------------ body weights
def spine_w(J, y):
    a = sstep(J['spine'][1] - .045, J['spine'][1] + .05, y); b = sstep(J['chest'][1] - .055, J['chest'][1] + .055, y); c = sstep(J['neck'][1] - .015, J['neck'][1] + .045, y) * .6
    return {'hips': 1 - a, 'spine': a * (1 - b), 'chest': a * b * (1 - c), 'neck': a * b * c}
def arm_w(J, P):
    s, e, w = J['upper_arm_L'], J['forearm_L'], J['hand_L']; f = hinge(P, e, nrm(e - s) + nrm(w - e), .05); tw = sstep(.15, .95, np.clip(line(P, e, w), 0, 1))
    return {'upper_arm_L': 1 - f, 'forearm_L': f * (1 - tw), 'forearm_twist_L': f * tw}
def leg_w(J, P):
    h, k, a = J['thigh_L'], J['shin_L'], J['foot_L']; f = hinge(P, k, nrm(k - h) + nrm(a - k), .045); return {'thigh_L': 1 - f, 'shin_L': f}
def torso_w(J, shape, bl=.045):
    """Torso with sleeves: how much a point belongs to an arm comes from the sculpt itself."""
    def f(P):
        dt = shape.tagd(P, 'torso'); out = {}; L = P[:, 0] >= 0; ml = sstep(-bl, bl, dt - shape.tagd(P, 'arm_L')) * L; mr = sstep(-bl, bl, dt - shape.tagd(P, 'arm_R')) * ~L; rest = 1 - ml - mr
        cl = sstep(.05, .15, np.abs(P[:, 0])) * sstep(J['chest'][1] + .03, J['chest'][1] + .13, P[:, 1]) * .75
        for k, v in spine_w(J, P[:, 1]).items():
            if k == 'chest': out['clavicle_L'] = v * cl * L * rest; out['clavicle_R'] = v * cl * ~L * rest; v = v * (1 - cl)
            out[k] = v * rest
        for k, v in arm_w(J, P).items(): out[k] = v * ml
        for k, v in right(lambda Q: arm_w(J, Q))(P).items(): out[k] = v * mr
        return out
    return f

# ------------------------------------------------------------------ hand
def ellM(c, r, M, **o):
    def f(P): q = (P - c) @ M; k0 = np.sqrt(((q / r) ** 2).sum(1)); k1 = np.sqrt(((q / r ** 2) ** 2).sum(1)); return k0 * (k0 - 1) / np.maximum(k1, 1e-9)
    return Prim(f, c - r.max(), c + r.max(), **o)
def hand(J, C, s=1., tris=1900, stub=-.05):
    w, e = J['hand_L'], J['forearm_L']; d = nrm(w - e); u = nrm(A(0, 0, 1) - d * d[2]); n = np.cross(d, u); M = np.stack([d, u, n], 1); L = lambda a, b, c: w + M @ (A(a, b, c) * s)
    pr = [box(L(.044, 0, 0), A(.040, .046, .021) * s, .019 * s, M, tag='palm', k=.02), ellM(L(.03, .034, .011), A(.036, .021, .021) * s, M, tag='palm', k=.02), ellM(L(.074, 0, -.004), A(.02, .049, .019) * s, M, tag='palm', k=.016), cap(L(stub, 0, 0), L(.03, 0, 0), .031 * s, .034 * s, tag='palm', k=.025)]
    fi = {}
    for nm, o, ln, sp, r in (('index', .0375, .066, .10, .0148), ('middle', .0125, .074, .025, .0152), ('ring', -.0130, .068, -.055, .0147), ('pinky', -.0375, .053, -.15, .0136)):
        dr = lambda a: nrm(d * np.cos(a) + n * np.sin(a) + u * sp); b = L(.078, o, 0.); m = b + dr(.16) * ln * .52 * s; t = m + dr(.42) * ln * .48 * s
        fi[nm] = (b, m, t); pr += [cap(b - dr(.1) * .012 * s, m, r * s, r * .97 * s, tag=nm, k=.0045), cap(m, t, r * .97 * s, r * .86 * s, tag=nm, k=.004)]
    b, m, t = L(.022, .043, .012), L(.056, .074, .024), L(.090, .083, .027); fi['thumb'] = (b, m, t)
    pr += [cap(b, m, .0195 * s, .0168 * s, tag='thumb', k=.014), cap(m, t, .0168 * s, .0145 * s, tag='thumb', k=.006)]
    for q, (b, m, t) in fi.items(): J[q + '_1_L'], J[q + '_2_L'], J[q + '_t_L'] = b, m, t
    J['palm_n'], J['palm_u'], J['palm_d'], J['hand_scale'] = n, u, d, s; S = Shape(pr, .012); V, F = mesh(S, .0024 * s)
    def wt(P):
        dp = S.tagd(P, 'palm'); names = list(fi); D = np.stack([S.tagd(P, q) for q in names], 1); i = D.argmin(1); out = {'hand_L': np.ones(len(P))}
        for j, q in enumerate(names):
            b, m, t = fi[q]; a = (i == j) * sstep(-.010 * s, .012 * s, (P - b) @ nrm(m - b)) * (sstep(-.012, .006, dp - D[:, j]) if q == 'thumb' else 1); f = sstep(-.009 * s, .009 * s, (P - m) @ nrm(nrm(m - b) + nrm(t - m)))
            out[q + '_1_L'] = a * (1 - f); out[q + '_2_L'] = a * f; out['hand_L'] = out['hand_L'] - a
        return out
    g = lambda c, r: np.exp(-(((V - c) ** 2).sum(1)) / (r * s) ** 2); red = sum(g(t, .014) + .6 * g(m - n * .012, .011) + .6 * g(b - n * .012, .013) for b, m, t in fi.values())
    p = Part('hand_L', V, F, 'skin', blush(np.tile(lin(C['skin']), (len(V), 1)), red * .5, C), (.5, 0, 0), wt, tris=tris, dens=1.25, cage=.004); return [p, p.flip()]

# ------------------------------------------------------------------ boots and trousers
def boots(J, C, b=1., tris=1500, top=.305):
    k, a = J['shin_L'], J['foot_L']; toe = J['toe_L']; g0 = A(a[0], 0, a[2]); ax = nrm(A(toe[0] - a[0], 0, toe[2] - a[2])); sd = np.cross(A(0, 1, 0), ax); X = lambda y, z, x=0.: g0 + ax * z * b + A(0, y * b, 0) + sd * x * b
    up = lambda y: a + (k - a) * (y - a[1]) / (k[1] - a[1]); br, dk = C['boots'], C['boots2']; h = top / .305
    pr = [path([up(top - .02), up(.2 * h), up(.13 * h), a + A(0, .005, 0)], [.083 * b, .073 * b, .060 * b, .058 * b], k=.02), ell(X(.055, -.022), A(.056, .055, .058) * b, k=.03),
          path([X(.095, .012), X(.082, .05), X(.066, .085)], [.055 * b, .054 * b, .054 * b], k=.03), ell(X(.056, .118), A(.066, .051, .066) * b, k=.03), ell(X(.045, .05), A(.05, .045, .08) * b, k=.03)]
    def local(P): z = (P - g0) @ ax / b; q = P - up(top - .03); return P[:, 1], z, np.hypot(q[:, 0], q[:, 2]), np.arctan2(q[:, 0], q[:, 2])
    strap = lambda y, z: np.abs(y - .115 - .25 * z * b)
    def post(P, d):
        y, z, q, an = local(P); d = d + .0045 * np.sin((y + .25 * z * b) * 95) * sstep(.20, .15, y) * sstep(.10, .13, y) * sstep(.1, 0, z)      # ankle creases
        d = smax(smax(d, y - top + .015, .006), .014 - y, .005); d = smin(d, smax(np.abs(d - .003) - .004, strap(y, z) - .011, .003), .003)
        sole = smax(smax(d - .009, y - .024, .004), -y, .003); d = np.minimum(d, smax(sole, -np.maximum(np.abs(z - .028) - .026, y - .013), .006))
        r = .102 * b - (top - y) * .10; c = smax(np.abs(q - r + .011) - .011, np.abs(y - top + .036 - .010 * np.cos(an)) - .037, .008); return smin(d, c, .004)
    S = Shape(pr, .03, post); V, F = mesh(S, .0036, clip=(A(-1, -.02, -1), A(1, .5, 1))); y, z, q, an = local(V); r0 = S.raw(V); col = np.tile(lin(br), (len(V), 1)); pro = np.tile(A(.46, 0, 0), (len(V), 1))
    m = (y > top - .073) & (r0 > .004); col[m] = lin(dk); pro[m, 0] = .58; m = (y < .0245) & (r0 > .003); col[m] = lin('#2a1814'); pro[m, 0] = .75; m = (strap(y, z) < .012) & (r0 > .0035) & (y < .2); col[m] = lin(C['boots3'])
    def wt(P):
        y = P[:, 1]; f = sstep(a[1] + .055, a[1] - .02, y); t = sstep(-.022, .022, (P - toe) @ ax) * f; r = leg_w(J, P)['thigh_L'] * .35; return {'thigh_L': r * (1 - f), 'shin_L': (1 - r) * (1 - f), 'foot_L': f - t, 'toe_L': t}
    p = Part('boot_L', V, F, 'leather', col, pro, wt, tris=tris); return [p, p.flip()]

def trousers(J, C, hip, thigh, tris=1500, down=.35):
    h, k, a = J['thigh_L'], J['shin_L'], J['foot_L']; dn = k + (a - k) * down; pr = [ell(A(0, h[1] + .035, h[2] - .003), hip, tag='torso', k=.05), ell(A(0, h[1] - .01, h[2] - .02), hip * A(.9, .8, 1.), tag='torso', k=.05)]
    for s, t in ((A(1, 1, 1), 'leg_L'), (MX, 'leg_R')): pr.append(path([h * s + A(0, .01, 0), (h * .45 + k * .55) * s + A(0, 0, .004), k * s, dn * s], [thigh[0], thigh[1], thigh[2], thigh[2] * .9], tag=t, k=.035))
    def post(P, d):
        t = (h[1] - P[:, 1]) / (h[1] - k[1]); d = d + .0030 * np.sin(P[:, 1] * 150 + 3.0 * np.sin(P[:, 0] * 22) + P[:, 2] * 25) * sstep(.55, .95, t) * sstep(1.35, 1.1, t) - .004 * np.exp(-((t - .85) / .12) ** 2); return smax(d, P[:, 1] - h[1] - .125, .004)
    S = Shape(pr, .04, post); V, F = mesh(S, .0045)
    def wt(P):
        L = P[:, 0] >= 0; dl = np.where(L, S.tagd(P, 'leg_L'), S.tagd(P, 'leg_R')); mm = sstep(.03, -.055, P[:, 1] - h[1] + .02) * sstep(-.03, .035, S.tagd(P, 'torso') - dl + .012) * (.5 + .5 * sstep(0, .03, np.abs(P[:, 0]))); out = {'hips': 1 - mm}
        for kk, v in leg_w(J, P).items(): out[kk] = v * mm * L
        for kk, v in right(lambda X: leg_w(J, X))(P).items(): out[kk] = v * mm * ~L
        return out
    return [Part('trousers', V, F, 'cloth', C['pants'], (.8, 0, 0), wt, tris=tris, cage=.012, dens=.8)]

# ------------------------------------------------------------------ face
def mouth_fn(m):
    u = lambda x: np.minimum(1, np.abs(x - m['x']) / m['w']); mid = lambda x: m['y'] + m['smile'] * u(x) ** 2 + m['skew'] * (x - m['x']); return mid, (lambda x: mid(x) + m['up'] * (1 - u(x) ** 4)), (lambda x: mid(x) - m['open'] * (1 - u(x) ** 2.4)), u

def face(J, C, H, sp):
    """H = (scale, centre). Everything in sp is in head units; the skull is about 0.31 units wide."""
    hs, hc = H; W = lambda p: np.asarray(p, float) * hs + hc; I = lambda P: (P - hc) / hs; m = sp['mouth']; mid, top, bot, u = mouth_fn(m); mx, my, mw = m['x'], m['y'], m['w']; cy = my + m['smile']; nk = I(J['neck'])
    pr = sp['shape'] + [path([A(0, -.09, -.035), A(0, -.15, -.045), nk + A(0, -.03, 0)], [sp['nk'] * .92, sp['nk'] * .9, sp['nk'] * 1.08], tag='neck', k=.045)]
    reg = lambda P: np.maximum(np.maximum(P[:, 1] - top(P[:, 0]), bot(P[:, 0]) - P[:, 1]), np.abs(P[:, 0] - mx) - mw)
    def post(P, d):
        x, y, z = P.T; fr = sstep(.02, .06, z); r = reg(P); d0 = d; d = d - fr * m.get('lip', .0055) * np.exp(-((r - .006) / .009) ** 2) * (1 - .55 * sstep(.55, 1., u(x)))
        for s in (1, -1):   # smile creases beside the mouth
            cx = mx + s * (mw + .012 + .010 * np.cos((y - cy - .01) * 26)); d = d + fr * .0030 * np.exp(-((x - cx) / .007) ** 2) * sstep(cy - .012, cy + .004, y) * sstep(cy + .034, cy + .008, y)
        return smax(d, -np.where(z > .01, np.maximum(r, -(d0 + .052)), .05), .007)
    S = Shape(pr, .05, post); V, F = mesh(S, .0031); x, y, z = V.T; r = reg(V); d0 = S.raw(V); fr = z > .03; col = np.tile(lin(C['skin']), (len(V), 1))
    col = blush(col, sum(q * np.exp(-(((V - A(*c)) / A(*s)) ** 2).sum(1)) for c, s, q in sp['blush']), C)
    lp = np.exp(-np.maximum(np.abs(r - .004) - .006, 0) ** 2 / .003 ** 2) * fr * (d0 > -.012); col = blend(col, lin(C['lip']), lp * m.get('lipc', .6))
    for f in sp.get('freckles', []): col = blend(col, lin(C['freckle']), sstep(f[2], f[2] * .55, np.hypot(x - f[0], y - f[1])) * (z > .06) * .75)
    q = sstep(-.004, -.012, d0) * fr * (r < .01); col = blend(col, lin('#3a0f16'), q); pro = np.tile(A(.48, 0, 0), (len(V), 1)); pro[:, 0] += .22 * q - .10 * lp; ny = J['head'][1]
    def wt(PW):
        P = I(PW); x, y, z = P.T; un = u(x); md = mid(x) - m['open'] * .5 * (1 - un ** 2); jw = sstep(.006, -.012 - .02 * un, y - md) * sstep(-.10, .02, z) * sstep(.16, .11, np.abs(x)) * sstep(-.23, -.17, y) * (1 - .55 * np.exp(-((un - 1.05) / .25) ** 2 - ((y - mid(x)) / .02) ** 2)); o = {}; cm = np.zeros(len(P))
        for s, t in ((1, 'mouth_L'), (-1, 'mouth_R')): q = .85 * np.exp(-(((x - mx - s * mw) / .032) ** 2 + ((y - mid(mx + s * mw)) / .034) ** 2)) * (z > 0); o[t] = q; cm += q
        jw = jw * (1 - cm); nw = sstep(ny + .03, ny - .035, PW[:, 1]) * sstep(.09, 0, z * .8 + .02) * (1 - jw - cm); o.update(jaw=jw, neck=nw, head=1 - jw - cm - nw); return o
    out = [Part('head', W(V), F, 'skin', col, pro, wt, tris=sp.get('tris', 5200), dens=2.1, cage=.005)]
    tcell = lambda x: (x - mx) / sp['tw'] + 100.5 + sp.get('tg', 0)
    def teeth(P, d):
        x, y = P[:, 0], P[:, 1]; g = np.abs(tcell(x) % 1 - .5); d = smax(smax(np.abs(d + .020) - .0085, np.maximum(y - top(x) - .012, top(x) - m['teeth'] * (1 - u(x) ** 4) - y), .005), np.abs(x - mx) - mw * .97, .005) + .0022 * sstep(.42, .5, g)
        return d + .03 * (np.abs(x - mx - m.get('gapx', 0)) < m.get('gap', 0))
    T = Shape([p for p in pr if p.tag != 'neck'], .05, lambda P, d: np.where(P[:, 2] > .03, teeth(P, d), .05)); tv, tf = mesh(T, .0022, clip=(A(-.1, -.2, .02), A(.1, .02, .3)), snap=0); c = np.tile(lin('#f9f1e0'), (len(tv), 1)); tp = np.tile(A(.22, 0, 0), (len(tv), 1))
    if m.get('gold') is not None: q = np.floor(tcell(tv[:, 0])) == 100 + m['gold']; c[q] = lin('#f0b23a'); tp[q] = (.25, 1, 0)
    out.append(Part('teeth', W(tv), tf, 'plain', c, tp, one('head'), tris=420, dens=1.3, cage=.004))
    TG = Shape([ell(A(mx, my - m['open'] * .85, .078), A(mw * .60, min(.016, .42 * m['open']), .050), (.25, 0, 0))], .01); gv, gf = mesh(TG, .004); out.append(Part('tongue', W(gv), gf, 'plain', '#d1535f', (.35, 0, 0), one('jaw'), tris=160))
    J['jaw'] = W(A(0, -.045, .01)); J['jaw_t'] = W(A(0, -.14, .10)); J['mouth_L'], J['mouth_R'] = (W(A(mx + s * mw, mid(mx + s * mw), .115)) for s in (1, -1))
    J['lid_close'] = {t: (np.degrees(sp['eye' + t]['up'] + .16), np.degrees(sp['eye' + t]['lo'] - .20)) for t in 'LR'}
    for s, t in ((1, 'L'), (-1, 'R')): out += eye(J, C, sp, s, t, W)
    return out

def eye(J, C, sp, s, t, W):
    """Ball, lids that turn about the eye's own axis, lash line, highlight and brow."""
    R, E = sp['R'], sp['eye' + t]; c = A(sp['ex'] * s, sp['ey'], sp['ez']); yaw = euler(0, s * sp['ea'], 0); J['eye_' + t] = W(c); J['yaw_' + t] = s * sp['ea']; J['tilt_' + t] = -s * E['tilt']; G = lambda p, M=yaw: W(np.asarray(p) @ M.T + c); out = []
    def ball(nu, nv):
        th = np.linspace(0, 1.9, nv); ph = np.arange(nu) / nu * 2 * np.pi; v = [A(0, 0, R)] + [A(np.sin(a) * np.cos(p), np.sin(a) * np.sin(p), np.cos(a)) * R for a in th[1:] for p in ph]; f = [(0, 1 + j, 1 + (j + 1) % nu) for j in range(nu)]
        return np.array(v), f + [(b + j, b + nu + j, b + nu + (j + 1) % nu, b + (j + 1) % nu) for b in range(1, 1 + (nv - 2) * nu, nu) for j in range(nu)]
    (V, F), low = ball(96, 150), ball(18, 11); th = np.arccos(np.clip(V[:, 2] / R, -1, 1)); up = V[:, 1] / R; an = np.arctan2(V[:, 1], V[:, 0]); ir, pu = sp['ir'], sp['pu']; q = th / ir
    cc = lin(C['white'])[None] * (1 - .10 * sstep(.6, 1.2, th))[:, None]; iris = lin(sp['iris'])[None] * ((.97 + .06 * np.sin(an * 23)) * (1 + 1.0 * sstep(.35, -.45, up) - .30 * sstep(.05, .5, up)))[:, None]
    cc = blend(cc, iris, sstep(ir * 1.02, ir * .97, th)); cc = blend(cc, lin('#15100f'), sstep(ir * .82, ir * .92, th) * sstep(ir * 1.08, ir * 1.02, th)); cc = blend(cc, lin('#070506'), sstep(pu * 1.05, pu * .95, th))
    out.append(Part('eye_' + t, G(V), F, 'plain', cc, (.09, 0, 0), one('eye_' + t), lowmesh=(G(low[0]), low[1]), dens=1.7, cage=.003))
    for i, (hp, hr) in enumerate(((A(.30, .40), .0085), (A(-.24, -.26), .0040))):    # highlight sits still on the head, so the eye always reads
        n_ = A(hp[0], hp[1], np.sqrt(1 - hp @ hp)); a1 = nrm(np.cross(A(0, 1, 0), n_)); a2 = np.cross(n_, a1); v = np.array([n_ * R * 1.02] + [n_ * R * 1.018 + (a1 * np.cos(p) + a2 * np.sin(p) * 1.15) * hr for p in np.arange(8) / 4 * np.pi]); f = [(0, 1 + j, 1 + (j + 1) % 8) for j in range(8)]
        out.append(Part('glint%d_%s' % (i, t), G(v), f, 'plain', '#ffffff', (.1, 0, 0), one('head'), lowmesh=(G(v), f), cage=.002))
    LR = yaw @ euler(0, 0, -s * E['tilt'])
    for nm, e0, e1, rs in (('up', E['up'], 2.9, 1.10), ('lo', -E['lo'], -2.6, 1.045)):
        def lid(nu, nv):
            xs = np.linspace(0, np.pi, nu); rows = [(e0, 1.005), (e0, rs)] + [(e0 + (e1 - e0) * k ** 1.5, rs) for k in np.linspace(.03, 1, nv)]; v = [A(np.cos(p), np.sin(p) * np.sin(a), np.sin(p) * np.cos(a)) * R * r for a, r in rows for p in xs]
            f = [(b, b + 1, b + nu + 1, b + nu) for i in range(len(rows) - 1) for b in range(i * nu, i * nu + nu - 1)]; return np.array(v), (f if nm == 'lo' else [q[::-1] for q in f])
        (V, F), low = lid(64, 60), lid(15, 7); an = np.arctan2(V[:, 1], V[:, 2]); k = sstep(.10, .02, np.abs(an - e0)) * (.9 if nm == 'up' else .35)
        out.append(Part('lid_%s_%s' % (nm, t), G(V, LR), F, 'skin', blend(np.tile(lin(C['lid']), (len(V), 1)), lin(C['lash']), k), (.5, 0, 0), one('lid_%s_%s' % (nm, t)), lowmesh=(G(low[0], LR), low[1]), dens=1.2, cage=.004))
    ph = np.linspace(.10, np.pi - .10, 17); ph = ph if s > 0 else ph[::-1]; e0 = E['up']; pts = np.array([A(np.cos(p), np.sin(p) * np.sin(e0), np.sin(p) * np.cos(e0)) * R * 1.12 for p in ph]); rr = np.interp(np.linspace(0, 1, 17), [0, .3, 1], [.0048, .0046, .0018]) * sp.get('lashw', 1)
    if sp.get('flick'): pts = np.r_[[pts[0] + A(s * .020, .013, -.004), pts[0] + A(s * .008, .003, .001)], pts]; rr = np.r_[.0008, .0035, rr]
    V, F, _ = sweep(pts, rr, seg=10, n=60); v, f, _ = sweep(pts[::2], rr[::2], seg=5); out.append(Part('lash_' + t, G(V, LR), F, 'plain', C['lash'], (.5, 0, 0), one('lid_up_' + t), lowmesh=(G(v, LR), f), cage=.004))
    b = np.array(sp['brow' + t]) * A(s, 1, 1); rb = np.array(sp['bw']); V, F, uv = sweep(b, rb, rb * .62, seg=28, n=80, up=(0, .15, 1)); v, f, _ = sweep(b, rb, rb * .62, seg=7, n=8, up=(0, .15, 1)); fl = np.stack([np.sin(uv[:, 1] * 2 * np.pi) * .03, uv[:, 0] * .1, 0 * uv[:, 0] + s], 1)
    out.append(Part('brow_' + t, W(V), F, 'hair', C.get('brow', C['hair']), (.6, 0, 1), one('brow_' + t), lowmesh=(W(v), f), flow=fl, cage=.005)); J['brow_' + t] = W(b[len(b) // 2]); return out

# ------------------------------------------------------------------ hair
def hair(H, C, sp, wt, tris=3600, name='hair', col=None):
    """Thick smooth clumps. locks: (points, radii[, flat[, blend]])"""
    hs, hc = H; pr = list(sp.get('cap', [])); L = sp['locks']; pr += [path(l[0], l[1], flat=l[2] if len(l) > 2 else None, k=l[3] if len(l) > 3 else .022, tag='lock') for l in L]
    S = Shape(pr, .025, sp.get('post')); V, F = mesh(S, sp.get('cell', .0036)); an = np.arctan2(V[:, 0], V[:, 2]); fl = np.stack([an * .16, V[:, 1], 0 * an], 1); solid = [p for p in pr if p.tag != 'lock' and not p.sub]; best = np.min([p.f(V) for p in solid], 0) if solid else np.full(len(V), 1e9); nxt = np.full(len(V), 1e9)
    for i, l in enumerate(L):   # the broad grooves run along each clump
        p, r = np.asarray(l[0], float), l[1]; q = spline(np.c_[p, np.interp(np.linspace(0, 1, len(p)), np.linspace(0, 1, len(r)), r)], 24); c = q[:, :3]; D = np.linalg.norm(V[:, None] - c[None], axis=2) - q[None, :, 3]; j = D.argmin(1); dm = D.min(1); T = np.gradient(c, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]
        up = np.cross(T, A(.3, .2, 1.)); up /= np.linalg.norm(up, axis=1)[:, None]; sd = np.cross(T, up); rel = V - c[j]; th = np.arctan2((rel * up[j]).sum(1), (rel * sd[j]).sum(1)); b = dm < best; nxt = np.where(b, best, np.minimum(nxt, dm)); best[b] = dm[b]; ln = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; fl[b] = np.stack([np.abs(th) * .045, ln[j], 0 * th + i * 3.7], 1)[b]
    return Part(name, V * hs + hc, F, 'hair', col or C['hair'], np.c_[.56 + 0 * best, 0 * best, sstep(.001, .014, nxt - best)], wt, flow=fl, tris=tris, cage=.007)
