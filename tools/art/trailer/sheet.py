"""Puts the 2.39:1 frames into 16:9 pictures, makes the logo card and the numbered board.  python3 sheet.py rendered_dir"""
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont
import numpy as np
H = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(H + '/../../..'); OUT = ROOT + '/art/previews/trailer'; os.makedirs(OUT, exist_ok=True)
def grain(im, a=2.2, seed=0): x = np.asarray(im, np.float32); g = np.random.default_rng(seed).normal(size=x.shape[:2]); g = (g + np.roll(g, 1, 0) + np.roll(g, 1, 1) + np.roll(g, 1, (0, 1))) * .6; m = x.mean(-1) / 255; return Image.fromarray(np.clip(x + (g * a * (.35 + m * (1 - m) * 2.6))[..., None], 0, 255).astype(np.uint8))
def card():
    """the wooden name on black, lit by its own lantern"""
    im = Image.new('RGB', (1280, 536)); l = Image.open(ROOT + '/Assets/Resources/UI/logo.png').convert('RGBA'); w = 660; h = round(l.height * w / l.width); l = l.resize((w, h), Image.LANCZOS); im.paste(l, (640 - w // 2, 268 - h // 2), l); x = np.asarray(im, np.float32); yy, xx = np.mgrid[:536, :1280]; c = (640 - w // 2 + .387 * w, 268 - h // 2 + .69 * h); d = np.hypot(xx - c[0], yy - c[1]); k = .38 + .75 * np.exp(-(d / 190) ** 2); g = np.exp(-(d / 95) ** 2)[..., None] * np.array([26, 12, 3]); return Image.fromarray(np.clip(x * k[..., None] + g, 0, 255).astype(np.uint8))
F = sorted(glob.glob(sys.argv[1] + '/[0-9][0-9].png')); shots = [(os.path.basename(f)[:2], grain(Image.open(f).convert('RGB').resize((1280, 536), Image.LANCZOS), seed=i)) for i, f in enumerate(F)]; shots.append(('16', card()))
for n, im in shots: p = Image.new('RGB', (1280, 720)); p.paste(im, (0, 92)); p.save(f'{OUT}/{n}.jpg', quality=93)
C, w, h, g, t = 4, 640, 268, 14, 30; R = -(-len(shots) // C); S = Image.new('RGB', (C * w + (C + 1) * g, R * (h + t + g) + g), (12, 13, 15)); D = ImageDraw.Draw(S); ft = ImageFont.load_default(20)
for i, (n, im) in enumerate(shots): x, y = g + i % C * (w + g), g + i // C * (h + t + g); S.paste(im.resize((w, h), Image.LANCZOS), (x, y + t)); D.text((x + 2, y + 2), str(int(n)), fill=(190, 190, 186), font=ft)
S.save(ROOT + '/art/previews/trailer_storyboard.jpg', quality=92); print(S.size, len(shots))
