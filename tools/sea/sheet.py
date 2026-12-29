"""Labels six pictures from shoot.js and puts them on one sheet. python3 sheet.py out.jpg "name=file.png" ..."""
import sys
from PIL import Image, ImageDraw, ImageFont
out, items = sys.argv[1], [a.split('=', 1) for a in sys.argv[2:]]
F = lambda s: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', s)
w, h = Image.open(items[0][1]).size; rows = (len(items) + 1) // 2; s = Image.new('RGB', (w * 2, h * rows + 60), (10, 44, 52)); d = ImageDraw.Draw(s)
d.text((16, 16), 'Preview drawn outside Unity: the land is the real generated ground. Palms, hut, raft, sea and light are stand-ins.', font=F(23), fill=(244, 238, 220))
for i, (n, f) in enumerate(items):
    x, y = i % 2 * w, 60 + i // 2 * h; s.paste(Image.open(f).convert('RGB'), (x, y)); d.text((x + 18, y + h - 46), n, font=F(26), fill=(255, 255, 255), stroke_width=3, stroke_fill=(8, 60, 70))
s.resize((1600, s.height * 1600 // s.width), Image.LANCZOS).save(out, quality=88)
