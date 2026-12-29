"""Captain Wren Calloway and Pip Marrow. Each function returns (joints, parts, info)."""
import numpy as np
from sdf import *
from kit import lin
from parts import *

def mirror(J):
    for k in list(J):
        if k.endswith('_L'): J[k[:-2] + '_R'] = J[k] * MX

# ================================================================== WREN
def captain():
    C = dict(skin='#dd9a6c', blush='#e2573a', lip='#a8483c', lid='#cc8559', lash='#2a1712', white='#fbf6ea', hair='#743018', brow='#4a1c10', patch='#6f7f4a', thread='#f1dfb4', bone='#efe3c4', hair2='#f2dcae', boots='#6a3a24', boots2='#7c4529', boots3='#4a2618', pants='#3d3650',
             coat='#eda51e', cuff='#823d1c', shirt='#2c4a63', sash='#b8292a', gold='#e9a83a', lace='#f6ead0', hat='#234069', hat2='#2f5482', feather='#1fa79c', feather2='#7be0cf', scarf='#d23a28')
    J = dict(hips=A(0, .60, -.005), spine=A(0, .70, -.008), chest=A(0, .83, -.008), neck=A(0, 1.015, -.005), head=A(0, 1.085, .005), clavicle_L=A(.035, .985, -.005), upper_arm_L=A(.160, .972, -.008), thigh_L=A(.086, .575, 0), shin_L=A(.098, .325, .012), foot_L=A(.106, .088, -.012), toe_L=A(.118, .03, .075), toe_t_L=A(.126, .03, .15))
    J['forearm_L'] = J['upper_arm_L'] + nrm(A(.70, -.70, -.06)) * .215; J['hand_L'] = J['forearm_L'] + nrm(A(.69, -.70, .16)) * .200; J['carry'] = A(0, .86, .34); parts = []; H = (1.30, A(0, 1.275, .035)); hs, hc = H
    # --- coat, shirt, lapels and sash are one skin, so nothing can poke through when the body bends
    e, w, s = J['forearm_L'], J['hand_L'], J['upper_arm_L']; c1 = e + (w - e) * .86; pr = [ell(A(0, .865, -.012), A(.172, .165, .128), k=.07, tag='torso'), ell(A(0, .735, -.008), A(.146, .16, .114), k=.07, tag='torso'), cap(A(-.125, .957, -.012), A(.125, .957, -.012), .066, k=.05, tag='torso'), cap(A(0, .97, -.01), J['neck'], .085, .068, k=.05, tag='torso')]
    for m, t in ((A(1, 1, 1), 'arm_L'), (MX, 'arm_R')): pr += [path([s * m, (s * .5 + e * .5) * m + A(0, .002, 0), e * m, (e * .45 + c1 * .55) * m, c1 * m], [.073, .066, .061, .063, .060], k=.055, tag=t)]
    vw = lambda y: np.interp(y, [.70, .80, .90, .99, 1.03], [.040, .052, .066, .070, .06]); lap = lambda y: np.interp(y, [.70, .74, .80, .86, .90, .95, 1.0], [.050, .062, .084, .106, .118, .124, .126])
    def coat(P, d):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; L = P * np.where(P[:, :1] >= 0, 1., -1.) * MX + P * 0; Q = np.c_[x, y, z]; f = sstep(0, .03, z)
        # folds: elbow, armpit, waist
        t = (Q - e) @ nrm(w - s); near = np.exp(-(t / .055) ** 2) * sstep(.17, .24, x); d = d + near * .0042 * np.sin(t * 150 + 2.2 * np.sin((Q - e) @ A(0, 0, 1) * 30)); t2 = (Q - s) @ nrm(e - s); d = d + .0035 * np.sin(t2 * 105 + z * 28) * np.exp(-((t2 - .045) / .045) ** 2) * sstep(.10, .15, x) * sstep(.02, -.05, y - .97 + 0 * x)
        d = d + .0030 * np.sin(y * 120 + np.sin(P[:, 0] * 26 + 1) * 1.6) * np.exp(-((y - .755) / .030) ** 2)
        d = d + .003 * np.exp(-(P[:, 0] / .004) ** 2) * (z < 0) * sstep(.70, .74, y) * sstep(1.0, .97, y)            # back seam
        V_ = np.maximum(np.maximum(x - vw(y), -(d + .016)), .02 - z); body = smax(d, -V_, .004)
        lp = smax(smax(d - .013, x - lap(y), .006), np.maximum(vw(y) - .004 - x, .015 - z), .005); h_ = np.clip(((x - .128) * -.040 + (y - .892) * .012) / (.040 ** 2 + .012 ** 2), 0, 1); lp = smax(lp, .0035 - np.hypot(x - .128 + .040 * h_, y - .892 - .012 * h_), .003); body = smin(body, smax(lp, y - .985, .01), .004)
        sa = np.maximum(np.abs(y - .688 - .004 * np.sin(P[:, 0] * 20)) - .036, x - .20); sh = smax(d - .017 - .0045 * np.sin(y * 330 + 1.8 * np.sin(P[:, 0] * 17 + z * 9)), sa, .010); body = smin(body, sh, .003)
        return smax(body, .640 - y, .006)
    S = Shape(pr, .05, coat); V, F = mesh(S, .0040); r = S.raw(V); x, y, z = np.abs(V[:, 0]), V[:, 1], V[:, 2]; col = np.tile(lin(C['coat']), (len(V), 1)); pro = np.tile(A(.72, 0, 0), (len(V), 1)); f = z > .012
    m = f & (x < vw(y) + .002) & (r < -.004); col[m] = lin(C['shirt']); pro[m, 0] = .85; m = f & (x < lap(y) + .003) & (x > vw(y) - .008) & (r > .0055) & (y < .99) & ~m; col[m] = lin(C['cuff']); pro[m, 0] = .6; m = (np.abs(y - .688) < .042) & (x < .2) & (r > .005); col[m] = lin(C['sash']); pro[m, 0] = .6
    col *= (1 + .10 * sstep(.75, 1.0, y) - .06)[:, None]; ec = e * MX + A(-.012, -.020, -.052); V = patch(V, col, ec, nrm(A(-.35, -.35, -1.)), nrm((s - e) * MX), .040, .050, C, zmax=.024); tw = torso_w(J, S); parts.append(Part('coat', V, F, 'cloth', col, pro, tw, tris=6200, cage=.010, dens=1.05)); coatd = S
    front = lambda x_, y_, off: np.array([x_, y_, march(S, x_, y_) + off]); belt_w = lambda P: {k: v for k, v in spine_w(J, P[:, 1] * 0 + .688).items()}; chest_w = lambda P: spine_w(J, P[:, 1])
    # collar standing round the neck, folding out into the lapels
    cp = np.array([[.128, .945, .078], [.128, 1.0, .045], [.105, 1.035, -.015], [.058, 1.050, -.062], [0, 1.054, -.076]]); cp = np.r_[cp, cp[-2::-1] * MX]; up = np.array([[.5, .3, .6], [.75, .75, .3], [.8, .8, -.1], [.45, .8, -.6], [0, .8, -.8]]); up = np.r_[up, up[-2::-1] * MX]
    sec = np.array([(-1, 0), (-.9, .55), (-.3, .75), (.5, .8), (1, .35), (1.0, -.4), (.4, -.65), (-.4, -.7)]); fold_ = lambda n, sg: sweep(cp, [.024, .042, .048, .048, .046, .048, .048, .042, .024], [.007] * 9, n=n, up=np.cross(np.gradient(cp, axis=0), up) * 0 + up, section=sg)
    fs = lambda k: np.array([(np.sign(np.cos(a)) * abs(np.cos(a)) ** .8, np.sign(np.sin(a)) * abs(np.sin(a)) ** .7) for a in np.arange(k) / k * 2 * np.pi]); V, F, _ = fold_(120, fs(40)); v, f, _ = fold_(21, fs(8)); parts.append(Part('collar', V, F, 'cloth', C['cuff'], (.6, 0, 0), lambda P: {'chest': .75 + 0 * P[:, 0], 'neck': .25 * sstep(.98, 1.05, P[:, 1]), 'clavicle_L': .18 * (P[:, 0] > .06), 'clavicle_R': .18 * (P[:, 0] < -.06)}, lowmesh=(v, f), cage=.006))
    # buttons and buckle
    for i, (bx, by) in enumerate(((.133, .862), (.120, .808), (.106, .756))):
        for sg in (1, -1):
            odd = (i, sg) == (1, -1); p = front(bx * sg, by, 0); n = S.grad(p[None])[0]; b = stud('button%d%s' % (i, 'LR'[sg < 0]), p + n * .001, n, .0155 if odd else .0125, C['bone'] if odd else C['gold'], chest_w); b.prop[:] = (.55, 0, 0) if odd else b.prop; parts.append(b)
    zc = march(S, 0, .688); B = Shape([box(A(0, .688, zc + .006), A(.050, .044, .011), .010, k=.004), box(A(0, .688, zc + .012), A(.030, .025, .05), .007, sub=True, k=.006), box(A(.006, .688, zc + .010), A(.030, .005, .006), .004, k=.004)], .004); V, F = mesh(B, .0022); parts.append(Part('buckle', V, F, 'metal', C['gold'], (.28, 1, 0), belt_w, tris=420, cage=.004, dens=1.2))
    # --- coat tails: two panels that overlap at a back vent
    ch = [('F', .72), ('S', 1.62), ('B', 2.72)]; y0, y1 = .672, .315
    ra = [march_r(S, a, y0) + .002 for a in np.linspace(0, np.pi, 40)]; r0 = lambda a: np.interp(a, np.linspace(0, np.pi, 40), ra)
    def tail(nu, nv, folds=1.):
        gap = lambda t: .44 + .20 * t; end = lambda t: np.pi + .10 - .13 * sstep(.25, 1, t); v = []; ts = np.linspace(0, 1, nv)
        def at(t, k, off):
            a = gap(t) + (end(t) - gap(t)) * k; fl = r0(np.minimum(a, np.pi)); R = fl + (.150 + .035 * np.sin(a) ** 2 + .02 * (a > 2)) * t ** 1.15 + .020 * sstep(0, .18, t) + off; am = folds * t ** .8 * .017 * np.sin(a * 7.5 + 1.1) * sstep(0, .08, k) * sstep(1.03, .95, k); R = R + am + .012 * t * sstep(.12, 0, k); hem = y1 + .018 * np.cos(a * 2) - .012 * sstep(2, 3, a)
            return A(np.sin(a) * R, y0 + (hem - y0) * t, np.cos(a) * R * .95 - .008)
        ks = np.linspace(0, 1, nu); nt = nv; o = [at(t, k, 0.) for t in ts for k in ks]; i = [at(t, k, -.011 * (1 if 0 < n else 1)) for n, t in enumerate(ts) for k in ks]; v = np.array(o + i); N_ = nu * nt; f = []
        for a_ in range(nt - 1):
            for b_ in range(nu - 1): q = a_ * nu + b_; f += [(q, q + nu, q + nu + 1, q + 1), (N_ + q, N_ + q + 1, N_ + q + nu + 1, N_ + q + nu)]
        for b_ in range(nu - 1): q = (nt - 1) * nu + b_; f.append((q, N_ + q, N_ + q + 1, q + 1))
        for a_ in range(nt - 1): q = a_ * nu; f.append((q, N_ + q, N_ + q + nu, q + nu)); q += nu - 1; f.append((q, q + nu, N_ + q + nu, N_ + q))
        T_ = np.repeat(ts, nu); K_ = np.tile(ks, nt); return v, f, np.tile(T_, 2), np.tile(K_, 2), np.r_[np.zeros(N_), np.ones(N_)]
    for n_, a in ch:
        for i, yy in enumerate((.655, .500, .335)): t = (y0 - yy) / (y0 - y1); R = r0(a) + (.15 + .035 * np.sin(a) ** 2) * max(t, 0) ** 1.15 + .008; J['coat_%s_%s_L' % (n_, i + 1 if i < 2 else 't')] = A(np.sin(a) * R, yy, np.cos(a) * R * .95 - .008)
    V, F, T_, K_, IN = tail(230, 130); v, f, *_ = tail(23, 10)
    def tw_(P):
        an = np.arctan2(np.abs(P[:, 0]), P[:, 2] + .008); an = np.where(P[:, 0] < -.0, np.pi + (np.pi - an), an); t = (y0 - P[:, 1]) / (y0 - y1); a_ = sstep(.02, .14, t); b_ = sstep(.33, .62, t); cs = [c for _, c in ch]; o = {'hips': 1 - a_}
        for i, (nm, c) in enumerate(ch): wi = np.interp(an, cs, np.eye(3)[i]); o['coat_%s_1_L' % nm] = wi * a_ * (1 - b_); o['coat_%s_2_L' % nm] = wi * a_ * b_
        return o
    col = np.tile(lin(C['coat']), (len(V), 1)); col = blend(col, lin('#a8541c'), IN * .85); edge = np.minimum(np.minimum(K_ * 30, 99), (1 - T_) * 14); col = blend(col, lin('#c97a16'), sstep(1.6, 1.0, edge) * (1 - IN) * .5); col *= (1 - .10 * T_)[:, None]
    bx = lambda k0, k1, t0, t1: np.maximum(np.abs(K_ - (k0 + k1) / 2) * 2.6 - (k1 - k0) * 1.3, np.abs(T_ - (t0 + t1) / 2 - .02 * np.cos((K_ - .40) * 26)) - (t1 - t0) / 2) * .36; an = np.arctan2(V[:, 0], V[:, 2] + .008); outn = np.c_[np.sin(an), 0 * T_, np.cos(an)]
    pk = bx(.27, .53, .20, .40); V = V + outn * ((.0055 * sstep(.002, -.002, pk) + .0028 * sstep(1.02, .92, edge)) * (1 - IN))[:, None]; col = blend(col, lin(C['cuff']), sstep(.001, -.001, pk) * (1 - IN)); col = blend(col, lin(C['cuff']), sstep(1.03, .97, edge) * (1 - IN))
    p = Part('tail_L', V, F, 'cloth', col, (.72, 0, 0), tw_, lowmesh=(v, f), cage=.012); q = p.flip(); q.col = q.col.copy(); pc = np.argmin((K_ - .72) ** 2 + (T_ - .62) ** 2 + IN * 9); q.V = patch(q.V, q.col, q.V[pc], nrm(outn[pc] * MX), nrm(A(.12, 1, 0)), .050, .060, C, 1 - IN); parts += [p, q]
    ko = np.argmin((K_ - .40) ** 2 + (T_ - .335) ** 2 + IN * 9); b = stud('pocket_L', V[ko], outn[ko], .0125, C['gold'], tw_); parts += [b, b.flip()]; ko = np.argmin((K_ - .90) ** 2 + (T_ - .17) ** 2 + IN * 9); b = stud('vent_L', V[ko], outn[ko], .0125, C['gold'], tw_); parts += [b, b.flip()]
    # --- knot of the sash on the hip, with two loose ends that trail in the run
    an = 2.05; o = A(np.sin(an), 0, np.cos(an)); rr = march_r(S, an, .688) + .016; k0 = A(0, .690, -.008) + o * rr; sdw = nrm(np.cross(A(0, 1, 0), o)); X_ = lambda a, b, c: k0 + sdw * a + A(0, b, 0) + o * c
    KN = Shape([ell(X_(0, 0, .010), A(.030, .032, .026), k=.012), path([X_(0, -.01, .016), X_(-.020, -.075, .046), X_(-.030, -.160, .066), X_(-.030, -.255, .078)], [.016, .026, .031, .027], flat=(o, .42), k=.01), path([X_(.004, -.01, .016), X_(.030, -.065, .044), X_(.044, -.130, .060), X_(.050, -.190, .066)], [.016, .024, .028, .024], flat=(o, .42), k=.01)], .012, lambda P, d_: d_ + .0025 * np.sin((P - k0) @ sdw * 330) * sstep(.0, -.05, P[:, 1] - k0[1]) + .0025 * np.sin((P - k0) @ A(.5, 1, .3) * 300) * sstep(-.05, -.0, P[:, 1] - k0[1]))
    V, F = mesh(KN, .0034); J['sash_1'], J['sash_2'], J['sash_t'] = X_(0, -.012, .018), X_(-.004, -.115, .055), X_(0, -.25, .076)
    def kw(P): a_ = sstep(.675, .650, P[:, 1]); b_ = sstep(.61, .54, P[:, 1]); return {'hips': 1 - a_, 'sash_1': a_ * (1 - b_), 'sash_2': a_ * b_}
    parts.append(Part('knot', V, F, 'cloth', C['sash'], (.6, 0, 0), kw, tris=760, cage=.007))
    # --- cuffs, lace, hands
    d = nrm(w - e); q0, q1 = e + (w - e) * .47, e + (w - e) * .90; sd = nrm(np.cross(d, A(0, 0, 1))); fz = np.cross(sd, d)
    def cuff(P, d_): l = (P - q0) @ d; rad = P - q0 - l[:, None] * d; R = np.linalg.norm(rad, axis=1); L_ = (q1 - q0) @ d; rr = .078 + .018 * l / L_; ring = smax(np.abs(R - rr + .008) - .008, np.abs(l - L_ / 2) - L_ / 2, .007); lip = smax(np.abs(R - rr - .000) - .007, np.abs(l - .010) - .010, .006); return smin(ring, lip, .004)
    S2 = Shape([cap(q0, q1, .09, .11)], .01, cuff); V, F = mesh(S2, .0032); aw = lambda P: arm_w(J, P); p = Part('cuff_L', V, F, 'leather', C['cuff'], (.55, 0, 0), aw, tris=560, cage=.006); parts += [p, p.flip()]
    for i in (0, 1):
        n = nrm(sd * -.55 + fz * .85); n = nrm(sd * .2 + fz); l = .30 + .42 * i; o = q0 + (q1 - q0) * l + n * (.078 + .018 * l + .001); b = stud('cuffstud%d_L' % i, o, n, .0125, C['gold'], aw); parts += [b, b.flip()][:2 - i]
    def ruff(nu, nv):
        v = []; ts = np.linspace(0, 1, nv); L0 = (w - e) @ d
        for t in ts:
            for a in np.arange(nu) / nu * 2 * np.pi: v.append(e + d * (L0 * .80 + .058 * t) + (sd * np.cos(a) + fz * np.sin(a)) * (.047 + .024 * t ** 1.5 + .0075 * t * np.sin(a * 9)))
        o = np.array(v); q = nu * nv; f = [(b + j, b + (j + 1) % nu, b + nu + (j + 1) % nu, b + nu + j) for b in range(0, (nv - 1) * nu, nu) for j in range(nu)]; c = e + d * L0 * .80; cc = c + ((o - c) @ d)[:, None] * d; i = o + (cc - o) * .10; f2 = [tuple(k + q for k in x[::-1]) for x in f]; b = (nv - 1) * nu; return np.r_[o, i], [x[::-1] for x in f + f2 + [(b + j, b + (j + 1) % nu, b + q + (j + 1) % nu, b + q + j) for j in range(nu)]]
    V, F = ruff(144, 14); v, f = ruff(36, 3); p = Part('lace_L', V, F, 'bare', C['lace'], (.85, 0, 0), lambda P: {'hand_L': .55 + 0 * P[:, 0], 'forearm_twist_L': .45 + 0 * P[:, 0]}, lowmesh=(v, f), cage=.006); parts += [p, p.flip()]
    parts += hand(J, C, 1.12, 1900); parts += boots(J, C, .92, 1700); parts += trousers(J, C, A(.110, .10, .096), (.069, .067, .062), 1300)
    # --- scarf
    n = J['neck']; ring = np.array([[.072, 1.02, .035], [.035, 1.0, .085], [-.03, .998, .086], [-.072, 1.02, .035], [-.066, 1.045, -.035], [0, 1.052, -.066], [.066, 1.045, -.035]]); K = [path(np.r_[ring, ring[:1]], [.030] * 8, k=.015), ell(A(.008, .985, .098), A(.026, .024, .020), k=.012), path([A(.012, .980, .100), A(.034, .930, .118), A(.030, .868, .118)], [.020, .034, .016], flat=(A(0, .1, 1), .45), k=.01), path([A(.004, .980, .100), A(-.022, .945, .116), A(-.034, .900, .120)], [.018, .028, .010], flat=(A(0, .1, 1), .45), k=.01)]
    S3 = Shape(K, .015, lambda P, d_: d_ + .0032 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 3 + P[:, 1] * 210) * sstep(.97, 1.0, P[:, 1]) + .002 * np.sin(P[:, 0] * 330) * sstep(.97, .93, P[:, 1])); V, F = mesh(S3, .0036)
    def sw(P): a = sstep(.985, .955, P[:, 1]) * (P[:, 2] > .05); nn = .55 * (1 - a); return {'scarf': a, 'neck': nn, 'chest': 1 - a - nn}
    J['scarf'] = A(.004, .975, .100); J['scarf_t'] = A(.004, .88, .118); parts.append(Part('scarf', V, F, 'cloth', C['scarf'], (.75, 0, 0), sw, tris=1100, cage=.006))
    # --- head
    sp = dict(nk=.044, ex=.0635, ey=.036, ez=.106, R=.0545, ea=.16, ir=.60, pu=.31, iris='#27a596', flick=1, tw=.0235, tg=.0, tris=6200, bw=[.007, .016, .0175, .0155, .011, .003],
              shape=[ell(A(0, .055, -.022), A(.153, .160, .155)), ell(A(0, -.050, .028), A(.120, .102, .110)), ell(A(.074, -.028, .088), A(.050, .045, .047)), ell(A(-.074, -.028, .088), A(.050, .045, .047)), cap(A(.024, -.152, .098), A(-.024, -.152, .098), .034, k=.05), cap(A(.095, -.09, .02), A(.05, -.14, .06), .03, k=.05), cap(A(-.095, -.09, .02), A(-.05, -.14, .06), .03, k=.05),
                     path([A(0, .030, .140), A(0, .002, .172), A(0, -.024, .200)], [.013, .018, .030], k=.022), ell(A(0, -.028, .207), A(.033, .030, .031), k=.012), ell(A(.025, -.034, .182), A(.017, .015, .021), k=.012), ell(A(-.025, -.034, .182), A(.017, .015, .021), k=.012),
                     ell(A(.158, -.012, -.012), A(.020, .046, .032), (0, .35, 0), k=.018), ell(A(-.158, -.012, -.012), A(.020, .046, .032), (0, -.35, 0), k=.018), ell(A(.170, -.010, .000), A(.009, .028, .017), (0, .35, 0), sub=True, k=.010), ell(A(-.170, -.010, .000), A(.009, .028, .017), (0, -.35, 0), sub=True, k=.010)],
              mouth=dict(x=.010, w=.058, y=-.106, smile=.013, skew=.22, up=.003, open=.020, teeth=.015, lip=.0050, gold=1, lipc=.55), blush=[((.080, -.035, .12), (.040, .030, .06), .55), ((-.080, -.035, .12), (.040, .030, .06), .55), ((0, -.028, .225), (.035, .030, .035), .75), ((.17, -.01, 0), (.03, .05, .05), .6), ((-.17, -.01, 0), (.03, .05, .05), .6)],
              eyeL=dict(up=.42, lo=.62, tilt=.10), eyeR=dict(up=.36, lo=.56, tilt=.10),
              browL=[(.014, .083, .176), (.034, .098, .182), (.066, .118, .176), (.100, .118, .152), (.132, .096, .116)], browR=[(.012, .087, .175), (.034, .094, .182), (.066, .101, .178), (.100, .097, .155), (.132, .079, .120)])
    fp = face(J, C, H, sp); parts += fp
    # --- hair: big clumps sweeping back from under the hat, one white streak
    Lk = [([(.130, .085, .070), (.172, .010, .066), (.178, -.075, .072), (.212, -.128, .092)], [.034, .046, .036, .005]), ([(.135, .080, .010), (.186, -.010, .000), (.192, -.105, -.004), (.238, -.165, .012)], [.040, .054, .044, .005]),
          ([(-.130, .085, .070), (-.174, .010, .070), (-.182, -.070, .078), (-.222, -.108, .108)], [.034, .046, .036, .005]), ([(-.135, .080, .010), (-.188, -.010, .000), (-.194, -.110, -.006), (-.244, -.160, -.002)], [.040, .054, .044, .005]),
          ([(.105, .060, -.100), (.155, -.045, -.100), (.150, -.150, -.098), (.186, -.222, -.110)], [.055, .062, .050, .005]), ([(-.105, .060, -.100), (-.155, -.045, -.100), (-.150, -.150, -.100), (-.196, -.212, -.122)], [.055, .062, .050, .005]),
          ([(.03, .060, -.150), (.055, -.060, -.166), (.052, -.165, -.158), (.070, -.250, -.192)], [.060, .068, .054, .005]), ([(-.04, .060, -.150), (-.060, -.060, -.166), (-.058, -.170, -.160), (-.090, -.236, -.208)], [.060, .068, .054, .005]), ([(0, .05, -.150), (0, -.10, -.182), (-.004, -.200, -.172), (-.012, -.262, -.236)], [.05, .060, .046, .005]),
          ([(.040, .170, .100), (-.015, .166, .138), (-.070, .142, .146), (-.118, .112, .124)], [.020, .028, .022, .004]), ([(-.060, .160, .080), (-.118, .125, .100), (-.156, .070, .094), (-.176, .005, .108)], [.020, .030, .026, .004])]
    capS = [ell(A(0, .070, -.040), A(.170, .160, .163), k=.03), ell(A(0, -.030, -.09), A(.140, .13, .09), k=.04), ell(A(0, -.02, .145), A(.128, .150, .125), sub=True, k=.02)]; hy = J['head'][1]
    J['hair_B_1'] = A(0, -.03, -.160) * hs + hc; J['hair_B_2'] = A(0, -.140, -.172) * hs + hc; J['hair_B_t'] = A(0, -.25, -.20) * hs + hc; J['hair_S_1_L'] = A(.178, .00, .02) * hs + hc; J['hair_S_2_L'] = A(.186, -.085, .02) * hs + hc; J['hair_S_t_L'] = A(.22, -.16, .03) * hs + hc
    def hw(P):
        Q = (P - hc) / hs; x, y, z = Q.T; m = sstep(.06, -.06, y); k = sstep(-.05, -.15, y); sd_ = sstep(-.10, -.02, z + .30 * (np.abs(x) - .17)); o = {'head': 1 - m, 'hair_B_1': m * (1 - k) * (1 - sd_), 'hair_B_2': m * k * (1 - sd_)}
        for t, s_ in (('L', x >= 0), ('R', x < 0)): o['hair_S_1_' + t] = m * (1 - k) * sd_ * s_; o['hair_S_2_' + t] = m * k * sd_ * s_
        return o
    parts.append(hair(H, C, dict(cap=capS, locks=Lk), hw, 3600)); parts.append(hair(H, C, dict(locks=[([(.070, .170, .112), (.120, .125, .136), (.168, .045, .122), (.186, -.030, .114), (.232, -.090, .132)], [.018, .030, .032, .022, .003], (A(.6, .1, .8), .62))]), hw, 420, 'streak', C['hair2']))
    V, F, _ = sweep(np.array([A(0, np.cos(a), np.sin(a)) * .026 for a in np.arange(48) / 48 * 2 * np.pi]), .0068, seg=16, up=(1, 0, 0), closed=True); v, f, _ = sweep(np.array([A(0, np.cos(a), np.sin(a)) * .026 for a in np.arange(12) / 12 * 2 * np.pi]), .0068, seg=5, up=(1, 0, 0), closed=True)
    er = lambda p: (p @ euler(0, .35, 0).T + A(-.172, -.082, .004)) * hs + hc; parts.append(Part('earring', er(V), F, 'metal', C['gold'], (.25, 1, 0), one('head'), lowmesh=(er(v), f), cage=.004))
    # --- hat
    HM = euler(-.13, 0, -.12) * hs; ho = A(.004, .128, -.022) * hs + hc; HT = lambda p: np.asarray(p) @ HM.T + ho; HI = lambda P: (P - ho) @ np.linalg.inv(HM).T; J['hat'] = HT(A(0, .02, 0)); J['hat_t'] = HT(A(0, .14, 0))
    CR = Shape([ell(A(0, .085, 0), A(.166, .150, .172), k=.05), ell(A(0, .03, 0), A(.176, .07, .184), k=.05)], .05, lambda P, d_: smax(smin(d_, smax(d_ - .008, np.abs(P[:, 1] - .052) - .016, .005), .003), 0.016 - P[:, 1], .01)); V, F = mesh(CR, .005); r = CR.raw(V); m = (np.abs(V[:, 1] - .052) < .019) & (r > .003); col = np.tile(lin(C['hat']), (len(V), 1)); col[m] = lin(C['cuff'])
    parts.append(Part('hat_crown', HT(V), F, 'felt', col, (.8, 0, 0), one('hat'), tris=700, cage=.01))
    def brim(nu, nv):
        def at(a, t, sd_): c = .5 - .5 * np.cos(3 * a); c = c ** .85; R = .158 + (.205 - .078 * c) * t + .012 * np.sin(np.pi * t) * c; y_ = .012 + t ** 1.6 * (.040 + .245 * c) - .02 * np.sin(np.pi * t) * (1 - c); return A(np.sin(a) * R, y_, np.cos(a) * R * 1.05 - .0) - t ** 4 * .016 * np.exp(-((a - 5.62) / .10) ** 2) * A(np.sin(a), .5, np.cos(a)) + sd_ * .0065 * A(np.sin(a) * -c, 1 - .6 * c, np.cos(a) * -c)
        an = np.arange(nu) / nu * 2 * np.pi; an = an + (0 if nu > 100 else 0); ts = np.linspace(0, 1, nv); o = np.array([at(a, t, 1) for t in ts for a in an] + [at(a, t, -1) for t in ts for a in an]); q = nu * nv; f = []
        for b in range(0, (nv - 1) * nu, nu):
            for j in range(nu): k = (j + 1) % nu; f += [(b + j, b + nu + j, b + nu + k, b + k), (q + b + j, q + b + k, q + b + nu + k, q + b + nu + j)]
        b = (nv - 1) * nu; f += [(b + j, q + b + j, q + b + (j + 1) % nu, b + (j + 1) % nu) for j in range(nu)]; return o, f, np.array([at(a, 1, 0) for a in an])
    V, F, ed = brim(360, 40); v, f, el = brim(66, 7); under = np.r_[np.zeros(len(V) // 2), np.ones(len(V) // 2)]; parts.append(Part('hat_brim', HT(V), F, 'felt', blend(np.tile(lin(C['hat2']), (len(V), 1)), lin(C['hat']), under), (.8, 0, 0), one('hat'), lowmesh=(HT(v), f), cage=.008))
    V, F, _ = sweep(ed, .0115, seg=14, up=(0, 1, 0), closed=True); v, f, _ = sweep(el, .0115, seg=6, up=(0, 1, 0), closed=True); parts.append(Part('hat_trim', HT(V), F, 'metal', C['gold'], (.36, .85, 0), one('hat'), lowmesh=(HT(v), f), cage=.006))
    # --- feather: a proper plume with a curl, three bones
    fp_ = np.array([[.150, .060, -.010], [.196, .185, -.040], [.226, .300, -.110], [.238, .372, -.215], [.236, .372, -.318], [.232, .318, -.372]]); wd = [.010, .034, .056, .060, .046, .010]; upv = np.array([[1, 0, .0]] * 6) + A(0, .1, .1); fsec = lambda k: np.array([(np.cos(a) * .24 + .0, np.sin(a)) for a in np.arange(k) / k * 2 * np.pi])
    upf = np.array([nrm(np.cross(t, A(1, 0, .15))) for t in np.gradient(fp_, axis=0)]); V, F, uv = sweep(fp_, wd, wd, n=220, up=upf, section=fsec(40)); q = spline(np.c_[fp_], 220); j = np.minimum((uv[:, 0] * 219).round().astype(int), 219); rel = V - q[j]; ac = np.sin(uv[:, 1] * 2 * np.pi); ph = uv[:, 0] * 11 - np.abs(ac) * .9; V = q[j] + rel * (1 + .10 * np.abs(ac)[:, None] * np.sin(ph * 2 * np.pi)[:, None]) * 1.
    v, f, u2 = sweep(fp_, wd, wd, n=15, up=upf, section=fsec(8)); fl = np.stack([ph * .10, uv[:, 0] * .05, 0 * ph], 1); col = blend(np.tile(lin(C['feather']), (len(V), 1)), lin(C['feather2']), np.exp(-(ac / .10) ** 2) * .75 + .35 * uv[:, 0] ** 3)
    for i, k in enumerate((0, 1.35, 2.7)): J['feather_%d' % (i + 1)] = HT(spline(fp_, 501)[int(k * 100)])
    J['feather_t'] = HT(fp_[-1]); Fj = [J['feather_1'], J['feather_2'], J['feather_3']]; cen = HT(spline(fp_, 60))
    def fw(P): t = np.linalg.norm(P[:, None] - cen[None], axis=2).argmin(1) / 59 * 5; a_ = sstep(.95, 1.75, t); b_ = sstep(2.3, 3.1, t); c_ = sstep(-.1, .5, t); return {'hat': 1 - c_, 'feather_1': c_ * (1 - a_), 'feather_2': c_ * a_ * (1 - b_), 'feather_3': c_ * a_ * b_}
    parts.append(Part('feather', HT(V), F, 'hair', col, (.62, 0, 1), fw, lowmesh=(HT(v), f), flow=fl, cage=.014, dens=.9)); n = nrm(A(1, .25, .05)); parts.append(stud('cockade', HT(A(.176, .055, -.004)), nrm(HM @ n), .032, C['gold'], one('hat'), .4)); [sole(p) for p in parts if p.name.startswith('boot')]; mirror(J); return J, parts, dict(H=H, name='captain', skin_front=S)

def patch(V, col, c, n, up, w, h, C, mask=1., zmax=.035):
    """A sewn-on patch: colour changed in place, moved points returned. The stitches are uneven on purpose."""
    s_ = nrm(np.cross(up, n)); u_ = np.cross(n, s_); q = V - c; a, b, z = q @ s_, q @ u_, q @ n; b = b + .10 * a; ds = np.maximum(np.abs(a) - w * (1 + .10 * b / h), np.abs(b) - h); ok = (np.abs(z) < zmax) * mask; run = np.where(np.abs(a) / w > np.abs(b) / h, b, a)
    m = sstep(.001, -.001, ds) * ok; st = sstep(.0045, .0030, np.abs(ds + .002)) * 0 + (np.abs(ds) < .0085) * (np.abs(((run + .002 * np.sin(run * 90)) / .0165) % 1 - .5) < .17) * ok; col[:] = blend(blend(col, lin(C['patch']), m), lin(C['thread']), st); return V + n * (.0030 * m + .0022 * st)[:, None]
def march(S, x, y, z=.45):
    """Front surface height of a sculpt at (x, y)."""
    for _ in range(120):
        d = S.raw(A(x, y, z)[None])[0]
        if d < 5e-4: break
        z -= min(d, .02) * .8
    return z
def march_r(S, a, y, r=.5):
    for _ in range(120):
        d = S.tagd(A(np.sin(a) * r, y, np.cos(a) * r - .008)[None], 'torso')[0]
        if d < 5e-4: break
        r -= min(d, .02) * .8
    return r
def stud(name, p, n, r, col, w, h=.55):
    """Domed metal button."""
    n = nrm(n); a1 = nrm(np.cross(A(.1, 1, .2), n)); a2 = np.cross(n, a1)
    def dome(nu, th): v = [p + n * r * h] + [p + n * r * h * np.cos(t) + (a1 * np.cos(b) + a2 * np.sin(b)) * r * np.sin(t) for t in th for b in np.arange(nu) / nu * 2 * np.pi]; return np.array(v), [(0, 1 + j, 1 + (j + 1) % nu) for j in range(nu)] + [(1 + i * nu + j, 1 + i * nu + nu + j, 1 + i * nu + nu + (j + 1) % nu, 1 + i * nu + (j + 1) % nu) for i in range(len(th) - 1) for j in range(nu)]
    V, F = dome(32, np.linspace(.1, 1.7, 14)); return Part(name, V, F, 'metal', col, (.28, 1, 0), w, lowmesh=dome(8, (.75, 1.65)), cage=.003)

# ================================================================== PIP
def pip():
    C = dict(skin='#f0ae82', blush='#ea6a48', lip='#b24a3a', lid='#e09a70', lash='#4a2416', white='#fdfaf0', freckle='#b9592f', hair='#ee5a1c', brow='#6e2a12', boots='#74472e', boots2='#8a5838', boots3='#4b2a1c', pants='#d9781f', stripe='#2c4f74', shirt='#f7efdc', sash='#1f9a92', gold='#e2a03a', scarf='#22a79b', strap='#5a3320', patch='#4b6f8c', thread='#f7ead0')
    J = dict(hips=A(0, .585, -.004), spine=A(0, .665, -.004), chest=A(0, .775, 0), neck=A(0, .925, .008), head=A(0, .985, .018), clavicle_L=A(.03, .895, 0), upper_arm_L=A(.118, .880, 0), thigh_L=A(.066, .560, 0), shin_L=A(.092, .315, .014), foot_L=A(.108, .084, -.010), toe_L=A(.122, .03, .075), toe_t_L=A(.131, .03, .148))
    J['forearm_L'] = J['upper_arm_L'] + nrm(A(.70, -.70, -.06)) * .205; J['hand_L'] = J['forearm_L'] + nrm(A(.69, -.70, .16)) * .195; J['carry'] = A(0, .78, .30); parts = []; H = (1.22, A(0, 1.170, .050)); hs, hc = H
    e, w, s = J['forearm_L'], J['hand_L'], J['upper_arm_L']; c1 = s + (e - s) * .80; pr = [ell(A(0, .800, .000), A(.112, .135, .088), k=.06, tag='torso'), ell(A(0, .675, -.002), A(.098, .13, .080), k=.06, tag='torso'), cap(A(-.095, .872, 0), A(.095, .872, 0), .046, k=.04, tag='torso'), cap(A(0, .88, .003), J['neck'], .058, .046, k=.04, tag='torso')]
    for m, t in ((A(1, 1, 1), 'arm_L'), (MX, 'arm_R')): pr.append(path([s * m, (s + c1) / 2 * m, c1 * m], [.050, .047, .050], k=.04, tag=t))
    ux = nrm(e - s)
    def shirt(P, d):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; Q = np.c_[x, y, z]; t = (Q - s) @ ux; L_ = (c1 - s) @ ux; far = np.linalg.norm(Q - s - t[:, None] * ux, axis=1); arm = (x > .115)
        d = d + .0030 * np.sin(t * 125 + z * 30) * np.exp(-((t - .05) / .035) ** 2) * sstep(.09, .13, x); d = d + .0030 * np.sin(y * 135 + np.sin(P[:, 0] * 30 + 1) * 1.6) * np.exp(-((y - .728) / .030) ** 2) * (x < .13)
        d = np.where(arm, smax(d, t - L_, .006), d); roll = np.where(arm, smax(np.abs(far - .0505) - .0095, np.abs(t - L_ + .010) - .021, .007), .05); d = smin(d, roll, .003)
        sa = np.maximum(np.abs(y - .652 - .003 * np.sin(P[:, 0] * 24)) - .031, x - .15); body = smin(d, smax(d - .014 - .0035 * np.sin(y * 330 + 1.8 * np.sin(P[:, 0] * 20 + z * 9)), sa, .009), .003); body = smin(body, smax(smax(d - .008, .618 - y, .008), y - .66, .01), .004); return smax(body, .612 - y, .006)
    S = Shape(pr, .05, shirt); V, F = mesh(S, .0036); r = S.raw(V); y = V[:, 1]; Q = np.abs(V[:, 0]); QQ = np.c_[Q, V[:, 1:]]; t = (QQ - s) @ ux; far = np.linalg.norm(QQ - s - t[:, None] * ux, axis=1); dl = S.tagd(QQ, 'arm_L'); dt = S.tagd(V, 'torso'); arm = dl < dt; per = .050
    st = np.where(arm, np.abs(((t + .012) / per) % 1 - .5), np.abs(((y - .655) / per) % 1 - .5)); col = blend(np.tile(lin(C['shirt']), (len(V), 1)), lin(C['stripe']), sstep(.19, .26, st)); roll = arm & (far > .0520) & (t > (c1 - s) @ ux - .034); col[roll] = lin(C['shirt']); pro = np.tile(A(.8, 0, 0), (len(V), 1)); m = (np.abs(y - .652) < .037) & (r > .004) & ~arm; col[m] = lin(C['sash']); pro[m, 0] = .6
    parts.append(Part('shirt', V, F, 'cloth', col, pro, torso_w(J, S, .035), tris=5000, cage=.009, dens=1.05)); belt_w = lambda P: spine_w(J, P[:, 1] * 0 + .652)
    zc = march(S, 0, .652); B = Shape([box(A(0, .652, zc + .006), A(.043, .038, .010), .009, k=.004), box(A(0, .652, zc + .012), A(.026, .022, .05), .006, sub=True, k=.006), box(A(.006, .652, zc + .009), A(.026, .0045, .006), .004, k=.004)], .004); V, F = mesh(B, .002); parts.append(Part('buckle', V, F, 'metal', C['gold'], (.3, 1, 0), belt_w, tris=400, cage=.004, dens=1.2))
    # bare forearms run into the hands
    a0 = s + (e - s) * .55; Ar = Shape([path([a0, e, e + (w - e) * .35, w, w + (w - e) * .12], [.034, .0345, .0365, .0335, .021], k=.01), ell(e + A(0, 0, -.018), A(.024, .022, .022), k=.02)], .01); V, F = mesh(Ar, .0032); col = blush(np.tile(lin(C['skin']), (len(V), 1)), .7 * np.exp(-(((V - e - A(0, 0, -.03)) ** 2).sum(1)) / .025 ** 2), C); p = Part('arm_L', V, F, 'skin', col, (.5, 0, 0), lambda P: arm_w(J, P), tris=660, cage=.006, dens=1.1); parts += [p, p.flip()]
    parts += hand(J, C, 1.10, 1900, stub=-.014); parts += boots(J, C, .90, 1600, .285); tr = trousers(J, C, A(.100, .088, .084), (.066, .058, .052), 1300); k_ = J['shin_L']; tr[0].V = patch(tr[0].V, tr[0].col, k_ + A(.006, .010, .055), nrm(A(.15, .05, 1)), nrm(A(-.1, 1, 0)), .036, .042, C); parts += tr
    bw_ = nrm(w - e); Bd = Shape([cap(w - bw_ * .055, w + bw_ * .030, .037, .040, k=.01)], .01, lambda P, d_: smax(d_ - .0026 * np.sin(((P - w) @ bw_ + .2 * (P - w) @ J['palm_u']) * 420), np.abs((P - w) @ bw_ + .010) - .034, .004)); V, F = mesh(Bd, .0028); q = Part('wrap_L', V, F, 'cloth', '#efe2c4', (.9, 0, 0), lambda P: {'hand_L': sstep(-.012, .012, (P - w) @ bw_), 'forearm_twist_L': 1 - sstep(-.012, .012, (P - w) @ bw_)}, tris=420, cage=.005); parts.append(q.flip())
    cord = lambda nu, seg, t: sweep(np.array([w + bw_ * (t + .0022 * np.sin(a * 2)) + (np.cross(bw_, J['palm_u']) * np.cos(a) + J['palm_u'] * np.sin(a)) * .0385 for a in np.arange(nu) / nu * 2 * np.pi]), .0052, seg=seg, up=bw_, closed=True)[:2]
    for i, t in enumerate((-.022, -.012)): V, F = cord(96, 14, t); parts.append(Part('cord%d_L' % i, V, F, 'leather', C['strap'] if i else C['scarf'], (.7, 0, 0), lambda P: {'hand_L': .4 + 0 * P[:, 0], 'forearm_twist_L': .6 + 0 * P[:, 0]}, lowmesh=cord(20, 6, t), cage=.004))
    n = J['neck']; o = n - A(0, 1.015, -.005); ring = (np.array([[.060, 1.018, .030], [.030, 1.0, .070], [-.026, .998, .071], [-.060, 1.018, .030], [-.054, 1.040, -.030], [0, 1.046, -.054], [.054, 1.040, -.030]]) + o); q = lambda x, y, z: A(x, y, z) + o + A(0, 0, .0)
    K = [path(np.r_[ring, ring[:1]], [.025] * 8, k=.012), ell(q(.012, .985, .084), A(.023, .021, .018), k=.01), path([q(.016, .980, .086), q(.050, .925, .098), q(.052, .855, .088)], [.017, .030, .010], flat=(A(0, .1, 1), .45), k=.01), path([q(.010, .980, .086), q(-.006, .940, .100), q(-.012, .885, .100)], [.016, .025, .008], flat=(A(0, .1, 1), .45), k=.01)]
    sy = o[1]; S3 = Shape(K, .012, lambda P, d_: d_ + .0028 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 3 + P[:, 1] * 230) * sstep(.97 + sy, 1.0 + sy, P[:, 1])); V, F = mesh(S3, .0034)
    def sw(P): a = sstep(.985 + sy, .955 + sy, P[:, 1]) * (P[:, 2] > .04); nn = .5 * (1 - a); return {'scarf': a, 'neck': nn, 'chest': 1 - a - nn}
    J['scarf'] = q(.012, .975, .085); J['scarf_t'] = q(.03, .88, .10); parts.append(Part('scarf', V, F, 'cloth', C['scarf'], (.75, 0, 0), sw, tris=1000, cage=.006))
    ears = []
    for g in (1, -1): ears += [ell(A(.176 * g, .010, -.018), A(.050, .062, .017), (0, -.55 * g, -.18 * g), k=.016), ell(A(.186 * g, .012, .000), A(.031, .042, .013), (0, -.55 * g, -.18 * g), sub=True, k=.010)]
    sp = dict(nk=.040, ex=.0615, ey=.040, ez=.100, R=.0590, ea=.17, ir=.50, pu=.26, iris='#4fae3e', tw=.029, tg=.5, tris=6200, lashw=.8, bw=[.0065, .0105, .0110, .0085, .003],
              shape=[ell(A(0, .055, -.020), A(.145, .152, .150)), ell(A(0, -.066, .026), A(.104, .108, .104)), ell(A(.066, -.045, .086), A(.045, .042, .043)), ell(A(-.066, -.045, .086), A(.045, .042, .043)), cap(A(.012, -.166, .084), A(-.012, -.166, .084), .031, k=.05), path([A(0, .018, .135), A(0, .002, .165), A(0, .004, .192)], [.012, .016, .022], k=.02), ell(A(0, .006, .200), A(.026, .024, .024), k=.012), ell(A(.019, -.002, .178), A(.013, .012, .016), k=.01), ell(A(-.019, -.002, .178), A(.013, .012, .016), k=.01)] + ears,
              mouth=dict(x=-.004, w=.060, y=-.092, smile=.014, skew=-.10, up=.003, open=.034, teeth=.020, lip=.0045, gap=.0042, gapx=.0, lipc=.45), blush=[((.078, -.040, .12), (.042, .034, .06), .9), ((-.078, -.040, .12), (.042, .034, .06), .9), ((0, .006, .215), (.03, .028, .03), .9), ((.19, .01, 0), (.05, .06, .05), .8), ((-.19, .01, 0), (.05, .06, .05), .8)],
              freckles=[(x * g, y, r) for g in (1, -1) for x, y, r in ((.098, -.026, .0065), (.074, -.040, .0060), (.108, -.050, .0058), (.056, -.026, .0052), (.090, -.060, .0050))], eyeL=dict(up=.76, lo=.80, tilt=.20), eyeR=dict(up=.84, lo=.80, tilt=.16),
              browL=[(.026, .116, .122), (.046, .119, .115), (.070, .113, .107), (.094, .099, .096), (.112, .083, .088)], browR=[(.024, .125, .118), (.046, .130, .110), (.070, .124, .102), (.094, .109, .092), (.112, .092, .083)])
    parts += face(J, C, H, sp)
    Lk = [([(0, .19, .03), (.024, .295, .050), (.066, .390, .085)], [.052, .046, .004]), ([(.07, .175, .0), (.140, .270, .020), (.215, .305, .075)], [.052, .044, .004]), ([(-.05, .185, .02), (-.092, .300, .035), (-.085, .400, .080)], [.054, .048, .004]), ([(-.10, .150, -.03), (-.195, .235, -.035), (-.290, .240, .005)], [.054, .044, .004]), ([(.11, .125, -.05), (.215, .180, -.080), (.300, .150, -.085)], [.054, .043, .004]),
          ([(.01, .17, -.09), (.018, .300, -.155), (.055, .350, -.250)], [.056, .050, .004]), ([(-.05, .14, -.11), (-.120, .220, -.190), (-.150, .260, -.290)], [.054, .046, .004]), ([(.05, .06, -.13), (.075, .070, -.235), (.115, .130, -.310)], [.058, .046, .004]), ([(-.04, .02, -.14), (-.065, -.010, -.225), (-.095, .025, -.300)], [.056, .044, .004]), ([(0, -.03, -.13), (.01, -.090, -.185), (.03, -.110, -.250)], [.050, .040, .004]),
          ([(.128, .075, .040), (.158, .000, .058), (.160, -.070, .080)], [.034, .036, .004]), ([(-.128, .075, .040), (-.158, .000, .058), (-.164, -.075, .080)], [.034, .036, .004]), ([(.108, .040, -.08), (.150, -.040, -.085), (.170, -.105, -.075)], [.044, .040, .004]), ([(-.108, .040, -.08), (-.150, -.040, -.085), (-.175, -.100, -.075)], [.044, .040, .004]),
          ([(.02, .185, .090), (.050, .178, .124), (.092, .152, .138)], [.020, .018, .003]), ([(-.01, .188, .090), (-.044, .184, .124), (-.086, .164, .134)], [.020, .018, .003])]
    capS = [ell(A(0, .080, -.035), A(.156, .144, .155), k=.03), ell(A(0, .0, -.08), A(.128, .12, .088), k=.04), ell(A(0, -.005, .140), A(.126, .170, .118), sub=True, k=.015)]
    J['hair_T_1'] = A(-.01, .20, .0) * hs + hc; J['hair_T_t'] = A(0, .37, .05) * hs + hc; J['hair_B_1'] = A(0, .10, -.150) * hs + hc; J['hair_B_t'] = A(0, .16, -.28) * hs + hc; J['hair_S_1_L'] = A(.14, .15, -.03) * hs + hc; J['hair_S_t_L'] = A(.27, .22, -.03) * hs + hc
    def hw(P):
        Q = (P - hc) / hs; R_ = np.linalg.norm((Q - A(0, .05, -.02)) / A(1, 1.02, 1.05), axis=1); m = sstep(.165, .255, R_); d_ = nrm_rows(Q - A(0, .05, -.02)); T_ = np.stack([np.maximum(d_ @ nrm(A(0, 1, .15)), 0) ** 3, np.maximum(d_ @ nrm(A(0, .2, -1)), 0) ** 3, np.maximum(d_[:, 0], 0) ** 3, np.maximum(-d_[:, 0], 0) ** 3], 1) + 1e-6; T_ /= T_.sum(1)[:, None]
        return {'head': 1 - m, 'hair_T_1': m * T_[:, 0], 'hair_B_1': m * T_[:, 1], 'hair_S_1_L': m * T_[:, 2], 'hair_S_1_R': m * T_[:, 3]}
    parts.append(hair(H, C, dict(cap=capS, locks=Lk), hw, 4200)); Hd = lambda p: np.asarray(p) * hs + hc
    # goggles pushed up on the forehead
    gz = []; ring_ = np.array([A(np.sin(a) * .162, 0, np.cos(a) * .178 - .014) for a in np.arange(96) / 96 * 2 * np.pi]); tl = euler(-.36, 0, 0); ring_ = ring_ @ tl.T + A(0, .152, -.012); V, F, _ = sweep(ring_, .016, .0055, seg=14, up=ring_ - A(0, .15, -.02), closed=True); v, f, _ = sweep(ring_[::4], .016, .0055, seg=6, up=ring_[::4] - A(0, .15, -.02), closed=True); parts.append(Part('strap', Hd(V), F, 'leather', C['strap'], (.6, 0, 0), one('head'), lowmesh=(Hd(v), f), cage=.006))
    for g in (1, -1):
        c = A(.056 * g, .216, .166); M = euler(-.50, g * .30, 0); n = M @ A(0, 0, 1); a1, a2 = M @ A(1, 0, 0), M @ A(0, 1, 0); circ = lambda k, r_: np.array([c + (a1 * np.cos(a) + a2 * np.sin(a)) * r_ for a in np.arange(k) / k * 2 * np.pi])
        V, F, _ = sweep(circ(64, .046), .0165, .0165, seg=16, up=n, closed=True); v, f, _ = sweep(circ(16, .046), .0165, .0165, seg=6, up=n, closed=True); parts.append(Part('rim%d' % g, Hd(V), F, 'metal', C['gold'], (.32, 1, 0), one('head'), lowmesh=(Hd(v), f), cage=.004))
        def lens(nu, k): v = [c + n * .016] + [c + n * .016 * (1 - (r_ / .046) ** 2) + (a1 * np.cos(a) + a2 * np.sin(a)) * r_ for r_ in np.linspace(0, .046, k + 1)[1:] for a in np.arange(nu) / nu * 2 * np.pi]; return np.array(v), [(0, 1 + j, 1 + (j + 1) % nu) for j in range(nu)] + [(1 + i * nu + j, 1 + i * nu + nu + j, 1 + i * nu + nu + (j + 1) % nu, 1 + i * nu + (j + 1) % nu) for i in range(k - 1) for j in range(nu)]
        V, F = lens(48, 16); v, f = lens(16, 2); up = (V - c) @ a2 / .046; sd = (V - c) @ a1 / .046; k = sstep(.12, .06, np.abs(up * .8 + sd * .6 - .25)) * .7; parts.append(Part('lens%d' % g, Hd(V), F, 'plain', blend(lin('#3aa7a5')[None] * (1 + .9 * np.clip(up, -.6, 1))[:, None], lin('#ffffff'), np.maximum(k, (g < 0) * crack(sd, up))), (.08, 0, 0), one('head'), lowmesh=(Hd(v), f), cage=.004))
    V, F, _ = sweep(np.array([(-.012, .228, .183), (0, .231, .188), (.012, .228, .183)]), .010, seg=12, n=14); v, f, _ = sweep(np.array([(-.012, .228, .183), (0, .231, .188), (.012, .228, .183)]), .010, seg=6); parts.append(Part('bridge', Hd(V), F, 'metal', C['gold'], (.32, 1, 0), one('head'), lowmesh=(Hd(v), f), cage=.004)); [sole(p) for p in parts if p.name.startswith('boot')]; mirror(J); return J, parts, dict(H=H, name='pip')
def sole(p): p.V = p.V - A(0, p.V[:, 1].min() - .0005, 0)      # soles exactly on the deck
def crack(x, y): return np.clip(sum(sstep(.05, .02, np.abs((x - .15) * np.sin(a) - (y + .1) * np.cos(a) + .03 * np.sin(9 * x + a))) * (((x - .15) * np.cos(a) + (y + .1) * np.sin(a)) > -.02) for a in (.4, 1.9, 3.3, 4.6)), 0, 1)
def nrm_rows(v): return v / np.maximum(np.linalg.norm(v, axis=1), 1e-9)[:, None]

from crew import oda, doc      # Oda Finch and Doc Tansy
