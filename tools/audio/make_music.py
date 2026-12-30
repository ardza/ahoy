#!/usr/bin/env python3
"""The band: mandolin, bouzouki, squeezebox, fiddle, cello, a frame drum, boots and a pair of spoons, in one wooden room.
The tune is original. One bar of 6/8 lasts exactly one second, so the music is also the clock: bar 42 is the mast, bar 60 is the bell.
    PYTHONPATH=tools/audio python3 tools/audio/make_music.py [run title good poor dance_120 dance_102 dance_87] [--mix FILE.wav]
Stems start together and stay together; AudioRoot.cs decides how loud each one is."""
import subprocess, sys
import soundfile as sf
from dsp import *

N = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
def m(s): return N[s[0]] + (s.count('#') - s.count('b')) + 12 * (int(s[-1]) + 1)
def tune(s):
    """'A4 D5:2 -:1' one bar per |, lengths in eighths."""
    out = []
    for bar in s.split('|'):
        b = []; p = 0
        for w in bar.split():
            n, _, l = w.partition(':'); l = float(l or 1)
            if n != '-': b.append((p, m(n), l))
            p += l
        assert p == 6, bar; out.append(b)
    return out


A = tune('A4 D5 E5 F5:2 D5|E5 F5 E5 D5:2 A4|A4 C5 F5 A5:2 F5|G5 F5 E5 C5:2 E5|F5:2 D5 A4 D5 F5|G5 F5 D5 Bb4:2 D5|C#5 E5 G5 E5:2 C#5|D5:3 D5:2 -'); Ac = 'Dm Dm F C Dm Bb A Dm'.split()
B = tune('A5:2 G5 F5:2 C5|F5 G5 A5 C6:2 A5|G5:2 E5 C5:2 E5|G5 A5 G5 E5:3|F5:2 D5 Bb4 D5 F5|E5:2 C5 G4 C5 E5|C#5 D5 E5 G5:2 E5|D5:4 -:2'); Bc = 'F F C C Bb C A Dm'.split()
C = tune('F5 E5 D5 F5 E5 D5|E5 D5 C5 E5 D5 C5|D5 C5 Bb4 D5 C5 Bb4|C#5:2 E5 A5:3|Bb5:2 A5 F5:2 D5|A5:3 C#5 E5 A5'); Cc = 'Dm C Bb A Bb A'.split()
END = tune('A4 C#5 E5 A4 C#5 E5|Bb4 D5 F5 Bb4 D5 F5|C5 E5 G5 C5 E5 G5|C#5 E5 A5 C#5 E5 A5|D5 F5 A5 D5 F5 A5|Bb5:2 A5 G5 F5 D5|C6:2 Bb5 A5 G5 E5|A5:2 A5 A5:2 A5|A5 G5 F5 E5 D5 C#5'); Ec = 'A Bb C A Dm Bb C A A'.split()
ROOT = dict(Dm=50, F=53, C=48, Bb=46, A=45, D=50, G=43, Gm=43, Em=52); TRI = dict(Dm=(62, 65, 69), F=(60, 65, 69), C=(60, 64, 67), Bb=(58, 62, 65), A=(57, 61, 64), D=(62, 66, 69), G=(59, 62, 67), Gm=(58, 62, 67))
JIG = np.array([0, .355, .69, 1.0, 1.35, 1.685, 2.0]) / 2      # nobody plays six equal quavers


class Player:
    """One musician: their own feel for the beat, their own small mistakes."""
    def __init__(s, seed, feel=0.0, loose=.009, beat=1.0): s.r = rng(seed); s.feel, s.loose, s.beat = feel, loose, beat
    def at(s, bar, pos): i = int(pos); return (bar + np.interp(pos, range(7), JIG)) * s.beat + s.feel + s.r.normal(0, s.loose) + drift(bar + pos / 6) * s.beat
    def vel(s, pos, v): return v * {0: 1.0, 3: .88}.get(int(pos), .70 if int(pos) in (2, 5) else .60) * s.r.uniform(.86, 1.12)


_dr = rng(77).normal(0, 1, 80); _dr = np.convolve(np.r_[_dr, _dr], [.25, .5, .25], 'same')[:80] * .010
def drift(b):
    """The whole band leans together. Always back on the line for the bars the ship needs."""
    pins = [0, 12, 28, 42, 51, 60]; near = min(abs(b - p) for p in pins); return float(np.interp(b, range(80), _dr) * min(1, near / 3))


def level(y, v): return y * (.14 * v / (np.sqrt((y ** 2).mean()) + 1e-9))


def pick(buf, P, bars, start, tr=0, v=.7, kind='mandolin', octave=0, keep=1.0):
    for b, notes in enumerate(bars):
        for pos, n, l in notes:
            if P.r.random() > keep: continue
            t = P.at(start + b, pos); vv = P.vel(pos, v); d = min(1.6, l * P.beat / 6 + .45); f = hz(n + tr + 12 * octave)
            if P.r.random() < .10 and l >= 2: put(buf, lute(hz(n + tr + 12 * octave + 2), .10, vv * .6, P.r, kind), t - .045)       # a flick from above
            put(buf, lute(f, d, vv, P.r, kind), t)
            if l >= 2 and P.r.random() < .55: put(buf, lute(f, d * .6, vv * .55, P.r, kind), t + l * P.beat / 6 * .5)                # tremolo stroke
            if P.r.random() < .05: put(buf, lute(hz(62 + tr), .35, vv * .35, P.r, kind), t + .004)                                    # brushes the open string


def strum(buf, P, chords, start, tr=0, v=.5, kind='mandolin', pattern=((0, 1, 1), (2, .5, -1), (3, .8, 1), (5, .55, -1)), octave=0, ring=.30):
    for b, c in enumerate(chords):
        tri = TRI[c]; notes = [tri[0] - 0, tri[1], tri[2], tri[0] + 12]
        for pos, a, way in pattern:
            t = P.at(start + b, pos); vv = v * a * P.r.uniform(.82, 1.12); ns = notes if way > 0 else notes[::-1][:3]
            for k, n in enumerate(ns): put(buf, lute(hz(n + tr + 12 * octave), ring + .25 * a, vv * P.r.uniform(.8, 1), P.r, kind), t + k * P.r.uniform(.008, .014))


def squeeze(buf, P, bars, start, tr=0, v=.6, octave=0):
    for b, notes in enumerate(bars):
        for pos, n, l in notes: put(buf, reed(hz(n + tr + 12 * octave), l * P.beat / 6 * P.r.uniform(.80, .97) + .03, P.vel(pos, v) * .5, P.r), P.at(start + b, pos))


def squeeze_chords(buf, P, chords, start, tr=0, v=.3, pattern=((2, .8), (5, .9)), length=.9):
    for b, c in enumerate(chords):
        for pos, l in pattern:
            t = P.at(start + b, pos)
            for n in TRI[c]: put(buf, reed(hz(n + tr), l * length * P.beat / 6, v * .30 * P.r.uniform(.8, 1.1), P.r, octave=.15), t + P.r.uniform(0, .006))


def fiddle(buf, P, bars, start, tr=0, v=.6, octave=0, kind=FIDDLE, scoop=.12, drone=None):
    slur = 0
    for b, notes in enumerate(bars):
        for pos, n, l in notes:
            t = P.at(start + b, pos); d = l * P.beat / 6; f = hz(n + tr + 12 * octave) * 2 ** (P.r.normal(0, 5) / 1200)      # fingers, not frets
            if l <= 1 and P.r.random() < .3: slur = 1
            y = bowed(f, max(.13, d * P.r.uniform(.96, 1.06) + .03), np.clip(P.vel(pos, v), .1, 1), P.r, kind, attack=.018 if l <= 1 else .045, release=.05, slide=-P.r.uniform(.2, 1.4) if P.r.random() < scoop else 0, vib=P.r.uniform(5.1, 6.0)); put(buf, level(y, P.vel(pos, v)), t)
            if l >= 2 and P.r.random() < .22: g = bowed(f * 2 ** (2 / 12), .07, .4, P.r, kind, attack=.01, release=.02); put(buf, level(g, v * .5), t - .05)
            if drone and P.r.random() < .5 and l >= 1.5: put(buf, level(bowed(hz(drone + tr), d, .4, P.r, kind), v * .35), t)


def cello(buf, P, chords, start, tr=0, v=.6, pattern=((0, 2.6), (3, 2.4)), walk=True):
    for b, c in enumerate(chords):
        nxt = ROOT[chords[(b + 1) % len(chords)]]; r0 = ROOT[c]
        for i, (pos, l) in enumerate(pattern):
            n = r0 if i == 0 else (r0 + 7 if r0 < 48 else r0 - 5) if not (walk and i == len(pattern) - 1 and P.r.random() < .4) else nxt + (2 if nxt < r0 else -2)
            y = bowed(hz(n + tr - 12 if n + tr > 50 else n + tr), l * P.beat / 6 + .04, np.clip(P.vel(pos, v), .1, 1), P.r, CELLO, vib=4.8, depth=.003, attack=.035, release=.08); put(buf, level(y, P.vel(pos, v)), P.at(start + b, pos))


def held(buf, P, n, start, bars, v=.4, kind=CELLO, swell=((0, .5), (1, 1))):
    y = bowed(hz(n), bars * P.beat, .55, P.r, kind, vib=4.6, depth=.003, attack=.25, release=.35); t = np.linspace(0, 1, len(y)); s = np.array(swell); put(buf, level(y, v) * np.interp(t, s[:, 0], s[:, 1]), P.at(start, 0))


def bodhran(buf, P, start, bars, v=.6, busy=.5):
    for b in range(bars):
        for pos in range(6):
            strong = pos in (0, 3)
            if not strong and P.r.random() > busy: continue
            t = P.at(start + b, pos); vv = P.vel(pos, v); hi = pos in (2, 5) or P.r.random() < .1; put(buf, frame_drum(vv, P.r, 118 if hi else 80 * P.r.uniform(.985, 1.015), .8, .5 if hi else .3, .6 if hi else 1.0), t)
            if P.r.random() < busy * .16: put(buf, frame_drum(vv * .45, P.r, 120, .4, .5, .5), t + P.beat / 12)


def boots(buf, P, start, bars, v=.6, beats=(0, 3)):
    for b in range(bars):
        for pos in beats:
            t = P.at(start + b, pos)
            for _ in range(3): put(buf, thump(P.vel(pos, v) * P.r.uniform(.5, 1), P.r, .5, P.r.uniform(74, 105), .05, .6), t + abs(P.r.normal(0, .014)), .5)


def clack(buf, P, start, bars, v=.4, keep=.9):
    for b in range(bars):
        for pos in range(6):
            if P.r.random() < keep: put(buf, spoons(P.vel(pos, v), P.r), P.at(start + b, pos))


def seat(x, p, wet=.20, eq=None): x = eq(x) if eq else x; return verb(pan(x, p), wet, sec=1.05, bright=4200, pre=.011, seed=31)
def add(a, b): n = max(a.shape[1], b.shape[1]); o = np.zeros((2, n)); o[:, :a.shape[1]] += a; o[:, :b.shape[1]] += b; return o


def ogg(name, x, q):
    """Through a temporary wav to Ogg Vorbis."""
    t = f'{OUT}/Music/{name}.tmp.wav'; save(t, x, 0); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', t, '-c:a', 'libvorbis', '-q:a', str(q), f'{OUT}/Music/{name}.ogg'], check=True); os.remove(t); print(name, f'{x.shape[1] / SR:.2f}s', flush=True)


def run():
    L = int(66.5 * SR); z = lambda: np.zeros(L); man, bou, sq, cel, fid, dr, bt, sp, pfid, pcel, pdr = (z() for _ in range(11)); Mn, Bo, Sq, Ce, Fi, Dr, Bt, Sp = Player(1, .002), Player(2, -.004), Player(3, .008, .011), Player(4, .006, .010), Player(5, -.003, .010), Player(6, 0, .006), Player(7, .004, .012), Player(8, .003, .008)
    # 0  a mandolin on its own, already late
    pick(man, Mn, A, 4, v=.72); strum(bou, Bo, ['Dm', 'Dm', 'C', 'Dm'], 0, v=.42, kind='bouzouki', octave=-1, pattern=((0, 1, 1), (3, .75, 1), (5, .5, -1)))
    strum(bou, Bo, Ac, 4, v=.36, kind='bouzouki', octave=-1); held(cel, Ce, 38, 0, 4, .35); cello(cel, Ce, Ac, 4, v=.36, pattern=((0, 5.2),)); bodhran(dr, Dr, 2, 2, .22, .1); bodhran(dr, Dr, 4, 8, .36, .3)
    # 12 squeezebox takes the tune
    squeeze(sq, Sq, A, 12, v=.62); strum(man, Mn, Ac, 12, v=.40); strum(bou, Bo, Ac, 12, v=.40, kind='bouzouki', octave=-1); cello(cel, Ce, Ac, 12, v=.50); bodhran(dr, Dr, 12, 8, .48, .55); boots(bt, Bt, 16, 4, .42); fiddle(fid, Fi, [[(0, n, 6)] for n in (69, 69, 72, 72, 74, 74, 73, 74)], 12, v=.42)
    # 20 the lamps go: the other half of the tune, darker
    squeeze(sq, Sq, B, 20, v=.62); strum(man, Mn, Bc, 20, v=.42, pattern=((0, .9, 1), (2, .5, -1), (3, .8, 1), (4, .4, 1), (5, .55, -1))); strum(bou, Bo, Bc, 20, v=.42, kind='bouzouki', octave=-1); cello(cel, Ce, Bc, 20, v=.56); bodhran(dr, Dr, 20, 8, .55, .7); boots(bt, Bt, 20, 8, .48); clack(sp, Sp, 24, 4, .30, .7); fiddle(fid, Fi, B, 20, v=.50)
    # 28 the cannon: everyone in
    squeeze(sq, Sq, A, 28, v=.66); pick(man, Mn, A, 28, v=.70, octave=0); strum(bou, Bo, Ac, 28, v=.50, kind='bouzouki', octave=-1); cello(cel, Ce, Ac, 28, v=.66, pattern=((0, 1.8), (2, .8), (3, 1.8), (5, .8))); bodhran(dr, Dr, 28, 8, .66, .85); boots(bt, Bt, 28, 8, .60); clack(sp, Sp, 28, 8, .38); fiddle(fid, Fi, A, 28, v=.60, drone=57)
    # 36 the ladder of falling thirds
    squeeze(sq, Sq, C, 36, v=.68); pick(man, Mn, C, 36, v=.70); strum(bou, Bo, Cc, 36, v=.54, kind='bouzouki', octave=-1, pattern=((0, 1, 1), (1, .5, 1), (2, .5, -1), (3, .9, 1), (4, .5, 1), (5, .6, -1))); cello(cel, Ce, Cc, 36, v=.70, pattern=((0, 1), (1, 1), (2, 1), (3, 1), (4, 1), (5, 1)), walk=False); bodhran(dr, Dr, 36, 6, .74, .95); boots(bt, Bt, 36, 6, .66); clack(sp, Sp, 36, 6, .40); fiddle(fid, Fi, C, 36, v=.64)
    # 42 the mast comes down and the band stops dead. One string still ringing, one player already picking it back up.
    held(cel, Ce, 40, 42.15, 1.0, .40, swell=((0, .2), (1, 1))); strum(bou, Bo, ['Dm'], 42.5, tr=2, v=.30, kind='bouzouki', octave=-1, pattern=((0, .7, 1), (1, .8, 1), (2, 1, 1)))
    # 43 a tone higher and a little too fast in the hands
    squeeze(sq, Sq, A, 43, tr=2, v=.72); pick(man, Mn, A, 43, tr=2, v=.74); strum(bou, Bo, Ac, 43, tr=2, v=.56, kind='bouzouki', octave=-1, pattern=((0, 1, 1), (1, .45, 1), (2, .5, -1), (3, .9, 1), (4, .45, 1), (5, .6, -1))); cello(cel, Ce, Ac, 43, tr=2, v=.74, pattern=((0, 1.8), (2, .8), (3, 1.8), (5, .8))); bodhran(dr, Dr, 43, 8, .80, 1.0); boots(bt, Bt, 43, 8, .70); clack(sp, Sp, 43, 8, .44); fiddle(fid, Fi, A, 43, tr=2, v=.68, octave=0, drone=57)
    # 51 home, over a pedal A, and the players are not quite together any more
    for P in (Mn, Bo, Sq, Fi, Bt): P.loose *= 1.45
    squeeze(sq, Sq, END, 51, v=.74); pick(man, Mn, END, 51, v=.78); strum(bou, Bo, Ec, 51, v=.60, kind='bouzouki', octave=-1, pattern=((0, 1, 1), (1, .5, 1), (2, .6, -1), (3, .9, 1), (4, .5, 1), (5, .7, -1))); cello(cel, Ce, ['A'] * 9, 51, v=.80, pattern=((0, 1), (1, 1), (2, 1), (3, 1), (4, 1), (5, 1)), walk=False); bodhran(dr, Dr, 51, 9, .90, 1.0); boots(bt, Bt, 51, 9, .82, (0, 3)); clack(sp, Sp, 51, 7, .46); fiddle(fid, Fi, END, 51, v=.74)
    # 60 the bell. Everyone lands and lets it ring.
    for k, n in enumerate((38, 45, 50, 57, 62, 69)): put(bou, lute(hz(n), 5.5, .8 - .05 * k, Bo.r, 'bouzouki'), 60 + .012 * k)
    for n in (62, 69, 74): put(man, lute(hz(n), 3, .6, Mn.r), 60.004 + .01 * (n - 62) / 6)
    for n, g in ((50, .5), (57, .4), (62, .35)): put(sq, reed(hz(n), 2.6, g, Sq.r) * np.interp(np.arange(int(2.6 * SR)) / SR, [0, .3, 2.6], [1, .7, 0]), 60)
    held(cel, Ce, 38, 60, 3.4, .7, swell=((0, 1), (.4, .5), (1, 0))); put(fid, level(bowed(hz(74), 2.6, .6, Fi.r), .6) * np.linspace(1, 0, int(2.6 * SR)) ** 1.5, 60); put(dr, frame_drum(1.0, Dr.r, 74, 1.4, .3, 1.4), 60); boots(bt, Bt, 60, 1, .95, (0,))
    # peril: the same fiddle and drum, sawing at two strings as the water comes up
    Pf, Pc, Pd = Player(11, -.004, .010), Player(12, .003, .010), Player(13, 0, .008)
    for b in range(43, 60):
        up = 0 if b < 51 else -2; k = (b - 42) / 18; top = [64, 64, 65, 64, 67, 65, 64, 62][(b - 43) % 8] + up + (12 if b >= 56 else 0)
        for pos in range(6):
            t = Pf.at(b, pos); vv = Pf.vel(pos, .34 + .40 * k)
            for n in (top, 59 + up if b < 51 else 57): put(pfid, level(bowed(hz(n), .150, np.clip(vv + .2, 0, 1), Pf.r, attack=.012, release=.03), vv), t)
            put(pcel, level(bowed(hz((40 if b < 51 else 33)), .15, .6, Pc.r, CELLO, attack=.012, release=.03), vv * 1.1), Pc.at(b, pos)); put(pdr, frame_drum(vv * (1.0 if pos in (0, 2, 3, 5) else .5), Pd.r, 92, .6, .45, .7), Pd.at(b, pos))
    warm = lambda x: peak(peak(x, 3200, -3, .7, 'high'), 220, 1.5, .7, 'low'); soft = lambda x: peak(lp(x, 7500, 1), 2600, -3, .9)
    bed = add(seat(man, -.35, .17) * 1.0, seat(sq, .32, .20, warm) * .85); low = add(seat(bou, -.10, .16) * .95, seat(cel, .15, .20, soft) * .80); skin = lambda x: peak(peak(x, 700, 7, .6, 'high'), 80, -4, .8, 'low'); drums = add(add(seat(dr, .05, .16, skin) * .40, seat(bt, -.2, .24, skin) * .36), seat(sp, .4, .18) * .42); fd = seat(fid, -.18, .24, soft) * .72; per = add(add(seat(pfid, .28, .24, soft) * .62, seat(pcel, .12, .2, soft) * .6), seat(pdr, -.1, .2) * .34)
    S = dict(bed=bed, low=low, drums=drums, fiddle=fd, peril=per); n = int(66 * SR); full = sum(x[:, :n] for x in S.values()); g = 10 ** ((-16.5 - lufs(full[:, :60 * SR])) / 20); pk = max(np.abs(x).max() for x in S.values()) * g; print('whole band', round(lufs(full * g), 1), 'LUFS, loudest stem peak', round(float(pk), 2), 'sum peak', round(float(np.abs(full * g).max()), 2))
    fade = np.interp(np.arange(n) / SR, [0, 63.5, 66], [1, 1, 0])
    for k, x in S.items(): ogg('run_' + k, limit(x[:, :n] * g * fade, .80), 5)
    if '--mix' in sys.argv: sf.write(sys.argv[sys.argv.index('--mix') + 1], limit(full * g, .95).T, SR)      # the whole band in one file, to listen to


def title():
    """The same tune, slow, with nobody in a hurry. Two seconds to the bar, sixteen bars, and the last notes ring into the first."""
    global drift; keep, drift = drift, lambda b: 0.0; n = 32 * SR; z = lambda: np.zeros(n + 5 * SR); man, sq, fid, cel = z(), z(), z(), z(); Mn, Sq, Fi, Ce = (Player(s, f, l, 2.0) for s, f, l in ((21, .004, .018), (22, .01, .02), (23, 0, .022), (24, .01, .02)))
    for b, c in enumerate(Ac + Bc):
        tri = TRI[c]
        for pos, k in ((0, 0), (1, 1), (2, 2), (3, 3), (4, 2), (5, 1)):
            if Mn.r.random() < .93: put(man, lute(hz([tri[0] - 12, tri[1], tri[2], tri[0] + 12][k]), 1.9, .34 * (1.1 if pos == 0 else .75) * Mn.r.uniform(.8, 1.1), Mn.r, 'bouzouki' if k == 0 else 'mandolin'), Mn.at(b, pos))
        for x in (tri[0] - 12, tri[2] - 12): put(sq, reed(hz(x), 2.02, .16 * Sq.r.uniform(.85, 1.1), Sq.r, detune=4, octave=.08, swell=.35), Sq.at(b, 0))
    slow = lambda T_: [[(p, q, l) for p, q, l in bar if l >= 2 or p in (0, 3)] for bar in T_]
    def legato(bars): return [[(p, q, (bar[i + 1][0] if i + 1 < len(bar) else 6) - p) for i, (p, q, l) in enumerate(bar)] for bar in bars]
    fiddle(cel, Ce, legato(slow(A)), 0, v=.44, octave=-1, kind=CELLO, scoop=.05); fiddle(fid, Fi, legato(slow(B)), 8, v=.40, scoop=.15)
    soft = lambda x: peak(lp(x, 6000, 1), 2600, -4, .9); x = add(add(seat(man, -.25, .30), seat(sq, .25, .30, lambda q: lp(q, 2600, 1)) * .8), add(seat(fid, .1, .38, soft) * .75, seat(cel, -.05, .32, soft) * .8)); x = wrap(x[:, :n + 5 * SR], n); x *= 10 ** ((-23 - lufs(x)) / 20); ogg('title', limit(x, .8), 5); drift = keep


def sting(name, good):
    global drift; keep, drift = drift, lambda b: 0.0; L = int(9 * SR); z = lambda: np.zeros(L); man, bou, sq, fid, cel, dr, bt, sp = (z() for _ in range(8)); ps = [Player(40 + i + 10 * good, 0, .011, 1.0) for i in range(8)]; Mn, Bo, Sq, Fi, Ce, Dr, Bt, Sp = ps
    if good:      # the tune turns its face up at last: same ending, major
        t = tune('F#5:2 D5 A4 D5 F#5|G5 F#5 E5 B4:2 D5|C#5 E5 G5 E5:2 C#5|D5:3 -:3'); ch = ['D', 'G', 'A', 'D']
        squeeze(sq, Sq, t, 0, v=.7); pick(man, Mn, t, 0, v=.75); fiddle(fid, Fi, t, 0, v=.62, drone=57); strum(bou, Bo, ch[:3], 0, v=.5, kind='bouzouki', octave=-1); cello(cel, Ce, ch[:3], 0, v=.6); bodhran(dr, Dr, 0, 3, .6, .8); boots(bt, Bt, 0, 4, .7, (0,)); clack(sp, Sp, 0, 3, .4)
        for k, q in enumerate((38, 45, 50, 57, 62, 66, 69)): put(bou, lute(hz(q), 4.5, .75, Bo.r, 'bouzouki'), 3 + .013 * k)
        put(dr, frame_drum(.9, Dr.r, 76, 1.2), 3); [put(sq, reed(hz(q), 1.5, .26, Sq.r) * np.linspace(1, .1, int(1.5 * SR)), 3) for q in (62, 66, 69)]; end = 7.5
    else:         # one squeezebox that runs out of air, and somebody's thumb on a string
        t = tune('A4:2 D5 E5 F5:2|E5:2 C#5 A4:3'); Sq.beat = 1.35; squeeze(sq, Sq, t, 0, v=.5); y = reed(hz(62), 1.9, .30, Sq.r); s = np.interp(np.arange(len(y)) / SR, [0, .9, 1.9], [1, 1, .955]); y = np.interp(np.cumsum(s), np.arange(len(y)), y) * np.interp(np.arange(len(y)) / SR, [0, .2, 1.9], [1, .8, 0]); put(sq, y, 2.72); put(bou, lute(hz(50), 3, .55, Bo.r, 'bouzouki'), 3.35); put(bou, lute(hz(38), 3.5, .5, Bo.r, 'bouzouki'), 4.1); end = 7.2
    x = np.zeros((2, 1))
    for b, p, g in ((man, -.3, 1), (bou, -.05, 1), (sq, .25, .85), (fid, -.15, .7), (cel, .1, .75), (dr, .05, .42), (bt, -.2, .42), (sp, .35, .2)): x = add(x, seat(b, p, .24) * g)
    n = int(end * SR); x = x[:, :n] * np.interp(np.arange(n) / SR, [0, end - 1.6, end], [1, 1, 0]); x *= 10 ** (((-17.5 if good else -21) - lufs(x)) / 20); ogg(name, limit(x, .8), 5); drift = keep


# ---------- the crew dancing. Twelve bars of four, our own tune: a push on the off-beat, a flat seventh for the salt, hands clapping on two and four.
DA = 'F#5 A5 - F#5 E5 D5 B4:2|D5 E5 - D5 A4:3 -|F#5 A5 - F#5 E5 D5 E5:2|C5 E5 - C5 D5:3 -'; DAc = 'D G D C'.split()
DB = 'G5 B5 - G5 F#5 E5 D5:2|E5 G5 - E5 C5:3 -|A5 G5 F#5 D5 E5 C5 A4:2|B4 C5 D5 E5 F#5:2 A5:2'; DBc = 'G C D A'.split()
DC = 'D5 D5 - D5 C5 A4 -:2|-:4 A4 C5 D5:2|F5 F5 - F5 D5 C5 -:2|-:2 D5 E5 F#5 G5 A5 G5'; DCc = 'D D F A'.split()


class Dancer(Player):
    """Keeps time in fours, quavers leaning a little, more when it's slower. Everything is half a second late here and moved back when the loop is closed."""
    lean = 1.16
    def at(s, bar, pos): i = int(pos); return .5 + (bar * 8 + (i - i % 2) + (s.lean if i % 2 else 0) + (pos - i)) * s.beat / 6 + s.feel + s.r.normal(0, s.loose)
    def vel(s, pos, v): return v * (1.0 if pos in (0, 4) else .92 if int(pos) in (2, 6) else .72) * s.r.uniform(.88, 1.10)


def fours(t):
    out = []
    for bar in t.split('|'):
        b = []; p = 0
        for w in bar.split():
            n, _, l = w.partition(':'); l = float(l or 1)
            if n != '-': b.append((p, m(n), l))
            p += l
        assert p == 8, bar; out.append(b)
    return out


def dance(bpm, name):
    """bpm: exactly the dance's own. The loop is 48 beats, so the crew's round of 24 fits into it twice; the slow one's 14 shares only the beat.
    Under 95 the band sits back: the fiddle leads, the bass walks, fewer strokes and fewer hands."""
    from make_sfx import clap
    easy = bpm < 95; Dancer.lean = float(np.interp(bpm, [87.5, 120], [1.30, 1.16])); q = 30 / bpm; n = int(round(96 * q * SR)); z = lambda: np.zeros(n + 5 * SR); man, bou, sq, fid, cel, dr, bt, sp, cl = (z() for _ in range(9))
    Mn, Bo, Sq, Fi, Ce, Dr, Bt, Sp, Cl = (Dancer(60 + i, f, l, 6 * q) for i, (f, l) in enumerate(((.001, .006), (-.003, .007), (.006, .009), (-.002, .009), (.004, .008), (0, .004), (.002, .008), (.002, .005), (.004, .010)))); a, b, c = fours(DA), fours(DB), fours(DC); ch = DAc + DBc + DCc
    if easy: fiddle(fid, Fi, a, 0, v=.62, scoop=.3)
    else: squeeze(sq, Sq, a, 0, v=.62)
    pick(man, Mn, a, 0, v=.56 if easy else .74); fiddle(fid, Fi, b, 4, v=.62); pick(man, Mn, b, 4, v=.62); squeeze(sq, Sq, c, 8, v=.70); pick(man, Mn, c, 8, v=.74); fiddle(fid, Fi, c, 8, v=.56, octave=0)
    strum(bou, Bo, ch, 0, v=.52, kind='bouzouki', octave=-1, pattern=((2, 1, 1), (5, .45, -1), (6, 1, 1)) if easy else ((0, .8, 1), (2, 1, 1), (3, .5, -1), (5, .5, -1), (6, 1, 1), (7, .45, -1)), ring=.22); squeeze_chords(sq, Sq, ch[0 if easy else 4:8], 0 if easy else 4, v=.34, pattern=((2, .9), (6, .9)), length=.8)
    for k, h in enumerate(ch):      # the bass: root, root, fifth, and a step towards the next bar
        r0 = ROOT[h] - (12 if ROOT[h] > 50 else 0); nx = ROOT[ch[(k + 1) % 12]]; nx -= 12 if nx > 50 else 0; up = r0 + 7 if r0 < 45 else r0 - 5
        for (pos, l), nn in zip(((0, 1.7), (2, 1.6), (4, 1.7), (6, 1.6)) if easy else ((0, 1.5), (3, .8), (4, 1.5), (6, 1.4)), (r0, r0, up, up if nx == r0 else nx + (2 if nx < r0 else -2))):
            y = bowed(hz(nn), l * q + .04, np.clip(Ce.vel(pos, .72), .1, 1), Ce.r, CELLO, vib=4.8, depth=.003, attack=.035, release=.08); put(cel, level(y, Ce.vel(pos, .72)), Ce.at(k, pos))
    for k in range(12):
        fill = k in (3, 7, 11); stop = k == 9
        for pos in range(8):
            t = Dr.at(k, pos); low = pos in (0, 3, 4); back = pos in (2, 6); v = Dr.vel(pos, .74 if low else .62 if back else .34)
            if low or back or fill or Dr.r.random() < (.4 if easy else .75): put(dr, frame_drum(v, Dr.r, 80 if low else 122, .7, .55 if back else .3, .9 if low else .45), t)
            if not easy or pos in (2, 6, 7): put(sp, spoons(Sp.vel(pos, .5 if back else .3 if pos % 2 else .36), Sp.r), Sp.at(k, pos))
        for pos in (0, 4) if not stop else (0, 2, 4, 6):      # boots on one and three, and on every beat where the tune leaves them room
            for _ in range(2): put(bt, thump(Bt.vel(pos, .7) * Bt.r.uniform(.6, 1), Bt.r, .5, Bt.r.uniform(74, 100), .05, .6), Bt.at(k, pos) + abs(Bt.r.normal(0, .010)), .6)
        for pos in (2, 6):
            for _ in range(2 if easy else 3): put(cl, clap(Cl.r), Cl.at(k, pos) + abs(Cl.r.normal(0, .007)), Cl.r.uniform(.5, .9) * 2.2)
    warm = lambda x: peak(peak(x, 3200, -3, .7, 'high'), 220, 1.5, .7, 'low'); soft = lambda x: peak(lp(x, 7500, 1), 2600, -3, .9); skin = lambda x: peak(peak(x, 700, 6, .6, 'high'), 80, -3, .8, 'low'); x = np.zeros((2, 1))
    for buf, p, g, eq in ((man, -.32, 1.0, None), (bou, -.08, .95, None), (sq, .30, .80, warm), (fid, -.16, .72, soft), (cel, .12, .85, lambda q: peak(soft(q), 655, -9, 2.2)), (dr, .04, .42, skin), (bt, -.18, .40, skin), (sp, .38, .30, None), (cl, .10, .55, None)): x = add(x, seat(buf, p, .19, eq) * g)
    x = np.roll(wrap(x[:, :n + 5 * SR], n), -int(.5 * SR), 1); x *= 10 ** ((-18.5 - lufs(x)) / 20); ogg(name, limit(x, .8), 5)


if __name__ == '__main__':
    os.makedirs(OUT + '/Music', exist_ok=True); w = [a for a in sys.argv[1:] if a in ('run', 'title', 'good', 'poor', 'dance_120', 'dance_102', 'dance_87')] or ['run', 'title', 'good', 'poor', 'dance_120', 'dance_102', 'dance_87']
    if 'run' in w: run()
    if 'title' in w: title()
    if 'good' in w: sting('haul_good', 1)
    if 'poor' in w: sting('haul_poor', 0)
    for name, bpm in (('dance_120', 120), ('dance_102', 102), ('dance_87', 87.5)):      # named for the whole beats, as Band.cs asks for them
        if name in w: dance(bpm, name)
