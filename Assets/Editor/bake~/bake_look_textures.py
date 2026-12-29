#!/usr/bin/env python3
"""Bakes the tiling noise textures the sea, sky, foam and spray shaders read. Needs numpy and pillow.
Usage: bake_look_textures.py [output folder]. Unity ignores this folder because its name ends in ~."""
import os,sys
import numpy as np
from PIL import Image
OUT=sys.argv[1] if len(sys.argv)>1 else os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Shaders/Resources/Look')
N=512
rng=np.random.default_rng(7)
fx=np.fft.fftfreq(N)*N;KX,KY=np.meshgrid(fx,fx);K=np.hypot(KX,KY);K[0,0]=1
def field(spec):
    f=np.fft.fft2(rng.normal(size=(N,N)))*spec;f[0,0]=0;return f
def real(f):return np.real(np.fft.ifft2(f))
def nrm(a,lo=.5,hi=99.5):
    p,q=np.percentile(a,[lo,hi]);return np.clip((a-p)/(q-p),0,1)
def wrap(a,u,v):
    """bilinear, tiling. u,v in pixels"""
    x0=np.floor(u).astype(int);y0=np.floor(v).astype(int);tx=u-x0;ty=v-y0
    g=lambda y,x:a[y%N,x%N]
    return (g(y0,x0)*(1-tx)+g(y0,x0+1)*tx)*(1-ty)+(g(y0+1,x0)*(1-tx)+g(y0+1,x0+1)*tx)*ty
Y,X=np.mgrid[0:N,0:N].astype(float)
def fbm(p,kmin=1,kmax=200):return real(field(np.where((K>=kmin)&(K<=kmax),K**-p,0)))
def worley(cells):
    """F1 and F2-F1 in units of a cell, tiling"""
    c=N/cells;pts=(rng.random((cells,cells,2)))
    d=np.full((9*1,N,N),9.);gx=np.floor(X/c).astype(int);gy=np.floor(Y/c).astype(int);i=0
    for oy in(-1,0,1):
        for ox in(-1,0,1):
            p=pts[(gy+oy)%cells,(gx+ox)%cells]
            d[i]=np.hypot((gx+ox+p[...,0])-X/c,(gy+oy+p[...,1])-Y/c);i+=1
    d.sort(axis=0);return d[0],d[1]-d[0]
def save(name,*ch):
    a=np.stack([np.clip(c*255+.5,0,255).astype(np.uint8) for c in ch],-1)
    Image.fromarray(a,'RGBA' if len(ch)==4 else 'RGB').save(f'{OUT}/{name}.png',optimize=True);print(name,a.shape)

# --- water: smooth rounded wind waves with a direction, lightly pinched. No fine noise: the look is painted, not photographic. RG slope, B height, A crest
th=np.arctan2(KY,KX);spread=.25+.75*np.cos(th)**2
f=field(np.exp(-(3.2/K)**4)*K**-2.0*spread*np.exp(-(K/17.)**2))
amp=1/np.std(real(f))*2.0
dx=-np.imag(np.fft.ifft2(f*KX/K))*amp;dy=-np.imag(np.fft.ifft2(f*KY/K))*amp
h=real(f)*amp;lam=1.6
u,v=X.copy(),Y.copy()
for _ in range(12):u,v=X-lam*wrap(dx,u,v),Y-lam*wrap(dy,u,v)
h=wrap(h,u,v)
sx=(np.roll(h,-1,1)-np.roll(h,1,1))/2;sy=(np.roll(h,-1,0)-np.roll(h,1,0))/2
s=np.percentile(np.hypot(sx,sy),99.3);J=np.hypot(sx,sy)
lap=-(np.roll(h,1,0)+np.roll(h,-1,0)+np.roll(h,1,1)+np.roll(h,-1,1)-4*h)
save('water',.5+.5*np.clip(sx/s,-1,1),.5+.5*np.clip(sy/s,-1,1),nrm(h),nrm(lap,40,99.7))

# --- foam: R ribbons (smooth thin curved lines, as a ramp the shader thresholds), G soft suds, B soft breakup, A second finer ribbon set
w1,w2=fbm(2.0,1,11),fbm(2.0,1,11);k=17/np.std(w1);w1*=k;w2*=k
def ribbon(c,width):
    f1,e=worley(c);e=wrap(e,X+w1,Y+w2)
    F=np.fft.fft2(e);e=np.real(np.fft.ifft2(F*np.exp(-(fx[:,None]**2+fx**2)/(2*62.**2))));return np.clip(1-e/width,0,1)
br=nrm(fbm(2.2,2,24))
suds=nrm(fbm(2.0,3,60)+.0*X)
save('foam',ribbon(5,.62),suds,br,ribbon(11,.62))

# --- cloud: R billow base, G cauliflower detail, B wispy, A unfiltered random
def wfbm(c,o=3):
    s=0;a=1;t=0
    for i in range(o):s=s+a*(1-np.clip(worley(c*2**i)[0],0,1));t+=a;a*=.5
    return s/t
base=nrm(fbm(2.1,1,40));cau=nrm(wfbm(7,2));wis=fbm(2.1,2,60)
wis=nrm(wrap(wis,X+30*fbm(2,1,8)/np.std(fbm(2,1,8)),Y+w1*2))
save('cloud',nrm(.62*base+.38*nrm(wfbm(4,3))),cau,wis,rng.random((N,N)))

# --- puff: 4x4 atlas of spray and dust puffs. RG normal, B density, A finer density for erosion
S=N//4;out=np.zeros((4,N,N));yy,xx=np.mgrid[0:S,0:S];px=(xx+.5)/S*2-1;py=(yy+.5)/S*2-1
for j in range(4):
    for i in range(4):
        H=np.zeros((S,S))
        for b in range(26):
            r=rng.uniform(.12,.34);a=rng.uniform(0,2*np.pi);q=(1-r-.1)*np.sqrt(rng.random())*.86
            cx,cy=q*np.cos(a),q*np.sin(a);hh=np.sqrt(np.clip(r*r-(px-cx)**2-(py-cy)**2,0,None))+.25*(1-q)
            H=np.maximum(H,np.where((px-cx)**2+(py-cy)**2<r*r,hh,0))
        o=(slice(j*S,j*S+S),slice(i*S,i*S+S))
        n1=wis[rng.integers(0,N-S):,:][:S,:S];n2=cau[:, rng.integers(0,N-S):][:S,:S]
        F=np.fft.fft2(H);g=np.exp(-(np.fft.fftfreq(S)[:,None]**2+np.fft.fftfreq(S)**2)*2*np.pi**2*6.5**2);H=np.real(np.fft.ifft2(F*g))
        gx=-(np.roll(H,-1,1)-np.roll(H,1,1))*S/4;gy=(np.roll(H,-1,0)-np.roll(H,1,0))*S/4
        nz=1/np.sqrt(1+gx*gx+gy*gy);edge=np.clip((1-np.hypot(px,py))*4,0,1)
        out[0][o]=.5+.5*gx*nz;out[1][o]=.5+.5*gy*nz
        d=np.clip(H*2.0,0,1)**1.5*edge;out[2][o]=d;out[3][o]=np.clip(d*1.1-(1-d)*(1-n1)*.45,0,1)
save('puff',*out)
