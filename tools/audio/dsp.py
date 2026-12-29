"""Shared sound-making parts for Ahoy: filters, struck and scraped objects, plucked and bowed strings, reeds, skins, rooms, meters."""
import math, os
import numpy as np
from numba import njit
from scipy import signal as sg
from scipy.io import wavfile
from scipy.ndimage import minimum_filter1d

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); OUT = ROOT + '/Assets/Resources/Audio'


def rng(seed): return np.random.default_rng(seed)
def T(sec): return np.arange(int(sec * SR)) / SR
def noise(sec, r): return r.standard_normal(int(sec * SR))


def _so(kind, f, order): return sg.butter(order, np.clip(np.asarray(f, float) / (SR / 2), 1e-4, .98), kind, output='sos')
def lp(x, f, o=2): return sg.sosfilt(_so('low', f, o), x, axis=-1)
def hp(x, f, o=2): return sg.sosfilt(_so('high', f, o), x, axis=-1)
def bp(x, a, b, o=2): return sg.sosfilt(_so('band', (a, b), o), x, axis=-1)


def peak(x, f, gain, q=1.0, kind='peak', sr=SR):
    """Equaliser band: peak, low shelf or high shelf (RBJ)."""
    A = 10 ** (gain / 40); w = 2 * np.pi * f / sr; c, s = np.cos(w), np.sin(w); al = s / (2 * q)
    if kind == 'peak': b, a = [1 + al * A, -2 * c, 1 - al * A], [1 + al / A, -2 * c, 1 - al / A]
    else:
        g = 2 * np.sqrt(A) * al; k = 1 if kind == 'low' else -1
        b = [A * ((A + 1) - k * (A - 1) * c + g), k * 2 * A * ((A - 1) - k * (A + 1) * c), A * ((A + 1) - k * (A - 1) * c - g)]; a = [(A + 1) + k * (A - 1) * c + g, -k * 2 * ((A - 1) + k * (A + 1) * c), (A + 1) + k * (A - 1) * c - g]
    return sg.lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=-1)


def env(sec, pts, curve=1.0):
    t = T(sec); p = np.array(pts, float); return np.interp(t, p[:, 0], p[:, 1]) ** curve


def put(buf, x, at, gain=1.0):
    """Mix x into buf at a time in seconds."""
    i = int(at * SR); j = max(0, -i); n = min(x.shape[-1] - j, buf.shape[-1] - max(i, 0))
    if n > 0: buf[..., max(i, 0):max(i, 0) + n] += x[..., j:j + n] * gain
    return buf


@njit(cache=True)
def _svf(x, fc, q, mode):
    y = np.empty_like(x); a = b = 0.0
    for i in range(len(x)):
        g = math.tan(math.pi * min(fc[i], 20000.0) / 44100.0); k = 1 / q[i]; a1 = 1 / (1 + g * (g + k)); a2 = g * a1; v3 = x[i] - b; v1 = a1 * a + a2 * v3; v2 = b + g * v1; a = 2 * v1 - a; b = 2 * v2 - b
        y[i] = v1 * k if mode == 0 else v2 if mode == 1 else x[i] - k * v1 - v2
    return y


def sweep(x, fc, q=1.0, mode='band'):
    """Filter whose frequency moves."""
    n = len(x); fc = np.broadcast_to(np.asarray(fc, float), n).copy(); q = np.broadcast_to(np.asarray(q, float), n).copy(); return _svf(x.astype(float), fc, q, {'band': 0, 'low': 1, 'high': 2}[mode])


def modes(sec, fs, ds, gs, r=None):
    """A struck object: a handful of ringing tones that die at their own speeds."""
    t = T(sec); y = np.zeros(len(t))
    for f, d, g in zip(fs, ds, gs):
        if f < SR * .47: y += g * np.exp(-t / d) * np.sin(2 * np.pi * f * t + (r.uniform(0, 6.28) if r is not None else 0))
    return y


@njit(cache=True)
def _res(x, w, rr, g):
    y = np.zeros_like(x)
    for m in range(len(w)):
        a1 = 2 * rr[m] * math.cos(w[m]); a2 = -rr[m] ** 2; y1 = y2 = 0.0; k = g[m] * (1 - rr[m]) * 2
        for i in range(len(x)): v = k * x[i] + a1 * y1 + a2 * y2; y2 = y1; y1 = v; y[i] += v
    return y


def body(x, fs, ds, gs):
    """Drive resonances with a signal: planks, hulls, fiddle bodies."""
    fs = np.asarray(fs, float); w = 2 * np.pi * fs / SR; return _res(x.astype(float), w, np.exp(-1 / (np.asarray(ds, float) * SR)), np.asarray(gs, float) * np.sin(w))


def struck(x, fs, ds, gs, area=16.0):
    """Same resonances, but levelled for knocks: a tap whose samples add up to `area` rings at about full scale whatever its pitch."""
    w = 2 * np.pi * np.asarray(fs, float) / SR; rr = np.exp(-1 / (np.asarray(ds, float) * SR)); g = np.asarray(gs, float); return _res(x.astype(float), w, rr, g / np.sqrt((g ** 2).sum()) * np.sin(w) / (2 * (1 - rr)) / area)


def plank(r, lo=180, hi=3200, n=14, damp=.03):
    """Where a random piece of timber likes to ring."""
    f = np.sort(np.exp(r.uniform(np.log(lo), np.log(hi), n))); return f, damp * (lo / f) ** .45 * r.uniform(.6, 1.4, n), r.uniform(.3, 1, n) * (lo / f) ** .25


def drip(f0, r, sec=.09, rise=None):
    """A bubble closing: a short tone that slides up."""
    t = T(sec); d = r.uniform(.006, .022); k = r.uniform(.3, 3.0) if rise is None else rise; return np.sin(2 * np.pi * f0 * (t + k * t * t)) * np.exp(-t / d) * np.clip(t / .0006, 0, 1)


def bubbles(sec, rate, lo, hi, r, dens=None):
    y = np.zeros(int(sec * SR)); n = r.poisson(rate * sec)
    if dens is None: at = r.uniform(0, sec, n)
    else: k = len(dens); at = (r.choice(k, n, p=np.asarray(dens) / np.sum(dens)) + r.uniform(0, 1, n)) * sec / k
    for a in at: f = np.exp(r.uniform(np.log(lo), np.log(hi))); put(y, drip(f, r), a, r.uniform(.15, 1) * (lo / f) ** .35)
    return y


# ---------- rooms
_ir = {}


def room(sec=1.1, bright=5000, pre=.012, seed=3):
    key = (sec, bright, pre, seed)
    if key in _ir: return _ir[key]
    r = rng(seed); n = int(sec * 1.3 * SR); t = np.arange(n) / SR; ch = []
    for _ in range(2):
        x = r.standard_normal(n); out = np.zeros(n)
        for a, b, k in ((60, 250, 1.0), (250, 1000, 1.05), (1000, 3500, .8), (3500, 11000, .42)): out += bp(x, a, b) * np.exp(-6.9 * t / (sec * k)) * (1 if a < bright else .45)
        out *= np.clip(t / .008, 0, 1) ** .5; ref = np.sqrt((out ** 2).mean()) * 6
        for _ in range(9): e = int(r.uniform(.004, .05) * SR); out[e] += r.choice([-1, 1]) * r.uniform(1, 4) * np.exp(-e / SR / .03) * ref
        ch.append(np.r_[np.zeros(int(pre * SR)), out])
    ir = np.stack(ch); ir /= np.sqrt((ir ** 2).sum(1, keepdims=True)); _ir[key] = ir; return ir


def verb(x, wet=.2, **k):
    """Mono or stereo in, stereo out, longer by the tail."""
    x = np.atleast_2d(x); x = np.repeat(x, 2, 0) if len(x) == 1 else x; ir = room(**k); o = np.stack([sg.fftconvolve(x[c], ir[c]) for c in (0, 1)]) * wet; o[:, :x.shape[1]] += x; return o


def verb1(x, wet=.2, **k): ir = room(**k)[0]; o = sg.fftconvolve(x, ir) * wet; o[:len(x)] += x; return o
def pan(x, p): a = (p + 1) * np.pi / 4; return np.stack([x * np.cos(a), x * np.sin(a)]) * 1.189


# ---------- instruments
def hz(m): return 440 * 2 ** ((m - 69) / 12)


@njit(cache=True)
def _pluck(ex, n, delay, bright, loss):
    L = int(delay); fr = delay - L
    if fr < .3: L -= 1; fr += 1
    c = (1 - fr) / (1 + fr); buf = np.zeros(L); y = np.zeros(n); lpz = ap = apx = 0.0; p = 0
    for i in range(n):
        o = buf[p]; lpz = (1 - bright) * o + bright * lpz; v = lpz * loss; a = c * v + apx - c * ap; apx = v; ap = a
        buf[p] = a + (ex[i] if i < len(ex) else 0.0); y[i] = o; p += 1
        if p == L: p = 0
    return y


def pluck(f, sec, r, bright=.35, decay=2.2, pick=.13, hard=.7):
    """A plucked string: a burst going round and round, losing its top as it goes."""
    w = 2 * np.pi * f / SR; ld = np.arctan2(bright * np.sin(w), 1 - bright * np.cos(w)) / w; per = SR / f - ld; n = int(sec * SR)
    b = int(SR / f); ex = lp(r.uniform(-1, 1, b), 1500 + 9000 * hard, 1); ex *= np.hanning(b + 2)[1:-1] ** .3; d = max(1, int(b * pick)); e = np.zeros(b + d); e[:b] += ex; e[d:] -= ex
    y = _pluck(e, n, per, bright, 10 ** (-3 / (f * decay))); return y * np.clip((n - np.arange(n)) / (.02 * SR), 0, 1)


def lute(f, sec, vel, r, kind='mandolin'):
    """Mandolin (doubled strings, small body) or a deeper bouzouki."""
    hard = .35 + .6 * vel; m = kind == 'mandolin'; y = pluck(f * 2 ** (r.normal(0, 2.0) / 1200), sec, r, .30 if m else .42, 1.5 if m else 2.6, .12, hard)
    s = pluck(f * 2 ** (r.uniform(3, 8) / 1200), sec, r, .30 if m else .42, 1.3 if m else 2.4, .15, hard); k = int(r.uniform(.002, .007) * SR); y[k:] += s[:len(s) - k] * .85
    F = (290, 410, 620, 900, 1500, 2400, 3300) if m else (105, 205, 330, 520, 850, 1500, 2600); b = body(y, F, [.02, .016, .012, .009, .006, .004, .003], [2.6, 2.0, 1.6, 1.3, 1.2, 1.0, .8])
    c = bp(r.standard_normal(int(.012 * SR)), 1800, 7000) * np.hanning(int(.012 * SR)); y = y * .55 + b * .9; put(y, c, 0, .10 * vel); return y * vel


@njit(cache=True)
def _bow(n, fr, vel, press, beta, pole, gain, sr, seed):
    """Two travelling waves on a string and a stick-slip bow between them (after Smith and McIntyre)."""
    N = 8192; nk = np.zeros(N); br = np.zeros(N); w = 0; z = 0.0; y = np.zeros(n); rs = seed
    for i in range(n):
        base = sr / fr[i] - 1.0 - pole / (1 - pole)
        d1 = base * (1 - beta); d2 = base * beta
        p = w - d1; k = int(math.floor(p)); f = p - k; no = nk[k % N] * (1 - f) + nk[(k + 1) % N] * f
        p = w - d2; k = int(math.floor(p)); f = p - k; bo = br[k % N] * (1 - f) + br[(k + 1) % N] * f
        z = (1 - pole) * gain * bo + pole * z; rb = -z; rn = -no; sv = rb + rn; rs = (rs * 1103515245 + 12345) & 0x7fffffff
        dv = vel[i] * (1 + .035 * (rs / 1073741824.0 - 1)) - sv; s = abs((dv + .001) * press[i]) + .75; t = s ** -4.0
        if t > .98: t = .98
        nv = dv * t; nk[w % N] = rb + nv; br[w % N] = rn + nv; w += 1; y[i] = bo
    return y


_tune = {}


def _bowtune(f, beta, pole):
    """The bow pulls the string off pitch; measure by how much and hand back a correction."""
    key = (int(round(12 * math.log2(f / 440))), beta, pole)
    if key in _tune: return _tune[key]
    f0 = 440 * 2 ** (key[0] / 12); k = 1.0; n = SR * 2; N = 1 << 19
    for _ in range(3):
        y = _bow(n, np.full(n, f0 * k), np.full(n, .16) * np.clip(np.arange(n) / 9000, 0, 1), np.full(n, 3.0), beta, pole, .955, SR * 2, 7)[n // 3:]; y = y - y.mean(); S = np.log(np.abs(np.fft.rfft(y * np.hanning(len(y)), N)) + 1e-6)
        cs = np.arange(-150, 151, 2); sc = [sum(np.interp(h * f0 * 2 ** (c / 1200) * N / (SR * 2), np.arange(len(S)), S) for h in (1, 2, 3, 4, 5)) for c in cs]; k *= 2 ** (-cs[int(np.argmax(sc))] / 1200)
    _tune[key] = k; return k


FIDDLE = ((275, 460, 540, 700, 980, 1250, 1800, 2400, 2900, 3400, 4300), (.012, .012, .010, .007, .006, .005, .004, .003, .003, .0025, .002), (2.2, 2.4, 2.0, 1.2, 1.0, 1.0, 1.0, 1.5, 1.4, 1.0, .6))
CELLO = ((98, 175, 205, 300, 440, 650, 900, 1300, 1900, 2600), (.02, .018, .015, .010, .008, .006, .005, .004, .003, .002), (2.4, 2.4, 1.8, 1.4, 1.2, 1.1, .9, .9, .8, .5))


def bowed(f, sec, vel, r, kind=FIDDLE, vib=5.6, depth=.0045, attack=.05, release=.07, slide=0.0):
    """One bow stroke. slide: semitones of scoop into the note."""
    big = kind is CELLO; n2 = int(sec * SR * 2); t = np.arange(n2) / (SR * 2); beta, pole = (.13, .62) if big else (.127, .55); k = _bowtune(f, beta, pole)
    v = depth * np.clip((t - .12) / .25, 0, 1) * np.sin(2 * np.pi * vib * t * (1 + .02 * np.sin(2.1 * t)) + r.uniform(0, 6)); fr = f * k * 2 ** (slide / 12 * np.exp(-t / .035)) * (1 + v + .0016 * np.interp(t, np.linspace(0, sec, 12), r.normal(0, 1, 12)))
    e = np.clip(t / attack, 0, 1) ** .7 * np.clip((sec - t) / release, 0, 1); bv = (.06 + .16 * vel) * e; pr = np.full(n2, 3.9 - 1.5 * vel) + .8 * np.exp(-t / .03)
    y = sg.decimate(_bow(n2, fr, bv, pr, beta, pole, .955, SR * 2, int(r.integers(1, 1 << 30))), 2, ftype='fir'); y = hp(y, 30, 1); s = body(y, *kind); y = hp(y * .28 + s * .75, 55 if big else 170)
    return y + bp(r.standard_normal(len(y)), 2200, 7500, 1) * e[::2][:len(y)] * .006 * vel


def reed(f, sec, vel, r, detune=7.0, octave=.35, swell=.12):
    """Squeezebox: free reeds a few cents apart, breathing with the bellows, with the button's clack."""
    n = int(sec * SR); t = np.arange(n) / SR; y = np.zeros(n); bell = 1 + swell * np.sin(np.pi * np.clip(t / sec, 0, 1)) + .03 * np.sin(2 * np.pi * 4.3 * t + r.uniform(0, 6)); drift = np.interp(t, np.linspace(0, sec, 8), r.normal(0, .9, 8))
    for cents, g, mul in ((-detune * .5, .9, 1), (detune * .5, .8, 1), (0, octave, 2), (1.5, .22, .5)):
        ff = f * mul * 2 ** ((cents + drift - 14 * np.exp(-t / .018)) / 1200); ph = 2 * np.pi * np.cumsum(ff) / SR + r.uniform(0, 6.28); K = min(34, int(11000 / (f * mul)))
        for h in range(1, K + 1):
            fh = f * mul * h; a = h ** -.75 * (1.0 if h % 2 else .72) / (1 + (fh / 3600) ** 2.2) * (1 + .9 * np.exp(-((fh - 1100) / 420) ** 2) + .5 * np.exp(-((fh - 2300) / 500) ** 2)); y += g * a * np.sin(h * ph) * np.clip(t / (.018 + .012 * (h > 6)), 0, 1)
    y *= bell * np.clip((sec - t) / .045, 0, 1) * np.clip(t / .010, 0, 1); y = np.tanh((y + bp(r.standard_normal(n), 900, 5200, 1) * bell * .035) * .33) * 2.2
    put(y, struck(np.r_[np.hanning(40), np.zeros(1500)], (320, 760, 1500), (.006, .004, .002), (1, 1, 1)), 0, .12); return y * vel * .5


def frame_drum(vel, r, f=78, sec=.9, slap=.35, damp=1.0):
    """Skin over a wooden hoop: membrane ratios, a pitch that sags as the skin relaxes, and a stick."""
    t = T(sec); y = np.zeros(len(t)); bend = 1 + .32 * vel * np.exp(-t / .028)
    for q, g, d in ((1, 1, .20), (1.593, .62, .13), (2.135, .44, .09), (2.295, .34, .085), (2.653, .28, .06), (2.917, .22, .05), (3.5, .16, .035), (4.06, .1, .028)): y += g * np.exp(-t / (d * damp)) * np.sin(2 * np.pi * np.cumsum(f * q * bend * (1 + r.normal(0, .006))) / SR)
    s = bp(r.standard_normal(len(t)), 700, 4200, 1) * np.exp(-t / .007) * slap * 1.6 + bp(r.standard_normal(len(t)), 180, 900, 1) * np.exp(-t / .022) * .9; return (y * .8 + s * vel) * vel


def thump(vel, r, sec=.7, lo=95, damp=.06, hard=.7):
    """A boot, or anything heavy, on a hollow deck. hard: how short the contact is, so how much of the plank it wakes."""
    x = np.zeros(int(sec * SR)); k = int((.0052 - .0042 * hard) * SR); x[:k] = np.hanning(k); x[:900] += r.standard_normal(900) * np.exp(-np.arange(900) / 120) * .22 * hard; f, d, g = plank(r, lo, lo * 24, 20, damp)
    return (struck(x, f, d, g, k / 2) + modes(sec, (lo * .61, lo * .88), (.09, .06), (.34, .24))) * vel


def spoons(vel, r, sec=.12): f = r.uniform(2300, 2900); return (modes(sec, (f, f * 1.62, f * 2.3, f * 3.4), (.012, .009, .007, .004), (1, .8, .5, .3), r) * .5 + bp(noise(sec, r), 2500, 9000) * np.exp(-T(sec) / .002) * .5) * vel


def bell(f, sec, r, bright=1.0, wob=1.0):
    """Cast bell: hum, prime, minor third, fifth, nominal and up, each a pair that beats."""
    t = T(sec); y = np.zeros(len(t)); D = sec * .42
    for q, g, d in ((.5, .75, 1.0), (1, .85, .62), (1.183, .75, .5), (1.506, .38, .36), (2.0, .95, .30), (2.514, .42, .20), (2.662, .34, .18), (3.011, .30, .15), (4.166, .26, .10), (5.43, .18, .07), (6.79, .12, .05), (8.21, .09, .035)):
        for s in (-1, 1): y += .5 * g * (bright if q > 2 else 1) * np.exp(-t / (D * d)) * np.sin(2 * np.pi * f * q * (1 + s * .00055 * wob * r.uniform(.6, 1.5)) * t + r.uniform(0, 1.2))
    return y * np.clip(t / .0015, 0, 1) + bp(r.standard_normal(len(t)), 900, 7000, 1) * np.exp(-t / .006) * .5 * bright


# ---------- meters and files
def lufs(x, sr=SR, gate=True):
    """Loudness, ITU-R BS.1770. gate=False gives the loudest 0.4 s instead: better for short sounds."""
    x = np.atleast_2d(x); x = x if x.shape[0] <= 2 else x.T
    f0, G, Q = 1681.974450955533, 3.999843853973347, .7071752369554196; K = np.tan(np.pi * f0 / sr); Vh = 10 ** (G / 20); Vb = Vh ** .4996667741545416; a0 = 1 + K / Q + K * K
    y = sg.lfilter(np.array([Vh + Vb * K / Q + K * K, 2 * (K * K - Vh), Vh - Vb * K / Q + K * K]) / a0, np.array([a0, 2 * (K * K - 1), 1 - K / Q + K * K]) / a0, x, axis=-1)
    f0, Q = 38.13547087602444, .5003270373238773; K = np.tan(np.pi * f0 / sr); a0 = 1 + K / Q + K * K; y = sg.lfilter([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], y, axis=-1)
    n = int(.4 * sr); h = n // 4; L = y.shape[1]
    if L < n: y = np.pad(y, ((0, 0), (0, n - L))); L = n
    c = np.cumsum(np.pad(y ** 2, ((0, 0), (1, 0))), 1); st = np.arange(0, L - n + 1, h); z = ((c[:, st + n] - c[:, st]) / n).sum(0); l = -.691 + 10 * np.log10(z + 1e-12)
    if not gate: return float(l.max())
    k = l > -70
    if not k.any(): return -99.0
    k &= l > -.691 + 10 * np.log10(z[k].mean()) - 10; return float(-.691 + 10 * np.log10(z[k].mean()))


def limit(x, ceil=.89, release=.08, sr=SR):
    """Look-ahead peak limiter: nothing passes the ceiling, nothing is clipped."""
    y = np.atleast_2d(x); p = np.abs(y).max(0); look = int(.003 * sr); need = np.minimum(1, ceil / np.maximum(p, 1e-9))
    g = _release(minimum_filter1d(need, look * 2 + 1), 1 - math.exp(-1 / (release * sr))); g = np.convolve(np.pad(g, look, 'edge'), np.ones(2 * look + 1) / (2 * look + 1), 'valid'); y = y * np.minimum(g, 1); y = y * min(1, ceil / max(1e-9, np.abs(y).max())); return y[0] if np.ndim(x) == 1 else y


@njit(cache=True)
def _release(g, k):
    c = 1.0; o = g.copy()
    for i in range(len(g)): c = g[i] if g[i] < c else c + (g[i] - c) * k; o[i] = c
    return o


def loop(x, n, cross):
    """Make x (longer than n) go round for ever: what comes after the end is folded under the beginning."""
    one = np.ndim(x) == 1; x = np.atleast_2d(x); y = x[:, :n].copy(); w = np.linspace(0, 1, cross); y[:, :cross] = x[:, :cross] * np.sin(w * np.pi / 2) + x[:, n:n + cross] * np.cos(w * np.pi / 2); return y[0] if one else y


def wrap(x, n):
    """Fold everything past n back onto the start: for tunes whose last notes ring into the first bar."""
    y = x[:, :n].copy(); k = min(n, x.shape[1] - n); y[:, :k] += x[:, n:n + k]; return y


def save(path, x, fade=.004):
    """16-bit with dither. Short fades stop clicks at the ends of one-shots; loops pass fade=0."""
    x = np.atleast_2d(np.asarray(x, float)).copy(); x -= x.mean(1, keepdims=True)
    if fade: k = int(fade * SR); x[:, -k:] *= np.linspace(1, 0, k); x[:, :24] *= np.linspace(0, 1, 24)
    if np.abs(x).max() > .985: raise ValueError(f'{path} would clip: {np.abs(x).max():.2f}')
    r = rng(1); d = (r.random(x.shape) - r.random(x.shape)); os.makedirs(os.path.dirname(path), exist_ok=True); wavfile.write(path, SR, np.clip(np.round(x * 32767 + d), -32768, 32767).astype(np.int16).T.squeeze())
