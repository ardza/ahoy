#!/usr/bin/env python3
"""Mock-ups of the look at the raft's cargo, and of everything else that can be on screen at sea and ashore, with a check that nothing overlaps.
NOT Unity output; see mock.py.
    python3 tools/ui/mock_cargo.py OUTDIR"""
import sys, os, math, re
from PIL import Image
import icons
from mock import *
import mock
UNIT = {'big': 126, 'small': 104, 'pocket': 90}; PICTURE = .80; RISE = 36; INNER, OUTER = 168, 318; KIND = 118; FIRST, STEP = 36, 29
NEW = {}
SIZE = {m[0]: {'Pocket': 'pocket', 'Small': 'small'}.get(m[2], 'big') for m in re.findall(r'I\("(\w+)", "([^"]+)", ItemSize\.(\w+)', open(ROOT + '/Assets/Scripts/Core/Items.cs').read())}
NAME = {m[0]: m[1] for m in re.findall(r'I\("(\w+)", "([^"]+)", ItemSize', open(ROOT + '/Assets/Scripts/Core/Items.cs').read())}
SIZE.update(shovel='big'); NAME.update(shovel='Shovel', driftwood='Driftwood'); SIZE['driftwood'] = 'big'
# Where each lies, degrees clockwise from the top; what stands for it; what is in it, going round clockwise.
KINDS = {'Tools': (-36, 'hammer', ('hammer', 'saw', 'shovel', 'oar', 'lantern', 'spyglass', 'pot', 'docbag')), 'Weapons': (36, 'cutlass', ('cutlass', 'harpoon', 'keg')), 'Keepsakes': (108, 'portrait', ('pillow', 'portrait', 'bell', 'concertina', 'candlestick', 'hats', 'spoon')),
         'Food': (180, 'hardtack', ('water', 'hardtack', 'limes', 'rum')), 'Building': (-108, 'driftwood', ('driftwood', 'rope', 'sailcloth', 'tar', 'barrel', 'blanket'))}


def item(s, n, x, y, w, a=1.):
    n = {'cask': 'water'}.get(n, n)
    if 'item_' + n in RECT: return pic(s, 'item_' + n, x, y, w, a=a)
    im = NEW.setdefault(n, icons.ABOARD[n]().outline(2.0).image() if n in icons.ABOARD else None); im = res(im, w, w); s.blit(im, x - w / 2, y - w / 2, a=a)


def sign(n, w):
    """A kind's own sign: the shape of one of its things in plain cream, so it isn't taken for the thing itself."""
    im = spr('item_' + n) if 'item_' + n in RECT else icons.ABOARD[n]().outline(2.0).image(); a = np.asarray(im, float); lum = a[..., :3].mean(-1) / 255; ink = a[..., 3] / 255; solid = ndi.gaussian_filter(ink * (lum > .16), .8)
    v = np.clip((lum - .12) / .5, 0, 1) * .42 + .58; o = np.dstack([np.array(CREAM)[None, None] * v[..., None], np.clip(solid, 0, 1) * 255]); return res(Image.fromarray(o.clip(0, 255).astype('uint8'), 'RGBA'), w, w)


def places(kind, things):
    """The open kind's things on the outer ring, to both sides of its own direction, which stays free: there, nothing is chosen."""
    mid, _, all_ = KINDS[kind]; has = [(n, m) for n, m in things if n in all_]; has.sort(key=lambda q: all_.index(q[0])); left = len(has) // 2; out = []
    for i, (n, m) in enumerate(has): k = i - left; out.append((n, m, mid + (FIRST + k * STEP if k >= 0 else -FIRST + (k + 1) * STEP)))
    return out


def beyond(s, t, deg, r, half, cx, cy, size=30):
    """A name on the far side of its picture, so it never lies on a neighbour."""
    a = math.radians(deg); w = width(t, 'b', size) + 44; h = 52; dx, dy = math.sin(a), -math.cos(a); x, y = cx + dx * r, cy + dy * r
    if half is None: pass
    elif abs(dy) > .80: y += math.copysign(half + 8 + h / 2, dy)
    else: x += math.copysign(half + 8 + w / 2, dx)
    bar(s, 'pill', x - w / 2, y - h / 2, w, h); text(s, t, x, y, 'b', size, anchor='mm', shadow=False); return ('name', x - w / 2, y - h / 2, x + w / 2, y + h / 2)


def cargo(s, things, open_=None, chosen=None, gone=None):
    cx, cy = W / 2, H / 2 - RISE; at = lambda d, r: (cx + math.sin(math.radians(d)) * r, cy - math.cos(math.radians(d)) * r); pic(s, 'soft', cx, cy, 1400, 1400, a=.62, tint=(13, 8, 20)); boxes = []
    for k, (d, n, all_) in KINDS.items():
        any_ = any(t in all_ for t, _ in things); mine = k == open_; x, y = at(d, INNER); p = KIND * (1.12 if mine else 1); f = 1 if mine else .28 if open_ or not any_ else 1
        pic(s, 'slot', x, y, p, tint=AMBER if mine else (255, 255, 255), a=f); im = sign(n, p * .66); s.blit(im, x - im.width / 2, y - im.height / 2, a=f); boxes.append((k, x - p / 2, y - p / 2, x + p / 2, y + p / 2))
    if not open_: return boxes
    named_ = None
    for n, many, d in sorted(places(open_, things), key=lambda q: q[0] == chosen):
        mine = n == chosen; plate = UNIT[SIZE[n]]; p = plate * 1.17 if mine else plate; x, y = at(d, OUTER); f = .28 if n == gone else 1
        pic(s, 'slot', x, y, p, tint=AMBER if mine else (255, 255, 255), a=f); item(s, n, x, y, p * PICTURE, f); boxes.append((n, x - p / 2, y - p / 2, x + p / 2, y + p / 2))
        if many > 1: digits(s, many, x + p * .36, y + p * .30, p * .30, p * .375, p * .22)
        if mine: named_ = (NAME[n], d, OUTER, p / 2)
    if chosen is None: named_ = (open_, KINDS[open_][0], OUTER - 12, None) if abs(math.cos(math.radians(KINDS[open_][0]))) > .8 else (open_, KINDS[open_][0], INNER, KIND * .56)  # in the gap its things leave free
    boxes.append(beyond(s, *named_, cx, cy)); return boxes


def thumb(s, x, y, path, t, size=190):
    """The right stick, and where the thumb takes it."""
    pic(s, 'soft', x, y, size * 1.9, a=.75, tint=(13, 8, 20)); im = Image.new('RGBA', (size * 4, size * 4)); d = ImageDraw.Draw(im); c = size * 2; r = size * 1.6
    d.ellipse((c - r, c - r, c + r, c + r), outline=(*CREAM, 210), width=12); q = r * .35; d.ellipse((c - q, c - q, c + q, c + q), outline=(*CREAM, 110), width=6)
    pts = [(c + math.sin(math.radians(a)) * r * m, c - math.cos(math.radians(a)) * r * m) for a, m in path]; d.line(pts, fill=(*AMBER, 255), width=22, joint='curve'); e = pts[-1]; d.ellipse((e[0] - 34, e[1] - 34, e[0] + 34, e[1] + 34), fill=(*AMBER, 255)); d.ellipse((pts[0][0] - 16, pts[0][1] - 16, pts[0][0] + 16, pts[0][1] + 16), fill=(*CREAM, 255))
    im = im.resize((size, size), Image.LANCZOS); s.blit(im, x - size / 2, y - size / 2); text(s, t, x, y + size / 2 + 26, 'b', 28, anchor='mm')


NEED = 62
def needs(s, rise=0, water=True, food=True):
    x = W - L.Edge - NEED / 2; y = H - L.Edge - NEED / 2 - rise
    for on, n in ((water, 'item_water'), (food, 'item_hardtack')):
        if on: pic(s, 'soft', x, y, NEED * 1.7, a=.6, tint=(10, 22, 32)); pic(s, n, x, y, NEED); x -= NEED + 14


LINE = 'round trip 186 ms (+-24), buffer 140 ms, friend shown 233 ms behind, loss 12.5%, nothing heard'
def netinfo(s, t=LINE):
    f = 18; w = ImageFont.truetype(RES + 'Fonts/Nunito-ExtraBold.ttf', f).getlength(t); text(s, t, W - 8 - w, H - 36 + 32.4 - f * .75, 'b', f, (255, 255, 255)); return (W - 8 - w, H - 36 + 32.4 - f * 1.35, W - 8, H - 3)


def friend_note(s, t='Danny has left the game.'): w = width(t, 'b', 28) + 60; bar(s, 'pill', W / 2 - w / 2, H - 34 - 52, w, 52); text(s, t, W / 2, H - 60, 'b', 28, anchor='mm', shadow=False)


def check():
    """Every pair of things that can be up together outside the scramble, at its widest, in screen pixels."""
    e = L.Edge; hs = 2 * L.HandSlot + L.HandGap; wn = max(width(n, 'd', L.NameText) for n in NAME.values())
    mid = lambda y, h, w: (W / 2 - w / 2, H - y - h, W / 2 + w / 2, H - y)
    two = 2 * L.SubtitleText * 1.364 + 2 * L.SubtitlePadY; sw = L.SubtitlePortrait * .72 + 14 + L.SubtitleMaxWidth + L.SubtitlePadX; f = W / 2 - sw / 2 + L.SubtitlePortrait * .22; fy = H - L.SubtitleY - two / 2 - 6
    nw = width(LINE, 'b', 18) * 1.08; far = OUTER + 74
    box = {'hands': (e, H - e - L.BigSlot, e + hs, H - e), 'pockets': (e, H - e - L.PocketsY - L.PocketSlot - L.PocketRise, e + L.PocketsX + 3 * L.PocketSlot + 2 * L.PocketGap, H - e - L.PocketsY),
           'item name (was)': (e + hs + 20, H - e - L.HandSlot / 2 - 23, e + hs + 20 + wn, H - e - L.HandSlot / 2 + 23), 'item name (now)': (L.NameX, H - L.NameY - 23, L.NameX + wn, H - L.NameY + 23),
           'needs': (W - e - 2 * NEED - 14, H - e - NEED, W - e, H - e), 'netinfo': (W - 8 - nw, H - 36 + 32.4 - 24, W - 8, H - 36 + 32.4), 'speech, two lines': mid(L.SubtitleY, two, sw), 'speech, face': (f - 52, fy - 52, f + 52, fy + 52),
           'hint': mid(L.HintY, L.PromptHeight, 760), 'friend note (was)': mid(34, 52, 520), 'friend note (now)': mid(264, 52, 520), 'cargo': (W / 2 - far, H / 2 - RISE - far, W / 2 + far, H / 2 - RISE + far)}
    for k, b in box.items(): print(f'{k:22s}', *(f'{v:7.0f}' for v in b))
    ks = list(box)
    for i, a in enumerate(ks):
        for b in ks[i + 1:]:
            p, q = box[a], box[b]; ox, oy = min(p[2], q[2]) - max(p[0], q[0]), min(p[3], q[3]) - max(p[1], q[1])
            if ox > 0 and oy > 0 and 'was' not in a + b: print(f'OVERLAP {a} / {b}: {ox:.0f} x {oy:.0f}')


if __name__ == '__main__':
    check()
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); r = {}
    sea = clean(Image.open(ROOT + '/art/target/raft.jpg'), [(1165, 14, 1590, 156), (556, 806, 916, 874)]).crop((0, 30, 1520, 885)); shore = Image.open(ROOT + '/art/previews/island_beach.jpg')
    few = [(n, 1) for n in ('water', 'rope', 'oar', 'cutlass')]
    some = [(n, 1) for n in ('water', 'hardtack', 'limes', 'rope', 'hammer', 'lantern', 'spyglass', 'saw', 'oar', 'sailcloth', 'cutlass')] + [('driftwood', 3)]
    lots = [(n, 8 if n == 'driftwood' else 1) for k in KINDS.values() for n in k[2]]
    push = lambda d: [(d, i / 8) for i in range(9)]; roll = lambda a, b: [(a + (b - a) * i / 20, 1) for i in range(21)]
    def one(name, bg, th, *a, held=None, path=None, say=None, **k):
        s = Screen(bg); hands(s, *(held or ())); r[name] = s; bx = cargo(s, th, *a, **k)
        if path: thumb(s, 1700, 300, path, say)
        # a name may lie on nothing else in the open fan, nor on the hands or the signs; nothing may leave the screen
        solid = [b for b in bx if b[0] not in KINDS or b[0] == (a[0] if a else None)] + [('hands', 44, 888, 310, 1036), ('pockets', 44, 760, 323, 883), ('needs', 1738, 974, 1876, 1036)]
        for i, p in enumerate(solid):
            for q in solid[i + 1:]:
                ox, oy = min(p[3], q[3]) - max(p[1], q[1]), min(p[4], q[4]) - max(p[2], q[2])
                if ox > 4 and oy > 4: print('OVERLAP', name, p[0], q[0], round(ox), round(oy))
        for b in bx:
            if b[1] < 0 or b[2] < 0 or b[3] > W or b[4] > H - 56: print('OFF', name, b)
    if '--all' in sys.argv:
        for k, v in KINDS.items():
            for n in (None, *v[2]) if '--kinds' not in sys.argv else (None,): one(f'all_{k}_{n}', sea, lots, k, n)
        sys.exit()
    one('closed', sea, some, held=(None, None, None, ['spoon'])); needs(r['closed'])
    one('open', sea, some, 'Tools', held=(None, None, None, ['spoon']), path=push(-36), say='Push towards it')
    one('thing', sea, some, 'Tools', 'lantern', held=(None, None, None, ['spoon']), path=push(-36) + roll(-36, 29), say='Roll round to the thing, let go')
    one('lots_tools', sea, lots, 'Tools', 'shovel', path=push(-36) + roll(-36, -72), say='Or the other way round'); netinfo(r['lots_tools']); needs(r['lots_tools'])
    one('lots_keep', shore, lots, 'Keepsakes', 'candlestick', path=push(108) + roll(108, 173), say='Roll round to the thing, let go'); needs(r['lots_keep'])
    one('food', shore, some, 'Food', 'water', path=push(180) + roll(180, 144), say='Down is always food')
    one('few', shore, few, 'Tools', 'oar', held=(None, None, None, ['spoon']))
    one('few_closed', shore, few)
    s = Screen(sea); hands(s, None, None, 'portrait', ['limes', 'spyglass', 'spoon']); named(s, 'Portrait of the captain'); needs(s); netinfo(s); subtitle(s, *SAY[1]); r['hud_sea'] = s
    s = Screen(shore); hands(s, 'hammer', 'rope', None, ['limes']); named(s, 'Hammer and nails'); needs(s); hint(s, 'Tab', "What's aboard"); r['hud_shore'] = s
    s = Screen(sea); hands(s, 'saw', None, None, ['spoon']); needs(s); netinfo(s); friend_note(s); r['hud_note'] = s
    for k, v in r.items(): v.image().save(f'{out}/{k}.png')
