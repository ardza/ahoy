#!/usr/bin/env python3
"""Builds every one-shot sound and every loop. Nothing is sampled: each sound is a small physical story told in layers.
    PYTHONPATH=tools/audio python3 tools/audio/make_sfx.py [id ...]
Loudness targets are the loudest 0.4 s in LUFS, so the mix in AudioRoot.cs starts from sounds that already sit together."""
import sys
from dsp import *

DECK = dict(sec=.55, bright=3200, pre=.004, seed=11)      # open deck: short, a little woody
AIR = dict(sec=1.9, bright=2500, pre=.03, seed=12)        # out over the water


def tidy(x, target, ceil=.89, low=28, lift=0):
    """lift: dB of upper weight, so knocks still read on a laptop or a television and not only on big speakers."""
    x = hp(x, low); x = peak(x, 650, lift, .6, 'high') if lift else x; x = x * 10 ** ((target - lufs(x, gate=False)) / 20); return limit(x, ceil)


# ---------- feet
def step_wood(r):
    y = np.zeros(int(.42 * SR)); v = r.uniform(.8, 1); lo = r.uniform(92, 128)
    heel = thump(v, r, .4, lo, .035); toe = thump(v * .5, r, .3, lo * 1.5, .022); put(y, heel, .002); put(y, toe, r.uniform(.045, .075))
    leather = bp(noise(.09, r), 700, 3600) * env(.09, [(0, 0), (.012, 1), (.09, 0)], 1.6) * .10; put(y, leather, .012)
    grit = bp(noise(.06, r), 3000, 9000) * np.exp(-T(.06) / .012) * (r.random(int(.06 * SR)) > .93) * .5; put(y, grit, .02); f, d, g = plank(r, 420, 1500, 4, .03); y += struck(np.r_[np.hanning(50), np.zeros(len(y) - 50)], f, d, g) * r.uniform(.15, .5)
    return tidy(verb1(y, .10, **DECK)[:int(.5 * SR)], -23, lift=8)


def water_slap(sec, r, lo=300, hi=6000, d=.05): return sweep(noise(sec, r), np.interp(T(sec), [0, d, sec], [hi, hi * .45, lo * 2]), .7) * np.exp(-T(sec) / d) * np.clip(T(sec) / .002, 0, 1)


def step_wet(r):
    y = np.zeros(int(.5 * SR)); put(y, thump(.7, r, .4, r.uniform(85, 115), .03), .0); put(y, water_slap(.22, r, 500, r.uniform(3500, 5200), .035), .004, .55)
    suck = sweep(noise(.12, r), np.interp(T(.12), [0, .12], [700, r.uniform(1800, 2600)]), 3) * np.hanning(int(.12 * SR)); put(y, suck, .09, .16); put(y, bubbles(.35, 60, 700, 3200, r, [5, 4, 2, 1, .5]), .02, .16)
    return tidy(verb1(y, .10, **DECK)[:int(.55 * SR)], -22, lift=6)


def land(r):
    y = np.zeros(int(.9 * SR)); put(y, thump(1, r, .8, r.uniform(62, 78), .075), 0); put(y, thump(.7, r, .7, r.uniform(80, 100), .05), r.uniform(.012, .03)); put(y, lp(noise(.25, r), 220) * np.exp(-T(.25) / .05), 0, .7)
    for k in range(4): put(y, modes(.1, r.uniform(900, 2600, 3), (.02, .012, .01), (1, .6, .4), r), r.uniform(.03, .16), .05)      # buckles
    put(y, bp(noise(.2, r), 500, 2600) * env(.2, [(0, 0), (.03, 1), (.2, 0)], 2), .02, .12); return tidy(verb1(y, .14, **DECK)[:int(1.0 * SR)], -18, lift=8)


def cloth(sec, r, lo=350, hi=2600, flaps=7):
    e = np.zeros(int(sec * SR)); 
    for _ in range(flaps): w = r.uniform(.03, .09); put(e, np.hanning(int(w * SR)), r.uniform(0, sec - w), r.uniform(.3, 1))
    return bp(noise(sec, r), lo, hi, 1) * e


def jump(r):
    y = np.zeros(int(.5 * SR)); put(y, thump(.5, r, .3, r.uniform(110, 150), .025), 0); scrape = bp(noise(.11, r), 600, 3000) * env(.11, [(0, .2), (.05, 1), (.11, 0)], 1.4); put(y, scrape, 0, .20); put(y, cloth(.32, r, 300, 2200, 6), .05, .22); return tidy(verb1(y, .08, **DECK)[:int(.55 * SR)], -24, lift=4)


# ---------- hands
def grab(r):
    y = np.zeros(int(.4 * SR)); pat = bp(noise(.08, r), 180, 1400) * np.exp(-T(.08) / .014); put(y, pat, .01, 1.0); put(y, thump(.35, r, .3, r.uniform(170, 240), .02), .012); put(y, cloth(.22, r, 500, 4200, 5), .02, .22)
    put(y, modes(.12, r.uniform(500, 1500, 4), r.uniform(.01, .03, 4), (1, .7, .5, .3), r), .03, .10); return tidy(verb1(y, .08, **DECK)[:int(.42 * SR)], -23)


def drop(r):
    y = np.zeros(int(1.0 * SR)); t0 = 0; v = 1.0; gap = r.uniform(.13, .18); lo = r.uniform(105, 150)
    for k in range(4): put(y, thump(v, r, .5, lo * (1 + .06 * k), .045), t0); put(y, struck(np.r_[np.hanning(40), np.zeros(9000)], *plank(r, 380, 2600, 7, .025)), t0 + .001, 1.0 * v); t0 += gap; gap *= r.uniform(.55, .68); v *= r.uniform(.34, .48)
    return tidy(verb1(y, .13, **DECK)[:int(1.0 * SR)], -20, lift=7)


def throw(r):
    sec = r.uniform(.36, .46); t = T(sec); e = np.sin(np.pi * np.clip(t / sec, 0, 1) ** .7) ** 2.4; fc = 380 + r.uniform(700, 1100) * e; air = sweep(noise(sec, r), fc, 1.3) * e + sweep(noise(sec, r), fc * 2.6, 1.0) * e ** 2 * .25
    y = np.zeros(int((sec + .15) * SR)); put(y, air, .02, 1); put(y, cloth(sec, r, 300, 2400, 8), 0, .55); put(y, thump(.35, r, .3, 120, .02), .0, .8); return tidy(y, -23)


# ---------- water
def splash(r, size):
    """Slap, the hole closing with a gulp, then what was thrown up coming back down."""
    big = size > 1; sec = 2.6 if big else 1.1; y = np.zeros(int(sec * SR)); put(y, water_slap(.5, r, 250, 5200 if big else 6500, .10 if big else .045), 0, 1.0); put(y, lp(noise(.5, r), 320 if big else 700) * np.exp(-T(.5) / (.12 if big else .04)), 0, 1.6 if big else .7)
    at = .10 if big else .045; g0 = r.uniform(85, 115) if big else r.uniform(230, 330)
    for k in range(3 if big else 2): tt = T(.35); f = g0 * (1 + .5 * k) * (1 + 1.6 * tt / .35); put(y, np.sin(2 * np.pi * np.cumsum(f) / SR) * env(.35, [(0, 0), (.03, 1), (.35, 0)], 2), at * (1 + .8 * k), (1.1 if big else .5) * .7 ** k)
    put(y, bubbles(sec * .8, 260 if big else 130, 260 if big else 600, 2600 if big else 4200, r, [6, 8, 5, 3, 2, 1, .6, .3]), at * .6, .30); fall = [.5, 5, 8, 6, 4, 2.5, 1.5, .8, .4, .2]; rain = np.zeros(len(y)); n = 420 if big else 90
    for a in r.choice(10, n, p=np.array(fall) / sum(fall)) + r.uniform(0, 1, n): w = r.uniform(.002, .007); f = r.uniform(1500, 6500); put(rain, sweep(noise(w, r), f, 1.2) * np.hanning(int(w * SR)), .08 + a * (sec - .2) / 10, r.uniform(.1, 1) ** 2)
    y += rain * .55; wash = bp(noise(sec, r), 700, 5200, 1) * env(sec, [(0, 0), (.05, 1), (.25 * sec, .45), (sec, 0)], 1.8) * (1 + .3 * lp(noise(sec, r), 9) * 12); y += wash * (.22 if big else .12); return tidy(verb1(y, .10, **AIR)[:len(y)], -16 if big else -21)


def splash_small(r): return splash(r, 1)
def splash_big(r): return splash(r, 2)


def land_raft(r):
    """Cargo onto lashed logs that sit on water: knock, neighbours knocking back, lashings taking it, a slop underneath."""
    y = np.zeros(int(1.5 * SR)); lo = r.uniform(120, 165); put(y, thump(1, r, .6, lo, .07), 0); put(y, struck(np.r_[np.hanning(70), np.zeros(16000)], *plank(r, 210, 1500, 9, .085)), 0, 1.0)
    for k in range(3): put(y, struck(np.r_[np.hanning(60), np.zeros(9000)], *plank(r, 260, 1700, 6, .05)), r.uniform(.06, .28), r.uniform(.25, .6))
    put(y, creak(.5, r, 34, 60, 420, 1900) * .6, .10, .20); put(y, water_slap(.4, r, 250, 2300, .10), .07, .30); put(y, bubbles(1.0, 60, 260, 1300, r, [1, 5, 4, 3, 2, 1]), .06, .22); return tidy(verb1(y, .10, **DECK)[:len(y)], -18, lift=5)


# ---------- timber
def creak(sec, r, f0, f1, lo=240, hi=2400, rough=.25):
    """Stick and slip: a joint grabbing and letting go, faster as it loads, heard through the timber."""
    n = int(sec * SR); x = np.zeros(n); t = 0.0; wob = np.interp(np.linspace(0, 1, 40), np.linspace(0, 1, 9), r.uniform(.6, 1.4, 9))
    while t < sec:
        u = t / sec; f = (f0 + (f1 - f0) * u ** 1.3) * np.interp(u, np.linspace(0, 1, 40), wob); i = int(t * SR); w = int(r.uniform(14, 46)); a = np.sin(np.pi * u) ** .6 * r.uniform(.4, 1); m = min(w, n - i); x[i:i + m] += (np.hanning(w) * a)[:m]; x[i:i + m] += (r.standard_normal(w) * np.hanning(w) * a * .4)[:m]; t += (1 / f) * r.uniform(1 - rough, 1 + rough)
    f, d, g = plank(r, lo, hi, 16, .022); return struck(x, f, d, g) + bp(x, 1500, 7000, 1) * .5


def wood_creak(r):
    sec = r.uniform(1.1, 2.3); up = r.random() < .6; a, b = r.uniform(18, 34), r.uniform(70, 150); y = creak(sec, r, a if up else b, b if up else a, r.uniform(180, 300), r.uniform(1500, 2600)); y = np.r_[y, np.zeros(int(.5 * SR))]
    if r.random() < .6: put(y, struck(np.r_[np.hanning(80), np.zeros(9000)], *plank(r, 140, 1200, 8, .05)), sec * r.uniform(.55, .95), .8)
    return tidy(verb1(y, .22, sec=.9, bright=2200, pre=.008, seed=14)[:len(y)], -23, lift=4)


def splinter(r, sec=.35, lo=300):
    n = int(sec * SR); x = np.zeros(n); k = r.integers(9, 22)
    for a, g in zip(np.sort(r.exponential(sec * .16, k)), r.uniform(.2, 1, k)): i = int(a * SR); w = int(r.uniform(6, 40)); m = min(w, n - i); x[i:i + max(m, 0)] += (r.standard_normal(w) * np.hanning(w) * g)[:max(m, 0)]
    f, d, g = plank(r, lo, 5200, 20, .018); return struck(x, f, d, g) + hp(x, 1800) * .7


def wood_crack(r):
    y = np.zeros(int(1.1 * SR)); put(y, splinter(r, .5, r.uniform(260, 420)), 0, 1.3); snap = bp(noise(.03, r), 900, 9000) * np.exp(-T(.03) / .0035); put(y, snap, 0, 2.0); put(y, thump(1, r, .5, r.uniform(110, 150), .05), .001, .9); put(y, splinter(r, .3, 700), r.uniform(.07, .16), .45)
    for _ in range(5): put(y, struck(np.r_[np.hanning(30), np.zeros(5000)], *plank(r, 700, 3600, 5, .02)), r.uniform(.25, .7), r.uniform(.12, .4))    # bits landing
    return tidy(verb1(y, .20, **AIR)[:len(y)], -17, lift=5)


def mast_fall(r):
    """Called at the moment it hits: eleven metres of timber across the deck and rail, then everything it brought with it."""
    y = np.zeros(int(4.2 * SR)); put(y, lp(noise(1.6, r), 95) * np.exp(-T(1.6) / .30), 0, 3.6)
    for a, g, lo in ((0, 1.8, 42), (.035, 1.2, 60), (.21, .9, 55), (.52, .5, 70)): put(y, thump(g, r, 1.4, lo, .16), a, 1.4)
    for a in (0, .02, .06, .13, .24, .4, .62): put(y, splinter(r, .6, r.uniform(180, 420)), a, 1.7 * np.exp(-a * 2.2))
    put(y, bp(noise(.8, r), 400, 6000, 1) * np.exp(-T(.8) / .10), 0, 1.3)
    for _ in range(26): a = r.exponential(.65) + .15; put(y, struck(np.r_[np.hanning(int(r.uniform(30, 90))), np.zeros(9000)], *plank(r, r.uniform(180, 700), 3400, 7, .045)), a, r.uniform(.6, 2.4) * np.exp(-a * .7))
    for a in (.10, .33, .47): put(y, whip(r), a, .55)
    put(y, cloth(1.4, r, 90, 900, 9), .25, 1.4); put(y, creak(1.5, r, 70, 16, 120, 1100), 1.3, .9); return tidy(verb1(y, .22, **AIR)[:len(y)], -11.5, .93, 24, lift=5)


def whip(r):
    """A stay parting."""
    y = np.zeros(int(.4 * SR)); put(y, bp(noise(.05, r), 1500, 11000) * np.exp(-T(.05) / .003), 0, 1.4); t = T(.35); put(y, sweep(noise(.35, r), np.interp(t, [0, .35], [2600, 500]), 4) * np.exp(-t / .07), .004, .8); return y


def mast_groan(r):
    """The two seconds before it goes: fibres loading, popping, letting go."""
    y = np.zeros(int(3.6 * SR)); put(y, creak(2.7, r, 12, 105, 85, 900, .35), 0, 2.2); put(y, creak(1.9, r, 26, 170, 190, 1900, .3), .8, 1.0)
    for a in np.sort(2.9 * r.uniform(.12, 1, 17) ** .6): put(y, splinter(r, .16, r.uniform(300, 800)), a, .25 + .9 * (a / 2.9) ** 2)
    return tidy(verb1(y, .22, **AIR)[:len(y)], -17)


def cannon_roll(r):
    """0 to 0.55 s: straining in its ropes. Then 1.35 s across the planks, faster and faster, into the rail."""
    sec = 2.9; y = np.zeros(int(sec * SR)); t = T(sec)
    for a in (.04, .21, .34, .45): put(y, clank(r, .35), a, r.uniform(.3, .6)); put(y, thump(.6, r, .4, 60, .06), a + .01)
    put(y, creak(.55, r, 30, 90, 200, 1800), 0, .8); u = np.clip((t - .55) / 1.35, 0, 1); v = np.where((t > .55) & (t < 1.9), .55 * 2 * u + .45 * 3 * u * u, 0); speed = np.clip(v / 2.4, 0, 1)
    rough = lp(noise(sec, r), 60) * 14; roll = body(noise(sec, r) * speed ** 1.2 * (1 + .5 * rough), *plank(r, 48, 700, 18, .05)) * 2.6 + lp(noise(sec, r), 130) * speed * 2.2 + bp(noise(sec, r), 500, 2400, 1) * speed ** 2 * .16; y += roll
    pos = np.cumsum(v / 1.35) / SR * 5.8; seams = np.where(np.diff(np.floor(pos / .24)) > 0)[0]
    for i in seams: s = speed[i]; put(y, struck(np.r_[np.hanning(70), np.zeros(5000)], *plank(r, 120, 1300, 8, .035)), i / SR, .9 * s + .1); put(y, clank(r, .12), i / SR, .14 * s)
    put(y, clank(r, .8, 210), 1.9, 1.5); put(y, thump(1.6, r, .9, 50, .12), 1.9, 1.3); put(y, splinter(r, .4), 1.9, .8); return tidy(verb1(y, .14, **DECK)[:len(y)], -14.5, .92, 24, lift=7)


def clank(r, sec, f0=None):
    """Iron on iron: heavy, dull, not a bell."""
    f = f0 or r.uniform(240, 520); q = np.array([1, 1.47, 2.09, 2.56, 3.39, 4.9, 6.1, 7.7]) * r.uniform(.97, 1.03, 8); return modes(sec, f * q, sec * .30 / q ** .8, (1, .9, .7, .8, .5, .4, .3, .2), r) * .5 + bp(noise(sec, r), 1200, 8000) * np.exp(-T(sec) / .004) * .8


def door_jam(r):
    y = np.zeros(int(1.5 * SR)); put(y, thump(1.4, r, .9, r.uniform(70, 85), .10), 0, 1.3); put(y, struck(np.r_[np.hanning(60), np.zeros(20000)], *plank(r, 120, 1900, 16, .07)), 0, 1.4); put(y, splinter(r, .3), .01, .6); put(y, bp(noise(.1, r), 300, 5000) * np.exp(-T(.1) / .012), 0, 1.2)
    for k in range(5): put(y, clank(r, .16, r.uniform(700, 1100)), .07 + .055 * k + r.uniform(0, .02), .30 * .7 ** k)      # latch
    put(y, creak(.7, r, 80, 20, 200, 1600), .28, .8); return tidy(verb1(y, .20, sec=.7, bright=2600, pre=.006, seed=15)[:len(y)], -15.5, lift=7)


def glass(r):
    y = np.zeros(int(1.5 * SR)); put(y, bp(noise(.06, r), 2500, 14000) * np.exp(-T(.06) / .006), 0, 1.2); put(y, thump(.4, r, .3, 180, .02), 0)
    for k in range(64): a = abs(r.normal(0, .02)) if k < 16 else r.exponential(.20) + .03; f = np.exp(r.uniform(np.log(2300), np.log(11500))); d = r.uniform(.008, .05) * (3000 / f) ** .4; put(y, modes(.2, (f, f * r.uniform(1.3, 1.8), f * r.uniform(2.1, 2.7)), (d, d * .6, d * .4), (1, .6, .35), r), a, r.uniform(.05, .5) * np.exp(-a * 2.4))
    put(y, bp(noise(.7, r), 5000, 13000) * np.exp(-T(.7) / .11) * (r.random(int(.7 * SR)) > .8), .02, .3); return tidy(verb1(y, .16, sec=.6, bright=6000, pre=.004, seed=16)[:len(y)], -20)


# ---------- weather and sea
def thunder(r):
    sec = 7.0; near = r.random() < .5; y = np.zeros(int(sec * SR)); n = r.integers(7, 12); at = np.sort(np.r_[0, r.uniform(.05, 1.9, n)])
    for i, a in enumerate(at):
        far = 1 + a * 1.6; g = np.exp(-a * .55) * r.uniform(.5, 1); s = min(3.5, sec - a - .02); put(y, lp(noise(s, r), 420 / far) * env(s, [(0, 0), (.012 * far, 1), (.25, .5), (s, 0)], 2.2), a, 3.6 * g)
        if near and a < .7: put(y, bp(noise(.5, r), 500, 7000 / far, 1) * np.exp(-T(.5) / .05) * (1 + 1.5 * (r.random(int(.5 * SR)) > .97)), a, .8 * g)
    y += lp(noise(sec, r), 85) * env(sec, [(0, 0), (.15, 1), (2.2, .7), (sec, 0)], 1.3) * (1 + 8 * lp(noise(sec, r), 3)) * 1.6; return tidy(verb1(y, .5, sec=3.4, bright=900, pre=.05, seed=17)[:len(y)], -15, .92, 24)


def wave_hit(r):
    sec = 3.4; y = np.zeros(int(sec * SR)); put(y, lp(noise(1.2, r), 130) * env(1.2, [(0, 0), (.02, 1), (1.2, 0)], 2.6), .03, 2.4); put(y, thump(1.5, r, 1.2, 46, .16), .03, 1.6); put(y, struck(noise(.2, r) * np.exp(-T(.2) / .03), *plank(r, 70, 600, 12, .12)), .04, .6)
    t = T(sec); fc = np.interp(t, [0, .06, .5, 1.6, sec], [700, 5200, 3400, 1700, 900]); wash = sweep(noise(sec, r), fc, .55) * env(sec, [(0, .1), (.05, 1), (.3, .85), (1.2, .33), (sec, 0)], 1.7) * (1 + 6 * lp(noise(sec, r), 14)); y += wash * 1.0
    n = 700; fall = np.array([.2, 3, 8, 7, 5, 3, 2, 1, .5, .2]); 
    for a in r.choice(10, n, p=fall / fall.sum()) + r.uniform(0, 1, n): w = r.uniform(.002, .008); put(y, sweep(noise(w, r), r.uniform(1200, 6000), 1.1) * np.hanning(int(w * SR)), .05 + a * .29, .6 * r.uniform(.1, 1) ** 2)
    put(y, bubbles(2.2, 170, 220, 1800, r, [1, 5, 6, 4, 3, 2, 1]), .3, .3); return tidy(verb1(y, .14, **AIR)[:len(y)], -14, .92, 24)


# ---------- people and brass
def whistle(r):
    """Two fingers and a lungful. Mostly tone, but the breath never quite goes away."""
    kind = r.integers(0, 2); sec = .78; t = T(sec); f = np.interp(t, [0, .05, .22, .30, .36, .62, sec], [1500, 2050, 2150, 2450, 2900, 2820, 2050] if kind else [1450, 2300, 2750, 2350, 2300, 2850, 2300]) * r.uniform(.95, 1.05); f = lp(np.r_[np.full(4000, f[0]), f], 22, 1)[4000:]; f *= 1 + .006 * lp(noise(sec, r), 30) * 9
    e = env(sec, [(0, 0), (.02, .7), (.20, 1), (.27, .55), (.34, 1), (.6, .9), (sec, 0)], 1.2) * (1 + .5 * lp(noise(sec, r), 45) * 5); ph = 2 * np.pi * np.cumsum(f) / SR; y = (np.sin(ph) + .05 * np.sin(2 * ph) + .02 * np.sin(3 * ph)) * e; y += sweep(noise(sec, r), f, 9) * e * .55 + sweep(noise(sec, r), f * 1.9, 1.5) * e * .05
    return tidy(verb1(np.r_[y, np.zeros(int(.6 * SR))], .16, **AIR)[:int(1.35 * SR)], -19)


def bell_toll(r):
    """The Drowned Bell. Bigger than it should be, and wet: the pitch leans as the water moves in it."""
    sec = 9.0; x = bell(hz(50), sec, r, .8, 1.5); t = T(sec); lean = (np.sin(2 * np.pi * .31 * t) * .5 + np.sin(2 * np.pi * .83 * t + 1) * .25) * .0011 * np.clip(t / .6, 0, 1) * SR * .35; i = np.clip(np.arange(len(t)) - lean - 0, 0, len(t) - 1); y = np.interp(i, np.arange(len(t)), x)
    put(y, thump(1, r, .8, 58, .09), 0, .5); y += bubbles(sec, 9, 180, 700, r, [3, 4, 3, 2, 1, .5, 0.1]) * .05 * np.exp(-t / 2); return tidy(verb1(y, .34, sec=3.2, bright=1600, pre=.03, seed=18)[:len(y)] * np.interp(t, [0, 7, 9], [1, 1, 0]), -15, .9, 24)


def clap(r):
    """One pair of cupped hands, close and dry: a crack, the hollow between the palms, and hardly any deck."""
    y = np.zeros(int(.3 * SR)); f = r.uniform(950, 1250)
    for k, at in enumerate((0, r.uniform(.0015, .004))): put(y, bp(noise(.05, r), 900, 5200, 1) * np.exp(-T(.05) / .006), .003 + at, 1.1 - .4 * k)      # fingers land a hair after the palm
    put(y, bp(noise(.09, r), f * .7, f * 1.45, 2) * np.exp(-T(.09) / .016), .004, 2.4); put(y, thump(.35, r, .15, r.uniform(210, 260), .014), .003)
    return tidy(verb1(y, .05, **DECK)[:int(.3 * SR)] * np.interp(T(.3), [0, .2, .3], [1, 1, 0]), -21)


# ---------- interface: small things on the captain's table
def knock(r, f, sec=.12): return struck(np.r_[np.hanning(24), np.zeros(int(sec * SR))], (f, f * 2.3, f * 3.7, f * 5.2), (.012, .007, .004, .003), (1, .6, .35, .2)) * .9 + np.r_[bp(noise(.01, r), 1500, 7000) * np.exp(-T(.01) / .002) * .25, np.zeros(int(sec * SR) + 24 - int(.01 * SR))]
def ui_move(r): return tidy(verb1(knock(r, r.uniform(780, 860)), .10, sec=.35, bright=4000, pre=.002, seed=19)[:int(.16 * SR)], -30)
def ui_select(r): y = np.zeros(int(.35 * SR)); put(y, knock(r, 520), 0); put(y, knock(r, 760), .055, .8); put(y, bp(noise(.05, r), 300, 2500) * np.exp(-T(.05) / .01), 0, .15); return tidy(verb1(y, .12, sec=.4, bright=4000, pre=.002, seed=19)[:len(y)], -26)
def ui_start(r):
    """Ship's bell, two quick strokes, the way a watch is changed."""
    y = np.zeros(int(2.6 * SR)); put(y, bell(hz(81), 2.4, r, .9), 0); put(y, bell(hz(81), 2.2, r, .9), .235, .85); return tidy(verb1(y, .20, sec=1.2, bright=5000, pre=.01, seed=20)[:len(y)] * np.interp(T(2.6), [0, 1.6, 2.6], [1, 1, 0]), -21)
def tick(r, k=[0]): k[0] += 1; f = 2150 if k[0] % 2 else 1720; y = modes(.1, (f, f * 1.83, f * 2.7, f * 3.9), (.006, .005, .003, .002), (1, .8, .6, .5), r); y += bp(noise(.1, r), 2500, 9000) * np.exp(-T(.1) / .0016) * 1.2; put(y, knock(r, 640, .07), .004, .35); return tidy(verb1(y, .10, sec=.25, bright=6000, pre=.001, seed=21)[:int(.12 * SR)], -25)


def pump(r):
    """One stroke of the ship's pump: the handle complains going down, the leather lands, and a gulp of water comes up the pipe and slops away."""
    y = np.zeros(int(1.25 * SR)); put(y, creak(.42, r, r.uniform(30, 40), r.uniform(70, 90), 260, 1900), 0, .55); put(y, thump(.8, r, .4, r.uniform(88, 104), .045), .40, 1.0); put(y, struck(np.r_[np.hanning(50), np.zeros(9000)], *plank(r, 260, 1400, 6, .035)), .40, .5)
    gulp = sweep(noise(.42, r), np.interp(T(.42), [0, .2, .42], [240, 620, 380]), 3) * env(.42, [(0, 0), (.12, 1), (.42, 0)], 1.6); put(y, gulp, .36, .9); put(y, water_slap(.5, r, 260, 2600, .12), .62, .45); put(y, bubbles(.55, 34, 240, 1000, r, [2, 4, 3, 1]), .55, .20)
    put(y, creak(.3, r, 60, 34, 260, 1700), .86, .3); return tidy(verb1(y, .12, sec=.5, bright=2200, pre=.004, seed=22)[:len(y)] * np.interp(T(1.25), [0, 1.05, 1.25], [1, 1, 0]), -22, lift=5)


ONE = dict(step_wood=(step_wood, 8), step_wet=(step_wet, 6), land=(land, 4), jump=(jump, 4), grab=(grab, 5), drop=(drop, 4), throw=(throw, 4), splash_small=(splash_small, 5), splash_big=(splash_big, 4), land_raft=(land_raft, 5), wood_creak=(wood_creak, 7), wood_crack=(wood_crack, 5),
           mast_fall=(mast_fall, 1), mast_groan=(mast_groan, 1), cannon_roll=(cannon_roll, 2), door_jam=(door_jam, 2), pump=(pump, 4), glass=(glass, 4), bell_toll=(bell_toll, 1), thunder=(thunder, 4), wave_hit=(wave_hit, 4), whistle=(whistle, 3), clap=(clap, 4), ui_move=(ui_move, 3), ui_select=(ui_select, 2), ui_start=(ui_start, 1), tick=(tick, 4))


# ---------- loops
def slow(sec, r, hz_, lo, hi):
    """A wandering control that comes back to where it began, so the loop has no seam to hear."""
    n = max(4, int(sec * hz_)); p = r.uniform(lo, hi, n); from_ = np.arange(-3, n + 4) / n * sec; from scipy.interpolate import CubicSpline; return np.clip(CubicSpline(from_, p[np.arange(-3, n + 4) % n])(T(sec)), 0, None)





def tile(c, extra): return np.r_[c, c[:extra]]


def L_wind(r, sec=17.0):
    X = 1.5; n = int(sec * SR); k = int(X * SR); ch = []; gust = tile(slow(sec, r, .35, .25, 1.0), k); howl = tile(slow(sec, r, .5, .0, 1.0), k)
    for c in range(2):
        g = np.clip(gust + tile(slow(sec, r, .8, -.12, .12), k), .05, 2); x = noise(sec + X, r); y = sweep(x, 220 + 620 * g, .6) * g ** 1.3 + lp(noise(sec + X, r), 170) * g * .9
        for f, q in ((430, 14), (655, 18), (905, 22)): y += sweep(noise(sec + X, r), f * (1 + .16 * (g - .6)) * (1 + (c - .5) * .012), q) * np.clip(howl * g - .25, 0, 1) ** 1.5 * .9          # rigging starting to sing
        y += hp(noise(sec + X, r), 3500, 1) * g ** 2 * .05; ch.append(y)
    return loop(np.stack(ch), n, k), -24


def L_rain(r, sec=13.0):
    X = 1.0; n = int(sec * SR); k = int(X * SR); N = n + k; ch = []
    for c in range(2):
        bed = bp(noise(sec + X, r), 1400, 9500, 1) * .10 + bp(noise(sec + X, r), 380, 1500, 1) * .05; d = np.zeros(N)
        for a in r.uniform(0, sec + X - .02, int(330 * (sec + X))): w = int(r.uniform(.0008, .0045) * SR); i = int(a * SR); d[i:i + w] += r.standard_normal(w) * np.hanning(w) * r.uniform(.1, 1) ** 3
        wood = struck(d * (r.random(N) > -1), *plank(r, 380, 2600, 14, .010)) * .5; near = np.zeros(N)
        for a in r.uniform(0, sec + X - .05, int(16 * (sec + X))): put(near, struck(np.r_[np.hanning(int(r.uniform(8, 26))), np.zeros(1500)], *plank(r, 500, 3400, 5, .012)), a, r.uniform(.4, 2.4) ** 1.5); 
        ch.append(peak(bed * .8 + bp(d, 900, 7000, 1) * .30 + wood * .9 + near * .16, 5000, -7, .7, 'high'))
    return loop(np.stack(ch), n, k), -26


def L_sea(r, sec=21.0):
    X = 2.0; n = int(sec * SR); k = int(X * SR); ch = []; swell = tile(slow(sec, r, .28, .1, 1.0), k)
    for c in range(2):
        s = np.clip(swell + tile(slow(sec, r, .6, -.18, .18), k), .03, 2); y = lp(noise(sec + X, r), 95) * (.5 + s) * 1.3 + sweep(noise(sec + X, r), 320 + 900 * s, .5) * s ** 1.4 * .9 + bp(noise(sec + X, r), 1800, 7000, 1) * s ** 2.4 * .16
        for a in r.uniform(0, sec + X - 1.2, int(1.1 * (sec + X))): put(y, water_slap(.8, r, 200, r.uniform(700, 1700), r.uniform(.08, .2)) + lp(noise(.8, r), 160) * np.exp(-T(.8) / .08) * .8, a, r.uniform(.1, .55))      # slaps on the hull
        ch.append(y + bubbles(sec + X, 26, 250, 1400, r) * .10)
    return loop(np.stack(ch), n, k), -24


def L_flood(r, sec=14.0):
    """Sea coming in through a stove plank: a hard jet, a churning pool, and big slow gulps."""
    X = 1.2; n = int(sec * SR); k = int(X * SR); ch = []; jet = tile(slow(sec, r, 1.6, .65, 1.0), k); gulps = bubbles(sec + X, 34, 110, 520, r) * .55
    for c in range(2):
        y = sweep(noise(sec + X, r), 900 + 500 * jet, .5) * jet * .55 + bp(noise(sec + X, r), 2200, 8000, 1) * jet ** 2 * .14 + lp(noise(sec + X, r), 210) * (.7 + .5 * jet) * 1.1; ch.append(y + gulps * .8 + bubbles(sec + X, 170, 350, 2400, r) * .22)
    x = np.stack(ch); ir = room(sec=.9, bright=1500, pre=.005, seed=22); x = x + np.stack([sg.fftconvolve(x[c], ir[c])[:x.shape[1]] for c in (0, 1)]) * .35; return loop(x, n, k), -23


def L_groan(r, sec=19.0):
    """The hull working. Written into a circle, so creaks that start near the end finish at the start."""
    n = int(sec * SR); y = np.zeros((2, n + int(4 * SR)))
    for a in np.arange(0, sec - .3, 1.25): s = r.uniform(1.2, 3.0); lo = r.uniform(70, 170); x = creak(s, r, r.uniform(9, 26), r.uniform(18, 62), lo, lo * 9, .4); put(y, pan(np.r_[x, np.zeros(SR // 2)], r.uniform(-.7, .7)), a + r.uniform(0, .8), r.uniform(.4, 1.0))
    for _ in range(9): put(y, pan(struck(np.r_[np.hanning(140), np.zeros(26000)], *plank(r, 48, 420, 12, .12)), r.uniform(-.6, .6)), r.uniform(0, sec), r.uniform(.25, .6))
    x = verb(y, .5, sec=1.5, bright=900, pre=.01, seed=23); x = wrap(x, n); X = int(1.0 * SR); bed = np.stack([lp(noise(sec + 1.0, r), 75) * .10 for _ in (0, 1)]); return x + loop(bed, n, X) * np.abs(x).max(), -25


def L_under(r, sec=12.0):
    X = 1.2; n = int(sec * SR); k = int(X * SR); m = tile(slow(sec, r, .5, .5, 1.0), k); ch = [lp(noise(sec + X, r), 130, 3) * m * 2.4 + sweep(noise(sec + X, r), 200 + 120 * m, 2) * .5 + lp(bubbles(sec + X, 12, 180, 900, r), 1200) * .5 for _ in (0, 1)]; return loop(np.stack(ch), n, k), -25


LOOPS = dict(wind=L_wind, rain=L_rain, sea=L_sea, flood=L_flood, groan=L_groan, underwater=L_under)


if __name__ == '__main__':
    import zlib
    want = sys.argv[1:]
    for name, (fn, count) in ONE.items():
        if want and name not in want: continue
        for i in range(count): save(f'{OUT}/Sfx/{name}_{i + 1}.wav', fn(rng(zlib.crc32(name.encode()) % 99991 + i * 17)), .02)
        print(name, count, flush=True)
    for name, fn in LOOPS.items():
        if want and name not in want: continue
        x, level = fn(rng(zlib.crc32(name.encode()) % 9973)); x = hp(np.concatenate([x, x], 1), 26)[:, x.shape[1]:]; x *= 10 ** ((level - lufs(x)) / 20); save(f'{OUT}/Loops/{name}.wav', limit(x) if np.abs(x).max() > .89 else x, 0); print('loop', name, flush=True)
