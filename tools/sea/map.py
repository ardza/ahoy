"""Draws open sea charts. python3 map.py <folder from "dotnet run -- map"> <out.jpg> seed seed seed seed"""
import sys, math
from PIL import Image, ImageDraw, ImageFont
src, out, seeds = sys.argv[1], sys.argv[2], sys.argv[3:]
N = 900; PAD = 16; HEAD = 92; FOOT = 86
def font(s, b=False):
    for p in ('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf' % ('-Bold' if b else ''), '/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf' % ('Bold' if b else 'Regular')):
        try: return ImageFont.truetype(p, s)
        except OSError: pass
    return ImageFont.load_default(s)
INK, SOFT = (244, 238, 220), (168, 205, 204)
NAMES = {'Widow': 'your cabin', 'Chairs': 'chair ship', 'Hens': 'hen boat', 'Candles': 'candle ship', 'CaveSpring': 'cave spring', 'CrabBeach': 'crab beach', 'Hut': 'hut', 'Lookout': 'lookout'}
TRACK = {'Bold': (255, 196, 84), 'Planner': (255, 255, 255)}
def mark(d, k, x, y):
    if k == 'Wreck': d.line((x - 7, y - 7, x + 7, y + 7), fill=INK, width=4); d.line((x - 7, y + 7, x + 7, y - 7), fill=INK, width=4)
    elif k == 'Leavings': d.ellipse((x - 5, y - 5, x + 5, y + 5), fill=(222, 150, 84), outline=INK)
    elif k in ('Whale', 'SaintOrla', 'OtherRaft', 'FogBank'): d.polygon([(x, y - 10), (x + 10, y), (x, y + 10), (x - 10, y)], fill=(226, 92, 74), outline=INK)
def text(d, x, y, s, f, fill=INK):
    w = d.textlength(s, font=f); x = min(max(x - w / 2, 6), N - w - 6); d.text((x, y), s, font=f, fill=fill, stroke_width=3, stroke_fill=(8, 60, 70))
W = PAD * 3 + N * 2; sheet = Image.new('RGB', (W, HEAD + (N + 40 + PAD) * ((len(seeds) + 1) // 2) + FOOT), (10, 44, 52)); D = ImageDraw.Draw(sheet)
D.text((PAD, 16), 'Open sea charts from the generator', font=font(34, True), fill=INK)
D.text((PAD, 58), 'Preview drawn outside Unity. Each square is 2.7 km across; the start is the ring. North is up.', font=font(21), fill=SOFT)
for n, s in enumerate(seeds):
    im = Image.frombytes('RGB', (N, N), open(f'{src}/{s}.rgb', 'rb').read()); d = ImageDraw.Draw(im); rows = [l.split() for l in open(f'{src}/{s}.txt')]
    for r in rows:
        if r[0] == 'flow':
            x, y, u, v = map(float, r[1:]); L = 46; ex, ey = x + u * L, y + v * L; d.line((x, y, ex, ey), fill=(60, 138, 146), width=2); a = math.atan2(v, u)
            for q in (2.6, -2.6): d.line((ex, ey, ex + 6 * math.cos(a + q), ey + 6 * math.sin(a + q)), fill=(60, 138, 146), width=2)
    for r in rows:
        if r[0] == 'track': p = list(map(float, r[2:])); d.line(p, fill=TRACK[r[1]], width=3, joint='curve')
    for r in rows:
        if r[0] in ('find', 'guest'):
            x, y = float(r[3]), float(r[4])
            if not (0 < x < N and 0 < y < N): continue
            mark(d, r[1], x, y)
            label = NAMES.get(r[2]) or {'LargeIsland': 'large island', 'SaintOrla': 'Saint Orla', 'OtherRaft': 'other raft', 'FogBank': 'fog', 'Whale': 'whale'}.get(r[1])
            if label: text(d, x, y + {'LargeIsland': 42, 'SmallIsland': 20}.get(r[1], 11), label, font(17))
    t = next(r for r in rows if r[0] == 'track'); x, y = float(t[2]), float(t[3]); d.ellipse((x - 11, y - 11, x + 11, y + 11), outline=(255, 255, 255), width=4)
    ox, oy = PAD + (n % 2) * (N + PAD), HEAD + (n // 2) * (N + 40 + PAD); sheet.paste(im, (ox, oy + 32)); D.text((ox, oy), f'Seed {s}', font=font(22, True), fill=INK)
y = sheet.height - FOOT + 12; x = PAD; f = font(20)
for k, s in (('Wreck', 'wreck'), ('Leavings', 'things from your ship'), ('Whale', 'comes once, when it is time')): mark(D, k, x + 12, y + 13); D.text((x + 32, y), s, font=f, fill=INK); x += 60 + D.textlength(s, font=f)
for k, s in (('Bold', 'a bold player, 40 min'), ('Planner', 'a planner, 40 min')): D.line((x, y + 13, x + 36, y + 13), fill=TRACK[k], width=4); D.text((x + 46, y), s, font=f, fill=INK); x += 76 + D.textlength(s, font=f)
D.line((x, y + 13, x + 30, y + 13), fill=(60, 138, 146), width=3); D.text((x + 40, y), 'current', font=f, fill=INK)
sheet = sheet.resize((1500, sheet.height * 1500 // sheet.width), Image.LANCZOS); sheet.save(out, quality=88)
