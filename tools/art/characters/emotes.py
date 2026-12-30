"""Wren's emotes. Nothing funny is happening, as far as she is concerned: the body goes all the way and the face stays put.
The two dances are written in beats. Feet are planted in the world and only move in steps; the weight goes over the standing foot before the other one leaves."""
import numpy as np
from sdf import A, nrm
from rig import E, MXM, axis, D2R
sm = lambda u: (lambda u: u * u * u * (u * (6 * u - 15) + 10))(np.clip(u, 0, 1))      # eases with no jerk at either end

def soften(poses, loop, sig, skip=('foot', 'fyaw', 'pitch', 'blink')):
    """Rounds the corners off every channel, so that speed never changes in one frame."""
    if not sig: return
    r = int(np.ceil(sig * 3)); k = np.exp(-.5 * (np.arange(-r, r + 1) / sig) ** 2); k /= k.sum(); n = len(poses) - 1
    for c in list(poses[0]):
        if c.startswith(skip): continue
        a = np.array([np.atleast_1d(p[c]) for p in poses], float)
        i = np.arange(n + 1)[:, None] + np.arange(-r, r + 1)[None]; b = a[i % n] if loop else None
        if not loop:       # reflect about the ends, so the first and last poses stay as written
            lo, hi = a[0], a[-1]; b = np.where((i < 0)[..., None], 2 * lo - a[np.clip(-i, 0, n)], np.where((i > n)[..., None], 2 * hi - a[np.clip(2 * n - i, 0, n)], a[np.clip(i, 0, n)]))
        v = (b * k[None, :, None]).sum(1)
        for p, x in zip(poses, v): p[c] = float(x[0]) if len(x) == 1 else x

# Where the elbow sits for a hand in a given direction from the shoulder. Blending these gives a pole that never flips over.
POLE = [(nrm(A(*d)), nrm(A(*p))) for d, p in (((.1, .95, .2), (1, -.1, .1)), ((1, 0, 0), (.1, -1, -.25)), ((.15, -1, .1), (.75, 0, -.7)), ((0, 0, 1), (.65, -.75, 0)), ((-.4, -.2, .9), (.85, -.5, .2)), ((.2, -.7, -.5), (.8, .1, -.7)), ((.7, .6, .1), (.45, -.75, -.1)), ((.5, .7, -.4), (.8, -.45, .3)), ((-.3, .6, .7), (.95, -.25, .3)))]
def elbows(poses, loop, extra=None, sides='LR', sig=1.6):
    """extra(side, frame) adds a leaning of its own, for a wing or a swagger."""
    for f in sides:
        out = []
        for i, p in enumerate(poses):
            d = nrm(np.asarray(p.get('hand' + f, p.get('hand')), float)); e = sum(np.exp(4.5 * d @ q) * (r - d * (r @ d)) for q, r in POLE); e = nrm(e - d * (e @ d))
            if extra: e = e + np.asarray(extra(f, i), float)
            out.append(nrm(e - d * (e @ d)))
        for p, e in zip(poses, out): p['elbow' + f] = e
        if sig: q = [{'elbow' + f: p['elbow' + f]} for p in poses]; soften(q, loop, sig); [p.update(x) for p, x in zip(poses, q)]

class Feet:
    """steps: (foot, leaves, lands, (x, z, yaw) seen from the body's heading at landing, height, heel). x, yaw: + is the captain's left."""
    def __init__(s, n, start, steps, turn=lambda t: 0.): s.n, s.start, s.turn = n, start, turn; s.steps = sorted(steps, key=lambda q: q[1])
    def world(s, p, t): a = s.turn(t) * D2R; return np.array([p[0] * np.cos(a) + p[1] * np.sin(a), -p[0] * np.sin(a) + p[1] * np.cos(a), p[2] + s.turn(t)])
    def at(s, f, t):
        p = np.array(s.start[f], float); y = 0.; pt = 0.
        for q in s.steps:
            if q[0] != f: continue
            _, a, b, to, h, heel = q[:6]; to = s.world(to, b)
            if t >= b: p = to; continue
            if t > a - 3 and heel: pt = max(pt, heel * .55 * sm((t - a + 3) / 3) * (1 if t <= a else 0))      # the heel peels off first
            if t > a: u = (t - a) / (b - a); p = p + (to - p) * sm(u); y = h * np.sin(np.pi * u) ** 1.5; pt = heel * (.55 * (1 - sm(u / .85)) + .75 * np.sin(np.pi * min(u / .9, 1)) ** 2)
            break
        return p, y, pt
    def air(s, f, t): return any(q[0] == f and q[1] < t < q[2] for q in s.steps)
    def put(s, poses, amount=.055, lead=4, sig=3.2, loop=True, mid=.5):
        """Fills in the feet, and returns how far the hips lean over the standing foot."""
        n = s.n; tg = np.zeros((n + 1, 2))
        for i in range(n + 1):
            P = {f: s.at(f, i) for f in 'LR'}; l, r = s.air('L', i), s.air('R', i); L, R = P['L'][0], P['R'][0]; k = mid if l == r else (0. if l else 1.); tg[i] = (R + (L - R) * k)[:2]
            for f, m in (('L', 1), ('R', -1)): p, y, pt = P[f]; poses[i]['foot' + f] = A(m * p[0], y, p[1]); poses[i]['fyaw' + f] = m * p[2]; poses[i]['pitch' + f] = pt
        r_ = int(np.ceil(sig * 3)); k = np.exp(-.5 * (np.arange(-r_, r_ + 1) / sig) ** 2); k /= k.sum(); ii = np.arange(n + 1)[:, None] + lead + np.arange(-r_, r_ + 1)[None]; tg = tg[ii % n] if loop else tg[np.clip(ii, 0, n)]; return (tg * k[None, :, None]).sum(1)

def heading(poses, turn):
    for i, p in enumerate(poses):
        a = turn(i); R = E((0, a, 0)); q = np.asarray(p['pos'], float); p['pos'] = R @ q; h = np.array(p['hips'], float); h[1] += a; p['hips'] = h

IDLE = dict(footL=A(.132, 0, .085), footR=A(.128, 0, .045), fyawL=12., fyawR=20., pos=A(-.016, -.006, 0), hips=A(0, 6, 3.5), spine=A(-3, -3, -3), chest=A(-5, -4, -2), neck=A(1, -2, 1), head=A(-5, -6, 4), handL=A(.075, -.285, .075), elbowL=A(1, -.05, -.45), wristL=A(-25, 38, 10), curlL=.75, thumbL=.5, handR=A(.045, -.375, .035), elbowR=A(.7, -.2, -.8), wristR=A(10, 10, 0), curlR=.35, thumbR=.2, shrugL=6., shrugR=0., jaw=-5., smileL=.3, smileR=.05, browL=.15, browR=-.1, browa=2., look=A(0, 0))
DEAD = dict(jaw=-5., smileL=-.05, smileR=-.12, browL=.10, browR=-.10, browa=1.)

def jig(C, Clip, blinks):
    n, q = 360, 15.; B = lambda d: {b * q: v for b, v in d.items()}; T = lambda t: 360. * sm((t / q - 15.7) / 5.2)      # one turn, beats 16 to 21
    # ---- feet
    base = {'L': (.135, .05, 10), 'R': (-.135, .03, -12)}; st = []; s = lambda f, a, b, to, h=.06, heel=20: st.append((f, a * q, b * q, to, h, heel))
    for b in range(6): f = 'LR'[b % 2]; s(f, b + .42, b + .98, base[f], .065, 24)                     # hauling: rocks from foot to foot, each lands on the beat
    s('R', 6.35, 6.9, (-.165, -.075, -30), .06, 26); s('L', 7.4, 7.98, (.130, .06, 10), .05, 22)        # sets the back foot for the big heave
    for i, b in enumerate(range(8, 12)): f = 'RL'[i % 2]; s(f, b + .22, b + .98, base[f], .175, 34)     # stamps, knees high
    for i, b in enumerate(range(12, 15)): f = 'RL'[i % 2]; z = .115 if f == 'R' else .125; s(f, b + .08, b + .48, ((-1 if f == 'R' else 1) * .125, z, (-1 if f == 'R' else 1) * 16), .05, 0); s(f, b + .56, b + .98, base[f], .045, 10)      # dig a foot forward, bring it home
    b0 = 15.75
    for i in range(10): f = 'LR'[i % 2]; s(f, b0 + i * .5 + .06, b0 + i * .5 + .48, (.120 if f == 'L' else -.120, .05, 10 if f == 'L' else -10), .045, 26)
    s('L', 21.55, 22.40, (.175, .05, 14), .30, 40); s('R', 21.50, 22.62, (-.10, .04, -14), .27, 46)       # the leap: both heels meet, out to the left
    s('R', 23.05, 23.55, (-.150, .035, -14), .07, 30); s('L', 23.60, 23.96, base['L'], .04, 16)
    F = Feet(n, base, st, T)
    # ---- body, in beats
    b = np.arange(0, 6.01, .5); pos = {}; hips = {}; spine = {}; chest = {}; head = {}
    for i in range(6):      # hauling: down with the pull, up for the next hold
        m = 1 if i % 2 == 0 else -1; pos[i + .0] = (0, -.030, .030); pos[i + .5] = (0, -.095, -.035); hips[i + .0] = (7, 7 * m, 0); hips[i + .55] = (-3, -9 * m, 3 * m); spine[i + .08] = (7, 5 * m, 0); spine[i + .62] = (-6, -7 * m, 3 * m); chest[i + .13] = (6, 9 * m, -5 * m); chest[i + .68] = (-8, -12 * m, 6 * m); head[i + .2] = (-8, -8 * m, 0); head[i + .75] = (6, 6 * m, 0)
    pos.update({6.: (0, -.03, .03), 6.45: (0, -.012, .055), 7.2: (0, -.150, -.085), 7.55: (0, -.140, -.080), 8.: (0, -.055, 0)}); hips.update({6.: (7, 5, 0), 6.5: (12, 0, 0), 7.2: (-14, -5, 0), 7.6: (-12, -4, 0), 8.05: (0, 0, 0)}); spine.update({6.1: (6, 3, 0), 6.55: (10, 0, 0), 7.28: (-12, -4, 0), 8.1: (-3, 0, 0)}); chest.update({6.12: (6, 5, 0), 6.6: (9, 0, 0), 7.32: (-14, -5, 0), 8.15: (-6, 0, 0)}); head.update({6.6: (-14, 0, 0), 7.4: (16, 4, 0), 8.2: (2, 0, 0)})
    for i in range(4):      # stamps
        m = -1 if i % 2 == 0 else 1; t = 8 + i; pos[t + .15] = (0, -.085, 0); pos[t + .60] = (0, -.012, 0); hips[t + .60] = (-3, 5 * m, -5 * m); hips[t + 1.02] = (4, 0, 0); spine[t + .66] = (-4, -4 * m, 3 * m); spine[t + 1.10] = (5, 0, 0); chest[t + .70] = (-6, -8 * m, 4 * m); chest[t + 1.14] = (6, 0, 0); head[t + .25] = (9, 0, 0); head[t + .78] = (-3, 9 * m, -2 * m)
    for i in range(3):      # tails
        m = -1 if i % 2 == 0 else 1; t = 12 + i; pos[t + .16] = (0, -.040, .02); pos[t + .56] = (0, -.100, -.035); hips[t + .52] = (20, 8 * m, 5 * m); hips[t + .98] = (3, 0, 0); spine[t + .56] = (8, 3 * m, -3 * m); spine[t + 1.04] = (-3, 0, 0); chest[t + .60] = (-12, 6 * m, -4 * m); chest[t + 1.08] = (-4, 0, 0); head[t + .30] = (-2, 4 * m, 0); head[t + .72] = (-8, 16 * m, 4 * m)
    pos.update({15.3: (0, -.055, 0), 16.2: (0, -.018, 0), 18.5: (0, -.014, 0), 20.6: (0, -.022, 0), 21.32: (.02, -.150, -.01), 21.98: (.055, .150, 0), 22.52: (.075, -.115, .0), 22.85: (.075, -.060, .01), 23.4: (.01, -.045, 0), 23.7: (0, -.012, 0)})
    hips.update({15.6: (0, 0, 0), 17: (-5, 0, 2), 18.5: (-5, 0, -2), 20: (-5, 0, 2), 21.3: (14, 0, 0), 21.95: (-3, -8, 13), 22.5: (12, -4, -6), 22.95: (-8, 4, 7), 23.4: (4, 0, -3), 23.75: (0, 0, 0)}); spine.update({15.7: (-4, 0, 0), 18: (-7, 0, 0), 20.2: (-6, 0, 0), 21.35: (13, 0, 0), 21.98: (-6, 4, -8), 22.55: (16, 0, 6), 23.02: (-10, 0, -9), 23.45: (5, 0, 3), 23.8: (0, 0, 0)})
    chest.update({15.75: (-6, 0, 0), 17.4: (-10, 5, 2), 19.4: (-10, -4, -2), 20.6: (-9, 0, 0), 21.4: (12, 0, 0), 22.0: (-10, 6, -8), 22.6: (14, -8, 8), 23.1: (-12, 6, -11), 23.52: (2, 0, 3), 23.85: (0, 4, -2)}); head.update({15.8: (-4, 0, 0), 16.8: (-12, 16, 3), 19: (-12, 18, 3), 20.6: (-8, 4, 0), 21.4: (4, 0, 0), 22.0: (-2, 0, 4), 22.62: (-12, 0, -10), 23.15: (8, 0, 9), 23.5: (-4, 12, 0), 23.9: (-6, -2, 0)})
    # ---- hands
    def haul(o):      # hand over hand: up the rope, take hold, down past the hip, and round the outside again
        d = {}
        for c in (-2, 0, 2, 4): d.update({c + o + .0: (-.095, .185, .300), c + o + .18: (-.100, .165, .285), c + o + .92: (-.010, -.300, .115), c + o + 1.18: (.055, -.290, .085), c + o + 1.62: (.095, -.02, .270)})
        return {k: v for k, v in d.items() if -.1 < k < 6.1}
    HL, HR = haul(0), haul(1); HL.update({6.0: (-.095, .185, .300)}); both = {6.5: (-.105, .245, .285), 6.75: (-.105, .23, .275), 7.3: (-.02, -.270, .12), 7.6: (.0, -.265, .12), 8.1: (-.045, -.09, .185)}; HL.update(both); HR = {k: v for k, v in HR.items() if k < 5.3}; HR.update({5.95: (-.01, -.26, .13), 6.2: (.02, -.02, .25)}); HR.update({k: (v[0], v[1] - .055, v[2]) if k < 7 else v for k, v in both.items()})
    for i in range(4): both_ = (-.045, -.135, .170); HL[8 + i + .15] = HR[8 + i + .15] = both_; HL[8 + i + .64] = HR[8 + i + .64] = (-.040, -.055, .190)
    tails = {}
    for i in range(3): tails[12 + i + .22] = (.02, -.335, -.115); tails[12 + i + .56] = (.215, -.215, -.190); tails[12 + i + .72] = (.215, -.220, -.180)
    HL.update(tails); HR.update(tails); HL.update({15.25: (.06, -.33, -.06), 16.0: (.12, -.24, .13), 16.9: (.205, .035, .235), 18.5: (.265, .055, .190), 20.2: (.215, .015, .235), 21.0: (.14, -.20, .12)}); HR.update({15.25: (.06, -.33, -.06), 15.9: (.09, -.28, .04), 16.5: (.075, -.285, .075), 20.6: (.075, -.285, .075), 21.0: (.09, -.28, .02)})
    HL.update({21.38: (.10, -.33, -.13), 21.98: (.27, .19, .06), 22.35: (.34, .03, .02), 22.66: (.30, -.06, .20), 22.98: (.29, .20, .06), 23.28: (.22, .0, .18), 23.6: (-.055, -.185, .205), 23.82: (-.055, -.235, .195)}); HR.update({21.38: (.10, -.33, -.13), 21.98: (.29, .13, .05), 22.35: (.33, .06, .0), 22.62: (.27, .20, -.02), 22.95: (.31, -.09, .18), 23.28: (.22, -.02, .16), 23.6: (-.055, -.185, .205), 23.82: (-.055, -.235, .195)})
    ek = [0, 7.9, 8.12, 8.62, 9.12, 9.62, 10.12, 10.62, 11.12, 11.62, 12.2, 24]; ev = [(0, 0, 0), (0, 0, 0)] + [(.0, -.8, 0), (.2, 1.6, 0)] * 4 + [(0, 0, 0)] * 2; from clips import pchip; ea = pchip([k * q for k in ek], ev, np.arange(n + 1.), None)
    wind = lambda i: (lambda b: (0, 0, 0) if not any(0 < b - (12 + k + .34) < .42 for k in range(3)) else (0, 1.6, -5.5))((i % n) / q)
    look = B({0: (0, -4), 7.5: (0, 2), 8: (0, 0), 12.2: (-10, -2), 13.2: (10, -2), 14.2: (-10, -2), 15.5: (0, 0), 17: (6, 0), 20.5: (6, 0), 21.3: (0, -4), 22.5: (0, -14), 23.1: (0, -4), 23.45: (20, 0), 23.8: (0, 0)})
    c = Clip('emote_rope', n, True, wind=wind, soft=.75, note='120 beats a minute, 15 frames a beat, 24 beats; hauling 0-8, stamps 8-12, tails 12-15, turn 16-21, heel-kick 21-24', pos=B(pos), hips=B(hips), spine=B(spine), chest=B(chest), neck=B({0: (0, 0, 0), 7.3: (6, 0, 0), 8.3: (0, 0, 0), 12.5: (-4, 0, 0), 15: (0, 0, 0), 18: (-4, 0, 0), 21.3: (6, 0, 0), 22.6: (-6, 0, 0), 23.4: (0, 0, 0)}), head=B(head), handL=B(HL), handR=B(HR),
        wrist=B({0: (0, 10, 0), 8: (0, 0, 0), 12.2: (-20, -20, 0), 12.6: (0, 30, 0), 13.2: (-20, -20, 0), 13.6: (0, 30, 0), 14.2: (-20, -20, 0), 14.6: (0, 30, 0), 15.5: (0, 0, 0), 21: (0, 0, 0), 22: (0, -20, 0), 23: (0, -10, 0), 23.7: (-30, 15, 0)}), curlL=B({0: .85, 11.8: .9, 12.2: .55, 15: .5, 16.8: .02, 20.4: .02, 21.2: .8, 21.9: .0, 23.1: .0, 23.5: .7}), curlR=B({0: .85, 11.8: .9, 12.2: .55, 15: .5, 16.2: .75, 21.2: .8, 21.9: .0, 23.1: .0, 23.5: .7}), thumb=B({0: .7, 12: .6, 16.8: .1, 20.4: .1, 21.2: .7, 21.9: -.1, 23.1: -.1, 23.5: .6}), spread=B({0: 0, 21.4: 0, 21.9: 1, 23.1: 1, 23.5: 0}),
        shrug=B({0: 8, 6.6: 14, 7.3: 0, 8.12: 0, 8.62: 16, 9.12: 0, 9.62: 16, 10.12: 0, 10.62: 16, 11.12: 0, 11.62: 16, 12.2: 2, 16: 0, 21.3: 0, 22: 20, 23: 14, 23.5: 2}), hat=B({0: (0, 0, 0), 6.6: (3, 0, 0), 7.45: (-5, 0, 0), 8.3: (0, 0, 0), 21.4: (4, 0, 0), 22.0: (-6, 0, 3), 22.6: (10, 0, -7), 23.15: (5, 0, -7), 23.5: (0, 0, -4), 23.85: (0, 0, 0)}), hatup=B({0: 0, 21.8: 0, 22.25: .040, 22.55: .0, 23: 0}), blink=blinks(n, 45, 118, 190, 246, 341), brow=B({0: 0, 21.8: 0, 22.5: .7, 23.3: .5, 23.6: 0}), browa=1., jaw=B({0: -5, 21.9: -5, 22.5: 1, 23.3: -3, 23.6: -5}), smile=-.08, squint=B({0: .1, 7.2: .7, 8: .1}), look=look)
    soften(c.poses, True, 1.9); elbows(c.poses, True, lambda f, i: ea[i]); d = F.put(c.poses, lead=4, sig=3.4)
    for i, p in enumerate(c.poses):      # over the standing foot, in the body's own heading
        a = -T(i) * D2R; x, z = d[i]; x, z = x * np.cos(a) + z * np.sin(a), -x * np.sin(a) + z * np.cos(a); p['pos'] = np.asarray(p['pos']) + A(x * .55, 0, (z - .04) * .5); p['hips'] = np.asarray(p['hips']) + A(0, 0, -x * 28)
    heading(c.poses, T); C.append(c)

CREW = dict(      # the same dance on other bodies; reach is added to the hand's path, away from the head
    pip=dict(late=-.05, lean=.95, stand=.86, bounce=1.5, sink=-.012, reach=.045, eyes=0., smileL=.75, smileR=.60, jaw=7., browL=.7, browR=.6, browa=-3.),
    oda=dict(late=.05, lean=.80, stand=1.06, bounce=1.2, sink=.010, reach=-.055, low=(.045, -.03, .06), eyes=.25, smileL=.35, smileR=.15, jaw=-5., browL=.05, browR=-.05, browa=0.),
    doc=dict(late=.03, lean=.62, stand=.72, bounce=.7, sink=-.03, reach=-.02, low=(-.02, -.10, .06), passes=(('R', 1), ('R', 3), ('R', 11)), roll=.52, eyes=.2, pose=dict(spine=A(7, 0, 0), chest=A(9, 0, 0), neck=A(6, 0, 0), head=A(-5, 0, 0)), smileL=.35, smileR=.30, jaw=-3., browL=.6, browR=.5, browa=-10.))
def crew(C, Clip, blinks, who): smooth(C, Clip, blinks, **CREW[who])

def smooth(C, Clip, blinks, late=0., lean=1., stand=1., bounce=1., sink=0., reach=0., low=(0, 0, 0), passes=None, roll=None, eyes=.30, pose={}, **face):
    """The Dougie. A heavy, lazy rock from side to side that never stops; everything above follows a little later than what is under it. One lean a beat, to her left on even beats, to her right on odd ones.
    The hand comes from behind the head, elbow first, forward past the ear without touching, then rolls down over the chest and out to the low side as the weight arrives."""
    from clips import pchip
    lowh = A(*low); n, N = 288, 14; q = n / N; t = np.arange(n + 1.) / q - late; pi = np.pi; W = lambda lag: np.cos(pi * (t - lag)); Q = lambda lag: np.sin(pi * (t - lag)); two = lambda lag: np.cos(2 * pi * (t - lag)); four = lambda lag: np.cos(4 * pi * (t - lag))
    near = lambda b: (t - b + N / 2) % N - N / 2; PASS = passes or (('R', 1), ('R', 3), ('L', 6), ('R', 11), ('L', 12)); low = sm((t - 6.8) / 1.) * (1 - sm((t - 9.) / 1.))
    # feet flat and wide: one step out under each lean, the other foot dragged in a little after
    OUT = {'L': (.212 * stand, .060, 22), 'R': (-.212 * stand, .050, -24)}; IN = {'L': (.142 * stand, .064, 20), 'R': (-.142 * stand, .054, -22)}; st = []
    for k in range(-1, N + 1):
        f = 'LR'[k % 2]; st.append((f, (k - .86 + late) * q, (k - .30 + late) * q, OUT[f], .020, 5)); st.append((f, (k + .34 + late) * q, (k + 1.02 + late) * q, IN[f], .006, 9))
    F = Feet(n, {'L': OUT['L'], 'R': IN['R']}, [x for x in st if x[1] >= 0 and x[2] <= n + .5 * q])
    c = Clip('emote_smooth', n, True, soft=.72, note='87.5 beats a minute, 14 leans in 288 frames; a hand rolls past the head on beats 1, 3, 6, 11, 12; both hands low 7-9', spread=.12, **{**dict(jaw=-3., smileL=.32, smileR=.10, browL=.18, browR=.02, browa=2.), **face})
    env = lambda b, a0=-1.40, a1=-.90, b0=.50, b1=1.0: (lambda u: sm((u - a0) / (a1 - a0)) * (1 - sm((u - b0) / (b1 - b0))))(near(b)); key = lambda d, b: pchip(sorted(d), [d[k] for k in sorted(d)], np.clip(near(b), min(d), max(d)), None)
    PATH = {-1.45: (.21, -.24, -.02), -1.08: (.325, .02, -.06), -.72: (.262, .262, -.105), -.44: (.228, .322, .045), -.18: (.165, .235, .215), .06: (.035, .055, .305), .26: (.030, -.125, .290), .56: (.175, -.255, .175), .95: (.17, -.27, .08)}
    PATH = {k: (v[0] + (reach if -1.2 < k < 0 else 0), *v[1:]) for k, v in PATH.items()}
    FACE = {-1.1: (.3, .5, -.3, -.8, .1, .5), -.72: (-.15, .85, .45, -.85, .0, .5), -.44: (-.05, .70, .70, -1, .0, .05), -.18: (-.30, .25, .90, -.80, -.25, -.45), .06: (-.70, -.15, .70, -.40, -.60, -.70), .4: (-.4, -.6, .7, -.4, -.6, -.7)}
    A_ = {f: np.zeros((n + 1, 3)) for f in 'LR'}; or_ = {f: np.zeros(n + 1) for f in 'LR'}; fc = {f: np.tile([-.1, .3, .9, -1, -.1, 0.], (n + 1, 1)) for f in 'LR'}; up = {f: np.zeros(n + 1) for f in 'LR'}; tilt = np.zeros(n + 1); turn = np.zeros(n + 1)
    for f, m in (('L', 1), ('R', -1)):
        k_ = 1 + .55 * low; base = np.stack([.130 + .040 * W(.35) * m * k_, -.262 + .014 * two(.3), .095 + .060 * W(.50) * m * k_], 1) + lowh      # hangs half bent and swings out with the lean
        for g, b in PASS:
            if g != f: continue
            e = env(b); base = base * (1 - e)[:, None] + key(PATH, b) * e[:, None]; or_[f] = np.maximum(or_[f], env(b, -1.10, -.72, .05, .45)); w = env(b, -1.35, -1.0, .5, .9)[:, None]; fc[f] = fc[f] * (1 - w) + key(FACE, b) * w; up[f] = up[f] + env(b, -1.15, -.62, -.30, .25); tilt += env(b, -1.0, -.45, -.10, .55) * m; turn += env(b, -1.0, -.40, .0, .7) * m
        A_[f] = base
    for i, p in enumerate(c.poses):
        L = low[i]; a = (1 + .16 * L) * lean; w0, w1, w2, w3 = W(.02)[i] * a, W(.12)[i] * a, W(.20)[i] * a, W(.32)[i] * a      # hips, waist, chest, head
        p.update(pos=A(.130 * w0 * (stand if lean != 1 else 1), -sink - .088 - .022 * L - (.024 * two(.04)[i] + .014 * four(.04)[i]) * bounce, .004), hips=A(6 + 2.5 * two(.1)[i], 0, -3 * w0), spine=A(-5 + 2.5 * two(.18)[i], 0, -9 * w1), chest=A(-10 - 4 * two(.26)[i], 5 * Q(.24)[i] * a, -10 * w2), neck=A(1, -2 * Q(.26)[i], 3 * w3), head=A(-7 + 3 * two(.36)[i] * (1 + .7 * L), -3 * Q(.34)[i] - 9 * turn[i] + 4 * w3, 4 * w3 + 11 * tilt[i]),
            hat=A(1.5 * two(.5)[i], 0, 2.2 * W(.55)[i]), shrugL=5 - 12 * w2 + 3 * two(.2)[i] + 15 * up['L'][i], shrugR=5 + 12 * w2 + 3 * two(.2)[i] + 15 * up['R'][i], reachL=10 * Q(.30)[i] * a, reachR=-10 * Q(.30)[i] * a, look=A(9 * W(.0)[i] * (1 - .5 * L), -3))
        for f in 'LR': p['hand' + f] = A_[f][i]; p['orient' + f] = .85 * or_[f][i]; p['face' + f] = fc[f][i]; p['curl' + f] = .44 - .20 * or_[f][i]; p['thumb' + f] = .28 - .12 * or_[f][i]; p['wrist' + f] = A(8, 16 + 10 * Q(.6)[i] * (1 if f == 'L' else -1), 0)
        bl = max(eyes, blinks(n, 58, 131, 214)(i)); p['blinkL'] = p['blinkR'] = bl; p['squint'] = .25
        for k_, v_ in pose.items(): p[k_] = p[k_] + v_
        if roll is not None: p['curlL'], p['thumbL'] = roll, .45
    soften(c.poses, True, 1.6); elbows(c.poses, True, lambda f, i: A(.55, .55, -.15) * up[f][i]); F.put(c.poses)
    for i, p in enumerate(c.poses):      # the foot without weight rolls a little onto its ball
        p['pitchL'] += 9 * max(0, -W(.02)[i]) ** 1.5; p['pitchR'] += 9 * max(0, W(.02)[i]) ** 1.5
    C.append(c)

def held(name, n, a, b, loop, way_in=None, way_out=None, feet=None, **kw):
    """In from idle, round and round between a and b, and out to idle again. loop: channels over the lap, keyed from a. way_in / way_out: offsets added on the way."""
    from clips import Clip; from clips import pchip
    P = b - a; t = np.arange(n + 1.); k = sm(t / max(a - 4., 1)) * (1 - sm((t - b - 4) / max(n - b - 4., 1))); start = kw.pop('start', IDLE); ch = {}
    for c in set(IDLE) | set(loop) | set(start):
        v = loop.get(c, 0. if np.ndim(IDLE.get(c, 0.)) == 0 else A(*[0.] * np.size(IDLE[c]))); i0 = start.get(c, IDLE.get(c, 0. if c not in loop else None)); i1 = IDLE.get(c, None)
        if isinstance(v, dict): f = sorted(v); x = pchip(f, [v[q] for q in f], (t - a) % P, P)
        else: x = np.repeat(np.atleast_1d(np.asarray(v, float))[None], n + 1, 0)
        z = lambda q: np.zeros(x.shape[1]) if q is None else np.atleast_1d(np.asarray(q, float))
        base = np.where((t < (a + b) / 2)[:, None], z(i0), z(i1)); y = base + (x - base) * k[:, None]
        for way in (way_in, way_out):
            if way and c in way: q = sorted(way[c]); y = y + pchip(q, [way[c][j] for j in q], np.clip(t, q[0], q[-1]), None)
        ch[c] = y
    c = Clip(name, n, False, **kw); c.region = (a, b); c.poses = [{q: (float(v[i, 0]) if v.shape[1] == 1 else v[i]) for q, v in ch.items()} for i in range(n + 1)]; soften(c.poses, False, 1.4); return c
FL, FR = (.132, .085, 12), (-.128, .045, -20)
def stand(c, steps=(), lead=4, sig=3., lean=.4, turn=None):
    F = Feet(c.n, {'L': FL, 'R': FR}, [x for x in steps], turn or (lambda t: 0.)); d = F.put(c.poses, lead=lead, sig=sig, loop=False)
    for p, q in zip(c.poses, d): p['pos'] = np.asarray(p['pos'], float) + A(q[0] * lean, 0, (q[1] - .065) * .8)
    return F
def once(Clip, name, n, keys, steps=(), idle=IDLE, end=IDLE, sig=1.3, lean=.4, **kw):
    """keys: channels keyed between the first and last frame; both ends are idle."""
    ch = {}
    for c in set(idle) | set(keys) | set(end):
        v = keys.get(c); e0 = idle.get(c, v[min(v)] * 0 if isinstance(v, dict) and np.isscalar(v[min(v)]) else 0.); e1 = end.get(c, e0)
        if isinstance(v, dict): z = lambda e, w: np.zeros(np.size(w)) if np.ndim(e) == 0 and np.size(w) > 1 else e; w0 = v[min(v)]; ch[c] = {0: z(e0, w0), n: z(e1, w0), **v}
        elif v is not None: ch[c] = v
        else: ch[c] = {0: e0, n: e1}
    c = Clip(name, n, False, **kw, **ch); soften(c.poses, False, sig); stand(c, steps, lean=lean); return c

KEEP = ('emote_clap', 'emote_wave') + ('emote_smooth',)      # the rest is finished as far as poses go, never looked at closely, and not exported
def add(C, Clip, blinks, HIP):
    D = []; everything(D, Clip, blinks, HIP); C += [c for c in D if c.name in KEEP]
def everything(C, Clip, blinks, HIP):
    jig(C, Clip, blinks); smooth(C, Clip, blinks); HANG = dict(handR=IDLE['handR'], wristR=IDLE['wristR'], curlR=.35)
    # ---- the high five. One hand up in good faith.
    UP = dict(pos={0: (.005, -.012, .025), 24: (-.008, -.004, .02)}, hips={0: (1, -14, 1), 24: (1, -14, 3)}, spine={0: (-2, -6, -2), 26: (-3, -6, -3)}, chest={0: (-5, -8, -7), 27: (-7, -8, -8)}, neck=(0, 6, 2), head={0: (-6, 18, 5), 16: (-7, 18, 6), 22: (-5, 24, 7), 38: (-5, 24, 7), 44: (-7, 16, 4)}, handL={0: (.145, .245, .215), 24: (.150, .262, .205)}, shrugL=16., orientL=1., faceL=A(.12, 1, .0, 0, .0, 1), curlL={0: .04, 24: -.02}, thumbL=-.1, spreadL=.8, look={0: (0, 0), 19: (0, 0), 23: (-14, -2), 37: (-14, -2), 41: (0, 0)}, browL={0: .35, 24: .55}, browR=.05, browa=1., jaw=-5., smileL=.25, smileR=.0, blink=lambda t: 0., **HANG); UP.pop('blink')
    c = held('emote_five_wait', 60, 12, 60, UP, way_in=dict(handL={0: (0, 0, 0), 3: (.01, -.03, -.03), 8: (.02, .0, .05), 12: (0, 0, 0)}, pos={0: (0, 0, 0), 3: (0, -.02, 0), 9: (0, .012, 0), 13: (0, 0, 0)}), soft=.8, note='in 0-12, loop 12-60; left hand up'); elbows(c.poses, False, sides='L'); f5 = [('L', 3, 9, (.105, .150, 4), .03, 10)]; stand(c, f5); C.append(c)
    W = {k: v for k, v in c.poses[60].items()}; START = {'L': (.105, .150, 4), 'R': FR}
    def after(c, steps, lean=.4):
        F = Feet(c.n, START, steps); d = F.put(c.poses, lead=4, sig=3., loop=False)
        for p, q in zip(c.poses, d): p['pos'] = np.asarray(p['pos'], float) + A(q[0] * lean, 0, (q[1] - .065) * .8)
    w0 = {k: v for k, v in W.items() if not k.startswith(('foot', 'fyaw', 'pitch', 'elbow'))}; d0 = Feet(60, {'L': FL, 'R': FR}, f5).put([dict() for _ in range(61)], lead=4, sig=3., loop=False)[60]; w0['pos'] = np.asarray(w0['pos']) - A(d0[0] * .4, 0, (d0[1] - .065) * .8)
    def ends(n, keys):      # from the waiting pose to idle
        r = {}
        for q in set(w0) | set(keys):
            v = keys.get(q, {})
            if not isinstance(v, dict): r[q] = v; continue
            like = w0.get(q, v[min(v)] if v else 0.); zero = np.zeros(np.size(like)) if np.size(like) > 1 else 0.; r[q] = {0: w0.get(q, zero), n: IDLE.get(q, zero), **v}
        return r
    n = 28; k = dict(pos={3: (-.01, -.030, -.012), 6: (-.045, -.012, .115), 9: (-.04, -.035, .115), 16: (0, -.03, .02)}, hips={3: (-2, 0, 2), 6: (9, -26, 0), 10: (10, -30, 0), 18: (2, 2, 0)}, spine={3: (-7, 2, -3), 6: (6, -12, 0), 10: (9, -14, 0), 18: (0, 0, 0)}, chest={3: (-11, 4, -9), 6: (5, -14, -2), 11: (10, -18, 4), 19: (-2, 0, 0)}, neck={3: (2, 4, 0), 6: (-4, 14, 0), 11: (-6, 14, 0)}, head={3: (-2, 6, 4), 6: (-8, 34, 2), 11: (-10, 36, -2), 20: (-6, 8, 2)}, inworldL={3: 0., 5: 1., 6: 1., 7: 1., 10: 0.}, handwL={3: (.16, 1.25, .30), 5: (.028, 1.205, .470), 6: (.0, 1.185, .505), 7: (-.01, 1.165, .505), 10: (-.02, 1.10, .49)}, handL={3: (.17, .25, .06), 6: (-.03, .20, .34), 10: (-.09, -.02, .33), 15: (.06, -.33, .12), 20: (.15, -.33, -.02)}, faceL={0: (.12, 1, 0, 0, 0, 1), 3: (.10, 1, -.12, 0, .12, 1), 6: (.0, 1, .02, 0, 0, 1), 10: (-.3, .2, .9, 0, -.9, .2), 28: (-.3, .2, .9, 0, -.9, .2)}, orientL={6: 1., 9: .8, 13: 0.}, curlL={6: -.05, 12: .2, 20: .6}, spreadL={6: .8, 12: 0.}, shrugL={3: 18., 6: 10., 12: 2.}, reachL={0: 0., 6: 24., 9: 20., 15: 0.}, look={6: (0, 0)}, browL={5: .3, 7: .75, 16: .3}, blinkL={5: 0., 7: 1., 9: .2, 11: 0.}, blinkR={5: 0., 7: 1., 9: .2, 11: 0.}, jaw={6: -6., 9: 2., 16: -5.}, smileL={6: .3, 12: .55}, handR=IDLE['handR'], wristR=IDLE['wristR'], curlR=.35, hatup={0: 0., 6: 0., 9: .012, 13: 0.}, hat={5: (0, 0, 0), 8: (5, 0, 0), 13: (-2, 0, 0)})
    c = Clip('emote_five_slap', n, False, soft=.8, note='palms meet at frame 6; captains 1.10 m apart, face to face', **ends(n, k)); q = [np.array(p['handwL']) for p in c.poses]; soften(c.poses, False, .7); elbows(c.poses, False, sides='L', sig=1.); after(c, [('L', 2, 6, (.085, .235, 0), .03, 0), ('L', 14, 22, FL, .03, 14)]); C.append(c)
    n = 78; k = dict(pos={8: (0, -.012, .02), 30: (0, -.040, .005), 46: (-.01, -.055, -.005), 66: (-.012, -.02, 0)}, hips={10: (1, -12, 2), 34: (0, -4, -2), 60: (0, 3, 1)}, spine={10: (-2, -5, -3), 36: (9, -2, -3), 54: (10, 0, -2), 68: (-1, -2, -2)}, chest={10: (-6, -8, -7), 36: (10, -2, -4), 54: (11, 0, -2), 69: (-5, -4, -2)}, neck={10: (0, 8, 1), 40: (8, 6, 0), 56: (6, 0, 0)}, head={7: (-6, 30, 6), 13: (-6, 30, 6), 21: (-5, -12, 3), 28: (-4, -12, 2), 40: (12, 22, 8), 53: (14, 20, 8), 63: (2, -16, -2), 71: (-7, -8, 5)}, look={7: (12, 0), 14: (12, 0), 20: (-12, 0), 28: (-12, 0), 36: (8, -12), 52: (8, -12), 57: (-16, 0), 64: (-16, 0), 70: (0, 0)}, handL={12: (.150, .235, .205), 26: (.150, .10, .235), 40: (.085, -.075, .265), 53: (.075, -.095, .265), 60: (.0, -.20, .20), 66: (.045, -.33, .13)}, orientL={12: 1., 40: 1., 52: 1., 60: 0.}, faceL={12: (.12, 1, 0, 0, 0, 1), 26: (.1, .9, .35, 0, -.35, .9), 40: (-.45, .45, .75, -.3, .75, -.55), 53: (-.45, .40, .75, -.3, .75, -.55), 78: (-.45, .4, .75, -.3, .75, -.55)}, curlL={12: .02, 26: .28, 40: .18, 47: .55, 56: .25}, spreadL={12: .6, 28: 0.}, thumbL={12: -.1, 30: .2, 60: .3}, shrugL={12: 14., 40: 0., 53: 2.}, shrugR={12: 2., 40: -6., 60: -4.}, browL={12: .5, 21: .3, 40: -.05, 60: .1}, browR={12: .1, 40: -.15}, browa={12: 0., 24: -9., 54: -9., 68: 1.}, blinkL={28: .0, 31: 1., 34: .3, 53: .3, 56: 1., 59: 0.}, blinkR={28: .0, 31: 1., 34: .3, 53: .3, 56: 1., 59: 0.}, smileL={14: .2, 26: -.15, 60: -.05}, smileR={14: 0., 26: -.25, 60: -.1}, jaw=-5., handR=IDLE['handR'], wristR=IDLE['wristR'], curlR=.35, hat={20: (0, 0, 0), 44: (4, 0, 2), 70: (0, 0, 0)})
    c = Clip('emote_five_sad', n, False, soft=.8, note='nobody came', **ends(n, k)); soften(c.poses, False, 2.); elbows(c.poses, False, sides='L'); after(c, [('L', 56, 65, FL, .03, 14)]); C.append(c)
    # ---- the slow clap. Contacts at 18, 78 and 108; heavy, and then held.
    n = 150; HIT = (18, 78, 108); open_ = {}; bob = {}; nod = {}; hip = {}
    for i, h in enumerate(HIT):
        nx = HIT[(i + 1) % 3] + (n if i == 2 else 0); gap = nx - h; far = 1. if gap > 40 else .62; open_.update({h - .15: 0., h + 5: 0., h + min(gap - 13, 34) * .75: far, nx - 9: far * 1.12, nx - 3.2: .60}); nod.update({h - 3: 0., h + 9: 1., h + 24: 0.}); bob.update({h - 7: 0., h + 1.5: 1., h + 13: 0.})
    wrap = lambda d: {k_ % n: v for k_, v in d.items()}; from clips import pchip; t = np.arange(n + 1.); P_ = lambda d: (lambda f: pchip(f, [wrap(d)[x] for x in f], t, n)[:, 0])(sorted(wrap(d))); O, N, Bb = P_(open_), P_(nod), P_(bob); sway = np.sin(2 * np.pi * (t - 40) / n)
    c = Clip('emote_clap', n, True, soft=.7, note='palms meet at 18, 78 and 108', jaw=-5., smileL=-.10, smileR=-.28, browL=.32, browR=-.30, browa=2., look=A(0, 1), blinkL=lambda x: max(.50, blinks(n, 47, 132)(x)), blinkR=lambda x: max(.58, blinks(n, 47, 132)(x)), squint=.25)
    for i, p in enumerate(c.poses):
        o, m, u, s_ = O[i], N[i], Bb[i], sway[i]
        p.update(pos=A(-.052 + .006 * s_, -.034 - .010 * u, -.012), hips=A(-2, 7 + 1.5 * s_, 9.5 + 1. * s_), spine=A(-2 + 2.2 * u, -3, -7.5 - s_), chest=A(-7 + 3.5 * u - 2. * o, -5 - 2.5 * o, -5.), neck=A(0 + 2 * m, 1, 2), head=A(-7 + 9 * m, 1 + 2 * s_, 6), handL=A(-.111 + .035 * o, -.115 - .02 * o - .012 * u, .245 - .012 * o), handR=A(-.111 + .285 * o, -.115 + .075 * o - .012 * u, .245 - .02 * o), orient=1., faceL=A(-.10, .60, .80, -1, -.05 + .15 * o, -.05), faceR=A(-.12 + .35 * o, .60, .80, -1, .05 - .10 * o, .05 + .35 * o), curlL=.12, curlR=.10 + .06 * o, thumb=.05, spread=.1, shrugL=2. + 2 * u, shrugR=4 + 9 * o, hat=A(1.6 * u, 0, 0))
    soften(c.poses, True, .8); elbows(c.poses, True); F = Feet(n, {'L': (.150, .125, 24), 'R': (-.115, .02, -14)}, []); F.put(c.poses); C.append(c)
    # ---- laughing: shakes, two slaps on the knee, comes up for air, goes again.
    L_ = lambda f: (lambda x: f(x)); shake = {0: 0., 60: 0.}
    lap = dict(pos={0: (.02, -.085, -.075), 6: (.02, -.108, -.075), 12: (.02, -.090, -.075), 18: (.02, -.112, -.075), 27: (.012, -.060, -.045), 36: (.02, -.108, -.075), 42: (.02, -.092, -.075), 48: (.02, -.112, -.075)}, hips={0: (30, 6, 2), 27: (17, 4, 0), 36: (31, 6, 2), 48: (32, 6, 2)}, spine={0: (16, 3, 0), 6: (23, 4, 0), 12: (18, 3, 0), 18: (24, 4, 0), 27: (4, -2, -3), 36: (22, 4, 0), 42: (18, 3, 0), 48: (24, 4, 0)}, chest={0: (12, 0, 0), 7: (19, 3, 2), 13: (13, 2, 0), 19: (20, 3, 2), 28: (-2, -4, -4), 37: (18, 3, 2), 43: (13, 2, 0), 49: (20, 3, 2)}, neck={0: (4, 0, 0), 28: (-8, 0, 0), 38: (5, 0, 0)}, head={0: (-10, -4, 3), 8: (2, -6, 4), 14: (-7, -4, 3), 20: (3, -6, 4), 29: (-14, -10, -6), 38: (2, -6, 4), 44: (-7, -4, 3), 50: (3, -6, 4)}, handL={0: (.10, .02, .26), 6: (.02, -.20, .22), 12: (.10, .02, .26), 18: (.02, -.20, .22), 27: (.13, .02, .24), 36: (.02, -.20, .22), 42: (.10, .02, .26), 48: (.02, -.20, .22), 54: (.10, .0, .26)}, handR=(-.075, -.235, .150), wristL=(0, 0, 0), wristR=(0, 20, 0), curlL={0: .25, 6: .08, 12: .25, 18: .08, 27: .4, 36: .08, 42: .25, 48: .08}, curlR=.35, orientR=1., faceR=A(-1, .1, .25, -.1, .1, -1), thumbL=0., spreadL=.4, shrug={0: 6., 6: 11., 12: 7., 18: 12., 27: 14., 36: 10., 42: 7., 48: 12.}, jaw={0: 7., 6: 3., 12: 7., 18: 3., 28: 11., 36: 3., 42: 7., 48: 3.}, smileL=.30, smileR=.10, browL=.1, browR=-.05, browa=-5., blinkL=.96, blinkR=.96, squint=.7, look=(0, 0), hat={0: (0, 0, 0), 7: (6, 0, 0), 13: (-1, 0, 0), 19: (6, 0, 0), 29: (-7, 0, 0), 38: (6, 0, 0), 44: (-1, 0, 0), 50: (6, 0, 0)}, slap={0: .0, 4: .6, 6: 1., 7: 1., 11: 0., 16: .6, 18: 1., 19: 1., 24: 0., 34: .6, 36: 1., 37: 1., 41: 0., 46: .6, 48: 1., 49: 1., 54: 0.})
    base = {**IDLE, 'blinkL': 0., 'blinkR': 0., 'slap': 0.}
    def on_knee(S, poses):
        for p in poses:
            k_ = p.pop('slap', 0.); q = S.pose(p); kn = q['shin_L'][1]; p['handwL'] = kn + A(-.005, .058, -.035); p['inworldL'] = float(np.clip(k_, 0, 1)); p['orientL'] = float(np.clip(k_, 0, 1)); p['faceL'] = A(-.25, -.35, .9, 0, -.93, -.36)
    c = held('emote_laugh', 98, 18, 78, lap, way_in=dict(chest={0: (0, 0, 0), 6: (-9, 0, -3), 14: (0, 0, 0)}, head={0: (0, 0, 0), 6: (-10, 0, 0), 15: (0, 0, 0)}, handL={0: (0, 0, 0), 8: (.03, .12, .10), 16: (0, 0, 0)}, jaw={0: 0., 6: 6., 14: 0.}, pos={0: (0, 0, 0), 5: (0, .018, 0), 13: (0, 0, 0)}), way_out=dict(head={82: (0, 0, 0), 89: (-3, 12, 0), 95: (0, 0, 0), 98: (0, 0, 0)}), start=base, soft=.9, hook=on_knee, note='loop 18-78, slaps at 24, 36, 54, 66; composure from 84'); elbows(c.poses, False); stand(c, [('L', 6, 13, (.165, .13, 16), .04, 10), ('R', 11, 17, (-.155, .02, -22), .03, 14), ('R', 80, 86, FR, .03, 14), ('L', 85, 92, FL, .03, 14)]); C.append(c)
    # ---- a small, slightly shy wave, by the shoulder, with a loose wrist.
    n = 72; BT = 9.6; amp = lambda x: sm((x - 9) / 6.) * (1 - sm((x - 51) / 9.)); up_ = lambda x: sm((x - 1) / 12.) * (1 - sm((x - 53) / 15.)); ws = lambda x, lag=0.: amp(x) * np.sin(2 * np.pi * (x - 11 - lag) / BT); u = [up_(x) for x in range(n + 1)]
    c = Clip('emote_wave', n, False, soft=.85, note='small wave, four and a half times to and fro, hand by the shoulder 12-56'); H0 = np.asarray(IDLE['handL'], float)
    for i, p in enumerate(c.poses):
        a = u[i]; nod = sm((i - 6) / 12.) * (1 - sm((i - 50) / 16.)); b = float(np.sin(np.pi * a)); p.update({k: (np.array(v, float) if np.ndim(v) else v) for k, v in IDLE.items()})
        p['handL'] = H0 * (1 - a) + A(.122, .045, .212) * a + A(.030 * ws(i), .004 * abs(ws(i)), 0) + A(.02, 0, .05) * b; p['orientL'] = a ** 1.5; w_ = ws(i, 1.6); p['faceL'] = A(.10 + .42 * w_, 1, .06, 0, -.05, 1); p['curlL'] = .75 - .64 * a + .05 * ws(i, 2.6); p['thumbL'] = .5 - .5 * a; p['spreadL'] = .25 * a; p['shrugL'] = 6 + 3 * a
        p['pos'] = p['pos'] + A(.006, -.006, 0) * a; p['hips'] = p['hips'] + A(0, -3, -1) * a; p['spine'] = p['spine'] + A(0, 1, -1.5) * a; p['chest'] = p['chest'] + A(1, 4, 0) * a + A(0, 0, .8) * ws(i, .8); p['neck'] = p['neck'] + A(0, 2, -1) * nod; p['head'] = p['head'] + A(2.5, 5, -10) * nod + A(0, 0, -.8) * ws(i, 1.2); p['hat'] = A(0, 0, -1.2) * nod; p['browL'] = .15 + .25 * nod; p['browR'] = -.1 + .2 * nod; p['smileL'] = .3 + .15 * nod; p['smileR'] = .05 + .15 * nod; p['blinkL'] = p['blinkR'] = blinks(n, 5, 40)(i)
    soften(c.poses, False, 1.); elbows(c.poses, False, sides='L'); stand(c, []); C.append(c)
    # ---- there.
    c = held('emote_point', 72, 14, 62, dict(pos={0: (-.01, -.052, .055), 24: (-.01, -.056, .055)}, hips={0: (3, -22, 0), 24: (3, -22, 1)}, spine={0: (3, -8, 0), 24: (4, -8, 0)}, chest={0: (0, -14, -3), 25: (1, -14, -3)}, neck=(-2, 20, 0), head={0: (-9, 24, 2), 25: (-8, 24, 1)}, handL={0: (.02, .045, .385), 24: (.018, .040, .385)}, orientL=1., faceL=A(0, .02, 1, -.25, -1, 0), curlL=.95, indexL=-.02, thumbL=.75, shrugL=8., reachL=14., browL=-.25, browR=-.35, browa=5., squint=.5, jaw=-6., smileL=-.2, smileR=-.2, look=(0, 0), **HANG), start=IDLE, way_in=dict(handL={0: (0, 0, 0), 5: (.05, .10, -.20), 10: (0, .01, .02), 14: (0, 0, 0)}, chest={0: (0, 0, 0), 5: (-3, 26, 0), 10: (2, -4, 0), 14: (0, 0, 0)}, hips={0: (0, 0, 0), 5: (-3, 14, 0), 10: (0, 0, 0)}, head={0: (0, 0, 0), 5: (0, -24, 0), 10: (3, 4, 0), 14: (0, 0, 0)}, pos={0: (0, 0, 0), 5: (0, 0, -.035), 10: (0, -.012, .012), 14: (0, 0, 0)}), soft=.85, note='arrives at 10, loop 14-62'); elbows(c.poses, False, sides='L'); stand(c, [('L', 3, 9, (.095, .245, 2), .05, 0), ('L', 63, 70, FL, .03, 14)]); C.append(c)
    # ---- both hands on the hat. The feet have ideas of their own.
    n, a, b = 80, 12, 60; T = lambda t: float(pchip([0, 4, 8, 12, 24, 36, 48, 60, 64, 68, 73, 80], [0, -9, 1, 28, 118, 208, 298, 388, 408, 402, 372, 360], np.array([float(t)]), None)[0, 0])
    HATS = dict(handL={0: (.105, .285, .135), 6: (.108, .300, .13), 12: (.105, .285, .135), 18: (.108, .300, .13), 24: (.105, .285, .135), 30: (.108, .300, .13), 36: (.105, .285, .135), 42: (.108, .300, .13)})
    HATS['handR'] = HATS['handL']; bob = {i * 6 + j: v for i in range(8) for j, v in ((0, -.055), (3, -.028))}; roll = lambda m: {i * 6 + 3: (0, 0, m * (1 if i % 2 else -1)) for i in range(8)}
    lap = dict(pos={k_: (0, v, 0) for k_, v in bob.items()}, hips={k_: (5, 5 * np.sign(v[2]), v[2]) for k_, v in roll(4.5).items()}, spine={k_: (2, 0, -v[2]) for k_, v in roll(4).items()}, chest={k_: (3, 0, v[2]) for k_, v in roll(3).items()}, neck=(2, 0, 0), head={0: (2, 16, 0), 10: (0, 20, 0), 16: (3, -20, 0), 30: (2, -20, 0), 38: (0, 18, 0)}, shrug=20., orient=1., face=A(-.35, .9, -.15, -.9, -.35, -.1), curl=.40, thumb=.2, spread=.4, wristL=(0, 0, 0), wristR=(0, 0, 0), look={0: (16, 0), 10: (16, 0), 14: (-18, 0), 32: (-18, 0), 36: (16, 0)}, jaw=-3., smileL=-.45, smileR=-.55, browL=.6, browR=.5, browa=-12., wide=.75, hat={0: (2, 0, 0), 3: (-2, 0, 2), 6: (2, 0, 0), 9: (-2, 0, -2), 12: (2, 0, 0), 15: (-2, 0, 2), 18: (2, 0, 0), 21: (-2, 0, -2), 24: (2, 0, 0), 27: (-2, 0, 2), 30: (2, 0, 0), 33: (-2, 0, -2), 36: (2, 0, 0), 39: (-2, 0, 2), 42: (2, 0, 0), 45: (-2, 0, -2)})
    for q in ('hand', 'orient', 'face', 'curl', 'thumb', 'spread', 'shrug'):
        if q in lap: lap[q + 'L'] = lap[q + 'R'] = lap.pop(q)
    lap.update(HATS); c = held('emote_panic', n, a, b, lap, start=IDLE, way_in=dict(pos={0: (0, 0, 0), 5: (0, -.03, 0), 10: (0, 0, 0)}, handL={0: (0, 0, 0), 6: (.06, -.02, .10), 12: (0, 0, 0)}, handR={0: (0, 0, 0), 6: (.06, -.02, .10), 12: (0, 0, 0)}), way_out=dict(head={64: (0, 0, 0), 72: (2, 14, 0), 78: (0, 0, 0)}), soft=.9, note='loop 12-60, one little circle a lap; recovers from 64'); elbows(c.poses, False)
    st = []; fl = {'L': (.115, .06, 6), 'R': (-.115, .05, -8)}
    for i in range(-1, 9): f = 'LR'[i % 2]; s0 = a + i * 6; st.append((f, s0 + .2, s0 + 5.6, fl[f], .085, 26)) if s0 > 2 else None
    st += [('L', 66, 71.5, (.125, .075, 10), .04, 16), ('R', 71, 76, FR, .03, 14), ('L', 75, 79.5, FL, .025, 10)]; st = [x for x in st if x[1] < 58 or x[1] >= 60]; st.insert(0, ('L', 1.5, 6., fl['L'], .06, 16)); F = Feet(n, {'L': FL, 'R': FR}, st, T); d = F.put(c.poses, lead=2, sig=2., loop=False); heading(c.poses, T)
    for i, p in enumerate(c.poses): p['pos'] = np.asarray(p['pos']) + A(d[i, 0] * .25, 0, (d[i, 1]) * .5)
    C.append(c)
    bow(C, Clip, HANG)

def bow(C, Clip, HANG):
    """The hat is taken off, swept round, and put back a little wrong. It follows the hand from frame 13 to frame 82."""
    n = 114; ON, OFF = 13, 82; from rig import part_of; from clips import pchip
    k = dict(pos={8: (-.01, -.012, 0), 18: (-.012, .010, 0), 26: (-.02, .012, -.01), 42: (-.012, -.135, -.075), 56: (-.012, -.150, -.080), 72: (-.016, .004, 0), 84: (-.016, -.004, 0)}, hips={8: (0, 4, 2), 24: (-4, 12, 3), 42: (52, -4, 0), 56: (56, -4, 0), 72: (-3, 2, 3), 84: (0, 4, 3)}, spine={10: (-3, -2, -2), 25: (-9, 4, -3), 43: (14, -4, 0), 57: (18, -4, 0), 72: (-6, 0, -2), 84: (-3, -2, -3)}, chest={10: (-5, -2, -1), 25: (-12, 10, -5), 44: (10, -8, 3), 58: (13, -8, 3), 73: (-10, 2, -2), 84: (-5, -2, -2)}, neck={10: (2, 0, -2), 25: (-4, 0, 0), 43: (10, 0, 0), 58: (12, 0, 0), 73: (-4, 0, 0)}, head={10: (3, 2, -7), 15: (0, 0, -6), 26: (-8, 8, 2), 44: (14, 0, 0), 58: (18, 0, 0), 72: (-6, 0, 2), 80: (3, 2, -7), 86: (-3, -2, 0), 92: (-3, -2, 0), 98: (2, 0, -3), 106: (-7, -8, 4)}, handL={5: (.12, -.10, .20), 11: (.185, .345, .125), 14: (.185, .355, .125), 19: (.24, .30, .20), 28: (.38, .10, .05), 36: (.36, -.12, .13), 46: (-.03, -.18, .34), 58: (-.06, -.19, .33), 66: (.20, -.14, .30), 74: (.30, .16, .16), 81: (.185, .345, .125), 85: (.19, .33, .13), 89: (.20, .20, .19), 94: (.205, .28, .16), 97: (.190, .345, .125), 100: (.185, .35, .125), 106: (.16, .05, .20)}, shrugL={11: 24., 15: 24., 28: 8., 46: 0., 58: 0., 74: 10., 81: 24., 90: 12., 97: 24., 106: 6.}, wristL={11: (0, 0, 0), 28: (30, 0, 0), 46: (20, 20, 0), 58: (20, 20, 0), 81: (0, 0, 0), 100: (0, 0, 0)}, curlL={5: .3, 9: .25, 12: .7, 80: .7, 84: .2, 90: .2, 96: .1, 101: .1, 107: .5}, thumbL={9: 0., 12: .7, 80: .7, 84: 0., 96: 0., 107: .4}, look={24: (0, 0), 72: (0, 0), 86: (0, 0), 89: (6, 12), 95: (6, 12), 101: (0, 0)}, blinkL={0: 0., 36: 0., 42: 1., 60: 1., 66: 0., 84: 0., 86: 1., 89: 0.}, blinkR={0: 0., 36: 0., 42: 1., 60: 1., 66: 0., 84: 0., 86: 1., 89: 0.}, browL={24: .4, 70: .3, 90: .55, 101: .2}, browR={24: .1, 90: -.2, 101: -.1}, jaw=-5., smileL={24: .25, 90: -.05, 104: .3}, smileR={24: .1, 90: -.2, 104: .05}, **HANG)
    def hat(S, poses):
        Ps = [S.pose(p) for p in poses]; off = S.head['hat'] - S.head['head']; loc = lambda P: (P['head'][0], P['head'][1] + P['head'][0] @ off)
        P = Ps[ON]; Rh, ph = P['hand_L']; Rr, pr = loc(P); Rk, pk = Rh.T @ Rr, Rh.T @ (pr - ph)      # how the hand holds it
        crook = E((3, -4, 11)); tip = pchip([0, 82, 92, 95, 100, 114], [0, 1, 1, 1, 0, 0], np.arange(n + 1.), None)[:, 0]; up = pchip([0, 93, 96, 101, 114], [0, 0, 1, 0, 0], np.arange(n + 1.), None)[:, 0]
        for i, (p, P) in enumerate(zip(poses, Ps)):
            R0, p0 = loc(P); rest = part_of(np.eye(3), crook, tip[i]) if i > 60 else np.eye(3); Rw, pw = R0 @ rest, p0 + R0 @ A(.012 * tip[i] * (i > 60), .004 * up[i], 0); h = sm((i - ON) / 3.) * (1 - sm((i - OFF + 8) / 8.)); Rq, pq = P['hand_L']; Rc, pc = Rq @ Rk, pq + Rq @ pk; Rn = part_of(Rw, Rc, h); pn = pw + (pc - pw) * h + A(0, .05 * np.sin(np.pi * h) * (1 if i > 60 else .6), 0); p['hatm'] = (P['head'][0].T @ Rn).ravel(); p['hatat'] = P['head'][0].T @ (pn - p0); p['hatup'] = 0.
    c = once(Clip, 'emote_bow', n, k, [('R', 27, 38, (-.135, -.145, -34), .035, 30), ('R', 62, 72, FR, .035, 26)], sig=1.8, lean=.3, soft=.9, hook=hat, note='hat off at 13, lowest 46-58, back on crooked at 82, put right 94-101'); elbows(c.poses, False, sides='L'); C.append(c)
