"""Wren kneeling at the edge of the raft: with the oar, with a bare hand, and waiting. The edge is 0.33 m ahead of the origin, the deck is y = 0.
Written for the bow on the character's left (starboard side); the _r clips are the mirror image. In here x = towards the bow, y = up, z = out over the water.
The oar hangs from the carry bone: its own origin sits on the bone and its axes follow the bone's turn, as with anything carried in both arms."""
import numpy as np
from sdf import A, nrm
import rig
from rig import E, MXM, axis, D2R
K = 1.12             # size of the hands
LOW, TOP = -.40, -.95      # where the two hands hold the oar, along its length
SH = A(0, .06, 0)    # the shaft's height above the oar's origin

def kneel(S, c, kc, h0, sit, gap=.125):
    """Both knees stay where they are on the deck; the hips swing over them. Sets pos and the feet."""
    J = S.J; D = E(c['hips']); a = h0 * D2R; f = A(np.sin(a), 0, np.cos(a)); lf = A(np.cos(a), 0, -np.sin(a)); l1 = np.linalg.norm(J['shin_L'] - J['thigh_L']); l2 = np.linalg.norm(J['foot_L'] - J['shin_L']); kn = {s: A(kc[0], .072, kc[1]) + lf * gap * m for s, m in (('L', 1), ('R', -1))}
    hp = lambda p, s: J['hips'] + p + D @ (J['thigh_' + s] - J['hips']); mid = (kn['L'] + kn['R']) / 2; res = lambda p: A(np.linalg.norm(hp(p, 'L') - kn['L']) - l1, np.linalg.norm(hp(p, 'R') - kn['R']) - l1, ((hp(p, 'L') + hp(p, 'R')) / 2 - mid) @ f + sit); p = mid - J['hips'] + A(0, .22, 0) - f * sit
    for _ in range(25):
        r = res(p); Jc = np.stack([(res(p + d) - r) / 1e-5 for d in np.eye(3) * 1e-5], 1); p = p - np.linalg.solve(Jc, r)
    c['pos'] = p; pt = 108.      # shins laid over the raft's side beam (0.156 m high, ending 0.27 m from the edge), knees on the logs outside it
    for s, m in (('L', np.eye(3)), ('R', MXM)):
        an = kn[s] + nrm(-f * .20 + A(0, .130, 0)) * l2; y = h0 if s == 'L' else -h0; Rf = axis(A(0, 1, 0), y * D2R) @ axis(A(1, 0, 0), pt * D2R); q = m @ an - Rf @ (J['foot_L'] - J['toe_L']); q[1] -= J['toe_L'][1]; c['foot' + s] = q; c['fyaw' + s] = y; c['pitch' + s] = pt; c['toe' + s] = -20.; c['kneew' + s] = m @ kn[s]

def hold(S, c, s, pt, up, r=.040):
    """A hand closed round a bar: fingers across it in line with the forearm, thumb towards `up`."""
    m = np.eye(3) if s == 'L' else MXM; P = S.pose(c); q, u = m @ pt, nrm(m @ up); d = q - m @ P['forearm_' + s][1]; d = nrm(d - u * (d @ u)); n = np.cross(d, u); c['handw' + s] = q - d * .070 * K - n * (.019 * K + r); c['face' + s] = np.r_[d, n]; c['inworld' + s] = 1.; c['orient' + s] = 1.

def oar(c, S):
    """low: where the lower hand is; way: (turn towards the bow, angle up from straight down)."""
    t, q = c['way'] * D2R; d = A(np.sin(q) * np.sin(t), -np.cos(q), np.sin(q) * np.cos(t)); u = nrm(np.cross(A(0, 1, 0), d)); u = np.cross(d, u); R = np.stack([np.cross(u, d), u, d], 1); lo = c['low']; hi = lo + d * (TOP - LOW)
    for _ in range(3): hold(S, c, 'R', lo, -d); hold(S, c, 'L', hi, -d)
    Dc, pc = S.pose(c)['chest']; c['carry'] = Dc.T @ (lo - R @ (SH + A(0, 0, LOW)) - pc) - (S.J['carry'] - S.J['chest']); c['carrym'] = (Dc.T @ R).ravel()

def mirror(p):
    o = {}
    for k, v in p.items():
        k = k[:-1] + {'L': 'R', 'R': 'L'}[k[-1]] if k[-1] in 'LR' else k; v = np.array(v, float) if np.ndim(v) else v
        if k in ('pos', 'carry'): v = v * A(-1, 1, 1)
        elif k in ('hips', 'spine', 'chest', 'neck', 'head', 'hat'): v = v * A(1, -1, -1)
        elif k == 'look': v = v * A(-1, 1)
        elif k == 'carrym': v = (MXM @ v.reshape(3, 3) @ MXM).ravel()
        o[k] = v
    return o

def hook(kc, h0, flip, gear, gap=.125):
    def go(S, poses):
        for i, c in enumerate(poses):
            kneel(S, c, kc, h0, c['sit'], gap)
            if gear: oar(c, S)
            if flip: poses[i] = mirror(c)
    return go

def add(C, Clip, w, blinks, plus):
    n = 36; both = lambda name, *a, hk, **k: [C.append(Clip(name + e, *a, hook=hook(hk[0], hk[1], f, *hk[2:]), **k)) for e, f in (('_l', False), ('_r', True))]
    # Reaches from the knees, sets the blade, and sits back on it. The arms only finish what the hips began.
    both('paddle', n, True, hk=((.0, .185), 42, True), soft=.8, note='blade in at 0, deepest at 11, out at 22 (62%), forward again by 36',
        low={0: (.27, .37, 0.440), 3: (.255, .30, 0.450), 11: (.08, .27, 0.460), 18: (-.10, .355, 0.370), 23: (-.13, .43, 0.350), 28: (.05, .48, 0.400), 33: (.23, .44, 0.430)}, way={0: (33, 62), 3: (28, 51), 11: (2, 47), 19: (-26, 53), 23: (-32, 65), 28: (-4, 78), 33: (28, 71)},
        sit={0: -.045, 4: -.02, 12: .10, 21: .145, 27: .10, 34: -.04}, hips={0: (24, 52, 4), 4: (25, 51, 5), 12: (14, 42, 0), 21: (0, 30, -4), 27: (6, 38, -2), 34: (22, 51, 3)}, spine={0: (12, 9, 2), 4: (15, 8, 4), 12: (12, 0, 2), 21: (0, -7, -3), 28: (4, -1, -2), 34: (11, 8, 1)}, chest={0: (8, 16, 2), 4: (12, 15, 5), 12: (10, 0, 2), 20: (-3, -13, -4), 24: (-5, -13, -4), 30: (2, 4, -1)},
        neck={0: (-10, 2, 0), 4: (-12, 2, 0), 12: (-10, 10, 0), 21: (2, 22, 2), 29: (-4, 12, 0)}, head={0: (-20, -2, -3), 4: (-26, 0, -6), 12: (-16, 8, -2), 21: (2, 24, 4), 29: (-8, 10, 0)}, elbow={0: (.8, -.5, -.3), 12: (.9, -.4, -.6), 22: (.9, -.3, -.9)}, curl=.86, thumb=.75, shrugR={0: -4, 4: -8, 12: 2, 22: 9, 30: 6}, shrugL={0: 8, 4: 12, 12: 6, 22: 0, 30: 6}, reachR={0: 16, 4: 14, 14: 0, 22: -8, 30: 6}, reachL={0: -4, 12: 6, 22: 12, 30: 4},
        jaw={0: -5, 5: -7, 19: -2, 23: 5, 29: 0}, smile={0: -.2, 6: -.55, 22: -.1}, brow={0: .1, 6: -.5, 22: .1}, browa=-3, squint={0: .2, 7: .65, 22: .1}, look={0: (2, -8), 8: (8, 0), 22: (6, 0)}, blink=blinks(n, 24), hat={0: (2, 0, 1), 5: (-3, 0, 0), 14: (0, 0, -1), 23: (3, 0, 0), 30: (0, 0, 0)}, hatup=0.)
    # No oar: flat out over the edge, one hand on the logs, the other hauling the sea past. Undignified and she knows it.
    pl = {0: (.30, -.04, .57), 3: (.27, -.16, .55), 11: (.06, -.20, .55), 18: (-.14, -.15, .53), 22: (-.20, -.03, .51), 27: (-.06, .07, .56), 32: (.21, .05, .59)}
    pl = {k: tuple(A(-1, 1, 1) * v) for k, v in pl.items()}; neg = lambda d: {k: (-v[0], *v[1:3], -v[3], *v[4:]) for k, v in d.items()}      # the right hand's numbers count outwards
    both('paddle_hands', n, True, hk=((-.04, .225), 14, False), soft=.8, note='hand in at 1, deepest at 11, out at 22, forward again by 36; the other hand stays on the deck edge',
        sit={0: .03, 11: .06, 21: .085, 29: .05}, hips={0: (78, 16, -8), 4: (84, 15, -10), 12: (86, 10, -2), 19: (80, 4, 3), 23: (73, 5, 1), 29: (70, 11, -4)}, spine={0: (21, 6, -5), 4: (25, 7, -7), 12: (26, 6, 0), 19: (23, 3, 5), 23: (16, 0, 2), 29: (14, 0, -3)}, chest={0: (10, 12, -5), 4: (15, 16, -7), 12: (16, 15, 0), 19: (13, 8, 7), 23: (6, -3, 4), 29: (4, 0, -3)}, neck={0: (-28, 8, 0), 12: (-36, 8, 0), 21: (-28, 12, 0)}, head={0: (-36, 8, 4), 4: (-44, 4, 8), 12: (-46, 8, 4), 21: (-32, 20, 0), 29: (-30, 16, 2)},
        inworld=1., orient=1., handwR=pl, faceR=neg({0: (-.1, -.55, .6, .55, -.7, -.1), 3: (-.1, -.9, .3, .95, -.1, 0), 11: (0, -1, .15, 1, 0, 0), 19: (.35, -.9, .15, .9, .35, 0), 22: (.45, -.75, .3, .8, .5, 0), 28: (.0, -.35, .9, .2, -.95, -.1), 33: (-.1, -.35, .8, .3, -.85, -.1)}), handwL=A(.165, .050, .25), faceL=A(.45, -.12, .9, .0, -1, .0), elbowR={0: (.9, .2, -.6), 12: (.9, .5, -.6), 22: (.7, .7, -.8)}, elbowL=A(1, .15, -.5), curlR={0: .12, 11: .16, 24: .3}, curlL=.10, spreadL=.5, spreadR=-.1, thumb=.25, shrugR={0: -4, 4: -14, 12: -14, 22: 4, 29: 2}, shrugL={0: 8, 12: 16, 24: 6}, reachR={0: 12, 11: 2, 21: -8, 29: 4},
        jaw={0: -5, 6: -7, 20: 2, 25: 7, 31: 0}, smile={0: -.3, 8: -.65, 24: -.2}, brow={0: .2, 7: -.45, 22: .3}, browa=-6, squint={0: .3, 7: .8, 22: .2}, look={0: (4, 4), 22: (8, 6)}, blink=blinks(n, 24), hat={0: (2, 0, 0), 6: (-3, 0, 2), 23: (4, 0, 0)}, hatup={0: 0, 12: .004, 24: 0})
    n = 90; calm = dict(jaw=-5, smileL=.15, smileR=0., brow=0., browa=-2., blink=blinks(n, 22, 61, 66))
    # Waiting with the oar out of the water, letting it drip.
    both('kneel', n, True, hk=((.0, .185), 42, True), soft=.8, note='waits, oar across her knees and clear of the water', low=plus((.10, .405, .40), w(n, (.006, .006, 0), .1, 1)), way=plus((4, 78), w(n, (2, 1.2), .2, 1)), sit=w(n, .008, 0, 1, .15), hips=plus((3, 38, 0), w(n, (1, 1, 1), 0, 1)), spine=plus((3, 0, 0), w(n, (1.6, 0, 1), .1, 1)), chest=plus((1, 0, 0), w(n, (2, 1, 1), .15, 1)), neck={0: (-2, 8, 0), 48: (-2, 8, 0), 58: (0, -6, 0), 76: (0, -6, 0), 88: (-2, 8, 0)}, head={0: (-4, 18, 2), 46: (-5, 20, 2), 57: (2, -14, -3), 75: (3, -16, -3), 87: (-4, 17, 2)}, elbow=A(.9, -.5, -.6), curl=.84, thumb=.7, shrug=w(n, 1.2, .1, 1, 1), look={0: (4, 2), 45: (4, 2), 51: (-14, -6), 75: (-12, -8), 82: (6, 0)}, hat=w(n, (.8, 0, .6), .2, 1), **calm)
    # Waiting with nothing in her hands: they find her knees.
    C.append(Clip('kneel', n, True, hook=hook((0, .215), 0, False, False, .150), soft=.8, note='waits, hands on her knees; faces straight out', sit=w(n, .006, 0, 1, .175), hips=plus((2, 0, 0), w(n, (1, 1, 1), 0, 1)), spine=plus((5, 0, 0), w(n, (1.6, 0, 1), .1, 1)), chest=plus((2, 0, 0), w(n, (2, 1, 1), .15, 1)), neck={0: (-2, 6, 0), 48: (-2, 6, 0), 58: (0, -8, 0), 76: (0, -8, 0), 88: (-2, 6, 0)}, head={0: (-4, 14, 2), 46: (-5, 16, 2), 57: (0, -18, -3), 75: (0, -20, -3), 87: (-4, 13, 2)}, inworld=1., orient=1., handwL=A(.165, .245, .130), handwR=A(.165, .245, .130), faceL=A(-.12, -.45, 1, .12, -1, -.45), faceR=A(-.12, -.45, 1, .12, -1, -.45), elbow=A(1, -.1, -.5), curl=.30, thumb=.2, shrug=w(n, 1.2, .1, 1, 2), look={0: (4, 2), 45: (4, 2), 51: (-14, -2), 75: (-12, -4), 82: (6, 0)}, hat=w(n, (.8, 0, .6), .2, 1), **calm))
