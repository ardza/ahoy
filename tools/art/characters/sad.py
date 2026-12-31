"""Pip, sitting on the raft, sad about it: knees hugged, a look over his shoulder at where his pillow is stuffed in the leak, one sniff. Starts and ends on frame 0 of sit."""
import numpy as np
from sdf import A
from emotes import soften
# every leak is behind the crew's seats, which face out over the edge: 0.8 m back and 0.3 m to his right from the front seat, 0.5 m straight back from the other
HUG = dict(footL=A(.088, 0, .235), footR=A(.092, 0, .215), fyawL=-3., fyawR=1., pitchL=0., pitchR=0., kneeL=.12, kneeR=.12, pos=A(0, -.458, -.070), hips=A(-6, 0, 0), spine=A(22, 0, 0), chest=A(20, 0, 2), neck=A(8, 0, 0), head=A(6, -4, 5), inworldL=1., inworldR=1., orientL=1., orientR=1., handwL=A(.070, .205, .270), handwR=A(.062, .165, .285), faceL=A(-.96, -.12, .10, -.05, -.05, -1), faceR=A(-.96, .10, .06, -.05, .05, -1), elbowL=A(1, -.25, .25), elbowR=A(1, -.35, .25), curlL=.35, curlR=.45, thumbL=.3, thumbR=.4, shrugL=17., shrugR=17., reachL=12., reachR=12., wristL=A(0, 0, 0), wristR=A(0, 0, 0),
    look=A(0, -4), blinkL=.12, blinkR=.12, squintL=0., squintR=0., wideL=0., wideR=0., jaw=-10., smileL=-.85, smileR=-.85, browL=.35, browR=.35, browa=-20.)
def flip(ch):
    """The same channels seen in a mirror: left and right change places. The solver already mirrors what belongs to a right hand or foot."""
    S = {'hips': A(1, -1, -1), 'spine': A(1, -1, -1), 'chest': A(1, -1, -1), 'neck': A(1, -1, -1), 'head': A(1, -1, -1), 'pos': A(-1, 1, 1), 'look': A(-1, 1)}
    def v(k, x):
        if k not in S: return x
        if callable(x): return lambda t: np.asarray(x(t), float) * S[k]
        return {f: np.asarray(y, float) * S[k] for f, y in x.items()} if isinstance(x, dict) else np.asarray(x, float) * S[k]
    return {(k[:-1] + {'L': 'R', 'R': 'L'}[k[-1]] if k[-1] in 'LR' else k): v(k, x) for k, x in ch.items()}
def add(C, Clip, pchip, blinks):
    from revive import keyed, both, ends_on; from clips import osc
    sit = next(c for c in C if c.name == 'sit'); base = both({**sit.poses[0], 'inworld': 0., 'orient': 0., 'reach': 0., 'squint': 0., 'wide': 0., 'pitch': 0.})
    for s in 'LR': base.setdefault('hand' + s, base.get('hand')); base['handw' + s], base['face' + s] = HUG['handw' + s], HUG['face' + s]
    base.pop('hand', None); H = {**base, **HUG}; H['handL'] = base['handL']; H['handR'] = base['handR']
    n = 120
    def mk(name, n, loop, ch, note, sig): c = Clip(name, n, loop, soft=.9, note=note, **ch); soften(c.poses, loop, sig); C.append(c); return c
    # the second one is for the leak on the other side: 0.8 m back and 1.4 m to his left from the back seat, so he need not turn so far
    for name, side, m, k, down in (('sad', 'right', lambda c: c, 1., 24.), ('sad_left', 'left', flip, .66, 1.)):
        b = m(base)
        into = mk(name + '_start', 24, False, keyed(base, m(H), 24, **m(dict(inworldL={3: 0., 17: 1.}, inworldR={5: 0., 19: 1.}, orientL={3: 0., 16: 1.}, orientR={5: 0., 18: 1.}, footL={3: b['footL'], 8: (.09, .035, .29), 13: HUG['footL']}, footR={8: b['footR'], 13: (.093, .035, .26), 18: HUG['footR']}, handL={9: (.05, -.22, .26)}, handR={11: (.05, -.22, .26)}, head={9: (12, -8, 4), 24: HUG['head']}, chest={10: (12, 0, 0)}, shrugL={9: 10.}, shrugR={9: 10.}, blinkL={0: b['blinkL'], 7: 0., 9: 1., 12: .2}, blinkR={0: b['blinkR'], 7: 0., 9: 1., 12: .2}))), 'from frame 0 of sit: pulls his knees up and puts his arms round them', .8)
        br = osc(n, 1., 0., 2); D = lambda k, *a: (lambda t: np.asarray(HUG[k], float) + sum(np.asarray(v, float) * f(t) for v, f in a)); sn = lambda t: float(pchip([0, 81, 84, 87, 90, 97, n], [0, 0, .55, .45, 1., 0, 0], np.array([float(t)]), n)[0]); tw = lambda t: float(pchip([0, 18, 32, 70, 84, n], [0, 0, 1, 1, 0, 0], np.array([float(t)]), n)[0]); hd = lambda t: float(pchip([0, 14, 27, 73, 88, n], [0, 0, 1, 1, 0, 0], np.array([float(t)]), n)[0])
        ch = dict(H); ch.update(chest=D('chest', ((-1.2, 0, 0), br), ((-7, -30 * k, 0), tw), ((-7, 0, 0), sn)), spine=D('spine', ((-.8, 0, 0), br), ((-6, -20 * k, 0), tw)), hips=D('hips', ((0, -7 * k, 0), tw)), neck=D('neck', ((3, -36 * k, 0), hd), ((-4, 0, 0), sn)), head=D('head', ((down, -44 * k, -6 * k), hd), ((-9, 0, 2), sn), ((.6, 0, .8), osc(n, 1., .2))),
            shrugL=lambda t: 17. + 9 * sn(t) + 1. * br(t) - 2 * tw(t), shrugR=lambda t: 17. + 9 * sn(t) + 1. * br(t) - 2 * tw(t), look={0: (0, -4), 11: (0, -4), 17: (-16, -6), 30: (-18, -16), 70: (-18, -16), 76: (0, -6), 88: (0, -14), n: (0, -4)}, blinkL=lambda t: max(.12, blinks(n, 22, 52, 88)(t)), blinkR=lambda t: max(.12, blinks(n, 22, 52, 88)(t)), squintL=lambda t: .9 * sn(t), squintR=lambda t: .9 * sn(t), browL=lambda t: .35 + .25 * hd(t) - .35 * sn(t), browR=lambda t: .35 + .25 * hd(t) - .35 * sn(t), smileL=lambda t: -.85 - .15 * sn(t), smileR=lambda t: -.85 - .15 * sn(t), stretch=lambda t: .004 * sn(t))
        loop = mk(name, n, True, m(ch), 'knees hugged; looks back over his ' + side + ' shoulder at the leak 30 to 70, sniffs at 84 to 90', .8)
        ends_on(into, loop, 8); out = mk(name + '_end', 24, False, keyed(m(H), base, 24, **m(dict(inworldL={4: 1., 14: 0.}, inworldR={2: 1., 12: 0.}, orientL={4: 1., 13: 0.}, orientR={2: 1., 11: 0.}, footL={4: HUG['footL'], 9: (.09, .035, .28), 14: b['footL']}, footR={9: HUG['footR'], 14: (.095, .035, .26), 19: b['footR']}, handL={10: (.05, -.19, .26)}, handR={8: (.05, -.19, .26)}, chest={10: (13, 0, 1)}, blinkL={5: .1, 7: 1., 11: .1}, blinkR={5: .1, 7: 1., 11: .1}))), 'lets go of his knees; ends on frame 0 of sit', .8); ends_on(out, sit, 8)
