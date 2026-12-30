#!/usr/bin/env python3
"""Measures every sound: peak, loudness, DC, start delay, loop seam, where its energy sits. Exits 1 if anything is out of bounds.
    PYTHONPATH=tools/audio python3 tools/audio/check.py [--pictures DIR]"""
import glob, sys
import soundfile as sf
from dsp import *


def seam(x):
    """Click test for loops: the join, measured against the loop's own ordinary sample-to-sample movement and loudness."""
    j = np.concatenate([x[:, -2048:], x[:, :2048]], 1); d2 = np.abs(np.diff(j, 2, axis=1)); all2 = np.abs(np.diff(x, 2, axis=1)); click = d2[:, 2040:2054].max() / (np.percentile(all2, 99.9) + 1e-9)
    k = int(.25 * SR); a, b = np.sqrt((x[:, -k:] ** 2).mean()), np.sqrt((x[:, :k] ** 2).mean()); return click, 20 * np.log10((b + 1e-9) / (a + 1e-9))


def bands(x):
    m = x.mean(0); f, p = sg.welch(m, SR, nperseg=min(4096, len(m))); e = [p[(f >= a) & (f < b)].sum() for a, b in ((20, 120), (120, 500), (500, 2000), (2000, 6000), (6000, 20000))]; return [round(100 * v / (sum(e) + 1e-20)) for v in e], float((f * p).sum() / p.sum())


bad = 0; rows = []
for f in sorted(glob.glob(OUT + '/**/*.wav', recursive=True) + glob.glob(OUT + '/**/*.ogg', recursive=True)):
    if '/Voice/' in f: continue
    x, sr = sf.read(f, always_2d=True); x = x.T; name = f[len(OUT) + 1:]; is_loop = '/Loops/' in f or 'title' in f or 'dance' in f; pk = np.abs(x).max(); dc = np.abs(x.mean(1)).max(); L = lufs(x) if '/Sfx/' not in f else lufs(x, gate=False)
    a = np.abs(x).max(0); start = 1000 * np.argmax(a > pk * .1) / SR; b, c = bands(x); flat = max((np.diff(np.where(np.r_[1, np.diff(x[0]) != 0, 1])[0]) * 1).max() if pk > .9 else 0, 0); w = []
    if sr != SR: w.append('rate')
    if pk > .99: w.append('peak')
    if dc > .002: w.append('dc')
    if is_loop:
        ck, st = seam(x)
        if ck > 1.6: w.append('click')
        if abs(st) > 6: w.append('step')
    elif '/Sfx/' in f and start > 60 and not any(k in f for k in ('creak', 'groan', 'rush', 'roll_', 'fire_')): w.append('late')
    bad += bool(w); print(f"{name:28s} {x.shape[1] / SR:6.2f}s pk {20 * np.log10(pk):6.1f} dB  {L:6.1f} LUFS  dc {dc:.5f}  start {start:4.0f}ms  bands {b}  centre {c:5.0f}" + (f"  seam click {ck:.2f} step {st:+.1f}dB" if is_loop else '') + ('   <<< ' + ' '.join(w) if w else ''))
if '--pictures' in sys.argv:
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt; d = sys.argv[sys.argv.index('--pictures') + 1]; os.makedirs(d, exist_ok=True)
    for g in ('Sfx', 'Loops', 'Music'):
        fs = sorted(glob.glob(f'{OUT}/{g}/*.*')); fs = [f for f in fs if f[-3:] in ('wav', 'ogg') and (g != 'Sfx' or f[-6:-4] in ('_1',))]
        if not fs: continue
        cols = 6 if g == 'Sfx' else 2; n = -(-len(fs) // cols); fig, ax = plt.subplots(n, cols, figsize=(20, 3.1 * n), squeeze=False)
        for q in ax.flat: q.axis('off')
        for q, f in zip(ax.flat, fs): x, _ = sf.read(f, always_2d=True); F, t, S = sg.spectrogram(x.mean(1), SR, nperseg=1024 if g != 'Music' else 4096, noverlap=512); q.axis('on'); q.pcolormesh(t, F, 10 * np.log10(S + 1e-12), vmin=-105, vmax=-35, cmap='magma', rasterized=True); q.set_yscale('symlog', linthresh=200); q.set_ylim(30, 18000); q.set_title(os.path.basename(f), fontsize=9)
        fig.tight_layout(); fig.savefig(f'{d}/{g}.png', dpi=60); plt.close(fig)
print('files out of bounds:', bad); sys.exit(bool(bad))
