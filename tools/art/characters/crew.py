"""Bosun Oda Finch and Doc Hobb Tansy. Each function returns (joints, parts, info), like the two in cast.py.
Oda: wide, square, everything she needs hangs on her. Doc: a tall thin question mark in a neat coat, holding his instrument roll."""
import numpy as np
from sdf import *
from kit import lin
from parts import *
from cast import mirror, patch, march, march_r, stud, sole

def rod(name, a, b, r, kind, col, prop, w, rb=None, tris=70, k=.004):
    S = Shape([cap(a, b, r, rb)], k); V, F = mesh(S, max(r * .22, .0018)); return Part(name, V, F, kind, col, prop, w, tris=tris, cage=.004)
def soften(F, col, it=2):
    """Take the saw teeth off painted edges: average each point's colour with its neighbours."""
    F = [np.asarray(f) for f in F]; E_ = np.concatenate([np.stack([f, np.roll(f, -1)], 1) for f in F]); E_ = np.r_[E_, E_[:, ::-1]]; n = np.bincount(E_[:, 0], minlength=len(col)).clip(1)[:, None]
    for _ in range(it): col = col * .4 + .6 * np.stack([np.bincount(E_[:, 0], col[E_[:, 1], k], len(col)) for k in range(3)], 1) / n
    return col
def ring(c, n, r, rr, nu, seg, el=1.):
    """Closed ring round axis n."""
    n = nrm(n); a = nrm(np.cross(A(.13, 1, .21), n)); b = np.cross(n, a); p = np.array([c + (a * np.cos(t) + b * np.sin(t) * el) * r for t in np.arange(nu) / nu * 2 * np.pi]); return sweep(p, rr, seg=seg, up=n, closed=True)[:2]
def arms(J, s, u, l1, l2): J['upper_arm_L'] = s; J['forearm_L'] = s + nrm(A(.70, -.70, -.06)) * l1; J['hand_L'] = J['forearm_L'] + nrm(A(.69, -.70, .16)) * l2
def chest_w(J): return lambda P: spine_w(J, P[:, 1])

# ================================================================== ODA
def oda():
    C = dict(skin='#743922', blush='#93392a', lip='#5a2520', lid='#643120', lash='#160c0a', white='#fbf4e6', hair='#33211c', brow='#1f1310', boots='#4a2e22', boots2='#5c3a2a', boots3='#30201a', pants='#4d5870', shirt='#ecd08c', apron='#8c4326', apron2='#a05330', belt='#3d2519', gold='#e6a83c', braid='#a2452a', wood='#c98d4a', wood2='#8a5a30', iron='#8f949c',
             patch='#ecd9a8', thread='#f1dfb4', cord='#d9bf8a', pencil='#d8a02c')
    J = dict(hips=A(0, .63, -.005), spine=A(0, .745, -.008), chest=A(0, .895, -.010), neck=A(0, 1.140, -.004), head=A(0, 1.205, .008), clavicle_L=A(.05, 1.105, -.006), thigh_L=A(.112, .60, 0), shin_L=A(.130, .335, .012), foot_L=A(.140, .092, -.012), toe_L=A(.156, .032, .084), toe_t_L=A(.166, .032, .165), leg_r=(.178, .160), brow_z=-.002, cloth_floor=.060)
    arms(J, A(.262, 1.082, -.010), None, .245, .235); J['carry'] = A(0, .92, .40); parts = []; H = (1.19, A(0, 1.392, .030)); hs, hc = H; e, w, s = J['forearm_L'], J['hand_L'], J['upper_arm_L']; c1 = s + (e - s) * .82; ux = nrm(e - s)
    pr = [ell(A(0, .965, -.014), A(.252, .180, .160), k=.08, tag='torso'), ell(A(0, .800, .004), A(.222, .165, .172), k=.08, tag='torso'), cap(A(-.208, 1.075, -.014), A(.208, 1.075, -.014), .098, k=.06, tag='torso'), cap(A(0, 1.09, -.012), J['neck'] + A(0, .01, 0), .105, .084, k=.06, tag='torso')]
    for m, t in ((A(1, 1, 1), 'arm_L'), (MX, 'arm_R')): pr.append(path([s * m, (s + c1) / 2 * m, c1 * m], [.108, .104, .098], k=.06, tag=t))
    yb, by = 1.075, .745; bib = lambda y: np.interp(y, [.70, .80, .95, yb], [.215, .205, .160, .125])
    def shirt(P, d, layers=False):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; Q = np.c_[x, y, z]; t = (Q - s) @ ux; L_ = (c1 - s) @ ux; far = np.linalg.norm(Q - s - t[:, None] * ux, axis=1); arm = (x > .235) & (t > .02)
        d = d + .0045 * np.sin(t * 95 + z * 24) * np.exp(-((t - .06) / .045) ** 2) * sstep(.18, .25, x) + .0035 * np.sin(y * 100 + np.sin(P[:, 0] * 20 + 1) * 1.6) * np.exp(-((y - .845) / .045) ** 2) * (x < .24) * (z < .05)
        d = np.where(arm, smax(d, t - L_, .008), d); roll = np.where(arm, smax(np.abs(far - .1005) - .0140, np.abs(t - L_ + .012) - .030, .010), .05); d = smin(d, roll, .004)
        # collar: a soft open band
        # apron bib and straps are part of the same skin, so nothing pokes through when she bends
        f = sstep(.0, .03, z); ap = smax(smax(d - .013, x - bib(y), .010), np.maximum(y - yb, .02 - z), .010)
        u = np.clip((1.12 - y) / .36, 0, 1); sb = np.where(z > .0, np.abs(x - .105 - .02 * sstep(1.05, 1.16, y)) - .019, np.abs(x - np.abs(.125 - .25 * u)) - .019); st = smax(smax(d - .010, sb, .006), np.maximum(by - y, np.where(z > 0, yb - .03 - y, -1)), .005); st = np.where(x < .18, st, .05)
        pk = smax(np.maximum(np.abs(P[:, 0] + .010 - .05 * (y - .90)) - .088, np.abs(y - .900 - .012 * np.cos(P[:, 0] * 30)) - .052), .03 - z, .004); ap = smin(ap, smax(d - .021, pk, .006), .004)
        if layers: return ap, st, d
        d2 = smin(smin(d, ap, .003), st, .003)
        sa = np.maximum(np.abs(y - by - .004 * np.sin(P[:, 0] * 9)) - .031, x - .27); return smax(smin(d2, smax(d - .024, sa, .008), .003), .713 - y, .006)
    S = Shape(pr, .06, shirt); V, F = mesh(S, .0038); r = S.raw(V); x, y, z = np.abs(V[:, 0]), V[:, 1], V[:, 2]; col = np.tile(lin(C['shirt']), (len(V), 1)); pro = np.tile(A(.8, 0, 0), (len(V), 1)); u = np.clip((1.12 - y) / .36, 0, 1)
    la, ls, l0 = shirt(V, r, True); m = (la < .0022) & (la < l0 - .002); m2 = (ls < .0022) & (ls < l0 - .002) & (y > by); col[m] = lin(C['apron']); col[m2 & ~m] = lin(C['belt']); pro[m | m2, 0] = .55
    pk = np.maximum(np.abs(V[:, 0] + .010 - .05 * (y - .90)) - .088, np.abs(y - .900 - .012 * np.cos(V[:, 0] * 30)) - .052); col = blend(col, lin(C['apron2']), sstep(.002, -.002, pk) * m * (r > .0155)); stc = (np.abs(pk + .010) < .0022) * ((V[:, 0] * 62 + y * 62) % 1 < .6) * m; col = blend(col, lin(C['thread']), stc * .8)
    m = (np.abs(y - by) < .036) & (x < .27) & (r > .017); col[m] = lin(C['belt']); pro[m, 0] = .45; col *= (1 + .10 * sstep(.8, 1.1, y) - .05)[:, None]
    col = soften(F, col, 1); tw = torso_w(J, S, .055); parts.append(Part('shirt', V, F, 'cloth', col, pro, tw, tris=5600, cage=.012, dens=1.05)); belt_w = lambda P: spine_w(J, P[:, 1] * 0 + by); cw = chest_w(J)
    zc = march(S, 0, by); B = Shape([box(A(0, by, zc + .005), A(.050, .042, .011), .012, k=.004), box(A(0, by, zc + .012), A(.030, .024, .05), .007, sub=True, k=.006), box(A(.006, by, zc + .010), A(.030, .005, .006), .004, k=.004)], .004); V, F = mesh(B, .0024); parts.append(Part('buckle', V, F, 'metal', C['iron'], (.36, 1, 0), belt_w, tris=380, cage=.004))
    for sg in (1, -1): p = A(.108 * sg, yb - .026, 0); p[2] = march(S, p[0], p[1]); n = S.grad(p[None])[0]; parts.append(stud('stud0_%s' % 'LR'[sg < 0], p, n, .015, C['gold'], cw))
    # collar standing open
    cp = np.array([[.052, 1.112, .098], [.100, 1.150, .066], [.108, 1.172, .000], [.074, 1.182, -.066], [0, 1.184, -.092]]); cp = np.r_[cp, cp[-2::-1] * MX]; up = np.array([[.3, .6, .7], [.7, .7, .3], [.8, .7, 0], [.5, .7, -.6], [0, .7, -.8]]); up = np.r_[up, up[-2::-1] * MX]; fs = lambda k: np.array([(np.sign(np.cos(a)) * abs(np.cos(a)) ** .8, np.sign(np.sin(a)) * abs(np.sin(a)) ** .7) for a in np.arange(k) / k * 2 * np.pi]); fo = lambda n, sg: sweep(cp, [.030, .040, .036, .034, .034, .034, .036, .040, .030], [.009] * 9, n=n, up=up, section=sg)
    V, F, _ = fo(120, fs(40)); v, f, _ = fo(21, fs(8)); parts.append(Part('collar', V, F, 'cloth', C['shirt'], (.8, 0, 0), lambda P: {'chest': .75 + 0 * P[:, 0], 'neck': .25 * sstep(1.10, 1.18, P[:, 1])}, lowmesh=(v, f), cage=.006))
    # --- lower apron: one stiff leather panel over the thighs
    y0, y1, wd = .735, .305, 1.12; ra = [march_r(S, a, y0, .6) - .010 for a in np.linspace(0, wd, 20)]; r0 = lambda a: np.interp(np.abs(a), np.linspace(0, wd, 20), ra)
    def panel(nu, nv):
        ts, ks = np.linspace(0, 1, nv), np.linspace(-1, 1, nu)
        def at(t, k, off): a = wd * k * (1 - .10 * t); R = r0(a) + .055 * t + .026 * sstep(0, .16, t) + off + .010 * t * np.sin(a * 5 + .8); hem = y1 + .085 * abs(k) ** 4 + .008 * np.sin(k * 5); return A(np.sin(a) * R, y0 + (hem - y0) * t, np.cos(a) * R - .008)
        v = np.array([at(t, k, 0.) for t in ts for k in ks] + [at(t, k, -.012) for t in ts for k in ks]); N_ = nu * nv; f = []
        for a_ in range(nv - 1):
            for b_ in range(nu - 1): q = a_ * nu + b_; f += [(q, q + nu, q + nu + 1, q + 1), (N_ + q, N_ + q + 1, N_ + q + nu + 1, N_ + q + nu)]
        for b_ in range(nu - 1): q = (nv - 1) * nu + b_; f.append((q, N_ + q, N_ + q + 1, q + 1))
        for a_ in range(nv - 1): q = a_ * nu; f.append((q, N_ + q, N_ + q + nu, q + nu)); q += nu - 1; f.append((q, q + nu, N_ + q + nu, N_ + q))
        return v, f, np.tile(np.repeat(ts, nu), 2), np.tile(np.tile(ks, nv), 2), np.r_[np.zeros(N_), np.ones(N_)]
    for i, yy in enumerate((.715, .530, .310)): t = (y0 - yy) / (y0 - y1); a = .50; R = r0(a) + .055 * t + .020; J['coat_F_%s_L' % (i + 1 if i < 2 else 't')] = A(np.sin(a) * R, yy, np.cos(a) * R - .008)
    def aw(P): t = (y0 - P[:, 1]) / (y0 - y1); a_ = sstep(.02, .16, t); b_ = sstep(.34, .64, t); l = sstep(-.10, .10, P[:, 0]); o = {'hips': 1 - a_}; [o.update({'coat_F_1_' + q: k * a_ * (1 - b_), 'coat_F_2_' + q: k * a_ * b_}) for q, k in (('L', l), ('R', 1 - l))]; return o
    V, F, T_, K_, IN = panel(220, 120); v, f, *_ = panel(25, 9); col = np.tile(lin(C['apron']), (len(V), 1)); col = blend(col, lin('#5e2c1a'), IN * .8); edge = np.minimum((1 - np.abs(K_)) * 16, (1 - T_) * 14); col = blend(col, lin(C['thread']), (np.abs(edge - .75) < .11) * ((K_ * 34 + T_ * 26) % 1 < .6) * (1 - IN) * .8); col *= (1 + .14 * np.exp(-((np.abs(K_) - .45) / .2) ** 2 - ((T_ - .45) / .3) ** 2) - .10 * T_)[:, None]     # rubbed pale where she kneels
    an = np.arctan2(V[:, 0], V[:, 2] + .008); outn = np.c_[np.sin(an), 0 * T_, np.cos(an)]; V = V + outn * (.0035 * sstep(1.0, .8, edge) * (1 - IN))[:, None]; pc = np.argmin((K_ + .42) ** 2 + (T_ - .52) ** 2 + IN * 9); V = patch(V, col, V[pc], outn[pc], nrm(A(.15, 1, 0)), .040, .046, dict(C, patch='#6e3520'), 1 - IN); parts.append(Part('apron', V, F, 'leather', col, (.55, 0, 0), aw, lowmesh=(v, f), cage=.012))
    # --- what she carries: chisels and pegs in the bib pocket, mallet and cord on the belt, pencil behind the ear
    zp = march(S, 0, .955) + .002
    for i, (px, h, rr, c, ti) in enumerate(((-.070, .050, .0135, 'wood', -.10), (-.030, .066, .0135, 'wood2', .06), (.030, .030, .010, 'wood', .14), (.052, .036, .010, 'wood', .02))): a = A(px, .925, zp - .004); parts.append(rod('peg%d' % i, a, a + A(ti * h * 1.4, .03 + h, .008), rr, 'leather', C[c], (.5, 0, 0), cw, rr * .86, 90))
    an = 2.25; o = A(np.sin(-an), 0, np.cos(an)); R = march_r(S, an, by) + .038; q = o * R + A(0, by - .010, -.008); t_ = nrm(np.cross(A(0, 1, 0), o)); dn = nrm(A(0, -1, 0) + o * .10 + t_ * .10); M = np.stack([t_, -dn, np.cross(t_, -dn)], 1)
    ML = Shape([box(q + A(0, .058, 0) + o * .012, A(.082, .048, .044), .014, M, tag='head', k=.004), cap(q + A(0, .05, 0), q + dn * .235, .0145, .0175, tag='shaft', k=.004)], .004); V, F = mesh(ML, .0030); hd = ML.tagd(V, 'head') < ML.tagd(V, 'shaft'); col = np.where(hd[:, None], lin(C['wood2']), lin(C['wood'])); lx = (V - q) @ t_; col = blend(col, lin(C['belt']), hd * (np.abs(np.abs(lx) - .055) < .010) * .9); hips = one('hips'); parts.append(Part('mallet', V, F, 'leather', col, (.55, 0, 0), hips, tris=460, cage=.005))
    LP = Shape([box(q + dn * .012 - o * .012, A(.030, .030, .032), .012, M)], .004); V, F = mesh(LP, .003); parts.append(Part('loop', V, F, 'leather', C['belt'], (.5, 0, 0), hips, tris=120, cage=.004))
    an = 1.75; o = A(np.sin(an), 0, np.cos(an)); R = march_r(S, an, by) + .026; q = o * R + A(0, by - .062, -.008)
    for i, (ra_, dx) in enumerate(((.062, 0), (.054, .013), (.066, -.013))): V, F = ring(q + o * dx, o + A(0, .06 * i, .05 * i), ra_, .0095, 60, 10, 1.15); parts.append(Part('cord%d' % i, V, F, 'cloth', C['cord'], (.8, 0, 0), hips, lowmesh=ring(q + o * dx, o + A(0, .06 * i, .05 * i), ra_, .0095, 14, 5, 1.15), cage=.004))
    # --- bare forearms
    a0 = s + (e - s) * .70; Ar = Shape([path([a0, e, e + (w - e) * .32, w, w + (w - e) * .10], [.066, .076, .088, .058, .036], k=.01), ell(e + A(0, 0, -.034), A(.046, .044, .044), k=.03)], .01); V, F = mesh(Ar, .004); parts += (lambda p: [p, p.flip()])(Part('arm_L', V, F, 'skin', blush(np.tile(lin(C['skin']), (len(V), 1)), .6 * np.exp(-(((V - e - A(0, 0, -.06)) ** 2).sum(1)) / .035 ** 2), C), (.45, 0, 0), lambda P: arm_w(J, P), tris=760, cage=.007, dens=1.1))
    parts += hand(J, C, 1.52, 1900, stub=-.012); bw = nrm(w - e); Bd = Shape([cap(w - bw * .040, w + bw * .014, .062, .061, k=.01)], .01, lambda P, d_: smax(d_ - .003 * np.sin(((P - w) @ bw + .2 * (P - w) @ J['palm_u']) * 330), np.abs((P - w) @ bw + .012) - .026, .005)); V, F = mesh(Bd, .0034); q = Part('wrap_L', V, F, 'cloth', '#c9b48a', (.9, 0, 0), lambda P: {'hand_L': sstep(-.014, .014, (P - w) @ bw), 'forearm_twist_L': 1 - sstep(-.014, .014, (P - w) @ bw)}, tris=380, cage=.005); parts += [q, q.flip()]
    parts += boots(J, C, 1.14, 1700, .315); parts += trousers(J, C, A(.174, .112, .134), (.096, .092, .090), 1400)
    # --- head: square, level, calm
    sp = dict(nk=.062, ex=.068, ey=.030, ez=.108, R=.0500, ea=.16, ir=.62, pu=.30, iris='#8a5426', tw=.0235, tg=.5, tris=6200, lashw=1., bw=[.006, .0165, .0195, .0185, .013, .004],
              shape=[ell(A(0, .050, -.022), A(.160, .158, .155)), ell(A(0, -.055, .022), A(.146, .104, .116)), ell(A(.084, -.040, .080), A(.054, .046, .050)), ell(A(-.084, -.040, .080), A(.054, .046, .050)), cap(A(.036, -.150, .084), A(-.036, -.150, .084), .042, k=.05), cap(A(.118, -.095, .00), A(.075, -.140, .045), .036, k=.05), cap(A(-.118, -.095, .00), A(-.075, -.140, .045), .036, k=.05),
                     path([A(0, .030, .140), A(0, .000, .166), A(0, -.026, .184)], [.018, .024, .030], k=.022), ell(A(0, -.034, .190), A(.038, .029, .029), k=.014), ell(A(.033, -.040, .168), A(.020, .017, .022), k=.012), ell(A(-.033, -.040, .168), A(.020, .017, .022), k=.012),
                     ell(A(.166, -.004, -.012), A(.022, .044, .032), (0, .35, 0), k=.018), ell(A(-.166, -.004, -.012), A(.022, .044, .032), (0, -.35, 0), k=.018), ell(A(.179, -.002, .000), A(.009, .027, .017), (0, .35, 0), sub=True, k=.010), ell(A(-.179, -.002, .000), A(.009, .027, .017), (0, -.35, 0), sub=True, k=.010)],
              mouth=dict(x=.004, w=.052, y=-.114, smile=.003, skew=.09, up=.002, open=.009, teeth=.007, lip=.0080, lipc=.55), blush=[((.088, -.045, .12), (.042, .032, .06), .45), ((-.088, -.045, .12), (.042, .032, .06), .45), ((0, -.034, .21), (.035, .030, .035), .5)],
              eyeL=dict(up=.40, lo=.60, tilt=.05), eyeR=dict(up=.36, lo=.60, tilt=.05), browL=[(.016, .092, .166), (.036, .099, .170), (.070, .104, .162), (.104, .099, .142), (.134, .078, .108)], browR=[(.016, .089, .166), (.036, .094, .170), (.070, .097, .163), (.104, .092, .143), (.134, .072, .109)])
    parts += face(J, C, H, sp); Hd = lambda p: np.asarray(p, float) * hs + hc
    # --- hair pulled up hard into one knot; two wrapped braids left loose at the temples
    capS = [ell(A(0, .068, -.036), A(.170, .158, .166), k=.03), ell(A(0, .0, -.075), A(.150, .120, .105), k=.04), ell(A(0, -.028, .140), A(.146, .166, .128), sub=True, k=.018), ell(A(.175, -.030, .02), A(.045, .072, .075), sub=True, k=.02), ell(A(-.175, -.030, .02), A(.045, .072, .075), sub=True, k=.02)]
    Lk = [([(x_, .172 - abs(x_) * .55, .090 - abs(x_) * .35), (x_ * .80, .208 - abs(x_) * .30, .020), (x_ * .25, .226, -.050)], [.010, .024, .026]) for x_ in (-.115, -.070, -.024, .024, .070, .115)] + [([(x_, .02, -.09), (x_ * .8, .130, -.120), (x_ * .2, .205, -.070)], [.036, .044, .030]) for x_ in (-.13, -.05, .05, .13)] + [([(-.058, .272, -.040), (-.010, .322, -.020), (.050, .310, -.050), (.064, .268, -.080)], [.020, .034, .034, .018]), ([(.058, .262, -.040), (.020, .262, .006), (-.040, .270, -.004), (-.064, .280, -.060)], [.018, .032, .032, .018]), ([(.050, .290, -.100), (.0, .280, -.128), (-.050, .285, -.110)], [.024, .034, .022]), ([(.0, .284, -.060), (.004, .300, -.060)], [.072, .070])]
    parts.append(hair(H, C, dict(cap=capS, locks=Lk), one('head'), 3400)); V, F = ring(Hd(A(0, .240, -.058)), A(0, 1, -.06), .060 * hs, .0150, 80, 14); parts.append(Part('tie', V, F, 'cloth', C['braid'], (.7, 0, 0), one('head'), lowmesh=ring(Hd(A(0, .240, -.058)), A(0, 1, -.06), .060 * hs, .0150, 18, 6), cage=.005))
    for q, p in (('1', (.156, .040, .058)), ('2', (.178, -.075, .066)), ('t', (.184, -.195, .070))): J['hair_S_%s_L' % q] = Hd(p)
    bz = np.linspace(0, 1, 15); bp = spline(np.array([(.146, .085, .058), (.168, .010, .066), (.180, -.080, .068), (.186, -.200, .072)]), 15); br = np.where(np.arange(15) % 2, .0245, .0175) * (1 - .25 * bz); br[-1] = .008
    BS = Shape([path(bp, br, n=113, k=.004)], .004); V, F = mesh(BS, .0032); y_ = V[:, 1]; bi = np.abs(V[:, None] - bp[None]).sum(2).argmin(1); col = np.tile(lin(C['hair']), (len(V), 1)); wrapd = y_ < -.030; col[wrapd] = lin(C['braid']); col[np.abs(y_ + .034) < .008] = lin(C['gold']); col[np.abs(y_ + .168) < .007] = lin(C['gold'])
    def bdw(P): y = (P[:, 1] - hc[1]) / hs; a_ = sstep(.055, -.005, y); b_ = sstep(-.050, -.105, y); return {'head': 1 - a_, 'hair_S_1_L': a_ * (1 - b_), 'hair_S_2_L': a_ * b_}
    p = Part('hairbraid_L', Hd(V), F, 'cloth', col, (.65, 0, 0), bdw, tris=640, cage=.006); parts += [p, p.flip()]
    er = lambda nu, seg: ring(Hd(A(.180, -.076, -.004)), A(1, 0, .3), .036, .0075, nu, seg); V, F = er(48, 12); p = Part('earring_L', V, F, 'metal', C['gold'], (.25, 1, 0), one('head'), lowmesh=er(14, 5), cage=.004); parts += [p, p.flip()]
    a, b = Hd(A(-.176, .050, .095)), Hd(A(-.178, .030, -.085)); parts.append(rod('pencil', a, b, .0095, 'plain', C['pencil'], (.45, 0, 0), one('head'), None, 70)); parts.append(rod('pencil_tip', a, a + nrm(a - b) * .020, .0088, 'plain', '#e9c99a', (.6, 0, 0), one('head'), .002, 50))
    [sole(p) for p in parts if p.name.startswith('boot')]; mirror(J); return J, parts, dict(H=H, name='oda')

# ================================================================== DOC
def doc():
    C = dict(skin='#e6b190', blush='#d86a54', lip='#a8645a', lid='#d69a80', lash='#5a4038', white='#f6f2ea', hair='#eeeae0', brow='#f4f0e6', boots='#2b2a30', boots2='#38363e', boots3='#1c1b20', pants='#3b3a44', coat='#2c4156', cuff='#1d2b3c', vest='#7c2a30', shirt='#f4efe2', gold='#e2a840', hat='#26252d', band='#a92a2e', roll='#8a4f2c', roll2='#5c3220', brass='#dca545', wood='#6b3c22', patch='#3c5670', thread='#c9cfd4')
    J = dict(hips=A(0, .800, -.012), spine=A(0, .905, -.014), chest=A(0, 1.055, -.012), neck=A(0, 1.255, .022), head=A(0, 1.315, .052), clavicle_L=A(.030, 1.215, -.004), thigh_L=A(.070, .775, -.006), shin_L=A(.080, .425, .014), foot_L=A(.088, .086, -.012), toe_L=A(.100, .028, .078), toe_t_L=A(.107, .028, .155), leg_r=(.090, .092), brow_z=-.003, cloth_floor=.055)
    arms(J, A(.142, 1.198, -.006), None, .285, .265); J['carry'] = A(0, 1.0, .33); parts = []; H = (1.14, A(0, 1.480, .108)); hs, hc = H; e, w, s = J['forearm_L'], J['hand_L'], J['upper_arm_L']; c1 = e + (w - e) * .88; yw = .905
    pr = [ell(A(0, 1.105, -.012), A(.132, .150, .102), k=.06, tag='torso'), ell(A(0, .955, -.010), A(.112, .160, .092), k=.06, tag='torso'), cap(A(-.105, 1.192, -.010), A(.105, 1.192, -.010), .054, k=.045, tag='torso'), cap(A(0, 1.195, -.006), J['neck'] + A(0, -.01, 0), .068, .052, k=.05, tag='torso')]
    for m, t in ((A(1, 1, 1), 'arm_L'), (MX, 'arm_R')): pr.append(path([s * m, (s + e) / 2 * m, e * m, (e + c1) / 2 * m, c1 * m], [.058, .052, .049, .050, .050], k=.045, tag=t))
    vw = lambda y: np.interp(y, [.90, .96, 1.05, 1.15, 1.22], [.018, .026, .048, .062, .058]); lap = lambda y: np.interp(y, [.93, .99, 1.05, 1.12, 1.20], [.022, .050, .082, .100, .104]); d_ = nrm(w - e); Lc = (c1 - e) @ d_
    def coat(P, d):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; Q = np.c_[x, y, z]; t = (Q - e) @ nrm(w - s); d = d + np.exp(-(t / .050) ** 2) * sstep(.17, .24, x) * .0036 * np.sin(t * 165 + 2.2 * np.sin(z * 30)); t2 = (Q - s) @ nrm(e - s); d = d + .003 * np.sin(t2 * 115 + z * 28) * np.exp(-((t2 - .045) / .045) ** 2) * sstep(.11, .16, x)
        d = d + .0025 * np.sin(y * 125 + np.sin(P[:, 0] * 26) * 1.6) * np.exp(-((y - .965) / .03) ** 2) + .003 * np.exp(-(P[:, 0] / .004) ** 2) * (z < 0) * sstep(.90, .95, y) * sstep(1.23, 1.2, y)
        V_ = np.maximum(np.maximum(x - vw(y), -(d + .013)), .02 - z); body = smax(d, -V_, .004); lp = smax(smax(d - .011, x - lap(y), .006), np.maximum(vw(y) - .004 - x, .015 - z), .005); h_ = np.clip((x - .100 + .034) / .034, 0, 1); lp = smax(lp, .003 - np.hypot(x - .100 + .034 * (1 - h_), y - 1.128 - .010 * (1 - h_)), .003); body = smin(body, smax(smax(lp, y - 1.215, .01), .925 - y, .006), .004)
        tc = (Q - e) @ d_; far = np.linalg.norm(Q - e - tc[:, None] * d_, axis=1); cu = np.where(x > .22, smax(smax(d - .008, Lc - .062 - tc, .004), tc - Lc, .004), .05); body = smin(body, cu, .003); return smax(body, .868 - y, .006)
    S = Shape(pr, .045, coat); V, F = mesh(S, .0040); r = S.raw(V); x, y, z = np.abs(V[:, 0]), V[:, 1], V[:, 2]; col = np.tile(lin(C['coat']), (len(V), 1)); pro = np.tile(A(.7, 0, 0), (len(V), 1)); f = z > .012; m = f & (x < vw(y) + .002) & (r < -.003); col[m] = lin(C['vest']); pro[m, 0] = .55; m = f & (x < lap(y) + .003) & (x > vw(y) - .007) & (r > .0050) & (y > .925) & (y < 1.215) & ~m; col[m] = lin(C['cuff']); pro[m, 0] = .5
    tc = (np.c_[x, y, z] - e) @ d_; m = (x > .22) & (tc > Lc - .064) & (r > .0045); col[m] = lin(C['cuff']); pro[m, 0] = .5; col *= (1 + .10 * sstep(.95, 1.2, y) - .05)[:, None]; col = soften(F, col); tw = torso_w(J, S, .038); parts.append(Part('coat', V, F, 'cloth', col, pro, tw, tris=5600, cage=.010, dens=1.0)); cw = chest_w(J)
    for i, yy in enumerate((1.115, 1.060, 1.005, .955)): p = A(.0, yy, march(S, 0, yy)); parts.append(stud('button%dL' % i, p, S.grad(p[None])[0], .0085, C['gold'], cw))
    for i, (bx_, yy) in enumerate(((.088, 1.010), (.070, .950))):
        for sg in (1, -1): p = A(bx_ * sg, yy, march(S, bx_ * sg, yy)); parts.append(stud('bcoat%d%s' % (i, 'LR'[sg < 0]), p, S.grad(p[None])[0], .0125, C['gold'], cw))
    ch = lambda n, seg: sweep(np.array([(x_, 1.020 - .040 * (1 - (x_ / .052) ** 2), march(S, x_ * .8, 1.0) + .008) for x_ in np.linspace(-.052, .052, 7)]), .0042, n=n, seg=seg)[:2]; V, F = ch(60, 10); parts.append(Part('chain', V, F, 'metal', C['gold'], (.25, 1, 0), cw, lowmesh=ch(13, 4), cage=.003))
    # collar and a tidy cravat
    cp = np.array([[.092, 1.190, .062], [.094, 1.232, .040], [.082, 1.262, -.010], [.048, 1.278, -.048], [0, 1.282, -.060]]); cp = np.r_[cp, cp[-2::-1] * MX]; up = np.array([[.5, .3, .6], [.75, .75, .3], [.8, .8, -.1], [.45, .8, -.6], [0, .8, -.8]]); up = np.r_[up, up[-2::-1] * MX]; fs = lambda k: np.array([(np.sign(np.cos(a)) * abs(np.cos(a)) ** .8, np.sign(np.sin(a)) * abs(np.sin(a)) ** .7) for a in np.arange(k) / k * 2 * np.pi]); fo = lambda n, sg: sweep(cp, [.020, .036, .042, .042, .040, .042, .042, .036, .020], [.0065] * 9, n=n, up=up, section=sg)
    V, F, _ = fo(120, fs(40)); v, f, _ = fo(21, fs(8)); parts.append(Part('collar', V, F, 'cloth', C['cuff'], (.55, 0, 0), lambda P: {'chest': .75 + 0 * P[:, 0], 'neck': .25 * sstep(1.20, 1.28, P[:, 1])}, lowmesh=(v, f), cage=.006))
    n = J['neck']; rg = np.array([[.052, .000, .012], [.026, -.012, .052], [-.026, -.012, .052], [-.052, .000, .012], [-.046, .022, -.030], [0, .026, -.048], [.046, .022, -.030]]) + n; K = [path(np.r_[rg, rg[:1]], [.024] * 8, k=.012), ell(n + A(0, -.026, .064), A(.022, .020, .017), k=.01), path([n + A(0, -.03, .066), n + A(.014, -.072, .074), n + A(.010, -.112, .070)], [.015, .030, .020], flat=(A(0, .1, 1), .45), k=.01)]
    S3 = Shape(K, .012, lambda P, q: q + .0024 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 3 + P[:, 1] * 230)); V, F = mesh(S3, .0034); parts.append(Part('cravat', V, F, 'cloth', C['shirt'], (.7, 0, 0), lambda P: (lambda k: {'neck': k, 'chest': 1 - k})(.5 * sstep(n[1] - .05, n[1], P[:, 1])), tris=800, cage=.006))
    # --- long skirts of the coat, pressed, vent at the back
    y0, y1 = .895, .430; cs = [('F', .70), ('S', 1.62), ('B', 2.72)]; ra = [march_r(S, a, y0) + .001 for a in np.linspace(0, np.pi, 40)]; r0 = lambda a: np.interp(a, np.linspace(0, np.pi, 40), ra); fl_ = lambda a, t: (.075 + .030 * np.sin(a) ** 2 + .015 * (a > 2)) * t ** 1.1 + .014 * sstep(0, .15, t)
    def tail(nu, nv):
        gap = lambda t: .30 + .16 * t; end = lambda t: np.pi + .08 - .11 * sstep(.35, 1, t); ts, ks = np.linspace(0, 1, nv), np.linspace(0, 1, nu)
        def at(t, k, off): a = gap(t) + (end(t) - gap(t)) * k; R = r0(min(a, np.pi)) + fl_(a, t) + off + t ** .8 * .011 * np.sin(a * 6.5 + 1.1) * sstep(0, .08, k) * sstep(1.03, .95, k); hem = y1 + .010 * np.cos(a * 2); return A(np.sin(a) * R, y0 + (hem - y0) * t, np.cos(a) * R * .95 - .008)
        v = np.array([at(t, k, 0.) for t in ts for k in ks] + [at(t, k, -.010) for t in ts for k in ks]); N_ = nu * nv; f = []
        for a_ in range(nv - 1):
            for b_ in range(nu - 1): q = a_ * nu + b_; f += [(q, q + nu, q + nu + 1, q + 1), (N_ + q, N_ + q + 1, N_ + q + nu + 1, N_ + q + nu)]
        for b_ in range(nu - 1): q = (nv - 1) * nu + b_; f.append((q, N_ + q, N_ + q + 1, q + 1))
        for a_ in range(nv - 1): q = a_ * nu; f.append((q, N_ + q, N_ + q + nu, q + nu)); q += nu - 1; f.append((q, q + nu, N_ + q + nu, N_ + q))
        return v, f, np.tile(np.repeat(ts, nu), 2), np.tile(np.tile(ks, nv), 2), np.r_[np.zeros(N_), np.ones(N_)]
    for n_, a in cs:
        for i, yy in enumerate((.875, .670, .440)): t = (y0 - yy) / (y0 - y1); R = r0(a) + fl_(a, t) + .006; J['coat_%s_%s_L' % (n_, i + 1 if i < 2 else 't')] = A(np.sin(a) * R, yy, np.cos(a) * R * .95 - .008)
    def tw_(P):
        an = np.arctan2(np.abs(P[:, 0]), P[:, 2] + .008); an = np.where(P[:, 0] < 0, 2 * np.pi - an, an); t = (y0 - P[:, 1]) / (y0 - y1); a_ = sstep(.02, .14, t); b_ = sstep(.33, .62, t); o = {'hips': 1 - a_}
        for i, (nm, c) in enumerate(cs): wi = np.interp(an, [c for _, c in cs], np.eye(3)[i]); o['coat_%s_1_L' % nm] = wi * a_ * (1 - b_); o['coat_%s_2_L' % nm] = wi * a_ * b_
        return o
    V, F, T_, K_, IN = tail(210, 130); v, f, *_ = tail(21, 10); col = np.tile(lin(C['coat']), (len(V), 1)); col = blend(col, lin(C['vest']), IN * .85); an = np.arctan2(V[:, 0], V[:, 2] + .008); outn = np.c_[np.sin(an), 0 * T_, np.cos(an)]; pk = np.maximum(np.abs(K_ - .42) - .13, np.abs(T_ - .22) - .045) * .3; edge = np.minimum(np.minimum(K_ * 30, 99), (1 - T_) * 16)
    V = V + outn * ((.005 * sstep(.002, -.002, pk) + .0022 * sstep(1.02, .92, edge)) * (1 - IN))[:, None]; col = blend(col, lin(C['cuff']), sstep(.001, -.001, pk) * (1 - IN)); col = blend(col, lin(C['cuff']), sstep(1.03, .97, edge) * (1 - IN)); col *= (1 - .10 * T_)[:, None]; p = Part('tail_L', V, F, 'cloth', col, (.7, 0, 0), tw_, lowmesh=(v, f), cage=.011); parts += [p, p.flip()]
    ko = np.argmin((K_ - .90) ** 2 + (T_ - .08) ** 2 + IN * 9); b = stud('vent_L', V[ko], outn[ko], .0125, C['gold'], tw_); parts += [b, b.flip()]
    # --- white shirt cuffs, hands, trousers, polished shoes
    sc = Shape([cap(e + d_ * (Lc - .03), e + d_ * (Lc + .020), .044, .043)], .004, lambda P, q: smax(q, np.abs((P - e) @ d_ - Lc + .008) - .027, .006)); V, F = mesh(sc, .003); p = Part('scuff_L', V, F, 'cloth', C['shirt'], (.7, 0, 0), lambda P: {'forearm_twist_L': .8 + 0 * P[:, 0], 'hand_L': .2 + 0 * P[:, 0]}, tris=220, cage=.005); parts += [p, p.flip()]
    parts += hand(J, C, 1.10, 1900, stub=-.012); parts += boots(J, C, .84, 1500, .225); parts += trousers(J, C, A(.094, .090, .070), (.062, .052, .048), 1300, down=.72)
    # --- instrument roll in his left hand, with one probe that comes out
    u, nn, dd = J['palm_u'], J['palm_n'], J['palm_d']; k = 1.10; rr = .044; rc = w + dd * .062 * k + nn * (.019 * k + rr); hl = one('hand_L'); fr = lambda a: rc + u * a
    def rl(P, q): h = (P - rc) @ u; rad = P - rc - h[:, None] * u; an = np.arctan2(rad @ nn, rad @ dd); R = np.linalg.norm(rad, axis=1); sp_ = R - rr - .0035 * (((an / (2 * np.pi)) % 1) - .5) * 2; bd = smax(R - rr - .0055, np.abs(np.abs(h) - .062) - .009, .003); bod = smax(sp_, np.abs(h) - .108, .006); return smin(smax(bod, -(np.abs(((R - .008) % .012) - .006) * 0 + np.maximum(np.maximum(R - .030, .098 - h), -1)), .004), bd, .002)
    RS = Shape([cap(fr(-.11), fr(.11), rr + .004)], .004, rl); V, F = mesh(RS, .0028); h = (V - rc) @ u; R = np.linalg.norm(V - rc - h[:, None] * u, axis=1); col = np.tile(lin(C['roll']), (len(V), 1)); col[(np.abs(np.abs(h) - .062) < .011) & (R > rr - .002)] = lin(C['roll2']); col[(R < .031) & (h > .09)] = lin('#c9a27a'); parts.append(Part('roll', V, F, 'leather', col, (.5, 0, 0), hl, tris=620, cage=.005))
    for i, (a, b, L_, rd, cc, kd) in enumerate(((.018, .006, .150, .0062, 'brass', 'metal'), (-.004, .019, .165, .0070, 'wood', 'leather'), (-.018, -.008, .142, .0058, 'brass', 'metal'))): o = rc + nn * a + dd * b; parts.append(rod('inst%d' % i, o + u * .04, o + u * L_, rd, kd, C[cc], (.3, 1 if kd == 'metal' else 0, 0), hl, tris=80))
    o = rc + nn * .006 - dd * .016; J['tool'] = o + u * .150; T = Shape([cap(o + u * .118, o + u * .190, .0085, .0100, tag='grip', k=.003), cap(o + u * .118, o - u * .010, .0052, .0034, tag='rod', k=.003), ell(o - u * .012, A(.0075, .0075, .0075), tag='rod', k=.004), ell(o + u * .194, A(.0115, .0115, .0115), tag='rod', k=.003)], .003); V, F = mesh(T, .0019); gr = T.tagd(V, 'grip') < T.tagd(V, 'rod'); parts.append(Part('tool', V, F, 'metal', np.where(gr[:, None], lin(C['wood']), lin(C['brass'])), np.where(gr[:, None], A(.45, 0, 0), A(.22, 1, 0)), one('tool'), tris=260, cage=.003)); J['grip'] = o + u * .160
    # --- head: long, kind, tired
    sp = dict(nk=.041, ex=.0565, ey=.030, ez=.098, R=.0470, ea=.17, ir=.60, pu=.27, iris='#6f94ab', tw=.024, tg=.5, tris=6000, lashw=.7, bw=[.006, .015, .018, .017, .011, .003],
              shape=[ell(A(0, .058, -.020), A(.140, .158, .150)), ell(A(0, -.066, .022), A(.100, .112, .104)), ell(A(.068, -.024, .082), A(.044, .036, .042)), ell(A(-.068, -.024, .082), A(.044, .036, .042)), cap(A(.018, -.168, .082), A(-.018, -.168, .082), .032, k=.05),
                     path([A(0, .034, .132), A(0, .004, .166), A(0, -.030, .196)], [.013, .019, .028], k=.02), ell(A(0, -.040, .204), A(.030, .032, .031), k=.012), ell(A(.023, -.044, .176), A(.016, .015, .020), k=.012), ell(A(-.023, -.044, .176), A(.016, .015, .020), k=.012),
                     ell(A(.152, -.012, -.022), A(.020, .056, .036), (0, .45, -.06), k=.016), ell(A(-.152, -.012, -.022), A(.020, .056, .036), (0, -.45, .06), k=.016), ell(A(.164, -.010, -.006), A(.009, .036, .020), (0, .45, -.06), sub=True, k=.010), ell(A(-.164, -.010, -.006), A(.009, .036, .020), (0, -.45, .06), sub=True, k=.010)],
              mouth=dict(x=0., w=.044, y=-.118, smile=-.002, skew=.05, up=.003, open=.018, teeth=.012, lip=.0045, lipc=.5), blush=[((.072, -.030, .12), (.036, .028, .05), .8), ((-.072, -.030, .12), (.036, .028, .05), .8), ((0, -.040, .225), (.032, .032, .032), .95), ((.165, -.01, 0), (.03, .06, .05), .7), ((-.165, -.01, 0), (.03, .06, .05), .7)],
              eyeL=dict(up=.44, lo=.62, tilt=.20), eyeR=dict(up=.50, lo=.62, tilt=.18), browL=[(.022, .086, .147), (.040, .091, .151), (.066, .086, .146), (.094, .070, .128), (.120, .044, .110)], browR=[(.022, .092, .146), (.040, .099, .150), (.066, .095, .145), (.094, .079, .127), (.120, .052, .108)])
    parts += face(J, C, H, sp); Hd = lambda p: np.asarray(p, float) * hs + hc
    # white hair only at the sides and back
    Lk = [([(q * .138, .060, .020), (q * .168, .020, -.006), (q * .176, -.036, .006)], [.028, .032, .004]) for q in (1, -1)] + [([(q * .128, .060, -.055), (q * .172, .010, -.080), (q * .200, -.050, -.082)], [.040, .046, .004]) for q in (1, -1)] + [([(q * .090, .040, -.115), (q * .120, -.040, -.150), (q * .148, -.105, -.168)], [.046, .046, .004]) for q in (1, -1)] + [([(q * .030, .030, -.140), (q * .042, -.060, -.166), (q * .055, -.128, -.190)], [.046, .044, .004]) for q in (1, -1)]
    parts.append(hair(H, C, dict(cap=[ell(A(0, .058, -.050), A(.146, .120, .138), k=.03), ell(A(0, -.02, .150), A(.146, .200, .150), sub=True, k=.02)], locks=Lk), one('head'), 2000))
    ms = [([(q * .004, -.076, .176), (q * .038, -.090, .176), (q * .076, -.128, .150), (q * .104, -.186, .138), (q * .128, -.196, .150)], [.016, .0225, .020, .013, .003]) for q in (1, -1)]
    def mw(P): x = (P[:, 0] - hc[0]) / hs; k = .55 * sstep(.02, .06, np.abs(x)); return {'head': 1 - k, 'mouth_L': k * (x > 0), 'mouth_R': k * (x <= 0)}
    parts.append(hair(H, C, dict(locks=ms), mw, 760, 'beardtache'))
    bl = [([(.0, -.150, .112), (.004, -.215, .140), (-.004, -.290, .132), (.010, -.352, .146)], [.040, .046, .034, .004]), ([(.040, -.140, .100), (.050, -.205, .122), (.040, -.268, .122), (.052, -.312, .138)], [.034, .038, .026, .004]), ([(-.040, -.140, .100), (-.050, -.205, .122), (-.044, -.258, .122), (-.036, -.322, .140)], [.034, .038, .026, .004]), ([(.080, -.095, .060), (.082, -.160, .086), (.072, -.222, .104)], [.028, .032, .004]), ([(-.080, -.095, .060), (-.082, -.160, .086), (-.076, -.216, .104)], [.028, .032, .004])]
    J['beard_1'] = Hd(A(0, -.185, .120)); J['beard_2'] = Hd(A(0, -.262, .130)); J['beard_t'] = Hd(A(0, -.345, .140))
    def bw(P): y = (P[:, 1] - hc[1]) / hs; a_ = sstep(-.165, -.215, y); b_ = sstep(-.235, -.290, y); h = .55 * sstep(-.13, -.09, y); return {'jaw': (1 - a_) * (1 - h), 'head': (1 - a_) * h, 'beard_1': a_ * (1 - b_), 'beard_2': a_ * b_}
    parts.append(hair(H, C, dict(locks=bl), bw, 1500, 'beard'))
    # --- small round spectacles, low on the nose, and he looks over them
    gc = lambda q: A(.0530 * q, .008, .176); gm = lambda q: euler(.10, q * .16, 0) @ A(0, 0, 1); G_ = []
    for q in (1, -1): V, F = ring(gc(q), gm(q), .0390, .0048, 64, 12); G_.append(Part('rim%d' % q, Hd(V), F, 'metal', C['gold'], (.25, 1, 0), one('head'), lowmesh=(lambda z: (Hd(z[0]), z[1]))(ring(gc(q), gm(q), .0390, .0048, 20, 6)), cage=.003))
    for nm, p in (('bridge', [(-.0150, .014, .182), (0, .021, .188), (.0150, .014, .182)]), ('templeL', [(.0900, .012, .168), (.128, .018, .110), (.152, .028, .010), (.156, .010, -.030)]), ('templeR', [(-.0900, .012, .168), (-.128, .018, .110), (-.152, .028, .010), (-.156, .010, -.030)])):
        V, F, _ = sweep(np.array(p), .0040, n=50, seg=10, up=(0, 1, .1)); v, f, _ = sweep(np.array(p), .0040, n=7, seg=5, up=(0, 1, .1)); G_.append(Part(nm, Hd(V), F, 'metal', C['gold'], (.25, 1, 0), one('head'), lowmesh=(Hd(v), f), cage=.003))
    parts += G_
    # --- top hat: brushed every morning, one dent he has stopped noticing
    HM = euler(-.15, 0, .07) * hs; ho = Hd(A(0, .116, -.026)); HT = lambda p: np.asarray(p, float) @ HM.T + ho; J['hat'] = HT(A(0, .02, 0)); J['hat_t'] = HT(A(0, .2, 0)); hh = .325
    def hat(P, q):
        x, y, z = P.T; a = np.arctan2(x, z); R = np.hypot(x, z / 1.05); cr = np.interp(y, [0, .06, .18, hh], [.146, .143, .147, .164]); cr = cr - .013 * np.exp(-((a - 2.2) / .5) ** 2 - ((y - .235) / .05) ** 2); body = smax(smax(R - cr, y - hh, .014), -y, .004); body = smax(body, -np.maximum(R - .128, y - .075), .006); band = smax(np.abs(R - cr - .001) - .0045, np.abs(y - .043) - .026, .004); body = smin(body, band, .002)
        t = np.clip((R - .14) / .085, 0, 1); yb = .006 + t ** 1.7 * (.052 * np.abs(np.sin(a)) ** 1.6 - .012 * np.cos(a) ** 2); br = smax(np.abs(y - yb) - .0065 - .0035 * sstep(.75, 1, t), np.maximum(R - .226, .125 - R), .006); return smin(body, br, .006)
    HS = Shape([ell(A(0, .15, 0), A(.25, .23, .26))], .01, hat); V, F = mesh(HS, .0046); x, y, z = V.T; a = np.arctan2(x, z); R = np.hypot(x, z / 1.05); cr = np.interp(y, [0, .06, .18, hh], [.146, .143, .147, .164]); m = (np.abs(y - .043) < .029) & (R > cr + .0022) & (R < cr + .010); col = np.tile(lin(C['hat']), (len(V), 1)); col[m] = lin(C['band']); col *= (1 + .25 * sstep(.2, .33, y))[:, None]; parts.append(Part('hat_top', HT(V), F, 'felt', soften(F, col), (.6, 0, 0), one('hat'), tris=2300, cage=.008))
    [sole(p) for p in parts if p.name.startswith('boot')]; mirror(J); return J, parts, dict(H=H, name='doc')
