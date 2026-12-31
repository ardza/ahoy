"""Peeing, knocked out, woken by a friend, waking alone, and working something with both hands. Crude things played straight: she minds her own business, he is disgusted, nothing is shown.
Frame of the one lying down: origin where he will stand again, head towards -z, feet towards +z. The friend stands astride him at (0, -REV) and faces him, so turned by 180 degrees."""
import numpy as np
from sdf import A, nrm
from rig import MXM, axis, D2R, E
from emotes import soften, elbows, IDLE, Feet
REV, END = -.36, 1.20      # how far back over him the friend stands, and how far in front of him she ends up
DOWN = dict(pos=A(0, -.436, -.415), hips=A(-88, 0, 3), spine=A(5, 0, -3), chest=A(4, 4, -3), neck=A(17, 8, -3), head=A(10, 20, -5), footL=A(.165, .114, .165), footR=A(.150, .104, .110), pitchL=-60., pitchR=-52., fyawL=34., fyawR=46., toeL=0., toeR=0., kneeL=.25, kneeR=.9,
    inworldL=1., inworldR=1., orientL=1., orientR=1., handwL=A(.05, .350, -.56), handwR=A(.490, .078, -.89), faceL=A(-.93, -.10, .30, 0, -1, .1), faceR=A(.95, .05, -.30, -.10, 1, .1), elbowL=A(1, -.1, .3), elbowR=A(.2, -1, .3), curlL=.30, curlR=.42, thumbL=.2, thumbR=.25, spread=.1, shrugL=2., shrugR=6.,
    jaw=6., smileL=-.15, smileR=-.25, browL=.05, browR=.0, browa=-2., blink=1., squint=0., look=A(0, 0))
PEE = dict(pos=A(0, -.020, .030), hips=A(-7, 0, 0), spine=A(-3, 0, 0), chest=A(2, 0, 0), neck=A(4, 0, 0), head=A(12, 0, 0), footL=A(.215, 0, .055), footR=A(.215, 0, .035), fyawL=20., fyawR=24., pitch=0., knee=.35,
    inworld=1., orient=1., handwL=A(.055, .630, .200), handwR=A(.045, .612, .225), faceL=A(-.45, -.86, .10, -.25, 0, -1), faceR=A(-.45, -.86, .10, -.25, 0, -1), elbow=A(1, -.1, -.35), curl=.45, thumb=.5, spread=0., shrug=-2., reach=12., jaw=-5., smileL=.05, smileR=-.05, browL=.10, browR=.0, browa=0., look=A(0, 6), squint=0., blink=0.)
HATG = A(.74, .088, .20), 195.      # where the hat lies, and which way it is turned
def hat_world(S, c, P, pw, Rw):
    """Puts the hat bone at a place in the world."""
    R, p = P['head']; c['hatm'] = (R.T @ Rw).ravel(); c['hatat'] = R.T @ (pw - p) - (S.J['hat'] - S.J['head']); c['hatup'] = 0.
def hat_lies(S, poses):
    for c in poses: hat_world(S, c, S.pose(c), HATG[0], E((0, HATG[1], 0)))

sm = lambda u: (lambda u: u * u * u * (u * (6 * u - 15) + 10))(np.clip(u, 0, 1))
def key(d):
    """{frame: value} -> f(t), smooth, flat at turning points"""
    from clips import pchip
    x = sorted(d); y = np.array([np.atleast_1d(np.asarray(d[k], float)) for k in x]); return lambda t: pchip(x, y, np.array([float(t)]))[0]
def keyed(base, end=None, n=None, **k):
    """Channels held at base, keyed where k says so, and going to end at frame n."""
    o = {}
    for c in set(base) | set(k) | set(end or {}):
        b = base.get(c); v = k.get(c)
        if callable(v): o[c] = v; continue
        d = dict(v) if isinstance(v, dict) else ({0: v} if v is not None else {})
        if 0 not in d: d[0] = b if b is not None else np.zeros_like(np.asarray(next(iter(d.values())) if d else end[c], float))
        if end is not None and n is not None and n not in d: d[n] = end.get(c, 0. * np.asarray(d[0], float))
        o[c] = {f: np.asarray(x, float) if np.ndim(x) else float(x) for f, x in d.items()}
    return o
def both(p):
    """A pose with every left and right channel written out."""
    q = dict(p)
    for c in ('knee', 'pitch', 'fyaw', 'toe', 'inworld', 'orient', 'elbow', 'curl', 'thumb', 'spread', 'shrug', 'reach', 'smile', 'brow', 'blink', 'squint', 'wide', 'wrist'):
        if c in q: v = q.pop(c); q.setdefault(c + 'L', v); q.setdefault(c + 'R', v)
    return q
ID = both({**IDLE, 'pitch': 0., 'toe': 0., 'knee': .12, 'inworld': 0., 'orient': 0., 'spread': 0., 'reach': 0., 'blink': 0., 'squint': 0., 'wide': 0.}); PE = both({**PEE, 'toe': 0., 'wide': 0., 'handL': IDLE['handL'], 'handR': IDLE['handR'], 'wrist': A(0, 0, 0)}); DN = both({**DOWN, 'reach': 0., 'wide': 0., 'inhead': 0., 'handL': A(0, -.2, .25), 'handR': A(.0, -.1, .30), 'wrist': A(0, 0, 0)})
ID['handwL'], ID['handwR'], ID['faceL'], ID['faceR'] = PE['handwL'], PE['handwR'], PE['faceL'], PE['faceR']

# ---- the hat, in the frame of the one lying down. It lies the wrong way round, so that the friend and then he can take the rim on its left side
RIM = dict(friend=A(.396, -.033, -.293), own=A(.445, .165, .02), right=A(-.41, .21, -.10))
def rim(pw, Rw, q, up):
    """Wrist and hand for holding the rim at q. up 0: fingers under it, thumb on top; 1: hand flat against the side, fingers up."""
    o = Rw @ q; pt = pw + o; out = nrm(A(o[0], 0, o[2])); d = nrm(-out * (1 - up) + A(0, 1, 0) * up); n = nrm(A(0, 1, 0) * (1 - up) - out * up); return pt - d * .085, d, n

# ---- pulling him up: everything the two of them share, in his frame, by the frame
ROOT = key({0: -REV, 10: -REV, 24: .60, 32: .60, 40: .645, 48: .79, 58: .94, 72: END, 96: END})      # where the friend's own origin is; the game moves her by this
CLASP = key({0: (-.185, .66, -.085), 14: (-.185, .67, -.07), 25: (-.185, .67, .035), 30: (-.185, .70, .125), 34: (-.18, .755, .245), 38: (-.18, .81, .345), 46: (-.175, .84, .415), 54: (-.18, .80, .43)}); CDIR = key({0: (0, .55, .85), 14: (0, .5, .85), 26: (0, .42, .9), 38: (0, .22, .97), 46: (0, .05, 1)})
HATP = key({0: HATG[0], 9: HATG[0], 18: (.76, .50, .34), 30: (.76, .62, .48), 46: (.76, .66, .58), 56: (.70, .82, .56), 62: (.64, .86, .48), 68: (.58, 1.12, .16), 74: (.26, 1.47, .10)}); HATE = key({0: (0, HATG[1], 0), 9: (0, HATG[1], 0), 18: (10, 190, -12), 46: (6, 180, -10), 62: (0, 170, 0), 68: (10, 100, 0), 74: (16, 24, 0)})
def clasp(t):
    a = nrm(CDIR(t)); n = nrm(A(0, -1, 0) - a * (-a[1])); g = CLASP(t); return a, n, g      # he lies on top, palm down; hers is under it, palm up
def lerp(c, k, v, w): c[k] = np.asarray(c[k], float) * (1 - w) + np.asarray(v, float) * w
def hold(c, s, q, d, n, w): lerp(c, 'handw' + s, q, w); lerp(c, 'face' + s, np.r_[d, n], w)
MR = A(-1, 1, 1)
def pulled_hook(S, poses):
    for t, c in enumerate(poses):
        a, n, g = clasp(t); hold(c, 'R', (g - a * .030 - n * .026) * MR, a * MR, n * MR, 1. if t < 48 else 1 - sm((t - 48) / 8.))
        P = S.pose(c); Rh, ph = P['head']; on = ph + Rh @ (S.J['hat'] - S.J['head']); pw, Rw = HATP(t), E(HATE(t)); w = sm((t - 70) / 9.); Rw = part(Rw, Rh, w); pw = pw * (1 - w) + (on + Rh @ A(0, .10, .02) * (1 - sm((t - 76) / 6.))) * w; k = sm((t - 55) / 6.) * (1 - sm((t - 84) / 7.))
        q, d, n_ = rim(pw, Rw, RIM['own'], sm((t - 62) / 10.)); hold(c, 'L', q, d, n_, k); k2 = sm((t - 66) / 8.) * (1 - sm((t - 82) / 7.)); q, d, n_ = rim(pw, Rw, RIM['right'], 1.); hold(c, 'R', q * MR, d * MR, n_ * MR, k2)
        c['inworldL'] = max(float(c['inworldL']), k); c['orientL'] = max(float(c['orientL']), k); c['inworldR'] = max(float(c['inworldR']), k2); c['orientR'] = max(float(c['orientR']), k2)
        hat_world(S, c, P, pw, Rw)
def part(a, b, k): from rig import part_of; return part_of(a, b, k) if k > 0 else a
def pull_hook(S, poses):
    W = lambda q, r: A(q[0], q[1], r - q[2]); V = lambda d: A(d[0], d[1], -d[2])
    for t, c in enumerate(poses):
        r = float(ROOT(t)[0]); a, n, g = clasp(t); k = sm((t - 14) / 10.) * (1 - sm((t - 48) / 8.)); hold(c, 'L', W(g + a * .030 + n * .026, r) * MR, V(-a) * MR, V(-n) * MR, k); c['inworldL'] = c['orientL'] = k
        q, d, n_ = rim(HATP(t), E(HATE(t)), RIM['friend'], 0.); k = sm((t - 1) / 8.) * (1 - sm((t - 60) / 6.)); hold(c, 'R', W(q, r), V(d), V(n_), k); c['inworldR'] = c['orientR'] = k
def lies_hook(S, poses): hat_lies(S, poses)

# ---- the friend's steps while she backs off, in the world, forwards = towards his head, 0 where she starts
def steps(poses, start, st, root0):
    F = Feet(len(poses) - 1, start, st); lean = F.put(poses, loop=False, lead=3, sig=3.)
    for t, p in enumerate(poses):
        d = float(ROOT(t)[0]) - root0
        for f in 'LR': p['foot' + f] = p['foot' + f] + A(0, 0, d)
        p['pos'] = np.asarray(p['pos'], float) + A(lean[t][0] * .55, 0, 0)

END_WAKE = dict(pos=A(.02, -.455, -.410), hips=A(-30, 3, -4), spine=A(9, 0, -1), chest=A(10, 4, 2), neck=A(-2, 0, 0), head=A(-14, 2, 2), footL=A(.175, 0, .075), footR=A(.165, 0, .005), pitchL=0., pitchR=0., fyawL=16., fyawR=16., kneeL=.35, kneeR=.30, handwL=A(.290, .045, -.690), faceL=A(.55, -.05, -.83, 0, -1, 0), elbowL=A(.6, .1, -1), handwR=A(.185, .66, -.085) - A(0, .55, .85) * .030, elbowR=A(.9, -.6, .1), curlL=.12, curlR=.25, thumbR=.15, shrugL=14., shrugR=6., reachR=14., inworldR=1., orientR=1.,
    jaw=-5., smileL=-.45, smileR=-.60, browL=-.35, browR=-.10, browa=-4., blinkL=0., blinkR=0., squintL=.7, squintR=.45, look=A(0, -10), inheadR=0.)
def add(C, Clip, pchip, blinks):
    from clips import osc
    mk = lambda name, n, loop, ch, note, hook=None, sig=1., soft=1.: (lambda c: (soften(c.poses, loop, sig), C.append(c), c)[2])(Clip(name, n, loop, soft=soft, note=note, hook=hook, **ch))
    f = lambda **k: k
    # ---- peeing
    c = mk('pee_start', 18, False, keyed(ID, PE, 18, pos={8: (.012, -.028, .012)}, inworldL={2: 0., 13: 1.}, inworldR={2: 0., 14: 1.}, orientL={2: 0., 13: 1.}, orientR={2: 0., 14: 1.}, head={8: (13, -2, 2), 18: PE['head']}, neck={8: (5, 0, 0)}, look={7: (0, 14)}, blinkL=blinks(18, 5), blinkR=blinks(18, 5)), 'from idle; the stream may start at frame 16'); Feet(18, dict(L=(.132, .085, 12), R=(-.128, .045, -20)), [('R', 3, 9, (-.215, .035, -24), .025, 12), ('L', 9, 15, (.215, .055, 20), .022, 12)]).put(c.poses, loop=False)
    n = 120; w = lambda a, ph, k=1: osc(n, a, ph, k); z = lambda b, *g: (lambda t: np.asarray(b, float) + sum(q(t) - q(0) for q in g))
    H = {0: PE['head'], 14: (12, 0, 0), 30: (-16, 3, 3), 58: (-18, -4, 4), 70: (-4, -26, 1), 82: (-4, -27, 1), 92: (-2, 20, -1), 101: (-1, 20, -1), 112: (11, 2, 0)}; K = {0: (0, 6), 14: (0, 8), 28: (0, -12), 58: (4, -12), 67: (-14, 0), 82: (-14, 0), 90: (14, 2), 101: (13, 2), 111: (0, 8)}
    PEL = dict(PE); PEL.update(pos=z(PE['pos'], w((.010, .0, .004), 0.), w((0, .004, 0), .1, 2)), hips=z(PE['hips'], w((1.2, 0, 1.6), .02)), spine=z(PE['spine'], w((1., 0, -1.2), -.05)), chest=z(PE['chest'], w((.8, 0, -.8), -.1), w((.9, 0, 0), .2, 3)), head=H, neck={0: PE['neck'], 30: (-6, 0, 0), 58: (-7, -2, 0), 72: (0, -8, 0), 95: (0, 7, 0), 112: (4, 0, 0)}, look=K, handwL=z(PE['handwL'], w((.004, .004, .003), .05)), handwR=z(PE['handwR'], w((-.004, .004, .003), .05)), browL={0: .10, 30: .30, 58: .30, 72: .05, 112: .1}, browR={0: 0., 30: .25, 58: .25, 72: .1, 112: 0.}, jaw={0: -5., 26: -2., 60: -2., 74: -5.}, smileL={0: .05, 30: .22, 60: .22, 80: 0.}, smileR={0: -.05, 30: .15, 60: .15, 80: -.05}, blinkL=blinks(n, 24, 64, 87, 108), blinkR=blinks(n, 24, 64, 87, 108)); mk('pee', n, True, PEL, 'looks up at 30 to 58, glances right at 72 and left at 92; may be left at any moment')
    sh = {0: 0., 6: 0., 8: 1., 10: -.5, 12: 1., 14: -.5, 16: .8, 19: 0.}
    c = mk('pee_end', 36, False, keyed(PE, ID, 36, handwL={**{q: PE['handwL'] + A(0, .022, .004) * v for q, v in sh.items()}, 24: PE['handwL']}, handwR={**{q: PE['handwR'] + A(0, .022, .004) * v for q, v in sh.items()}, 24: PE['handwR']}, pos={**{q: PE['pos'] + A(0, -.012, .006) * v for q, v in sh.items()}, 26: (.004, -.012, .004)}, head={6: (16, 0, 0), 18: (14, 0, 0), 25: (-4, 8, 6), 31: (-3, 4, 5)}, inworldL={20: 1., 29: 0.}, inworldR={19: 1., 28: 0.}, orientL={20: 1., 28: 0.}, orientR={19: 1., 27: 0.}, shrugL={19: -2., 25: 15., 29: 14.}, shrugR={19: -2., 25: 17., 29: 15.}, browL={19: .1, 25: .5, 30: .4}, browR={19: 0., 25: .45, 30: .3}, smileL={25: -.25}, smileR={25: -.3}, blinkL=blinks(36, 21), blinkR=blinks(36, 21), look={18: (0, 12), 25: (8, 2), 31: (4, 0)}), 'the stream stops at frame 4; shakes at 8, 12 and 16, shrugs at 25', sig=.7); Feet(36, dict(L=(.215, .055, 20), R=(-.215, .035, -24)), [('L', 21, 27, (.132, .085, 12), .022, 10), ('R', 28, 34, (-.128, .045, -20), .022, 10)]).put(c.poses, loop=False)
    # ---- knocked out
    n = 120; DL = dict(DN); DL.update(chest=z(DN['chest'], osc(n, (-.9, 0, 0), -.25)), spine=z(DN['spine'], osc(n, (-.5, 0, 0), -.25)), stretch=z(0., osc(n, .0025, -.25)), head=z(DN['head'], osc(n, (.6, 0, 0), -.10)), jaw=z(6., osc(n, .8, -.3)), handwL=z(DN['handwL'], osc(n, (0, .004, 0), -.25))); mk('knocked_out', n, True, DL, 'on his back, hat beside his left hip, breathing once in 4 s', lies_hook, soft=1.5)
    # ---- hit in the face by it
    n = 78; T = {}; gnd = A(.55, -.05, -.83, 0, -1, 0)
    WW = keyed(DN, {**DN, **END_WAKE}, n, pos={6: (0, -.434, -.415), 26: (.010, -.440, -.415), 42: (.02, -.455, -.410), 78: END_WAKE['pos']}, hips={5: (-86, 0, 3), 14: (-82, -6, 5), 26: (-70, 6, -4), 40: (-40, 4, -6), 52: (-31, 4, -5), 78: END_WAKE['hips']}, spine={6: (12, 0, -3), 14: (16, 0, -4), 26: (18, 0, 0), 42: (12, 0, 0), 78: END_WAKE['spine']}, chest={6: (12, 0, -3), 14: (15, -8, -4), 24: (16, 10, 2), 42: (10, 4, 2), 56: (14, -6, 3), 78: END_WAKE['chest']}, neck={5: (16, 4, 0), 12: (18, -14, 0), 22: (14, 18, 0), 40: (4, 0, 0), 56: (10, 4, 0), 78: END_WAKE['neck']},
        head={4: (0, 6, 0), 10: (6, -44, 6), 15: (0, -40, 4), 21: (4, 46, -6), 27: (4, 42, -6), 35: (-10, 2, 0), 42: (-12, 0, 0), 47: (16, 4, 2), 51: (14, 12, 2), 60: (16, -16, -4), 66: (4, -4, 2), 78: END_WAKE['head']}, jaw={3: -4., 7: 17., 10: 4., 13: 16., 17: 0., 22: 15., 26: 2., 34: 9., 42: 7., 48: 13., 54: 3., 64: 9., 70: -4.}, blinkL={0: 1., 30: 1., 35: 0., 38: 0., 39.5: 1., 42: 0., 53: 0., 56: 1., 62: 1., 66: 0.}, blinkR={0: 1., 32: 1., 37: 0., 38: 0., 39.5: 1., 42: 0., 53: 0., 56: 1., 62: 1., 66: 0.}, squintL={3: 1., 30: 1., 36: 0., 45: 0., 49: 1., 66: .9}, squintR={3: 1., 30: 1., 36: 0., 45: 0., 49: 1., 66: .8}, wideL={34: 0., 39: .9, 45: 0.}, wideR={34: 0., 39: .9, 45: 0.}, browL={5: -.6, 30: -.5, 37: .7, 44: .6, 49: -.7, 64: -.5}, browR={5: -.6, 30: -.5, 37: .7, 44: .6, 49: -.6, 64: -.2}, browa={5: -10., 30: -8., 38: -2., 49: -12., 78: -4.}, smileL={6: -.8, 30: -.6, 38: -.2, 49: -1., 66: -.7}, smileR={6: -.8, 30: -.6, 38: -.2, 49: -1., 66: -.8}, look={34: (0, 0), 38: (0, -12), 44: (0, -12), 48: (0, 12), 54: (-6, 10), 68: (0, -8)},
        inworldR={0: 1., 7: 0., 60: 0., 70: 1.}, orientR={0: 1., 6: 0., 62: 0., 71: 1.}, handR={0: (.2, .1, .1), 9: (-.05, .16, .30), 16: (-.09, .18, .29), 24: (-.02, .20, .30), 32: (.02, .06, .32), 42: (.03, -.08, .32), 78: (.05, -.02, .34)}, inheadR={42: 0., 49: 1., 60: 1., 66: 0.}, handhR={0: (.0, .09, .315), 49: (-.03, .10, .315), 53: (.02, .115, .315), 59: (.20, .10, .27), 66: (.26, .06, .25)}, wristR={8: (-60, -10, 0), 26: (-60, -10, 0), 40: (-30, 0, 0), 48: (-20, -10, 0), 60: (0, 24, 0), 70: (0, 0, 0)}, curlR={8: .15, 26: .15, 42: .45, 50: .75, 60: .7, 64: .1}, handwR={60: END_WAKE['handwR'], 78: END_WAKE['handwR']}, faceR={60: np.r_[nrm(A(0, .55, .85)), nrm(A(0, -.85, .55))], 78: np.r_[nrm(A(0, .55, .85)), nrm(A(0, -.85, .55))]},
        handwL={6: (.10, .36, -.52), 14: (.26, .20, -.60), 22: (.30, .078, -.70), 29: (.295, .048, -.70), 78: END_WAKE['handwL']}, faceL={12: gnd * .5 + DN['faceL'] * .5, 21: gnd, 78: gnd}, elbowL={20: (.7, .1, -1)}, elbowR={9: (1, -.5, .2), 50: (1, .1, .3), 78: END_WAKE['elbowR']}, footR={8: (.15, .10, .06), 16: (.16, .105, .10), 26: (.17, .070, .02), 36: END_WAKE['footR']}, footL={10: (.165, .092, .165), 18: (.17, .13, .14), 30: (.17, .095, .16), 46: END_WAKE['footL']}, pitchR={8: -45., 18: -50., 30: -14., 37: 0.}, pitchL={12: -60., 30: -48., 47: 0.}, fyawR={36: 16.}, fyawL={46: 16.}, shrugL={22: 14.}, shrugR={9: 12., 26: 12., 40: 4.})
    WW['handhL'] = 0 * A(0, 0, 0); mk('wake_wet', n, False, WW, 'from frame 0 of knocked_out, with the stream on his face; splutters and turns away to 27, the stream should stop by 28; sees who it is at 38, wipes his face 49 to 60. HOLD ENDS at 70, hand up: before that letting go breaks it off, from there on it plays by itself into pulled_up', lies_hook, sig=.8)
    # ---- up on his feet, and the hat
    n = 96; EW = {**DN, **END_WAKE}; EW['faceR'] = np.r_[nrm(A(0, .55, .85)), nrm(A(0, -.85, .55))]
    PD = keyed(EW, ID, n, pos={24: (.02, -.455, -.405), 31: (.01, -.400, -.32), 38: (.0, -.215, -.10), 46: (.0, -.055, .020), 51: (.0, -.035, .045), 58: (.012, -.030, -.012), 66: (-.012, -.022, .012), 80: (-.010, -.020, .006)}, hips={14: (-28, 3, -4), 25: (-14, 3, -3), 31: (6, 2, -2), 38: (15, 0, 0), 46: (4, 0, 0), 52: (6, 0, 2), 58: (-6, 4, -2), 66: (0, 14, 2), 80: (2, 16, 2)}, spine={26: (10, 0, 0), 36: (8, 0, 0), 46: (0, 0, 0), 58: (-4, 0, 2), 70: (2, 6, 0), 80: (2, 6, -2)}, chest={25: (12, 12, 0), 34: (7, 10, 0), 46: (2, 8, 0), 58: (-3, 0, 2), 74: (3, 8, 0), 80: (3, 8, 0)}, neck={30: (-6, 0, 0), 46: (0, 0, 0), 66: (4, 4, 0), 75: (10, 0, 0), 81: (9, 0, 0), 90: (2, 0, 0)}, head={12: (-10, 6, 3), 24: (-16, 0, 0), 36: (-14, 0, 0), 47: (-4, 0, 0), 55: (6, 22, -5), 62: (6, 18, -2), 68: (8, 10, 0), 75: (12, 0, 0), 81: (11, 0, 0), 90: (-7, -2, 2)},
        footR={27: END_WAKE['footR'], 34: (.150, .02, -.03), 36: (.145, 0, -.045), 54: (.145, 0, -.045), 58: (.14, .035, -.01), 61: (.130, .016, .040), 63: (.128, 0, .045)}, footL={26: END_WAKE['footL'], 48: (.175, 0, .075), 50: (.17, .01, .08), 55: (.15, .04, .10), 59: (.132, 0, .085)}, pitchR={27: 0., 33: 26., 40: 14., 46: 0.}, pitchL={48: 0.}, fyawL={48: 16., 59: 12.}, fyawR={54: 16., 62: 20.}, kneeL={46: .2}, kneeR={46: .2}, inworldL={0: 1., 20: 1., 32: 0.}, orientL={0: 1., 20: 1., 32: 0.}, inworldR={0: 1., 48: 1., 57: 0.}, orientR={0: 1., 47: 1., 56: 0.}, handwR={n: END_WAKE['handwR']}, faceR={n: EW['faceR']}, handwL={n: END_WAKE['handwL']}, faceL={n: EW['faceL']}, handL={0: (.10, -.32, .1), 32: (.16, -.30, .02), 42: (.20, -.26, .08), 52: (.20, -.26, .16)}, handR={52: (.03, -.18, .32), 60: (.04, -.28, .16), 70: (.10, -.05, .25)}, elbowR={46: (.8, -.6, -.2), 72: (1, -.2, .1), 84: (1, -.2, .1)}, elbowL={36: (.8, -.3, -.6), 62: (.9, -.4, -.3), 74: (1, -.2, .1), 84: (1, -.2, .1)}, curlR={14: .25, 17: .5, 20: .15, 23: .25, 27: .75, 46: .75, 52: .3, 72: .25, 84: .3}, thumbR={27: .5, 46: .5, 54: .2}, curlL={30: .3, 54: .15, 60: .55, 72: .35, 84: .35}, thumbL={54: .1, 60: .5, 84: .4}, shrugR={0: 6., 30: 10., 52: 2., 74: 16., 84: 10.}, shrugL={0: 14., 32: 4., 74: 16., 84: 12.}, reachR={0: 14., 28: 18., 50: 0.},
        jaw={14: -3., 17: 6., 21: -4., 34: 2., 48: -4., 62: 5., 66: -4.}, smileL={48: -.5, 80: -.5, n: -.1}, smileR={48: -.6, 80: -.6, n: -.25}, browL={48: -.4, 88: -.35, n: -.1}, browR={14: .1, 48: -.2, 88: -.3, n: -.2}, browa={88: -3.}, squintL={48: .5, 88: .5, n: .15}, squintR={48: .5, 88: .5, n: .15}, look={26: (0, -8), 50: (0, 0), 56: (12, 8), 64: (8, 4), 74: (0, 6), 88: (0, 0)}, blinkL=blinks(n, 34, 57, 76), blinkR=blinks(n, 34, 57, 76))
    mk('pulled_up', n, False, PD, 'hands meet at 25, on his feet at 46, sways, takes the hat at 61, on his head at 80; ends in idle. MAY BE LEFT from 56, hands apart and both feet his own: either of them moving ends the hat part, the hat bone then blends back onto his head', pulled_hook, sig=.8)
    PL = keyed(ID, ID, n, pos={0: ID['pos'], 9: (-.085, -.255, .0), 18: (-.02, -.06, -.02), 25: (.01, -.115, .02), 30: (.0, -.125, .0), 38: (.0, -.095, -.055), 46: (.0, -.045, -.030), 58: (-.01, -.025, .02), 70: (-.012, -.010, .0)}, hips={9: (18, -16, 13), 18: (4, -6, 5), 25: (22, 8, 0), 30: (12, 8, 0), 38: (-7, 6, 0), 46: (-2, 0, 0), 58: (3, -8, 0), 70: (0, 2, 2)}, spine={9: (8, -8, 10), 18: (3, 0, 4), 25: (12, 8, 0), 38: (-6, 2, 0), 48: (2, 0, 0), 58: (3, -6, 0)}, chest={9: (6, -8, 9), 18: (0, 0, 2), 25: (12, 14, 0), 38: (-4, 6, 0), 58: (3, -8, 0)}, neck={9: (2, -8, 0), 25: (-12, -6, 0), 38: (6, 0, 0)}, head={9: (10, -18, -4), 18: (6, 2, 0), 25: (-16, -8, 0), 32: (2, 0, 0), 38: (8, 0, 0), 48: (0, 0, 0), 58: (4, -16, 2), 66: (0, -4, 2), 80: (-3, 0, 5)}, look={7: (-12, 10), 18: (0, 12), 30: (0, 10), 46: (0, 0), 57: (-8, 6), 68: (0, 2)}, handL={14: (.05, -.25, .15), 58: (.06, -.25, .22)}, handR={66: (.08, -.24, .22), 76: (.05, -.35, .08)}, elbowL={24: (.9, -.7, -.1), 46: (.9, -.5, -.3)}, elbowR={9: (.9, .1, -.6), 46: (.9, -.5, -.4), 62: (.9, -.5, -.3)}, curlL={12: .15, 23: .2, 27: .75, 46: .75, 53: .25}, thumbL={12: .1, 27: .5, 53: .2}, curlR={5: .1, 9: .6, 58: .6, 63: .2}, thumbR={5: 0., 9: .6, 58: .6, 63: .2}, shrugL={14: 0., 30: 8., 50: 2.}, shrugR={9: -4., 30: 4., 58: 2.}, reachL={24: 14., 44: 10., 54: 0.}, reachR={9: 12., 30: 0., 58: 12., 66: 0.}, jaw={30: -7., 40: -4.}, smileL={34: -.2, 48: .1, 74: .35}, smileR={34: -.3, 48: .0, 74: .2}, browL={34: -.2, 50: .15}, browR={34: -.25, 50: .1}, squintL={30: .3, 38: .6, 48: 0.}, squintR={30: .3, 38: .6, 48: 0.}, blinkL=blinks(n, 11, 51, 82), blinkR=blinks(n, 11, 51, 82))
    c = mk('pull_up', n, False, PL, 'the friend: picks up the hat at 9, backs off, hands meet at 25, pulls, hands over the hat at 61; move her back by ROOT. MAY BE LEFT from 56, like pulled_up', pull_hook, sig=.8)
    a = -REV; steps(c.poses, dict(L=(.132, .085, 12), R=(-.128, .045, -20)), [('R', 12, 18, (-.190, -.12, -26), .045, 18), ('L', 17, 23, (.190, -.20, 18), .04, 16), ('R', 25, 33, (-.165, -.42, -30), .045, 18), ('L', 40, 47, (.160, -.44, 16), .035, 14), ('R', 47, 54, (-.140, -.56, -24), .035, 14), ('L', 57, 64, (.132, .085 - (END - a), 12), .035, 14), ('R', 63, 70, (-.128, .045 - (END - a), -20), .03, 12)], a)
    dry(mk, f, blinks); alone(mk, blinks); making(mk, blinks); going_down(mk, blinks, C)

# ---- nothing to drink: a shake and a slap
ROOTS = key({0: -REV, 5: -REV, 25: -.33, 90: -.33, 111: -REV, 150: -REV})      # she steps up over him and back again
SHK = lambda t: np.sin((t - 34) / 24. * 2 * np.pi * 3) * sm((t - 34) / 4.) * (1 - sm((t - 55) / 5.))
def shake_hook(S, poses):
    from paddle import kneel
    for t, c in enumerate(poses):
        w = float(sm((t - 19) / 11.) * (1 - sm((t - 88) / 12.)))
        if w <= 0: continue
        q = dict(c); kneel(S, q, (0, .17), 0, .055, .235)
        c['pos'] = np.asarray(c['pos'], float) * (1 - w) + q['pos'] * w + A(0, .02 * np.sin(np.pi * w), 0)
        for s in 'LR':
            for k in ('foot', 'pitch', 'fyaw'): c[k + s] = np.asarray(c[k + s], float) * (1 - w) + np.asarray(q[k + s], float) * w
            c['toe' + s] = float(-np.clip(c['pitch' + s], 0, 55) * .9 * (1 - w) - 20. * w); c['foot' + s] = np.asarray(c['foot' + s]) + A(0, .03 * np.sin(np.pi * w), 0)
            if w > .97: c['kneew' + s] = q['kneew' + s]
def dry(mk, f, blinks):
    n = 150; g = lambda y, z, x=.165: A(x, y, z - .13); dn = A(.10, -.35, .95, .1, -.95, -.30)
    sh = {t: g(.300 - .035 * SHK(t), .565 + .012 * SHK(t)) for t in range(32, 60, 2)}; hold_ = {28: g(.40, .50), **sh, 60: g(.30, .565)}
    c = keyed(ID, ID, n, hips={20: (4, 0, 0), 31: (15, 0, 0), 60: (14, 0, 0), 66: (9, -10, 0), 71: (16, 10, 0), 78: (13, 12, 0), 82: (15, -10, 0), 90: (10, 0, 0), 104: (4, 0, 0)}, spine={20: (4, 0, 0), 31: (12, 0, 0), 86: (9, 0, 0), 102: (4, 0, 0)}, chest={31: (11, 0, 0), 60: (10, 0, 0), 66: (6, -22, 0), 71: (9, 14, 0), 77: (9, 18, 0), 82: (10, -14, 0), 88: (6, 0, 0)}, neck={10: (8, 0, 0), 31: (-14, 0, 0), 86: (-10, 0, 0), 104: (4, 0, 0)}, head={10: (12, 0, 0), 31: (5, 0, 0), 60: (6, 0, 6), 66: (4, 6, 4), 71: (3, -6, 0), 78: (3, -8, 0), 82: (3, 6, 0), 90: (0, 0, 8), 108: (8, 0, 0), 135: (8, 0, 4)},
        inworldL={22: 0., 30: 1., 86: 1., 97: 0.}, inworldR={22: 0., 30: 1., 86: 1., 97: 0.}, orientL={22: 0., 30: 1., 86: 1., 96: 0.}, orientR={22: 0., 30: 1., 86: 1., 96: 0.},
        handwL={0: g(.40, .45), **hold_, 88: g(.32, .54), n: g(.40, .45)}, handwR={0: g(.40, .45), **hold_, 66: g(.66, .40, .44), 69: g(.52, .58, .36), 71: g(.415, .635, .285), 73: g(.590, .620, .13), 77: g(.62, .56, -.14), 79.5: g(.56, .60, -.21), 82: g(.475, .630, -.180), 84: g(.630, .59, .0), 86.5: g(.62, .53, .2), 89: g(.54, .44, .28), n: g(.40, .45)},
        faceL={0: dn, n: dn}, faceR={0: dn, 60: dn, 66: A(.35, .75, .55, -.9, 0, .4), 71: A(-.10, .30, .95, -.98, -.15, 0), 77: A(-.55, .25, .75, -.8, -.2, -.5), 82: A(-.15, .25, .95, -.95, -.15, -.2), 90: dn, n: dn}, elbowL=A(1, -.1, -.4), elbowR=A(1, -.1, -.4), curlL={30: .35, 90: .3}, curlR={30: .35, 60: .35, 66: .08, 84: .08, 96: .25}, thumbR={66: .1, 84: .1}, reachL={31: 14., 86: 10., 98: 0.}, reachR={31: 14., 66: 4., 71: 18., 82: 16., 98: 0.}, shrugR={66: 12., 74: 2.}, jaw={30: -4., 38: 5., 56: 3., 60: -4., 71: -6., 86: -4.}, browL={30: .3, 58: .4, 66: -.25, 82: -.2, 92: .4, 120: .1}, browR={30: .3, 58: .5, 66: -.3, 82: -.3, 92: .4, 120: .0}, smileL={30: -.3, 82: -.3, 100: 0.}, smileR={30: -.3, 82: -.35, 100: -.05}, squintR={66: .4, 84: .4, 92: 0.}, squintL={66: .4, 84: .4, 92: 0.}, look={30: (0, 8), 90: (0, 8), 120: (0, 8)}, blinkL=blinks(n, 14, 61, 98, 128), blinkR=blinks(n, 14, 61, 98, 128))
    p = mk('shake_slap', n, False, c, 'the friend with nothing to drink: steps up, kneels astride, shakes his shoulders 34 to 58, slaps at 71 and 82, is back where she stood at 114; move her by ROOTS', shake_hook, sig=.7)
    a = -REV; d = a + .33
    fe = Feet(n, dict(L=(.132, .085, 12), R=(-.128, .045, -20)), [('L', 3, 9, (.245, .30, 14), .05, 14), ('R', 8, 14, (-.245, .44, -14), .05, 14), ('L', 13, 19, (.245, .56, 12), .04, 12), ('R', 40, 46, (-.245, .34, -14), 0, 0), ('L', 40, 46, (.245, .42, 12), 0, 0), ('R', 97, 103, (-.235, .16, -20), .05, 14), ('L', 102, 108, (.200, .10, 14), .05, 14), ('R', 107, 113, (-.128, .045, -20), .04, 14), ('L', 112, 118, (.132, .085, 12), .03, 12)])
    lean = fe.put(p.poses, loop=False, lead=3, sig=3.)
    for t, q in enumerate(p.poses):
        for s in 'LR': q['foot' + s] = q['foot' + s] - A(0, 0, a - float(ROOTS(t)[0]))
    # he
    EW = {**DN, **END_WAKE}; EW['faceR'] = np.r_[nrm(A(0, .55, .85)), nrm(A(0, -.85, .55))]; hs = {t: A(8 + 5 * SHK(t - 1), 20 - 18 * sm((t - 32) / 26.) + 10 * SHK(t - 3), -5 + 5 * SHK(t - 2)) for t in range(32, 62, 2)}; cs = {t: A(4 + 4.5 * SHK(t), 4, -3) for t in range(32, 62, 2)}; gnd = A(.55, -.05, -.83, 0, -1, 0)
    c = keyed(DN, EW, n, chest={**cs, 62: DN['chest'], 100: (6, 0, -2), 110: (15, 6, 0), 122: (12, 4, 2)}, head={30: DN['head'], **hs, 62: (10, 2, -5), 70: (10, 2, -5), 72.5: (8, -40, 8), 75: (8, -44, 8), 81: (8, -38, 6), 83.5: (8, 34, -6), 86: (8, 36, -6), 95: (6, 14, 0), 106: (-6, 4, 0), 114: (-6, 6, 3), 124: (8, 14, 6), 133: (4, 10, 4), 141: (-12, 0, 0)}, neck={96: DN['neck'], 108: (14, 0, 0), 118: (2, 0, 0), 126: (8, 2, 0), 138: (0, 0, 0)}, pos={98: DN['pos'], 112: (.01, -.450, -.415), 122: (.02, -.455, -.410)}, hips={98: DN['hips'], 108: (-70, 6, -4), 118: (-40, 4, -6), 126: (-31, 4, -5)}, spine={98: DN['spine'], 108: (18, 0, 0), 120: (12, 0, 0)},
        jaw={0: 6., 71: 7., 74: 12., 84: 13., 89: 4., 96: 9., 106: -4., 124: 7., 138: -4.}, blinkL={0: 1., 86: 1., 91: .25, 94: 1., 99: 1., 103: 0., 108: 0., 110: 1., 113: 0.}, blinkR={0: 1., 87: 1., 92: .4, 94: 1., 100: 1., 104: 0., 108: 0., 110: 1., 113: 0.}, squintL={82: 0., 86: 1., 99: .8, 106: 0., 120: .7}, squintR={82: 0., 86: 1., 99: .8, 106: 0., 120: .5}, wideL={101: 0., 105: .7, 112: 0.}, wideR={101: 0., 105: .7, 112: 0.}, browL={82: .05, 86: -.6, 98: -.4, 105: .5, 116: -.4}, browR={82: 0., 86: -.6, 98: -.4, 105: .5, 116: -.1}, browa={82: -2., 86: -9., 105: -2., 118: -6.}, smileL={84: -.2, 88: -.7, 105: -.2, 120: -.5}, smileR={84: -.25, 88: -.7, 105: -.2, 120: -.7}, look={100: (0, 0), 106: (0, -12), 122: (4, 4), 140: (0, -10)},
        inworldR={98: 1., 107: 0., 132: 0., 143: 1.}, orientR={98: 1., 106: 0., 134: 0., 143: 1.}, handR={0: (.2, .1, .1), 107: (.05, .0, .30), 118: (.03, .06, .32), n: (.05, -.02, .34)}, inheadR={106: 0., 115: 1., 130: 1., 138: 0.}, handhR={0: (.13, .02, .27), 115: (.145, .02, .27), 119: (.15, .05, .26), 123: (.15, .00, .27), 127: (.15, .05, .26), 131: (.16, .01, .27), n: (.26, .0, .27)}, wristR={106: (-20, 0, 0), 116: (-35, 0, 0), 130: (-35, 0, 0), 142: (0, 0, 0)}, curlR={104: .2, 128: .2, 143: .15}, handwR={98: DN['handwR'], 128: END_WAKE['handwR'], n: END_WAKE['handwR']}, faceR={98: DN['faceR'], 128: EW['faceR'], n: EW['faceR']},
        handwL={96: DN['handwL'], 102: (.24, .20, -.62), 107: (.30, .072, -.70), 113: (.295, .048, -.70), n: END_WAKE['handwL']}, faceL={98: DN['faceL'], 106: gnd, n: gnd}, elbowL={106: (.7, .1, -1)}, elbowR={106: (1, -.4, .2), 130: (1, -.3, .3), n: END_WAKE['elbowR']}, footR={98: DN['footR'], 107: (.16, .05, .05), 116: END_WAKE['footR']}, footL={102: DN['footL'], 112: (.17, .075, .13), 122: END_WAKE['footL']}, pitchR={98: -52., 108: -20., 116: 0.}, pitchL={102: -60., 112: -34., 122: 0.}, fyawR={98: 46., 116: 16.}, fyawL={102: 34., 122: 16.}, shrugL={106: 14.}, shrugR={118: 10., 130: 10.})
    mk('wake_dry', n, False, c, 'from frame 0 of knocked_out: shaken 34 to 58, slapped at 71 and 82, eyes open at 103, rubs his cheek 115 to 131. HOLD ENDS at 143, hand up: before that letting go breaks it off, from there on it plays by itself into pulled_up; ends where wake_wet ends', lies_hook, sig=.7)

# ---- alone
def eul(M): x = np.arcsin(np.clip(-M[1, 2], -1, 1)); return np.degrees(A(x, np.arctan2(M[0, 2], M[2, 2]), np.arctan2(M[1, 0], M[1, 1])))
def alone(mk, blinks):
    n = 168; U = key({0: (-.05, .035, -1), 6: (-.05, .06, -1), 14: (.04, .33, -.94), 21: (.11, .52, -.85), 29: (.16, .54, -.82), 40: (.18, .52, -.83), 52: (.18, .56, -.80), 66: (.30, .62, -.68), 76: (.36, .60, -.62), 88: (.26, .90, -.30), 102: (.12, 1, .10), 114: (.02, 1, .16), 124: (0, 1, .02), 134: (0, 1, -.04), n: (0, 1, .02)}); W = key({0: (.0, 1, .035), 6: (.12, 1, .06), 17: (.78, .62, .12), 29: (1, .05, .22), 52: (1, -.02, .26), 76: (.96, -.15, .42), 88: (.86, -.12, .60), 102: (.62, -.1, .78), 114: (.32, -.1, .95), 126: (.08, 0, 1), n: (0, 0, 1)})
    HP = key({0: HATG[0], 74: HATG[0], 82: (.72, .20, .16), 92: (.60, .55, .24), 104: (.48, .85, .36), 114: (.36, 1.12, .34), 122: (.12, 1.46, .16)}); HE = key({0: (0, HATG[1], 0), 74: (0, HATG[1], 0), 82: (6, 190, 14), 92: (8, 170, 16), 104: (8, 120, 8), 114: (10, 50, 0), 122: (14, 4, 0)}); RM = A(-.255, .135, -.395)
    def hook(S, poses):
        for t, c in enumerate(poses):
            u = nrm(U(t)); w = W(t); w = nrm(w - u * (w @ u)); c['hips'] = eul(np.stack([np.cross(u, w), u, w], 1))
        for t, c in enumerate(poses):
            P = S.pose(c); Rh, ph = P['head']; on = ph + Rh @ (S.J['hat'] - S.J['head']); pw, Rw = HP(t), E(HE(t)); k = sm((t - 117) / 11.); Rw = part(Rw, Rh, k); pw = pw * (1 - k) + (on + Rh @ A(0, .10, .02) * (1 - sm((t - 126) / 7.))) * k
            for s, q, k in (('R', RM if t < 98 else RM * (1 - sm((t - 98) / 10.)) + RIM['right'] * sm((t - 98) / 10.), sm((t - 70) / 5.) * (1 - sm((t - 134) / 9.))), ('L', RIM['own'], sm((t - 106) / 9.) * (1 - sm((t - 134) / 9.)))):
                p, d, m = rim(pw, Rw, q, sm((t - 98) / 12.)); M = MR if s == 'R' else 1.; hold(c, s, p * M, d * M, m * M, k); c['inworld' + s] = max(float(c['inworld' + s]), k); c['orient' + s] = max(float(c['orient' + s]), k)
            hat_world(S, c, P, pw, Rw)
    gnd = A(.45, -.05, -.85, 0, -1, 0); co = {}
    for a, k in ((32, 1.), (38, .8), (46, 1.1)): co.update({a - 2: A(4, 0, 0), a: A(4 + 15 * k, 0, 0), a + 3: A(6, 0, 0)})
    c = keyed(DN, ID, n, pos={6: DN['pos'], 17: (.03, -.415, -.385), 29: (.05, -.425, -.36), 52: (.05, -.425, -.35), 66: (.08, -.424, -.32), 78: (.10, -.410, -.28), 88: (.07, -.335, -.20), 100: (.03, -.215, -.10), 112: (.0, -.06, .0), 122: (.005, -.035, .025), 134: (.004, -.020, .0)}, spine={10: (12, 10, 0), 22: (8, 6, -4), 28: (6, 0, -6), **{t: v * .6 + A(2, 0, -5) for t, v in co.items()}, 60: (8, 6, -6), 76: (16, 10, -6), 90: (14, 6, 0), 104: (10, 0, 0), 118: (2, 0, 0), 132: (3, 0, 0)}, chest={10: (10, 10, 0), 22: (6, 4, -4), 28: (4, 0, 0), **co, 60: (8, 14, 0), 68: (6, 2, 0), 76: (14, 16, 0), 90: (10, 6, 0), 104: (8, 0, 0), 118: (2, 0, 0), 132: (4, 0, 0)},
        neck={8: (10, 14, 0), 20: (4, 6, 4), 30: (12, 0, 0), 48: (14, 0, 0), 56: (-2, 6, 0), 76: (4, 6, 0), 104: (0, 0, 0), 124: (12, 0, 0), 134: (8, 0, 0), 146: (2, 0, 0)}, head={8: (12, 30, -4), 20: (6, 14, 6), 28: (4, 0, 4), 32: (20, 0, 4), 35: (8, 0, 4), 38: (20, 4, 4), 41: (8, 2, 4), 46: (22, 0, 4), 50: (8, 0, 2), 56: (-14, -16, 4), 62: (-6, 10, 4), 68: (0, 26, 2), 76: (6, 8, 0), 90: (4, 0, 0), 104: (4, 4, 0), 114: (6, 0, 0), 124: (12, 0, 0), 134: (9, 0, 0), 146: (-6, 6, 3), 156: (0, -10, 2)},
        jaw={8: 0., 20: 4., 29: -4., 32: 17., 35: 0., 38: 14., 41: 0., 46: 19., 51: 2., 58: 8., 70: 2., 76: -4., 96: -7., 112: -4., 126: 3., 140: -4.}, blinkL={0: 1., 50: 1., 55: .45, 59: 1., 62: .35, 70: .1, 76: 0., 100: 0., 102: 1., 105: 0., 122: 0., 124: 1., 130: 1., 133: 0.}, blinkR={0: 1., 51: 1., 56: .6, 59: 1., 63: .5, 70: .1, 76: 0., 100: 0., 102: 1., 105: 0., 122: 0., 124: 1., 130: 1., 133: 0.}, squintL={26: 0., 32: 1., 50: .8, 74: .5, 96: .4, 150: .2}, squintR={26: 0., 32: 1., 50: .8, 74: .6, 96: .5, 150: .3}, browL={20: -.1, 32: -.5, 50: -.3, 58: .3, 76: .0, 110: -.1}, browR={20: -.1, 32: -.5, 50: -.3, 58: .0, 76: -.2, 110: -.2}, smileL={32: -.5, 60: -.4, 100: -.3, 140: -.1}, smileR={32: -.5, 60: -.4, 100: -.4, 140: -.2}, look={52: (0, 0), 60: (-8, 6), 68: (12, 8), 78: (4, 8), 110: (0, 0)},
        handwL={5: DN['handwL'], 14: (.27, .26, -.66), 22: (.29, .10, -.72), 27: (.30, .060, -.72), 84: (.30, .060, -.68), 92: (.36, .34, -.24), 104: (.40, .66, .10), n: (.2, .7, .2)}, faceL={8: DN['faceL'], 22: gnd, 86: gnd, 100: A(.5, .2, .8, 0, -1, .2), n: A(.5, .2, .8, 0, -1, .2)}, inworldL={0: 1., 124: 1., 126: 0., n: 0.}, orientL={0: 1., 124: 1., 126: 0.}, elbowL={8: (.9, .3, -.3), 20: (.1, .7, -1), 84: (.1, .7, -1), 104: (.9, -.5, -.3), 118: (1, -.2, .1)},
        handwR={4: DN['handwR'], 14: (.10, .34, -.62), 24: (-.24, .22, -.42), 30: (-.28, .07, -.44), 48: (-.28, .055, -.44), 53: (-.36, .12, -.36), 57: (-.44, .055, -.46), 60: (-.44, .11, -.34), 63: (-.50, .055, -.24), 66: (-.44, .11, -.18), 69: (-.44, .06, -.10), n: (-.44, .30, -.1)}, faceR={5: DN['faceR'], 16: A(-.5, .3, -.6, -.4, -.6, 0), 28: A(-.85, -.08, .3, 0, -1, 0), 50: A(-.85, -.08, .3, 0, -1, 0), 60: A(-.95, -.08, .1, 0, -1, 0), 69: A(-.9, -.05, .5, 0, -1, 0), n: A(-.9, -.05, .5, 0, -1, 0)}, inworldR={0: 1., 124: 1., 126: 0., n: 0.}, orientR={0: 1., 124: 1., 126: 0.}, elbowR={14: (.9, .4, .2), 30: (.8, .5, -.2), 66: (.8, .5, -.2), 104: (.9, -.5, -.3), 118: (1, -.2, .1)}, curlR={28: .15, 50: .15, 60: .1, 69: .15, 76: .6, 104: .5, 120: .25}, thumbR={72: .1, 77: .6, 110: .3}, spreadR={50: 0., 57: .3, 69: .3, 78: 0.}, curlL={16: .2, 26: .12, 84: .12, 104: .3, 118: .35}, shrugL={26: 15., 82: 13., 98: 2., 122: 14., 138: 6.}, shrugR={57: 10., 72: 8., 98: 2., 122: 14., 138: 6.}, reachR={52: 0., 62: 16., 82: 8., 98: 0.}, reachL={100: 0.},
        footL={6: DN['footL'], 20: (.17, .06, .10), 30: (.19, .045, .06), 72: (.19, .045, .04), 84: (.16, .035, -.16), 90: (.140, .02, -.24), 103: (.140, .015, -.24), 109: (.145, .05, -.06), 116: (.132, 0, .085)}, footR={4: DN['footR'], 16: (.06, .13, .06), 28: (-.05, .075, .02), 66: (-.05, .070, .00), 78: (.06, .06, .02), 88: (.128, 0, .045)}, pitchL={6: -60., 20: -20., 30: 0., 72: 0., 84: 60., 90: 74., 103: 70., 111: 25., 117: 0.}, pitchR={4: -52., 16: -30., 28: -10., 66: -5., 88: 0.}, fyawL={6: 34., 28: 70., 72: 70., 90: 35., 116: 12.}, fyawR={4: 46., 16: 0., 28: -55., 66: -50., 88: 20.}, kneeL={24: .1, 72: .1, 90: .1, 116: .12}, kneeR={20: -.2, 30: -.2, 70: 0., 88: .2, 116: .12}, toeL={72: 0., 88: -50., 103: -50., 114: 0.})
    mk('wake_alone', n, False, c, 'wakes by himself: rolls over to 29, coughs at 32, 38 and 46, feels about for the hat from 53, has it at 75, on his feet at 114, hat on at 133', hook, sig=.8, soft=.9)

# ---- both hands at something
def low_hook(S, poses):
    from paddle import kneel
    for i, c in enumerate(poses): kneel(S, c, (0, .13), 0, .045 + .006 * np.sin(2 * np.pi * i / (len(poses) - 1)), .135)
def making(mk, blinks):
    from clips import osc
    n = 96; z = lambda b, *g: (lambda t: np.asarray(b, float) + sum(q(t) for q in g)); T = lambda t: 2 * np.pi * t / n
    pull = lambda t: max(0., np.cos(T(t) - .4)) ** 6      # once a round everything is drawn tight
    def work(cl, cr, r):      # the left holds, the right goes round it three times and draws tight
        ph = lambda t: 3 * T(t); go = lambda t: 1 - pull(t)
        return (lambda t: cl + A(.045, .012, .0) * pull(t) + A(.004, .006, .004) * np.sin(ph(t)) * go(t)), (lambda t: cr + (A(.010 * np.sin(ph(t)), r * np.cos(ph(t)), r * np.sin(ph(t)))) * go(t) + A(.055, .030, .010) * pull(t))
    def one(name, base, cl, cr, r, note, hook=None):
        L, R_ = work(cl, cr, r); tw = lambda t: np.sin(3 * T(t)) * (1 - pull(t)); b = dict(ID); b.update(base); g = lambda k, *q: z(b[k], *q)
        b.update(handwL=L, handwR=R_, inworldL=1., inworldR=1., orientL=1., orientR=1., faceL=lambda t: A(-.62, .05, .75, -.65, .55, -.45) + A(.0, .06, 0, 0, 0, .10) * tw(t), faceR=lambda t: A(-.70, -.12, .70, -.55, -.65, -.45) + A(0, -.25, .1, .12, .15, 0) * tw(t), elbowL=A(1, -.45, -.3), elbowR=A(1, -.35, -.35), curlL=lambda t: .60 + .06 * pull(t), curlR=lambda t: .52 + .10 * np.cos(3 * T(t)) * (1 - pull(t)) + .15 * pull(t), thumbL=.55, thumbR=lambda t: .5 + .08 * np.sin(3 * T(t)), reachL=8., reachR=8., shrugL=lambda t: 3 + 5 * pull(t), shrugR=lambda t: 3 + 6 * pull(t),
            chest=g('chest', lambda t: A(-3.5, 0, 0) * pull(t) + A(.5, 1.2, .6) * tw(t)), spine=g('spine', osc(n, (.8, 0, .8), .1)), hips=g('hips', osc(n, (.6, 0, 1.), 0.)), pos=g('pos', osc(n, (.006, 0, .002), .05), osc(n, (0, .003, 0), 0., 2)), head=g('head', lambda t: A(2, 0, 7) * sm((t % n - 20) / 14.) * (1 - sm((t % n - 66) / 14.)) + A(-3, 0, 0) * pull(t)), browL=lambda t: -.10 - .35 * pull(t), browR=lambda t: .10 - .5 * pull(t), browa=-3., squintL=lambda t: .25 + .4 * pull(t), squintR=lambda t: .25 + .4 * pull(t), jaw=lambda t: -5 + 0 * t, smileL=lambda t: -.1 - .3 * pull(t), smileR=lambda t: -.05 - .35 * pull(t), blinkL=blinks(n, 24, 78), blinkR=blinks(n, 24, 78)); mk(name, n, True, b, note, hook)
    one('make', dict(pos=A(0, -.022, .0), hips=A(3, 0, 0), spine=A(5, 0, 0), chest=A(5, 0, 0), neck=A(8, 0, 0), head=A(16, 2, 0), look=A(0, 12), footL=A(.150, 0, .085), footR=A(.150, 0, .035), fyawL=14., fyawR=20.), A(.098, .700, .270), A(.100, .728, .285), .036, 'both hands at something in front of the belly: three turns round it, then drawn tight at 6 and again after 96')
    one('make_low', dict(hips=A(24, 0, 0), spine=A(15, 0, 0), chest=A(10, 0, 0), neck=A(-4, 0, 0), head=A(8, 2, 0), look=A(0, 12)), A(.098, .175, .455), A(.100, .203, .470), .034, 'the same on his knees, bent over the ground in front of him', low_hook)

# ---- going down
def ends_on(c, ref, last, hair=None):
    """The clip's last frame is exactly the first of ref, cloth and all: over its last frames what swings is led there.
    hair: {frame: 0..1}, how far the back hair already lies as it will at the end, so that it isn't swung through the ground."""
    from rig import part_of; own = c.solve
    def solve(S):
        fr, info = own(S); end = ref.solve(S)[0][0]; n = len(fr) - 1
        if hair:
            He, he = end['head']; k = key({**hair, n: 0.})
            for i in range(n):
                w = float(np.clip(k(i), 0, 1)); Rh, ph = fr[i]['head']
                if w > 0:
                    for b in ('hair_B_1', 'hair_B_2'): R, p_ = fr[i][b]; Q, q = end[b]; fr[i][b] = (part_of(R, Rh @ He.T @ Q, w), p_ * (1 - w) + (ph + Rh @ He.T @ (q - he)) * w)
        for i in range(n - last, n + 1):
            w = float(sm((i - n + last) / last))
            for b in fr[i]: R, p = fr[i][b]; Q, q = end[b]; fr[i][b] = (part_of(R, Q, w), p * (1 - w) + q * w) if i < n else (Q.copy(), q.copy())
        return fr, info
    c.solve = solve
def hat_off(leave, path, turn):
    """The hat stays on until `leave`, then goes its own way through the world to where it lies."""
    P, Q = key(path), key(turn)
    def hook(S, poses):
        for t, c in enumerate(poses):
            if t <= leave: continue
            D = S.pose(c); Rh, ph = D['head']; on = ph + Rh @ (S.J['hat'] - S.J['head']); w = sm((t - leave) / 4.); hat_world(S, c, D, on * (1 - w) + P(t) * w, part(Rh, E(Q(t)), w))
    return hook
def going_down(mk, blinks, C):
    ko = next(c for c in C if c.name == 'knocked_out'); zero = both(dict(DN)); n = 36
    arms = dict(inworldL={0: 0., 15: 0., 27: 1.}, inworldR={0: 0., 14: 0., 25: 1.}, orientL={0: 0., 15: 0., 27: 1.}, orientR={0: 0., 14: 0., 25: 1.}, handwL={0: (.30, .30, -.40), 16: (.32, .45, -.45), 23: (.26, .47, -.52), 29: DN['handwL']}, handwR={0: (.42, .40, -.60), 14: (.42, .52, -.55), 20: (.52, .42, -.78), 25: (.50, .080, -.90), 28: (.495, .100, -.892), 31: DN['handwR']}, faceL=DN['faceL'], faceR=DN['faceR'])
    # The knees go first and he sits down hard; the rest follows, head last.
    c = mk('collapse', n, False, keyed(ID, zero, n, **arms,
        pos={3: (.012, -.030, .012), 7: (.010, -.150, .010), 12: (.0, -.330, -.110), 16: (.0, -.440, -.235), 18: (0, -.430, -.265), 24: (0, -.444, -.372), 27: (0, -.428, -.404), 31: (0, -.437, -.414)}, hips={3: (5, 2, 3), 7: (13, 0, 2), 12: (6, 0, 0), 16: (-14, 0, 0), 20: (-42, 0, 1), 25: (-85, 0, 3), 28: (-89, 0, 3), 32: (-87.5, 0, 3)}, spine={3: (5, 0, 2), 8: (8, 0, 2), 13: (10, 0, 0), 17: (22, 0, -2), 22: (14, 0, -3), 27: (3, 0, -3)}, chest={3: (4, 0, 1), 9: (8, 0, 2), 14: (8, 0, 0), 18: (18, 0, -2), 23: (12, 2, -3), 28: (2, 4, -3)},
        neck={4: (6, 0, 2), 10: (0, 0, 4), 15: (4, 0, 2), 19: (22, 0, 0), 24: (22, 4, -2), 27: (12, 8, -3), 30: (19, 8, -3)}, head={4: (6, 0, 4), 10: (-6, 0, 8), 15: (2, 0, 4), 19: (22, 0, 0), 24: (16, 6, -2), 27: (2, 14, -4), 30: (13, 18, -5)},
        footL={13: ID['footL'], 18: (.150, .018, .120), 23: (.166, .150, .150), 27: (.165, .110, .167)}, footR={14: ID['footR'], 19: (.140, .015, .080), 24: (.152, .130, .100), 28: (.150, .100, .112)}, pitchL={4: 0., 9: 14., 13: 0., 18: -16., 24: -64.}, pitchR={4: 0., 9: 18., 14: 0., 19: -14., 25: -56.}, fyawL={13: 12., 26: 34.}, fyawR={14: 20., 27: 46.}, toeL=0., toeR=0., kneeL={0: ID['kneeL'], 8: .30, 26: DN['kneeL']}, kneeR={0: ID['kneeR'], 8: .30, 26: DN['kneeR']},
        handL={5: (.10, -.33, .10), 12: (.20, -.10, .10), 17: (.22, -.12, .10), n: (.2, -.1, .2)}, handR={5: (.10, -.34, .08), 12: (.22, -.04, .06), 17: (.24, -.02, .04), n: (.24, 0, .1)}, elbowL={12: (.7, -.4, -.7), 28: DN['elbowL']}, elbowR={12: (.7, -.4, -.7), 25: DN['elbowR']}, shrugL={4: -4., 12: 6., 17: 14.}, shrugR={4: -4., 12: 6., 17: 14.},
        blinkL={0: 0., 3: .55, 5: .35, 9: .8, 14: 1.}, blinkR={0: 0., 3: .6, 5: .45, 9: .9, 13: 1.}, jaw={4: 2., 10: 8., 17: 13., 20: 4., 26: 12., 30: 6.}, look={3: (0, -4), 9: (0, -20), 20: (0, -20), 30: (0, 0)}, smileL={8: -.2}, smileR={8: -.3}, browL={5: .4, 14: .1}, browR={5: .4, 14: .05}),
        'from idle: knees give at 5, sits at 16, back down at 25, head at 27. The hat leaves his head at 17, lands at 26 and rolls to its place by 35. Its last frame is frame 0 of knocked_out',
        hat_off(16, {0: (.05, 1.0, -.1), 17: (.04, .90, -.06), 21: (.32, .76, .16), 25: (.60, .30, .27), 26: (.635, .37, .28), 28: (.68, .355, .28), 30: (.71, .285, .26), 33: (.735, .14, .22), n: HATG[0]}, {0: (0, 0, 0), 17: (10, 0, 0), 21: (30, 40, -20), 25: (16, 95, -52), 27: (10, 120, -58), 30: (4, 158, -40), 33: (0, 186, -9), 34.5: (0, 193, 3), n: (0, HATG[1], 0)}), sig=.6)
    ends_on(c, ko, 9)
    # From high up: nothing is broken by the legs. Frame 0 is the moment the boots touch.
    n = 30; F0 = {**ID, **both(dict(pos=A(0, -.050, -.02), hips=A(-6, 2, 0), spine=A(-6, 0, 0), chest=A(-8, 0, 0), neck=A(8, 0, 0), head=A(16, 0, 0), footL=A(.150, 0, .100), footR=A(.150, 0, .040), pitch=14., knee=.25, handL=A(.32, .20, .04), handR=A(.31, .14, .06), elbow=A(.5, -.7, -.6), curl=.0, spread=1., thumb=-.3, shrug=20., jaw=16., wide=1., brow=1., browa=-14., smile=-.5, look=A(0, -12)))}
    c = mk('collapse_hard', n, False, keyed(F0, zero, n, inworldL={0: 0., 6: 0., 13: 1.}, inworldR={0: 0., 5: 0., 11: 1.}, orientL={0: 0., 6: 0., 13: 1.}, orientR={0: 0., 5: 0., 11: 1.}, handwL={0: (.40, .55, -.45), 7: (.44, .50, -.55), 11: (.36, .52, -.60), 16: (.07, .365, -.565), 18: (.055, .372, -.56), 22: DN['handwL']}, handwR={0: (.45, .60, -.60), 6: (.48, .50, -.70), 10: (.50, .085, -.89), 13: (.50, .150, -.885), 17: (.49, .080, -.89), 20: DN['handwR']}, faceL=DN['faceL'], faceR=DN['faceR'],
        pos={2: (0, -.210, -.05), 4: (0, -.385, -.130), 6: (0, -.445, -.240), 9: (0, -.446, -.385), 12: (0, -.395, -.420), 16: (0, -.440, -.416), 19: (0, -.431, -.415), 22: DN['pos']}, hips={2: (14, 0, 0), 4: (8, 0, 0), 6: (-32, 0, 0), 9: (-86, 0, 2), 12: (-93, 0, 4), 16: (-87, 0, 3), 20: DN['hips']}, spine={2: (18, 0, 0), 4: (30, 0, 0), 7: (18, 0, -2), 10: (0, 0, -3), 13: (10, 0, -3), 17: (4, 0, -3), 21: DN['spine']}, chest={2: (16, 0, 0), 4: (26, 0, 0), 7: (16, 0, -2), 10: (-4, 3, -3), 13: (8, 4, -3), 18: DN['chest']},
        neck={2: (20, 0, 0), 5: (28, 0, 0), 8: (24, 0, 0), 10.5: (8, 4, 0), 13: (24, 8, -3), 17: (14, 8, -3), 21: DN['neck']}, head={2: (18, 0, 0), 5: (30, 0, 0), 8: (20, 0, 0), 10.5: (6, 4, 0), 13: (18, 12, -3), 17: (8, 21, -5), 21: DN['head']}, footL={3: (.150, 0, .100), 6: (.160, .03, .150), 9: (.172, .270, .100), 14: (.168, .130, .165), 17: (.165, .108, .166), 20: DN['footL']}, footR={3: (.150, 0, .040), 6: (.155, .02, .100), 9.5: (.168, .230, .060), 14.5: (.150, .118, .108), 17.5: (.150, .100, .110), 21: DN['footR']}, pitchL={2: 0., 4: 0., 9: -50., 14: -64., 18: -60.}, pitchR={2: 0., 4: 0., 9: -44., 14: -56., 18: -52.}, fyawL={4: 12., 13: 34.}, fyawR={4: 20., 13: 46.}, toeL=0., toeR=0., kneeL={3: .45, 12: DN['kneeL']}, kneeR={3: .45, 12: DN['kneeR']},
        handL={3: (.24, -.08, .20), n: (.2, 0, .1)}, handR={3: (.24, -.12, .20), n: (.2, 0, .1)}, elbowL={9: (.8, -.3, -.4), 16: DN['elbowL']}, elbowR={9: (.6, -.6, -.2), 14: DN['elbowR']}, curlL={9: .1, 16: .30}, curlR={9: .1, 16: .42}, spreadL={10: .6, 16: .1}, spreadR={10: .6, 16: .1}, thumbL={14: .2}, thumbR={14: .25}, shrugL={3: 16., 14: 2.}, shrugR={3: 16., 14: 6.}, wideL={2: 0.}, wideR={2: 0.}, blinkL={1: 0., 3: 1.}, blinkR={1: 0., 3: 1.}, squintL={2: 0., 4: 1., 11: 1., 16: 0.}, squintR={2: 0., 4: 1., 11: 1., 16: 0.}, jaw={3: -4., 9: 17., 13: 9., 18: 6.}, browL={4: -.7, 11: -.5, 18: .05}, browR={4: -.7, 11: -.5, 18: 0.}, browa={4: -10., 18: -2.}, smileL={4: -.9, 18: -.15}, smileR={4: -.9, 18: -.25}, look={4: (0, 0)}),
        'frame 0 is the moment the boots touch, after the clip fall: folds up by 4, on his back at 9, bounces once at 12, still from 22. The hat jumps off at once, lands at 15 and lies still at 26. Its last frame is frame 0 of knocked_out',
        hat_off(0, {0: (.0, 1.40, -.02), 2: (.02, 1.33, .05), 6: (.22, 1.22, .14), 11: (.50, .72, .30), 15: (.62, .255, .30), 17: (.66, .30, .28), 21: (.72, .150, .22), 23: (.735, .108, .20), 26: HATG[0], n: HATG[0]}, {0: (0, 0, 0), 6: (-28, 40, 20), 11: (-20, 110, 48), 15: (6, 150, 48), 17: (6, 166, 34), 21: (0, 190, 9), 23: (0, 197, -5), 26: (0, HATG[1], 0), n: (0, HATG[1], 0)}), sig=.45, soft=1.2)
    ends_on(c, ko, 9, {0: 0., 6: 0., 8.5: 1., 13: 1., 18: 0.})
