"""The shore crab: model, paint, bones and movement. python crab.py [--geo]   ->  Models/Characters/isle_crab
Game space throughout (x right, y up, z forward). It walks towards its own +x. A crab is all hard parts, so every part follows one bone."""
import sys, math, os; import bpy, numpy as np, models, make
from models import *
from mathutils import Matrix as Mx, Vector
NAME = 'isle_crab'; OUTN = 'Characters/' + NAME; FPS = 30; FLIP = Mx.Rotation(math.radians(90), 4, 'X'); A = lambda *a: np.array(a, float)
def shellp(top, low, spot, cool=None):
    top, low, spot = lin(top), lin(low), lin(spot)
    def f(n, e):
        p, z, nz = world(n); a = n.noise(p, (6,) * 3, 3); b = n.noise(p, (13, 13, 5), 1, off=(2, 7, 1)); c = n.ramp(n.add(n.add(n.mul(z, 2.2), n.mul(n.m('SUBTRACT', a, .5), .5)), -.1), [(.12, low), (.42, top), (.8, mul(top, 1.25, .02))], True)
        if cool: c = n.mix(n.mul(n.step(n.noise(p, (4.2,) * 3, 2, off=(5, 3, 8)), .40, .58), .75), c, lin(cool))   # a cast that comes and goes over the shell
        c = n.mix(n.mul(n.mul(n.step(b, .60, .64), n.step(nz, .1, .5)), .85), c, spot); return dict(col=n.mix(n.mul(e.cav, .3), c, mul(low, .4)), rough=n.add(.34, n.mul(a, .18)), h=n.mul(a, .6), dist=.006)
    return f
def along(stops, rough=.36, cav='#4a1812'):
    st = [(p, lin(c)) for p, c in stops]
    def f(n, e): p, z, nz = world(n); a = n.noise(p, (11,) * 3, 3); return dict(col=n.mix(n.mul(e.cav, .25), n.ramp(n.add(e.f, n.mul(n.m('SUBTRACT', a, .5), .16)), st, True), lin(cav)), rough=n.add(rough, n.mul(a, .16)), h=n.mul(a, .5), dist=.004)
    return f
RAW = '#33241a'
paint.MATS.update({'crab_shell': [shellp('#80603c', '#46352a', '#c4a066', '#586b52')], 'crab_belly': [paint.plain('#ead9b4', .5, .12, .3, 6)], 'crab_leg': [along([(0, '#5c4a35'), (.45, '#82603a'), (.70, '#b98d58'), (.86, '#4f3b2c'), (1, '#33261f')], cav=RAW)], 'crab_claw': [along([(0, '#7b5535'), (.40, '#ad7d4c'), (1, '#d2a56c')], cav=RAW)], 'crab_tip': [along([(0, '#c4935c'), (.35, '#dcb47e'), (.62, '#f3e2bd'), (1, '#fff4da')], .28, RAW)], 'crab_eye': [paint.plain('#f6e7b4', .16, .05, .1, 4)], 'crab_pupil': [paint.plain('#1d1416', .08, .05, .1, 4)]})
SIDES = (('L', -1), ('R', 1)); B = []; P0 = {}   # bones: name, parent, head, tail
def bone(n, p, h, t): B.append((n, p, A(*h), A(*t)))
SH = {s: A(.225 * q, .205, .120) for s, q in SIDES}; EL = {s: A(.365 * q, .20, .215) for s, q in SIDES}; WR = {s: A(.315 * q, .215, .335) for s, q in SIDES}; CD = {s: unit(A(-.62 * q, .12, .78)) for s, q in SIDES}; CS = {'L': .84, 'R': 1.10}   # one claw is the heavy one
ST = {s: A(.085 * q, .315, .150) for s, q in SIDES}; EY = {s: A(.100 * q, .425, .172) for s, q in SIDES}
LZ = (.060, -.015, -.090, -.150); FZ = (.165, .045, -.095, -.225); FX = (.435, .475, .470, .400)
HP = {(s, i): A(.235 * q - (.03 * q if i == 3 else 0), .185, LZ[i]) for s, q in SIDES for i in range(4)}; FT = {(s, i): A(FX[i] * q, 0, FZ[i]) for s, q in SIDES for i in range(4)}; L1, L2 = .195, .305
def knee(h, f):
    d = f - h; r = min(np.linalg.norm(d), (L1 + L2) * .999); u = d / np.linalg.norm(d); a = (r * r + L1 * L1 - L2 * L2) / (2 * r); up = unit(Y - u * u[1] + A(0, 0, 0)); return h + u * a + up * math.sqrt(max(L1 * L1 - a * a, 1e-8)), h + u * r
KN = {q: knee(HP[q], FT[q])[0] for q in HP}
bone('hips', None, (0, .19, 0), (0, .19, .1)); bone('carry', 'hips', (0, .72, .05), (0, .72, .15))
for s, q in SIDES:
    bone('eye_' + s, 'hips', ST[s], EY[s]); bone('arm_' + s, 'hips', SH[s], EL[s]); bone('fore_' + s, 'arm_' + s, EL[s], WR[s]); bone('claw_' + s, 'fore_' + s, WR[s], WR[s] + CD[s] * .15); PV = WR[s] + CD[s] * .115 * CS[s] + Y * .045 * CS[s]; P0[s] = PV; bone('pinch_' + s, 'claw_' + s, PV, PV + CD[s] * .1)
    for i in range(4): bone(f'leg{i + 1}_{s}', 'hips', HP[s, i], KN[s, i]); bone(f'shin{i + 1}_{s}', f'leg{i + 1}_{s}', KN[s, i], FT[s, i])
IDX = {b[0]: i for i, b in enumerate(B)}; HEAD = {b[0]: b[2] for b in B}; PAR = {b[0]: b[1] for b in B}
def horn(k, path, rad, n, mat, up=Y, flat=1., f0=0., f1=1.):
    """tapering limb closed to a point at both ends; f runs along it"""
    path = np.asarray(path, float); t = np.gradient(path, axis=0); t = np.array([unit(x) for x in t]); m = len(path); P = [path[0] - t[0] * rad[0] * .4]; U = [(0, 0, f0)]; L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
    for i in range(m):
        s = unit(np.cross(up, t[i])); u = np.cross(t[i], s)
        for j in range(n + 1): a = j / n * TAU; (P.append(path[i] + rad[i] * (math.cos(a) * s * flat + math.sin(a) * u)) if j < n else None); U.append((L[i], (j / n) * TAU * max(rad), f0 + (f1 - f0) * L[i] / L[-1]))
    P.append(path[-1] + t[-1] * rad[-1] * .8); U.append((L[-1], 0, f1)); F = []; UV = []; pi = lambda i, j: 1 + i * n + j % n; ui = lambda i, j: U[1 + i * (n + 1) + j]
    for i in range(m - 1):
        for j in range(n): F.append((pi(i, j), pi(i, j+1), pi(i+1, j+1), pi(i+1, j))); UV.append([ui(i, j), ui(i, j+1), ui(i+1, j+1), ui(i+1, j)])
    for j in range(n): F += [(0, pi(0, j+1), pi(0, j)), (len(P) - 1, pi(m-1, j), pi(m-1, j+1))]; a, b = ui(0, j+1), ui(0, j); c, d = ui(m-1, j), ui(m-1, j+1); UV += [[(-rad[0], (a[1] + b[1]) / 2, f0), a, b], [(L[-1] + rad[-1], (c[1] + d[1]) / 2, f1), c, d]]
    k.add(P, F, UV, mat, tint=1.)
def egg(k, c, X_, Y_, Z_, mat, n=10, m=7, cut=None):
    """ellipsoid on three half axes; cut keeps the part above that height (-1..1 along Y_)"""
    c = A(*c); th = np.linspace(0, math.pi if cut is None else math.acos(cut), m); P = [c + Y_]; U = []
    for i in range(1, m): P += [c + Y_ * math.cos(th[i]) + (X_ * math.sin(a) + Z_ * math.cos(a)) * math.sin(th[i]) for a in np.arange(n) / n * TAU] if (i < m - 1 or cut is not None) else [c - Y_]
    R = np.linalg.norm(X_); pi = lambda i, j: 1 + (i - 1) * n + j % n; uv = lambda i, j: (j / n * TAU * R, th[i] * R, th[i] / math.pi); F = []; UV = []; last = m - 1 if cut is None else m
    for j in range(n):
        F.append((0, pi(1, j), pi(1, j+1))); UV.append([((j + .5) / n * TAU * R, 0, 0), uv(1, j), uv(1, j+1)])
        for i in range(1, last - 1): F.append((pi(i, j), pi(i+1, j), pi(i+1, j+1), pi(i, j+1))); UV.append([uv(i, j), uv(i+1, j), uv(i+1, j+1), uv(i, j+1)])
        if cut is None: F.append((len(P) - 1, pi(m-2, j+1), pi(m-2, j))); UV.append([((j + .5) / n * TAU * R, math.pi * R, 1), uv(m-2, j+1), uv(m-2, j)])
    if cut is not None: F.append(tuple(pi(m-1, j) for j in range(n))[::-1]); UV.append([(R * .2 * math.sin(j), R * .2 * math.cos(j), 1) for j in range(n)][::-1])
    k.add(P, F, UV, mat, tint=1.)
def crab(k):
    k.group = IDX['hips']; n = 28; lv = ((.120, .50, 0), (.150, .80, 0), (.192, .95, 0), (.212, 1.0, 1), (.232, .985, 1), (.272, .88, .5), (.312, .66, .2), (.340, .36, 0)); ang = np.arange(n) / n * TAU
    def rim(i, s, tooth):
        a = ang[i]; x, z = math.sin(a), math.cos(a); r = 1 + (.055 if i % 2 else -.02) * tooth * (abs(x) > .5 and z > -.35); w = .300 * (1 + .10 * z); return x * w * r * s * (1 - .10 * max(0, -z)), z * (.185 if z > 0 else .215) * r * s - .005
    P = []; U = []; F = []; mt = []; IS = []; UV = []
    for y, s, t in lv: P += [A(rim(i, s, t)[0], y + (.012 * math.cos(3 * ang[i]) if .25 < y < .33 else 0), rim(i, s, t)[1]) for i in range(n)]
    P += [A(0, .352, -.01), A(0, .112, 0)]; q = lambda i: (P[i][0] * 1.05, P[i][2] * 1.05 + (0 if P[i][1] >= .2 else 0), .5)
    for l in range(len(lv) - 1):
        for i in range(n): j = (i + 1) % n; f = (l*n+i, l*n+j, l*n+n+j, l*n+n+i); F.append(f); mt.append('crab_belly' if l < 2 else 'crab_shell'); IS.append(1 if l < 2 else 0); e = 1.0 + (.35 if l == 2 else 0); UV.append([(q(v)[0] * (1.18 if l == 2 and v < 3 * n else 1), q(v)[1] * (1.18 if l == 2 and v < 3 * n else 1), .5) for v in f])
    o = (len(lv) - 1) * n
    for i in range(n): j = (i + 1) % n; F += [(o + i, o + j, len(P) - 2), (j, i, len(P) - 1)]; mt += ['crab_shell', 'crab_belly']; IS += [0, 1]; UV += [[q(v) for v in f] for f in F[-2:]]
    k.add(P, F, UV, mt, tint=1., isl=IS)
    for x in (-1, 1): k.group = IDX['hips']; egg(k, (x * .030, .178, .168), A(.026, 0, 0), A(x * .004, .046, .006), A(0, -.004, .020), 'crab_belly', 7, 5)   # mouth plates
    for s, x in SIDES:
        k.group = IDX['eye_' + s]; e = EY[s]; horn(k, curve([ST[s] - A(0, .03, .01), (ST[s] + e) / 2 + A(x * .004, 0, .004), e - A(0, .018, 0)], 2), [.026, .024, .022, .023, .026], 7, 'crab_leg', up=Z, f1=.40)
        egg(k, e, A(.046, 0, 0), A(0, .046, 0), A(0, 0, .044), 'crab_eye', 12, 8); d = unit(A(-.10 * x, -.02, 1)); r = unit(np.cross(Y, d)); u = np.cross(d, r); egg(k, e + d * .034, r * .021, u * .026, d * .014, 'crab_pupil', 9, 6)
        ld = unit(A(-.42 * x, 1, -.28 if s == 'L' else -.16)); r = unit(np.cross(ld, Z)); f = np.cross(r, ld); egg(k, e, r * .052, ld * .052, f * .051, 'crab_shell', 12, 5, cut=.10)   # a heavy lid, lower towards the middle
        k.group = IDX['arm_' + s]; horn(k, curve([SH[s], SH[s] * .5 + EL[s] * .5 + Y * .012, EL[s]], 2), [.036, .044, .048, .046, .038], 8, 'crab_claw', f1=.5); k.group = IDX['fore_' + s]; horn(k, curve([EL[s], EL[s] * .45 + WR[s] * .55 + Y * .012, WR[s]], 2), [.040, .050, .052, .046, .036], 8, 'crab_claw', f0=.2, f1=.7)
        c = CS[s]; d = CD[s]; r = unit(np.cross(Y, d)); u = np.cross(d, r); w = WR[s]; k.group = IDX['claw_' + s]; egg(k, w + d * .078 * c, r * .058 * c, u * .084 * c, d * .098 * c, 'crab_claw', 12, 8)
        horn(k, [w + d * a * c + u * b * c + r * g * c * -x for a, b, g in ((.100, -.030, 0), (.150, -.046, .002), (.200, -.036, .010), (.236, -.004, .020))], [.050 * c, .043 * c, .028 * c, .009 * c], 8, 'crab_tip', up=u, flat=.72)
        for a, b in ((.176, -.006), (.206, .004)): egg(k, w + d * a * c + u * b * c, r * .011 * c, u * .013 * c, d * .013 * c, 'crab_eye', 6, 4)
        k.group = IDX['pinch_' + s]; horn(k, [w + d * a * c + u * b * c + r * g * c * -x for a, b, g in ((.092, .046, 0), (.150, .078, .002), (.205, .068, .010), (.246, .026, .020))], [.036 * c, .039 * c, .026 * c, .009 * c], 8, 'crab_tip', up=u, flat=.72)
        for i in range(4):
            h, kn, ft = HP[s, i], KN[s, i], FT[s, i]; z = (1.06, 1.08, 1.0, .86)[i]; side = unit(np.cross(kn - h, Y)); k.group = IDX[f'leg{i + 1}_{s}']; horn(k, [h, h * .6 + kn * .4 + Y * .006, h * .2 + kn * .8, kn], [.026 * z, .034 * z, .031 * z, .024 * z], 7, 'crab_leg', up=side, flat=.80, f1=.5)
            k.group = IDX[f'shin{i + 1}_{s}']; l = ft - kn; o = unit(A(ft[0], 0, ft[2])); horn(k, [kn, kn + l * .28 + o * .012, kn + l * .62 + o * .012, kn + l * .90 + o * .003, ft - l * .02], [.024 * z, .027 * z, .019 * z, .009 * z, .004], 7, 'crab_leg', up=side, flat=.80, f0=.45)
# ------------------------------------------------------------------ movement
def R(axis, d): a = math.radians(d); x, y, z = unit(np.asarray(axis, float)); c, s = math.cos(a), math.sin(a); K = A(0, -z, y, z, 0, -x, -y, x, 0).reshape(3, 3); return np.eye(3) * c + s * K + (1 - c) * np.outer((x, y, z), (x, y, z))
def fr(d, up): d = unit(d); r = unit(np.cross(up, d)); return np.stack([r, np.cross(d, r), d], 1)
def pch(keys, N, loop=False):
    """smooth keys that never overshoot, sampled at every frame"""
    f = sorted(keys); v = np.array([np.atleast_1d(np.asarray(keys[q], float)) for q in f]); f = np.array(f, float)
    if loop: f = np.concatenate([f - N, f, f + N]); v = np.concatenate([v] * 3)
    h = np.diff(f)[:, None]; g = np.diff(v, axis=0) / h; m = np.zeros_like(v); w1 = 2 * h[1:] + h[:-1]; w2 = h[1:] + 2 * h[:-1]
    with np.errstate(divide='ignore', invalid='ignore'): m[1:-1] = np.where(g[:-1] * g[1:] > 0, (w1 + w2) / (w1 / g[:-1] + w2 / g[1:]), 0)
    t = np.arange(N + 1.).clip(f[0], f[-1]); i = np.clip(np.searchsorted(f, t, 'right') - 1, 0, len(h) - 1); u = ((t - f[i]) / h[i, 0])[:, None]; H = h[i]; return (2*u**3 - 3*u**2 + 1) * v[i] + (u**3 - 2*u**2 + u) * H * m[i] + (-2*u**3 + 3*u**2) * v[i+1] + (u**3 - u**2) * H * m[i+1]
REST = {s: (unit(EL[s] - SH[s]), unit(WR[s] - EL[s]), CD[s], Y) for s, _ in SIDES}
UP = {s: (unit(A(.72 * q, .66, .20)), unit(A(-.12 * q, 1, .05)), unit(A(-.42 * q, .90, .12)), unit(A(-.80 * q, -.40, .1))) for s, q in SIDES}
def solve(c, i):
    """control values -> {bone: (rotation from rest, where its head is)}"""
    g = lambda n, d=0.: (c[n][i] if n in c else np.atleast_1d(np.asarray(d, float))); yaw, roll, pit = g('rot', (0, 0, 0)); D = R(Y, yaw) @ R(Z, roll) @ R(X, pit); o = HEAD['hips'] + g('pos', (0, 0, 0)); O = {'hips': (D, o)}; at = lambda p: o + D @ (p - HEAD['hips'])
    O['carry'] = (D @ R(Z, g('cargo')[0]), at(HEAD['carry']) + g('lift')[0] * Y)
    for s, q in SIDES:
        e = g('eye_' + s, (0, 0)); O['eye_' + s] = (D @ R(Z, -e[0]) @ R(X, e[1]), at(ST[s])); w = float(g('up_' + s, g('up')[0])[0]); j = g('arm_' + s, (0, 0, 0)); v = []
        for a, b in zip(REST[s], UP[s]): v.append(unit(a * (1 - w) + b * w))
        J = R(Y, -j[0] * q) @ R(X, -j[1]); d1, d2, d3, u3 = (J @ v[0], J @ v[1], J @ R(X, -j[2]) @ v[2], J @ R(X, -j[2]) @ v[3]); p = at(SH[s])
        for b, r0, d, u, u0 in (('arm_', REST[s][0], d1, Y, Y), ('fore_', REST[s][1], d2, Y + A(0, 0, -.3) * w, Y), ('claw_', CD[s], d3, u3, Y)):
            Q = D @ fr(d, u) @ fr(r0, u0).T; O[b + s] = (Q, p); nx = {'arm_': EL[s] - SH[s], 'fore_': WR[s] - EL[s], 'claw_': P0[s] - WR[s]}[b]; p = p + Q @ nx
        O['pinch_' + s] = (O['claw_' + s][0] @ R(np.cross(Y, CD[s]), -float(g('open_' + s, 6.)[0])), p)
        for l in range(4):
            f = FT[s, l] + g(f'foot{l + 1}_{s}', (0, 0, 0)); h = at(HP[s, l]); kn, ft = knee(h, f); O[f'leg{l + 1}_{s}'] = (fr(kn - h, Y) @ fr(KN[s, l] - HP[s, l], Y).T, h); O[f'shin{l + 1}_{s}'] = (fr(ft - kn, Y) @ fr(FT[s, l] - KN[s, l], Y).T, kn); MISS.append(np.linalg.norm(ft - f))
    return O
MISS = []; PHASE = {('L', 0): 0, ('R', 1): 0, ('L', 2): 0, ('R', 3): 0, ('R', 0): 1, ('L', 1): 1, ('R', 2): 1, ('L', 3): 1}
def walk(N, T, v, lift, up):
    """sideways, towards +x. A foot on the ground goes back at exactly v; the other half of the time it is carried forward over it"""
    t = np.arange(N + 1.); c = {}; st = T / 2; sp = v / FPS
    for (s, l), ph in PHASE.items():
        k = (t + ph * T / 2) % T; w = (k - st) / (T - st); on = k <= st; x = np.where(on, sp * (st / 2 - k), sp * st * (-.5 + (w * w * (3 - 2 * w)))); y = np.where(on, 0, lift * np.sin(np.pi * np.clip(w, 0, 1)) ** .8); c[f'foot{l + 1}_{s}'] = np.stack([x, y, y * .25 * (1 if l < 2 else -1)], 1)
    a = TAU * t / T; b = TAU * t / N; bob = .011 * (1 - up * .3); c['pos'] = np.stack([.010 * np.sin(b), -.012 + bob * np.cos(2 * a + .6), .006 * np.sin(b + 1)], 1); c['rot'] = np.stack([3 * np.sin(b), 3.5 * np.sin(a) - 3., 2 * np.sin(2 * a)], 1)
    for s, q in SIDES:
        e = .8 * q; c['eye_' + s] = np.stack([13 + 5 * np.sin(2 * a - 1.1 + e), 5 * np.sin(a + e)], 1); c['up_' + s] = np.full((N + 1, 1), float(up)) + (.10 * (1 - up) * (1 + np.sin(b + q)))[:, None]
        c['arm_' + s] = np.stack([5 * np.sin(a - .8 + q), (5 if up else 10) * np.sin(2 * a - 1.4 + e), 7 * np.sin(2 * a - 2.0 + e)], 1); c['open_' + s] = (11 + 8 * np.sin(b * 2 + 2 * q))[:, None] if not up else np.full((N + 1, 1), 24.)
    c['cargo'] = (2.5 * np.sin(a - .7))[:, None]; c['lift'] = (.008 * np.cos(2 * a - .4))[:, None]; return c
def standing(N, up):
    t = np.arange(N + 1.); a = TAU * t / N; c = dict(pos=np.stack([0 * a, .005 * np.sin(2 * a) - .004 * up, 0 * a], 1), rot=np.stack([0 * a, 1.0 * np.sin(a), 1.2 * np.sin(2 * a + .5)], 1), up=np.full((N + 1, 1), float(up)))
    c['eye_L'] = pch({0: (0, 0), 14: (0, 0), 18: (-22, 4), 38: (-20, 6), 42: (2, 0), 66: (3, -2), 69: (14, 4), N - 6: (0, 0)}, N, True); c['eye_R'] = pch({0: (0, 0), 22: (0, 0), 25: (17, 5), 47: (15, 3), 52: (0, 0), 72: (0, 0), 75: (9, -6), N - 4: (0, 0)}, N, True)
    k = 0 if up else 1; c['arm_L'] = pch({0: (0, 0, 0), 30: (3, 4, 2 + 3 * k), 60: (-3, -1, -2), N - 5: (0, 0, 0)}, N, True); c['arm_R'] = pch({0: (0, 0, 0), 44: (0, 2, 0), 52: (3 + 3 * k, 5 + 6 * k, 6 * k), 64: (2, 4, 2), N - 6: (0, 0, 0)}, N, True)
    c['open_L'] = pch({0: 6, 26: 6, 30: 20, 33: 4, 40: 6}, N, True) if k else np.full((N + 1, 1), 24.); c['open_R'] = pch({0: 6, 48: 6, 55: 30, 58: 2, 61: 26, 64: 2, 74: 6}, N, True) if k else np.full((N + 1, 1), 24.); c['cargo'] = (1.2 * np.sin(a - .3))[:, None]; return c
def feet(keys, N, out=1.):
    """the same (outward, up) movement for all legs, each a little later than the last"""
    c = {}
    for s, q in SIDES:
        for l in range(4): v = pch({(f + (l * .6 if 0 < f < N else 0)): p for f, p in keys.items()}, N); c[f'foot{l + 1}_{s}'] = np.stack([q * v[:, 0], v[:, 1], v[:, 0] * (.35, .1, -.1, -.35)[l]], 1)
    return c
def hop():
    N = 24; c = feet({0: (0, 0), 4: (.0, 0), 6: (.02, .06), 10: (.05, .27), 13: (.05, .22), 17: (.05, 0), 20: (.04, 0), 24: (0, 0)}, N); c['pos'] = pch({0: (0, 0, 0), 3: (0, -.065, 0), 6: (0, .10, 0), 10: (0, .30, -.02), 13: (0, .23, -.03), 17: (0, .0, -.03), 19: (0, -.075, -.02), 22: (0, .012, 0), 24: (0, 0, 0)}, N)
    c['rot'] = pch({0: (0, 0, 0), 3: (0, 0, 5), 9: (0, 5, -13), 17: (0, -3, 0), 19: (0, 0, 6), 24: (0, 0, 0)}, N); c['up'] = pch({0: 0, 3: .05, 7: .95, 13: 1, 18: .55, 24: 0}, N)
    for s, q in SIDES: c['eye_' + s] = pch({0: (0, 0), 3: (4 * q, 14), 7: (16 * q, -12), 14: (12 * q, -6), 18: (-6 * q, 12), 21: (3 * q, -4), 24: (0, 0)}, N); c['open_' + s] = pch({0: 6, 4: 4, 7: 44, 15: 38, 19: 8, 24: 6}, N)
    return c
def burrow():
    N = 42; t = np.arange(N + 1.); w = np.clip(t / 6, 0, 1) * np.clip((34 - t) / 8, 0, 1); a = TAU * t / 7; dn = pch({0: 0, 5: .015, 12: -.07, 20: -.20, 27: -.285, 34: -.300, 37: -.302, 42: -.62}, N)[:, 0]; c = {}
    c['pos'] = np.stack([.016 * w * np.sin(a), dn + .010 * w * np.sin(2 * a), 0 * t], 1); c['rot'] = np.stack([11 * w * np.sin(a + .5), 7 * w * np.sin(a), pch({0: 0, 10: -5, 34: -7, 42: 0}, N)[:, 0]], 1); c['up'] = pch({0: 0, 8: .12, 20: .10, 34: 0}, N)
    for s, q in SIDES:
        c['eye_' + s] = pch({0: (0, 0), 6: (5 * q, 0), 26: (0, -6), 30: (-14 if s == 'R' else -16, 0), 35: (15, 0), 38: (0, 0), 42: (0, 70)}, N); c['arm_' + s] = pch({0: (0, 0, 0), 8: (14, 0, -10), 24: (-6, 10, 10), 34: (-8, 5, 0), 42: (-10, 0, 0)}, N) + np.stack([7 * w * np.sin(a + q), 0 * t, 9 * w * np.sin(a + q)], 1); c['open_' + s] = pch({0: 6, 10: 16, 30: 4, 42: 2}, N)
        for l in range(4): k = 2.3 * l + (3.5 if q > 0 else 0); b = TAU * (t + k) / 7; c[f'foot{l + 1}_{s}'] = np.stack([q * (.045 * w * np.sin(b)), np.minimum(dn * .95 + .045 * w * (1 + np.sin(b + 1.4)), .06), 0 * t], 1)
    return c
def emerge():
    N = 36; c = feet({0: (0, -.60), 5: (0, -.29), 16: (0, -.29), 22: (.05, .05), 27: (.03, 0), 36: (0, 0)}, N); c['pos'] = pch({0: (0, -.62, 0), 5: (0, -.300, 0), 16: (0, -.302, 0), 18: (0, -.32, 0), 23: (0, .10, 0), 27: (0, -.05, 0), 31: (0, .010, 0), 36: (0, 0, 0)}, N)
    t = np.arange(N + 1.); w = np.clip((t - 23) / 2, 0, 1) * np.clip((35 - t) / 6, 0, 1); c['rot'] = np.stack([9 * w * np.sin(TAU * t / 5), 5 * w * np.sin(TAU * t / 5 + 1), pch({0: 0, 16: -4, 22: -12, 27: 6, 36: 0}, N)[:, 0]], 1); c['up'] = pch({0: 0, 17: 0, 22: .75, 27: .35, 36: 0}, N)
    for s, q in SIDES: c['eye_' + s] = pch({0: (0, 70), 5: (0, 0), 7: (-18, 0), 10: (-18, 0), 12: (18, 0), 15: (18, 0), 18: (0, 10), 23: (6 * q, -10), 28: (-4 * q, 8), 36: (0, 0)}, N); c['open_' + s] = pch({0: 2, 18: 4, 23: 36, 28: 8, 36: 6}, N)
    return c
CLIPS = (('idle', 90, True, lambda: standing(90, 0)), ('run', 16, True, lambda: walk(16, 8, 1.6, .065, 0)), ('carry_idle', 90, True, lambda: standing(90, 1)), ('carry_run', 20, True, lambda: walk(20, 10, 1.1, .050, 1)), ('hop', 24, False, hop), ('burrow', 42, False, burrow), ('emerge', 36, False, emerge))
def main(geo):
    k = Kit(NAME); crab(k); bpy.ops.wm.read_factory_settings(use_empty=True); paint.REG.clear(); ob = k.mesh(name=NAME); ob.name = NAME; make.pack(ob); mats = [paint.build(paint.MATS[m][0], m, False) for m in k.names]
    q = np.empty(len(ob.data.polygons), np.int32); ob.data.attributes['grp'].data.foreach_get('value', q)
    if not geo:
        for i, m in enumerate(mats): ob.data.materials[i] = m
        os.makedirs(paint.OUT + '/Characters', exist_ok=True); paint.bake(ob, OUTN, 1024, 1024, 16)
    me = ob.data; vb = np.zeros(len(me.vertices), int)
    for p in me.polygons: vb[list(p.vertices)] = q[p.index]
    me.materials.clear(); mt = bpy.data.materials.new(NAME); mt.use_nodes = True; me.materials.append(mt); me.polygons.foreach_set('material_index', np.zeros(len(me.polygons), np.int32)); [me.uv_layers.remove(me.uv_layers[l]) for l in ('uvm', 'pack') if l in me.uv_layers]; [me.attributes.remove(me.attributes[a]) for a in ('vf', 'rnd', 'grp') if a in me.attributes]; me.color_attributes.remove(me.color_attributes['Col'])
    S = bpy.context.scene; S.render.fps = FPS; me.transform(FLIP.inverted()); L = lambda p: Vector((-p[0], p[1], p[2])); ad = bpy.data.armatures.new(NAME + '_rig'); arm = bpy.data.objects.new(NAME + '_rig', ad); S.collection.objects.link(arm); arm.matrix_world = FLIP; bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for n, p, h, t in B: b = ad.edit_bones.new(n); b.head = L(h); b.tail = L(t); b.align_roll(Vector((0, 1, 0)) if abs(unit(t - h)[1]) < .9 else Vector((0, 0, 1))); b.parent = ad.edit_bones[p] if p else None
    bpy.ops.object.mode_set(mode='OBJECT')
    for n, i in IDX.items(): vg = ob.vertex_groups.new(name=n); vg.add([int(x) for x in np.where(vb == i)[0]], 1., 'REPLACE')
    ob.parent = arm; ob.matrix_parent_inverse.identity(); ob.matrix_basis.identity(); md = ob.modifiers.new('rig', 'ARMATURE'); md.object = arm; print('  crab:', len(me.polygons), 'tris', len(B), 'bones', flush=True)
    M = np.diag([-1., 1, 1]); rest = {b[0]: np.array(ad.bones[b[0]].matrix_local)[:3, :3] for b in B}; an = arm.animation_data_create()
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
    for name, N, loop, f in CLIPS:
        c = f(); MISS.clear(); O = [solve(c, i) for i in range(N + 1)]; act = bpy.data.actions.new(name); act.use_fake_user = True; an.action = act
        if an.action_slot is None: an.action_slot = act.slots.new(id_type='OBJECT', name=NAME + '_rig')
        for b, p, h, t in B:
            Q = np.empty((N + 1, 4)); Lc = np.empty((N + 1, 3)); hd = M @ (h - (HEAD[p] if p else 0)); Rr = rest[b]
            for i in range(N + 1): D, o = O[i][b]; Dp, op = O[i][p] if p else (np.eye(3), np.zeros(3)); D, Dp = M @ D @ M, M @ Dp @ M; o, op = M @ o, M @ op; Q[i] = Mx((Rr.T @ Dp.T @ D @ Rr).tolist()).to_quaternion()[:]; Lc[i] = Rr.T @ (Dp.T @ (o - op) - hd); Q[i] *= -1 if i and Q[i] @ Q[i-1] < 0 else 1
            for path, V_ in (('rotation_quaternion', Q), ('location', Lc)):
                if path == 'location' and np.abs(V_).max() < 1e-6: continue
                for j in range(V_.shape[1]): fc = act.fcurves.new(f'pose.bones["{b}"].{path}', index=j, action_group=b); fc.keyframe_points.add(N + 1); fc.keyframe_points.foreach_set('co', np.stack([np.arange(N + 1.), V_[:, j]], 1).ravel()); fc.keyframe_points.foreach_set('interpolation', np.ones(N + 1, int)); fc.update()
        act.use_frame_range = True; act.frame_start = 0; act.frame_end = N; act.use_cyclic = loop; print('  clip', name, N, 'frames, worst foot miss mm', round(max(MISS) * 1000), flush=True)
    an.action = bpy.data.actions['idle']; import io_scene_fbx.export_fbx_bin as fx; old = fx.fbx_animations_do   # takes are called 'run', not 'isle_crab_rig|run'
    def do(*a, **k): r = old(*a, **k); return r if r is None else (r[0], r[1], r[2], r[3].split(b'|')[-1], *r[4:])
    fx.fbx_animations_do = do; bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = arm; path = f'{paint.OUT}/{OUTN}.fbx'
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=.02, mesh_smooth_type='OFF', use_tspace=False, path_mode='RELATIVE', embed_textures=False); fx.fbx_animations_do = old; print('  exported', path, os.path.getsize(path) // 1024, 'kB', flush=True)
if __name__ == '__main__': main('--geo' in sys.argv)
