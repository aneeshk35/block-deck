"""cloudsea foreground, the flowered slope across the two screens:
bash tools/blender.sh blend/cloudsea_meadow.py build <amount 0-1>      (CPU)
bash tools/gpu.sh bash tools/blender.sh blend/cloudsea_meadow.py shoot <spp>"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cloudsea_lib import *; from bdl import *
OUT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/renders/cloudsea/'; T0=time.time(); rng=np.random.default_rng(3)
Z0,Z1=4.2,27.
def ys(x): d=x-1090; return np.where(d>0,1338+205*(np.abs(d)/680)**1.5,1338+590*(np.abs(d)/600)**1.45)
def ground(x,z):   # x = canvas pixel column, z = metres forward -> look space point
    k=np.clip((z-Z0)/(Z1-Z0),0,1.6); y=ys(x)+(2250-ys(x))*np.clip(1-k,0,1)**2.1+np.maximum(k-1,0)*900
    X=(x-PCX)/F*z; Y=-(y-PCY)/F*z; q=np.stack([X,z,X*0],1); return np.stack([X,Y+(fbm(q/2.6,4,5)-.5)*.75*np.clip(z/12,.3,1)+(fbm(q/.5,3,9)-.5)*.10,z],1)
if sys.argv[1]=='build':
    A=float(sys.argv[2]); clear()
    def leaf(name,node):
        m=bpy.data.materials.new(name); m.use_nodes=True; t=NT(m.node_tree); c=node(t); d=t.n('ShaderNodeBsdfDiffuse',{'Color':c}); tr=t.n('ShaderNodeBsdfTranslucent',{'Color':c}); g=t.n('ShaderNodeBsdfGlossy',{'Roughness':.45,'Color':(.9,.9,.9,1)}); a=t.n('ShaderNodeMixShader',{0:.38,1:d,2:tr}); b=t.n('ShaderNodeMixShader',{0:.035,1:a,2:g}); t.n('ShaderNodeOutputMaterial',{0:b}); return m
    grass=leaf('grass',lambda t:t.mix((t.attr('dry'),2),t.mix((t.attr('h'),2),(.022,.045,.012,1),(.125,.185,.045,1)),t.mix((t.attr('h'),2),(.07,.055,.022,1),(.42,.33,.15,1))))
    petal=leaf('petal',lambda t:(t.attr('col'),1)); soil=leaf('soil',lambda t:(.030,.032,.014,1))
    n=500; xs=np.linspace(250,2750,n); zs=np.linspace(Z0-.8,Z1*1.3,n); gx,gz=np.meshgrid(xs,zs); grid_mesh('soil',ground(gx.ravel(),gz.ravel()),n,n,False,soil)
    def scatter(n,p=1.): z=np.exp(rng.uniform(np.log(Z0),np.log(Z1*1.04),n)); x=rng.uniform(300,2650,n); return x,z
    # grass: single curved blades in tufts, combed by the wind to the right
    N=int(880000*A); x,z=scatter(N); P=ground(x,z); q=np.stack([P[:,0],P[:,2],P[:,0]*0],1); tuft=fbm(q/.55,3,40); field=fbm(q/3.,3,41); keep=rng.random(N)<sm(.25,.62,tuft)*.85+.15; P=P[keep];tuft=tuft[keep];field=field[keep];N=len(P); z=P[:,2]
    ht=(.10+.34*sm(.35,.72,tuft)+.10*rng.random(N))*(.75+.55*field)*(1+.35*(rng.random(N)<.08)); wd=np.maximum(.0045+.004*rng.random(N),.00042*z); an=rng.normal(.1,1.0,N); ln=ht*(.25+.55*rng.random(N)); D=np.stack([np.cos(an),np.zeros(N),np.sin(an)],1); face=rng.random(N)*6.28; S=np.stack([np.cos(face),np.zeros(N),np.sin(face)],1)
    V=[];hh=[]
    for k,(f,w) in enumerate(((0,1.),(.35,.95),(.68,.68),(1,.06))):
        c=P+D*(ln*f*f)[:,None]+np.stack([0*ht,ht*(f-.22*f*f)-.01,0*ht],1)
        V+= [c-S*(wd*w)[:,None],c+S*(wd*w)[:,None]]; hh+=[np.full(N,f)]*2
    V=np.stack(V,1).reshape(-1,3); hh=np.stack(hh,1).ravel(); b=np.arange(N)[:,None]*8; Q=np.concatenate([b+np.array([[2*k,2*k+1,2*k+3,2*k+2]]) for k in range(3)]); dry=np.repeat(np.clip(sm(.42,.75,field)*.55+(rng.random(N)<.16)*.7,0,1),8); bend=np.repeat(ht,8)*hh**1.5
    raw_mesh('grass',bl(V),Q,grass,{'h':hh,'dry':dry,'bend':bend})
    # flowers: three kinds in drifts
    kinds=[((.92,.88,.80),.030,10,.35),((.95,.62,.06),.024,7,.7),((.55,.26,.72),.026,6,.5),((.92,.36,.42),.024,6,.5)]
    V=[];Q=[];C=[];B=[];nv=0
    for ki,(col,R,np_,cup) in enumerate(kinds):
        M=int([7400,6500,5100,2300][ki]*A); x,z=scatter(M*3); P=ground(x,z); q=np.stack([P[:,0],P[:,2],P[:,0]*0+ki*9],1); k=sm(.50,.68,fbm(q/1.7,3,60+ki))*.9+.04; i=np.nonzero(rng.random(len(P))<k)[0][:M]; P=P[i]; M=len(P); z=P[:,2]; h=.24+.26*rng.random(M); r=np.maximum(R*(.8+.5*rng.random(M)),.0011*z); ln=rng.normal(.05,.05,(M,2)); T=P+np.stack([ln[:,0],h,ln[:,1]],1)
        nr=np.stack([rng.normal(-.35,.35,M),np.ones(M)*.8,rng.normal(-.55,.35,M)],1); nr/=np.linalg.norm(nr,axis=1,keepdims=True); u=np.cross(nr,[0,0,1.]); u/=np.linalg.norm(u,axis=1,keepdims=True); v=np.cross(nr,u); tint=col*(1+rng.normal(0,.07,(M,3)))
        def quad(a,b,c,d,cl):
            global nv
            V.append(np.stack([a,b,c,d],1).reshape(-1,3)); Q.append(np.arange(len(a)*4).reshape(-1,4)+nv); nv+=len(a)*4; C.append(np.repeat(cl,4,0)); B.append(np.repeat(h,4))
        w=np.maximum(.003,.0004*z)[:,None]; e=np.array([[1.,0,0]]); quad(P-e*w,P+e*w,T+e*w*.7,T-e*w*.7,np.tile([[.05,.09,.025]],(M,1)))
        for p in range(np_):
            a=2*math.pi*p/np_+rng.random(M)*.25; dr=u*np.cos(a)[:,None]+v*np.sin(a)[:,None]; sd=-u*np.sin(a)[:,None]+v*np.cos(a)[:,None]; r_=r[:,None]; ww=r_*2.6/np_; tip=T+dr*r_+nr*r_*cup*.6; md=T+dr*r_*.6+nr*r_*cup*.3; quad(T+dr*r_*.12,md+sd*ww*.62,tip,md-sd*ww*.62,tint*(.85+.3*rng.random((M,1))))
        a_=r[:,None]*.27; cc=np.tile([[.90,.50,.05]] if ki!=1 else [[.45,.22,.03]],(M,1)); t2=T+nr*a_*.6; quad(t2-u*a_,t2-v*a_,t2+u*a_,t2+v*a_,cc)
    raw_mesh('flowers',bl(np.concatenate(V)),np.concatenate(Q),petal,{'col':np.concatenate(C),'bend':np.concatenate(B)},smooth=False)
    # a few weathered boulders
    st=bpy.data.materials.new('stone'); st.use_nodes=True; t=NT(st.node_tree); g=t.n('ShaderNodeNewGeometry'); no=t.n('ShaderNodeTexNoise',{'Vector':(g,0),'Scale':7.,'Detail':9.,'Roughness':.7}); li=t.n('ShaderNodeTexNoise',{'Vector':(g,0),'Scale':3.2,'Detail':8.,'Roughness':.75}); c=t.mix(t.ramp(no,.35,.65),(.15,.13,.115,1),(.46,.40,.34,1)); c=t.mix(t.math('MULTIPLY',t.ramp(li,.54,.62),.6),c,(.42,.40,.27,1)); bu=t.n('ShaderNodeBump',{'Strength':.6,'Distance':.03,'Height':no}); t.n('ShaderNodeOutputMaterial',{0:t.n('ShaderNodeBsdfDiffuse',{'Color':c,'Normal':bu})})
    for i,(bx,bz,R) in enumerate(((1235,20,.62),(1330,21.5,.40),(905,14,.36),(1480,23,.5),(1165,11.5,.20),(700,10,.24),(1010,22,.34))):
        n=420; th,ph=np.meshgrid(np.linspace(0,2*math.pi,n,endpoint=False),np.linspace(.01,math.pi-.01,n)); d=np.stack([np.sin(ph)*np.cos(th),np.cos(ph)*.72,np.sin(ph)*np.sin(th)],-1).reshape(-1,3); o=ground(np.array([float(bx)]),np.array([float(bz)]))[0]; p=d*R; r2=np.zeros(len(p))
        for k,s in enumerate((.9,.42,.18)): rn,vv,e=cells(p/(R*s)+i*7+k*3,80+k); r2+=((rn[:,0]-.5)*1.1+(vv*(rn-.5)*2).sum(1))*R*s*.30-(1-sm(0,.06,e))*R*s*.05
        r2+=(fbm(p/(R*.12),5,88)-.5)*R*.10; grid_mesh('b%d'%i,p+d*r2[:,None]+o+[0,R*.12,0],n,n,True,st)
    bpy.ops.wm.save_as_mainfile(filepath=OUT+'meadow.blend'); print('built',N,'blades',round(time.time()-T0,1))
else:
    bpy.ops.wm.open_mainfile(filepath=OUT+'meadow.blend'); sc=setup(spp=int(sys.argv[2])); r=sc.render; r.use_border=True; r.use_crop_to_border=True; r.border_min_x,r.border_max_x=400/3000,2560/3000; r.border_min_y,r.border_max_y=0,690/1920; sc.cycles.max_bounces=6
    add_sky(1.); add_sun(5.2,(1.,.60,.33)); A=render(OUT+'meadow.exr')
    m=bpy.data.materials.new('bend'); m.use_nodes=True; t=NT(m.node_tree); e=t.n('ShaderNodeEmission',{0:(1,1,1,1),1:(t.attr('bend'),2)}); t.n('ShaderNodeOutputMaterial',{0:e}); d=bpy.data.materials.new('b2'); sc.view_layers[0].material_override=m; sc.cycles.samples=24; sc.cycles.use_denoising=False; B=render(OUT+'bend.exr')
    dm=dist_mat(); sc.view_layers[0].material_override=dm; D=render(OUT+'mdist.exr'); al=A[...,3]; dist=D[...,0]/np.maximum(al,.05); bend=np.clip(B[...,0]/np.maximum(dist,3)*F/60,0,1)   # blade height in pixels /60
    np.savez(OUT+'meadow.npz',col=A[...,:3].astype(np.float16),alpha=al.astype(np.float16),bend=bend.astype(np.float16)); save_png(OUT+'meadow.png',film(A[...,:3]*1.15+(1-al[...,None])*np.array([.55,.5,.55]))); print(A.shape,bend.max(),round(time.time()-T0,1))
