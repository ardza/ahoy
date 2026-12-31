#!/usr/bin/env python3
"""The sound of the trailer, built whole from the cut. A changed cut is only a new run.
    PYTHONPATH=tools/audio python3 tools/audio/trailer.py timing.json outdir
Writes mix.wav and four stems that add up to it: air (wind, rain, sea), effects, tick, music. Stereo, 48 kHz, 24 bit.
Uses the game's own sounds from Assets/Resources/Audio and parts made here. Nothing is sampled from anywhere else.

timing.json: {"length": s, "cuts": [{"shot": "s01", "start": s, "end": s, "events": {name: s or [s, ...] from the start of the cut}}]}
Levels are the loudest 0.4 s in LUFS before the master, so the numbers below can be read against each other."""
import json, os, sys
import soundfile as sf
from dsp import *
from dsp import _release
import make_sfx as fx

SFX, LOOPS = OUT + '/Sfx/', OUT + '/Loops/'
IN = ('s01', 's03', 's05')                                            # in the cabin; every other storm shot is on deck or at sea
TOP = .55
CABIN = dict(sec=.5, bright=1500, pre=.004, seed=31); OPEN = dict(sec=2.8, bright=1800, pre=.045, seed=32); SKY = dict(sec=4.0, bright=900, pre=.06, seed=33)


def two(x): x = np.atleast_2d(x); return np.repeat(x, 2, 0) if len(x) == 1 else x
def level(x, l): return x * 10 ** ((l - lufs(x, gate=False)) / 20)
def fade(x, a=.005, b=.03): n = x.shape[-1]; t = np.arange(n) / SR; return x * np.clip(t / a, 0, 1) * np.clip((n / SR - t) / b, 0, 1)


def rec(name, speed=1.0, loops=False):
    """One of the game's sounds, slower and lower with speed under 1."""
    x, s = sf.read((LOOPS if loops else SFX) + name + '.wav', always_2d=True); assert s == SR; x = x.T
    return x if speed == 1 else np.stack([np.interp(np.arange(0, x.shape[1] - 1, speed), np.arange(x.shape[1]), c) for c in x])


class Film:
    def __init__(s, path):
        d = json.load(open(path)); s.cuts = d['cuts']; s.length = float(d.get('length', s.cuts[-1]['end'])); s.n = int(np.ceil(s.length * SR)) + SR
        s.bus = {k: np.zeros((2, s.n)) for k in ('air', 'effects', 'tick', 'music')}; s.t = np.arange(s.n) / SR

    def split(s, shot, name, then):
        """A shot that changes place in the middle becomes two, from the moment `name`."""
        out = []
        for c in s.cuts:
            q = c.get('events', {}).get(name) if c['shot'] == shot else None
            if q is None: out.append(c); continue
            m = lambda v: [x - q for x in v] if isinstance(v, list) else v - q; out += [dict(shot=shot, start=c['start'], end=c['start'] + q), dict(shot=then, start=c['start'] + q, end=c['end'], events={k: m(v) for k, v in c['events'].items()})]
        s.cuts = out

    def of(s, shot): return [c for c in s.cuts if c['shot'] == shot]

    def ev(s, c, name, *guess):
        """Moments in film time. Guesses are parts of the shot, 0 to 1."""
        v = c.get('events', {}).get(name); a, b = c['start'], c['end']
        if v is None: return [a + g * (b - a) for g in guess]
        return [a + float(x) for x in (v if isinstance(v, list) else [v])]

    def add(s, bus, x, at, l=None, p=0.0, wet=0.0, room_=None, cut=None, top=None):
        """cut: film time at which it stops with the picture. top: highest peak, for blows that would otherwise be all spike and no body."""
        x = np.atleast_2d(x); x = x if l is None else level(x, l); x = x if top is None else np.stack([limit(c, top, .05) for c in x])
        if len(x) == 1: x = pan(x[0], p)
        elif p: x = x * np.array([[min(1, 1 - p)], [min(1, 1 + p)]])
        if wet: x = verb(x, wet, **(room_ or OPEN))
        if cut is not None: x = fade(x[:, :max(1, int((cut - at) * SR))], 0.0001, .006)
        put(s.bus[bus], x, at)


def roll(k): x = rec(f'thunder_{int(k) % 4 + 1}', .85); return x * np.interp(np.arange(x.shape[1]) / SR, [0, .5, 1.6, 4], [1, .6, .2, 0])


# ---------- parts made for the film
def ship_bell(r, sec=6.0): return bell(hz(70), 13, r, .7, 1.0)[:len(T(sec))] * np.interp(T(sec), [0, sec * .35, sec], [1, 1, 0]) ** 1.5


def breath(r, sec, out=False):
    """Air through a nose and a throat, no voice in it."""
    n = noise(sec, r); e = env(sec, [(0, 0), (.32 * sec, .8), (.55 * sec, 1), (.8 * sec, .35), (sec, 0)] if not out else [(0, 0), (.14 * sec, 1), (.45 * sec, .55), (sec, 0)], 1.5); u = T(sec) / sec
    y = np.zeros(len(e))
    for f, q, g in (((620, 2.2, 1.0), (1250, 3, .42), (2300, 3, .16)) if out else ((880, 2.4, .8), (1700, 3, .7), (3100, 3, .30))): y += sweep(n, f * (1 + (.12 if not out else -.18) * u), q) * g
    return y * e * (1 + .35 * lp(noise(sec, r), 14) * 6)


def chain(r):
    """A lantern's hook and two links giving a little as it turns round."""
    y = np.zeros(int(.5 * SR))
    for a, g in ((0, 1), (r.uniform(.035, .06), .5), (r.uniform(.09, .14), .28)): f = r.uniform(1500, 2100); put(y, modes(.3, (f, f * 1.53, f * 2.41, f * 3.3), (.030, .022, .014, .008), (1, .7, .45, .25), r) + bp(noise(.3, r), 1800, 7000, 1) * np.exp(-T(.3) / .003) * .6, a, g)
    return y


def tock(r, k):
    """The tick: a peg of hard wood, with a little of the lantern's iron in it. Two of them, one higher."""
    f = 820 if k % 2 else 690; y = struck(np.r_[np.hanning(30), np.zeros(int(.12 * SR))], (f, f * 1.72, f * 2.9, f * 4.3), (.016, .010, .006, .004), (1, .7, .45, .25)); y += bp(noise(len(y) / SR + 1e-6, r)[:len(y)], 1800, 6500, 1) * np.exp(-np.arange(len(y)) / SR / .0018) * .5; put(y, modes(.1, (2350, 3700), (.010, .006), (.5, .3), r), .001, .35); return y


def barrel(r, sec):
    """A full cask over deck planks: lumps once round, its staves knocking, the drink inside a beat behind."""
    n = int(sec * SR); t = T(sec); v = np.interp(t, [0, sec * .25, sec], [.55, .9, 1.0]); ph = np.cumsum(v * 2.3) / SR; x = noise(sec, r) * v * (.45 + .55 * (np.sin(2 * np.pi * ph) * .5 + .5) ** 2)
    y = body(x, *plank(r, 55, 800, 18, .045)) * 2.4 + lp(x, 140) * 2.2 + bp(x, 500, 2200, 1) * .10; pos = ph * 4.2
    for i in np.where(np.diff(np.floor(pos)) > 0)[0]: put(y, thump(r.uniform(.5, 1), r, .3, r.uniform(75, 110), .04), i / SR, .6)
    return y[:n]


def big_wave(r, sec):
    """Weight coming up: hardly a sound at first, then more and more water, lower and wider. It does not break in here."""
    t = T(sec); u = t / sec; ch = []
    for _ in (0, 1): g = u ** 2.2; ch.append(lp(noise(sec, r), 80) * (.25 + 5 * g) + sweep(noise(sec, r), 90 + 900 * u ** 2.6, .55) * (.05 + 1.5 * g) + bp(noise(sec, r), 1500, 7500, 1) * u ** 5 * .22 * (1 + 4 * lp(noise(sec, r), 18)))
    return np.stack(ch)


def bolt(r):
    """The strike itself, very near: a rip of separate cracks into one flat bang. The thunder is another sound and comes after."""
    sec = 1.1; ch = []; at = np.r_[np.sort(r.uniform(0, .045, 9)), .05]
    for _ in (0, 1):
        y = np.zeros(int(sec * SR))
        for a in at: g = 1.6 if a == .05 else r.uniform(.25, .7); put(y, hp(noise(.35, r), 900, 1) * np.exp(-T(.35) / (.045 if a == .05 else .004)), a + r.uniform(0, .0006), g)
        put(y, bp(noise(.7, r), 160, 1400, 1) * np.exp(-T(.7) / .09), .05, 3.0); put(y, lp(noise(.8, r), 110) * np.exp(-T(.8) / .16) * np.clip(T(.8) / .004, 0, 1), .05, 5); x = np.zeros(len(y))
        for a in r.exponential(.16, 70) + .06: w = r.uniform(.0008, .003); put(x, noise(w, r) * np.hanning(int(w * SR)), a, r.uniform(.2, 1) * np.exp(-a * 3))
        ch.append(np.tanh((y + hp(x, 1200) * 1.2) * .7))
    return np.stack(ch)


def run_crack(r, sec, jumps=()):
    """Wood splitting along its length: slow fibres, then faster than you can follow, climbing as less and less is left to split. jumps: seconds at which it runs; between them it only works."""
    y = np.zeros(int((sec + .5) * SR)); a = 0.0
    while a < sec: u = a / sec; put(y, fx.splinter(r, .22, 190 + 520 * u), a, r.uniform(.5, 1) * (.35 + .9 * u)); a += (.17 * (1 - u) ** 1.5 + .022) * r.uniform(.6, 1.4)
    if len(jumps):
        y[:] = 0
        for k, a in enumerate(jumps):
            put(y, fx.splinter(r, .5, 210 + 60 * k), a, 1.5 + .2 * k); put(y, bp(noise(.04, r), 800, 8000) * np.exp(-T(.04) / .004), a, 1.6); put(y, thump(1, r, .4, 96, .05), a, .9)
            for b in np.cumsum(r.uniform(.015, .05, 5 + 2 * k)): put(y, fx.splinter(r, .15, 320 + 90 * k), a + b, r.uniform(.4, .9))
    put(y, fx.creak(sec, r, 26, 190, 110, 1500, .35), 0, 1.0); put(y, thump(1.2, r, .5, 84, .07), sec, 1.2); put(y, fx.splinter(r, .4, 240), sec, 1.6); return y


def rope_shot(r):
    """A stay as thick as an arm letting go. The report, then the end of it going past."""
    y = np.zeros(int(.9 * SR)); put(y, bp(noise(.12, r), 700, 9000, 1) * np.exp(-T(.12) / .007), 0, 1.5); put(y, thump(1, r, .3, r.uniform(120, 160), .03), 0, 1.3); put(y, lp(noise(.2, r), 300) * np.exp(-T(.2) / .025), 0, 2.2)
    f = r.uniform(150, 190); s = .5; put(y, body(noise(s, r) * np.exp(-T(s) / .08), (f, f * 2.02, f * 3.05), (.10, .07, .04), (1, .5, .3)), 0, 3); w = .42; put(y, sweep(noise(w, r), np.interp(T(w), [0, .1, w], [700, 2100, 420]), 2.2) * env(w, [(0, 0), (.12, 1), (w, 0)], 1.7), .04, .55); return y


def wreck(r, sec):
    """The ship's back breaking: the keel goes in one crack, then hull and sea tear at each other, thicker and thicker until the cut."""
    n = int(sec * SR); t = T(sec); u = t / sec; ch = []; hit = np.zeros(n); wood = np.zeros(n)
    for a, g, lo in ((0, 1.8, 40), (.012, 1.4, 58), (.055, 1.0, 74)): put(hit, thump(g, r, .9, lo, .13), a, 1.3)
    for a in (0, .008, .022, .045, .08): put(hit, fx.splinter(r, .5, r.uniform(150, 380)), a, 2.2 * np.exp(-a * 6))
    put(hit, bp(noise(.5, r), 350, 7500, 1) * np.exp(-T(.5) / .06), 0, 2.4); put(hit, lp(noise(sec, r), 75) * np.exp(-t / .5), 0, 4)
    for a in np.sort(r.uniform(.12, 1, int(46 * sec)) ** .7) * sec: put(wood, fx.splinter(r, .25, r.uniform(130, 700)), a, r.uniform(.5, 1.5))
    for a in r.uniform(.15, .95, 7) * sec: put(wood, struck(np.r_[np.hanning(80), np.zeros(12000)], *plank(r, 90, 1500, 10, .08)), a, r.uniform(1, 2.2))
    for a in r.uniform(.2, .9, 3) * sec: put(wood, fx.clank(r, .5, r.uniform(150, 260)), a, .9)
    wood += fx.creak(sec, r, 38, 150, 55, 800, .45)[:n] * 2.2 + fx.creak(sec, r, 70, 24, 140, 1700, .4)[:n] * 1.2
    for _ in (0, 1): ch.append(np.tanh((hit * 2.2 + wood * .7 * np.interp(t, [0, .25, .5], [.3, .5, 1]) + (sweep(noise(sec, r), 260 + 1500 * u, .5) * 1.5 + lp(noise(sec, r), 130) * 2.4 + bp(noise(sec, r), 1800, 8000, 1) * .35 * (1 + 4 * lp(noise(sec, r), 20))) * (.15 + .75 * u)) * .6))
    return np.stack(ch)


def tear(r, sec):
    """Wet sailcloth going, thread by thread."""
    t = T(sec); rate = np.interp(t, [0, sec * .7, sec], [70, 210, 120]); ph = np.cumsum(rate * (1 + .5 * lp(noise(sec, r), 20) * 5)) / SR; grain = np.exp(-(ph % 1) * 4); return bp(noise(sec, r), 600, 5200, 1) * grain * env(sec, [(0, 0), (.06, .7), (sec * .7, 1), (sec, 0)]) + fx.cloth(sec, r, 90, 700, int(sec * 9)) * .9


def lapping(r, sec):
    """Hardly any sea at all."""
    ch = []; shared = np.zeros(int(sec * SR))
    for a in np.arange(.3, sec - .6, .9) + r.uniform(-.25, .25, len(np.arange(.3, sec - .6, .9))): put(shared, fx.water_slap(.5, r, 180, r.uniform(700, 1300), r.uniform(.09, .16)) * env(.5, [(0, 0), (.05, 1), (.5, .6)]), max(0, a), r.uniform(.25, .7)); put(shared, bubbles(.4, 14, 380, 1100, r), max(0, a) + .05, .22)
    for _ in (0, 1): ch.append(shared + lp(noise(sec, r), 240, 1) * .16 + bp(noise(sec, r), 500, 1800, 1) * .018)
    return np.stack(ch)


def endless(n, start, stop, r):
    """A rising tone with no top: octaves climb together, each fading in below as another fades out above."""
    t = np.arange(n) / SR; u = np.clip((t - start) / (stop - start), 0, 1); up = np.cumsum((.055 + .20 * u ** 1.6)) / SR; N = 7; y = np.zeros((2, n))
    for k in range(N):
        o = (k + up) % N; f = 29.0 * 2 ** o; a = np.sin(np.pi * o / N) ** 2 * 2 ** (-.38 * o)
        for c in (0, 1): ph = 2 * np.pi * np.cumsum(f * (1 + (c - .5) * .004)) / SR + r.uniform(0, 6.28); y[c] += a * (np.sin(ph) + .30 * np.sin(2 * ph + 1) + .12 * np.sin(3 * ph))
    return y


# ---------- the film
def ticks(f, first, marks, end):
    """Moments of the tick. It quickens all the way and lands on every mark."""
    t = np.arange(first, end, .001); rate = 1.0 + 2.3 * ((t - first) / (end - first)) ** 1.35; ph = np.r_[0, np.cumsum(rate) * .001]; tt = np.r_[t, end]; m = [first] + [x for x in marks if first < x < end] + [end]; out = []
    for a, b in zip(m[:-1], m[1:]):
        pa, pb = np.interp([a, b], tt, ph); k = max(1, round(pb - pa)); out += list(np.interp(pa + np.arange(k) * (pb - pa) / k, ph, tt))
    return np.array(out)


def build(path, seed=48):
    f = Film(path); f.split('s05', 'door', 's05 deck'); r = rng(seed); t = f.t; add = f.add; first = lambda s: (f.of(s) or [None])[0]; start = lambda s, d: first(s)['start'] if first(s) else d
    leapc = first('s12'); off = f.ev(leapc, 'leap', 0.0)[0]; leap = (f.ev(leapc, 'silence') or [off])[0]; back = (f.ev(leapc, 'break') or [None])[0]      # leap: where the sound cuts dead; off: the push-off; back: the hull breaking
    morning = start('s13', leapc['end']); storm = start('s02', 7); strike = f.ev(first('s06'), 'strike', .4)[0]; crash = f.ev(first('s11'), 'crash', .12)[0]
    lean = f.ev(first('s10'), 'lean', .05, 1.0); black = (f.ev(first('s15'), 'black') if first('s15') else []) or [start('s16', f.length)]; black = black[0]
    big = -4 if back else 0      # the mast steps back when the hull is still to come
    # --- air: one storm, heard from outside and from the cabin, switched on the cut
    loop_ = lambda n, sp=1.0: (lambda x: np.tile(x, (1, int(np.ceil(f.n / x.shape[1])) + 1))[:, :f.n])(rec(n, sp, True))
    grow = np.interp(t, [storm, start('s02', 7) + 3.2, start('s02', 7) + 3.3, strike, crash, leap], [.42, .75, .75, .9, 1.1, 1.15]); swell = .75 + .45 * np.sin(2 * np.pi * (t - storm) / 5.3 - 1.2) * np.sin(2 * np.pi * t / 8.9 + .4)
    own_r = rng(seed + 1); low = np.stack([bp(noise(f.n / SR + 1e-6, own_r)[:f.n], 26, 75, 2) for _ in (0, 1)]); low = low * .6 + low.mean(0) * .6
    out = level(loop_('wind'), -21) + level(loop_('wind', .55), -20) + level(loop_('rain'), -26) + level(loop_('sea', .7), -22); out = out * grow + level(low, -27) * 3.0 * swell * grow
    ins = lp(level(loop_('wind', .6), -30) + level(loop_('sea', .5), -28), 330, 2) + level(low, -34) * 2.0 * swell; g_out = np.zeros(f.n); g_in = np.zeros(f.n)
    for c in f.cuts:
        i, j = int(c['start'] * SR), int(min(c['end'], leap) * SR)
        if c['start'] >= leap: continue
        if c['shot'] in IN: g_in[i:j] = .55 if c['shot'] == 's01' else 1.0
        else: g_out[i:j] = 1 if c['shot'] != 's05 deck' else np.interp(np.arange(j - i) / SR, [0, .08, .4], [.25, .6, 1])      # it rushes in through the door
    s1 = first('s01'); g_in *= np.interp(t, [0, 2.5, s1['end'], s1['end'] + .01], [.0, .6, 1, 1]); ramp = np.ones(180) / 180
    duck = np.interp(t, [strike - .45, strike - .06, strike, strike + .7], [1, .32, .32, .8]) * np.interp(t, [start('s07', 0) - .01, start('s07', 0), start('s09', 0) - .01, start('s09', 0)], [1, .6, .6, 1]) * np.interp(t, [crash - .35, crash - .05, crash, crash + .5], [1, .45, .7, 1])      # the storm holds its breath before the two blows
    dk = f.ev(first('s10'), 'dark') if first('s10') else []; e10 = first('s10')['end'] if dk else 0
    if dk: duck = duck * np.interp(t, [dk[0] - .1, dk[0], e10 - .001, e10], [1, .35, .35, 1])      # under the sail
    f.bus['air'] += out * np.convolve(g_out, ramp, 'same') * duck + ins * np.convolve(g_in, ramp, 'same')
    prev = None; nxt = {id(a): b['shot'] for a, b in zip(f.cuts, f.cuts[1:])}
    for c in f.cuts:
        s, a, b, X = c['shot'], c['start'], c['end'], c['end'] - c['start']; inside = s in IN; tail = b if nxt.get(id(c)) in IN else min(b + 1, leap)      # nothing from the deck rings on into the cabin
        if a >= leap and s not in ('s13', 's14', 's15', 's16'): continue
        if prev is not None and a < leap and not inside and prev in IN and s != 's02': add('effects', rec(f'wave_hit_{r.integers(1, 5)}', .8), a, -15.5 if s == 's05 deck' else -17 if s == 's04' else -19.5, r.uniform(-.3, .3), cut=tail); add('effects', lp(noise(.8, r), 90) * np.exp(-T(.8) / .15), a, -19, cut=tail)      # the door is not there any more
        if inside and a >= storm:      # the same sea on the other side of the planks
            add('effects', lp(rec(f'wave_hit_{r.integers(1, 5)}', .5), 210, 3), a, -26, .0, cut=b); add('effects', lp(rec(f'wood_creak_{r.integers(1, 8)}', .6), 1500), a + .15, -28, r.uniform(-.5, .5), .25, CABIN, cut=b)
        if s in ('s04', 's05 deck', 's06', 's10', 's11'):      # the strike's own thunder is with the strike
            for q, at in enumerate(f.ev(c, 'flash')): add('effects', roll(1 + (q + a > 20) + q % 3), at + .4, -20, (-.5, .5, 0)[q % 3], .1, cut=tail)
        if s == 's01':
            add('effects', lp(ship_bell(r), 1500), a + .3, -31, -.35, .5, dict(sec=2.4, bright=900, pre=.03, seed=34))
            for k, at in enumerate(np.arange(.2, X - .8, 2.15)): add('effects', lp(rec(f'wood_creak_{(k * 3) % 7 + 1}', .62 + .08 * (k % 3)), 1700), a + at + r.uniform(0, .5), -33 + 1.5 * (k % 2), (-.6, .45, -.1)[k % 3], .35, CABIN, cut=b)
            for at in np.arange(f.ev(c, 'picture', .28)[0] - .2, b - 1.2, 3.9): add('effects', breath(r, 1.45), at, -38, .08, .08, CABIN, cut=b); add('effects', breath(r, 1.7, True), at + 1.75, -37, .08, .08, CABIN, cut=b)
            fl = lp(rec('thunder_2', .7), 160, 2); add('effects', fl, f.ev(c, 'flash', .7)[0] + .5, -31, .3, cut=b)      # far off
        elif s == 's02':
            brk = f.ev(c, 'break', 1.0)[0]; w = big_wave(r, max(.8, brk - a)); add('effects', w, a, -9.5, cut=b)
            for q, at in enumerate(f.ev(c, 'flash', 0.0)): add('effects', roll(1 + 2 * q), at + .3, -20, .2 - .5 * q, cut=b)
            if brk < b: add('effects', rec('wave_hit_2', .6), brk, -11.5, cut=b)
        elif s == 's03':
            add('effects', breath(r, .5), f.ev(c, 'open', .23)[0], -30, 0, .06, CABIN, cut=b)
            if prev == 's02': add('effects', lp(rec('thunder_3', .6), 120, 3), a, -23, cut=b)
        elif s == 's04':
            add('effects', barrel(r, X + .2), a, -18.5, .4, .12, cut=b)
            for h in f.ev(c, 'barrel', .86): add('effects', rec('door_jam_1', .85), h, -17, .55, .2, cut=tail)
            steps = f.ev(c, 'steps') or list(np.arange(a + .06, b, .27))
            for k, at in enumerate(steps): add('effects', rec(f'step_wet_{k % 6 + 1}', .95), at, -20, (-.15, .1)[k % 2], .08, cut=tail); add('effects', rec(f'step_wood_{k % 8 + 1}', .85), at + .11, -24, -.45, .1, cut=tail)
        elif s == 's05':
            for g in f.ev(c, 'grab'):
              add('effects', fx.cloth(.5, r, 400, 2600, 6), g - .5, -33, -.1, .1, CABIN, cut=b)
              y = np.zeros(int(.5 * SR)); fr = 1900; put(y, modes(.45, (fr, fr * 2.74, fr * 4.9), (.05, .03, .015), (1, .5, .25), r), .0, .5); put(y, bp(noise(.14, r), 1500, 5200, 1) * np.hanning(int(.14 * SR)), .0, .8); add('effects', y, g, -33, .05, .1, CABIN, cut=b)      # a spoon off a table, no more than that
            for at in f.ev(c, 'lift'): add('effects', fx.cloth(.45, r, 350, 2200, 5), at - .1, -35, .1, .1, CABIN, cut=b)
        elif s == 's05 deck':
            add('effects', rec('door_jam_1', .9), a, -11, .1, .15, fx.DECK, cut=tail, top=TOP); add('effects', rec('door_jam_2', .7), a + .22, -19, -.3, .2, fx.DECK, cut=tail)      # open, and back off the wall
            for k, at in enumerate(f.ev(c, 'steps')): add('effects', rec(f'step_wood_{k % 8 + 1}', .85), at, -18.5 - .5 * k, (-.1, .1)[k % 2], .08, cut=tail); add('effects', rec(f'step_wet_{k % 6 + 1}', .9), at, -19, (-.1, .1)[k % 2], .08, cut=tail)
            for at in f.ev(c, 'look'): add('effects', breath(r, .5), at + .05, -27, 0, .05, cut=tail)
        elif s == 's06':
            add('effects', bolt(r), strike, -7, 0, .35, SKY, cut=leap, top=TOP); th = rec('thunder_4', .72); th = th * np.interp(np.arange(th.shape[1]) / SR, [0, .5, 1.3, 2.4, 5], [1, .8, .22, .10, 0]); add('effects', th, strike + .38, -10, 0, .2, SKY, cut=leap); add('effects', rec('wood_crack_2', .6), strike + .07, -14, .1, .3, cut=leap)
        elif s == 's07':
            k = f.ev(c, 'crack', .02, .92); add('effects', run_crack(r, max(.3, k[-1] - k[0]), np.array(f.ev(c, 'jerks')) - k[0]), k[0], -13, .05, .12, fx.DECK, cut=min(b + .5, leap), top=TOP); add('effects', fx.creak(X, r, 9, 40, 48, 520, .4), a, -19, 0, .2, cut=leap)
        elif s == 's08':
            for k, at in enumerate(f.ev(c, 'ropes', .10, .42, .62, .92)): add('effects', rope_shot(r), at, -8.5 + .5 * k, (.55, -.5, .25, -.35)[k % 4], .30, cut=leap, top=.7)
        elif s == 's09':
            add('effects', rec('mast_groan_1', .5)[:, :int((X + 1.2) * SR)], a, -18.5, -.1, .3, cut=leap); add('effects', breath(r, .55), f.ev(c, 'look', .25)[0] + .1, -29, .1, .05); sh = f.ev(c, 'shadow', .45)[0]; n = b - sh + .3; add('effects', np.stack([lp(noise(n, r), 110) * (T(n) / n) ** 2 for _ in (0, 1)]), sh, -20, cut=leap)      # something very big comes between them and the sky
        elif s == 's10':
            L = max(1.0, (lean[-1] if f.ev(c, 'dark') else max(lean[-1], crash)) - lean[0]); y = np.zeros(int((L + .6) * SR)); put(y, fx.creak(L, r, 7, 62, 42, 520, .35), 0, 1.6); put(y, fx.creak(L * .8, r, 14, 120, 90, 1300, .3), L * .2, .8)
            for q in np.sort(r.uniform(.05, 1, int(9 * L)) ** .55) * L: put(y, fx.splinter(r, .2, r.uniform(160, 600)), q, .2 + .9 * (q / L) ** 2)
            add('effects', y * np.interp(np.arange(len(y)) / SR, [0, L * .9], [.35, 1]), lean[0], -13.5, .25, .3, cut=leap, top=TOP * .7); add('effects', tear(r, L * .55), f.ev(c, 'tear', .4)[0], -17.5, .45, .2, cut=leap)
            w = max(.6, crash - lean[0]); q = T(w) / w; add('effects', np.stack([sweep(noise(w, r), 70 + 620 * q ** 3, .7) * q ** 4 for _ in (0, 1)]), crash - w, -15, .3)      # the air it pushes in front of it
            for k, z in enumerate((.28, .66)): add('effects', rope_shot(r), lean[0] + L * z, -15.5, (.6, -.6)[k], .35, cut=leap, top=TOP * .7)
            dk = f.ev(c, 'dark'); rn = f.ev(c, 'run')
            for q, at in enumerate(np.arange(rn[0] + .12, b, .30) if rn else []): add('effects', rec(f'step_wet_{(q + 2) % 6 + 1}', .85), at, -19, -.1, .08, cut=leap)
            if dk: add('effects', fx.cloth(1.1, r, 70, 1500, 12), dk[0] - .7, -14.5, 0, .1, cut=b)      # the sail, right over us
        elif s == 's11':
            add('effects', rec('mast_fall_1', .82), crash, -6.5 + big, 0, .22, cut=leap, top=TOP); add('effects', rec('mast_fall_1', .5), crash + .02, -10.5 + big, 0, .2, cut=leap); add('effects', lp(noise(1.8, r), 62) * np.exp(-T(1.8) / .4) * np.clip(T(1.8) / .01, 0, 1), crash, -17 + big / 2, cut=leap)
            for at in f.ev(c, 'splash'):      # its top in the sea, over the side: the slap, the column, and the column coming down again
                add('effects', rec('splash_big_2', .55), at, -10 + big * .6, .5, .2, cut=leap, top=TOP); add('effects', rec('wave_hit_3', .7), at, -11.5 + big, .35, .15, cut=leap); w = 1.5; n = T(w) / w
                add('effects', np.stack([(bp(noise(w, r), 700, 6500, 1) + .8 * lp(noise(w, r), 300)) * np.clip(1 + 5 * lp(noise(w, r), 16), .2, 3) * np.interp(n, [0, .3, .62, .85, 1], [0, .25, 1, .6, 0]) for _ in (0, 1)]), at + .1, -14 + big / 2, .45, .1, cut=leap)
            for k, at in enumerate(sorted(r.uniform(crash + .3, max(crash + .5, leap - .1), 5))): add('effects', rec(f'wood_crack_{k + 1}', .75), at, -16 - k * .4, r.uniform(-.8, .8), .2, cut=leap)
            for k, at in enumerate(f.ev(c, 'steps') or np.arange(a + .1, leap - .05, .25)): add('effects', rec(f'step_wet_{k % 6 + 1}', .85), at, -16.5, .1, .06, cut=leap)
        elif s == 's12' and back:
            for k, at in enumerate(x for x in f.ev(c, 'steps') if x < leap): add('effects', rec(f'step_wood_{k + 2}', (.85, .68, .95)[k % 3]), at, -15 + k, .0, .08); add('effects', struck(np.r_[np.hanning(70), np.zeros(7000)], *plank(r, (150, 210, 320)[k % 3], 1500, 9, .04)), at, -18, 0, .08)      # deck, crate, rail
            for k, at in enumerate(f.ev(c, 'split')):      # the deck coming up behind him, nearer each time
                y = np.zeros(int(1.1 * SR)); put(y, thump(1.2, r, .5, 70 - 8 * k, .08), 0, 1.0)
                for q in np.r_[0, np.cumsum(r.uniform(.02, .06, 7))]: put(y, fx.splinter(r, .35, r.uniform(180, 420)), q, r.uniform(.7, 1.4))
                put(y, fx.creak(.6, r, 30, 130, 120, 1500, .35), .05, 1.2); add('effects', y, at, -15.5 + 2.5 * k, (-.3, .15)[k % 2], .12, cut=back, top=.5)
            w = wreck(r, leap - back + .05); add('effects', w, back, -3.0, 0, .08, cut=leap, top=.98); add('effects', bolt(r), back - .05, -8, .1, .1, cut=leap, top=.8); add('effects', rec('wave_hit_4', .55), back + .12, -9, .1, cut=leap, top=TOP)
        elif s == 's15':
            fin = f.ev(c, 'fin', .3)[0]; stare = (f.ev(c, 'stare') or [0])[0]; near = 0 if not stare else (f.ev(c, 'turn') or [stare - .8])[-1] - fin + .1; stare = max(0, stare - fin + .1); x = rec('fin', .7, True); m = int(max(.5, black - fin + .6) * SR); x = np.tile(x, (1, 3))[:, :m]; e = np.interp(np.arange(m) / SR, *(([0, 1.0, near, stare], [0, 1, .5, .10]) if stare else ([0, 1.3, m / SR], [0, 1, 1]))); add('effects', x * e, fin - .6 if fin - .6 > a else a, -29, .4, cut=black)
            for at in f.ev(c, 'creak'): add('effects', lp(rec('wood_creak_3', .6), 1600), at, -28, -.2, .15, dict(sec=.9, bright=1500, pre=.01, seed=36), cut=min(black, at + 1.3))
        elif s == 's16':
            lg = f.ev(c, 'logo', .18)[0]; add('effects', ship_bell(r, min(6.0, max(2.0, f.length - lg))), lg, -21, 0, .4, dict(sec=3.4, bright=1500, pre=.03, seed=35))
        prev = s
    # --- everything draws in just before the two blows
    for q, w, g in ((strike, .30, .30), (crash, .24, .25)) + (((back, .11, .30),) if back else ()): j, n = int(q * SR), int(w * SR); f.bus['effects'][:, j - n:j] *= np.interp(np.arange(n) / n, [0, .5, 1], [1, g, g])
    # --- the leap: nothing, one breath, nothing
    br = f.ev(leapc, 'breath') or [leap + 1.2]; blen = .75; bat = br[0]; quiet = [(leap, morning)]
    if morning - leap > 2.2: add('effects', fade(breath(r, blen), .01, .02), bat, -31, 0); quiet = [(leap, bat), (bat + blen, morning)]
    # --- morning
    m = black - morning; w = level(lapping(r, m), -30); fin = f.ev(first('s15'), 'fin', .3)[0] - morning if first('s15') else m
    q = np.arange(w.shape[1]) / SR; c = first('s15') or {'start': 0, 'end': 0}; still = [x - morning for x in f.ev(c, 'stare')]; turn = [x - morning for x in f.ev(c, 'turn')]
    w = w * (np.interp(q, [0, .02, fin, turn[0], turn[-1], still[0]], [0, 1, 1, .75, .28, .05]) if still and turn else np.interp(q, [0, .02, fin - .6, fin + .3], [0, 1, 1, .35])); f.bus['air'] += put(np.zeros((2, f.n)), fade(w, .01, .004), morning)
    k, at = 0, morning + .9
    while at < morning + min(m, fin) - .2:       # one loose plank against the raft
        for d, g in ((0, 0), (.31, -7)): add('effects', lp(struck(np.r_[np.hanning(90), np.zeros(9000)], *plank(rng(77), 210, 1300, 8, .035)), 1800), at + d, -28.5 + g + r.uniform(-1, 1), -.3, .12, dict(sec=.9, bright=1500, pre=.01, seed=36), cut=black)
        k += 1; at += (2.35, 1.9, 2.7)[k % 3]
    # --- the tick: the lantern and the timbers falling into step
    marks = [strike] + ([crash] if crash < off else []); own = f.ev(s1, 'lantern'); tk = np.r_[own[:-1], ticks(f, own[-1], marks, off)] if own else ticks(f, s1['start'] + min(1.9, .3 * s1['end']), marks, off)
    for k, at in enumerate(own or [x for x in tk if x < s1['end']]): add('effects', chain(r), at, -37, .45 * (-1) ** k * .6 + .25, .2, CABIN)
    for k, at in enumerate(tk):
        l = np.interp(at, [tk[0], s1['end'], storm + .01, strike, leap], [-45, -33, -27, -22, -17]); add('tick', tock(r, k), at, l, .0, .12, CABIN, top=.6)
        if at >= storm and k % 2 == 0: add('music', lp(thump(1, r, .5, 52, .07, .2), 170), at, np.interp(at, [storm, strike, leap], [-28, -24, -19]), top=.4)
    f.bus['tick'][:, int(leap * SR):] = 0
    # --- music: a floor, and the climb that has no top
    fl = np.zeros((2, f.n))
    for h, g in ((41.2, 1), (41.45, .8), (82.4, .5), (82.75, .4), (123.9, .16)):
        for c in (0, 1): fl[c] += g * np.sin(2 * np.pi * h * (1 + (c - .5) * .0015) * t + r.uniform(0, 6))
    floor = fl * (1 + .25 * np.sin(2 * np.pi * t * .21)); f.bus['music'] += level(floor, -25) * np.interp(t, [0, 3.5, storm, strike, leap - .001, leap], [0, .12, .45, .9, 1.1, 0]); rise = lp(endless(f.n, storm, leap, r), 2400, 1)
    f.bus['music'] += level(rise, -17) * np.interp(t, [storm, strike, lean[0], crash, leap - .001, leap], [0, .22, .55, 1.25, 1.6, 0])
    if first('s15'):
        x = morning + fin; L = max(1.5, black - x + .9); g = env(L, [(0, 0), (.9, 1), (L - .8, .9), (L, 0)] if not still else [(0, 0), (1.1, 1), (turn[-1] - fin, .85), (still[0] - fin, .30), (L - .7, .30), (L, 0)]); n = np.zeros(int(L * SR))
        for h, a in ((41.2, 1), (41.5, .7), (82.4, .8), (123.6, .42), (164.8, .24), (247.2, .08)): n += a * np.sin(2 * np.pi * h * T(L) + r.uniform(0, 6))
        add('music', n * g, x, -25)
    return f, quiet, leap


def master(f, quiet, leap, want=-16.0, ceil=.84):
    """To 48 kHz, one gain curve on every stem, so that they still add up to the mix. Silence is written as zeros."""
    R = 48000; n = int(round(f.length * R)); st = {k: sg.resample_poly(hp(b, 22), 160, 147, axis=1)[:, :n] for k, b in f.bus.items()}
    m = np.ones(n); t = np.arange(n) / R
    for a, b in quiet: m[(t >= a - .5 / R) & (t < b - .5 / R)] = 0
    k = int(.004 * R); i = int(np.ceil(leap * R - .5)); m[i - k:i] *= np.linspace(1, 0, k); m[-int(.25 * R):] *= np.linspace(1, 0, int(.25 * R)); mix = sum(st.values()) * m; g = 1.0
    top = np.maximum(np.abs(mix).max(0), np.max([np.abs(b).max(0) for b in st.values()], 0) * m)      # every stem has to fit by itself too
    look = int(.003 * R)

    def curve(g): need = np.minimum(1, ceil / np.maximum(top * g, 1e-9)); c = _release(minimum_filter1d(need, look * 2 + 1), 1 - math.exp(-1 / (.12 * R))); return np.minimum(np.convolve(np.pad(c, look, 'edge'), np.ones(2 * look + 1) / (2 * look + 1), 'valid'), 1)

    for _ in range(5): g *= 10 ** ((want - lufs(mix * g * curve(g), R)) / 20)
    c = curve(g)
    f.gain = g; return {k: b * m * g * c for k, b in st.items()}, c


def report(f, st, c, quiet):
    R = 48000; mix = sum(st.values()); pk = lambda x: 20 * np.log10(np.abs(sg.resample_poly(x, 4, 1, axis=1)).max() + 1e-12)
    print(f'master gain {20 * np.log10(f.gain):+.1f} dB'); print(f'mix {mix.shape[1] / R:.3f} s  {lufs(mix, R):.1f} LUFS  true peak {pk(mix):.1f} dB  limiter at most {20 * np.log10(c.min()):.1f} dB, over 1 dB for {(c < .89).mean() * f.length:.2f} s'); print('  hardest at', ', '.join(f'{i / 2:.1f} s {20 * np.log10(v):.1f}' for i, v in enumerate(c[:len(c) // 24000 * 24000].reshape(-1, 24000).min(1)) if v < .6))
    for k, b in st.items(): print(f'  {k:8s} {lufs(b, R):6.1f} LUFS  peak {pk(b):6.1f} dB')
    for a, b in quiet: x = mix[:, int(np.ceil(a * R)):int(b * R)]; print(f'  silence {a:.2f} to {b:.2f}: largest sample {np.abs(x).max():.8f}')
    for q in f.cuts:
        x = mix[:, int(q['start'] * R):int(q['end'] * R)]; print(f"  {q['shot']} {q['start']:6.2f} {q['end']:6.2f}  loudest {lufs(x, R, False):6.1f} LUFS  " + ' '.join(f"{k} {lufs(b[:, int(q['start'] * R):int(q['end'] * R)], R, False):.0f}" for k, b in st.items()))


if __name__ == '__main__':
    film, quiet, leap = build(sys.argv[1]); stems, curve = master(film, quiet, leap); os.makedirs(sys.argv[2], exist_ok=True)
    assert max(np.abs(x).max() for x in stems.values()) < 1, 'a stem would clip'
    for name, x in [('mix', sum(stems.values()))] + list(stems.items()): sf.write(f'{sys.argv[2]}/{name}.wav', x.T, 48000, subtype='PCM_24')
    report(film, stems, curve, quiet)
