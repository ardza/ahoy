"""emote_jig: the Carlton. A private joke between friends: NOT to be released. Remove this file and its call at the end of captain() in clips.py; emote_rope in emotes.py is our own dance to put in its place.
120 beats a minute, 15 frames a beat, 24 beats: eight easy, eight low and large, eight stepping."""
import numpy as np
from sdf import A
from emotes import Feet, soften, elbows, sm
NONE = np.zeros(3)
def add(C, Clip, blinks, late=0., swing=1., out=(.372, .165, .070), mid=(.090, -.300, .190), cross=(-.215, .075, .270), side=1., twist=1., lean=1., sink=0., bounce=1., stand=1., steps=1., lift=.045, heel=32, roll=None, eyes=.92, big=(.86, 1.12, .98), pose=dict(hips=NONE, spine=NONE, chest=NONE, neck=NONE, head=NONE), **face):
    """The defaults are the captain's. The others dance the same steps on their own bodies: late is in beats, roll is how far the left hand is closed when it holds something."""
    n, q = 360, 15.; t = np.arange(n + 1.) / q - late; pi = np.pi
    lv = lambda ks, vs: (lambda k: np.asarray(vs, float)[k] + (np.append(vs, vs[0])[k + 1] - np.asarray(vs, float)[k]) * sm((t % 24 - np.asarray(ks, float)[k]) / (np.append(ks, 24.)[k + 1] - np.asarray(ks, float)[k])))(np.clip(np.searchsorted(ks, t % 24, side='right') - 1, 0, len(ks) - 1))
    big = lv([0, 7, 8.5, 15, 16.5, 22.5], [big[0], big[0], big[1], big[1], big[2], big[2]]); low = lv([0, 7, 8.5, 15, 16.5, 23], [0, 0, 1, 1, .25, .25])
    def W(lag, flat=.10): x = pi * (t - .5 - lag); return (np.sin(x) + flat * np.sin(3 * x)) / (1 - flat) * .98      # +1: arms out to her left, on every other beat
    raw = lambda lag: np.sin(pi * (t - .5 - lag)); two = lambda lag: np.cos(2 * pi * (t - lag))      # two: +1 on each beat
    H, S_, Ch, Hd, Ar, Wr = raw(-.10), raw(-.03), raw(.03), raw(.10), W(.0), raw(.14)
    c = Clip('emote_jig', n, True, soft=.85, note='120 beats a minute, 15 frames a beat, 24 beats; arms reach each side on the beat', **{**dict(smileL=.62, smileR=.42, jaw=3., browL=.45, browR=.28, browa=2., spread=.1), **face})
    # hands swing like a pendulum: low through the middle, high at the ends, one across the body and one flung out
    out, mid, cross = A(*out), A(*mid), A(*cross)
    def hand(s): a = (s + 1) / 2; u = np.abs(s) ** 1.7; side = np.where((s > 0)[:, None], out[None], cross[None]); lin = cross + (out - cross) * a[:, None]; arc = (mid - (out + cross) / 2)[None] * (1 - u)[:, None]; return lin + arc
    HL, HR = hand(np.clip(Ar * .5 * (1 + big), -1.12, 1.12)), hand(np.clip(-Ar * .5 * (1 + big), -1.12, 1.12)); HL[:, 1] += .035 * (big - 1) * np.abs(Ar); HR[:, 1] += .035 * (big - 1) * np.abs(Ar)
    snap = np.zeros(n + 1)      # fingers wind up on the way, let go on the beat
    ph = (t % 1.); wind = sm((ph - .45) / .4) * (1 - sm((ph - .97) / .03)); let = np.where(ph < .5, 1 - sm((ph - .10) / .35), sm((ph - .95) / .05))
    for i, p in enumerate(c.poses):
        g = big[i] * swing; b = low[i]; s = S_[i]; d = two(.02)[i]; d2 = two(.12)[i]
        p.update(pos=A(-.094 * H[i] * g * side, -sink - .066 - .040 * b - .020 * d * bounce, -.004 + .012 * d2), hips=pose['hips'] + A(3 + 5 * b, 15 * H[i] * g * twist, 10.5 * H[i] * g * lean), spine=pose['spine'] + A(-1 + 2 * d2, 5 * s * g * twist, -12 * s * g * lean), chest=pose['chest'] + A(-5 - 4 * b * d2 + 2 * d2, 17 * Ch[i] * g * twist, -6 * Ch[i] * g * lean), neck=pose['neck'] + A(-2, -6 * Ch[i], 2 * Hd[i]), head=pose['head'] + A(-5 - 3.5 * two(.1)[i], -9 * Hd[i] * g, 8 * Hd[i] * g), hat=A(-1.5 * two(.22)[i], 0, -2.2 * raw(.28)[i]), shrugL=5 + 9 * max(0, Ch[i]) , shrugR=5 + 9 * max(0, -Ch[i]), reachL=-10 * min(0, Ch[i]), reachR=10 * max(0, Ch[i]), handL=HL[i], handR=HR[i], wristL=A(-10, -26 * Wr[i] * 1., 0), wristR=A(-10, 26 * Wr[i], 0))
        p.update(curl=.30 + .22 * wind[i] + .40 * let[i], index=.18 + .30 * wind[i] - .12 * let[i], thumb=.25 + .50 * wind[i] - .05 * let[i], look=A(7 * raw(.02)[i], 2), blinkL=0., blinkR=0.)
        k = np.clip((np.sin(pi * (t[i] - 8.) / 8)) * 3, 0, 1) if 8 < t[i] < 16 else 0; bl = blinks(n, 70, 300)(i); p['blinkL'] = p['blinkR'] = max(bl, sm(k) * eyes); p['squint'] = .35 + .3 * sm(k)
        if roll is not None: p.update(curlL=roll, indexL=roll, thumbL=.45, curlR=p.pop('curl'), indexR=p.pop('index'), thumbR=p.pop('thumb'))
    soften(c.poses, True, .9, skip=('foot', 'fyaw', 'pitch', 'curl', 'index', 'thumb')); elbows(c.poses, True, lambda f, i: A(.1, .22, 0) * max(0, (1 if f == 'L' else -1) * Ar[i]))
    # the feet stay down for sixteen beats, only the heel of the free one comes up; then step out, close, step out, close
    B = {'L': (.178 * stand, .055, 18), 'R': (-.178 * stand, .040, -20)}; st = []; s = lambda f, a, to, h=lift: st.append((f, (a + .30 + late) * q, (a + .92 + late) * q, (to[0] * steps, *to[1:]) if abs(to[0]) != B['L'][0] else to, h, 26))
    # arms reach left on odd... beats are counted so that +1 falls on beat 1, 3, 5
    s('R', 16, (-.215, .035, -20)); s('L', 17, (.040, .070, 6)); s('L', 18, (.215, .055, 18)); s('R', 19, (-.040, .060, -6)); s('R', 20, (-.215, .035, -20)); s('L', 21, (.040, .070, 6)); s('L', 22, B['L']); s('R', 23, B['R'])
    F = Feet(n, B, st); d = F.put(c.poses, lead=3, sig=3.4); free = lv([0, 15, 16, 23.6], [1, 1, 0, 0])
    for i, p in enumerate(c.poses):
        p['pitchL'] += heel * free[i] * max(0, raw(-.06)[i]) ** 2; p['pitchR'] += heel * free[i] * max(0, -raw(-.06)[i]) ** 2; w = 1 - free[i]; p['pos'] = np.asarray(p['pos']) * A(1 - .75 * w, 1, 1) + A(d[i, 0] * .62 * w, 0, 0)
    C.append(c)

STYLE = dict(
    # Quick, all elbows, a shade ahead of the beat, and off the floor in the last phrase. Watching the captain to see whether he has it right.
    pip=dict(late=-.05, out=(.275, .235, .120), mid=(.085, -.285, .185), cross=(-.180, .085, .265), side=.92, bounce=1.7, stand=.86, steps=.84, lift=.085, heel=42, big=(1., 1.14, 1.08), eyes=.0, smileL=.80, smileR=.70, jaw=8., browL=.75, browR=.70, browa=-3., spread=.35),
    # The least she can do and still be doing it: short arms, all of it in the knees. In the low phrase she forgets herself.
    oda=dict(late=.05, out=(.165, .035, .255), mid=(.075, -.330, .215), cross=(-.215, -.045, .335), side=.90, twist=.80, lean=.72, sink=.020, bounce=1.35, stand=1.14, steps=1.02, lift=.030, heel=20, big=(.66, 1.02, .76), eyes=1., smileL=.34, smileR=.16, jaw=-5., browL=.05, browR=-.05, browa=0., spread=0.),
    # Correct. Learned it once, long ago, from a book. The instrument roll goes where the left hand goes.
    doc=dict(late=.03, out=(.205, .050, .250), mid=(.080, -.400, .205), cross=(-.165, -.060, .335), side=.72, twist=.72, lean=.52, bounce=.62, stand=.66, steps=.72, lift=.040, heel=26, roll=.52, big=(.70, 1.0, .84), eyes=.9, pose=dict(hips=A(3, 0, 0), spine=A(8, 0, 0), chest=A(11, 0, 0), neck=A(7, 0, 0), head=A(-7, 0, 0)), smileL=.45, smileR=.38, jaw=-2., browL=.70, browR=.60, browa=-12., spread=0.))
def crew(C, Clip, blinks, who): add(C, Clip, blinks, **STYLE[who])
