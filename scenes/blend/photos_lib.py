"""Shared numpy helpers for the four photo looks (stormy-lake, misty-peaks, autumn-valley, neon-city)."""
import numpy as np, os, sys
from bdl import *
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); W,H=3000,1920
TMP=os.path.join(ROOT,'renders','shots','photos_tmp'); os.makedirs(TMP,exist_ok=True)
lin=lambda c:np.maximum(c,0)**2.2
disp=lambda c:np.maximum(c,0)**(1/2.2)
lum=lambda c:c[...,0]*.299+c[...,1]*.587+c[...,2]*.114
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def lerp(a,b,m): m=m[...,None] if (np.ndim(a)>np.ndim(m) and np.ndim(m)>1) else m; return a+(b-a)*m
def resample(a,co,axis,sharp=1.):
    """Lanczos-3 along one axis at source coordinates co (pixel units); the filter widens with the local step so nothing aliases."""
    a=np.moveaxis(a,axis,0); n=a.shape[0]; st=np.maximum(np.abs(np.gradient(co)),1.)/sharp; k=int(np.ceil(3*st.max())); b=np.floor(co).astype(int); out=np.zeros((len(co),)+a.shape[1:],np.float32); ws=np.zeros(len(co))
    for i in range(-k+1,k+1):
        x=(b+i-co)/st; w=np.where(np.abs(x)<3,np.sinc(x)*np.sinc(x/3),0.); ws+=w; j=b+i; j=np.where(j<0,-j-1,j); j=np.where(j>=n,2*n-1-j,j); j=np.clip(j,0,n-1); out+=a[j]*w.astype(np.float32).reshape((-1,)+(1,)*(a.ndim-1))
    return np.moveaxis(out/ws.astype(np.float32).reshape((-1,)+(1,)*(a.ndim-1)),0,axis)
def fit(path,xc,yc):
    a=lin(load_image(path)[...,:3]); return disp(resample(resample(a,yc,0),xc,1)).astype(np.float32)
def blur(a,r,n=3):
    """n box passes, reflecting edges; r = radius px"""
    if r>=14 and min(a.shape[:2])>64:   # wide blurs at quarter size: same look, far quicker
        h,w=a.shape[:2]; q=a[:h//4*4,:w//4*4]; q=q.reshape(h//4,4,w//4,4,*a.shape[2:]).mean((1,3)); return resize(blur(q,r/4,n),h,w)
    r=int(max(1,round(r)))
    for _ in range(n):
        for ax in (0,1):
            p=[(0,0)]*a.ndim; p[ax]=(r+1,r); c=np.cumsum(np.pad(a,p,mode='symmetric'),ax,dtype=np.float64); m=a.shape[ax]
            a=((np.take(c,np.arange(2*r+1,2*r+1+m),ax)-np.take(c,np.arange(0,m),ax))/(2*r+1)).astype(np.float32)
    return a
def sharpen(a,r=1,k=.35):
    l=lum(a); d=np.clip(l-blur(l,r,2),-.06,.06); return np.clip(a+d[...,None]*k*2,0,1)
def poly(pts,soft=0,shape=None):
    """filled polygon in canvas px"""
    h,w=shape or (H,W); m=np.zeros((h,w),np.float32); P=np.array(pts,float); Q=np.roll(P,-1,0); xs=np.arange(w)+.5
    for y in range(max(0,int(P[:,1].min())),min(h,int(P[:,1].max())+1)):
        c=(P[:,1]<=y+.5)!=(Q[:,1]<=y+.5)
        if c.any():
            x=np.sort(P[c,0]+(y+.5-P[c,1])/(Q[c,1]-P[c,1])*(Q[c,0]-P[c,0]))
            for i in range(0,len(x)-1,2): m[y]=np.maximum(m[y],(np.clip(xs-x[i]+.5,0,1)*np.clip(x[i+1]-xs+.5,0,1)))
    return blur(m,soft) if soft else m
def dil(a,r):
    for ax in (0,1):
        left=r
        while left>0:
            s=1 if left==r else min(left,r-left); b=a.copy()
            for d in (-s,s):
                q=np.roll(b,d,ax); sl=[slice(None)]*2; sl[ax]=slice(0,s) if d>0 else slice(-s,None); q[tuple(sl)]=b[tuple(sl)]; a=np.maximum(a,q)
            left-=s
    return a
ero=lambda a,r:-dil(-a,r)
def guided(m,I,r,eps=1e-3):
    """edge-aware matte refinement against guide I (h,w)"""
    b=lambda x:blur(x,r,1); mi,mm=b(I),b(m); a=(b(I*m)-mi*mm)/(b(I*I)-mi*mi+eps); c=mm-a*mi; return np.clip(b(a)*I+b(c),0,1)
def inpaint(a,m,smooth=0):
    """fill where m is 0 from where it is 1, pulling from coarse levels (soft, good for sky, fog and calm water)"""
    lv=[(a*m[...,None],m)]
    while max(lv[-1][1].shape)>1:
        c,w=lv[-1]; h2,w2=(c.shape[0]+1)//2*2,(c.shape[1]+1)//2*2; c=np.pad(c,((0,h2-c.shape[0]),(0,w2-c.shape[1]),(0,0)),mode='edge'); w=np.pad(w,((0,h2-w.shape[0]),(0,w2-w.shape[1])),mode='edge')
        f=lambda x:(x[::2,::2]+x[1::2,::2]+x[::2,1::2]+x[1::2,1::2])*.25
        cc,ww=f(c),f(w); g=np.minimum(1,ww*4)/np.maximum(ww,1e-6); lv.append((cc*g[...,None],ww*g))
    r=np.broadcast_to((a*m[...,None]).sum((0,1))/max(m.sum(),1e-6),(1,1,a.shape[2])).astype(np.float32)
    for c,w in lv[::-1]:
        h,wd=w.shape; r=resize(r,h,wd); r=c+r*(1-np.minimum(w,1))[...,None]
    if smooth: s=blur(r,smooth); k=ss(1,.0,blur(m,smooth*.5))[...,None]; r=r*(1-k)+s*k
    return r
def resize(a,h,w):
    """bilinear"""
    y=np.clip((np.arange(h)+.5)*a.shape[0]/h-.5,0,a.shape[0]-1); x=np.clip((np.arange(w)+.5)*a.shape[1]/w-.5,0,a.shape[1]-1)
    y0=np.floor(y).astype(int); x0=np.floor(x).astype(int); y1=np.minimum(y0+1,a.shape[0]-1); x1=np.minimum(x0+1,a.shape[1]-1); fy=(y-y0).astype(np.float32); fx=(x-x0).astype(np.float32)
    if a.ndim==3: fy=fy[:,None,None]; fx=fx[None,:,None]
    else: fy=fy[:,None]; fx=fx[None,:]
    t=a[y0]*(1-fy)+a[y1]*fy; return (t[:,x0]*(1-fx)+t[:,x1]*fx).astype(np.float32)
def half(a): a=a[:a.shape[0]//2*2,:a.shape[1]//2*2]; return (a[::2,::2]+a[1::2,::2]+a[::2,1::2]+a[1::2,1::2])*.25
def rgba(c,m): return np.concatenate([c[...,:3],m[...,None]],-1)
def dith(a,k=1/255.): return a+(np.random.default_rng(3).random(a.shape,np.float32)+np.random.default_rng(4).random(a.shape,np.float32)-1)*k*.5
def show(name,a,box=None,s=1):
    if box: a=a[box[1]:box[3],box[0]:box[2]]
    save_png(os.path.join(TMP,name+'.png'),a[::s,::s])
def out(look): d=os.path.join(ROOT,'looks',look); os.makedirs(d,exist_ok=True); return lambda f:os.path.join(d,f)
C=lambda n,s,o:(np.arange(n)+.5)/s-.5+o   # straight mapping: canvas px -> source px
