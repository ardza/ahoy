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


def bite(r):
    """Teeth through a soft skin: a short wet crunch, the piece torn off, and half a chew after it."""
    y = np.zeros(int(.40 * SR)); w = r.uniform(.06, .085)
    for a in np.sort(r.uniform(0, w, 26)): d = r.uniform(.002, .006); put(y, sweep(noise(d, r), r.uniform(800, 3400), 1.3) * np.hanning(int(d * SR)), .003 + a, r.uniform(.4, 1.1) * (1 - .5 * a / w))
    put(y, bp(noise(w, r), 600, 3800, 1) * env(w, [(0, 0), (.005, 1), (w, 0)], 1.4), .003, .30); put(y, thump(.3, r, .12, r.uniform(190, 250), .014), .003, .8)
    put(y, bp(noise(.09, r), 900, 3000, 1) * np.hanning(int(.09 * SR)), .05, .22); put(y, bubbles(.09, 60, 420, 1500, r), .05, .30)
    put(y, bp(noise(.08, r), 350, 1700, 1) * np.hanning(int(.08 * SR)), r.uniform(.21, .24), .16); return tidy(verb1(y, .03, **DECK)[:int(.40 * SR)] * np.interp(T(.40), [0, .30, .40], [1, 1, 0]), -24)


def gulp(r):
    """One swallow: a sip at the lips, then the throat closing, low and round."""
    y = np.zeros(int(.4 * SR)); put(y, bp(noise(.07, r), 1500, 5200, 1) * np.hanning(int(.07 * SR)), .0, .10); put(y, bubbles(.08, 50, 700, 1900, r), .02, .18)
    s = .11; f = np.interp(T(s), [0, .05, s], [r.uniform(170, 200), r.uniform(290, 340), r.uniform(200, 230)]); tone = np.sin(2 * np.pi * np.cumsum(f) / SR) + .35 * np.sin(4 * np.pi * np.cumsum(f) / SR)
    put(y, tone * np.hanning(int(s * SR)) ** 1.3, .11, .8); put(y, lp(noise(s, r), 700) * np.hanning(int(s * SR)), .11, .5); return tidy(verb1(y, .03, **DECK)[:int(.4 * SR)] * np.interp(T(.4), [0, .32, .4], [1, 1, 0]), -25)


def crunch(r):
    """Ship's biscuit: one hard snap, a scatter of small breaks behind it, then one dry chew. The skull closes round it, so it has some low in it."""
    y = np.zeros(int(.44 * SR)); put(y, splinter(r, .11, r.uniform(700, 950)), .004, 1.1); put(y, bp(noise(.02, r), 1100, 7000) * np.exp(-T(.02) / .003), .004, 1.1); put(y, thump(.4, r, .12, r.uniform(230, 290), .012), .004, .6)
    for at, g, n in ((.03, .8, 14), (r.uniform(.20, .24), .42, 15)):
        for a in np.sort(r.uniform(0, .10, n)): w = r.uniform(.0015, .006); put(y, sweep(noise(w, r), r.uniform(1300, 4600), 1.4) * np.hanning(int(w * SR)), at + a, g * r.uniform(.3, 1.4))
        put(y, bp(noise(.09, r), 260, 900, 1) * np.hanning(int(.09 * SR)), at, .22 * g)
    return tidy(verb1(y, .03, **DECK)[:int(.44 * SR)] * np.interp(T(.44), [0, .35, .44], [1, 1, 0]), -23)


def swig(r):
    """From the jug: the cork out, the drink lurching in the neck, one swallow."""
    y = np.zeros(int(.68 * SR)); t = T(.07); f = np.interp(t, [0, .02, .07], [330, 520, 560]) * r.uniform(.94, 1.06); put(y, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .013), .006, 1.0); put(y, bp(noise(.012, r), 900, 5000) * np.exp(-T(.012) / .002), .004, .5)
    for k in range(2): t = T(.11); f = r.uniform(185, 215) * (1 + .13 * k) * (1 + .5 * t / .12); put(y, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.hanning(len(t)) ** 1.2, .12 + .10 * k + r.uniform(-.01, .01), .75 - .12 * k)
    put(y, bubbles(.24, 45, 350, 1300, r), .11, .22); put(y, gulp(r) * 6, .30, .8)
    return tidy(verb1(y, .04, **DECK)[:int(.68 * SR)] * np.interp(T(.68), [0, .60, .68], [1, 1, 0]), -24)


def lantern_on(r):
    """Steel on flint, the wick taking it with a soft breath, the little glass door shut."""
    y = np.zeros(int(.85 * SR)); s = .07; put(y, bp(noise(s, r), 2600, 10000) * env(s, [(0, .3), (.03, 1), (s, 0)], 1.6) * (.6 + .4 * np.sin(2 * np.pi * r.uniform(170, 230) * T(s))), .004, .55); put(y, clank(r, .06, r.uniform(1500, 1900)), .004, .16)
    b = .42; put(y, sweep(noise(b, r), np.interp(T(b), [0, .07, b], [260, 950, 330]), .8) * env(b, [(0, 0), (.05, 1), (.16, .4), (b, 0)], 1.6), .09, .85); put(y, lp(noise(b, r), 180) * env(b, [(0, 0), (.05, 1), (b, 0)], 2.4), .09, .9)
    for a in r.uniform(.18, .5, 5): put(y, bp(noise(.004, r), 1800, 7000) * np.hanning(int(.004 * SR)), a, .22)
    put(y, clank(r, .10, r.uniform(980, 1200)), .56, .26); put(y, modes(.16, (2900, 4700, 6900), (.03, .02, .012), (1, .5, .3), r), .562, .05); return tidy(verb1(y, .07, **DECK)[:int(.85 * SR)] * np.interp(T(.85), [0, .75, .85], [1, 1, 0]), -25)


def lantern_off(r):
    """The door, one puff, and it is gone."""
    y = np.zeros(int(.5 * SR)); put(y, clank(r, .08, r.uniform(1050, 1250)), .004, .22); p = .17; put(y, sweep(noise(p, r), np.interp(T(p), [0, .04, p], [700, 1500, 500]), .8) * env(p, [(0, 0), (.03, 1), (p, 0)], 1.8), .07, .8)
    put(y, lp(noise(p, r), 240) * env(p, [(0, 0), (.02, 1), (p, 0)], 2.2), .07, .9); put(y, hp(noise(.16, r), 4200) * np.exp(-T(.16) / .05) * .05, .2); return tidy(verb1(y, .07, **DECK)[:int(.5 * SR)] * np.interp(T(.5), [0, .4, .5], [1, 1, 0]), -26)


def tubes(r, out):
    """Brass sliding in felt, tube by tube, each stopping on its collar. Out they climb in pitch, in they fall."""
    y = np.zeros(int(.62 * SR)); at = .003
    for k in range(3):
        q = k if out else 2 - k; s = r.uniform(.085, .11) * (1 if out else .8); f = 1500 + 420 * q; rub = sweep(noise(s, r), np.linspace(f * .8, f * 1.25, int(s * SR)) if out else np.linspace(f * 1.2, f * .8, int(s * SR)), 1.6) * env(s, [(0, .35), (s * .7, 1), (s, .2)], 1.2)
        put(y, rub, at, .30); at += s; b = 760 + 170 * q; put(y, modes(.14, (b, b * 1.52, b * 2.31, b * 3.7), (.016, .012, .008, .005), (1, .7, .5, .3), r), at, .42); put(y, knock(r, 300 + 40 * q, .05), at, .5); at += r.uniform(.018, .035)
    return tidy(verb1(y, .06, **DECK)[:int(.62 * SR)] * np.interp(T(.62), [0, .54, .62], [1, 1, 0]), -25)


def glass_open(r): return tubes(r, True)
def glass_shut(r): return tubes(r, False)


def lift(r):
    """One thing off the pile: it scrapes free of its neighbours, they settle, and a hand closes on it."""
    y = np.zeros(int(.6 * SR)); s = r.uniform(.12, .17); put(y, struck(noise(s, r) * env(s, [(0, .3), (.03, 1), (s, 0)], 1.3) * .35, *plank(r, 320, 2100, 9, .014)), .004, .8); put(y, bp(noise(s, r), 700, 3200, 1) * env(s, [(0, .2), (.03, 1), (s, 0)], 1.5), .004, .14)
    for a, v in ((.02, .35), (s + r.uniform(.02, .05), .55), (s + r.uniform(.10, .17), .28)): put(y, thump(v, r, .25, r.uniform(150, 215), .028), a); put(y, struck(np.r_[np.hanning(46), np.zeros(6000)], *plank(r, 330, 1900, 6, .03)), a, v * .7)
    put(y, cloth(.2, r, 500, 3800, 5), .06, .16); return tidy(verb1(y, .09, **DECK)[:int(.6 * SR)] * np.interp(T(.6), [0, .5, .6], [1, 1, 0]), -22, lift=4)


def fan_open(r):
    """A stiff cloth opened on a table. Hardly there."""
    s = r.uniform(.15, .18); y = np.zeros(int(.26 * SR)); put(y, sweep(noise(s, r), np.interp(T(s), [0, s], [650, 1900]), .8) * env(s, [(0, 0), (.05, 1), (s, 0)], 1.7), .002, .6); put(y, knock(r, r.uniform(430, 480), .06), .004, .30); return tidy(verb1(y, .08, sec=.35, bright=4000, pre=.002, seed=19)[:len(y)], -34)


def fan_take(r):
    """Chosen: two fingertips on wood, lower than anything the menus do."""
    y = np.zeros(int(.2 * SR)); put(y, knock(r, r.uniform(400, 440)), .002); put(y, knock(r, r.uniform(590, 630), .08), .036, .55); return tidy(verb1(y, .08, sec=.35, bright=4000, pre=.002, seed=19)[:len(y)], -31)


# ---------- the shark: nothing sudden except what is really sudden, and no music in any of it
def shark_knock(r):
    """Something heavy and soft coming up under the logs. One blow, the raft taking it, a rub along the underside, and then you wait."""
    y = np.zeros(int(1.7 * SR)); put(y, lp(noise(.5, r), 150) * np.exp(-T(.5) / .07), .003, 2.6); put(y, thump(1.5, r, .9, r.uniform(50, 58), .12, .6), .003, 1.5)
    put(y, struck(np.r_[np.hanning(150), np.zeros(26000)], *plank(r, 95, 900, 14, .13)), .004, 1.5)      # the whole deck answers
    for a in (.06, .11, .19): put(y, struck(np.r_[np.hanning(70), np.zeros(9000)], *plank(r, 240, 1500, 6, .045)), a + r.uniform(0, .02), 1.0)
    put(y, body(noise(.75, r) * env(.75, [(0, 0), (.2, 1), (.75, 0)], 1.5) * (1 + 5 * lp(noise(.75, r), 26)), *plank(r, 110, 1100, 14, .03)), .32, 2.6); put(y, bubbles(1.1, 26, 110, 520, r, [1, 4, 4, 3, 2, 1]), .25, .45)
    return tidy(verb1(y, .12, sec=.7, bright=1400, pre=.006, seed=24)[:len(y)] * np.interp(T(1.7), [0, 1.3, 1.7], [1, 1, 0]), -14.5, .92, 24, lift=9)


def shark_rush(r):
    """0.8 s that end exactly where the jaws close: a hill of water, all weight at first, the hiss of its front coming up last."""
    X = .8; t = T(X); u = t / X; e = .03 + .97 * u ** 2.6; y = lp(noise(X, r), 120, 2) * e * 3.0; y += sweep(noise(X, r), 170 + 520 * u ** 2, .8) * e * 1.3 * (1 + 2.2 * lp(noise(X, r), 24)); y += sweep(noise(X, r), 900 + 2300 * u ** 2, .6) * u ** 4.5 * .7
    y += bubbles(X, 90, 140, 800, r, [1, 2, 4, 7, 10]) * .35 * u; return tidy(y, -14, .92, 24)


def shark_bite(r):
    """Jaws on the edge log, and then it hangs there. 0: the clap and teeth going in. To 1.25 s it shakes the timber, five times, tiring a little.
    To 1.6 it slides back off with its teeth dragging and the sea takes it in. Any moment of it can be the last: a hit fades it out."""
    X = 2.1; y = np.zeros(int(X * SR)); put(y, thump(1.6, r, .7, r.uniform(66, 78), .08), 0, 1.5); put(y, bp(noise(.03, r), 500, 6000) * np.exp(-T(.03) / .005), 0, 1.6)
    for a in (0, .018, .05, .09): put(y, splinter(r, .3, r.uniform(240, 480)), a + r.uniform(0, .01), 1.2 * np.exp(-a * 6))
    put(y, water_slap(.6, r, 200, 3000, .16), .01, .9); put(y, creak(.42, r, 46, 110, 130, 1300, .4), .06, 1.4)
    hang = [np.pi / 14 * k + r.uniform(-.008, .008) for k in range(1, 6)]      # where SharkRules.Shake is quickest
    for k, a in enumerate(hang):
        g = (1, .95, .85, .8, .6)[k] * r.uniform(.9, 1.1); put(y, thump(.9, r, .35, r.uniform(78, 104), .05), a, 1.2 * g); put(y, struck(np.r_[np.hanning(80), np.zeros(9000)], *plank(r, 150, 1300, 9, .05)), a + .004, .7 * g)
        put(y, creak(.21, r, *((60, 130) if k % 2 else (120, 55)), r.uniform(150, 240), 1700, .4), a + .015, 1.6 * g); put(y, water_slap(.35, r, 240, r.uniform(2400, 4400), r.uniform(.05, .09)), a + r.uniform(.03, .07), .8 * g)
    t = T(1.25); put(y, bp(noise(1.25, r), 260, 1500, 1) * (.5 + .5 * np.sin(2 * np.pi * 4.45 * t - 1.2) ** 2) * env(1.25, [(0, 0), (.08, 1), (1.05, .7), (1.25, 0)]), .05, .34)      # the water it stands in
    for a in r.uniform(.1, 1.45, 230): w = r.uniform(.002, .007); put(y, sweep(noise(w, r), r.uniform(1100, 4800), 1.2) * np.hanning(int(w * SR)), a, .35 * r.uniform(.1, 1) ** 2)
    pts = [(0, 1), (.13, .9)] + [q for a in hang for q in ((a - .035, .34), (a - .004, 1), (a + .10, .8))] + [(1.24, .4), (X, 1)]; y *= np.interp(T(X), *zip(*pts))      # it gathers itself between one pull and the next
    e = env(.36, [(0, 0), (.05, 1), (.28, .8), (.36, 0)], 1.2); put(y, body(noise(.36, r) * e * (1 + 6 * lp(noise(.36, r), 40)), *plank(r, 170, 1900, 14, .02)), 1.24, 3.0); put(y, creak(.32, r, 130, 38, 200, 1700, .4), 1.25, 1.0)      # teeth down the log
    put(y, lp(noise(.7, r), 330) * env(.7, [(0, 0), (.16, 1), (.7, 0)], 1.8), 1.38, 1.7); put(y, sweep(noise(.6, r), np.interp(T(.6), [0, .15, .6], [500, 1700, 500]), .7) * env(.6, [(0, 0), (.14, 1), (.6, 0)], 1.8), 1.40, .8); put(y, bubbles(.65, 90, 150, 900, r, [2, 5, 4, 2, 1]), 1.42, .5)
    return tidy(verb1(y, .07, **AIR)[:len(y)] * np.interp(T(X), [0, 1.75, X], [1, 1, 0]), -13, .92, 26, lift=6)


def shark_wood(r):
    """An oar, a boot or a shovel against something like a wet sack of sand."""
    y = np.zeros(int(.75 * SR)); put(y, lp(noise(.3, r), 420) * np.exp(-T(.3) / .035), .002, 2.2); put(y, thump(1.1, r, .4, r.uniform(84, 100), .04, .3), .002, 1.2); put(y, bp(noise(.05, r), 500, 2600, 1) * np.exp(-T(.05) / .009), .002, 1.2)
    put(y, struck(np.r_[np.hanning(60), np.zeros(9000)], *plank(r, 300, 1700, 7, .03)), .003, .55); put(y, water_slap(.4, r, 260, 3800, .07), .035, .45); put(y, bubbles(.45, 50, 260, 1500, r, [3, 4, 2, 1]), .07, .25)
    return tidy(verb1(y, .10, **AIR)[:len(y)] * np.interp(T(.75), [0, .55, .75], [1, 1, 0]), -16.5, lift=5)


def shark_blade(r):
    """Steel. Nothing rings, because it has gone in: a short tearing slice, a dull stop, and the water breaking up as it twists away."""
    y = np.zeros(int(1.0 * SR)); s = .085; put(y, sweep(noise(s, r), np.interp(T(s), [0, s], [r.uniform(4600, 5400), 1300]), 1.1) * env(s, [(0, 0), (.01, 1), (s, .1)], 1.3), .002, 1.7)
    put(y, thump(.8, r, .3, r.uniform(96, 118), .03, .3), .045, 1.1); put(y, lp(noise(.2, r), 500) * np.exp(-T(.2) / .025), .045, 1.5); put(y, sweep(noise(.1, r), np.interp(T(.1), [0, .1], [1700, 700]), 2.5) * np.hanning(int(.1 * SR)), .10, .7)
    for a in np.sort(r.uniform(.16, .62, 4)): put(y, water_slap(.3, r, 260, r.uniform(2200, 4200), r.uniform(.035, .07)), a, r.uniform(.35, .7))
    put(y, bubbles(.7, 80, 240, 1600, r, [3, 5, 4, 2, 1]), .15, .3); return tidy(verb1(y, .10, **AIR)[:len(y)] * np.interp(T(1.0), [0, .8, 1.0], [1, 1, 0]), -16.5, lift=3)


def shark_tail(r):
    """It turns under and the tail comes down flat: a crack like a plank dropped on the sea, then rain."""
    y = np.zeros(int(2.4 * SR)); put(y, bp(noise(.12, r), 500, 5200, 1) * np.exp(-T(.12) / .010), .002, 2.2); put(y, lp(noise(.5, r), 260) * np.exp(-T(.5) / .06), .002, 2.6); put(y, water_slap(.6, r, 220, 4600, .11), .008, 1.2)
    fall = np.array([.5, 7, 8, 5, 3, 1.6, .8, .4, .2, .1])
    for a in r.choice(10, 330, p=fall / fall.sum()) + r.uniform(0, 1, 330): w = r.uniform(.002, .007); put(y, sweep(noise(w, r), r.uniform(1300, 6000), 1.2) * np.hanning(int(w * SR)), .1 + a * .2, .5 * r.uniform(.1, 1) ** 2)
    put(y, bubbles(1.6, 120, 170, 1500, r, [3, 6, 5, 3, 2, 1]), .12, .35); return tidy(verb1(y, .12, **AIR)[:len(y)] * np.interp(T(2.4), [0, 1.9, 2.4], [1, 1, 0]), -14.5, .92, 26)


def shark_roll(r):
    """The end of it. A great weight turning over, no hurry, the water closing, and then only the sea."""
    X = 4.2; y = np.zeros(int(X * SR)); put(y, lp(noise(2.6, r), 210) * env(2.6, [(0, 0), (.7, 1), (1.3, .5), (2.6, 0)], 1.6), 0, 2.2); put(y, sweep(noise(2.8, r), np.interp(T(2.8), [0, .8, 2.8], [500, 1500, 600]), .6) * env(2.8, [(0, 0), (.8, 1), (2.8, 0)], 1.8) * (1 + 3 * lp(noise(2.8, r), 12)), .1, .55)
    put(y, water_slap(.9, r, 180, 1500, .16), .85, .8); put(y, thump(.6, r, .6, 58, .09, .2), .85, .7); put(y, bubbles(3.4, 34, 120, 700, r, [2, 5, 6, 5, 4, 3, 2, 1, .5, .2]), .6, .55)
    return tidy(verb1(y, .14, **AIR)[:len(y)] * np.interp(T(X), [0, 3.2, X], [1, 1, 0]), -18, .9, 24)


# ---------- fishing: a branch, a wooden winder, a length of cord. Nothing on it is metal but the hook.
def float_land(r):
    """A cork the size of a thumb, let down on the water."""
    y = np.zeros(int(.45 * SR)); put(y, drip(r.uniform(520, 640), r, .10, 1.8), .004, .9); put(y, water_slap(.12, r, 500, 4200, .012), .001, .45); put(y, drip(r.uniform(820, 1100), r, .08), r.uniform(.07, .11), .35); put(y, bubbles(.25, 24, 700, 2200, r, [3, 2, 1]), .05, .12); return tidy(verb1(y, .05, **AIR)[:len(y)] * np.interp(T(.45), [0, .34, .45], [1, 1, 0]), -29)


def float_dip(r):
    """A nibble. You hear it only if you are waiting for it."""
    y = np.zeros(int(.3 * SR)); put(y, drip(r.uniform(760, 980), r, .07, 1.2), .003, .8); put(y, drip(r.uniform(1100, 1500), r, .06), r.uniform(.045, .08), .3); put(y, bp(noise(.06, r), 900, 3200, 1) * np.hanning(int(.06 * SR)), .0, .08); return tidy(y * np.interp(T(.3), [0, .2, .3], [1, 1, 0]), -34)


def float_under(r):
    """Pulled down hard: the water shuts over the cork with one round gulp, and swirls."""
    y = np.zeros(int(.95 * SR)); put(y, water_slap(.2, r, 400, 5200, .028), .001, 1.8); t = T(.17); f = r.uniform(215, 245) * (1 + 1.5 * (t / .17) ** 1.4); put(y, np.sin(2 * np.pi * np.cumsum(f) / SR) * env(.17, [(0, 0), (.012, 1), (.17, 0)], 1.7), .008, 1.5)
    put(y, drip(r.uniform(520, 640), r, .14, 2.4), .10, 1.7); put(y, bubbles(.7, 60, 380, 1900, r, [6, 5, 3, 2, 1, .5]), .09, .32); put(y, sweep(noise(.6, r), np.interp(T(.6), [0, .12, .6], [500, 1100, 500]), .9) * env(.6, [(0, 0), (.08, 1), (.6, 0)], 1.8), .03, .28); return tidy(verb1(y, .07, **AIR)[:len(y)] * np.interp(T(.95), [0, .7, .95], [1, 1, 0]), -20)


def slaps(r, n, sec, first=0.0):
    """A small wet body beating: palm-sized slaps, uneven, tiring."""
    y = np.zeros(int(sec * SR)); a = first
    for k in range(n): v = (1 - .12 * k) * r.uniform(.6, 1); put(y, bp(noise(.05, r), 380, 3400, 1) * np.exp(-T(.05) / r.uniform(.006, .011)), a, 1.5 * v); put(y, lp(noise(.09, r), 380) * np.exp(-T(.09) / .016), a, 1.4 * v); a += r.uniform(.055, .12)
    return y


def fish_out(r):
    """Lifted clear: the water lets go of it, it kicks twice, and what it brought up falls back."""
    X = 1.35; y = np.zeros(int(X * SR)); put(y, water_slap(.4, r, 320, 5200, .055), .002, .8); put(y, sweep(noise(.4, r), np.interp(T(.4), [0, .16, .4], [450, 1900, 900]), .8) * env(.4, [(0, 0), (.09, 1), (.4, 0)], 1.6), .0, .55); put(y, slaps(r, 2, .4), .17, .6)
    fall = np.array([1, 5, 8, 7, 5, 3.4, 2.2, 1.3, .7, .3])
    for a in r.choice(10, 90, p=fall / fall.sum()) + r.uniform(0, 1, 90): w = r.uniform(.002, .006); put(y, sweep(noise(w, r), r.uniform(1500, 6000), 1.2) * np.hanning(int(w * SR)), .08 + a * .115, .5 * r.uniform(.1, 1) ** 2)
    put(y, bubbles(.9, 50, 500, 2600, r, [3, 5, 4, 2, 1]), .06, .25); return tidy(verb1(y, .07, **AIR)[:len(y)] * np.interp(T(X), [0, 1.1, X], [1, 1, 0]), -21.5)


def fish_flap(r): return tidy(verb1(slaps(r, r.integers(3, 6), .65, .002), .05, **DECK)[:int(.65 * SR)] * np.interp(T(.65), [0, .5, .65], [1, 1, 0]), -25)


def line_snap(r):
    """Cord giving way at the end of its strength: a dry crack, the free end whipping by, the branch springing back."""
    y = np.zeros(int(.7 * SR)); put(y, bp(noise(.02, r), 1100, 8000, 1) * np.exp(-T(.02) / .0035), .002, 1.4); put(y, pluck(r.uniform(300, 350), .3, r, .5, .25, .2, .6), .002, .05); t = T(.22); put(y, sweep(noise(.22, r), np.interp(t, [0, .22], [2400, 600]), 2.4) * np.exp(-t / .055), .006, .55)
    s = .5; put(y, sweep(noise(s, r), 420, 1.2) * np.abs(np.sin(2 * np.pi * 10.5 * T(s))) ** 3 * np.exp(-T(s) / .11), .05, .35); put(y, struck(np.r_[np.hanning(50), np.zeros(7000)], *plank(r, 420, 2600, 7, .02)), .012, .16); return tidy(verb1(y, .06, **AIR)[:len(y)] * np.interp(T(.7), [0, .55, .7], [1, 1, 0]), -20)


# ---------- the cave
CAVE = dict(sec=2.3, bright=1500, pre=.018, seed=25)
def drip_pool(r):
    """One drop into still water with a roof over it."""
    y = np.zeros(int(2.0 * SR)); f = np.exp(r.uniform(np.log(560), np.log(1250))); put(y, bp(noise(.006, r), 1500, 8000) * np.hanning(int(.006 * SR)), .001, .12); put(y, drip(f, r, .16, r.uniform(1.2, 3)), .006, 1.0)
    if r.random() < .6: put(y, drip(f * r.uniform(1.25, 1.7), r, .12, r.uniform(1, 3)), r.uniform(.06, .12), .35)
    return tidy(verb1(y, .35, **CAVE)[:len(y)] * np.interp(T(2.0), [0, 1.3, 2.0], [1, 1, 0]), -31)


def drip_rock(r):
    """The same drop on wet stone: a tick, flat, with less to say."""
    y = np.zeros(int(1.6 * SR)); f = r.uniform(1300, 2300); put(y, modes(.05, (f, f * 1.7, f * 2.6), (.006, .004, .003), (1, .6, .4), r), .002, .5); put(y, bp(noise(.02, r), 1200, 6500) * np.exp(-T(.02) / .003), .002, .7)
    for a in r.uniform(.01, .06, 4): put(y, bp(noise(.003, r), 2000, 7000) * np.hanning(int(.003 * SR)), a, .15)
    return tidy(verb1(y, .32, **CAVE)[:len(y)] * np.interp(T(1.6), [0, 1.0, 1.6], [1, 1, 0]), -34)


def step_rock(r):
    """A boot on damp stone: no hollow under it, so nothing answers but grit."""
    y = np.zeros(int(.34 * SR)); v = r.uniform(.8, 1)
    for a, g in ((.002, 1), (r.uniform(.05, .08), .55)): put(y, lp(noise(.08, r), r.uniform(420, 560)) * np.exp(-T(.08) / .011), a, 3.4 * g * v); put(y, bp(noise(.05, r), 480, 2200, 1) * np.exp(-T(.05) / .008), a, .8 * g * v)
    for a in r.uniform(.004, .13, 16): w = r.uniform(.001, .004); put(y, bp(noise(w, r), 1600, 8000) * np.hanning(int(w * SR)), a, .10 * r.uniform(.2, 1))
    put(y, bp(noise(.09, r), 900, 4200, 1) * env(.09, [(0, 0), (.02, 1), (.09, 0)], 1.8), .02, .11); return tidy(verb1(y, .06, sec=.5, bright=2600, pre=.004, seed=26)[:len(y)] * np.interp(T(.34), [0, .24, .34], [1, 1, 0]), -26)


# ---------- the fire ashore
def cracks(r, sec, n, loud=1.0, dens=None, often=.12):
    """Sap boiling out of small wood: most of it ticks, now and then a real crack."""
    y = np.zeros(int(sec * SR)); k = len(dens) if dens else 1; at = (r.choice(k, n, p=np.array(dens) / sum(dens)) + r.uniform(0, 1, n)) * sec / k if dens else r.uniform(0, sec, n)
    for a in at:
        big = r.random() < often; g = loud * (r.uniform(.7, 1.2) if big else r.uniform(.08, .45)); w = r.uniform(.002, .006) if big else r.uniform(.0006, .0025); put(y, bp(noise(w, r), 900 if big else 1800, 9000, 1) * np.hanning(int(w * SR)), a, g * 2)
        if big: put(y, struck(np.r_[np.hanning(20), np.zeros(2500)], *plank(r, 600, 3000, 5, .008)), a, g * .8)
    return y


def fire_strike(r):
    """One stroke of a dry stick along another."""
    s = r.uniform(.24, .30); y = np.zeros(int(.42 * SR)); t = T(s); x = noise(s, r) * env(s, [(0, .1), (.05, .8), (s * .75, 1), (s, 0)], 1.1) * (.55 + .45 * np.sin(2 * np.pi * np.cumsum(np.linspace(70, 125, len(t))) / SR)); f, d, g = plank(r, 480, 3000, 12, .010)
    put(y, struck(x * .16, f, d, g), .004, 1); put(y, bp(x, 1500, 6500, 1), .004, .13); return tidy(verb1(y, .05, **AIR)[:len(y)] * np.interp(T(.42), [0, .33, .42], [1, 1, 0]), -26)


def fire_catch(r):
    """It takes: one soft breath, and then the small stuff goes."""
    X = 1.15; y = np.zeros(int(X * SR)); put(y, sweep(noise(.9, r), np.interp(T(.9), [0, .16, .9], [180, 620, 260]), .7) * env(.9, [(0, 0), (.13, 1), (.35, .45), (.9, 0)], 1.4), .003, 1.0); put(y, lp(noise(.7, r), 140) * env(.7, [(0, 0), (.12, 1), (.7, 0)], 2), .003, 1.2)
    y += cracks(r, X, 46, .55, [1, 3, 8, 8, 6, 4, 3, 2]); return tidy(verb1(y, .05, **AIR)[:len(y)] * np.interp(T(X), [0, .85, X], [1, 1, 0]), -23)


def fire_burn(r):
    """A stretch of low burning, soft at both ends so that one lies over the next."""
    X = r.uniform(1.6, 1.8); n = int(X * SR); fl = 1 + 5 * lp(noise(X, r), 9); y = sweep(noise(X, r), 260 * (1 + 1.5 * lp(noise(X, r), 7)), .7) * np.clip(fl, .3, 2) * .8 + bp(noise(X, r), 700, 3000, 1) * np.clip(fl, .2, 2) ** 2 * .05 + cracks(r, X, r.integers(14, 26), .5, None, .035)[:n]
    e = np.interp(T(X), [0, .4, X - .5, X], [0, 1, 1, 0]); return tidy(y * np.sin(e * np.pi / 2), -29)


def sizzle(r):
    """Fat and water on a hot stone."""
    X = .85; y = bp(noise(X, r), 2600, 10500, 1) * (1 + 1.6 * lp(noise(X, r), 30)) * .5; n = 60
    for a in r.uniform(0, X - .02, n): w = r.uniform(.001, .004); put(y, bp(noise(w, r), 1500, 8000, 1) * np.hanning(int(w * SR)), a, r.uniform(.3, 1.6))
    y += bubbles(X, 40, 900, 3000, r) * .12; e = np.interp(T(X), [0, .16, X - .28, X], [0, 1, 1, 0]); return tidy(y * np.sin(e * np.pi / 2), -31)


def pee(r):
    """A thin stream on the ground: a soft even patter with small drops in it. Played one after another, so it fades in and out."""
    X = 1.05; y = bp(noise(X, r), 900, 4200, 1) * (1 + .7 * lp(noise(X, r), 14)) * .30
    for a in r.uniform(0, X - .03, 70): w = r.uniform(.003, .009); put(y, bp(noise(w, r), 700, 3800, 1) * np.hanning(int(w * SR)), a, r.uniform(.2, .8))
    y += bubbles(X, 45, 500, 1700, r) * .10; e = np.interp(T(X), [0, .18, X - .2, X], [0, 1, 1, 0]); return tidy(y * np.sin(e * np.pi / 2), -33)


def cough(r):
    """Two coughs from the chest, the second smaller: the throat bursts open, and a rough bit of voice under it."""
    y = np.zeros(int(.62 * SR))
    for a, v in ((.01, 1.), (.30 + r.uniform(-.02, .02), .6)):
        s = .22; t = T(s); e = np.minimum(t / .006, 1) * np.exp(-t / .055); f = r.uniform(130, 155) * (1 - .35 * t / s); tone = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) * (1 + .5 * lp(noise(s, r), 60))
        put(y, bp(noise(s, r), 500, 2600) * e, a, 1.1 * v); put(y, bp(noise(s, r), 250, 900) * e, a, .9 * v); put(y, bp(tone, 180, 1400) * e * np.minimum(t / .02, 1), a + .008, .30 * v)
    return tidy(verb1(y, .05, **DECK)[:int(.62 * SR)] * np.interp(T(.62), [0, .54, .62], [1, 1, 0]), -25)


def breath_dry(r):
    """In through a dry throat with a catch in it, and out again."""
    X = 1.25; y = np.zeros(int(X * SR)); crack = 1 + .8 * np.maximum(0, np.sin(2 * np.pi * np.cumsum(np.interp(T(X), [0, X], [34, 27]) * (1 + .3 * lp(noise(X, r), 9))) / SR)) ** 3
    air = bp(noise(X, r), 1100, 4200, 1) * np.interp(T(X), [0, .16, .40, .50, .62, .80, X], [0, .8, 1, 0, .7, .5, 0]); rough = bp(noise(X, r), 600, 1500, 1) * np.interp(T(X), [0, .12, .44, .50, .60, .75, X], [0, .3, .8, 0, .45, .2, 0]) * crack
    y += air * .7 + rough * .6; return tidy(y, -33)


def leaves(r, sec, n, dens, lo=1100, hi=4600):
    """Broad wet leaves dragging over each other: many soft brushes, each a little different, none of them a click."""
    y = np.zeros(int(sec * SR)); k = len(dens)
    for a in (r.choice(k, n, p=np.array(dens) / sum(dens)) + r.uniform(0, 1, n)) * sec / k:
        w = r.uniform(.020, .070); f = np.exp(r.uniform(np.log(lo), np.log(hi))); put(y, sweep(noise(w, r), f * np.linspace(1.15, .85, int(w * SR)), .9) * np.hanning(int(w * SR)) ** 1.3, a, r.uniform(.15, 1) ** 1.6 * (lo / f) ** .6)
    d = np.array(dens, float) / max(dens); return lp(y + bp(noise(sec, r), lo * .7, hi * .7, 1) * np.interp(T(sec), (np.arange(k) + .5) * sec / k, d) * .22, 6500)


def vine_cut(r):
    """Green stems parting: two or three wet snicks almost on top of each other, then the leaves they carried. The blade's own air is `throw`."""
    X = .5; y = np.zeros(int(X * SR)); at = .004
    for k in range(r.integers(2, 4)):
        w = r.uniform(.020, .032); g = r.uniform(.7, 1) * .8 ** k; put(y, sweep(noise(w, r), np.interp(T(w), [0, w], [r.uniform(2900, 3900), r.uniform(800, 1200)]), 1.0) * env(w, [(0, 0), (.002, 1), (w, 0)], 1.6), at, 1.5 * g)
        put(y, bp(noise(.05, r), 260, r.uniform(800, 1100), 1) * np.exp(-T(.05) / .010) * np.clip(T(.05) / .002, 0, 1), at + .003, 2.6 * g); put(y, thump(.35, r, .1, r.uniform(180, 250), .010), at + .002, .9 * g); at += r.uniform(.016, .034)
    y += leaves(r, X, 85, [3, 9, 9, 7, 5, 3, 1.6, .7, .1, 0]) * .42
    return tidy(verb1(y, .04, **AIR)[:len(y)] * np.interp(T(X), [0, .36, X], [1, 1, 0]), -23)


def vine_fall(r):
    """The last of it lets go: it slides down through itself, gathers, and settles on leaves."""
    X = 1.0; y = np.zeros(int(X * SR)); hit = r.uniform(.40, .46); y += leaves(r, X, 190, [3, 5, 7, 9, 8, 5, 2.6, 1.3, .5, 0], 750, 3900) * .5
    put(y, sweep(noise(hit + .1, r), np.interp(T(hit + .1), [0, hit, hit + .1], [900, 1700, 700]), .7) * env(hit + .1, [(0, 0), (hit * .85, 1), (hit + .1, 0)], 1.6), .005, .30)
    put(y, thump(.6, r, .3, r.uniform(82, 100), .035, .1), hit, .9); put(y, lp(noise(.25, r), 420) * env(.25, [(0, 0), (.012, 1), (.25, 0)], 3), hit, 2.2); put(y, bp(noise(.2, r), 500, 2400, 1) * env(.2, [(0, 0), (.02, 1), (.2, 0)], 2.4), hit, .8)
    put(y, thump(.3, r, .2, r.uniform(110, 135), .025, .2), hit + r.uniform(.09, .13), .5)
    return tidy(verb1(y, .05, **AIR)[:len(y)] * np.interp(T(X), [0, .75, X], [1, 1, 0]), -22)


def pencil(r):
    """Two or three quick strokes of a pencil on rough paper."""
    X = .75; y = np.zeros(int(X * SR)); at = .01
    for k in range(r.integers(3, 5)):
        w = r.uniform(.07, .15); s = bp(noise(w, r), 1500, 5200, 1) * (.6 + .4 * np.abs(lp(noise(w, r), 90)) * 6).clip(.3, 1.6); put(y, sweep(s, np.interp(T(w), [0, w], [r.uniform(2200, 2700), r.uniform(3000, 3900)] if k % 2 else [r.uniform(3300, 3900), r.uniform(2200, 2600)]), .5) * env(w, [(0, 0), (.02, 1), (w, 0)], 1.4), at, r.uniform(.6, 1)); at += w + r.uniform(.015, .06)
        if at > .6: break
    return tidy(y * np.interp(T(X), [0, .62, X], [1, 1, 0]), -28)


def page(r):
    """One leaf of a small book turned over."""
    X = .5; y = np.zeros(int(X * SR)); s = r.uniform(.22, .30); put(y, sweep(noise(s, r), np.interp(T(s), [0, s * .6, s], [900, 2600, 1500]), .6) * env(s, [(0, 0), (s * .55, 1), (s, 0)], 1.8), .005, .8)
    for a in np.sort(r.uniform(.03, s, 5)): w = .012; put(y, bp(noise(w, r), 1400, 5200, 1) * env(w, [(0, 0), (.001, 1), (w, 0)], 2), a, r.uniform(.2, .5))
    put(y, lp(noise(.05, r), 700) * env(.05, [(0, 0), (.003, 1), (.05, 0)], 2.5), .005 + s, 1.0); return tidy(verb1(y, .05, **AIR)[:len(y)] * np.interp(T(X), [0, .4, X], [1, 1, 0]), -27)


def craft_work(r):
    """Hands at work: something pulled tight and rubbed against something else, dry."""
    X = .5; y = np.zeros(int(X * SR)); s = r.uniform(.2, .28); g = np.repeat(r.uniform(.35, 1, 60), int(SR * .006))[:int(s * SR)]; g = np.pad(g, (0, int(s * SR) - len(g)), 'edge')
    put(y, sweep(noise(s, r), np.interp(T(s), [0, s], [r.uniform(520, 700), r.uniform(1000, 1500)]), .9) * lp(g, 160) * env(s, [(0, 0), (.05, 1), (s, 0)], 1.5), .005, .9); put(y, knock(r, r.uniform(240, 310), .1), .01 + s, .55)
    return tidy(verb1(y, .05, **AIR)[:len(y)] * np.interp(T(X), [0, .4, X], [1, 1, 0]), -27)


def craft_done(r):
    """The last pull on a knot, and it sits."""
    X = .6; y = np.zeros(int(X * SR)); s = .13; put(y, sweep(noise(s, r), np.interp(T(s), [0, s], [700, 1900]), .9) * env(s, [(0, 0), (.09, 1), (s, 0)], 1.4), .005, .8); put(y, knock(r, r.uniform(210, 240), .12), .14); put(y, knock(r, r.uniform(320, 360), .1), .235, .7); put(y, thump(.3, r, .2, 130, .03, .2), .14, .4)
    return tidy(verb1(y, .06, **AIR)[:len(y)] * np.interp(T(X), [0, .5, X], [1, 1, 0]), -24)


ONE = dict(step_wood=(step_wood, 8), step_wet=(step_wet, 6), land=(land, 4), jump=(jump, 4), grab=(grab, 5), drop=(drop, 4), throw=(throw, 4), splash_small=(splash_small, 5), splash_big=(splash_big, 4), land_raft=(land_raft, 5), wood_creak=(wood_creak, 7), wood_crack=(wood_crack, 5),
           mast_fall=(mast_fall, 1), mast_groan=(mast_groan, 1), cannon_roll=(cannon_roll, 2), door_jam=(door_jam, 2), pump=(pump, 4), glass=(glass, 4), bell_toll=(bell_toll, 1), thunder=(thunder, 4), wave_hit=(wave_hit, 4), whistle=(whistle, 3), clap=(clap, 4), bite=(bite, 4), gulp=(gulp, 3), crunch=(crunch, 4), swig=(swig, 3), lantern_on=(lantern_on, 3), lantern_off=(lantern_off, 3), glass_open=(glass_open, 3), glass_shut=(glass_shut, 3), lift=(lift, 5), fan_open=(fan_open, 3), fan_take=(fan_take, 3), shark_knock=(shark_knock, 3), shark_rush=(shark_rush, 2), shark_bite=(shark_bite, 3), shark_wood=(shark_wood, 4), shark_blade=(shark_blade, 3), shark_tail=(shark_tail, 3), shark_roll=(shark_roll, 1), float_land=(float_land, 3), float_dip=(float_dip, 4), float_under=(float_under, 3), fish_out=(fish_out, 3), fish_flap=(fish_flap, 4), line_snap=(line_snap, 2), drip_pool=(drip_pool, 6), drip_rock=(drip_rock, 5), step_rock=(step_rock, 8), fire_strike=(fire_strike, 4), fire_catch=(fire_catch, 2), fire_burn=(fire_burn, 7), sizzle=(sizzle, 4), pee=(pee, 3), cough=(cough, 3), breath_dry=(breath_dry, 3), vine_cut=(vine_cut, 4), vine_fall=(vine_fall, 2), pencil=(pencil, 3), page=(page, 3), craft_work=(craft_work, 4), craft_done=(craft_done, 2), ui_move=(ui_move, 3), ui_select=(ui_select, 2), ui_start=(ui_start, 1), tick=(tick, 4))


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


def L_fin(r, sec=9.0):
    """One thin edge drawn through the water: a steady tearing hiss, a small fold of water beside it, a trail of bubbles closing."""
    X = 1.0; n = int(sec * SR); k = int(X * SR); m = tile(slow(sec, r, 1.1, .7, 1.0), k); flick = 1 + 2.2 * lp(noise(sec + X, r), 18); y = sweep(noise(sec + X, r), 2300 + 900 * (m - .85), 1.6) * m ** 2 * flick * .55 + sweep(noise(sec + X, r), 620 + 260 * m, 1.8) * m * .75 + lp(noise(sec + X, r), 170) * m * .9
    return loop(np.atleast_2d(y + bubbles(sec + X, 60, 380, 1900, r) * .22), n, k), -23


def L_line_run(r, sec=6.0):
    """Cord running out over a wooden peg: a dry whirr with the turns ticking past in it. Pitch follows the speed."""
    X = .5; n = int(sec * SR); k = int(X * SR); m = tile(slow(sec, r, 2.2, .75, 1.0), k); y = sweep(noise(sec + X, r), 1900 + 700 * (m - .85), .9) * m * (1 + 1.8 * lp(noise(sec + X, r), 40)) * .35 + bp(noise(sec + X, r), 3500, 9000, 1) * m * .10; t = 0.0; tk = np.zeros(n + k)
    while t < sec + X - .06: put(tk, struck(np.r_[np.hanning(int(r.uniform(16, 30))), np.zeros(1500)], *plank(r, 700, 3000, 4, .008)), t, r.uniform(.5, 1)); t += r.uniform(.044, .058)
    return loop(np.atleast_2d(y + tk * .5), n, k), -25


def L_line_wind(r, sec=6.0):
    """Winding in by hand: a stick turned over, a click for each quarter, the wet cord laying itself down."""
    n = int(sec * SR); y = np.zeros(n + SR); q = 36
    for i in range(q):
        a = i * sec / q + r.normal(0, .008) + .02; g = (1, .7, .85, .62)[i % 4] * r.uniform(.85, 1.1); put(y, struck(np.r_[np.hanning(int(r.uniform(26, 40))), np.zeros(3000)], *plank(r, 420, 2300, 6, .014)), a, g); put(y, bp(noise(.10, r), 700, 3200, 1) * env(.10, [(0, 0), (.04, 1), (.10, 0)], 1.4), a + .02, .10 * g)
    return wrap(np.atleast_2d(y), n), -28


def L_line_creak(r, sec=5.0):
    """Cord and green wood near the end of what they will bear. Pitch goes up with the load."""
    X = .5; n = int(sec * SR); k = int(X * SR); x = np.zeros(n + k); t = 0.0; w_ = tile(slow(sec, r, 1.4, .75, 1.3), k)
    while t < sec + X - .01:
        i = int(t * SR); w = int(r.uniform(12, 34)); m = min(w, n + k - i); a = r.uniform(.45, 1); x[i:i + m] += (np.hanning(w) * a)[:m] + (r.standard_normal(w) * np.hanning(w) * a * .35)[:m]; t += 1 / (58 * w_[i]) * r.uniform(.8, 1.2)
    f, d, g = plank(r, 420, 2800, 14, .012); y = struck(x, f, d, g) + bp(x, 1800, 7000, 1) * .3; return loop(np.atleast_2d(y), n, k), -26


def L_cave_air(r, sec=23.0):
    """What a hole in a hill sounds like with nothing in it: three notes too low and too wide to be a tune, breathing past one another."""
    X = 2.5; n = int(sec * SR); k = int(X * SR); ch = []; ms = [tile(slow(sec, r, .22, .25, 1.0), k) for _ in range(3)]
    for c in range(2):
        y = lp(noise(sec + X, r), 90) * .5
        for (f, q, g), m in zip(((78, 9, 1.0), (121, 11, .8), (187, 13, .5)), ms): y += sweep(noise(sec + X, r), f * (1 + .03 * (m - .6)) * (1 + (c - .5) * .01), q) * m ** 1.5 * g
        y += sweep(noise(sec + X, r), 430 + 160 * ms[1], 1.4) * ms[0] ** 2 * .10; ch.append(y)
    return loop(np.stack(ch), n, k), -32


def L_cave_pool(r, sec=17.0):
    """The sea breathing in a stone bowl: one slow lift, a lap at the edge, a gurgle where it runs back under."""
    X = 1.5; n = int(sec * SR); y = np.zeros(n + int(3 * SR))
    for i in range(6):
        a = (i + r.uniform(.05, .35)) * sec / 6; g = r.uniform(.5, 1); put(y, sweep(noise(1.6, r), np.interp(T(1.6), [0, .5, 1.6], [320, 760, 380]), .8) * env(1.6, [(0, 0), (.45, 1), (1.6, 0)], 1.7), a, .5 * g)
        for _ in range(r.integers(1, 4)): put(y, water_slap(.4, r, 240, r.uniform(900, 1700), r.uniform(.03, .08)), a + r.uniform(.3, .9), .45 * g)
        put(y, bubbles(1.0, 14, 240, 900, r, [1, 3, 4, 2, 1]), a + .6, .40 * g)
    return wrap(np.atleast_2d(verb1(y, .35, **CAVE)[:n + int(3 * SR)]), n) + loop(np.atleast_2d(lp(noise(sec + X, r), 240)), n, int(X * SR)) * .02, -30


LOOPS = dict(wind=L_wind, rain=L_rain, sea=L_sea, flood=L_flood, groan=L_groan, underwater=L_under, fin=L_fin, line_run=L_line_run, line_wind=L_line_wind, line_creak=L_line_creak, cave_air=L_cave_air, cave_pool=L_cave_pool)


def note(wav):
    """Unity's settings beside a new sound, as the others have. Never touches one that is there."""
    import hashlib, glob
    if os.path.exists(wav + '.meta'): return
    old = open(f"{OUT}/{'Loops/sea' if '/Loops/' in wav else 'Sfx/clap_1'}.wav.meta").read().split('\n'); old[1] = 'guid: ' + hashlib.md5(('ahoy ' + os.path.relpath(wav, OUT)).encode()).hexdigest(); open(wav + '.meta', 'w').write('\n'.join(old))


if __name__ == '__main__':
    import zlib
    want = sys.argv[1:]
    for name, (fn, count) in ONE.items():
        if want and name not in want: continue
        for i in range(count): save(f'{OUT}/Sfx/{name}_{i + 1}.wav', fn(rng(zlib.crc32(name.encode()) % 99991 + i * 17)), .02); note(f'{OUT}/Sfx/{name}_{i + 1}.wav')
        print(name, count, flush=True)
    for name, fn in LOOPS.items():
        if want and name not in want: continue
        x, level = fn(rng(zlib.crc32(name.encode()) % 9973)); x = hp(np.concatenate([x, x], 1), 26)[:, x.shape[1]:]; x *= 10 ** ((level - lufs(x)) / 20); save(f'{OUT}/Loops/{name}.wav', limit(x) if np.abs(x).max() > .89 else x, 0); note(f'{OUT}/Loops/{name}.wav'); print('loop', name, flush=True)
