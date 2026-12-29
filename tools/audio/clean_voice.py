#!/usr/bin/env python3
"""Turns home recordings into finished lines: hiss and hum out, silence trimmed, rumble cut, tone and loudness evened out.

    python3 tools/audio/clean_voice.py IN OUT [--effect auto|none|parrot|shout|underwater] [--loudness -18] [--noise 0..1]

IN and OUT are both files, or both folders (names and sub-folders are kept). Needs numpy and scipy; ffmpeg too for m4a or mp3.
Effects: auto gives the parrot voice to anything in a folder called biscuit and leaves everyone else alone.
"""
import argparse, os, subprocess, sys, tempfile
import numpy as np
from scipy import signal as sg
from scipy.io import wavfile
from scipy.ndimage import median_filter, uniform_filter1d
from fractions import Fraction

SR = 44100
KINDS = ('.wav', '.m4a', '.mp3', '.aac', '.ogg', '.flac', '.aif', '.aiff')


def load(path):
    if not path.lower().endswith('.wav'):
        with tempfile.TemporaryDirectory() as d:
            t = d + '/a.wav'; subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', path, '-ac', '1', '-c:a', 'pcm_f32le', t], check=True); return load(t)
    sr, x = wavfile.read(path); full = {np.dtype('int16'): 2 ** 15, np.dtype('int32'): 2 ** 31}.get(x.dtype); x = (x.astype(float) - 128) / 128 if x.dtype == np.uint8 else x / full if full else x.astype(float)
    if x.ndim > 1: x = x[:, np.argmax((x ** 2).sum(0))] if abs(np.corrcoef(x[:, 0], x[:, 1])[0, 1]) < .5 else x.mean(1)
    if sr != SR: f = Fraction(SR, sr); x = sg.resample_poly(x, f.numerator, f.denominator)
    return x - x.mean()


def biquad(x, f, gain, q, kind):
    A = 10 ** (gain / 40); w = 2 * np.pi * f / SR; c = np.cos(w); al = np.sin(w) / (2 * q)
    if kind == 'peak': b, a = [1 + al * A, -2 * c, 1 - al * A], [1 + al / A, -2 * c, 1 - al / A]
    else:
        k = 1 if kind == 'low' else -1; g = 2 * np.sqrt(A) * al
        b = [A * (A + 1 - k * (A - 1) * c + g), k * 2 * A * (A - 1 - k * (A + 1) * c), A * (A + 1 - k * (A - 1) * c - g)]; a = [A + 1 + k * (A - 1) * c + g, -k * 2 * (A - 1 + k * (A + 1) * c), A + 1 + k * (A - 1) * c - g]
    return sg.lfilter(np.array(b) / a[0], np.array(a) / a[0], x)


def weigh(x):
    f0, G, Q = 1681.974450955533, 3.999843853973347, .7071752369554196; K = np.tan(np.pi * f0 / SR); V = 10 ** (G / 20); B = V ** .4996667741545416; a0 = 1 + K / Q + K * K
    y = sg.lfilter(np.array([V + B * K / Q + K * K, 2 * (K * K - V), V - B * K / Q + K * K]) / a0, np.array([a0, 2 * (K * K - 1), 1 - K / Q + K * K]) / a0, x); f0, Q = 38.13547087602444, .5003270373238773; K = np.tan(np.pi * f0 / SR); a0 = 1 + K / Q + K * K
    return sg.lfilter([1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0], y)


def lufs(x):
    """Gated loudness (ITU-R BS.1770). Very short grunts are measured over the time they last."""
    y = weigh(x) ** 2; n = min(int(.4 * SR), len(y)); h = max(1, n // 4); z = np.array([y[i:i + n].mean() for i in range(0, len(y) - n + 1, h)]) + 1e-12; l = -.691 + 10 * np.log10(z); k = l > -70
    if not k.any(): return -99.0
    k &= l > -.691 + 10 * np.log10(z[k].mean()) - 10; return float(-.691 + 10 * np.log10(z[k].mean()))


def denoise(x, amount=1.0):
    """Learns the room from its quietest moments, then lowers each frequency by how little it stands above the room.
    Decision-directed Wiener gain, smoothed, never below a floor, so what is left sounds like quiet and not like bubbles."""
    if amount <= 0: return x
    N, H = 2048, 512; f, t, Z = sg.stft(x, SR, 'hann', N, N - H); P = np.abs(Z) ** 2; e = 10 * np.log10(P[(f > 100) & (f < 8000)].sum(0) + 1e-14); quiet = e <= np.percentile(e, 12) + 1.5
    if quiet.sum() < 4: quiet = e <= np.sort(e)[min(6, len(e) - 1)]
    room = uniform_filter1d(P[:, quiet].mean(1), 5) * 1.25; floor = 10 ** (-(8 + 16 * amount) / 20); post = P / (room[:, None] + 1e-16); G = np.zeros_like(P); prev = np.ones(len(f))
    for i in range(P.shape[1]): xi = .94 * prev + .06 * np.maximum(post[:, i] - 1, 0); g = xi / (1 + xi); G[:, i] = g; prev = g * g * post[:, i]
    G = np.maximum(median_filter(G, (3, 3)), floor); G[f < 60] = floor
    # between words, close the door a little further
    speech = uniform_filter1d((e > 10 * np.log10(room[(f > 100) & (f < 8000)].sum() + 1e-14) + 5).astype(float), 9) > .01; G *= np.where(speech, 1, .5)[None]
    return sg.istft(Z * G, SR, 'hann', N, N - H)[1][:len(x)]


def hum(x):
    """Notches mains hum and its first few overtones, only if it is really there."""
    f, p = sg.welch(x, SR, nperseg=1 << 15)
    for base in (50, 60):
        near = p[(f > base - 1.5) & (f < base + 1.5)].max(); around = np.median(p[(f > base - 15) & (f < base + 15)])
        if near > around * 30:
            for h in range(1, 7): b, a = sg.iirnotch(base * h, 30, SR); x = sg.filtfilt(b, a, x)
    return x


def trim(x, before=.03, after=.12):
    e = np.sqrt(uniform_filter1d(sg.sosfilt(sg.butter(2, 120, 'high', fs=SR, output='sos'), x) ** 2, int(.02 * SR)) + 1e-16); top = np.percentile(e, 98); rest = min(np.percentile(e, 10) * 3.5, top * .1)      # what is left of the room, unless the file is speech from end to end
    on = np.where(e > max(top * 10 ** (-32 / 20), rest, 1.5e-4))[0]
    if not len(on): return x
    # a click or the edge of the file is not speech: start and end at sound that lasts, plus any consonant right beside it
    cuts = np.where(np.diff(on) > .01 * SR)[0]; runs = list(zip(np.r_[on[0], on[cuts + 1]], np.r_[on[cuts], on[-1]])); solid = [r for r in runs if r[1] - r[0] > .08 * SR] or runs
    first = min(r[0] for r in runs if r[1] > solid[0][0] - .15 * SR); last = max(r[1] for r in runs if r[0] < solid[-1][1] + .25 * SR)
    a, b = max(0, first - int(before * SR)), min(len(x), last + int(after * SR)); y = x[a:b].copy(); i, o = int(.008 * SR), min(len(y) // 4, int(.08 * SR)); y[:i] *= np.linspace(0, 1, i); y[-o:] *= np.cos(np.linspace(0, np.pi / 2, o)); return y


def follow(level, attack, release):
    a, r = 1 - np.exp(-1 / (attack * SR)), 1 - np.exp(-1 / (release * SR)); out = np.empty_like(level); c = level[0]
    for i, v in enumerate(level): c += (v - c) * (a if v > c else r); out[i] = c
    return out


def squeeze(x, threshold=-22, ratio=2.8, attack=.004, release=.09, knee=8):
    """Compressor: shouts and mumbles closer together, breaths kept."""
    step = 16; pad = np.r_[np.abs(x), np.zeros(-len(x) % step)].reshape(-1, step).max(1); L = 20 * np.log10(pad + 1e-6); over = L - threshold
    want = np.where(over < -knee / 2, 0, np.where(over > knee / 2, over, (over + knee / 2) ** 2 / (2 * knee))) * (1 - 1 / ratio); global SR; keep = SR; SR = keep / step; g = follow(want, attack, release); SR = keep
    return x * 10 ** (-np.interp(np.arange(len(x)), np.arange(len(g)) * step + step / 2, g) / 20)


def limit(x, ceil=.84):
    from scipy.ndimage import minimum_filter1d
    look = int(.002 * SR); need = np.minimum(1, ceil / np.maximum(np.abs(x), 1e-9)); g = minimum_filter1d(need, 2 * look + 1); r = np.lib.stride_tricks.sliding_window_view(np.pad(g, (0, int(.05 * SR) - 1), 'edge'), int(.05 * SR))[:, ::64].min(1); g = uniform_filter1d(np.minimum(g, r), 2 * look + 1); y = x * np.minimum(g, need); return y


def shift(x, semis, keep_length=True):
    """Pitch up or down with a phase vocoder and resampling; formants move too, which is what makes it a small animal."""
    k = 2 ** (semis / 12); N, H = 1024, 256; w = np.hanning(N + 1)[:-1]; Z = np.array([np.fft.rfft(w * x[i:i + N]) for i in range(0, max(1, len(x) - N), H)]); t = np.arange(0, len(Z) - 1, 1 / k); om = 2 * np.pi * H * np.arange(N // 2 + 1) / N; ph = np.angle(Z[0]); out = np.zeros(int(len(t) * H + N)); norm = out.copy()
    for n, p in enumerate(t):
        i = int(p); a = p - i; mag = (1 - a) * np.abs(Z[i]) + a * np.abs(Z[i + 1]); out[n * H:n * H + N] += w * np.fft.irfft(mag * np.exp(1j * ph)); norm[n * H:n * H + N] += w * w; d = np.angle(Z[i + 1]) - np.angle(Z[i]) - om; ph = ph + om + d - 2 * np.pi * np.round(d / (2 * np.pi))
    y = out / np.maximum(norm, .1); return np.interp(np.arange(0, len(y) - 1, k), np.arange(len(y)), y)


def parrot(x):
    """Smaller throat, quicker, a rasp that follows the voice, and a beak: a narrow, nasal top end."""
    y = shift(x, 5.5); y = np.interp(np.arange(0, len(y) - 1, 1.10), np.arange(len(y)), y); t = np.arange(len(y)) / SR; r = np.random.default_rng(4)
    wob = np.interp(t, np.arange(0, t[-1] + .05, .02), r.uniform(-1, 1, len(np.arange(0, t[-1] + .05, .02)))); rasp = 1 + .42 * np.sign(np.sin(2 * np.pi * np.cumsum(72 + 16 * wob) / SR)) * .8; rasp = sg.sosfilt(sg.butter(1, 900, fs=SR, output='sos'), rasp - 1) + 1
    y = y * rasp; y = np.tanh(y / (np.abs(y).max() + 1e-9) * 2.4) / 2.4; y = sg.sosfilt(sg.butter(2, 420, 'high', fs=SR, output='sos'), y); y = biquad(y, 2300, 8, 1.4, 'peak'); y = biquad(y, 3900, 4, 2, 'peak'); return biquad(y, 7500, -5, .7, 'high')


def room(x, sec, wet, dull, seed):
    r = np.random.default_rng(seed); n = int(sec * SR); ir = r.standard_normal(n) * np.exp(-6.9 * np.arange(n) / n); ir = sg.sosfilt(sg.butter(2, dull, fs=SR, output='sos'), ir); ir /= np.sqrt((ir ** 2).sum()); d = np.r_[x, np.zeros(n)]; return d + wet * sg.fftconvolve(x, np.r_[np.zeros(int(.03 * SR)), ir])[:len(d)]


def shout(x):
    """From the raft, across wind: no chest, a smear of sea behind it, level drifting as gusts take it."""
    y = sg.sosfilt(sg.butter(2, (380, 3600), 'band', fs=SR, output='sos'), x); y = biquad(y, 1500, 5, .8, 'peak'); y = np.tanh(y / (np.abs(y).max() + 1e-9) * 1.6); y = room(y, 1.1, .38, 1800, 5); t = np.arange(len(y)) / SR; r = np.random.default_rng(6); return y * np.interp(t, np.linspace(0, t[-1] + .01, 8), r.uniform(.72, 1.0, 8))


def underwater(x):
    y = sg.sosfilt(sg.butter(4, 620, fs=SR, output='sos'), np.r_[x, np.zeros(SR // 4)]); t = np.arange(len(y)); y = np.interp(t - 70 * (1 + np.sin(2 * np.pi * 3.1 * t / SR)), t, y); return biquad(room(y, .5, .5, 700, 7), 240, 5, 1, 'peak')


EFFECTS = dict(none=lambda x: x, parrot=parrot, shout=shout, underwater=underwater)


def clean(x, effect='none', loud=-18.0, amount=1.0):
    x = hum(x); x = sg.sosfilt(sg.butter(2, 75, 'high', fs=SR, output='sos'), x); x = denoise(x, amount); x = trim(x); x = x * 10 ** ((-20 - lufs(x)) / 20)
    x = biquad(x, 260, -2.5, 1.0, 'peak'); x = biquad(x, 3300, 2.5, .9, 'peak'); x = biquad(x, 9500, 1.5, .7, 'high'); x = squeeze(x); x = EFFECTS[effect](x)
    for _ in range(3): x = limit(x * 10 ** ((loud - lufs(x)) / 20))      # level, limit, and check the level again
    return x


def write(path, x):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True); r = np.random.default_rng(1); d = r.random(len(x)) - r.random(len(x)); wavfile.write(path, SR, np.clip(np.round(x * 32767 + d), -32768, 32767).astype(np.int16))


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter); p.add_argument('source'); p.add_argument('out'); p.add_argument('--effect', default='auto', choices=['auto', *EFFECTS]); p.add_argument('--loudness', type=float, default=-18.0); p.add_argument('--noise', type=float, default=1.0); a = p.parse_args()
    if os.path.isdir(a.source): jobs = [(os.path.join(d, f), os.path.join(a.out, os.path.relpath(d, a.source), os.path.splitext(f)[0] + '.wav')) for d, _, fs in os.walk(a.source) for f in sorted(fs) if f.lower().endswith(KINDS)]
    else: jobs = [(a.source, a.out)]
    if not jobs: sys.exit('No recordings found in ' + a.source)
    bad = 0
    for src, dst in jobs:
        if os.path.abspath(src) == os.path.abspath(dst): sys.exit('That would overwrite the original recording: ' + src)
        x = load(src)
        if len(x) < SR * .15 or np.abs(x).max() < 1e-3: print(f'{src}: nothing in it, skipped'); bad += 1; continue
        e = a.effect if a.effect != 'auto' else 'parrot' if 'biscuit' in os.path.normpath(src).lower().split(os.sep) else 'none'; y = clean(x, e, a.loudness, a.noise); write(dst, y); hot = '  (the original is clipped: stand further back)' if (np.abs(x) > .985).sum() > 20 else ''
        print(f'{os.path.relpath(dst)}: {len(x) / SR:.1f}s -> {len(y) / SR:.1f}s, {lufs(x):.1f} -> {lufs(y):.1f} LUFS, peak {20 * np.log10(np.abs(y).max()):.1f} dB{", " + e if e != "none" else ""}{hot}')
    sys.exit(bool(bad))


if __name__ == '__main__': main()
