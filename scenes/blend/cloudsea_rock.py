"""cloudsea rocks, step 1 (CPU only):  bash tools/blender.sh blend/cloudsea_rock.py <detail 0-1>   then step 2: cloudsea_shoot.py
Fractured rock towers, pines on the ledges, far ranges. Look space: x right, y up, z forward, metres, camera at the origin."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cloudsea_lib import *; from bdl import *
DET=float(sys.argv[1]); ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT=ROOT+'/renders/cloudsea/'
clear(); sc=bpy.context.scene; T0=time.time(); rng=np.random.default_rng(11)
def px(x,y,D): return np.array([(x-PCX)/F*D,(PCY-y)/F*D,D])
# ---------------- materials
def rock_mat(far=False):
    m=bpy.data.materials.new('rock'); m.use_nodes=True; t=NT(m.node_tree); geo=t.n('ShaderNodeNewGeometry'); pos=(geo,0)
    def noise(sc,sx=(1,1,1),det=6,rough=.6,dist=0.): 
        mp=t.n('ShaderNodeMapping',{0:pos,3:sx}); return t.n('ShaderNodeTexNoise',{0:mp,2:sc,3:det,4:rough,8:dist} if False else {'Vector':mp,'Scale':sc,'Detail':det,'Roughness':rough,'Distortion':dist})
    big=noise(.02,det=4); mid=noise(.11,(1,1,.6),7,.62,.4); streak=noise(.16,(1,1,.07),7,.65,.3); fine=noise(.9,det=8,rough=.7); band=noise(.10,(.10,.10,2.2),6,.6,.5)
    c=t.mix(t.ramp(mid,.33,.70),(.205,.192,.185,1),(.375,.350,.325,1)); c=t.mix(t.math('MULTIPLY',t.ramp(big,.48,.72),.50),c,(.43,.315,.225,1)); c=t.mix(t.math('MULTIPLY',t.ramp((t.attr('pale'),2),.42,.72),.42),c,(.52,.475,.42,1)); c=t.mix(t.math('MULTIPLY',t.ramp((t.attr('pale'),2),.50,.28),.40),c,(.185,.170,.165,1))
    c=t.mix(t.math('MULTIPLY',t.ramp(band,.50,.64),.34),c,(.50,.45,.40,1)); c=t.mix(t.math('MULTIPLY',t.ramp(band,.46,.34),.30),c,(.19,.165,.15,1)); wall=t.math('MULTIPLY',t.ramp(streak,.50,.66),.72); c=t.mix(wall,c,(.080,.078,.082,1))
    c=t.mix(t.math('MULTIPLY',t.ramp(fine,.54,.72),.32),c,(.62,.585,.54,1)); c=t.mix(t.math('MULTIPLY',t.ramp(fine,.47,.30),.38),c,(.13,.115,.105,1))
    nz=t.n('ShaderNodeSeparateXYZ',{0:(geo,3)}); gr=t.math('MULTIPLY',(t.attr('green'),2),t.ramp(noise(.35,det=6),.34,.54)); gc=t.mix(t.ramp(noise(.6),.35,.65),(.045,.070,.022,1),(.150,.150,.050,1)); c=t.mix(gr,c,gc)
    b1=t.n('ShaderNodeBump',{'Strength':.95,'Distance':1.1,'Height':noise(1.0,(1,1,.55),10,.74,.2)}); vo=t.n('ShaderNodeTexVoronoi',{'Vector':t.n('ShaderNodeMapping',{'Vector':(t.n('ShaderNodeVectorMath',{0:pos,1:(t.n('ShaderNodeVectorMath',{0:(noise(.5,det=5),1),1:(1.6,1.6,1.6)},operation='MULTIPLY'),0)}),0),3:(1,1,.30)}),'Scale':.42},feature='DISTANCE_TO_EDGE'); gate=t.ramp(noise(.13,(1,1,.5),4),.44,.58); hair=t.math('MULTIPLY',t.ramp(vo,.035,0.),gate); c=t.mix(t.math('MULTIPLY',hair,.75),c,(.045,.040,.040,1)); b1=t.n('ShaderNodeBump',{'Strength':.8,'Distance':-.6,'Height':hair,'Normal':b1}); b2=t.n('ShaderNodeBump',{'Strength':.55,'Distance':.6,'Height':noise(1.,(.14,.14,3.2),6,.65,.3),'Normal':b1})
    d=t.n('ShaderNodeBsdfDiffuse',{'Color':c,'Roughness':.7} if far else {'Color':c,'Roughness':.7,'Normal':b2}); t.n('ShaderNodeOutputMaterial',{0:d}); return m
def flat_mat(n,c,c2=None):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=NT(m.node_tree)
    if c2: o=t.n('ShaderNodeObjectInfo'); c=t.mix((o,5),c+(1,),c2+(1,))
    else: c=c+(1,)
    d=t.n('ShaderNodeBsdfDiffuse',{'Color':c}); t.n('ShaderNodeOutputMaterial',{0:d}); return m
ROCK=rock_mat(); ROCKF=rock_mat(True); PINE=flat_mat('pine',(.045,.085,.032),(.115,.135,.045))
# ---------------- pines
def pine(seed,flat):
    r=np.random.default_rng(seed); V=[];Q=[]
    def tri(a,b,c): k=len(V); V.extend([a,b,c]); Q.append([k,k+1,k+2])
    for k in range(5): a=k*1.2566; tri((.03*math.cos(a),.03*math.sin(a),-.1),(.03*math.cos(a+1.26),.03*math.sin(a+1.26),-.1),(0,0,.95))
    for L in range(11 if not flat else 7):
        h=.16+.80*(L/(10. if not flat else 6.)); R=(.30*(1-h)+.035) if not flat else .30*math.sin(math.pi*min(1,.25+h*.72))
        for b in range(8):
            a=r.random()*6.28; rr=R*(.55+.65*r.random()); c,s=math.cos(a),math.sin(a); dz=(-.06 if not flat else .02)-.05*r.random(); o=np.array([0,0,h+r.normal()*.015]); e=np.array([c*rr,s*rr,h+dz])
            for q in range(9):
                f=.15+.85*(q/8.); pp=o+(e-o)*f; w=.085*(1.15-f*.6); ang=a+r.normal()*1.1; d=np.array([math.cos(ang),math.sin(ang),r.normal()*.35])*w; u=np.array([-math.sin(ang),math.cos(ang),r.normal()*.3])*w*.55; tri(pp-u,pp+u,pp+d*1.7)
                tri(pp-d*.5+[0,0,.01],pp+d*.5+[0,0,.01],pp+[0,0,w*.9])
    V=np.array(V); o=raw_mesh('pine%d'%seed,V,np.array(Q),PINE,smooth=False); o.location=(0,-500,-5000); return o
PINES=[pine(i,i>=3) for i in range(6)]; Ninst=0
def plant(P,H,Y):
    global Ninst
    B=bl(P)
    for i in range(len(P)):
        s=PINES[rng.integers(6)]; o=bpy.data.objects.new('p',s.data); o.location=B[i]; o.scale=(H[i]*(.8+.5*rng.random()),)*2+(H[i],); o.rotation_euler=(rng.normal()*.07,rng.normal()*.07,rng.random()*6.28); sc.collection.objects.link(o)
    Ninst+=len(P)
FOOT=[]
# ---------------- one rock column
# A tower is a stack of joint-bounded blocks: vertical joints in plan (three sizes), beds in height. A block is there or gone as a whole, so walls are flat, ledges are level and cracks are real gaps.
import openvdb
def plan(X,Z,s,seed,jit=.80):   # fracture cells in plan: id, centre x, centre z, distance to the joint
    qx=X/s;qz=Z/s;ix=np.floor(qx).astype(np.int64);iz=np.floor(qz).astype(np.int64);d1=np.full(X.shape,99,F32);d2=d1.copy();I=np.zeros(X.shape,np.uint32);CX=np.zeros(X.shape,F32);CZ=CX.copy()
    for dx in(-1,0,1):
        for dz in(-1,0,1):
            h=hsh(ix+dx,iz+dz,ix*0,seed);x=ix+dx+.5+(r01(h,1)-.5)*jit;z=iz+dz+.5+(r01(h,2)-.5)*jit;d=np.hypot(x-qx,z-qz).astype(F32);m=d<d1;d2=np.where(m,d1,np.minimum(d2,d));d1=np.where(m,d,d1);I=np.where(m,h,I);CX=np.where(m,x*s,CX);CZ=np.where(m,z*s,CZ)
    return I,CX.astype(F32),CZ.astype(F32),((d2-d1)*s*.5).astype(F32)
def column(cx,cz,top,Rb,seed,bottom=-175.,squash=1.,lean=(0,0),fine=1.,sharp=.55,trees=1.,amp=1.):
    r=np.random.default_rng(seed*7+1); D=math.hypot(cx,cz); vx=max(1.2*D/F/max(DET,.05),.1); H=top-bottom; HV=top+120.; ext=Rb*1.5; n=int(2*ext/vx)+2; ny=int((H+6)/vx)
    ax=((np.arange(n)+.5)*vx-ext).astype(F32); X,Z=np.meshgrid(ax,ax,indexing='ij'); a=.45+r.normal()*.12; ca,sa=math.cos(a),math.sin(a); U=(X*ca-Z*sa)+seed*131.; V=(X*sa+Z*ca)+seed*77.
    pins=[(0.,0.,0.,Rb,HV)]
    for i in range(7): t=r.random()*6.283; q=Rb*(.30+.55*r.random()); dr=HV*(.07+.60*r.random()**.9)*(q/Rb/.6)**.5; pins.append((q*math.cos(t),q*math.sin(t),dr,Rb*(.26+.24*r.random()),HV-dr))
    sizes=[max(Rb*.46,5.),max(Rb*.20,2.6),max(Rb*.075,1.2)]; scl=Rb/30.
    # main stages: the joint pattern changes at each great ledge
    ed=[-10.]; 
    while ed[-1]<H+10: ed.append(ed[-1]+Rb*(.8+1.3*r.random()))
    maps=[]
    for k in range(len(ed)):
        L=[]
        for q,s in enumerate(sizes):
            I,c1,c2,e=plan(U,V,s,seed*50+q*7+(k//(3 if q==0 else 1))*13); c1-=seed*131.;c2-=seed*77.; xx=c1*ca+c2*sa; zz=-c1*sa+c2*ca; tk=s*([1.9,2.2,2.0][q])*(.55+.9*r01(I,3)); L.append((I,xx,zz,e,tk,r01(I,4)*tk))
        maps.append(L)
    fam=[]
    for (dip,sl,am_) in((52,Rb*.30,3.6),(38,Rb*.12,1.5),(66,Rb*.17,2.2)): q=r.random()*6.283; dp=math.radians(dip+r.normal()*6); fam.append((math.sin(dp)*math.cos(q),math.cos(dp),math.sin(dp)*math.sin(q),sl,am_,int(r.integers(9999))))
    occ=np.zeros((n,ny,n),F32); tint=np.zeros((n,ny,n),np.uint8)
    lay=np.cumsum(.9+3.2*np.random.default_rng(77).random(400)**2.)-20; lh=np.random.default_rng(78).random(401)
    def slab(j):
        h=(j+.5)*vx-5.; k=max(np.searchsorted(ed,h)-1,0); W=[.20,.42,.28,.10]; px_=X*W[0];pz_=Z*W[0];ph=np.full(X.shape,h*W[0],F32); add=0.; tn=0.; cr=0.
        for q,(I,xx,zz,e,tk,of) in enumerate(maps[k]):
            b=np.floor((h+of)/tk); bh=(b+.5)*tk-of; px_=px_+xx*W[q+1];pz_=pz_+zz*W[q+1];ph=ph+bh*W[q+1]; rn=r01(hsh(I.astype(np.int64),b.astype(np.int64)+50,I.astype(np.int64)*0,seed+q)); add=add+(rn-.5)*[9.,3.4,.8][q]*scl
            g=[.60,.26,0.][q]*max(scl,.5); cr=np.maximum(cr,np.where(e<g,[7.5,2.4,0.][q]*scl,0.)); hb=np.abs((h+of)/tk-np.round((h+of)/tk))*tk; cr=np.maximum(cr,np.where(hb<[.22,.16,.12][q],[1.1,.6,.3][q]*scl,0.)); tn=tn+rn*[.35,.35,.3][q]
        # slanting fractures: slabs broken off along two dipping planes
        for (nx_,nh,nz_,sl,am_,sd) in fam:
            u=(X*nx_+h*nh+Z*nz_)/sl; b=np.floor(u); g0=maps[k][0][0].astype(np.int64)&1023; add=add+(r01(hsh(b.astype(np.int64)+99,g0,b.astype(np.int64)*0,sd))-.5)*am_*scl
        hy=h+maps[k][0][5]*.12; li=np.searchsorted(lay,hy); add=add+(lh[np.minimum(li,400)]-.5)*1.5*scl
        f=np.full(X.shape,1e9,F32)
        for (qx,qz,dr,R,hv) in pins:
            y=ph-dr; ra=np.where(y>0,R*(.07+.93*np.clip(y/hv,0,1.2)**(sharp*1.35)),y*1.2); f=np.minimum(f,np.hypot(px_-qx,(pz_-qz)/squash)-ra)
        own=f+add*np.clip(ph/(Rb*.7),.12,1); lo=np.full(X.shape,1e9,F32)
        for (qx,qz,dr,R,hv) in pins: y=h-dr; lo=np.minimum(lo,np.hypot(X-qx,(Z-qz)/squash)-(R*(.07+.93*np.clip(y/hv,0,1.2)**(sharp*1.35)) if y>0 else y*1.2))
        o=(own+cr<0)|((lo<-7.5*scl)&(h>Rb*.5)); o[0]=o[-1]=False;o[:,0]=o[:,-1]=False; jy=ny-1-j; occ[:,jy,:]=o if 0<jy<ny-1 else 0; tint[:,jy,:]=np.clip(tn*255,0,255)
    with ThreadPoolExecutor(12) as ex: list(ex.map(slab,range(ny)))
    def bl1(A,ax_):
        B=np.moveaxis(A,ax_,0); C=B.copy(); 
        def go(a,b): C[a:b]=.5*B[a:b]+.25*B[a-1:b-1]+.25*B[a+1:b+1]
        m=len(B); c=[(max(i,1),min(i+32,m-1)) for i in range(0,m,32)]
        with ThreadPoolExecutor(12) as ex: list(ex.map(lambda q:go(*q),c))
        return np.moveaxis(C,0,ax_)
    # drop blocks that touch nothing: walk up, then down, spreading sideways through solid rock
    A=occ[1::3,1::3,1::3]>.5; K=np.zeros_like(A); K[:,:2]=A[:,:2]
    for it in range(2):
        for j in (range(2,A.shape[1]) if it==0 else range(A.shape[1]-2,-1,-1)):
            c=(K[:,j]|K[:,j-1 if it==0 else j+1])&A[:,j]; m=-1
            while c.sum()!=m: m=c.sum(); e=c.copy(); e[1:]|=c[:-1]; e[:-1]|=c[1:]; e[:,1:]|=c[:,:-1]; e[:,:-1]|=c[:,1:]; c=e&A[:,j]
            K[:,j]=c
    for ax_ in(0,1,2): K=K|np.roll(K,1,ax_)|np.roll(K,-1,ax_)
    K=np.repeat(np.repeat(np.repeat(K,3,0),3,1),3,2)[:n,:ny,:n]; pad=[(0,occ.shape[i]-K.shape[i]) for i in range(3)]; occ*=np.pad(K,pad); del A,K
    solid=occ>.5; B=occ
    for ax_ in(0,1,2): B=bl1(B,ax_)
    g=openvdb.FloatGrid(1.); g.copyFromArray(np.ascontiguousarray(.5-B,dtype=F32)); pts,tri,quad=g.convertToPolygons(isovalue=0.,adaptivity=0.); del B,occ
    q=np.asarray(quad).astype(np.int64); P=np.asarray(pts).astype(np.float64); ij=np.clip(np.round(P).astype(int),2,np.array([n,ny,n])-3)
    def normals(P):
        fn=np.cross(P[q[:,2]]-P[q[:,0]],P[q[:,3]]-P[q[:,1]]); N=np.stack([sum(np.bincount(q[:,k],fn[:,c],len(P)) for k in range(4)) for c in range(3)],1); return N/(np.linalg.norm(N,axis=1,keepdims=True)+1e-9)
    N=normals(P); mid=solid[np.clip((P-N*1.5).round().astype(int),0,[n-1,ny-1,n-1])[:,0],np.clip((P-N*1.5).round().astype(int),0,[n-1,ny-1,n-1])[:,1],np.clip((P-N*1.5).round().astype(int),0,[n-1,ny-1,n-1])[:,2]].mean()
    if mid<.5: N=-N; q=q[:,::-1]
    # faces turned away from both camera and sun are never seen and cast nothing new
    C=P*vx+np.array([cx-ext,bottom,cz-ext]); see=((N*-C).sum(1)/np.linalg.norm(C,axis=1)>-.35)|((N*SUN).sum(1)>-.25); see&=C[:,1]>-168; q=q[see[q].any(1)]; use=np.zeros(len(P),bool); use[q]=True; mp=np.cumsum(use)-1; q=mp[q]; P=P[use]; N=N[use]; ij=ij[use]; del C,see,use,mp
    ii=np.clip((P-N*2).round().astype(int),0,[n-1,ny-1,n-1]); tn=tint[ii[:,0],ii[:,1],ii[:,2]]/255.
    # is there a real ledge under this point?
    rr=max(int(1.0/vx),1); flat=np.ones(len(P),bool)
    for (sx,sz) in((1,0),(-1,0),(0,1),(0,-1)): flat&=solid[np.clip(ij[:,0]+sx*rr,0,n-1),np.maximum(ij[:,1]-rr,0),np.clip(ij[:,2]+sz*rr,0,n-1)]
    for up in(2,5): flat&=~solid[ij[:,0],np.minimum(ij[:,1]+int(up/vx),ny-1),ij[:,2]]
    up_=N[:,1].copy(); P=np.stack([P[:,0]*vx-ext+.5*vx,P[:,1]*vx+bottom-1,P[:,2]*vx-ext+.5*vx],1)
    G=P+[cx,0,cz]; am=min(1.,scl); side=1-np.abs(N[:,1])
    disp=(fbm(G/4.5,6,33,.62)-.5)*.65*am+(fbm(G/np.array([1.3,5.,1.3]),4,37,.55,True)-.4)*.40*am*side+(fbm(G/np.array([9.,.55,9.]),3,39,.5)-.5)*.45*am*side; P=P+N*disp[:,None]
    P[:,1]+=.075*P[:,0]+.03*P[:,2]; k=np.clip((P[:,1]-bottom)/H,0,1); P+=np.stack([cx+lean[0]*k,k*0,cz+lean[1]*k],1); N=normals(P); N=N if (N[:,1]*up_).mean()>0 else -N
    green=sm(.55,.85,N[:,1])*(.35+.65*flat); area=vx*vx
    raw_mesh('col%d'%seed,bl(P),q,ROCK,{'crack':np.zeros(len(P)),'green':green,'pale':tn})
    if trees>0:
        w=(flat*sm(.6,.85,N[:,1])+.004*(up_>.0))*(P[:,1]>-125)*(fbm(P/15.,3,71)>.42)*area; m=int(min(w.sum()*.075*trees,420))
        if m>0: i=rng.choice(len(P),m,p=w/w.sum()); hgt=(2.6+6.0*rng.random(m)**1.8)*np.clip(D/600,.8,1.4); plant(P[i]-[0,.3,0],hgt,None)
    S=solid[:,min(max(int((-100-bottom)/vx),0),ny-1),:]; ang=np.linspace(-math.pi,math.pi,160,endpoint=False); th=np.arctan2(Z,X); rad=np.hypot(X,Z)*S; bi=np.clip(((th+math.pi)/6.28319*160).astype(int),0,159); R_=np.zeros(160); np.maximum.at(R_,bi.ravel(),rad.ravel()); R_=np.maximum(R_,Rb*.3)
    FOOT.append((np.stack([cx+R_*np.cos(ang),cz+R_*np.sin(ang)],1),top,D)); print('column',seed,(n,ny),len(P),round(time.time()-T0,1),flush=True)
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'cloudsea_layout.py'),encoding='utf8').read())
# ---------------- bounce from the cloud deck (never seen by the camera)
import mathutils
cl=flat_mat('deck',(.80,.80,.82)); pl=raw_mesh('deck',np.array([[-9000,-500,-135.],[9000,-500,-135.],[9000,20000,-135.],[-9000,20000,-135.]]),np.array([[0,1,2,3]]),cl); pl.visible_camera=False
print('built',Ninst,'pines',round(time.time()-T0,1),flush=True)
import pickle; pickle.dump(FOOT,open(OUT+'foot.pkl','wb'))
bpy.ops.wm.save_as_mainfile(filepath=OUT+'rock.blend',compress=False); print('saved',round(time.time()-T0,1))
