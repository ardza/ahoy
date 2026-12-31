"""Skeleton, pose solver (forward and inverse kinematics) and follow-through physics for coat, hair, feather and scarf.
Poses are worked out here in plain numpy, then written to Blender as keys on every frame."""
import numpy as np
from sdf import A, nrm, euler, sstep
MXM = np.diag([-1., 1, 1]); D2R = np.pi / 180
FING = ('index', 'middle', 'ring', 'pinky', 'thumb')

def skeleton(J, who):
    """[(name, parent, head, tail, direction the bone's Z axis should lean to)], parents first."""
    up = A(0, .06, 0); F = A(0, 0, 1); B = [('hips', None, J['hips'], J['spine'], F), ('spine', 'hips', J['spine'], J['chest'], F), ('chest', 'spine', J['chest'], J['neck'], F), ('neck', 'chest', J['neck'], J['head'], F), ('head', 'neck', J['head'], J['head'] + up * 3, F),
        ('jaw', 'head', J['jaw'], J['jaw_t'], A(0, 1, 0)), ('carry', 'chest', J['carry'], J['carry'] + up * 2, F)]
    if 'scarf' in J: B += [('scarf', 'chest', J['scarf'], J['scarf_t'], F)]
    for s in 'LR':
        m = 1 if s == 'L' else -1; f = A(0, 0, .05); g = lambda k: J[k + '_' + s]
        B += [('mouth_' + s, 'head', g('mouth'), g('mouth') + f * .5, A(0, 1, 0)), ('brow_' + s, 'head', g('brow'), g('brow') + f * .5, A(0, 1, 0)), ('eye_' + s, 'head', g('eye'), g('eye') + f, A(0, 1, 0)), ('lid_up_' + s, 'head', g('eye'), g('eye') + f * .8, A(0, 1, 0)), ('lid_lo_' + s, 'head', g('eye'), g('eye') + f * .7, A(0, 1, 0))]
        w, e = g('hand'), g('forearm'); n = J['palm_n'] * (A(m, 1, 1)); d = nrm(w - e)
        B += [('clavicle_' + s, 'chest', g('clavicle'), g('upper_arm'), F), ('upper_arm_' + s, 'clavicle_' + s, g('upper_arm'), e, F), ('forearm_' + s, 'upper_arm_' + s, e, w, F), ('forearm_twist_' + s, 'forearm_' + s, e + (w - e) * .4, w, F), ('hand_' + s, 'forearm_' + s, w, w + d * .07, n)]
        for q in FING: B += [('%s_1_%s' % (q, s), 'hand_' + s, g(q + '_1'), g(q + '_2'), n), ('%s_2_%s' % (q, s), '%s_1_%s' % (q, s), g(q + '_2'), g(q + '_t'), n)]
        B += [('thigh_' + s, 'hips', g('thigh'), g('shin'), F), ('shin_' + s, 'thigh_' + s, g('shin'), g('foot'), F), ('foot_' + s, 'shin_' + s, g('foot'), g('toe'), A(0, 1, 0)), ('toe_' + s, 'foot_' + s, g('toe'), g('toe_t'), A(0, 1, 0))]
        for c in 'FSB':
            if 'coat_%s_1_L' % c in J: B += [('coat_%s_1_%s' % (c, s), 'hips', g('coat_%s_1' % c), g('coat_%s_2' % c), F), ('coat_%s_2_%s' % (c, s), 'coat_%s_1_%s' % (c, s), g('coat_%s_2' % c), g('coat_%s_t' % c), F)]
        if 'hair_S_2_L' in J: B += [('hair_S_1_' + s, 'head', g('hair_S_1'), g('hair_S_2'), F), ('hair_S_2_' + s, 'hair_S_1_' + s, g('hair_S_2'), g('hair_S_t'), F)]
        elif 'hair_S_1_L' in J: B += [('hair_S_1_' + s, 'head', g('hair_S_1'), g('hair_S_t'), F)]
    def strand(par, *k):      # a run of bones, if this character has it
        if k[0] in J:
            for i in range(len(k) - 1): B.append((k[i], k[i - 1] if i else par, J[k[i]], J[k[i + 1]], F))
    strand('head', 'hair_T_1', 'hair_T_t')
    if 'hair_B_2' in J: strand('head', 'hair_B_1', 'hair_B_2', 'hair_B_t')
    else: strand('head', 'hair_B_1', 'hair_B_t')
    strand('head', 'hat', 'hat_t'); strand('hat', 'feather_1', 'feather_2', 'feather_3', 'feather_t'); strand('hips', 'sash_1', 'sash_2', 'sash_t'); strand('jaw', 'beard_1', 'beard_2', 'beard_t')
    if 'tool' in J: B.append(('tool', 'hand_L', J['tool'], J['tool'] + J['palm_u'] * .07, J['palm_n']))      # Doc's probe: lives in the roll in his left hand
    return B

def axis(v, a):
    v = nrm(v); K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
def between(a, b):
    a, b = nrm(a), nrm(b); c = np.cross(a, b); s = np.linalg.norm(c); return np.eye(3) if s < 1e-8 else axis(c, np.arctan2(s, a @ b))
def part_of(a, b, k):
    """The rotation a fraction k of the way from a to b."""
    q = a.T @ b; an = np.arccos(np.clip((np.trace(q) - 1) / 2, -1, 1)); v = A(q[2, 1] - q[1, 2], q[0, 2] - q[2, 0], q[1, 0] - q[0, 1]); return b if k >= 1 or an < 1e-6 or np.linalg.norm(v) < 1e-9 else a @ axis(v, an * k)
def twist(q, d):
    """How far a rotation turns about axis d, in radians."""
    w = np.sqrt(max(0, 1 + np.trace(q))) / 2; v = A(q[2, 1] - q[1, 2], q[0, 2] - q[2, 0], q[1, 0] - q[0, 1]) / max(4 * w, 1e-6); return 2 * np.arctan2(v @ d, w)
def E(v): return euler(v[0] * D2R, v[1] * D2R, v[2] * D2R)       # degrees: x leans forward, y turns to the character's left, z tips to their right

def limb(a, t, l1, l2, pole, d1r, d2r):
    """Two-bone reach. Returns elbow/knee, end, and rotations of both bones relative to rest."""
    v = t - a; D = np.linalg.norm(v); ax = v / max(D, 1e-9); L = l1 + l2; soft = .965 * L
    if D > soft: D = soft + (L * .9995 - soft) * (1 - np.exp(-(D - soft) / (L * .9995 - soft)))      # ease into full stretch, so knees never pop
    D = max(D, abs(l1 - l2) + .02); p = nrm(pole - ax * (pole @ ax)); c = (l1 * l1 + D * D - l2 * l2) / (2 * l1 * D); s = np.sqrt(max(0, 1 - c * c)); m = a + (ax * c + p * s) * l1; e = a + ax * D
    n = np.cross(p, ax); nr = nrm(np.cross(d1r, d2r)); fr = lambda d, n_: np.stack([d, n_, np.cross(d, n_)], 1); d1, d2 = nrm(m - a), nrm(e - m); return m, e, fr(d1, n) @ fr(d1r, nr).T, fr(d2, n) @ fr(d2r, nr).T

class Solver:
    """ctrl holds one value per channel; pose() returns {bone: (rotation from rest, position)}."""
    def __init__(s, J, who): s.J, s.who, s.S = J, who, skeleton(J, who); s.par = {b[0]: b[1] for b in s.S}; s.head = {b[0]: b[2] for b in s.S}; s.tail = {b[0]: b[3] for b in s.S}; s.miss = 0
    def pose(s, c):
        J = s.J; P = {}; g = lambda k, d=0.: c.get(k, d); Z3 = A(0, 0, 0)
        def put(b, R=None, off=None):
            p = s.par[b]; Dp, pp = P[p] if p else (np.eye(3), Z3); pos = pp + Dp @ (s.head[b] - (s.head[p] if p else 0) + (0 if off is None else np.asarray(off))); P[b] = (Dp if R is None else Dp @ R, pos)
        put('hips', E(g('hips', Z3)), g('pos', Z3)); st = g('stretch'); up = A(0, 1, 0)         # stretch: spine squash, metres added per joint
        put('spine', E(g('spine', Z3)), up * st); put('chest', E(g('chest', Z3)), up * st); put('neck', E(g('neck', Z3)), up * st * .5); put('head', E(g('head', Z3)), up * st * .5); put('carry', E(g('carryr', Z3)) if 'carrym' not in c else np.reshape(c['carrym'], (3, 3)), g('carry', Z3))      # carrym: a whole turn, for something held at any angle
        Dc, pc = P['chest']; Dh, ph = P['hips']
        for sd in 'LR':
            M = np.eye(3) if sd == 'L' else MXM; j = lambda k: J[k + '_L']; G = lambda k, d: g(k + sd, g(k, d)); Dq = M @ Dc @ M; a0 = M @ pc + Dq @ (j('clavicle') - J['chest']); Dcl = Dq @ axis(A(0, 0, 1), G('shrug', 0.) * D2R) @ axis(A(0, 1, 0), -G('reach', 0.) * D2R)
            a = a0 + Dcl @ (j('upper_arm') - j('clavicle')); d1, d2 = nrm(j('forearm') - j('upper_arm')), nrm(j('hand') - j('forearm')); l1, l2 = (np.linalg.norm(j(q) - j(r)) for q, r in (('forearm', 'upper_arm'), ('hand', 'forearm')))
            # hand target: 0 = from the shoulder in the chest's frame, 1 = in the world, 2 = in the head's frame; mixtures blend
            tg = 0; w = A(G('inworld', 0.), G('inhead', 0.)); H_ = G('hand', A(.05, -.36, .02)); tg = (a + Dq @ H_) * (1 - w.sum())
            if w[0]: tg = tg + w[0] * A(*G('handw', Z3))
            if w[1]: tg = tg + w[1] * (M @ P['head'][1] + M @ P['head'][0] @ M @ A(*G('handh', Z3)))
            m, e, R1, R2 = limb(a, tg, l1, l2, Dq @ A(*G('elbow', A(.35, -.2, -1))), d1, d2)
            tw, fx, dv = G('wrist', Z3); d, u, n = J['palm_d'], J['palm_u'], J['palm_n']; Rh = R2 @ axis(d, tw * D2R) @ axis(-u, fx * D2R) @ axis(n, dv * D2R); ow = G('orient', 0.)
            if ow:      # hold the hand to a direction in the world: fingers along the first three numbers, palm facing the last three
                o6 = G('face', None); dw = nrm(o6[:3]); nw = nrm(o6[3:] - dw * (o6[3:] @ dw)); Rw = np.stack([dw, np.cross(nw, dw), nw], 1) @ np.stack([d, u, n], 1).T; Rh = part_of(Rh, Rw, ow); tw = np.degrees(twist(R2.T @ Rh, d))
            Rt = R2 @ axis(d, tw * .8 * D2R); ps = {'clavicle': (Dcl, a0), 'upper_arm': (R1, a), 'forearm': (R2, m), 'forearm_twist': (Rt, m + R2 @ ((j('hand') - j('forearm')) * .4)), 'hand': (Rh, e)}
            cu, th, sr = G('curl', .25), G('thumb', .2), G('spread', 0.)
            for i, q in enumerate(FING):
                b, k = j(q + '_1'), j(q + '_2'); o = e + Rh @ (b - j('hand'))
                if q == 'thumb': r1 = Rh @ axis(d, th * 48 * D2R) @ axis(-u, th * 18 * D2R); r2 = r1 @ axis(-u + d * .5, th * 45 * D2R)
                else: x = np.clip((cu if q != 'index' else G('index', cu)) * (1 + .06 * (i - 1)), -.3, 1.15); r1 = Rh @ axis(n, sr * (1.5 - i) * -9 * D2R) @ axis(-u, x * 72 * D2R); r2 = r1 @ axis(-u, x * 92 * D2R)
                ps[q + '_1'] = (r1, o); ps[q + '_2'] = (r2, o + r1 @ (k - b))
            for k, (R, p) in ps.items(): P[k + '_' + sd] = (M @ R @ M, M @ p)
            # legs: the ball of the foot is placed, the ankle follows from the heel lift. hang=1 places it relative to the hips instead of the ground
            Hl = M @ Dh @ M; hp = M @ ph + Hl @ (j('thigh') - J['hips']); x, y, z = G('foot', A(.118, 0, .075)); pt = G('pitch', 0.); Rf = axis(A(0, 1, 0), G('fyaw', 0.) * D2R) @ axis(A(1, 0, 0), pt * D2R) @ axis(A(0, 0, 1), G('froll', 0.) * D2R); an = A(x, y + j('toe')[1], z) + Rf @ (j('foot') - j('toe')); hg = G('hang', 0.)
            if hg: an = an * (1 - hg) + hg * (M @ ph + Hl @ (an - J['hips'])); Rf = Hl @ Rf if hg > .5 else Rf
            kp = Hl @ A(G('knee', .12), 0, 1) + A(0, .15, 0) * (1 - hg); kp = kp if G('kneew', None) is None else A(*G('kneew', None)) - hp      # kneew: where the knee rests, in the world
            d1, d2 = nrm(j('shin') - j('thigh')), nrm(j('foot') - j('shin')); l1, l2 = (np.linalg.norm(j(q) - j(r)) for q, r in (('shin', 'thigh'), ('foot', 'shin'))); m, e, R1, R2 = limb(hp, an, l1, l2, kp, d1, d2); toe = G('toe', None); toe = -np.clip(pt, 0, 55) * .9 if toe is None else toe
            P['thigh_' + sd] = (M @ R1 @ M, M @ hp); P['shin_' + sd] = (M @ R2 @ M, M @ m); P['foot_' + sd] = (M @ Rf @ M, M @ e); P['toe_' + sd] = (M @ Rf @ axis(A(1, 0, 0), toe * D2R) @ M, M @ (e + Rf @ (j('toe') - j('foot')))); s.miss = max(s.miss, np.linalg.norm(e - an))
        put('jaw', E(A(g('jaw'), 0, 0)))
        for sd, m in (('L', 1), ('R', -1)):
            G = lambda k, d=0.: g(k + sd, g(k, d)); sm = G('smile'); put('mouth_' + sd, None, A(m * .012 * sm, .016 * sm - .0004 * g('jaw'), -.004 * abs(sm))); br = G('brow'); put('brow_' + sd, axis(A(0, 0, 1), m * G('browa') * D2R), A(0, .022 * br, J.get('brow_z', .003 if s.who == 'captain' else -.008) * br))      # browa > 0 lifts the outer end, < 0 the inner end (worry)
            yw, tl = (J['yaw_' + sd], J['tilt_' + sd]) if not g('lids') else (m * J['yaw_L'], m * J['tilt_L'])      # lids=1: the right lid turns about its own axis. Without it the captain's right eye never quite shuts; the older clips are left as they were
            Y = axis(A(0, 1, 0), yw); lk = g('look', A(0, 0)); put('eye_' + sd, E(A(-lk[1], lk[0], 0))); L = Y @ axis(A(0, 0, 1), tl); bl = G('blink'); wd = G('wide'); cl = J['lid_close'][sd]; put('lid_up_' + sd, L @ axis(A(1, 0, 0), (bl * cl[0] - wd * 14) * D2R) @ L.T); put('lid_lo_' + sd, L @ axis(A(1, 0, 0), -(bl * cl[1] + G('squint') * 14 - wd * 8) * D2R) @ L.T)
        if 'hat' in J: put('hat', E(g('hat', Z3)) if g('hatm', None) is None else np.reshape(c['hatm'], (3, 3)), up * g('hatup') + g('hatat', Z3))
        if 'tool' in J:      # slides along the roll, swings out and turns; the hand that holds it is aimed by the clip
            u, n = J['palm_u'], J['palm_n']; q = g('tool', Z3); put('tool', axis(n, q[2] * D2R), u * q[0] + n * q[1])
        for b in s.par:
            if b not in P: put(b)
        return P
    def static(s, P, b): p = s.par[b]; D, o = P[p]; return D, o + D @ (s.head[b] - s.head[p])

def chains(who):
    """bones, stiffness, damping, gravity, drag"""
    one = who in ('captain', 'oda')      # how far each may swing from its pose is in LIMIT
    c = [(['scarf'], .10, .80, .5, .5)]
    for s in 'LR':
        c += [(['coat_%s_1_%s' % (q, s), 'coat_%s_2_%s' % (q, s)], *((.016, .80, 1.7, .22) if who == 'oda' else (.030, .86, .9, .55))) for q in 'FSB']; c += [(['hair_S_1_' + s, 'hair_S_2_' + s], .11, .80, .35, .30)] if one else [(['hair_S_1_' + s], .22, .80, .1, .20)]
    if who == 'captain': c += [(['hair_B_1', 'hair_B_2'], .10, .80, .35, .30), (['feather_1', 'feather_2', 'feather_3'], .13, .84, .1, .40), (['sash_1', 'sash_2'], .030, .86, .8, .6)]
    if who == 'doc': c += [(['beard_1', 'beard_2'], .09, .80, .5, .35)]
    if who == 'pip': c += [(['hair_T_1'], .20, .82, .1, .22), (['hair_B_1'], .22, .80, .1, .20)]
    return c

LIMIT = dict(scar=38, coat=75, hair=34, feat=30, sash=80, bear=48)
def simulate(sol, frames, loop, wind, dt=1 / 30, sub=6, soft=1.):
    """Springy follow-through. frames: list of poses, changed in place. wind(i): air speed in m/s seen by the character."""
    n = len(frames); steps = (n - 1) if loop else n; seq = list(range(steps)) * max(4, int(np.ceil(110 / steps))) if loop else [0] * 45 + list(range(steps)); keep = len(seq) - steps; out = {}
    legs = [(('thigh_' + s, 'shin_' + s, 'foot_' + s), *sol.J.get('leg_r', (.104, .118))) for s in 'LR'] if 'coat_F_1_L' in sol.J else []
    for bones, k, dm, gr, dr in chains(sol.who):
        if bones[0] not in sol.head: continue
        rest = [sol.head[b] for b in bones] + [sol.tail[bones[-1]]]; L = [np.linalg.norm(rest[i + 1] - rest[i]) for i in range(len(bones))]; coat = bones[0][:4] in ('coat', 'sash'); X = V = None; prev = None; h = dt / sub; spring = k * soft * 1100; keepv = dm ** (2 / sub)
        rad = nrm(A(rest[0][0], 0, rest[0][2])) if coat else None
        for q, i in enumerate(seq):
            i0 = prev if prev is not None else i; Da, pa = sol.static(frames[i0], bones[0]); Db, pb = sol.static(frames[i], bones[0]); prev = i; wd = np.asarray(wind(i), float)
            for u in range(1, sub + 1):
                w = u / sub; D = Da * (1 - w) + Db * w; p = pa * (1 - w) + pb * w; T = [p + D @ (x - rest[0]) for x in rest]
                if X is None: X = [t.copy() for t in T]; V = [t * 0 for t in T]
                X[0] = p; caps = [(F0a * (1 - w) + F1a * w, F0b * (1 - w) + F1b * w, r) for nm, r1, r2 in legs for b0, b1, r in ((nm[0], nm[1], r1), (nm[1], nm[2], r2)) for F0a, F1a, F0b, F1b in ((frames[i0][b0][1], frames[i][b0][1], frames[i0][b1][1], frames[i][b1][1]),)] if coat else []
                for m in range(1, len(X)):
                    V[m] = V[m] * keepv + (A(0, -9.8 * gr, 0) + (wd - V[m]) * dr * 4 + (T[m] - X[m]) * spring) * h; new = X[m] + V[m] * h
                    if coat:
                        o_ = D @ rad
                        for a, b, r in caps:
                            r = r * (1.12 if bones[0][5:6] in 'SB' else 1.)
                            t = np.clip((new - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1); e = new - a - (b - a) * t; al = e @ o_; pr2 = max(e @ e - al * al, 0)
                            if pr2 < r * r: new = new + o_ * max(np.sqrt(r * r - pr2) - al, 0) if al > -r * 1.2 else new
                        rel = (new - X[0]) @ o_; new = new + o_ * max(-.010 * m - rel, 0)
                    if bones[0] == 'beard_1':      # rests on the waistcoat, never inside it
                        Pa = frames[i0]['spine'][1] * (1 - w) + frames[i]['spine'][1] * w; Pb = frames[i0]['neck'][1] * (1 - w) + frames[i]['neck'][1] * w; ch = frames[i]['chest'][0] @ A(0, 0, 1); t = np.clip((new - Pa) @ (Pb - Pa) / ((Pb - Pa) @ (Pb - Pa)), 0, 1); al = (new - Pa - (Pb - Pa) * t) @ ch; new = new + ch * max(.150 - al, 0)
                    tr = T[m] - T[m - 1]; e = new - X[m - 1]; lm = LIMIT[bones[0][:4]] * D2R; tn, en = nrm(tr), nrm(e); an = np.arccos(np.clip(tn @ en, -1, 1))
                    if an > lm: side = nrm(en - tn * (tn @ en)); new = X[m - 1] + tn * np.cos(lm) + side * np.sin(lm)
                    e = new - X[m - 1]; new = X[m - 1] + e / max(np.linalg.norm(e), 1e-9) * L[m - 1]
                    if coat and new[1] < sol.J.get('cloth_floor', .035):      # cloth lies along the deck instead of going through it
                        dy = np.clip(sol.J.get('cloth_floor', .035) - X[m - 1][1], -L[m - 1], L[m - 1]); fl = A(new[0] - X[m - 1][0], 0, new[2] - X[m - 1][2]); fl = nrm(fl) if np.linalg.norm(fl) > 1e-5 else D @ rad; new = X[m - 1] + fl * np.sqrt(max(L[m - 1] ** 2 - dy ** 2, 0)) + A(0, dy, 0)
                    V[m] = (new - X[m]) / h; X[m] = new
            if q >= keep:
                D = Db; o = []
                for m, b in enumerate(bones): D = between(D @ (rest[m + 1] - rest[m]), X[m + 1] - X[m]) @ D; out.setdefault(b, {})[i] = (D, X[m].copy())
    for b, v in out.items():
        for i in range(n): frames[i][b] = v[i % steps if loop else i]
    return frames

def simulate_region(sol, fr, wind, region, soft):
    """For a clip that plays in, loops over frames a to b, and plays out: the cloth goes round the loop twice, so that b really does run on into a."""
    a, b = region; n = len(fr); idx = list(range(b + 1)) + list(range(a + 1, n)); cp = lambda P: {k: (v[0].copy(), v[1].copy()) for k, v in P.items()}; q = simulate(sol, [cp(fr[i]) for i in idx], False, lambda i: wind(idx[i]), soft=soft); two = b - a; out = [q[i] for i in range(a + 1)] + [q[i + two] for i in range(a + 1, n)]; end = q[b + two] if b + two < len(q) else q[-1]
    sway = [b_ for bones, *_ in chains(sol.who) for b_ in bones if b_ in sol.head]; K = min(8, a); shift = {}
    for j in range(K + 1):      # the last frames of the way in lean over to where the loop will find the cloth
        i = a - K + j; k = j / K; k = k * k * (3 - 2 * k)
        for b_ in sway: out[i][b_] = (part_of(out[i][b_][0], end[b_][0], k) if k < 1 else end[b_][0].copy(), out[i][b_][1] * (1 - k) + end[b_][1] * k)
    out[b] = cp(out[b]); out[b].update({b_: (end[b_][0].copy(), end[b_][1].copy()) for b_ in sway}); return out
