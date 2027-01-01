# turns the renders into the live layers.  bake.py <render dir> <look dir> [preview.png]
import sys, os, json, numpy as np, bpy
from bdl import *
D,L=sys.argv[1],sys.argv[2]; rd=lambda g:multi(os.path.join(D,g+'.exr'))[0][...,:4]; ld=lambda g:rd(g)[...,:3]   # works for plain and multilayer files
import re
def multi(path):
    # depth and window ids from the multilayer file, through the compositor-free image API
    import OpenImageIO as oiio
    i=oiio.ImageInput.open(path); A=[]; n=[]; k=0
    while i.seek_subimage(k,0):
        s=i.spec(); A.append(np.asarray(i.read_image(k,0,0,s.nchannels,'float')).reshape(s.height,s.width,-1)); n+=[(s.getattribute('name') or '')+'|'+c for c in s.channelnames]; k+=1
    print(n); return np.concatenate(A,2),n
a,n=multi(os.path.join(D,'id.exr')); Z=a[...,[k for k,c in enumerate(n) if 'Depth' in c][0]]; wid=a[...,[k for k,c in enumerate(n) if 'wid' in c][0]]
H,W=Z.shape; k=W/3000; Z=np.where(Z>1e4,60000,Z).astype(np.float32)
Z0=Z; Zn=Z.copy()   # edge pixels that are part tower, part sky take the tower's distance, or the mist sum turns them black
for dy in(-1,0,1):
    for dx in(-1,0,1): Zn=np.minimum(Zn,np.roll(Z0,(dy,dx),(0,1)))
cov=np.clip(rd('base')[...,3],0,1); Z=np.where((Z0>5e4)&(cov>.02),Zn,Z0)
yy=(np.arange(H)+.5)/k; hgt=170-(yy[:,None]-830)/1700*Z   # height of what each pixel shows
mid=(170+np.clip(hgt,0,500))/2
den=(.55+.75*np.exp(-mid/110)); T=np.where(Z>5e4,0,np.exp(-np.maximum(Z-190,0)/880*den))[...,None].astype(np.float32)
def down(a,f): h,w=a.shape[0]//f*f,a.shape[1]//f*f; return a[:h,:w].reshape(h//f,f,w//f,f,-1).mean((1,3))
def blur(a,s):
    r=int(s*3)+1; g=np.exp(-.5*(np.arange(-r,r+1)/s)**2); g/=g.sum()
    for ax in(0,1):
        p=[(0,0)]*3; p[ax]=(r,r); b=np.pad(a,p,mode='edge'); n=a.shape[ax]+2*r+2*r; F=np.fft.rfft(b,n,axis=ax)*np.fft.rfft(g,n)[(slice(None),None,None) if ax==0 else (None,slice(None),None)]; b=np.fft.irfft(F,n,axis=ax); a=np.take(b,np.arange(2*r,2*r+a.shape[ax]),axis=ax)
    return a.astype(np.float32)
def up(a,h,w):
    y=np.clip((np.arange(h)+.5)*a.shape[0]/h-.5,0,a.shape[0]-1.001); x=np.clip((np.arange(w)+.5)*a.shape[1]/w-.5,0,a.shape[1]-1.001); i,j=y.astype(int),x.astype(int); fy,fx=(y-i)[:,None,None],(x-j)[None,:,None]
    return ((a[i][:,j]*(1-fx)+a[i][:,j+1]*fx)*(1-fy)+(a[i+1][:,j]*(1-fx)+a[i+1][:,j+1]*fx)*fy).astype(np.float32)
f=4 if W>2000 else 2
def fog(c,full=None):
    # light that travels through mist: dimmed with distance, and spread into a glow only in front of distant things
    c=np.minimum(c,40); d=down(c,f); q=k*3000/W/f*W/3000/k*k  # px per reference px after shrinking
    q=k/f; g=.45*blur(d,14*q)+.33*blur(d,50*q)+.30*blur(d,150*q); G=up(g,*c.shape[:2]); return G,g
tot=0; out={}
base,win,sig=ld('base'),ld('win'),ld('sign')
fogc=np.array([.024,.050,.070],np.float32)*.68
low=np.clip(1-hgt/330,0,1)[...,None]
for g,c in(('base',base),('win',win),('sign',sig)):
    G,s=fog(c); tot=tot+s*{'base':1,'win':1,'sign':1}[g]; out[g]=c*T+G*(1-T)*np.where(Z[...,None]>5e4,.0,cov[...,None])+G*.03
out['base']+=np.where(Z[...,None]>5e4,0,cov[...,None]*(1-T)*(fogc*(1+.5*low)))
save_hdr(L+'/t0.bdl',out['base']); save_hdr(L+'/t1.bdl',out['win']); save_hdr(L+'/t2.bdl',out['sign'])
wid=np.where((wid>0)&(Z<720),(128+np.round(wid*254)%127)/255.,0)
w=np.round(wid*255).astype(np.uint8); d=w.copy()
for dy,dx in((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,-1),(1,-1),(-1,1)): d=np.where(d==0,np.roll(w,(dy,dx),(0,1)),d)
d=np.where((d==0)|(cov<.98),np.round((1-cov)*127).astype(np.uint8),d); save_one(L+'/t3.bdl',d/255.); save_half(L+'/t4.bdl',Z0)
crop=json.load(open(D+'/crop.json'))
for g,t in(('fault','t5'),('screen','t6')):
    c=ld(g); x0,y0,x1,y1=[int(round(v*k)) for v in crop[g]]; print(g,c.shape,(y1-y0,x1-x0)); h,w_=c.shape[:2]; TT=T[y0:y0+h,x0:x0+w_]
    if TT.shape[:2]!=c.shape[:2]: c=c[:TT.shape[0],:TT.shape[1]]
    G,s=fog(c); yv=np.minimum(np.arange(h),np.arange(h)[::-1])/(60*k); xv=np.minimum(np.arange(w_),np.arange(w_)[::-1])/(60*k); e=np.clip(np.minimum(yv[:,None],xv[None]),0,1)[...,None]; save_hdr(L+f'/{t}.bdl',(c*TT+G*(1.05-TT))*e*e*(3-2*e)); out[g]=c
save_hdr(L+'/t7.bdl',tot if W>2000 else tot)
s=open(D+'/cam.hlsl').read(); s+=''.join('static const float4 %sC=float4(%s);\n'%(g.upper(),','.join('%d.'%v for v in crop[g])) for g in crop); open(L+'/cam.hlsl','w').write(s)
c=out['base']+out['win']+out['sign']; c=np.clip((c*(2.51*c+.03))/(c*(2.43*c+.59)+.14),0,1)**(1/2.2)
if len(sys.argv)>3: save_png(sys.argv[3],c)
for g in('base','win','sign'): print(g,out[g].mean(),np.percentile(out[g],[50,90,99]))
