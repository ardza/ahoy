from PIL import Image,ImageDraw,ImageFont;import glob
fp='l.ttf'
B=ImageFont.truetype(fp,104);S=ImageFont.truetype(fp,42)
def lab(src,dst,L,n):
    y=756 if 'cast' in src else 24
    im=Image.open(src).convert('RGB');d=ImageDraw.Draw(im);w=int(d.textlength(n,S));x=im.width-(w+170)
    d.rounded_rectangle((x,y,im.width-24,y+120),22,fill='#160f1c');d.rounded_rectangle((x,y,x+116,y+120),22,fill='#ffd35c')
    d.text((x+58,y+60),L,font=B,fill='#160f1c',anchor='mm');d.text((x+134,y+60),n,font=S,fill='#fff',anchor='lm');im.save(dst,quality=88)
N={'A':'Animated film','B':'Ink and colour','C':'Comic print'}
for k in N:
    for s in('ship','raft','cast'):lab(f'F-{k}-{s}-1.png',f'site/{k.lower()}-{s}-1.jpg',k,N[k])
lab('F-A-cast-1.png','site/crew-d.jpg','D','Big shapes');lab('F-A-cast-2.png','site/crew-e.jpg','E','Long and lanky')
lab('F-A-raft-1.png','site/cam-f.jpg','F','Third person');lab('F-A-fp-1.png','site/cam-g.jpg','G','First person')
