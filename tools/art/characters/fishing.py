"""Fishing: a 2.4 m pole, right hand 0.27 m from the butt, left hand 0.18 m below it. She faces the water (z); her right is -x.
The pole lies at one fixed place in the right hand in every clip. The carry bone lies on it too: origin at the right hand, z towards the tip, y up."""
import numpy as np
from sdf import A, nrm
from rig import MXM, axis, D2R
from emotes import soften, elbows, IDLE
ROLL = dict(L=-32., R=0.)
K, GAP, R_, OB = 1.12, .18, .017, 28 * D2R      # hand size, distance between the hands, radius of the pole, how slantwise it lies in the fist

def grip(c, s, pt, D, roll=0.):
    m = np.eye(3) if s == 'L' else MXM; q, D = m @ pt, nrm(m @ D); n = axis(D, roll * D2R) @ A(-1, 0, 0); n = nrm(n - D * (n @ D)); d0 = np.cross(D, n); d = d0 * np.cos(OB) + D * np.sin(OB)
    c['handw' + s] = q - d * .070 * K - n * (.019 * K + R_); c['face' + s] = np.r_[d, n]
def rod(S, poses):
    for c in poses:
        D = nrm(np.asarray(c['way'], float)); g = np.asarray(c['grip'], float); grip(c, 'R', g, D, ROLL['R']); lw = c['onL']
        if lw > 1e-4 or 'handwL' not in c:
            keep = c.get('handwL'); f = c.get('faceL'); grip(c, 'L', g - D * GAP, D, ROLL['L'])
            if lw < 1 and keep is not None: c['handwL'] = c['handwL'] * lw + np.asarray(keep) * (1 - lw); c['faceL'] = c['faceL'] * lw + np.asarray(f) * (1 - lw)
        c['rodw'] = np.r_[g, D]
    for c in poses:
        Dc, pc = S.pose(c)['chest']; D = c['rodw'][3:]; g = c['rodw'][:3]; x = nrm(np.cross(A(0, 1, 0), D)) if abs(D[1]) < .995 else A(1, 0, 0); Rm = np.stack([x, np.cross(D, x), D], 1); w = c['inworldR']
        if 'carryk' in c: w = w * c['carryk']
        cr = Dc.T @ (g - pc) - (S.J['carry'] - S.J['chest']); c['carry'] = cr; c['carrym'] = (Dc.T @ Rm).ravel()

FT = dict(footL=A(.115, 0, .165), footR=A(.150, 0, -.055), fyawL=6., fyawR=40.)
WAIT = dict(pos=A(-.012, -.030, -.004), hips=A(1, -8, 1.5), spine=A(-2, 0, -2), chest=A(1, 2, -1), neck=A(1, 2, 0), head=A(0, 4, 2), grip=A(-.120, .800, .385), way=A(.05, .50, .86), shrugL=2., shrugR=2., elbowL=A(.75, -.75, -.35), elbowR=A(.85, -.70, -.45), jaw=-5., smileL=.10, smileR=-.02, browL=.12, browR=-.08, browa=1., look=A(0, 0), squint=.15)
BACK = dict(pos=A(-.040, -.055, -.050), hips=A(-3, -30, 2), spine=A(-4, -10, 4), chest=A(-4, -16, 6), neck=A(1, 22, -3), head=A(1, 30, -3), grip=A(-.330, .985, .070), way=A(-.62, .52, -.60), shrugL=8., shrugR=10., elbowL=A(.7, -.8, -.1), elbowR=A(1, -.25, -.45), jaw=-6., smileL=-.02, smileR=-.12, browL=-.05, browR=-.25, browa=2., look=A(0, 3), squint=.45)
# the fight has its own, wider stance, the same in both, so that the two blend: she goes back and down with the pull, and is drawn out over the front foot with the give
FG = dict(footL=A(.135, 0, .270), footR=A(.170, 0, -.150), fyawL=4., fyawR=48.)
PULL = dict(pos=A(-.050, -.200, -.165), hips=A(-13, -12, 4), spine=A(-13, -2, 1), chest=A(-10, 3, 1), neck=A(10, 3, -2), head=A(16, 5, -2), grip=A(-.135, .800, .045), way=A(-.10, .80, .60), shrugL=10., shrugR=13., elbowL=A(1.0, -.25, -.45), elbowR=A(1.0, -.15, -.55), jaw=-7., smileL=-.40, smileR=-.50, browL=-.35, browR=-.45, browa=2., look=A(0, 2), squint=.60, pitchR=0.)
GIVE = dict(pos=A(.030, -.105, .125), hips=A(17, -6, -1), spine=A(11, 0, -1), chest=A(9, 3, -1), neck=A(-8, 2, 0), head=A(-17, 3, 1), grip=A(-.085, .800, .640), way=A(.05, .42, .90), shrugL=-2., shrugR=-2., elbowL=A(.70, -.80, -.25), elbowR=A(.80, -.70, -.35), jaw=-1., smileL=-.15, smileR=-.25, browL=.30, browR=.15, browa=-4., look=A(0, 0), squint=.20, pitchR=30.)
HAND = dict(inworldR=1., orientR=1., inworldL=1., orientL=1., onL=1., curlL=.88, curlR=.88, thumbL=.75, thumbR=.75, spread=0.)
def build(Clip, name, n, loop, keys, note, base=None, sig=1.2, **o):
    """keys: channel -> {frame: value}; whatever is not named stays at base."""
    ch = {**FT, **HAND, **(base or {}), **keys}; c = Clip(name, n, loop, note=note, hook=rod, **ch, **o); soften(c.poses, loop, sig); return c
def path(*st):
    """[(frame, pose)] -> keyed channels."""
    return {k: {f: p[k] for f, p in st} for k in st[0][1]}
def sway(p, n, t0, **amp):
    """A pose that breathes: channel -> (size, phase, times per loop)."""
    r = dict(p); z = lambda f: (lambda t: f(t) - f(0) + f(None))
    for k, terms in amp.items(): r[k] = (lambda b, T: (lambda t: b + (0 if t is None else 1) * sum(np.asarray(a, float) * np.sin(2 * np.pi * (m * (t or 0) / n + ph)) for a, ph, m in T)))(p.get(k, 0.) if np.ndim(p.get(k, 0.)) else float(p.get(k, 0.)), terms if isinstance(terms, list) else [terms])
    return {k: z(v) if callable(v) else v for k, v in r.items()}

def add(C, Clip, pchip, blinks):
    mix = lambda a, b, k, **o: {**{q: np.asarray(a[q], float) * (1 - k) + np.asarray(b[q], float) * k for q in a}, **o}
    # ---- draw back: from her own standing, the pole comes round her right side, clear of the hat
    n = 24; I = {k: v for k, v in IDLE.items() if k not in ('footL', 'footR', 'fyawL', 'fyawR')}; start = dict(WAIT, **{k: I[k] for k in WAIT if k in I}, grip=A(-.200, .640, .150), way=A(-.10, .72, .68), squint=0.)
    k = path((0, start), (7, mix(start, WAIT, .8, grip=A(-.190, .790, .330), way=A(-.22, .72, .66), pos=A(-.004, -.050, .012))), (13, mix(WAIT, BACK, .55, grip=A(-.300, .930, .230), way=A(-.62, .76, .05))), (19, mix(WAIT, BACK, 1.04, way=A(-.62, .50, -.61))), (n, BACK))
    k.update(footL={0: IDLE['footL'], 2: IDLE['footL'], 6: (.122, .035, .13), 10: FT['footL'], n: FT['footL']}, fyawL={0: 12, 10: 6, n: 6}, footR={0: IDLE['footR'], 9: IDLE['footR'], 13: (.140, .03, -.005), 17: FT['footR'], n: FT['footR']}, fyawR={0: 20, 9: 20, 17: 40, n: 40}, onL={0: 0, 1: 0, 8: 1, n: 1}, inworldL={0: 0, 1: 0, 8: 1, n: 1}, orientL={0: 0, 1: 0, 8: 1, n: 1}, inworldR={0: 0, 6: 1, n: 1}, orientR={0: 0, 6: 1, n: 1}, handL=IDLE['handL'], handR=IDLE['handR'], wristL=IDLE['wristL'], wristR=IDLE['wristR'], curlL={0: .75, 4: .35, 8: .88, n: .88}, curlR={0: .6, 5: .88, n: .88}, thumbL={0: .5, 8: .75, n: .75}, thumbR={0: .4, 6: .75, n: .75}, blink=blinks(n, 5))
    C.append(build(Clip, 'fish_draw', n, False, k, 'from idle; both hands on the pole from 8; ends on frame 0 of fish_hold', sig=1.))
    n = 60; C.append(build(Clip, 'fish_hold', n, True, sway(BACK, n, 0, pos=((.004, .005, .003), 0, 1), spine=((.8, 0, .4), .05, 1), chest=((1.2, 1., 0), .08, 1), head=((-.8, -.8, .6), .14, 1), grip=((.002, .008, -.004), .10, 1), way=((.012, .020, -.010), .02, 1), shrugR=(1.2, .1, 1)), 'drawn back, waiting for the button; the cast starts from frame 0', base=dict(blink=blinks(n, 34)), sig=0))
    # ---- cast: hips first, then chest, then hands; the pole comes last and stops dead
    n = 36; R = 12
    k = dict(pos={0: BACK['pos'], 4: (-.046, -.070, -.056), 9: (-.012, -.062, .010), 13: (.002, -.050, .040), 20: (-.004, -.044, .026), 29: (-.012, -.032, .0), n: WAIT['pos']}, hips={0: BACK['hips'], 3: (-4, -31, 2), 9: (3, -8, 0), 14: (8, -4, 0), 24: (4, -10, 1), n: WAIT['hips']}, spine={0: BACK['spine'], 4: (-7, -13, 4), 10: (3, 1, 0), 15: (8, 4, -2), 26: (0, 0, -2), n: WAIT['spine']}, chest={0: BACK['chest'], 5: (-9, -20, 7), 11: (4, 2, 0), 16: (9, 5, -2), 27: (1, -2, -1), n: WAIT['chest']}, neck={0: BACK['neck'], 5: (2, 27, -3), 12: (-3, 2, 0), 18: (-6, 0, 0), n: WAIT['neck']}, head={0: BACK['head'], 5: (2, 34, -3), 12: (-6, 5, 0), 18: (-13, 2, 1), 27: (-5, 6, 1), n: WAIT['head']},
        grip={0: BACK['grip'], 4: (-.345, .965, .035), 8: (-.290, 1.045, .230), 12: (-.165, .960, .395), 16: (-.125, .885, .455), 23: (-.120, .835, .430), n: WAIT['grip']}, way={0: BACK['way'], 4: (-.60, .44, -.67), 8: (-.58, .80, .12), R: (-.20, .62, .76), 16: (.0, .27, .96), 20: (.02, .36, .93), 25: (.02, .47, .88), n: WAIT['way']}, elbowL={0: BACK['elbowL'], n: WAIT['elbowL']}, elbowR={0: BACK['elbowR'], 9: (1, -.35, -.4), 18: (.9, -.6, -.4), n: WAIT['elbowR']}, shrugL={0: 8, 12: 4, n: 2}, shrugR={0: 10, 8: 14, 16: 2, n: 2}, pitchR={0: 0, 7: 0, 14: 26, 21: 20, 30: 0, n: 0}, jaw={0: -6, 7: -8, 13: 1, 20: 0, 30: -5, n: -5}, smileL={0: -.02, 8: -.4, 20: .1, n: .10}, smileR={0: -.12, 8: -.45, 20: 0, n: -.02}, browL={0: -.05, 8: -.4, 17: .35, n: .12}, browR={0: -.25, 8: -.5, 17: .25, n: -.08}, browa={0: 2, n: 1}, squint={0: .45, 9: .8, 17: .1, n: .15}, look={0: (0, 3), 13: (0, 6), 22: (0, -2), n: (0, 0)}, blink=blinks(n, 27))
    C.append(build(Clip, 'fish_cast', n, False, k, 'LET GO at frame 12 (0.40 s); the pole stops at 16; ends on frame 0 of fish_wait', sig=.7))
    # ---- wait: weight goes over to the other leg and back, the tip gets one small lift
    n = 150; lift = lambda t: float(np.exp(-((t - 92) / 5.) ** 2)); W = sway(WAIT, n, 0, pos=[((.016, 0, 0), 0, 1), ((0, .004, .002), .05, 3)], hips=((0, 1, -2.2), 0, 1), spine=[((.9, 0, 0), .02, 3), ((0, 0, 1.4), .02, 1)], chest=[((1.3, 0, 0), .06, 3), ((0, 0, 1.0), .04, 1)], grip=((.003, .005, .002), .09, 3))
    f0 = W['chest']; g0 = W['grip']; W.update(way=lambda t: WAIT['way'] + A(.010 * np.sin(2 * np.pi * t / n), .012 * np.sin(6 * np.pi * t / n) + .10 * lift(t), 0), grip=lambda t: g0(t) + A(0, .022 * lift(t - 1), -.012 * lift(t)), head={0: (0, 4, 2), 30: (1, 2, 3), 55: (3, 11, -2), 70: (3, 12, -2), 86: (0, 3, 2), 100: (4, 4, 1), 125: (0, 4, 2)}, look={0: (0, 0), 48: (0, 0), 52: (7, -3), 70: (7, -3), 75: (0, 0), 88: (0, -5), 110: (0, -4), 120: (0, 0)}, browL={0: .12, 84: .12, 94: .35, 108: .30, 128: .12}, browR={0: -.08, 84: -.08, 94: .10, 128: -.08}, blink=blinks(n, 22, 73, 118))
    C.append(build(Clip, 'fish_wait', n, True, W, 'calm; looks left at 52, lifts the tip a little at 92', sig=1.5))
    # ---- strike
    n = 14; W0 = dict(WAIT, pitchR=0.); dip = mix(W0, GIVE, .35, pos=A(-.006, -.070, .020)); top = mix(W0, PULL, .85, pos=A(-.036, -.090, -.110), grip=A(-.140, .950, .160), way=A(-.14, .90, .42), squint=.8)
    k = path((0, W0), (2, dip), (7, top), (n, PULL)); k['pos'] = {0: WAIT['pos'], 2: dip['pos'], 6: top['pos'], 10: (-.044, -.165, -.150), n: PULL['pos']}; k.pop('pitchR'); k.update(footL={0: FT['footL'], 2: FT['footL'], 5: (.128, .040, .225), 8: FG['footL'], n: FG['footL']}, footR={0: FT['footR'], 6: FT['footR'], 9: (.162, .030, -.115), 12: FG['footR'], n: FG['footR']}, fyawL={0: 6., 8: 4., n: 4.}, fyawR={0: 40., 6: 40., 12: 48., n: 48.}); k['way'] = {0: WAIT['way'], 2: (.02, .36, .93), 5: (-.06, .76, .65), 8: top['way'], n: PULL['way']}
    C.append(build(Clip, 'fish_strike', n, False, k, 'hook goes in at 5 to 8 (the pole is highest at 8, 0.27 s); ends on frame 0 of fish_pull', sig=.5))
    # ---- pull and give: same length and the same feet, so they blend; the fish shakes its head in both
    n = 40; P = sway(PULL, n, 0, pos=[((-.010, -.022, -.030), -.10, 1), ((0, .004, 0), .1, 3)], hips=((-2, 2, 0), -.08, 1), spine=((-4.5, 0, 1), -.04, 1), chest=[((-4.5, -1.5, 0), 0, 1), ((.7, 0, 0), .1, 3)], head=[((6, 1, 1.2), .04, 1), ((.8, 0, 0), .2, 3)], grip=[((-.006, .020, -.040), .02, 1), ((0, .004, .003), .1, 3)], way=[((-.02, .085, -.10), .05, 1), ((0, .018, -.012), .16, 3)], shrugL=(2.5, .02, 1), shrugR=(2.5, .02, 1), smileL=(.10, 0, 1), smileR=(.10, 0, 1), jaw=(1.5, .5, 1))
    for q in P:      # frame 0 is the pose the strike ends in
        if callable(P[q]): P[q] = (lambda f, b: (lambda t: f(t) - f(0) + b))(P[q], PULL[q])
    C.append(build(Clip, 'fish_pull', n, True, {**P, **FG}, 'leans back and hauls once a loop, highest at about 9', base=dict(blink=blinks(n, 26)), sig=0))
    G = sway(GIVE, n, 0, pos=[((.006, -.008, .020), .10, 1), ((0, -.004, .010), .1, 2)], hips=((2, 1, 0), .10, 1), spine=((2.5, 0, .8), .08, 1), chest=[((2, 1, 0), .06, 1), ((1., 0, 0), .1, 2)], head=[((-2, .8, 1), .02, 1), ((-.8, 0, 0), .15, 2)], grip=[((.004, -.016, .026), .07, 1), ((0, -.008, .014), .1, 2)], way=[((.015, -.06, .02), .05, 1), ((0, -.03, .01), .14, 2)], browL=(.06, 0, 1), browR=(.06, 0, 1))
    C.append(build(Clip, 'fish_give', n, True, {**G, **FG}, 'arms go out with the line; two tugs a loop', base=dict(blink=blinks(n, 12)), sig=0))
    # ---- a small one, held up in the left hand, the pole upright in the right
    n = 60; UPR = dict(grip=A(-.385, .690, .110), way=A(-.20, .97, .10)); E_ = {k: I[k] for k in WAIT if k in I}; end = dict(WAIT, **E_, **UPR, squint=0.)
    show = dict(end, pos=A(.012, -.010, -.010), hips=A(-1, -2, -2), spine=A(-3, 4, 2), chest=A(-4, 6, 2), neck=A(0, 8, 2), head=A(-2, 16, 7), shrugL=12., shrugR=2., elbowL=A(.9, -.6, -.2), smileL=.42, smileR=.16, browL=.40, browR=.22, browa=2., jaw=-3., look=A(9, 1), squint=.25)
    PULL0 = dict(PULL); PULL0.pop('pitchR'); k = path((0, PULL0), (8, mix(PULL0, end, .55, grip=A(-.28, .80, .25), way=A(-.20, .90, .38))), (18, show), (30, dict(show, head=A(-1, 14, 9), pos=A(.014, -.013, -.010))), (42, dict(show, head=A(-3, -6, 4), look=A(-6, 0), neck=A(0, 0, 1))), (54, end), (n, end))
    k.update(footL={0: FG['footL'], 9: FG['footL'], 13: (.135, .04, .17), 17: IDLE['footL'], n: IDLE['footL']}, fyawL={0: 4, 9: 4, 17: 12, n: 12}, footR={0: FG['footR'], 2: FG['footR'], 6: (.15, .035, -.06), 10: IDLE['footR'], n: IDLE['footR']}, fyawR={0: 48, 2: 48, 10: 20, n: 20}, onL={0: 1, 1: 1, 7: 0, n: 0}, inworldL={0: 1, 44: 1, 55: 0, n: 0}, orientL={0: 1, 44: 1, 54: 0, n: 0}, handwL={0: (.16, .70, .16), 5: (.20, .80, .20), 9: (.26, .92, .30), 17: (.330, 1.120, .270), 21: (.326, 1.105, .274), 30: (.330, 1.115, .270), 42: (.326, 1.105, .270), 50: (.33, .90, .28), n: (.33, .90, .28)}, faceL=A(-.30, .90, .30, -.70, -.10, -.70), handL=IDLE['handL'], handR=IDLE['handR'], wristL=IDLE['wristL'], wristR=IDLE['wristR'], inworldR={0: 1, 48: 1, 58: 0, n: 0}, orientR={0: 1, 48: 1, 58: 0, n: 0}, curlL={0: .88, 3: .3, 8: .15, 12: .92, 50: .9, n: .75}, thumbL={0: .75, 4: .1, 12: .8, 50: .7, n: .5}, curlR={0: .88, 50: .88, n: .6}, thumbR={0: .75, 50: .75, n: .4}, blink=blinks(n, 13, 36, 50))
    C.append(build(Clip, 'fish_show', n, False, k, 'left hand off the pole at 3, closes on the fish at 12, held up 18 to 42, idle at the end', sig=1.2))
    # ---- a big one: heaved up off the hips in both arms, shown, let down again; begins and ends in carry_idle
    base = dict([c for c in C if c.name == 'carry_idle'][0].poses[0]); n = 60
    for q in ('hand',):
        if q in base: v = base.pop(q); base.setdefault('handL', v); base.setdefault('handR', v)
    up = lambda d: {f: np.asarray(v, float) for f, v in d.items()}; H = up({0: (0, 0, 0), 7: (0, -.020, -.010), 16: (0, .015, .060), 21: (0, -.005, .060), 42: (0, -.008, .060), 53: (0, -.012, 0), n: (0, 0, 0)}); hb = np.asarray(base['handL'], float); cb = np.asarray(base.get('carry', A(0, 0, 0)), float)
    ch = {q: v for q, v in base.items()}; rel = lambda c0, d: {f: np.asarray(base[c0], float) + A(*v) for f, v in d.items()}
    tl = {0: 0., 7: 0., 17: 1., 22: .85, 42: .9, 53: 0., n: 0.}; TL = lambda f: float(np.interp(f, sorted(tl), [tl[q] for q in sorted(tl)])); cr = np.asarray(base.get('carryr', A(0, 0, 0)), float)      # her left end goes up, so the whole fish shows and so does she
    ch.update(handL={f: hb + v + A(0, .034 * TL(f), 0) for f, v in H.items()}, handR={f: np.asarray(base['handR'], float) + v - A(0, .034 * TL(f), 0) for f, v in H.items()}, carryr={f: cr + A(0, 0, 11 * TL(f)) for f in H}, carry={f: cb + v for f, v in H.items()}, pos=rel('pos', {0: (0, 0, 0), 7: (0, -.075, .005), 16: (.006, .022, -.030), 21: (.006, .004, -.030), 31: (-.010, .002, -.030), 42: (.004, .004, -.030), 53: (0, -.030, 0), n: (0, 0, 0)}), hips=rel('hips', {0: (0, 0, 0), 7: (8, 0, 0), 16: (-5, 0, 0), 31: (-4, -3, 2), 42: (-4, 3, -1), 53: (3, 0, 0), n: (0, 0, 0)}), spine=rel('spine', {0: (0, 0, 0), 7: (8, 0, 0), 17: (-9, 0, 0), 31: (-7, -3, 0), 42: (-7, 3, 0), 53: (3, 0, 0), n: (0, 0, 0)}), chest=rel('chest', {0: (0, 0, 0), 7: (6, 0, 0), 18: (-9, 0, 0), 31: (-7, -5, 0), 42: (-7, 4, 0), 53: (2, 0, 0), n: (0, 0, 0)}), head=rel('head', {0: (0, 0, 0), 7: (6, 14, -3), 17: (0, 14, -3), 31: (4, 8, -7), 42: (4, 24, 1), 53: (4, 8, 0), n: (0, 0, 0)}),
        jaw={0: base.get('jaw', -5.), 7: -8, 15: -8, 20: 3, 31: 0, 53: -5, n: base.get('jaw', -5.)}, blink=blinks(n, 5, 25, 48), squint={0: base.get('squint', 0.), 8: .85, 15: .8, 21: .3, 42: .3, n: base.get('squint', 0.)})
    for q, a_, b_ in (('smile', -.55, .35), ('brow', -.45, .35)):
        for s in 'LR': v0 = float(base.get(q + s, base.get(q, 0.))); o = 0 if s == 'L' else -.14; ch.pop(q, None); ch[q + s] = {0: v0, 8: a_, 14: a_, 21: b_ + o, 42: b_ + o, n: v0}
    if 'squintL' in base: ch.pop('squintL'); ch.pop('squintR')
    c = Clip('fish_show_big', n, False, note='starts and ends in carry_idle; heaved up at 16, shown to 42', **ch); soften(c.poses, False, 1.1); C.append(c)
