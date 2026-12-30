"""Puts the rendered frames together.
  python3 cut.py timing                       writes timing.json: every cut and every moment the sound needs, in seconds
  python3 cut.py film frames_dir out.mp4 [step] [sound.wav]     step > 1: only every step-th picture exists (the grey pass)"""
import sys, os, json, math, subprocess
import numpy as np
from PIL import Image
H = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(H + '/../../..'); FPS = 24
LEN = {'01': 120, '02': 96, '03': 36, '05': 48, '04': 60, '06': 72, '07': 48, '08': 42, '09': 60, '10': 120, '11': 60, '12': 132, '13': 84, '14': 90, '15': 108, '16': 120}      # as in moving.py
LOGO, GONE = 14, 101      # the name catches the light; the black after the fin
# in frames of the shot. picture: the black opens. lantern: the swing turns round. steps: every foot that comes down
EVENTS = {'01': dict(picture=18, lantern=[19, 36, 54, 80, 95, 119], flash=73), '02': {'flash': [13, 64], 'break': 80}, '03': dict(open=8, blink=34), '04': dict(flash=[1, 37], steps=[3, 10, 17, 23, 30, 37, 43, 50, 57], barrel=34), '05': dict(door=6, flash=[11, 36], steps=[9, 17, 25, 33, 41], look=33), '06': dict(strike=30, flash=61), '07': dict(crack=[3, 41], jerks=[3, 14, 26, 37]), '08': dict(ropes=[9, 21, 34]), '09': dict(look=8, shadow=[28, 46]),
    '10': dict(lean=[14, 120], flash=[2, 46, 86], tear=74, run=98), '11': dict(flash=8, crash=24, splash=27, steps=[6, 16, 26, 35, 45, 54]), '12': dict(steps=[4, 15, 27], split=[8, 20], leap=31, **{'break': 31}, cut=26, flash=[31, 78], silence=55, white=122), '13': dict(morning=0), '14': dict(glance=[28, 38]), '15': dict(fin=4, turn=[23, 35, 40, 50], creak=52, stare=82, black=GONE), '16': dict(logo=LOGO)}
def timing():
    t, cuts = 0, []; sec = lambda f: round(f / FPS, 4)
    for s, n in LEN.items(): cuts.append(dict(shot='s' + s, start=sec(t), end=sec(t + n), frames=[t, t + n], events={k: [sec(x) for x in v] if type(v) is list else sec(v) for k, v in EVENTS[s].items()})); t += n
    json.dump(dict(fps=FPS, length=sec(t), cuts=cuts), open(H + '/timing.json', 'w'), indent=1); print(t, 'frames', sec(t), 's')
def ease(x, a, b): u = min(max((x - a) / (b - a), 0), 1); return u * u * (3 - 2 * u)
def card(f, w):
    """the wooden name on black: its own lantern is lit, swings once and comes to rest"""
    h = round(w * 536 / 1280); k = w / 1280; im = Image.new('RGB', (w, h)); 
    if f < LOGO: return np.zeros((h, w, 3), np.float32)
    l = Image.open(ROOT + '/Assets/Resources/UI/logo.png').convert('RGBA'); lw = round(660 * k); lh = round(l.height * lw / l.width); l = l.resize((lw, lh), Image.LANCZOS); im.paste(l, (w // 2 - lw // 2, h // 2 - lh // 2), l); x = np.asarray(im, np.float32); yy, xx = np.mgrid[:h, :w]; t = (f - LOGO) / FPS; sw = 60 * k * math.exp(-1.6 * t) * math.sin(5.2 * t); c = (w / 2 - lw / 2 + .387 * lw + sw, h / 2 - lh / 2 + .69 * lh); d = np.hypot(xx - c[0], yy - c[1]) / k; on = ease(t, 0, .35) * (1 - .35 * math.exp(-9 * max(t - .12, 0)) * math.sin(40 * t)) * (1 - ease(f, 102, 119)); q = (.38 * ease(t, .1, 1.1) + .75 * np.exp(-(d / 190) ** 2)) * on; return np.clip(x * q[..., None] + (np.exp(-(d / 95) ** 2) * on)[..., None] * np.array([26, 12, 3]), 0, 255)
def picture(d, s, f, step, w):
    h = round(w * 536 / 1280)
    if s == '16': return card(f, w)
    x = np.asarray(Image.open(f'{d}/{s}_{f // step * step:03d}.png').convert('RGB').resize((w, h), Image.LANCZOS), np.float32)
    if s == '01': x = x * ease(f, 14, 34)
    if s == '12': k = ease(f, 121, 130); x = x + (236 - x) * k
    if s == '13': k = 1 - ease(f, 0, 20); x = x + (236 - x) * k
    if s == '15' and f >= GONE: x = x * 0
    return x
def film(d, out, step=1, wav=None, w=640):
    h = round(w * 536 / 1280) // 2 * 2; H2 = round(w * 9 / 16); top = (H2 - h) // 2; cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{w}x{H2}', '-r', str(FPS), '-i', '-'] + (['-i', wav, '-c:a', 'aac', '-b:a', '256k'] if wav else []) + ['-c:v', 'libx264', '-preset', 'slow', '-crf', '17', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out]; p = subprocess.Popen(cmd, stdin=subprocess.PIPE); i = 0; miss = []
    for s, n in LEN.items():
        for f in range(n):
            try: x = picture(d, s, f, step, w)
            except FileNotFoundError: miss.append(f'{s}_{f}'); x = np.zeros((h, w, 3), np.float32)
            x = x[:h]; g = np.random.default_rng(i).normal(size=x.shape[:2]); g = (g + np.roll(g, 1, 0) + np.roll(g, 1, 1) + np.roll(g, 1, (0, 1))) * .6; m = x.mean(-1) / 255; x = np.clip(x + (g * 1.8 * (.35 + m * (1 - m) * 2.6))[..., None] * (m[..., None] > .004), 0, 255); fr = np.zeros((H2, w, 3), np.uint8); fr[top:top + h] = x.astype(np.uint8); p.stdin.write(fr.tobytes()); i += 1
    p.stdin.close(); p.wait(); print(out, i, 'frames', 'missing', len(miss), miss[:8])
if __name__ == '__main__':
    if sys.argv[1] == 'timing': timing()
    else: film(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1, sys.argv[5] if len(sys.argv) > 5 else None)
