# Manhattan Night.  city.py <out dir> <width> <spp> <groups: base,street,win,flood,id>   (id last)
# Real massing from the 2014 city survey (data/nyc_work/city.npz, see geo.py) + later towers (towers.py) + invented facades, roofs, lamps, far shores.
import bpy, sys, os, math, numpy as np, time
from bdl import *
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); import nodes as nd; from nodes import V; import towers as T
OUT,W,SPP,GR=os.path.abspath(sys.argv[1]),int(sys.argv[2]),int(sys.argv[3]),sys.argv[4].split(','); os.makedirs(OUT,exist_ok=True); rng=np.random.default_rng(7); T0=time.time()
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
CAM=np.array([322.,1100.,340.]); YAW=math.radians(217.); F,PCX,PCY=1900.,1500.,860.; CX=np.array([math.cos(YAW),-math.sin(YAW)]); CZ=np.array([math.sin(YAW),math.cos(YAW)])
def cs(x,y): dx,dy=x-CAM[0],y-CAM[1]; return dx*CX[0]+dy*CX[1],dx*CZ[0]+dy*CZ[1]
A=math.radians(29.); ca,sa=math.cos(A),math.sin(A)
def grid(x,y): return x*ca-y*sa,x*sa+y*ca
def ungrid(a,b): return a*ca+b*sa,-a*sa+b*ca
d=dict(np.load('data/nyc_work/city.npz')); pl=np.load('data/nyc_work/plan.npz'); occ=pl['occ'].astype(np.float32); PX,PY,PS=-3400.,-5600.,4.
def gblur(a,s):
    r=int(s*3)+1; g=np.exp(-.5*(np.arange(-r,r+1)/s)**2); g/=g.sum()
    for ax in(0,1):
        n=a.shape[ax]+2*r; G=np.fft.rfft(g,n); f=np.fft.rfft(a,n,axis=ax); f=f*(G[:,None] if ax==0 else G[None]); a=np.take(np.fft.irfft(f,n,axis=ax),np.arange(r,r+a.shape[ax]),axis=ax)
    return a.astype(np.float32)
# ---------------------------------------------------------------- terrain, 32 m grid, shared with the live shader
TS=32.; TW,TH=224,264
num=np.zeros((TH,TW),np.float32); den=num.copy(); bz0=d['z0'].copy(); bi=((d['cy']-PY)/TS).astype(int); bj=((d['cx']-PX)/TS).astype(int); ok=(bi>=0)&(bj>=0)&(bi<TH)&(bj<TW)&(d['z1']-d['z0']>8); np.add.at(num,(bi[ok],bj[ok]),np.clip(bz0[ok],1.5,60)); np.add.at(den,(bi[ok],bj[ok]),1.)
ter=(gblur(num,2.2)+2.*1e-3)/(gblur(den,2.2)+1e-3)
def bil(a,x,y,s): 
    fx=np.clip((x-PX)/s-.5,0,a.shape[1]-1.001); fy=np.clip((y-PY)/s-.5,0,a.shape[0]-1.001); i,j=fy.astype(int),fx.astype(int); u,v=fx-j,fy-i
    return (a[i,j]*(1-u)+a[i,j+1]*u)*(1-v)+(a[i+1,j]*(1-u)+a[i+1,j+1]*u)*v
tz=lambda x,y: bil(ter,np.asarray(x,float),np.asarray(y,float),TS)
save_half(OUT+'/ter.bdl',ter)
land=gblur(occ,14.)>.075; gy_,gx_=np.mgrid[0:occ.shape[0],0:occ.shape[1]]; ga_,gb_=grid(PX+gx_*PS,PY+gy_*PS); land|=(ga_>-1690)&(ga_<900)&(gb_>-1500)     # 4 m cells, smooth shore about a block beyond the last house
print('terrain',ter.min(),ter.max())
# ---------------------------------------------------------------- buildings: what is seen, and what each is like
h=d['z1']-d['z0']; NB=len(h); kill=np.zeros(NB,bool)
for x,y,r in T.kill: kill|=(d['cx']-x)**2+(d['cy']-y)**2<r*r
X,Z=cs(d['cx'],d['cy']); vis=(Z>40)&(np.abs(X)<Z*(1500/F)+260+.05*Z)&~kill&(h>2.5); print('buildings kept',vis.sum())
R=lambda k:np.random.default_rng(100+k).random(NB)
r0,r1,r2,r3,r4=R(0),R(1),R(2),R(3),R(4); ga,gb=grid(d['cx'],d['cy']); mid=(gb>-150)&(ga>-1700); down=d['cy']<-3300; nyc=mid|down
typ=np.where(h<28,np.where(r0<.72,0,1),np.where(h<75,np.where(r0<.42,1,np.where(r0<.66,0,np.where(r0<.85,2,3))),np.where(h<130,np.where(r0<.38,1,np.where(r0<.68,2,3)),np.where(r0<.33,1,np.where(r0<.52,2,3)))))
# 0 brick rooms, 1 stone lofts and old towers, 2 white brick / concrete slabs, 3 glass
S=dict(cw=np.choose(typ,[2.5+r1*.9,2.6+r1*1.,2.9+r1*1.2,1.5+r1*.9]),ch=np.choose(typ,[3.1+r2*.3,3.6+r2*.35,3.1+r2*.6,3.9+r2*.3]),ww=np.choose(typ,[.38+r3*.12,.50+r3*.18,.60+r3*.25,.93+r3*.0]),wh=np.choose(typ,[.50+r3*.08,.60+r4*.12,.46+r4*.2,.70+r4*.2]),lit=np.choose(typ,[.15+r4*.2,.15+r4*.30,.16+r4*.30,.18+r4*.42]),temp=np.choose(typ,[.92+0*r1,.80-.25*r2,.80-.5*r2,.94-.88*(r2<.5)]),style=np.choose(typ,[0*r1,(r1>.62)*(h>40)*1.,(r2>.55)*1.,1.+0*r1]),span=np.choose(typ,[0*r1,(r2>.45)*(.4+.6*r3),.3+0*r1,.85+0*r1]),mech=np.where(h>90,18+np.floor(r3*14),0.))
br=.75+.5*r1; pal=[np.stack([.20*br,.105*br,.075*br],1),np.stack([.36*br,.315*br,.25*br],1),np.stack([.42*br,.40*br,.37*br],1),np.stack([.055*br,.062*br,.07*br],1)]; W_=np.choose(typ[:,None],pal); tan=(typ==0)&(r2>.6); W_[tan]=np.stack([.34*br,.24*br,.16*br],1)[tan]
FC=np.zeros((NB,3)); FG=np.zeros(NB); FZ=np.full(NB,1e9)
def find(x,y,r=60): k=np.where((np.abs(d['cx']-x)<r)&(np.abs(d['cy']-y)<r)&~kill)[0]; return k[np.argmax(d['z1'][k])]
WARM=(1.,.62,.27);GOLD=(1.,.52,.15);WHT=(1.,.90,.76);COOL=(.62,.80,1.)
def lm(name,x,y,z,col,s,g=14.,r=60,**k):
    i=find(x,y,r); FC[i]=np.array(col)*s; FG[i]=g; FZ[i]=z; [S[a].__setitem__(i,b) for a,b in k.items() if a!='W']
    if 'W' in k: W_[i]=k['W']
    print('  landmark %-18s %4.0f m at %.0f,%.0f'%(name,d['z1'][i],d['cx'][i],d['cy'][i])); return i
ESB=lm('Empire State',-8,16,252,(1.,.95,.88),.60,14.,cw=2.75,ch=3.72,ww=.52,wh=.56,lit=.56,temp=.85,style=0.,span=.75,mech=0.,W=(.40,.365,.31))
BOA=lm('One Bryant Park',81,807,262,COOL,.30,30.,cw=1.5,ch=4.2,ww=.95,wh=.88,lit=.60,temp=.34,style=1.,span=.8,mech=24.,W=(.10,.12,.14))
CON=lm('4 Times Square',-2,856,232,(.52,.68,1.),.24,14.,lit=.42,style=1.,ww=.8,wh=.6,cw=1.8)
lm('Radiator',143,477,75,GOLD,1.1,7.,40,W=(.05,.045,.04),lit=.30,temp=1.); lm('Met Life Tower',-160,-800,150,WARM,.9,16.,W=(.5,.46,.40)); lm('New York Life',0,-633,130,GOLD,1.,10.); lm('Con Edison',-228,-1610,100,WHT,.9,10.,110)
WTC=lm('One WTC',-2320,-3925,398,COOL,1.1,60.,cw=1.5,ch=4.1,ww=.96,wh=.9,lit=.72,temp=.3,style=1.,span=.8,mech=0.,W=(.08,.10,.12)); lm('Woolworth',-1907,-3996,170,GOLD,2.,14.); lm('Municipal',-1519,-3929,120,WHT,1.6,10.); lm('40 Wall',-2031,-4583,232,(.5,1.,.7),1.6,12.); lm('70 Pine',-1864,-4643,200,WARM,2.2,12.); lm('8 Spruce',-1687,-4155,230,WHT,.35,12.); lm('New Yorker',-713,470,95,WARM,.7,8.,70); lm('500 Fifth',330,640,150,WARM,.5,8.,60); lm('Paramount',-105,995,85,WARM,1.,6.); lm('Brookfield',-2469,-3856,200,(.6,1.,.75),1.2,10.)
rc=(h>95)&(R(5)<.30)&(FG==0); hue=R(6); cc=np.where(hue[:,None]<.5,np.array([WARM]),np.where(hue[:,None]<.8,np.array([WHT]),np.where(hue[:,None]<.93,np.array([COOL]),np.array([(.25,.45,1.)])))); FC[rc]=(cc*(.15+.5*R(7)[:,None]))[rc]; FG[rc]=(4+8*R(8))[rc]; FZ[rc]=(d['z1']-14-10*R(9))[rc]; W_[rc&(typ==3)]*=2.
G={}; Q={}   # soup: material -> list of (verts, facelen, attribs per face, uv)
def soup(m,v,fl,uv,at): Q.setdefault(m,[]).append((np.asarray(v,np.float32),np.asarray(fl,np.int32),np.asarray(uv,np.float32),{k:np.asarray(x,np.float32) for k,x in at.items()}))
k=vis[d['fb']]; fcx,fcz=cs(d['fc'][:,0],d['fc'][:,1]); rng_=np.hypot(fcx,fcz)
ks=k&(d['area']>.02); wl=d['wall']; kv=np.repeat(ks&wl,d['fl']); fb=d['fb'][ks&wl]; uw=d['uw'][ks&wl]; v=d['v'][kv].copy(); vb=np.repeat(d['fb'],d['fl'])[kv]; low=v[:,2]<d['z0'][vb]+.6; v[low,2]-=9.
bays=np.maximum(1,np.round(uw/S['cw'][fb])); cw=np.where(uw>1.7,uw/bays,1.7); ww=np.where(uw>1.7,S['ww'][fb],0.); fc=d['fc'][ks&wl]; gz=tz(d['cx'],d['cy']); gz=np.maximum(gz,d['z0'])[fb]
# One Bryant Park: every facet shares one window grid, so floors and bays run on across the folds
NN=d['N'][ks&wl]; na_,nb_=NN[:,0]*ca-NN[:,1]*sa,NN[:,0]*sa+NN[:,1]*ca; pick=np.abs(nb_)>np.abs(na_); sx=np.where(pick,np.sign(nb_)*sa,np.sign(na_)*ca); sy=np.where(pick,np.sign(nb_)*ca,-np.sign(na_)*sa); bo=fb==BOA; cw[bo]=1.5; ww[bo]=.95; uu=d['u'][kv].copy(); fi_=np.repeat(np.arange(len(fb)),d['fl'][ks&wl]); m=bo[fi_]&(fc[fi_,2]<=292); uu[m]=(-v[m,0]*sy[fi_[m]]+v[m,1]*sx[fi_[m]])+3000.
fz0,fz1=d['fz0'][ks&wl],d['fz1'][ks&wl]; fz=np.maximum(fz0,FZ[fb]); lit_=(fz1>FZ[fb]+1); 
dist=np.hypot(fc[:,0]-CAM[0],fc[:,1]-CAM[1]); fga=np.where(lit_,FG[fb],0.); ww=np.where(((fb==BOA)|(fb==CON))&(fc[:,2]>292),0.,ww); shopf=((dist<3200)&(h[fb]>9)&(R(10)[fb]<.75)).astype(float)
small=(uw>1.7)&(fz1-fz0<2.4); ww[small]=0.
soup('fac',v,d['fl'][ks&wl],np.stack([uu,d['v'][kv][:,2]],1),dict(A=np.stack([cw,S['ch'][fb],ww],1),B=np.stack([S['lit'][fb],S['temp'][fb],S['style'][fb]],1),C=np.stack([r4[fb]*.999+.0005,S['span'][fb],S['wh'][fb]],1),E=np.stack([fz,gz,np.where(((fb==BOA)|(fb==CON))&(fc[:,2]>292),3.,S['mech'][fb])],1),W=W_[fb],FC=FC[fb],H=np.stack([fga,shopf,(dist>1500)*1.],1)))
nw=len(fb)
rf=ks&~wl; kv=np.repeat(rf,d['fl']); fb=d['fb'][rf]; rcol=np.where(r2[:,None]<.55,(.045+.05*r3)[:,None],(.12+.16*r3)[:,None])*np.array([[1.,.98,.95]]); soup('roof',d['v'][kv],d['fl'][rf],np.zeros((kv.sum(),2)),dict(W=rcol[fb])); print('walls',nw,'roofs',rf.sum(),'%.0f s'%(time.time()-T0))
# later towers
tv,tu,tl,tk=T.pack(); g=lambda n,df:np.array([q.get(n,df) for q in tk],float); tw=g('wall',0)>0
def tcol(q): return {0:(.46,.43,.38),1:(.07,.08,.095),2:(.30,.31,.33)}[q.get('tone',1)]
hold={}; own=[]; idx=-1
for q,(vv,_,_) in zip(tk,T.F): own.append(hash(round(vv[0][0]/60)*7+round(vv[0][1]/60))%997/997)
own=np.array(own); vtw=np.repeat(tw,tl); fzb=np.array([min(p[2] for p in f[0]) for f in T.F]); t0=np.array([f[0][0][:2] for f in T.F]); tuw=g('uw',0); tcw=g('cw',2); n=np.maximum(1,np.round(tuw/tcw)); tcw=np.where(tuw>2.2,tuw/n,2.); crown=g('crown',0); fl_=g('flood',0); st=g('style',1); tFC=np.array([(1.,.93,.82) if q.get('tone',1)!=1 else (.75,.88,1.) for q in tk])*np.maximum(crown*.55,fl_*.5)[:,None]
tone=np.array([tcol(q) for q in tk]); tfar=np.hypot(t0[:,0]-CAM[0],t0[:,1]-CAM[1])>1500
soup('fac',tv[vtw],tl[tw],tu[vtw],{k:x[tw] for k,x in dict(A=np.stack([tcw,g('ch',4),np.where(tuw>2.2,g('ww',.9),0)],1),B=np.stack([g('lit',.3),g('temp',.5),np.minimum(st,1)],1),C=np.stack([own*.99+.004,np.where(g('tone',1)==1,.85,.1),g('wh',.8)],1),E=np.stack([fzb,np.full(len(tk),12.),np.where((st==1)&(g('uw',0)>9),21.,0)],1),W=tone,FC=tFC,H=np.stack([np.where((crown>0)|(fl_>0),26.,0),0*crown,tfar*1.],1)).items()}); soup('roof',tv[~vtw],tl[~tw],tu[~vtw]*0,dict(W=np.array([q.get('rc',(.10,.10,.10)) for q in tk])[~tw]))
# ---------------------------------------------------------------- boxes for all small things
def boxes(m,c,s,col,ang=A,taper=None,bottom=False,z0=None,**at):
    """c: n x 3 base centres, s: n x 3 full sizes, along the street grid unless ang given"""
    c,s=np.asarray(c,float).reshape(-1,3),np.asarray(s,float).reshape(-1,3); n=len(c)
    if n==0: return
    an=np.broadcast_to(np.asarray(ang,float),(n,)); ex=np.stack([np.cos(an),-np.sin(an)],1); ey=np.stack([np.sin(an),np.cos(an)],1); sg=np.array([(-1,-1),(1,-1),(1,1),(-1,1)])*.5; P=np.zeros((n,8,3))
    for i,(a,b) in enumerate(sg):
        for t in(0,1): f=1. if t==0 or taper is None else np.asarray(taper).reshape(-1,1)*np.ones((n,1)); P[:,i+4*t,:2]=c[:,:2]+ex*(a*s[:,0:1]*f)+ey*(b*s[:,1:2]*f); P[:,i+4*t,2]=c[:,2]+t*s[:,2]
    f=[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)]+([(3,2,1,0)] if bottom else []); v=P[:,np.array(f)].reshape(-1,3); nf=len(f)*n
    a={k:np.repeat(np.broadcast_to(np.asarray(x,float).reshape(-1,3),(n,3)),len(f),0) for k,x in dict(at,W=col).items()}; soup(m,v,np.full(nf,4),np.zeros((nf*4,2)),a)
def octa(m,c,r,col):
    c=np.asarray(c,float).reshape(-1,3); n=len(c); r=np.broadcast_to(np.asarray(r,float),(n,)); D=np.array([(1,0,0),(0,1,0),(-1,0,0),(0,-1,0),(0,0,1),(0,0,-1)],float); P=c[:,None]+D[None]*r[:,None,None]; f=np.array([(0,1,4),(1,2,4),(2,3,4),(3,0,4),(1,0,5),(2,1,5),(3,2,5),(0,3,5)]); soup(m,P[:,f].reshape(-1,3),np.full(8*n,3),np.zeros((24*n,2)),dict(W=np.repeat(np.broadcast_to(np.asarray(col,float).reshape(-1,3),(n,3)),8,0)))
def cyl(m,c,r,hh,col,r1=None,n=12):
    c=np.asarray(c,float).reshape(-1,3); q=len(c)
    if q==0: return
    r=np.broadcast_to(np.asarray(r,float),(q,)); r1=r if r1 is None else np.broadcast_to(np.asarray(r1,float),(q,)); hh=np.broadcast_to(np.asarray(hh,float),(q,)); an=np.arange(n+1)*2*math.pi/n; D=np.stack([np.cos(an),np.sin(an)],1); a=c[:,None,:2]+D[None]*r[:,None,None]; b=c[:,None,:2]+D[None]*r1[:,None,None]
    lo=np.concatenate([a,np.broadcast_to(c[:,None,2:],(q,n+1,1))],2); hi=np.concatenate([b,np.broadcast_to((c[:,2]+hh)[:,None,None],(q,n+1,1))],2); v=np.stack([lo[:,:-1],lo[:,1:],hi[:,1:],hi[:,:-1]],2).reshape(-1,3); col=np.broadcast_to(np.asarray(col,float).reshape(-1,3),(q,3)); soup(m,v,np.full(q*n,4),np.zeros((q*n*4,2)),dict(W=np.repeat(col,n,0))); soup(m,hi[:,:-1].reshape(-1,3),np.full(q,n),np.zeros((q*n,2)),dict(W=col))
# ---------------------------------------------------------------- roofs near us: parapets, plant, ducts, water tanks; near walls: piers and ledges
rk=np.where(rf&(d['area']>70)&(rng_<2000)&(d['N'][:,2]>.9))[0]; rk=rk[~np.isin(d['fb'][rk],[BOA,CON,ESB])]; print('near roofs',len(rk)); pc,ps,pw=[],[],[]; tank=[]; lampr=[]; fanc=[]
def inside(q,x,y): 
    a,b=q,np.roll(q,-1,0); c=((a[:,1]>y)!=(b[:,1]>y)); return (np.sum(x<(b[c,0]-a[c,0])*(y-a[c,1])/(b[c,1]-a[c,1])+a[c,0])%2)==1
for f in rk:
    q=d['v'][d['fs'][f]:d['fs'][f]+d['fl'][f]]; b=d['fb'][f]; ar=d['area'][f]; D=rng_[f]; ed=np.roll(q,-1,0)-q; e=ed[np.argmax(np.hypot(ed[:,0],ed[:,1]))]; an=-math.atan2(e[1],e[0]); lo,hi=q.min(0),q.max(0); n=min(int(rng.integers(1,4)+ar/(95 if D<900 else 220)),34); z=q[:,2].mean(); big=ar>900
    for i in range(n):
        for _ in range(6):
            x,y=rng.uniform(lo[0],hi[0]),rng.uniform(lo[1],hi[1]); m=2.2
            if inside(q,x,y) and all(inside(q,x+a,y+c) for a,c in((m,0),(-m,0),(0,m),(0,-m))): break
        else: continue
        u=rng.random()
        if u<.10+(.10 if h[b]<110 else 0) and D<1700 and (typ[b]!=3): tank.append((x,y,z,rng.uniform(1.6,2.3)))
        elif u<.32: s=(rng.uniform(3,9)*(1.6 if big else 1),rng.uniform(2.5,6)*(1.4 if big else 1),rng.uniform(2.2,4.6)); pc.append((x,y,z));ps.append(s);pw.append((an,rng.uniform(.07,.24)))
        elif u<.55: pc.append((x,y,z+.4));ps.append((rng.uniform(6,16),.7,.7));pw.append((an+(rng.random()<.5)*math.pi/2,.22))
        else: pc.append((x,y,z));ps.append((rng.uniform(1.4,3.6),rng.uniform(1.2,3.),rng.uniform(1.,2.4)));pw.append((an,rng.uniform(.12,.32))); fanc.append((x,y,z+ps[-1][2],min(ps[-1][:2])*.36))
        if rng.random()<.10: lampr.append((x+2,y+1,z+2.6))
pc,ps,pw=np.array(pc),np.array(ps),np.array(pw); boxes('trim',pc,ps,np.repeat(pw[:,1:],3,1)*[1,1.01,1.03],pw[:,0]); fanc=np.array(fanc); cyl('trim',fanc[:,:3],fanc[:,3],.25,(.02,.02,.022),n=10)
tank=np.array(tank); tc=tank[:,:3]; tr=tank[:,3]
for a in(-1,1):
    for b in(-1,1): boxes('trim',tc+np.stack([a*tr*.7,b*tr*.7,0*tr],1),np.tile([.22,.22,3.4],(len(tc),1)),(.05,.045,.04))
cyl('trim',tc+[0,0,3.4],tr,tr*2.0,(.11,.075,.05)); cyl('trim',tc+np.stack([0*tr,0*tr,3.4+tr*2.0],1),tr*1.12,tr*.75,(.06,.055,.05),tr*.1); print('tanks',len(tc),'plant',len(pc))
wn=np.where(ks&wl&(d['fl']==4)&(d['uw']>5)&(d['fz1']-d['fz0']>6))[0]; wx=d['fc'][wn]; Dn=np.linalg.norm(wx-CAM,axis=1); fac=((CAM[0]-wx[:,0])*d['N'][wn,0]+(CAM[1]-wx[:,1])*d['N'][wn,1])>0; wn=wn[(Dn<1150)&fac]; print('near walls',len(wn)); Bc,Bs,Bw,Ba=[],[],[],[]; Pp=0
for f in wn:
    q=d['v'][d['fs'][f]:d['fs'][f]+4]; b=d['fb'][f]; N=d['N'][f,:2]; N=N/np.hypot(*N); t=np.array([-N[1],N[0]]); u=q[:,0]*t[0]+q[:,1]*t[1]; u0,uw=u.min(),d['uw'][f]; z0,z1=d['fz0'][f],d['fz1'][f]
    if np.ptp(q[:2,2])>.6 and np.ptp(q[1:3,2])>.6: continue
    p=q[np.argmin(u),:2]; nb=max(1,round(uw/S['cw'][b])); an=-math.atan2(t[1],t[0]); col=W_[b]*(.95 if typ[b]!=3 else 1.3); D=math.dist(CAM,d['fc'][f]); every=1 if typ[b]!=3 else 1; pr=.42 if typ[b] in(1,2) else (.22 if typ[b]==3 else 0); wd=max(.22,S['cw'][b]*(1-S['ww'][b])*.55) if typ[b]!=3 else .14
    if b==BOA: continue
    if pr and b!=CON:
        for i in range(0,nb+1,every): c=p+t*np.clip(i*uw/nb,wd/2,uw-wd/2)+N*pr/2; Bc.append((*c,z0)); Bs.append((wd,pr,z1-z0)); Bw.append(col); Ba.append(an)
    if typ[b]==2 or (typ[b]==0 and D<800):
        ch=S['ch'][b]; g0=gz_=max(d['z0'][b],float(tz(d['cx'][b],d['cy'][b]))); i0=math.ceil((z0-g0)/ch); i1=int((z1-g0)/ch)
        for i in range(i0,i1+1,1 if typ[b]==2 else 5): Bc.append((*(p+t*uw/2+N*.15),g0+i*ch-.12)); Bs.append((uw,.3,.26)); Bw.append(col); Ba.append(an)
    # cornice and parapet
    Bc.append((*(p+t*uw/2-N*.1),z1)); Bs.append((uw+.3,.5,1.15)); Bw.append(col*.8); Ba.append(an)
boxes('trim',Bc,Bs,Bw,np.array(Ba)); print('piers and ledges',len(Bc),'%.0f s'%(time.time()-T0))
# ---------------------------------------------------------------- streets: lamps on the real grid
AV=[(-1610,-900,1500),(-1335,-2200,2100),(-1061,-1560,2100),(-787,-1520,2100),(-512,-1600,2000),(-238,-1900,2000),(73,-1950,1900),(228,-820,1900),(385,-1500,1900),(540,-820,1900),(695,-1560,1900),(912,-1560,1900),(1141,-1560,1900)]
ST=[58,144,222,300,379,457,536,615,699,785,864,944,1024,1102,1182,1262,1342,-32,-104,-182,-260,-340,-418,-496,-575,-653,-732,-816,-900,-980,-1054,-1128,-1203,-1277,-1352,-1432,-1520]; WIDE=(58,699,-816,-1520)
BW=[(-787,2070),(-512,985),(-238,90),(73,-780),(300,-1450)]; WS=[(-1860,160),(-2000,-880),(-2100,-1840),(-2128,-2560),(-2260,-3360),(-2460,-4200),(-2600,-4760)]
L=[]  # x,y,width class
for a,b0,b1 in AV:
    for b in np.arange(b0,b1,31.):
        for s in(-1,1): L.append((*ungrid(a+s*9.5,b+(s>0)*12),1.0))
for b in ST:
    for a in np.arange(-1700,1300,38.): L.append((*ungrid(a,b+rng.choice([-5.,5.])*(1.6 if b in WIDE else 1)),1. if b in WIDE else .62))
for pts,wg in((np.array([ungrid(*p) for p in BW]),True),(np.array([ungrid(*p) for p in((-238,-1890),(-262,-2080),(-300,-2270),(-328,-2470),(-300,-2900))]),True),(np.array(WS,float),False)):
    for p,q in zip(pts[:-1],pts[1:]):
        t=(q-p)/np.linalg.norm(q-p); n=np.array([-t[1],t[0]])
        for s in np.arange(0,np.linalg.norm(q-p),30.):
            for e in(-9,9): L.append((*(p+t*s+n*e),1.05))
L=np.array(L); o=lambda x,y:occ[np.clip(((y-PY)/PS).astype(int),0,occ.shape[0]-1),np.clip(((x-PX)/PS).astype(int),0,occ.shape[1]-1)]
# downtown and the village: lamps wherever a street-wide gap lies between houses
sm=gblur(occ,5.); jj,ii=np.meshgrid(np.arange(100,1400),np.arange(20,1060)); free=(occ[ii,jj]==0)&(sm[ii,jj]>.45)&(sm[ii,jj]<.86)&(rng.random(ii.shape)<.040); x,y=PX+(jj[free]+.5)*PS,PY+(ii[free]+.5)*PS; a,b=grid(x,y); m=b<-1540; L=np.concatenate([L,np.stack([x[m],y[m],np.full(m.sum(),.7)],1)])
L=L[(o(L[:,0],L[:,1])==0)&(land[np.clip(((L[:,1]-PY)/PS).astype(int),0,occ.shape[0]-1),np.clip(((L[:,0]-PX)/PS).astype(int),0,occ.shape[1]-1)])]; lx,lz=cs(L[:,0],L[:,1]); L=L[(lz>60)&(np.abs(lx)<lz*.95+300)]; print('street lamps',len(L))
c=np.where(rng.random(len(L))[:,None]<.70,np.array([[1.,.60,.26]]),np.array([[1.,.83,.62]]))*(.7+.6*rng.random(len(L))[:,None]); D=np.hypot(L[:,0]-CAM[0],L[:,1]-CAM[1]); rr=np.maximum(.30,D/F*.42); octa('lamp',np.stack([L[:,0],L[:,1],tz(L[:,0],L[:,1])+8.5],1),rr,c*(9.*(.36/rr)**1.4)[:,None]*L[:,2:])
# light pools on the ground, 4 m map
em=np.zeros((*occ.shape,3),np.float32); i=((L[:,1]-PY)/PS).astype(int); j=((L[:,0]-PX)/PS).astype(int); [np.add.at(em[...,k],(i,j),c[:,k]*L[:,2]) for k in range(3)]; em=np.stack([gblur(em[...,k],2.0)*1.0+gblur(em[...,k],6.)*1.2 for k in range(3)],2); em=np.maximum(em,0)*11.
yy,xx=np.mgrid[0:occ.shape[0],0:occ.shape[1]]; wx_,wy_=PX+(xx+.5)*PS,PY+(yy+.5)*PS; ga_,gb_=grid(wx_,wy_); av=np.zeros_like(occ)
for a,b0,b1 in AV: av=np.maximum(av,np.exp(-((ga_-a)/9.)**4)*(gb_>b0)*(gb_<b1))
em+=av[...,None]*np.array([.26,.17,.10]); ts=np.exp(-(((ga_+500)/55)**2+((gb_-985)/170)**2)); em+=ts[...,None]*np.array([1.7,.9,2.1])*.9    # the bright square, as mixed light only
im=bpy.data.images.new('em',occ.shape[1],occ.shape[0],float_buffer=True,is_data=True); pxl=np.ones((*occ.shape,4),np.float32); pxl[...,:3]=em; im.pixels.foreach_set(pxl.ravel()); im.update(); print('street light map',em.mean(),np.percentile(em,[90,99,99.9])); im.filepath_raw=OUT+'/em.exr'; im.file_format='OPEN_EXR'; im.save(); im=bpy.data.images.load(OUT+'/em.exr'); im.colorspace_settings.name='Non-Color'
octa('lamp',lampr,.16,(16,10,5))
# ground mesh over the land, 16 m cells
cw_=4; lh,lw=land.shape[0]//cw_,land.shape[1]//cw_; lm_=land[:lh*cw_,:lw*cw_].reshape(lh,cw_,lw,cw_).mean((1,3))>.4; gi,gj=np.where(lm_); s=PS*cw_; gx,gy=PX+gj*s,PY+gi*s; m=cs(gx,gy)[1]>-200; gx,gy=gx[m],gy[m]
gv=np.stack([np.stack([gx+a*s,gy+b*s,tz(gx+a*s,gy+b*s)],1) for a,b in((0,0),(1,0),(1,1),(0,1))],1).reshape(-1,3); soup('ground',gv,np.full(len(gx),4),(gv[:,:2]-[PX,PY])/[PS*occ.shape[1],PS*occ.shape[0]],{})
# ---------------------------------------------------------------- far shores: New Jersey, Brooklyn, Staten Island (invented small houses on the right coastlines)
POLY=dict(nj=[(-2300,3200),(-2640,1843),(-3000,900),(-3190,510),(-3330,-500),(-3486,-1487),(-3700,-2300),(-3930,-2900),(-3950,-3600),(-4050,-4250),(-4600,-4600),(-5300,-5300),(-5900,-6800),(-6700,-8000),(-8600,-9600),(-9500,-11000),(-30000,-20000),(-30000,9000)],
 bk=[(1750,-3300),(1580,-3700),(900,-4500),(200,-4870),(-360,-4960),(-900,-5150),(-1250,-5600),(-1700,-6500),(-2050,-7300),(-2470,-8150),(-2100,-8700),(-2300,-9500),(-2900,-10370),(-3700,-12500),(-4100,-14500),(-4300,-15600),(-2500,-17500),(12000,-19000),(12000,-3000)],
 si=[(-7300,-11600),(-6500,-12300),(-5600,-14500),(-5350,-15700),(-7000,-19000),(-20000,-26000),(-22000,-14000),(-9500,-11600)],gov=[(-2350,-6050),(-2900,-6300),(-3200,-7000),(-2900,-7150),(-2300,-6500)],lib=[(-4900,-6480),(-4860,-6600),(-5000,-6690),(-5090,-6600),(-5020,-6480)])
def inp(P,x,y):
    P=np.array(P,float); r=np.zeros(len(x),bool)
    for (x0,y0),(x1,y1) in zip(P,np.roll(P,-1,0)): r^=((y0>y)!=(y1>y))&(x<(x1-x0)*(y-y0)/(y1-y0+1e-9)+x0)
    return r
for n,P in POLY.items(): q=np.array([(*p,3.) for p in P]); soup('far',q,[len(q)],np.zeros((len(q),2)),{})
def scatter(n,rmax,P,pw=1.):   # even in screen space
    X=rng.uniform(-.86,.86,n); Z=1/np.sqrt(rng.uniform(1/rmax**2,1/2300.**2,n)) if pw==1. else 2300*(rmax/2300.)**rng.random(n); x=CAM[0]+CX[0]*X*Z+CZ[0]*Z; y=CAM[1]+CX[1]*X*Z+CZ[1]*Z; k=inp(P,x,y); return x[k],y[k]
hs=[]; NT=np.random.default_rng(77).random((128,128))
def vno(x,y,s): x,y=x/s+900.,y/s+900.; i,j=np.floor(x).astype(int),np.floor(y).astype(int); f,g=x-i,y-j; f,g=f*f*(3-2*f),g*g*(3-2*g); t=lambda a,b:NT[(i+a)%128,(j+b)%128]; return (t(0,0)*(1-f)+t(1,0)*f)*(1-g)+(t(0,1)*(1-f)+t(1,1)*f)*g
def clump(x,y): n=vno(x,y,1500.)*.55+vno(x+5e3,y,480.)*.45; return .05+.95*np.clip((n-.40)/.26,0,1)**1.6      # towns, dark parks and marsh between them
for n,P,ang in(('nj',POLY['nj'],.30),('bk',POLY['bk'],.75),('si',POLY['si'],.2),('gov',POLY['gov'],.4)):
    x,y=scatter(110000,17000.,P,2.); ca2,sa2=math.cos(ang),math.sin(ang); a,b=x*ca2-y*sa2,x*sa2+y*ca2; a=np.where(rng.random(len(a))<.5,np.round(a/80)*80,a); b=np.where(rng.random(len(b))<.5,np.round(b/190)*190,b); x,y=a*ca2+b*sa2,-a*sa2+b*ca2; k=inp(P,x,y); k&=rng.random(len(x))<clump(x,y); x,y=x[k],y[k]; D=np.hypot(x-CAM[0],y-CAM[1]); r=np.maximum(.9,D/F*.36); q=rng.random(len(x)); c=np.where(q[:,None]<.62,np.array([[1.,.55,.22]]),np.where(q[:,None]<.93,np.array([[1.,.86,.66]]),np.array([[.6,.85,1.]])))*(.15+1.8*rng.random(len(x))[:,None]**3)*2.2; octa('lamp',np.stack([x,y,rng.uniform(6,16,len(x))],1),r,c); print(n,'far lights',len(x))
    x,y=scatter(9000,12000.,P,2.); k=rng.random(len(x))<.25+clump(x,y); hs.append((x[k],y[k]))
    # long lit roads on the same street grid
    for _ in range(dict(nj=46,bk=52,si=12).get(n,0)):
        x0,y0=scatter(40,13000.,P,2.)
        if len(x0)==0: continue
        a_=ang+(rng.random()<.42)*math.pi/2+rng.normal(0,.05); s=np.arange(-rng.uniform(500,2600),rng.uniform(500,2600),42.); x=x0[0]+math.cos(a_)*s; y=y0[0]-math.sin(a_)*s; k=inp(P,x,y); x,y=x[k],y[k]
        if len(x)<4: continue
        D=np.hypot(x-CAM[0],y-CAM[1]); k=cs(x,y)[1]>1500; x,y,D=x[k],y[k],D[k]; r=np.maximum(.8,D/F*.34); octa('lamp',np.stack([x,y,0*x+10.],1),r,np.array([[1.,.60,.27]])*(1.1+1.5*rng.random())*(.7+.6*rng.random(len(x)))[:,None])

x=np.concatenate([a for a,_ in hs]); y=np.concatenate([b for _,b in hs]); n=len(x)
def tow(x,y,w_,l,z,lit=.35,style=0,temp=.8,seed=None,z0=3.,ang=A,flood=0,col=(.2,.18,.16)):
    x=np.atleast_1d(np.asarray(x,float)); n=len(x); y,w_,l,z=[np.broadcast_to(np.asarray(q,float),(n,)) for q in(y,w_,l,z)]; seed=rng.random(n) if seed is None else np.full(n,seed); an=np.broadcast_to(ang,(n,)); ex=np.stack([np.cos(an),-np.sin(an)],1); ey=np.stack([np.sin(an),np.cos(an)],1); c=np.stack([x,y],1); K=[(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]; O=np.ones(n)
    for i in range(4):
        a,b=K[i],K[(i+1)%4]; p=c+ex*(a[0]*w_)[:,None]+ey*(a[1]*l)[:,None]; q=c+ex*(b[0]*w_)[:,None]+ey*(b[1]*l)[:,None]; L_=np.linalg.norm(q-p,axis=1); v=np.stack([np.c_[p,O*z0],np.c_[q,O*z0],np.c_[q,z],np.c_[p,z]],1).reshape(-1,3); u=np.stack([np.stack([0*L_,z0*O],1),np.stack([L_,z0*O],1),np.stack([L_,z],1),np.stack([0*L_,z],1)],1).reshape(-1,2); cw=L_/np.maximum(1,np.round(L_/3.4)); soup('fac',v,np.full(n,4),u,dict(A=np.stack([cw,O*3.7,O*.62],1),B=np.stack([O*lit,O*temp,O*style],1),C=np.stack([seed,O*.4,O*.6],1),E=np.stack([z-12,O*z0,0*O],1),W=np.broadcast_to(np.asarray(col,float),(n,3)),FC=np.full((n,3),flood),H=np.stack([np.where(flood>0,8.,0)*O,0*O,O],1)))
    v=np.stack([np.c_[c+ex*(a*w_)[:,None]+ey*(b*l)[:,None],z] for a,b in K],1).reshape(-1,3); soup('roof',v,np.full(n,4),np.zeros((4*n,2)),dict(W=np.full((n,3),.08)))
tow(x,y,rng.uniform(12,45,n),rng.uniform(12,45,n),3+rng.uniform(6,16,n)*(1+(rng.random(n)<.05)*2.4),.25,ang=rng.choice([.3,.75,1.1],n))
# Jersey City, Hoboken and downtown Brooklyn towers: right places, simple shapes
for x,y,w_,z in((-4100,-3600,46,274),(-4068,-3963,48,238),(-3990,-3480,40,162),(-4060,-3330,38,200),(-4150,-3150,34,211),(-3980,-3000,40,180),(-4020,-2790,38,155),(-4250,-3420,36,150),(-4330,-3700,34,165),(-4150,-3780,38,170),(-4060,-2600,42,140),(-4120,-2350,36,130),(-4300,-3050,32,190),(-3560,-1650,42,95),(-3500,-1300,38,80),(-3420,-1000,40,75),(-4900,-2900,40,220),(-4950,-3000,36,170)): tow([x],y,w_,w_*.8,z,.42,1,.5,flood=.12 if z>190 else 0,col=(.12,.13,.15))
for x,y,w_,z in((-420,-6350,36,325),(-300,-6200,34,220),(-560,-6500,34,185),(-150,-6400,36,190),(-700,-6250,38,156),(-30,-6700,34,156),(-380,-6600,32,215),(-900,-6100,38,130),(150,-6900,36,180),(230,-7100,34,170),(-600,-6000,36,120),(-260,-6900,32,175)): tow([x],y,w_,w_*.9,z,.35,0,.8,flood=.10 if z>200 else 0,col=(.16,.15,.14))
# bridges: Manhattan, Brooklyn, Verrazzano (towers, cables, lights)
def bridge(p,q,zt,zd,span,gap,tw,col,lc,ls,stone=False):
    p,q=np.array(p,float),np.array(q,float); Lg=np.linalg.norm(q-p); t=(q-p)/Lg; an=-math.atan2(t[1],t[0]); m=(p+q)/2; n=np.array([-t[1],t[0]]); T1,T2=m-t*span/2,m+t*span/2; boxes('trim',[(*m,zd-4)],[(Lg,26 if gap>8 else 14,5)],col,an,bottom=True); Dm=np.hypot(*(m-CAM[:2])); rl=max(.35,Dm/F*.33)
    for c in(T1,T2):
        if stone: boxes('towr',[(*c,0)],[(tw,gap*2+8,zt)],col,an)
        else:
            for s in(-1,1): boxes('towr',[(*(c+n*s*gap),0)],[(tw,tw*.8,zt)],col,an)
            for z in(zd+18,zt-6): boxes('towr',[(*c,z)],[(tw*.7,gap*2,6)],col,an,bottom=True)
    for s in(-1,1):
        P=[]
        for u in np.linspace(-Lg/2,Lg/2,int(Lg/ls)+1):
            a=abs(u); z=zd+3+(zt-zd-3)*(a/(span/2))**2 if a<span/2 else zt-(zt-zd)*(a-span/2)/max(Lg/2-span/2,1.); P.append((*(m+t*u+n*s*gap),z))
        P=np.array(P); octa('lamp',P,rl,np.array(lc)*(.36/rl)**.8)
        for a,b in zip(P[:-1],P[1:]): c=(a+b)/2; w1=max(.5,Dm/F*.3); soup('trim',[a-[0,0,w1],b-[0,0,w1],b+[0,0,w1],a+[0,0,w1]],[4],np.zeros((4,2)),dict(W=[(.12,.13,.15)]))
    U=np.arange(-Lg/2,Lg/2,45.); octa('lamp',np.stack([m[0]+t[0]*U,m[1]+t[1]*U,0*U+zd+8],1),rl,np.array([1.,.62,.28])*1.6*(.5/rl)**.5)
bridge((-700,-3950),(-200,-5080),102,44,448,11,8,(.16,.22,.30),(1.6,1.7,1.9),24); bridge((-1330,-4300),(-640,-5130),84,41,486,9,14,(.30,.25,.20),(1.7,1.6,1.4),24,True); bridge((-5350,-15850),(-3900,-15500),211,69,1298,16,14,(.2,.24,.28),(1.5,1.8,1.9),70)
# Statue of Liberty, small and floodlit
LB=np.array([-4962.,-6590.,3.]); boxes('stat',[LB,LB+[0,0,10],LB+[0,0,20]],[(60,60,10),(26,26,10),(15,15,27)],(.45,.38,.28),.4); cyl('stat',[LB+[0,0,47],LB+[0,0,76]],[6.,3.4],[29,6.],(.20,.48,.40),[3.4,2.4]); boxes('stat',[LB+[-3.,-2.,74]],[(2.6,2.6,16)],(.20,.48,.40)); octa('lamp',[LB+[-3,-2,92]],2.4,(9,6,2.4))
# water
soup('water',[(-40000,-40000,0),(40000,-40000,0),(40000,40000,0),(-40000,40000,0)],[4],np.zeros((4,2)),{})
# spires need red lamps: highest points of tall buildings
BE=[]
for i in np.where(vis&(d['z1']>150))[0]:
    k=np.where(d['fb']==i)[0]; j=k[np.argmax(d['fz1'][k])]; q=d['v'][d['fs'][j]:d['fs'][j]+d['fl'][j]]; p=q[np.argmax(q[:,2])]; BE.append((*p,d['z1'][i]))
BE+=[(b[0],b[1],b[2],b[2]) for b in T.beac]; BE=np.array(BE)
# ---------------------------------------------------------------- meshes, materials
sc.render.engine='CYCLES'
def mat(name):
    m=bpy.data.materials.new(name); nt=m.node_tree; nt.nodes.clear(); L_=nt.links.new; o=nt.nodes.new('ShaderNodeOutputMaterial'); p=nt.nodes.new('ShaderNodeBsdfPrincipled'); V.nt=nt; L_(p.outputs[0],o.inputs[0]); p.inputs['Emission Strength'].default_value=0
    def gain(g,s,mul): G.setdefault(g,[]).append((s,mul))
    def cls(x): a=nt.nodes.new('ShaderNodeOutputAOV'); a.aov_name='wid'; a.inputs['Value'].default_value=x
    W_c=lambda: L_(nd.attr('W','Color').x,p.inputs['Base Color'])
    if name=='fac':
        kw,kf,ks_,i=nd.facade(p); gain('win',kw,1.5); gain('flood',kf,1.); gain('street',ks_,1.5); a=nt.nodes.new('ShaderNodeOutputAOV'); a.aov_name='wid'; L_(i.x,a.inputs['Value'])
    elif name=='lamp': L_(nd.attr('W','Color').x,p.inputs['Emission Color']); p.inputs['Base Color'].default_value=(0,0,0,1); gain('street',p.inputs['Emission Strength'],1.); m.cycles.emission_sampling='NONE'
    elif name=='ground':
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; L_(nd.attr('UV').x,t.inputs[0]); P=nd.split(nd.geo('Position')); n=.5+.6*(nd.noise(P[0]*.22,P[1]*.22,3.,3.)-.5); nd.put(p.inputs['Base Color'],nd.cscale((.05,.05,.053),.6+.8*n)); ga=P[0]*ca-P[1]*sa; gb=P[0]*sa+P[1]*ca; da=nd.absv(ga+238.); on6=(da<15.)*(gb>-1950.); side=(da>9.6); cb=nd.mod(gb-58.,79.7); cross=(nd.absv(nd.absv(cb-0.)-11.5)<1.7); n3=nd.noise(P[0]*.9,P[1]*.9,1.,2.)
        lane=(nd.absv(nd.mod(ga+238.+9.6,3.2)-1.6)>1.48)*(nd.mod(gb,9.)>5.); road6=nd.sel(side,1.5*(.35+1.3*n3),.62+.75*cross*(nd.mod(ga,1.6)>.7)*(1.-side)+.35*lane); look=nd.sel(on6,road6,.8)*(.30+1.4*n)*.20
        nd.put(p.inputs['Emission Color'],nd.cscale(V(t.outputs[0]),nd.sel(nd.campath(),look,2.6))); p.inputs['Roughness'].default_value=.5; gain('street',p.inputs['Emission Strength'],1.); cls(3.)
    elif name=='far':
        P=nd.split(nd.geo('Position')); n=nd.noise(P[0]*.004,P[1]*.004,3.,6.); n2=nd.noise(P[0]*.03,P[1]*.03,3.,2.); p.inputs['Base Color'].default_value=(.02,.025,.02,1); nd.put(p.inputs['Emission Color'],nd.cscale((1.,.58,.28),nd.ss(.42,.75,n)*n2*n2*.5)); gain('street',p.inputs['Emission Strength'],1.); p.inputs['Roughness'].default_value=.9
    elif name=='water':
        p.inputs['Base Color'].default_value=(.004,.009,.014,1); p.inputs['Roughness'].default_value=.13; p.inputs['IOR'].default_value=1.33; P=nd.split(nd.geo('Position')); b=nd.new('ShaderNodeBump'); nd.put(b.inputs['Height'],nd.noise(P[0]*.05,P[1]*.05,1.,5.)); b.inputs['Distance'].default_value=2.2; b.inputs['Strength'].default_value=.35; nd.put(p.inputs['Normal'],V(b.outputs[0])); cls(2.)
    elif name=='stat': W_c(); L_(nd.attr('W','Color').x,p.inputs['Emission Color']); gain('flood',p.inputs['Emission Strength'],1.5)
    elif name=='towr': W_c(); L_(nd.attr('W','Color').x,p.inputs['Emission Color']); gain('flood',p.inputs['Emission Strength'],.20)
    elif name=='roof':
        P=nd.split(nd.geo('Position')); n=nd.noise(P[0]*.12,P[1]*.12,P[2]*.1,5.); n2=nd.noise(P[0]*1.1,P[1]*1.1,1.,2.); nd.put(p.inputs['Base Color'],nd.cscale(nd.attr('W','Color'),.45+1.0*n+.3*n2)); nd.put(p.inputs['Roughness'],.35+.6*n)
    else: W_c(); p.inputs['Roughness'].default_value=.55
    return m
for name,q in Q.items():
    v=np.concatenate([x[0].reshape(-1,3) for x in q]); fl=np.concatenate([x[1] for x in q]); uv=np.concatenate([x[2].reshape(-1,2) for x in q]); me=bpy.data.meshes.new(name); me.vertices.add(len(v)); me.vertices.foreach_set('co',v.ravel()); me.loops.add(len(v)); me.loops.foreach_set('vertex_index',np.arange(len(v),dtype=np.int32)); me.polygons.add(len(fl)); me.polygons.foreach_set('loop_start',np.concatenate([[0],np.cumsum(fl)[:-1]]).astype(np.int32)); me.update(calc_edges=True)
    if name in('fac','ground'): a=me.attributes.new('UV','FLOAT_VECTOR','CORNER'); a.data.foreach_set('vector',np.c_[uv,0*uv[:,0]].astype(np.float32).ravel())
    for k in q[0][3]: a=me.attributes.new(k,'FLOAT_VECTOR','FACE'); a.data.foreach_set('vector',np.concatenate([x[3][k].reshape(-1,3) for x in q]).astype(np.float32).ravel())
    me.materials.append(mat(name)); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob); print(name,len(fl))
    if name=='lamp': ob.visible_diffuse=False; ob.visible_shadow=False
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co; co.location=CAM; co.rotation_euler=(math.pi/2,0,-YAW); c.lens=F/3000*36; c.sensor_width=36; c.shift_y=-(960-PCY)/3000; c.clip_end=90000; c.clip_start=2
# sky light: deep blue hour, last band of day in the west
w=bpy.data.worlds.new('w'); sc.world=w; nt=w.node_tree; bg=nt.nodes.get('Background') or nt.nodes.new('ShaderNodeBackground'); wo=next((n for n in nt.nodes if n.type=='OUTPUT_WORLD'),None) or nt.nodes.new('ShaderNodeOutputWorld'); nt.links.new(bg.outputs[0],wo.inputs[0]); V.nt=nt; tc=nt.nodes.new('ShaderNodeTexCoord'); D=nd.split(V(tc.outputs['Generated']))
up=nd.mx(D[2],0.); we=nd.mx(D[0]*-.92+D[1]*-.38,0.); band=nd.expv(-up*10.); sk=nd.cadd(nd.cmix(nd.expv(-up*2.6),(.007,.017,.050),(.026,.060,.128)),nd.cscale((.30,.135,.045),band*we*we*we*.30)); nd.put(bg.inputs[0],sk); G.setdefault('base',[]).append((bg.inputs[1],1.7))
with open(OUT+'/cam.hlsl','w') as f:
    f.write('// written by blend/manhattan/city.py (metres, x east, y north, z up)\nstatic const float3 CP=float3(%f,%f,%f),CX=float3(%f,%f,0),CZ=float3(%f,%f,0);static const float2 PC=float2(%f,%f);static const float FP=%f;\n'%(*CAM,*CX,*CZ,PCX,PCY,F))
np.save(OUT+'/beac.npy',BE); print('ready %.0f s'%(time.time()-T0))
# ---------------------------------------------------------------- render
P=bpy.context.preferences.addons['cycles'].preferences; P.compute_device_type='OPTIX'; P.get_devices()
for x in P.devices: x.use=x.type=='OPTIX'
r=sc.render; C=sc.cycles; C.device='GPU'; r.resolution_x=W; r.resolution_y=W*1920//3000; r.image_settings.file_format='OPEN_EXR'; r.image_settings.color_depth='32'; r.image_settings.color_mode='RGBA'; r.film_transparent=True; r.use_persistent_data=True; C.max_bounces=4; C.diffuse_bounces=2; C.glossy_bounces=3; C.sample_clamp_indirect=4; C.caustics_reflective=False; C.use_light_tree=True; C.pixel_filter_type='BLACKMAN_HARRIS'; C.filter_width=1.3; vl=sc.view_layers[0]
if len(sys.argv)>5: a=[float(q) for q in sys.argv[5].split(',')]; r.use_border=r.use_crop_to_border=True; r.border_min_x,r.border_max_x,r.border_min_y,r.border_max_y=a[0]/3000,a[2]/3000,1-a[3]/1920,1-a[1]/1920
for g in GR:
    t0=time.time()
    for k,l in G.items():
        for s,m in l: s.default_value=m if k==g else 0.
    if g=='id': C.samples=1; C.use_denoising=False; C.filter_width=.01; vl.use_pass_z=True; a=vl.aovs.add(); a.name='wid'; a.type='VALUE'; r.image_settings.media_type='MULTI_LAYER_IMAGE'; r.image_settings.file_format='OPEN_EXR_MULTILAYER'
    else: C.samples=SPP; C.use_adaptive_sampling=True; C.adaptive_threshold=.01; C.use_denoising=True; C.denoiser='OPENIMAGEDENOISE'; C.denoising_input_passes='RGB_ALBEDO_NORMAL'; C.denoising_prefilter='ACCURATE'; C.denoising_use_gpu=True
    r.filepath=OUT+'/'+g+'.exr'; bpy.ops.render.render(write_still=True); print(g,'%.1f s'%(time.time()-t0))
