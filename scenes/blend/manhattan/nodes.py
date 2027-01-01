# tiny expression layer over shader nodes: write maths, get nodes
import bpy
class V:
    nt=None
    def __init__(s,x): s.x=x
    def __add__(a,b): return m('ADD',a,b)
    def __radd__(a,b): return m('ADD',b,a)
    def __sub__(a,b): return m('SUBTRACT',a,b)
    def __rsub__(a,b): return m('SUBTRACT',b,a)
    def __mul__(a,b): return m('MULTIPLY',a,b)
    __rmul__=__mul__
    def __truediv__(a,b): return m('DIVIDE',a,b)
    def __rtruediv__(a,b): return m('DIVIDE',b,a)
    def __neg__(a): return m('MULTIPLY',a,-1.)
    def __gt__(a,b): return m('GREATER_THAN',a,b)
    def __lt__(a,b): return m('LESS_THAN',a,b)
def new(t): return V.nt.nodes.new(t)
def put(sock,v):
    if isinstance(v,V): V.nt.links.new(v.x,sock)
    else:
        try: sock.default_value=v
        except Exception: sock.default_value=(*v,1.)
def m(op,*a):
    n=new('ShaderNodeMath'); n.operation=op
    for i,v in enumerate(a): put(n.inputs[i],v)
    return V(n.outputs[0])
floor=lambda a:m('FLOOR',a); absv=lambda a:m('ABSOLUTE',a); mn=lambda a,b:m('MINIMUM',a,b); mx=lambda a,b:m('MAXIMUM',a,b); mod=lambda a,b:m('FLOORED_MODULO',a,b); expv=lambda a:m('EXPONENT',a); sinv=lambda a:m('SINE',a)
def sel(c,a,b): # c ? a : b  (numbers)
    n=new('ShaderNodeMix'); n.data_type='FLOAT'; n.clamp_factor=True; put(n.inputs[0],c); put(n.inputs[2],b); put(n.inputs[3],a); return V(n.outputs[0])
def cmix(f,a,b):
    n=new('ShaderNodeMix'); n.data_type='RGBA'; put(n.inputs[0],f); put(n.inputs[6],a); put(n.inputs[7],b); return V(n.outputs[2])
def cscale(c,f): n=new('ShaderNodeVectorMath'); n.operation='SCALE'; put(n.inputs[0],c); put(n.inputs['Scale'],f); return V(n.outputs[0])
def vec(a,b,c): n=new('ShaderNodeCombineXYZ'); [put(n.inputs[i],v) for i,v in enumerate((a,b,c))]; return V(n.outputs[0])
def split(v): n=new('ShaderNodeSeparateXYZ'); put(n.inputs[0],v); return [V(n.outputs[i]) for i in range(3)]
def hash4(a,b,c):
    n=new('ShaderNodeTexWhiteNoise'); n.noise_dimensions='3D'; put(n.inputs[0],vec(a+.5,b+.5,c)); r=split(V(n.outputs['Color'])); return [V(n.outputs['Value'])]+r
def noise(a,b,c,det=0.):
    n=new('ShaderNodeTexNoise'); put(n.inputs['Vector'],vec(a,b,c)); n.inputs['Scale'].default_value=1.; n.inputs['Detail'].default_value=det; return V(n.outputs[0])
def ss(a,b,x): n=new('ShaderNodeMapRange'); n.interpolation_type='SMOOTHSTEP'; put(n.inputs[0],x); put(n.inputs[1],a); put(n.inputs[2],b); return V(n.outputs[0])
def attr(k,out='Vector'): n=new('ShaderNodeAttribute'); n.attribute_name=k; return V(n.outputs[out])
def dot(a,b): n=new('ShaderNodeVectorMath'); n.operation='DOT_PRODUCT'; put(n.inputs[0],a); put(n.inputs[1],b); return V(n.outputs['Value'])
def campath(): return V(new('ShaderNodeLightPath').outputs['Is Camera Ray'])
def geo(k): return V(new('ShaderNodeNewGeometry').outputs[k])

def value(x): n=new('ShaderNodeValue'); n.outputs[0].default_value=x; return V(n.outputs[0]),n.outputs[0]
def cadd(a,b): n=new('ShaderNodeVectorMath'); n.operation='ADD'; put(n.inputs[0],a); put(n.inputs[1],b); return V(n.outputs[0])
def cmul(a,b): n=new('ShaderNodeVectorMath'); n.operation='MULTIPLY'; put(n.inputs[0],a); put(n.inputs[1],b); return V(n.outputs[0])
def facade(p):
    """building skin: rooms seen in depth behind each window, piers and spandrels, stained stone, plant floors, shops, floodlight. returns gains and the window id"""
    u,v,_=split(attr('UV')); cw,ch,ww=split(attr('A')); lit,temp,style=split(attr('B')); sd,span,wh=split(attr('C')); fz,gz,mech=split(attr('E')); W=attr('W','Color'); FC=attr('FC','Color'); fgr,shop,far=split(attr('H'))
    h=v-gz; iu,iv=floor(u/cw),floor(h/ch); fx,fy=u-iu*cw,h-iv*ch; N=geo('True Normal'); nx,ny,nz=split(N); ix,iy,iz=split(geo('Incoming')); ix,iy,iz=-ix,-iy,-iz
    y0=ch*(1.-wh)*.6; ww_=cw*ww; x0=(cw-ww_)*.5; hh=ch*wh; x=(fx-x0)/mx(ww_,.01); y=(fy-y0)/hh; upr=absv(nz)<.5
    lat=(mech>.5)*(mech<6.); pl=(mech>6.)*mx(absv(mod(iv,mech)-mech*.62)<1.,0.)*(iv>3.)
    win=(x>0.)*(x<1.)*(y>0.)*(y<1.)*upr*(ww>.02)*(1.-pl); strip=(x>0.)*(x<1.)*(1.-win)*(ww>.02)*upr
    fr=mx(absv(x-.5)*ww_<.04,absv(y-.70)*hh<.035)*(ww<.85); glass=win*(1.-fr)
    cr=(v>fz)*(ww>.9)*(fgr>20.); a=hash4(iu,iv,sd*97.); b=hash4(iu,iv,sd*97.+31.); gg=hash4(floor(iu/mx(3.,floor(4.+sd*7.))),iv,sd*97.+11.); g=gg[0]; fl=hash4(floor(iv/2.),0.,sd*97.+7.)[0]
    n=noise(u*.15,v*.025,sd*50.)*.5+noise(u*1.3,v*.12,sd*50.)*.5
    joint=mn(fy,ch-fy)<.06
    base=cscale(W,(.55+.9*n)*sel(joint,.6,1.)); base=cmix(strip*span,base,(.030,.032,.037)); base=cmix(pl,base,cscale((.085,.09,.10),.4+1.2*(mod(fy,.6)>.25))); base=cmix(win,base,(.008,.011,.015))
    put(p.inputs['Base Color'],base); put(p.inputs['Roughness'],sel(glass,.05,.45+.2*n)); put(p.inputs['IOR'],1.02+(sel(glass*(ww>.8),2.5,1.45)-1.02)*ss(.03,.16,absv(ix*nx+iy*ny+iz*nz)))
    big=hash4(floor(iv/7.),floor(iu/13.),sd*97.+77.)[0]; dens=lit*(.35+1.3*big)
    on=sel(style>.5,sel(mx(fl<dens*.62,g<dens*.42),a[0]<.93,a[0]<dens*.10),a[0]<dens*(.5+1.*g))*glass*(1.-cr*(a[1]>.10))
    tx,ty=-ny,nx; dx=ix*tx+iy*ty; dz=mx(-(ix*nx+iy*ny),.001); D=ch*(1.1+.9*a[1]); tz=D/dz; adx=mx(absv(dx),.0001); tX=sel(dx>0.,cw-fx,fx)/adx; ady=mx(absv(iz),.0001); tY=sel(iz>0.,ch-fy,fy)/ady
    tm=mn(tz,mn(tX,tY)); hx,hy,hz=fx+dx*tm,fy+iz*tm,dz*tm
    dim=expv(-hz/(D*1.3))*.4+.35; isY=(tY<mn(tz,tX)+.0001); isZ=(tz<mn(tX,tY)+.0001)
    res=style<.5; ceil=dim*1.4+(absv(hx/cw-.5)<.32)*(mod(hz*1.1,1.)>.55)*3.0; qq=hash4(floor(hx*1.4),iu,sd*7.+iv)[0]
    back=dim*sel(hy<ch*sel(res,.22+.38*qq,.13+.12*qq),sel(res,.28,.72),1.)*sel((qq>.8)*res*(hy>ch*.45)*(hy<ch*.75),2.1,1.)
    sh=sel(isY,sel(iz>0.,ceil,dim*.55),sel(isZ,back,dim*.75));     bl=(b[0]-.5)/.5; sh=sel(res*(b[0]>.5)*(y>1.-bl),.40,sh); cx=.12+.3*b[1]; sh=sel(res*(b[2]<.22)*mx(x<cx,x>1.-cx),.36,sh); desk=hash4(floor((u+dx*tm)*.85),floor(hz*1.1),iv+sd*31.); sh=sel(res,sh,sh*sel(isY*(iz<0.),.35+1.1*desk[0]*desk[0],.72+.4*desk[1]*isZ)); sh=sel(far,sel(res,.62,.30+.52*gg[1]),sh)
    w2=sel(res,a[3],gg[3]*.75+a[3]*.15); wm=sel(res,a[2],gg[2])<temp
    c=cmix(wm,cmix(w2,cmix(res,(.74,.87,1.,1),(.60,.82,1.,1)),(1.,.90,.74,1)),cmix(w2,cmix(res,(1.,.64,.33,1),(1.,.50,.19,1)),(1.,.76,.46,1)))
    KW,kw=value(0.); KF,kf=value(0.); KS,ks=value(0.)
    ew=cscale(c,sh*sel(res,.26+1.25*w2*w2,.20+.50*w2*w2+.16*fl)*sel(far*(style>.5),on*.74+.15*glass*mn(dens,1.),on)); ew=cadd(ew,cscale((.55,.65,.80),pl*.009*(.5+.8*(mod(fy,.6)>.25))));  ew=cadd(ew,cscale(c,glass*(1.-on)*sel(res,.004,.035*sh+.008)*(lit>.01)))
    # floodlight washes up each tier from the ledge below it, brighter on the piers
    fg=expv(-mx(v-fz,0.)/mx(fgr,.5)); ef=cscale(FC,sel(v>fz-.05,fg*.86+.14,.045+.42*expv(mn(v-fz,0.)/15.))*(.75+.5*n)*sel(win,.10+.55*cr,sel(strip,1.-span*.65,1.))*(fgr>.01)*sel(pl,.55,1.)); q1=mod(u+v,2.6); q2=mod(u-v,2.6); mem=mx(mx(q1<.42,q2<.42),mod(v,2.6)<.30); ef=cscale(ef,1.); ef=cmix(lat,ef,cscale(FC,(.10+.95*mem)*(.75+.35*sinv(v*.045))))
    s=hash4(floor(u/6.),0.,sd*41.); sh_=shop*(h<5.2)*(h>.6)*upr*(mod(u,6.)>.35)*(s[0]<.80); es=cscale(cmix(s[1]<.75,cmix(s[2],(.55,.8,1.,1),(.9,.35,.7,1)),cmix(s[2],(1.,.62,.28,1),(1.,.86,.66,1))),sh_*(.6+2.4*s[3]*s[3]))
    put(p.inputs['Emission Color'],cadd(cadd(cscale(ew,KW),cscale(ef,KF)),cscale(es,KS))); p.inputs['Emission Strength'].default_value=1.
    i=hash4(sel(far,floor(iu/3.),iu),iv,sd*97.+57.); return kw,kf,ks,on*(i[1]<.30)*(1.+floor(i[2]*253.99))/255.
