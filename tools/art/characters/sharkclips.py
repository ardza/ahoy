"""The shark's clips. Skeleton and mesh come from tools/art/island/sharkmodel.py; this only moves the bones, in place: the game moves, pitches and raises it.
Space: x right, y up, z towards the nose. Angles in degrees. yaw: the bone's nose end goes right; pitch: nose end up; roll: its back leans right.
For the bones behind the body, bend: the tail end goes right; lift: the tail end goes up."""
import numpy as np
A = lambda *v: np.array(v, float); FPS = 30
PAR = dict(root=None, body='root', head='body', jaw='head', fin='body', pec_L='body', pec_R='body', spine1='body', spine2='spine1', tail='spine2', tail_fin='tail')
BACK = ('spine1', 'spine2', 'tail', 'tail_fin')
def rot(yaw=0., pitch=0., roll=0.):
    y, p, r = np.radians([yaw, pitch, roll]); c, s = np.cos, np.sin
    return A((c(y), 0, s(y)), (0, 1, 0), (-s(y), 0, c(y))) @ A((1, 0, 0), (0, c(p), s(p)), (0, -s(p), c(p))) @ A((c(r), s(r), 0), (-s(r), c(r), 0), (0, 0, 1))
class Pose(dict):
    """bone -> [yaw, pitch, roll]; 'pos' moves the body"""
    def __init__(s): s.update({b: np.zeros(3) for b in PAR}); s['pos'] = np.zeros(3); s['up'] = 0.      # up: the upper jaw pushed out, 0 to 1
    def bend(s, *deg):
        for b, d in zip(BACK, deg): s[b][0] -= d
    def lift(s, *deg):
        for b, d in zip(BACK, deg): s[b][1] -= d
    def add(s, b, yaw=0., pitch=0., roll=0.): s[b] += (yaw, pitch, roll)
    def pecs(s, down=0., back=0.):      # both alike: tips down, tips back
        s['pec_L'] += (-back, 0, -down); s['pec_R'] += (back, 0, down)
def solve(p, head):
    """bone -> (rotation, joint). With a neck in the skeleton, neck and head take half of the head's turn each, and the paired fins hang on the neck."""
    out = {}; par = dict(PAR)
    if 'neck' in head: par = dict(root=None, body='root', neck='body', head='neck', jaw='head', fin='body', pec_L='neck', pec_R='neck', **{b: PAR[b] for b in BACK})
    if 'jaw_up' in head: par['jaw_up'] = 'head'
    for b, q in par.items():
        R = rot(*(0 * p['head'] if b == 'jaw_up' else p['head'] / 2 if b == 'neck' or (b == 'head' and 'neck' in head) else p[b]))
        if q is None: out[b] = (R, head[b].copy()); continue
        Rq, tq = out[q]; out[b] = (Rq @ R, tq + Rq @ (head[b] - head[q] + (p['pos'] if b == 'body' else p['up'] * A(0, -.06, .05) if b == 'jaw_up' else 0)))
    return out
def ease(x): x = np.clip(x, 0, 1); return x * x * x * (x * (6 * x - 15) + 10)
def keys(d):
    """smooth through {frame: value}, flat at the ends and at every turning point"""
    f = np.array(sorted(d), float); v = np.array([d[k] for k in sorted(d)], float); h = np.diff(f); s = np.diff(v) / h; m = np.zeros(len(f))
    for i in range(1, len(f) - 1):
        if s[i - 1] * s[i] > 0: w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]; m[i] = (w1 + w2) / (w1 / s[i - 1] + w2 / s[i])
    def g(t):
        t = min(max(t, f[0]), f[-1]); i = min(np.searchsorted(f, t, 'right') - 1, len(f) - 2); u = (t - f[i]) / h[i]
        return (2*u**3 - 3*u**2 + 1) * v[i] + (u**3 - 2*u**2 + u) * h[i] * m[i] + (-2*u**3 + 3*u**2) * v[i+1] + (u**3 - u**2) * h[i] * m[i+1]
    return g
def swim(p, ph, k=1., quick=0.):
    """One wave runs from the shoulders to the tail, growing on its way. ph in turns. The nose hardly wavers. quick: stiffer in front, for the rush."""
    s = lambda lag: np.sin(2 * np.pi * (ph - lag)); f = 1 - .55 * quick
    y = 3.4 * k * f * s(0.); p.add('body', y, 0, 2.2 * k * f * s(.30)); p.add('head', -2.0 * y * .72 + 1.2 * k * f * s(.92)); p['pos'] += (-1.3 * np.sin(np.radians(y)) * .55, 0, 0)
    p.bend(8.0 * k * f * s(.13), 14.0 * k * s(.24), 18.0 * k * s(.36), 24.0 * k * s(.55)); p.add('fin', 0, 0, 4.0 * k * s(.42)); p['pec_L'] += (0, 0, 2.5 * k * s(.35)); p['pec_R'] += (0, 0, 2.5 * k * s(.35)); return p
def rest(p, slow, k=1.):
    """breathing: the gills are painted on, so the jaw and the paired fins do it"""
    p.add('jaw', 0, -(2.2 + 1.2 * np.sin(2 * np.pi * slow)) * k); p.pecs(3 * k + 2.5 * k * np.sin(2 * np.pi * (slow - .2)), 4 * k); return p
def cruise0(ph=0., slow=0.): return rest(swim(Pose(), ph), slow)
def arc(p, a):
    """a: -1 to 1, bent to the right for a > 0; about 62 degrees from nose to tail"""
    p.add('head', 13 * a); p.add('body', 3 * a, 0, 13 * a); p.bend(13 * a, 14 * a, 13 * a, 9 * a); p['pec_L'] += (0, 0, 9 * a); p['pec_R'] += (0, 0, 13 * a); p['pos'] += (-.20 * a, 0, 0); return p
def blend(a, b, w):
    q = Pose()
    for k in q: q[k] = a[k] * (1 - w) + b[k] * w
    return q
GRIP, OVER = 44., -19.       # hung on: how far the jaws are open round the log, and how far the head is bent down over it
def flex(p, f, **ch):
    """channels: name -> keyed curve. h/b: head and body yaw, pitch, roll; t: the tail's four bends (one curve, each bone later than the last); l: the same for lifts"""
    g = {k: keys(v) for k, v in ch.items()}; z = lambda k, d=0.: g[k](f - d) if k in g else 0.
    p.add('head', z('hy'), z('hp'), z('hr')); p.add('body', z('by'), z('bp'), z('br')); p.add('jaw', 0, -z('jaw')); p.bend(*(z('t', 1.0 * i) * w for i, w in enumerate((.6, .9, 1.1, 1.3)))); p.lift(*(z('l', 1.0 * i) * w for i, w in enumerate((.7, .9, 1., 1.2)))); p.pecs(z('pd'), z('pb')); p['pos'] += (z('x'), z('y'), z('z')); p['up'] = p['up'] + z('up'); p.add('fin', 0, 0, z('fr')); return p
def hold(ph3, k=1.):
    """hung on by the teeth: the head wrenches from side to side and the rest of it is thrown about after"""
    p = Pose(); s = lambda lag: np.sin(2 * np.pi * (ph3 - lag)); y = 12 * k * s(0); p.add('head', y, OVER + 1.5 * k * np.cos(4 * np.pi * ph3), 7 * k * s(.06)); p.add('body', -5.5 * k * s(-.05), 0, 8 * k * s(.12)); p.bend(-9 * k * s(.02), 13 * k * s(.22), 18 * k * s(.36), 24 * k * s(.52))
    p.add('jaw', 0, -(GRIP + 1.5 * k * np.cos(4 * np.pi * (ph3 - .1)))); p.pecs(16 + 7 * k * s(.25), -8); p['pec_L'] += (0, 0, 8 * k * s(.3)); p['pec_R'] += (0, 0, 8 * k * s(.3)); p.add('fin', 0, 0, 8 * k * s(.35)); p['pos'] += (-(2.72 * np.sin(np.radians(-5.5 * k * s(-.05))) + 1.42 * np.sin(np.radians(y))) * .75, 0, 0); return p
def hang(f):
    """Four shakes in 1.33 s. Twice it rolls over to one side, tears loose with the upper jaw pushed out, and bites again a little further along the log:
    first to its left, then to its right. From the raft that brings the open mouth and an eye out from behind the captain."""
    c = lambda d: keys(d)(f % 40); side = c({0: 0, 6: .85, 9: 1, 16: 1, 21: 0, 26: -.85, 29: -1, 36: -1, 40: 0}); torn = c({0: 0, 3: 0, 8: 1, 12: 1, 15: 0, 23: 0, 28: 1, 32: 1, 35: 0, 40: 0}); snap = c({0: 0, 12: 0, 15: 1, 20: 0, 32: 0, 35: 1, 40: 0}); along = c({0: 0, 5: 0, 14: 1, 25: 1, 34: -1, 37: -1, 40: 0}); a = abs(side)
    p = hold(3 * f / 30., 1 - .5 * a); p.add('head', 15 * side, 6 * a + 15 * torn - 4 * snap, 32 * side); p.add('body', -4 * along, 2 * torn, 9 * side); p.add('jaw', 0, -18 * torn + 5 * snap); p['up'] = max(torn, .8 * snap, .5 * a); p.bend(0, 6 * side, 9 * side, 9 * side); p['pos'] += (-ALONG * along, .06 * torn, .07 * snap - .05 * torn); return p
ALONG = .24
def clips():
    """[(name, frames, loops, f(frame) -> Pose, note)]"""
    C = []; add = lambda *a: C.append(a)
    add('cruise', 48, True, lambda f: cruise0(f / 48, f / 48), 'one beat of the tail to each side; made for 5.5 to 9 m/s')
    def crook(f):      # favours one side: a set in the back, a weak beat to the left, and a hitch
        ph = f / 48; p = swim(Pose(), ph + .035 * np.sin(2 * np.pi * ph), .82); p.add('head', -5); p.add('body', 1.5); p.bend(4, 6, 6, 3); p.bend(0, 2.5 * np.cos(4 * np.pi * (ph - .1)), 3.5 * np.cos(4 * np.pi * (ph - .2)), 4 * np.cos(4 * np.pi * (ph - .3))); p['pec_R'] += (6, 0, 12); p.add('fin', 0, 0, 5); return rest(p, ph, 1.5)
    add('cruise_hurt', 48, True, crook, 'after the second wound; same length and phase as cruise')
    def rush(f): p = swim(Pose(), 2 * f / 24, 1.22, .75); p.pecs(-3, 22); p.add('jaw', 0, -5 - 1.5 * np.sin(2 * np.pi * f / 24)); p.add('head', 0, -3); return p
    add('rush', 24, True, rush, 'two beats a loop')
    for n, a in (('turn_l', -1), ('turn_r', 1)): add(n, 48, True, (lambda a: lambda f: arc(rest(swim(Pose(), f / 48, .55), f / 48), a))(a), 'fully bent; blend over cruise, same phase')
    def dive(f):
        c = cruise0(f / 48, f / 48); w = ease((f - 24) / 6.); e = cruise0(0, 0); p = blend(c, e, ease((f - 6) / 22.)); return flex(p, f, hp={0: 0, 8: -24, 17: -10, 30: 0}, bp={0: 0, 3: 2, 12: -17, 22: -6, 30: 0}, l={0: 0, 7: -7, 15: 15, 21: 15, 27: 0, 30: 0}, t={0: 0, 6: 9, 14: -13, 21: 6, 27: 0, 30: 0}, pd={0: 0, 6: 18, 16: 6, 28: 0, 30: 0}, pb={0: 0, 14: 16, 28: 0, 30: 0})
    add('dive', 30, False, dive, 'nose first, the tail last; starts and ends on frame 0 of cruise')
    def bite(f):
        a = rush(0); p = blend(a, hold(0.), ease((f - 2) / 7.)); p['jaw'] *= 0; return flex(p, f, jaw={0: 5, 5.5: 66, 7: 64, 9: GRIP + .5}, hp={0: 0, 5: 26, 6.5: 28, 9: 0}, bp={0: 0, 5: 4, 9: 0}, l={0: 0, 3: -6, 6: 0}, pd={0: 0, 5: 12, 9: 0}, pb={0: 0, 5: -12, 9: 0}, up={0: 0, 5: 1, 7: 1, 9: 0})
    add('bite', 9, False, bite, 'widest at 5 to 6, SHUT at 9, which is BiteAt; ends on frame 0 of hang')
    add('hang', 40, True, hang, 'four shakes, bites again at 15 and 35; any length will do')
    add('slide', 11, False, lambda f: flex(blend(hold(0.), cruise0(), ease(f / 11.)), f, jaw={0: 0, 3: 12, 7: 6, 11: 0}, hp={0: 0, 3: 14, 7: -4, 11: 0}, l={0: 0, 4: 8, 8: 0, 11: 0}, hr={0: 0, 5: -7, 11: 0}, pd={0: 0, 5: -12, 11: 0}), 'lets go by 3 and slips back; ends on frame 0 of cruise')
    def shoved(f): return flex(blend(hold(0.), cruise0(), ease((f - 1) / 12.)), f, jaw={0: 0, 3: 2, 8: 10, 15: 0}, hy={0: 0, 3: -26, 8: -12, 15: 0}, hp={0: 0, 3: 38, 9: 4, 15: 0}, hr={0: 0, 4: -14, 15: 0}, by={0: 0, 4: -8, 15: 0}, br={0: 0, 5: -14, 15: 0}, t={0: 0, 4: 12, 9: -14, 12: 0, 15: 0}, l={0: 0, 5: -9, 11: 0, 15: 0}, pd={0: 0, 4: -22, 15: 0}, x={0: 0, 4: -.10, 15: 0})
    def wounded(f): return flex(blend(hold(0.), cruise0(), ease((f - 3) / 11.)), f, jaw={0: 0, 3: 8, 9: 24, 15: 0}, hy={0: 0, 3: -36, 9: -22, 15: 0}, hp={0: 0, 3: 28, 6: 26, 15: 0}, hr={0: 0, 4: -24, 15: 0}, by={0: 0, 4: -10, 15: 0}, br={0: 0, 5: -30, 10: -16, 15: 0}, t={0: 0, 4: -24, 8: -17, 12: 0, 15: 0}, l={0: 0, 4: 8, 11: 0, 15: 0}, pd={0: 0, 3: 26, 9: 12, 15: 0}, pb={0: 0, 4: 22, 15: 0}, x={0: 0, 4: .12, 15: 0})
    for n, g in (('shoved', shoved), ('wounded', wounded)): add(n, 15, False, g, 'thrown to its left; may start from any pose, blend in 0.05 s; ends on frame 0 of cruise')
    def limp(ph):      # belly up by then: what hangs down hangs towards its back
        s = lambda lag, a=1.: a * np.sin(2 * np.pi * (ph - lag)); p = Pose(); p.add('jaw', 0, -24 - s(.1, 2.)); p.add('head', -4 + s(.0, 1.2), 7 + s(.05, 1.6), 0); p.add('body', 0, 0, s(.0, 3.)); p.lift(5 + s(.15, 1.2), 8 + s(.25, 1.8), 8 + s(.35, 2.5), 6 + s(.45, 3.)); p.bend(3 + s(.1, 1.), 6 + s(.2, 1.5), 8 + s(.3, 2.), 10 + s(.42, 3.)); p['pec_L'] += (6, 0, 16 + s(.2, 4.)); p['pec_R'] += (-4, 0, -12 + s(.3, 4.)); p.add('fin', 0, 0, 7 + s(.3, 2.)); return p
    def dead(f):
        k = np.exp(-f / 17.) * (1 - ease((f - 48) / 20.)); p = blend(cruise0(), limp(0.), ease((f - 6) / 60.)); s = lambda lag: np.sin(2 * np.pi * (f / 15. - lag)) * k * ease(f / 4.); p.add('head', -13 * s(0), 9 * k * ease(f / 4.), 0); p.bend(16 * s(.1), 20 * s(.2), 22 * s(.32), 24 * s(.46)); p.add('jaw', 0, -26 * k * ease(f / 3.)); return p
    add('dead', 75, False, dead, 'two or three last beats, then slack by 66; ends on frame 0 of dead_still. The game rolls it over')
    add('dead_still', 90, True, lambda f: limp(f / 90.), 'afloat; barely stirs')
    return C
