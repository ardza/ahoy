"""Draws the bigger first island from above. python3 wild.py <folder from "dotnet run -- wildmap"> <out.png>"""
import sys, math
from PIL import Image, ImageDraw, ImageFont
src, out = sys.argv[1:3]; SS = 2
rows = [l.rstrip('\n').split(' ') for l in open(src + '/wild.txt')]
px, across, top, side = int(rows[0][1]), float(rows[0][2]), float(rows[0][3]), int(rows[0][4]); N = px; K = px / across
def font(s, b=False):
    for p in ('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf' % ('-Bold' if b else ''), '/usr/share/fonts/truetype/liberation/LiberationSans-%s.ttf' % ('Bold' if b else 'Regular')):
        try: return ImageFont.truetype(p, s)
        except OSError: pass
    return ImageFont.load_default(s)
INK, SOFT, BG = (246, 240, 222), (176, 210, 208), (10, 42, 50)
W, H = N + 640, N + 110; im = Image.new('RGB', (W, H), BG); im.paste(Image.frombytes('RGB', (N, N), open(src + '/wild.rgb', 'rb').read()), (0, 110)); d = ImageDraw.Draw(im, 'RGBA')
def P(x, z): return ((float(x) + across / 2) * K, (across / 2 - float(z)) * K + 110)
def text(x, y, s, f, fill=INK, mid=True, on=None):
    w = d.textlength(s, font=f); x = min(max(x - (w / 2 if mid else 0), 6), N - w - 6) if on is None else x; d.text((x, y), s, font=f, fill=fill, stroke_width=3 if on is None else 0, stroke_fill=(16, 38, 40))
def get(k): return [r[1:] for r in rows if r[0] == k]
for r in get('path'):
    q = list(map(float, r)); d.line([P(q[i], q[i + 1]) for i in range(0, len(q), 2)], fill=(255, 236, 190, 150), width=5, joint='curve')
for n, x, z, s in get('prop'):
    X, Y = P(x, z); s = float(s) * K
    if n.startswith('isle_boulder'): d.ellipse((X - .7 * s, Y - .6 * s, X + .7 * s, Y + .6 * s), fill=(126, 104, 96, 255), outline=(70, 56, 54))
    elif n == 'isle_bush': d.ellipse((X - .75 * s, Y - .75 * s, X + .75 * s, Y + .75 * s), fill=(54, 116, 52, 235))
    elif n == 'isle_fern': d.ellipse((X - .6 * s, Y - .6 * s, X + .6 * s, Y + .6 * s), fill=(92, 148, 62, 235))
for n, x, z, s in get('prop'):
    if n.startswith('isle_jungle_tree') or n == 'isle_old_tree':
        X, Y = P(x, z); R = (5.2 if n == 'isle_old_tree' else 2.7) * float(s) * K; q = [(X + R * (1 + .16 * math.sin(a * 2.1 + float(x))) * math.sin(a * .314), Y + R * (1 + .16 * math.sin(a * 2.1 + float(x))) * math.cos(a * .314)) for a in range(20)]; d.polygon(q, fill=(24, 74, 40, 205), outline=(14, 50, 30))
    if n.startswith('isle_palm'):
        X, Y = P(x, z); R = 2.1 * float(s) * K; low = n == 'isle_palm_low'
        for a in range(0, 360, 45): b = math.radians(a + float(x) * 40); d.line((X, Y, X + R * math.sin(b), Y + R * math.cos(b)), fill=(206, 190, 70, 230) if low else (34, 92, 50, 215), width=6)
        d.ellipse((X - 4, Y - 4, X + 4, Y + 4), fill=(110, 78, 50))
x, z, hx, hz = map(float, rows and get('meadow')[0]); a, b = P(x - hx, z + hz), P(x + hx, z - hz); d.rectangle((*a, *b), outline=(255, 255, 255, 120), width=2)
COL = {'Spring': (90, 200, 235), 'Fruit': (240, 120, 60), 'Coconut': (225, 190, 70), 'Pools': (235, 130, 170), 'Oysters': (200, 160, 215), 'Crabbing': (240, 150, 120), 'Wood': (190, 140, 90), 'Trunk': (150, 100, 60), 'Fibre': (120, 210, 90), 'Stone': (170, 170, 176), 'Camp': (255, 255, 255), 'Slip': (255, 255, 255)}
LET = {'Spring': 'W', 'Fruit': 'F', 'Coconut': 'C', 'Pools': 'M', 'Oysters': 'O', 'Crabbing': 'K', 'Wood': 'D', 'Trunk': 'T', 'Fibre': 'V', 'Stone': 'S'}
fb, fs, ft = font(20, True), font(17), font(15, True)
for k, x, z, y in get('spot'):
    X, Y = P(x, z)
    if k in ('Camp', 'Slip'): R = 2.6 * K; d.rectangle((X - R, Y - R, X + R, Y + R), outline=(255, 255, 255, 255), width=4); text(X, Y + 26 if k == 'Camp' else Y - 9, 'shelter' if k == 'Camp' else 'raft', ft); continue
    if k == 'Curtain': d.ellipse((X - 11, Y - 11, X + 11, Y + 11), fill=(190, 235, 60), outline=(20, 40, 10), width=3); d.line((X - 6, Y + 6, X + 6, Y - 6), fill=(20, 40, 10), width=3); continue
    if k in LET: d.ellipse((X - 13, Y - 13, X + 13, Y + 13), fill=COL[k] + (255,), outline=(20, 30, 30), width=2); d.text((X - d.textlength(LET[k], font=ft) / 2, Y - 9), LET[k], font=ft, fill=(20, 26, 26)); continue
    name = {'Store': 'store', 'RopePost': 'rope post', 'View': 'lookout', 'Beacon': 'fire ring', 'Rock': 'big flat rock', 'Landing': 'landing', 'OldHut': 'old hut', 'OldTree': 'old tree'}.get(k)
    if name: d.polygon([(X, Y - 12), (X + 12, Y), (X, Y + 12), (X - 12, Y)], fill=(226, 72, 58), outline=(255, 255, 255)); text(X + (46 if k == 'Rock' else 0), Y + 13, name, fs)
logs = get('log'); tr = list(map(float, get('track')[0])); pts = [P(tr[i], tr[i + 1]) for i in range(0, len(tr), 2)]; 
for i in range(0, len(pts) - 2, 3): d.line((pts[i], pts[i + 1]), fill=(255, 90, 170, 190), width=4)
for i, l in enumerate(logs):
    X, Y = P(l[1], l[2]); X += 20; Y -= 20; s = str(i + 1); d.ellipse((X - 11, Y - 11, X + 11, Y + 11), fill=(200, 40, 120)); d.text((X - d.textlength(s, font=ft) / 2, Y - 9), s, font=ft, fill=(255, 255, 255))
for r in get('area'): X, Y = P(r[0], r[1]); text(X, Y + {'Hill': -46, 'Meadow': -46, 'Jungle': 62, 'Store': -92, 'Spring': 0, 'Rocky': -52, 'Cove': -80, 'Landing': 98}.get(r[3], 26), ' '.join(r[3:]).upper(), fb, (255, 246, 200))
X, Y = P(-across / 2 + 4, -across / 2 + 4); d.line((X, Y, X + 20 * K, Y), fill=INK, width=5); text(X, Y - 30, '20 m', fs, mid=False)
d.text((18, 14), 'The bigger first island, from above', font=font(36, True), fill=INK); d.text((18, 64), 'Drawn from the generator, outside Unity. One of many: hills, shore and growth differ from game to game, and half of them are mirrored.', font=fs, fill=SOFT)
v = get('visit')[0]; x0 = N + 24; y = 24
def line(s, f=fs, fill=INK, gap=25, dx=0): 
    global y; d.text((x0 + dx, y), s, font=f, fill=fill); y += gap
line('What is where', fb, gap=32)
for k, s in (('Spring', 'Water: spring and stream, always'), ('Fruit', 'Fruit: picked bare, back after a day'), ('Coconut', 'Coconuts: a few a day'), ('Oysters', 'Oysters on the rocks (later, with the fire)'), ('Pools', 'Mussels in tide pools (later, with the fire)'), ('Crabbing', 'Sand where crabs could run (later)'), ('Wood', 'Driftwood: some washes up daily'), ('Trunk', 'Fallen trunks: big timber, runs out'), ('Fibre', 'Vines for rope: back in two days'), ('Stone', 'Stone: never runs out')):
    d.ellipse((x0, y, x0 + 24, y + 24), fill=COL[k]); d.text((x0 + 12 - d.textlength(LET[k], font=ft) / 2, y + 3), LET[k], font=ft, fill=(20, 26, 26)); line(s, dx=36, gap=30)
line('How much and how often is only proposed.', fs, SOFT, 36)
line('A likely first visit (pink dots)', fb, gap=32)
line(f'{int(v[0]) // 60} min {int(v[0]) % 60:02d} s to find {v[3]} of {v[4]} things', gap=25); line(f'{int(v[1])} m on foot, {int(v[2])} s standing still', gap=30)
for i, l in enumerate(logs): line(f"{i + 1:>2}   {int(l[0]) // 60}:{int(l[0]) % 60:02d}   {' '.join(l[3:])}", fs, INK, 22)
y += 14; line('Running time between places', fb, gap=30); line('5.5 m/s, straight there, by foot', fs, SOFT, 26)
walks = {}
for r in rows:
    if r[0] == 'walk': a, b = ' '.join(r[3:]).split(' | '); walks[a, b] = walks[b, a] = (r[1], r[2])
for a, b in (('Landing beach', 'Meadow'), ('Landing beach', 'Jungle'), ('Landing beach', 'Rocky side'), ('Landing beach', 'Hill'), ('Landing beach', 'Cove'), ('Meadow', 'Store'), ('Jungle', 'Spring'), ('Spring', 'Store'), ('Jungle', 'Far side of the stream'), ('Far side of the stream', 'Cove'), ('Rocky side', 'Hill'), ('Rocky side', 'Point'), ('Point', 'Cove')):
    if (a, b) in walks: line(f'{a} - {b.lower()}: {float(walks[a, b][1]):.0f} s ({walks[a, b][0]} m)', font(16), gap=22)
im.save(out); print(im.size, y)
