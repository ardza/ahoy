#!/usr/bin/env python3
"""Bakes the tiling detail the island's ground shader reads. Needs numpy and pillow.
Usage: bake_ground_textures.py [output folder]. Unity ignores this folder because its name ends in ~.
ground_sand: RG slope of lumps and grains, B slope across wind ripples, A tone. ground_turf and ground_rock: RG slope, B height, A tone."""
import os,sys
import numpy as np
from PIL import Image,ImageDraw
OUT=sys.argv[1] if len(sys.argv)>1 else os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Shaders/Resources/Look')
N=1024
rng=np.random.default_rng(11)
fx=np.fft.fftfreq(N)*N;KX,KY=np.meshgrid(fx,fx);K=np.hypot(KX,KY);K[0,0]=1
Y,X=np.mgrid[0:N,0:N].astype(float)
def noise(spec):
    f=np.fft.fft2(rng.normal(size=(N,N)))*spec;f[0,0]=0;a=np.real(np.fft.ifft2(f));return a/a.std()
def band(lo,hi,p=1.):return noise(np.where((K>=lo)&(K<=hi),K**-p,0))
def blur(a,s):return np.real(np.fft.ifft2(np.fft.fft2(a)*np.exp(-2*(np.pi*s/N)**2*K**2)))
def nrm(a,lo=.5,hi=99.5):
    p,q=np.percentile(a,[lo,hi]);return np.clip((a-p)/(q-p),0,1)
def slope(h):return (np.roll(h,-1,1)-np.roll(h,1,1))/2,(np.roll(h,-1,0)-np.roll(h,1,0))/2
def enc(s,top):return .5+.5*np.clip(s/top,-1,1)
def warp(a,u,v):
    x0=np.floor(u).astype(int);y0=np.floor(v).astype(int);tx=u-x0;ty=v-y0;g=lambda y,x:a[y%N,x%N]
    return (g(y0,x0)*(1-tx)+g(y0,x0+1)*tx)*(1-ty)+(g(y0+1,x0)*(1-tx)+g(y0+1,x0+1)*tx)*ty
def save(name,*ch):
    Image.fromarray(np.stack([np.clip(c*255+.5,0,255).astype(np.uint8) for c in ch],-1),'RGBA').save(f'{OUT}/{name}.png',optimize=True);print(name)

# --- sand, 2.6 m across. Soft lumps where it was trodden and dried, then grains; a few darker and lighter grains and crumbs of shell.
lump=band(3,14,1.2)*1.0+band(14,60,1.3)*.42
grain=blur(rng.normal(size=(N,N)),.9);grain/=grain.std()
h=lump*5.+grain*.42
sx,sy=slope(h);top=np.percentile(np.hypot(sx,sy),99.5)
# ripples: noise kept to one wavelength and nearly one direction forks and ends by itself, as blown sand does
ph=np.arctan2(np.abs(KX),np.abs(KY))
rip=noise(np.exp(-((K-19)/3.2)**2)*np.exp(-(ph/.30)**2))
rip=np.tanh(rip*.9)+.25*np.tanh(rip*2.)**2             # crests sharper than troughs
_,ry=slope(rip);
tone=.5+.10*band(2,9,1.)+.055*grain+.03*lump
speck=np.zeros((N,N));im=Image.new('L',(N,N),0);d=ImageDraw.Draw(im)
for k in range(2600):
    x,y=rng.integers(0,N,2);r=rng.choice([1,1,1,2,2,3]);v=int(rng.choice([60,90,200,235]))
    a=rng.random()*3.14;dx,dy=np.cos(a)*r,np.sin(a)*r
    for ox in(-N,0,N):
        for oy in(-N,0,N):
            if -8<x+ox<N+8 and -8<y+oy<N+8:d.ellipse([x+ox-r*.8-abs(dx)*.4,y+oy-r*.8-abs(dy)*.4,x+ox+r*.8+abs(dx)*.4,y+oy+r*.8+abs(dy)*.4],fill=v)
sp=np.asarray(im,float)/255;sp=blur(sp,.6);w=np.clip(sp*2,0,1)*.6;tone=np.clip(tone,0,1)*(1-w)+sp*w
save('ground_sand',enc(sx,top),enc(sy,top),enc(ry,np.percentile(np.abs(ry),99.5)),tone)

# --- turf, 2.4 m across, from above: tufts of short broad blades lying different ways, drawn from the bottom up
def blades(n,seedlen):
    z=np.zeros((N,N));t=np.zeros((N,N));lay=band(2,7,1.)*1.5;hue=band(2,10,.8);S=2;im=Image.new('RGB',(N,N),(0,0,0))
    H=Image.new('L',(N,N),30);T=Image.new('L',(N,N),90);dh=ImageDraw.Draw(H);dt=ImageDraw.Draw(T)
    for k in range(n):
        q=k/n;x,y=rng.random(2)*N;ix,iy=int(x),int(y);a=lay[iy,ix]*1.3+rng.normal()*.75;L=seedlen*(.55+.75*rng.random())
        w=L*(.10+.05*rng.random());b=a+rng.normal()*.35;c,s=np.cos(a),np.sin(a);mx,my=x+c*L*.55,y+s*L*.55;ex,ey=mx+np.cos(b)*L*.5,my+np.sin(b)*L*.5
        v=int(np.clip(45+190*q+rng.normal()*14,0,255));tv=int(np.clip(128+26*hue[iy,ix]+rng.normal()*26,0,255))
        for ox in(-N,0,N):
            for oy in(-N,0,N):
                if not(-60<x+ox<N+60 and -60<y+oy<N+60):continue
                P=[(x+ox-s*w*.6,y+oy+c*w*.6),(mx+ox-s*w,my+oy+c*w),(ex+ox,ey+oy),(mx+ox+s*w,my+oy-c*w),(x+ox+s*w*.6,y+oy-c*w*.6)]
                dh.polygon(P,fill=v);dt.polygon(P,fill=tv);dh.line([(x+ox,y+oy),(mx+ox,my+oy),(ex+ox,ey+oy)],fill=max(0,v-22),width=1)
    return np.asarray(H,float)/255,np.asarray(T,float)/255
H,T=blades(24000,27);h=blur(H,1.0);sx,sy=slope(blur(H,1.5)*22+band(2,8,1.)*3);top=np.percentile(np.hypot(sx,sy),98.5)
save('ground_turf',enc(sx,top),enc(sy,top),nrm(h,1,99.5),blur(T,.7))

# --- rock, 4 m across: flat faces that meet in worn edges, a few cracks, fine pitting
def facets(cells,tilt):
    c=N/cells;P=rng.random((cells,cells,2));G=rng.normal(size=(cells,cells,2))*tilt;O=rng.normal(size=(cells,cells))*.55;best=np.full((N,N),-1e9);sec=best.copy()
    u=X+band(2,9,1.2)*9;v=Y+band(2,9,1.2)*9;gx=np.floor(u/c).astype(int);gy=np.floor(v/c).astype(int)
    for oy in(-2,-1,0,1,2):
        for ox in(-2,-1,0,1,2):
            i,j=(gy+oy)%cells,(gx+ox)%cells;dx=u/c-(gx+ox+P[i,j,0]);dy=v/c-(gy+oy+P[i,j,1])
            z=O[i,j]+G[i,j,0]*dx+G[i,j,1]*dy-(dx*dx+dy*dy)*.80
            n=np.maximum(best,z);sec=np.where(z>best,best,np.maximum(sec,z));best=n
    return best*c,(best-sec)
# faces standing out less faces cut in: ridges as well as creases, so it reads as broken stone and not as cobbles
a=facets(5,.75)[0]-.85*facets(6,.75)[0];b=facets(13,.6)[0]-.8*facets(15,.6)[0]
crack=np.clip(1-np.abs(band(2,20,1.5))/.035,0,1)*np.clip(band(1,5,1.)+.1,0,1)
h=blur(a,1.5)*.9+blur(b,1.1)*.5+band(30,220,.7)*.6-blur(crack,1.)*7
sx,sy=slope(h);top=np.percentile(np.hypot(sx,sy),99)
cav=nrm(blur(h,2)-blur(h,22),.5,99.5)
tone=np.clip(.5+.13*band(2,10,1.)+.07*band(40,300,.4)+.10*(cav-.5)-.25*blur(crack,1.2),0,1)
save('ground_rock',enc(sx,top),enc(sy,top),cav,tone)
