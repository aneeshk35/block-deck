# renders -> live layers.  bake.py <render dir> <look dir>
import sys, os, numpy as np
from bdl import *
D,L=[os.path.abspath(a) for a in sys.argv[1:3]]; os.makedirs(L,exist_ok=True)
import OpenImageIO as oiio
def multi(path):
    i=oiio.ImageInput.open(path); A=[]; n=[]; k=0
    while i.seek_subimage(k,0): s=i.spec(); A.append(np.asarray(i.read_image(k,0,0,s.nchannels,'float')).reshape(s.height,s.width,-1)); n+=[(s.getattribute('name') or '')+'|'+c for c in s.channelnames]; k+=1
    return np.concatenate(A,2),n
rd=lambda g:multi(D+'/'+g+'.exr')[0][...,:4]
a,n=multi(D+'/id.exr'); Z=a[...,[k for k,c in enumerate(n) if 'Depth' in c or c.endswith('.Z')][0]]; wid=a[...,[k for k,c in enumerate(n) if 'wid' in c][0]]; H,W=Z.shape; k=W/3000; sky=Z>8.5e4; Z=np.where(sky,60000,np.minimum(Z,59000)).astype(np.float32)
base=rd('base'); cov=np.clip(base[...,3],0,1); Zn=Z.copy()
for dy in(-1,0,1):
    for dx in(-1,0,1): Zn=np.minimum(Zn,np.roll(Z,(dy,dx),(0,1)))
Zf=np.where(sky&(cov>.02),Zn,Z)
def blur(a,s):
    r=int(s*3)+1; g=np.exp(-.5*(np.arange(-r,r+1)/s)**2); g/=g.sum()
    for ax in(0,1):
        p=[(0,0)]*3; p[ax]=(r,r); b=np.pad(a,p,mode='edge'); m=b.shape[ax]+2*r; F=np.fft.rfft(b,m,axis=ax)*np.fft.rfft(g,m)[(slice(None),None,None) if ax==0 else (None,slice(None),None)]; a=np.take(np.fft.irfft(F,m,axis=ax),np.arange(2*r,2*r+a.shape[ax]),axis=ax)
    return a.astype(np.float32)
def down(a,f): h,w=a.shape[0]//f*f,a.shape[1]//f*f; return a[:h,:w].reshape(h//f,f,w//f,f,-1).mean((1,3))
def up(a,h,w):
    y=np.clip((np.arange(h)+.5)*a.shape[0]/h-.5,0,a.shape[0]-1.001); x=np.clip((np.arange(w)+.5)*a.shape[1]/w-.5,0,a.shape[1]-1.001); i,j=y.astype(int),x.astype(int); fy,fx=(y-i)[:,None,None],(x-j)[None,:,None]; return ((a[i][:,j]*(1-fx)+a[i][:,j+1]*fx)*(1-fy)+(a[i+1][:,j]*(1-fx)+a[i+1][:,j+1]*fx)*fy).astype(np.float32)
yy=(np.arange(H)+.5)/k; xx=(np.arange(W)+.5)/k; hgt=340-(yy[:,None]-860)/1900*Zf; mid=(340+np.clip(hgt,0,560))/2; T=np.exp(-np.maximum(Zf-250,0)/15500*(.55+.9*np.exp(-np.maximum(mid-120,0)/160)))[...,None].astype(np.float32)
# the haze takes the colour of the low sky behind it
yaw=np.radians(217.); cx=np.array([np.cos(yaw),-np.sin(yaw)]); cz=np.array([np.sin(yaw),np.cos(yaw)]); dx=(xx-1500)/1900; dd=cx[None]*dx[:,None]+cz[None]; dd/=np.linalg.norm(dd,axis=1,keepdims=True); we=np.maximum(dd[:,0]*-.92+dd[:,1]*-.38,0)
hz=(np.array([.026,.060,.128])[None]+np.array([.30,.135,.045])[None]*(we**3*.30)[:,None])*.80+np.array([.015,.012,.012])[None]; hz=hz[None].astype(np.float32)
f=4 if W>2000 else 2; q=k/f; tot=0
def layer(g,add=0):
    global tot
    c=np.minimum(rd(g)[...,:3],30)
    if g=='street' and W==3000: c[1025:1530,1282:1286]*=.12; c[1345:1521,1668:1683]*=.35      # two slivers of wall seen edge-on mirror the avenue and the square so brightly that they read as stray lines
    s=.42*blur(down(np.minimum(c,6),f),9*q)+.33*blur(down(np.minimum(c,6),f),34*q)+.25*blur(down(np.minimum(c,6),f),120*q); tot=tot+s; G=up(s,H,W); A=cov[...,None]; o=c*T+G*(1-T)*1.0*A+G*.035+add*(1-T)*A; print(g,o.mean(),np.percentile(o,[50,90,99,99.9])); return o
b=layer('base',hz); save_hdr(L+'/t0.bdl',b); w=layer('win'); save_hdr(L+'/t1.bdl',w); fl=layer('flood'); save_hdr(L+'/t2.bdl',fl); st=layer('street'); save_hdr(L+'/t5.bdl',st)
c=np.zeros(Z.shape,np.uint8); win=(wid>0)&(wid<1.01)&(Z<4500); c=np.where(win,104+np.round(wid*255).astype(int)%152,0).astype(np.uint8); d=c.copy()
for dy,dx in((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,-1),(1,-1),(-1,1)): d=np.where(d==0,np.roll(c,(dy,dx),(0,1)),d)
d=np.where((d==0)|(cov<.98),np.round((1-cov)*100).astype(np.uint8),d); d=np.where((wid>2.5)&(cov>.98),101,d); wt=(wid>1.5)&(wid<2.5)&(cov>.98); w1=wt.copy()
for dy in range(-2,3):
    for dx_ in range(-2,3): w1&=np.roll(wt,(dy,dx_),(0,1))
d=np.where(wt,103,d); d=np.where(w1,102,d); save_one(L+'/t3.bdl',d/255.); save_half(L+'/t4.bdl',Z); save_hdr(L+'/t6.bdl',tot)
# red lamps that are really seen
s=open(D+'/cam.hlsl').read(); B=np.load(D+'/beac.npy'); CP=np.array([322,1100,340.]); r=B[:,:3]-CP; bx=r[:,0]*cx[0]+r[:,1]*cx[1]; bz=r[:,0]*cz[0]+r[:,1]*cz[1]; px=1500+1900*bx/bz; py=860-1900*r[:,2]/bz; keep=[]
for i in np.argsort(-B[:,3]):
    if bz[i]<100 or not(0<px[i]<3000) or not(430<py[i]<1520 or px[i]<1080): continue
    y,x=int(np.clip((py[i]-2)*k,0,H-1)),int(np.clip(px[i]*k,0,W-1))
    if Z[y,x]<bz[i]-12: continue
    if any(abs(px[i]-px[j])<16 and abs(py[i]-py[j])<22 for j in keep): continue
    keep.append(i)
    if len(keep)==24: break
print('red lamps',len(keep)); s+='#define NB %d\nstatic const float3 BC[NB]={%s};\n'%(len(keep),','.join('float3(%.1f,%.1f,%.1f)'%tuple(B[i,:3]+[0,0,1.5]) for i in sorted(keep,key=lambda i:px[i]))); open(L+'/cam.hlsl','w').write(s)
import shutil; shutil.copy(D+'/ter.bdl',L+'/t7.bdl')
