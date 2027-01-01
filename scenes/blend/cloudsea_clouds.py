"""cloudsea cloud volume (CPU only):  bash tools/blender.sh blend/cloudsea_clouds.py
A tiling 3D block of cumulus deck, 2048 x 2048 m, 128 m tall, 512x512x32, with real sun light marched through it.
t4.bdl = atlas 8x4 of 512 slices (+1 texel border): r,g = height below the cloud surface /80 + .5, slice k,k+1   b,a = sunlight reaching slice k,k+1
t5.bdl = detail block 64^3 (8x8 atlas of 66): r,g = billow k,k+1   b,a = finer k,k+1
t6.bdl = map from above, 4 m/texel: r = nearness to rock at cloud height, g = tower shadow on the clouds, b = lee side"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cloudsea_lib import *; from bdl import *; import pickle
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT=ROOT+'/renders/cloudsea/'; LK=ROOT+'/looks/cloudsea/'; T0=time.time(); rng=np.random.default_rng(5)
def worley(nx,ny,nz,cx,cy,cz,seed,az=1.):   # periodic inverted cell noise, 1 at a cell centre. array (nz,ny,nx)
    r=np.random.default_rng(seed); J=r.random((cz,cy,cx,3)).astype(F32); out=np.empty((nz,ny,nx),F32); X=(np.arange(nx,dtype=F32)+.5)*cx/nx; Y=(np.arange(ny,dtype=F32)+.5)*cy/ny; ix=np.floor(X).astype(int); iy=np.floor(Y).astype(int); fx=X-ix; fy=Y-iy
    def sl(k):
        z=(k+.5)*cz/nz; iz=int(z); fz=z-iz; d=np.full((ny,nx),9,F32)
        for dz in(-1,0,1):
            for dy in(-1,0,1):
                yi=(iy+dy)%cy
                for dx in(-1,0,1):
                    j=J[(iz+dz)%cz][yi][:,(ix+dx)%cx]; d=np.minimum(d,(dx+j[...,0]-fx[None])**2+(dy+j[...,1]-fy[:,None])**2+((dz+j[...,2]-fz)*az)**2)
        out[k]=1-np.sqrt(d)
    with ThreadPoolExecutor(14) as ex: list(ex.map(sl,range(nz)))
    return np.clip(out,0,1)
def pfbm2(n,c0,o,seed,g=.5):   # periodic smooth 2D noise
    r=np.random.default_rng(seed); S=0;W=0;a=1.
    for k in range(o):
        c=c0*2**k; L=r.random((c,c)); x=(np.arange(n)+.5)*c/n; i=np.floor(x).astype(int); f=x-i; f=f*f*f*(f*(f*6-15)+10); A=L[i%c]; B=L[(i+1)%c]; R=A*(1-f[:,None])+B*f[:,None]; S=S+a*(R[:,i%c]*(1-f)+R[:,(i+1)%c]*f); W+=a; a*=g
    return (S/W).astype(F32)
N=512;NZ=32;HT=128.; vs=2048./N; vz=HT/NZ
# tops: heaps of overlapping domes in three sizes, taller where the slow noise says so
big=pfbm2(N,3,4,1); H=np.zeros((N,N),F32); gx=np.arange(N)*vs
for R0,n,hf in((135,46,.50),(74,300,.46),(40,1300,.44),(21,5200,.42),(11,14000,.40)):
    for _ in range(n):
        x,y=rng.random(2)*2048; b=big[int(y/vs)%N,int(x/vs)%N]; keep=sm(.36,.60,b)
        if rng.random()>.25+.75*keep: continue
        R=R0*(.65+.7*rng.random()); hh=R*hf*(.55+.8*keep); 
        k=int(R/vs)+1; ii=(np.arange(-k,k+1)+int(y/vs))%N; jj=(np.arange(-k,k+1)+int(x/vs))%N; dy=(np.arange(-k,k+1)*vs)[:,None]; dx=(np.arange(-k,k+1)*vs)[None]; dm=np.sqrt(np.clip(1-(dx*dx+dy*dy)/R**2,0,1))*hh
        old=H[np.ix_(ii,jj)]; base=old*(.80 if R0<135 else 0.); H[np.ix_(ii,jj)]=np.maximum(old,np.where(dm>0,base+dm,0))
print('tops',H.min(),H.max(),H.mean(),round(time.time()-T0,1),flush=True)
top=22+H*.62+(big-.5)*44; top=np.clip(top,8,118)
w1=worley(N,N,NZ,34,34,2,21); w2=worley(N,N,NZ,70,70,4,22); w3=worley(N,N,NZ,140,140,9,23); print('worley',round(time.time()-T0,1),flush=True)
y=((np.arange(NZ)+.5)*vz)[:,None,None].astype(F32); lump=(w1-.45)*26+(w2-.45)*17+(w3-.45)*10
SD=top[None]+lump-y; SD[-1]=np.minimum(SD[-1],-6); D=np.clip(SD/13.,0,1)
# sunlight: march toward the low sun through the tiled block, plus a softer wide march for scattered light
sh=np.array([-SUN[0]*0+SUN[0],SUN[2]]); L=0.; ext=.034; st=vz*.9; tau=np.zeros_like(D); 
def shift(A,dx,dy):   # periodic bilinear shift of a slice
    ix=math.floor(dx);fx=dx-ix;iy=math.floor(dy);fy=dy-iy; B=np.roll(A,(-iy,-ix),(0,1)); return (B*(1-fx)+np.roll(B,-1,1)*fx)*(1-fy)+(np.roll(B,-1,0)*(1-fx)+np.roll(np.roll(B,-1,0),-1,1)*fx)*fy
el=SUN[1]; Tau=np.zeros((NZ+1,N,N),F32)
for k in range(NZ-1,-1,-1):   # each layer: light came from the layer above, slid along the sun direction (4 sub steps)
    A=Tau[k+1]; sub=6; Ls=vz/el/sub
    for q in range(sub): dd=(D[k]*(1-(sub-q-.5)/sub*0) ); A=shift(A,SUN[0]/el*vz/sub/vs,SUN[2]/el*vz/sub/vs)+ (dd if q==sub-1 else shift(dd,SUN[0]/el*vz/sub/vs*(sub-1-q),SUN[2]/el*vz/sub/vs*(sub-1-q)))*Ls*ext
    Tau[k]=A
tau=Tau[:NZ]; light=.55*np.exp(-tau*.8)+.30*np.exp(-tau*.2)+.15*np.exp(-tau*.04); print('light',light.min(),light.max(),round(time.time()-T0,1),flush=True)
def atlas(chan,nc,nr,b=1):
    nz,ny,nx=chan[0].shape; out=np.zeros((nr*(ny+2*b),nc*(nx+2*b),4),F32)
    for k in range(nz):
        r,c=divmod(k,nc); s=[np.pad(x,b,mode='wrap') for x in(chan[0][k],chan[0][(k+1)%nz] if chan[2] else chan[0][min(k+1,nz-1)],chan[1][k],chan[1][(k+1)%nz] if chan[2] else chan[1][min(k+1,nz-1)])]; out[r*(ny+2*b):(r+1)*(ny+2*b),c*(nx+2*b):(c+1)*(nx+2*b)]=np.stack(s,-1)
    return out
save_mask(LK+'t4.bdl',atlas((np.clip(SD/80+.5,0,1),light,False),8,4))
n=64; a=worley(n,n,n,4,4,4,41)*.6+worley(n,n,n,8,8,8,42)*.28+worley(n,n,n,16,16,16,43)*.12; b=worley(n,n,n,10,10,10,44)*.6+worley(n,n,n,20,20,20,45)*.4
nm=lambda x:np.clip((x-np.percentile(x,1))/(np.percentile(x,99)-np.percentile(x,1)),0,1)
save_mask(LK+'t5.bdl',atlas((nm(a),nm(b),True),8,8))
# from above: x -1600..2448, z 0..4048 at 4 m
FT=pickle.load(open(OUT+'foot.pkl','rb')); n=1012; gx=np.arange(n)*4-1600.+2; gz=np.arange(n)*4+2.; X,Z=np.meshgrid(gx,gz); near=np.full((n,n),1e9,F32); shd=np.zeros((n,n),F32); lee=np.zeros((n,n),F32); hs=np.array([SUN[0],SUN[2]]); hs/=np.linalg.norm(hs); te=SUN[1]/math.hypot(SUN[0],SUN[2])
for ring,tp,dist in FT:
    c=ring.mean(0); ang=np.arctan2(ring[:,1]-c[1],ring[:,0]-c[0]); o=np.argsort(ang); rad=np.linalg.norm(ring-c,axis=1)[o]; ang=ang[o]
    dx,dz=X-c[0],Z-c[1]; rr=np.hypot(dx,dz); re=np.interp(np.arctan2(dz,dx),ang,rad,period=2*math.pi); near=np.minimum(near,rr-re*1.12)
    ln=(tp+92)/te; al=-(dx*hs[0]+dz*hs[1]); ac=np.abs(dx*hs[1]-dz*hs[0]); wd=rad.mean()*.95*np.clip(1-al/ln,0,1)**.62; sf=3+al*.022; shd=np.maximum(shd,sm(sf,-sf,ac-wd)*(al>-rad.mean()*.3)*sm(1.02,.86,al/ln)); lee=np.maximum(lee,np.exp(-(ac/(rad.mean()*1.2))**2)*np.clip(dx/80,0,1)*np.exp(-np.maximum(dx,0)/260))
save_mask(LK+'t6.bdl',np.stack([np.exp(-np.maximum(near,0)/38.),shd,lee,(near<0)*1.],-1))
save_png(OUT+'clouds.png',np.concatenate([np.concatenate([top/118,light[10]],1),np.concatenate([D[10],light[4]],1)],0)); save_png(OUT+'map.png',np.stack([np.exp(-np.maximum(near,0)/38.),shd,lee],-1)); print('done',round(time.time()-T0,1))
