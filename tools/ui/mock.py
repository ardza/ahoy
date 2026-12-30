#!/usr/bin/env python3
"""Mock-ups of the UI over a concept picture, built from the real atlas, the real fonts and the numbers in Assets/Scripts/UI/Layout.cs.
This is NOT Unity output: it re-draws the layout in Python (blending in linear light, as the game does) to judge composition.
    python3 tools/ui/mock.py OUTDIR"""
import os, re, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as ndi
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); UI = ROOT + '/Assets/Scripts/UI/'; RES = ROOT + '/Assets/Resources/UI/'
L = type('L', (), {m[0]: float(m[1]) for m in re.findall(r'const float (\w+) = ([-\d.]+)f;', open(UI + 'Layout.cs').read())})
RECT = {m[0]: [int(v) for v in m[1].split(',')] for m in re.findall(r'\["(\w+)"\] = new\[\] \{ ([\d, ]+) \}', open(UI + 'UiAtlas.cs').read())}
ATLAS = Image.open(RES + 'atlas.png').convert('RGBA')
CREAM, INK, AMBER, FADED = (255, 233, 189), (36, 26, 36), (255, 191, 63), (183, 169, 143)
W, H = 1920, 1080
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, 1) ** (1 / 2.4) - .055)


class Screen:
    def __init__(self, bg): self.px = lin(np.asarray(bg.convert('RGB').resize((W, H), Image.LANCZOS), float) / 255)
    def blit(self, im, x, y, tint=(255, 255, 255), a=1.0):
        im = np.asarray(im, float) / 255; x, y = int(round(x)), int(round(y)); h, w = im.shape[:2]; x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
        if x1 <= x0 or y1 <= y0: return
        s = im[y0 - y:y1 - y, x0 - x:x1 - x]; al = s[..., 3:] * a; self.px[y0:y1, x0:x1] = self.px[y0:y1, x0:x1] * (1 - al) + lin(s[..., :3]) * lin(np.array(tint) / 255) * al
    def image(self): return Image.fromarray((np.clip(srgb(self.px), 0, 1) * 255 + .5).astype('uint8'))


def spr(name): x, y, w, h = RECT[name][:4]; return ATLAS.crop((x, y, x + w, y + h))
def res(im, w, h):
    a = np.asarray(im, np.float32); p = np.dstack([a[..., :3] * a[..., 3:] / 255, a[..., 3]]); ch = [np.asarray(Image.fromarray(p[..., i]).resize((max(1, int(round(w))), max(1, int(round(h)))), Image.LANCZOS)) for i in range(4)]
    al = np.clip(ch[3], 0, 255); rgb = np.dstack([np.clip(c * 255 / np.maximum(al, 1), 0, 255) for c in ch[:3]]); return Image.fromarray(np.dstack([rgb, al]).astype('uint8'), 'RGBA')


def sliced(name, w, h, mult=1.0):
    im = spr(name); l, b, r, t = RECT[name][4:]; k = .5 / mult; sw, sh = im.size; w, h = int(round(w)), int(round(h)); o = Image.new('RGBA', (w, h)); L_, R_, T_, B_ = l * k, r * k, t * k, b * k
    f = min(1, w / (L_ + R_)); L_, R_ = L_ * f, R_ * f; f = min(1, h / (T_ + B_)); T_, B_ = T_ * f, B_ * f
    xs = [0, round(L_), w - round(R_), w]; ys = [0, round(T_), h - round(B_), h]; sx = [0, l, sw - r, sw]; sy = [0, t, sh - b, sh]
    for i in range(3):
        for j in range(3):
            a, c = xs[i + 1] - xs[i], ys[j + 1] - ys[j]
            if a > 0 and c > 0 and sx[i + 1] > sx[i] and sy[j + 1] > sy[j]: o.paste(res(im.crop((sx[i], sy[j], sx[i + 1], sy[j + 1])), a, c), (xs[i], ys[j]))
    return o


def pic(s, name, cx, cy, w, h=None, rot=0, a=1.0, tint=(255, 255, 255)):
    im = res(spr(name), w, h or w)
    if rot: im = im.rotate(rot, Image.BICUBIC, expand=True)
    s.blit(im, cx - im.width / 2, cy - im.height / 2, tint, a)
def bar(s, name, x, y, w, h, mult=1.0, a=1.0):
    if name in ('pill', 'select'): mult = RECT[name][4] / min(h, 84)
    s.blit(sliced(name, w, h, mult), x, y, a=a)


_fonts = {}
def font(n, size): return _fonts.setdefault((n, size), ImageFont.truetype(RES + f'Fonts/{"LilitaOne" if n == "d" else "Nunito-ExtraBold"}.ttf', int(round(size))))
def width(t, n, size): return font(n, size).getlength(t)
def text(s, t, x, y, n, size, col=CREAM, anchor='lm', shadow=True, a=1.0):
    f = font(n, size); w = int(f.getlength(t)) + 20; h = int(size * 2); x0 = x - (0 if anchor[0] == 'l' else w / 2 - 10) - 10
    asc, desc = f.getmetrics(); base = h / 2 + (asc - desc) / 2
    def layer(c): im = Image.new('RGBA', (w, h), (*c, 0)); ImageDraw.Draw(im).text((10, base), t, font=f, fill=(*c, 255), anchor='ls'); return im
    if shadow: s.blit(layer((13, 8, 20)), x0, y - h / 2 + max(1.5, size * .07), a=.75 * a)
    s.blit(layer(col), x0, y - h / 2, a=a)


def glyph(s, g, x, cy, size, dry=False):
    """Mirrors GlyphView: returns its width."""
    m = {'×': 'ps_cross', '□': 'ps_square', '○': 'ps_circle', 'L1': 'pad_l1', 'R1': 'pad_r1', 'L2': 'pad_l2', 'R2': 'pad_r2', 'Options': 'pad_options', 'Left click': 'mouse_l', 'Right click': 'mouse_r', 'Mouse': 'mouse', '△': 'ps_triangle', 'Menu': 'pad_options', 'L': 'pad_ls', 'LS': 'pad_ls', 'R': 'pad_rs', 'RS': 'pad_rs', 'L3': 'pad_l3'}
    if g in m: w = size * RECT[m[g]][2] / RECT[m[g]][3]; dry or pic(s, m[g], x + w / 2, cy, w, size); return w
    if g in ('A', 'B', 'X', 'Y', 'LT', 'RT', 'LB', 'RB'): dry or (pic(s, 'pad_face', x + size / 2, cy, size), text(s, g, x + size / 2, cy, 'b', size * (.34 if len(g) > 1 else .5), CREAM, 'mm', False)); return size
    fs = size * (.36 if len(g) > 1 else .46); w = max(size, width(g, 'b', fs) + size * .52); dry or (bar(s, 'key', x, cy - size / 2, w, size, 56 / size), text(s, g, x + w / 2, cy - size * .075, 'b', fs, INK, 'mm', False)); return w


def digits(s, n, cx, cy, w, h, step, tint=(255, 255, 255), k=1.0):
    t = str(n)
    for i in reversed(range(len(t))): pic(s, 'digit_' + t[i], cx + (i - (len(t) - 1) / 2) * step * k, cy, w * k, h * k, tint=tint)


def full(s, col, a): s.px = s.px * (1 - a) + lin(np.array(col) / 255) * a


def watch(s, left, swing=4.0):
    big = Image.new('RGBA', (460, 460)); k = 1.0; t = Screen(Image.new('RGB', (W, H))); t.px[:] = 0
    # draw on a transparent tile, then swing it about its top centre
    def lay(im, cx, cy): big.alpha_composite(im, (int(round(cx - im.width / 2)), int(round(cy - im.height / 2))))
    cx = 230; cy = L.WatchCentre; hot = left <= 10
    face = res(spr('watch_face'), L.DialSize, L.DialSize); wat = Image.new('RGBA', face.size); ww = res(spr('watch_water'), L.WaterWidth, L.WaterHeight); lvl = 1 - left / 60
    y = (-.46 + .98 * lvl) * L.DialSize + L.WaterLine; wat.alpha_composite(ww, (-40 + 0 if False else 0, 0), (40, 0)) if False else wat.paste(ww, (-60, int(L.DialSize / 2 - y))); wat = wat.rotate(-swing * 1.6, Image.BICUBIC)
    m = np.asarray(face)[..., 3] / 255; wa = np.asarray(wat).copy(); wa[..., 3] = (wa[..., 3] * m * .95).astype('uint8'); face.alpha_composite(Image.fromarray(wa)); lay(face, cx, cy)
    lay(res(spr('watch_hand'), L.HandWidth, L.HandHeight).rotate(-left * 6, Image.BICUBIC, expand=True), cx, cy); lay(res(spr('watch_glass'), L.DialSize, L.DialSize), cx, cy); lay(res(spr('watch_ring'), L.WatchWidth, L.WatchHeight), cx, L.WatchHeight / 2)
    im = big.rotate(swing, Image.BICUBIC, center=(230, 0))
    if hot: pic(s, 'soft', W / 2, L.WatchTop + cy, L.DialSize * 2.6, a=.5, tint=(255, 71, 26))
    s.blit(im, W / 2 - 230, L.WatchTop); a = math.radians(swing); digits(s, left, W / 2 + math.sin(a) * cy, L.WatchTop + math.cos(a) * cy, L.DigitWidth, L.DigitHeight, L.DigitStep, (255, 150, 110) if hot else (255, 255, 255), 1.14 if hot else 1)


def hands(s, left=None, right=None, both=None, pockets=()):
    y = H - L.Edge - L.HandSlot / 2; x = L.Edge + L.HandSlot / 2; st = L.HandSlot + L.HandGap
    if both: cy = y - (L.BigSlot - L.HandSlot) / 2; pic(s, 'slot', x + st / 2, cy, L.BigSlot); pic(s, 'item_' + both, x + st / 2, cy, L.BigIcon)
    else:
        for i, (it, g) in enumerate(((left, 'hand_l'), (right, 'hand_r'))):
            pic(s, 'slot', x + st * i, y, L.HandSlot)
            if it: pic(s, 'item_' + it, x + st * i, y, L.HandIcon)
            else: pic(s, g, x + st * i, y, L.HandSlot * .6, a=.16, tint=CREAM)
    for i in range(3):
        px = L.Edge + L.PocketsX + L.PocketSlot / 2 + i * (L.PocketSlot + L.PocketGap); py = H - L.Edge - L.PocketsY - L.PocketSlot / 2; pic(s, 'pocket_back', px, py, L.PocketSlot)
        if i < len(pockets): pic(s, 'item_' + pockets[i], px, py - L.PocketRise, L.PocketIcon)
        pic(s, 'pocket_front', px, py, L.PocketSlot)


def tally(s, n): x = W - L.Edge - L.TallyBadge / 2; y = L.Edge + L.TallyBadge / 2; pic(s, 'raft', x, y, L.TallyBadge); digits(s, n, x - L.TallyBadge / 2 - 2 - L.TallyDigitStep, y, L.TallyDigitWidth, L.TallyDigitHeight, L.TallyDigitStep)


def prompt(s, x, y, g, t, hold=None):
    gw = glyph(s, g, 0, 0, L.PromptGlyph, True); tx = L.PromptPad + gw + L.PromptGap; w = tx + width(t, 'b', L.PromptText) + L.PromptEnd; x -= L.PromptPad + L.PromptGlyph / 2; bar(s, 'pill', x, y - L.PromptHeight / 2, w, L.PromptHeight)
    if hold is not None: pic(s, 'soft', x + L.PromptPad + L.PromptGlyph / 2, y, L.HoldRing * 1.9, a=hold * .6, tint=AMBER)
    glyph(s, g, x + L.PromptPad, y, L.PromptGlyph); text(s, t, x + tx, y, 'b', L.PromptText, shadow=False)
    if hold is not None:
        cx = x + L.PromptPad + L.PromptGlyph / 2; pic(s, 'ring_track', cx, y, L.HoldRing); im = res(spr('ring_fill'), L.HoldRing, L.HoldRing); n = im.width; m = Image.new('L', (n * 4, n * 4)); ImageDraw.Draw(m).pieslice((-n, -n, n * 5, n * 5), -90, -90 + 360 * hold, fill=255)
        a = np.asarray(im).copy(); a[..., 3] = a[..., 3] * (np.asarray(m.resize((n, n))) / 255.); s.blit(Image.fromarray(a), cx - n / 2, y - n / 2)


def marker(s, x, y, ang): r = math.radians(ang); pic(s, 'arrow', x - math.sin(r) * L.MarkerArrowOut, y - math.cos(r) * L.MarkerArrowOut, L.MarkerArrow, rot=ang); pic(s, 'raft', x, y, L.MarkerBadge)


def subtitle(s, who, t, col, y=None):
    y = L.SubtitleY if y is None else y; face = L.SubtitlePortrait; name = who.capitalize(); nw = width(name + '  ', 'b', L.SubtitleText); left = face * .72 + 14; w = nw + width(t, 'b', L.SubtitleText); h = max(64, L.SubtitleText * 1.36 + 2 * L.SubtitlePadY); tw = left + w + L.SubtitlePadX; x = W / 2 - tw / 2; cy = H - y - h / 2
    bar(s, 'pill', x, cy - h / 2, tw, h); text(s, name, x + left, cy, 'b', L.SubtitleText, col, shadow=False); text(s, t, x + left + nw, cy, 'b', L.SubtitleText, shadow=False); pic(s, 'crew_' + who, x + face * .22, cy - 6, face)


def button(s, plate, cx, bottom, height, g, gs, t, fs, col, pad, end, gap, shadow, glow=False):
    gw = glyph(s, g, 0, 0, gs, True); w = pad + gw + gap + width(t, 'd', fs) + end; x = cx - w / 2; cy = H - bottom - height / 2
    if glow: pic(s, 'soft', cx, cy, 620, 210, a=.3, tint=AMBER)
    bar(s, plate, x, cy - height / 2, w, height); glyph(s, g, x + pad, cy, gs); text(s, t, x + pad + gw + gap, cy, 'd', fs, col, shadow=shadow)


def hint(s, g, t):
    gw = glyph(s, g, 0, 0, L.PromptGlyph, True); w = L.PromptPad + gw + L.PromptGap + width(t, 'b', L.PromptText) + L.PromptEnd; x = W / 2 - w / 2; cy = H - L.HintY - L.PromptHeight / 2
    bar(s, 'pill', x, cy - L.PromptHeight / 2, w, L.PromptHeight); glyph(s, g, x + L.PromptPad, cy, L.PromptGlyph); text(s, t, x + L.PromptPad + gw + L.PromptGap, cy, 'b', L.PromptText, shadow=False)


def skip(s, g):
    gw = glyph(s, g, 0, 0, L.PromptGlyph, True); w = L.PromptPad + gw + L.PromptGap + width('Skip', 'b', L.SkipText) + L.PromptEnd; x = W - L.Edge - w; cy = H - L.Edge - L.PromptHeight / 2
    bar(s, 'pill', x, cy - L.PromptHeight / 2, w, L.PromptHeight, a=.9); glyph(s, g, x + L.PromptPad, cy, L.PromptGlyph); text(s, 'Skip', x + L.PromptPad + gw + L.PromptGap, cy, 'b', L.SkipText, shadow=False)


def named(s, t): text(s, t, L.Edge + L.HandSlot * 2 + L.HandGap + 20, H - L.Edge - L.HandSlot / 2, 'd', L.NameText)


SAY = [('biscuit', 'Thirty! Raft! Raft!', (255, 122, 112)), ('pip', 'Captain! Now!', (255, 154, 99))]


def clean(im, boxes):
    """Labels baked into the concept art are filled in from their surroundings, blurred: they are not part of the UI."""
    a = np.asarray(im.convert('RGB'), float); m = np.zeros(a.shape[:2])
    for x0, y0, x1, y1 in boxes: m[y0:y1, x0:x1] = 1
    keep = 1 - m; f = a * keep[..., None]; out = np.zeros_like(a); got = np.zeros_like(m)
    for r in (6, 14, 30, 70):
        w = ndi.gaussian_filter(keep, r); c = np.dstack([ndi.gaussian_filter(f[..., i], r) for i in range(3)]) / np.maximum(w, 1e-6)[..., None]; k = np.clip(w * 4, 0, 1) * (1 - got); out += c * k[..., None]; got += k
    out /= np.maximum(got, 1e-6)[..., None]; e = np.clip(ndi.gaussian_filter(m, 3) * 2, 0, 1)[..., None]
    return Image.fromarray(np.clip(a * (1 - e) + out * e, 0, 255).astype('uint8'))


def title(bg):
    s = Screen(bg); pic(s, 'soft', L.LogoX, H / 2 - L.LogoY, 1500, 760, a=.55, tint=(7, 8, 9)); im = Image.open(RES + 'logo.png').convert('RGBA'); im = res(im, L.LogoWidth, L.LogoHeight); s.blit(im, L.LogoX - L.LogoWidth / 2, H / 2 - L.LogoY - L.LogoHeight / 2)
    rows = ('Play', 'Online', 'Settings', 'Quit'); top = L.MenuTop + L.MenuRow; x = L.MenuX - L.MenuWidth / 2
    pic(s, 'soft', L.MenuX, H - (L.MenuTop - L.MenuRow), 1100, 900, a=.72, tint=(7, 8, 9))
    for i, t in enumerate(rows):
        cy = H - top + i * L.MenuRow
        if i == 0: pic(s, 'soft', L.MenuX, cy, L.MenuWidth * 1.5, 200, a=.3, tint=AMBER); bar(s, 'select', x, cy - L.MenuPlate / 2, L.MenuWidth, L.MenuPlate); glyph(s, 'Enter', x + 12, cy, L.MenuGlyph)
        text(s, t, x + L.MenuTextX, cy, 'd', L.MenuText, INK if i == 0 else CREAM, 'lm', False)
    text(s, 'Best  12', x + L.MenuTextX, H - L.MenuBestY, 'b', L.MenuBest); text(s, 'Version 0.92', W - 28 - width('Version 0.92', 'b', 24), H - 34, 'b', 24, a=.75); return s


MAIN = [('b', 'Resume'), ('b', 'Restart'), ('b', 'Controls'), ('b', 'Picture'), ('b', 'Sound'), ('b', 'Main menu')]
PICTURE = [('c', 'Reduce flashes', 'Off', 0), ('s', 'Camera shake', 1), ('s', 'Brightness', .5), ('s', 'Field of view', .4), ('c', 'Graphics', 'High', 1), ('s', 'Resolution', 1), ('c', 'Background blur', 'On', 2), ('c', 'VSync', 'On', 2), ('b', 'Back')]
CONTROLS = [('b', 'Buttons'), ('s', 'Look speed', .4), ('c', 'Invert look', 'Off', 0), ('s', 'Aim help', .5), ('s', 'Rumble', .8), ('c', 'Show hints', 'On', 2), ('b', 'Reset hints'), ('b', 'Do the practice again'), ('b', 'Back')]
MAP = [[c.encode().decode('unicode_escape') if '\\u' in c else c for c in re.findall(r'"([^"]*)"', m)] for m in re.findall(r'\{ ("[^{}]*") \}', open(UI + 'PauseMenu.cs').read().split('string[,] Map =')[1].split('};')[0])]


def pause(bg, heading='Paused', rows=MAIN, foc=0, table=False):
    s = hud(bg, 38); full(s, (10, 22, 32), .62); top = L.RowsTop + (L.ButtonsRow * (len(MAP) + 1) if table else 0); ph = top + len(rows) * L.RowHeight + L.PanelBottom
    x = W / 2 - L.PanelWidth / 2; y = H / 2 - ph / 2; bar(s, 'panel', x, y, L.PanelWidth, ph, .8); text(s, heading, W / 2, y + L.PanelTitleY, 'd', L.PanelTitle, anchor='mm')
    rw = L.PanelWidth - 2 * L.RowInset; rx = x + L.RowInset
    if table:
        cols = (.52, .725, .90); ty = y + L.RowsTop - 8
        for c, h in zip(cols, ('Keyboard', 'PlayStation', 'Xbox')): text(s, h, rx + rw * c, ty + L.ButtonsRow / 2, 'b', 22, FADED, 'mm', False)
        for i, row in enumerate(MAP):
            cy = ty + (i + 1.5) * L.ButtonsRow; text(s, row[0], rx + L.RowLabelX, cy, 'b', L.RowText, shadow=False)
            for c, g in zip(cols, row[1:]): gw = glyph(s, g, 0, 0, L.ButtonsGlyph, True); glyph(s, g, rx + rw * c - gw / 2, cy, L.ButtonsGlyph)
    cy = y + top + (foc + .5) * L.RowHeight; bar(s, 'select', rx, cy - L.RowHeight / 2 - 2, rw, L.RowHeight + 4)
    for i, r in enumerate(rows):
        cy = y + top + (i + .5) * L.RowHeight; c = INK if i == foc else CREAM; tr = rx + rw - L.SliderRight - L.SliderWidth
        if r[0] == 'b': text(s, r[1], W / 2, cy, 'd', L.RowText * 1.18, c, 'mm', False); continue
        text(s, r[1], rx + L.RowLabelX, cy, 'b', L.RowText, c, shadow=False)
        if r[0] == 's':
            m = 32 / L.SliderHeight; k = L.SliderHeight / 2 + r[2] * (L.SliderWidth - L.SliderHeight); bar(s, 'track', tr, cy - L.SliderHeight / 2, L.SliderWidth, L.SliderHeight, m); bar(s, 'fill', tr, cy - L.SliderHeight / 2, k + L.SliderHeight / 2, L.SliderHeight, m); pic(s, 'knob', tr + k, cy, L.SliderKnob * (1.14 if i == foc else 1))
        else: mx = tr + L.SliderWidth / 2; text(s, r[2], mx, cy, 'b', L.RowText, c, 'mm', False); pic(s, 'chevron', tr + 8, cy, 24, tint=c, a=.25 if r[3] == 0 else 1); pic(s, 'chevron', tr + L.SliderWidth - 8, cy, 24, rot=180, tint=c, a=.25 if r[3] == 2 else 1)
    return s


def hud(bg, left): s = Screen(bg); watch(s, left); return s


def shelf(s, items, crew, n=None):
    es = [('item_' + i, L.ShelfStep, L.ShelfIcon) for i in items] + [('crew_' + c, L.ShelfCrew + 6, L.ShelfCrew) for c in crew]; tot = sum(e[1] for e in es); q = min(1, 1760 / tot); x = W / 2 - tot * q / 2; es = [(a, b * q, c * math.sqrt(q)) for a, b, c in es]
    pic(s, 'soft', W / 2, H - 60, 2600, 620, a=.55, tint=(10, 22, 32))
    for k, (nme, w, sz) in enumerate(es):
        if n is None or k < n: pic(s, nme, x + w / 2, H - L.ShelfY - L.ShelfIcon / 2, sz)
        x += w


def best(s, t): w = width(t, 'd', L.BestText) + 52; cy = L.CountTop + L.CountDigitHeight + L.BestHeight / 2 + 4; bar(s, 'pill', W / 2 - w / 2, cy - L.BestHeight / 2, w, L.BestHeight); text(s, t, W / 2, cy, 'd', L.BestText, AMBER, 'mm', False)


def tag(s, x, y, item, name):
    w = 66 + width(name, 'd', L.TagText) + 34; bar(s, 'tag', x, y - L.TagHeight / 2, w, L.TagHeight, 56 / L.TagHeight); text(s, name, x + 66, y - 2, 'd', L.TagText, INK, shadow=False); pic(s, item, x - 34, y - 6, L.TagIcon)


def online(bg, heading, lines, rows, foc=0, name=None, keys=None, code=None):
    """TogetherScreen: keys is the tile the controller is on, or None for a keyboard."""
    s = Screen(bg); full(s, (10, 22, 32), .62); letters = re.search(r'NameLetters = "([^"]+)"', open(UI + 'TogetherScreen.cs').read())[1]; k = L.NameKeyStep; y = L.RowsTop; at = {}
    if name is not None: at['name'] = y + 46; y += 104
    if code: at['code'] = y + 132 * .42; y += 132
    at['lines'] = y; y += len(lines) * 40 + 24
    if keys is not None: at['keys'] = y; y += 5 * k + 14
    ph = y + len(rows) * L.RowHeight + L.PanelBottom; x0 = W / 2 - L.PanelWidth / 2; y0 = H / 2 - ph / 2; bar(s, 'panel', x0, y0, L.PanelWidth, ph, .8); text(s, heading, W / 2, y0 + L.PanelTitleY, 'd', L.PanelTitle, anchor='mm')
    if name is not None: size = L.NameSize * min(1, L.NameWidest / width(name + '|', 'b', L.NameSize)); text(s, name + '|', W / 2, y0 + at['name'], 'b', size, AMBER, 'mm')
    if code: text(s, ' '.join(code), W / 2, y0 + at['code'], 'd', 92, AMBER, 'mm')
    for i, l in enumerate(lines): text(s, l, W / 2, y0 + at['lines'] + 20 + i * 40, 'b', 27, CREAM, 'mm', False)
    if keys is not None:
        caps = not name or name[-1] in ' -.'
        for i in range(len(letters) + 2):
            wide = i >= len(letters); cx = W / 2 + ((-2.5 if i == len(letters) else 2.5) if wide else i % 10 - 4.5) * k; cy = y0 + at['keys'] + (i // 10 + .5) * k; w = (k * 5 if wide else k) - k + L.NameKey
            if i == keys: bar(s, 'select', cx - w / 2, cy - L.NameKey / 2, w, L.NameKey)
            text(s, ('Space', 'Delete')[i - len(letters)] if wide else letters[i] if caps else letters[i].lower(), cx, cy, 'b', 28 if wide else 34, INK if i == keys else CREAM, 'mm', False)
    else: cy = y0 + y + (foc + .5) * L.RowHeight; bar(s, 'select', x0 + L.RowInset, cy - L.RowHeight / 2 - 2, L.PanelWidth - 2 * L.RowInset, L.RowHeight + 4)
    for i, r in enumerate(rows): text(s, r, W / 2, y0 + y + (i + .5) * L.RowHeight, 'b' if r.startswith('Name:') else 'd', L.RowText * 1.18, INK if i == foc and keys is None else CREAM, 'mm', False)
    return s


def nametag(s, t, x, y):
    """A friend's name over their head: four dark copies behind it, as Unity's Outline does."""
    e = L.NameTagEdge; pic(s, 'soft', x, y, width(t, 'b', L.NameTagText) * 1.5 + 60, 96, a=L.NameTagShade, tint=(13, 8, 20))
    for dx, dy in ((e, e), (-e, e), (e, -e), (-e, -e)): text(s, t, x + dx, y + dy, 'b', L.NameTagText, (13, 8, 20), 'mm', False, .92)
    text(s, t, x, y, 'b', L.NameTagText, CREAM, 'mm', False)


def main(out):
    os.makedirs(out, exist_ok=True); art = ROOT + '/art/target/'
    ship = clean(Image.open(art + 'ship.jpg'), [(1165, 14, 1590, 156), (702, 28, 898, 114), (888, 542, 1166, 610), (26, 808, 332, 878)]); raft = clean(Image.open(art + 'raft.jpg'), [(1165, 14, 1590, 156), (556, 806, 916, 874)]); r = {}
    r['title'] = title(ship)
    s = Screen(ship); hands(s, 'rope'); named(s, 'Coil of rope'); hint(s, 'L2', 'Hold to aim'); skip(s, '△'); marker(s, 150, 470, 75); r['practice'] = s
    s = hud(ship, 38); hands(s, 'hammer', None, None, ['limes']); prompt(s, 1190, 690, 'E', 'Water cask'); marker(s, 150, 470, 75); subtitle(s, *SAY[0]); r['hud'] = s
    s = Screen(ship); pic(s, 'vignette', W / 2, H / 2, W, H, a=.36, tint=(191, 26, 8)); watch(s, 7, -8); hands(s, None, None, 'bell', ['limes']); tally(s, 9); prompt(s, 1190, 690, '□', 'Heave', .65); marker(s, W - 150, 620, -100); subtitle(s, *SAY[1]); r['hud10'] = s
    r['pause'] = pause(ship); r['picture'] = pause(ship, 'Picture', PICTURE, 0); r['controls'] = pause(ship, 'Controls', CONTROLS, 1); r['buttons'] = pause(ship, 'Buttons', [('b', 'Back')], 0, True)
    def haul(items, crew, n, g, t=None): s = Screen(raft); shelf(s, items, crew, n); digits(s, n or len(items) + len(crew), W / 2, L.CountTop + L.CountDigitHeight / 2, L.CountDigitWidth, L.CountDigitHeight, L.CountDigitStep); t and tag(s, *t); button(s, 'select', W / 2, L.AgainY, L.AgainHeight, g, L.AgainGlyph, 'Again', L.AgainText, INK, 12, 36, 16, False); return s
    r['haul'] = haul(['water', 'hardtack', 'limes', 'rope', 'lantern', 'pillow', 'oar'], ['pip'], 5, '×', (1420, 560, 'item_pillow', "Pip's pillow"))
    r['haul_done'] = haul(['water', 'hardtack', 'rum', 'rope', 'lantern', 'pillow', 'oar', 'sailcloth', 'keg', 'barrel', 'saw', 'tar', 'blanket', 'harpoon'], ['pip', 'oda', 'biscuit'], None, 'Enter'); best(r['haul_done'], 'New best')
    say = ['Your friend will see it over your head.', 'You can leave it empty.']; done = ['Done', 'Back']; mates = ['One of you hosts and gets a code.', 'The other joins with it.']; dark = Image.eval(ship, lambda v: int(v * .38))
    r['name_keyboard'] = online(ship, 'Your name', say, done, name='Zo\u00eb Mu\u00f1oz'); r['name_pad'] = online(ship, 'Your name', say, done, name='Danny', keys=24); r['name_widest'] = online(ship, 'Your name', say, done, name='W' * 14, keys=40)
    r['online'] = online(ship, 'Online', mates, ['Host', 'Join', 'Name: Danny', 'Back']); r['online_host'] = online(ship, 'Online', ['Danny is here!'], ['Start', 'Copy the code', 'Stop hosting'], code='K7RWNP')
    for k, bg in (('tag', ship), ('tag_dark', dark)): s = hud(bg, 38); nametag(s, 'Danny', 690, 335); nametag(s, 'Zo\u00eb Mu\u00f1oz', 1130, 420); nametag(s, 'WWWWWWWWWWWWWW', 1560, 760); nametag(s, '\u0141ukasz', 330, 250); prompt(s, 1190, 690, 'E', 'Water cask'); r[k] = s
    for k, v in r.items(): v.image().save(f'{out}/{k}.png')


if __name__ == '__main__': main(sys.argv[1])
