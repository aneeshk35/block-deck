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
def geo(k): return V(new('ShaderNodeNewGeometry').outputs[k])

def facade(p):
    """lit building skin: rooms seen in depth through each window, blinds, curtains, dark wet glass, stained wall"""
    u,v,_=split(attr('UV')); cw,ch,ww=split(attr('A')); lit,temp,style=split(attr('B')); sd,wall,wh=split(attr('C'))
    iu,iv=floor(u/cw),floor(v/ch); fx,fy=u-iu*cw,v-iv*ch; N=geo('True Normal'); nx,ny,nz=split(N); ix,iy,iz=split(geo('Incoming')); ix,iy,iz=-ix,-iy,-iz
    y0=ch*(1.-wh)*.6; ww_=cw*ww; x0=(cw-ww_)*.5; hh=ch*wh; x=(fx-x0)/ww_; y=(fy-y0)/hh
    win=(x>0.)*(x<1.)*(y>0.)*(y<1.)*(nz<.5)
    fr=mx(absv(x-.5)*ww_<.035,absv(y-.72)*hh<.03)*(ww<.8); glass=win*(1.-fr)
    a=hash4(iu,iv,sd*97.); b=hash4(iu,iv,sd*97.+31.); g=hash4(floor(iu/4.),iv,sd*97.+11.)[0]; fl=hash4(0.,iv,sd*97.+7.)[0]
    pn=hash4(floor(u/(cw*.5)),iv,sd*97.+3.)[0]
    n=noise(u*.15,v*.025,sd*50.)*.5+noise(u*1.3,v*.12,sd*50.)*.5
    joint=mn(mn(fy,ch-fy),mn(fx,cw-fx))<.05
    base=cscale(cmix(wall,(.07,.08,.095),(.17,.15,.135)),(.45+.95*n+.16*pn)*sel(joint,.45,1.)); base=cmix(win,base,(.007,.010,.013))
    put(p.inputs['Base Color'],base); put(p.inputs['Roughness'],sel(glass,.05,.30+.2*n))
    on=sel(style>.5,sel(mx(fl<lit*.55,g<lit*.7),a[0]<.90,a[0]<lit*.14),a[0]<lit*(.45+1.1*g))*glass
    # room box
    tx,ty=-ny,nx; dx=ix*tx+iy*ty; dz=mx(-(ix*nx+iy*ny),.001); D=ch*(1.1+.9*a[1]); tz=D/dz; adx=mx(absv(dx),.0001); tX=sel(dx>0.,cw-fx,fx)/adx; ady=mx(absv(iz),.0001); tY=sel(iz>0.,ch-fy,fy)/ady
    tm=mn(tz,mn(tX,tY)); hx,hy,hz=fx+dx*tm,fy+iz*tm,dz*tm
    dim=expv(-hz/(D*1.3))*.4+.35; isY=(tY<mn(tz,tX)+.0001); isZ=(tz<mn(tX,tY)+.0001)
    ceil=dim*1.4+(absv(hx/cw-.5)<.32)*(mod(hz*1.1,1.)>.55)*3.0; qq=hash4(floor(hx*1.4),iu,sd*7.+iv)[0]
    back=dim*sel(hy<ch*(.22+.38*qq),.28,1.)*sel((qq>.8)*(hy>ch*.45)*(hy<ch*.75),2.1,1.)
    sh=sel(isY,sel(iz>0.,ceil,dim*.35),sel(isZ,back,dim*.75)); res=style<.5
    bl=(b[0]-.5)/.5; sh=sel(res*(b[0]>.5)*(y>1.-bl),.40+.10*sinv(fy*57.),sh); cx=.12+.3*b[1]; sh=sel(res*(b[2]<.22)*mx(x<cx,x>1.-cx),.36+.12*sinv(fx*26.),sh)
    w2=a[3]; c=cmix(a[2]<temp,cmix(w2*w2*.8,(.50,.80,1.,1),(1.,.76,.47,1)),cmix(w2*.8,(1.,.50,.16,1),(1.,.76,.47,1))); c=cmix(b[3]>.975,c,(.16,.85,.80,1)); c=cmix(b[3]<.012,c,(1.,.22,.42,1))
    put(p.inputs['Emission Color'],cscale(c,sh*(.30+1.5*w2*w2)*on))
    i=hash4(iu,iv,sd*97.+57.); return on*(i[1]<.16)*(1.+floor(i[2]*253.99))/255.
def road(p,deck):
    """wet asphalt, painted lines, paving, puddles"""
    x,y,_=split(attr('UV')); ax=absv(x); n=noise(x*.09,y*.05,1.); n2=noise(x*.6,y*.35,4.); n3=noise(x*5.,y*5.,9.); pud=ss(.50,.60,n*.65+n2*.35)
    ln=lambda c,w:absv(ax-c)<w
    if deck: mark=mx(mx(ln(14.4,.14),ln(.7,.12)),(mod(y/9.,1.)>.55)*mx(mx(ln(4.1,.1),ln(7.5,.1)),ln(10.9,.1))); pave=0.
    else:
        cy=mod(y-90.,100.); lanes=mx(ln(.25,.1),(mod(y/8.,1.)>.5)*mx(mx(ln(3.8,.1),ln(7.4,.1)),mx(ln(11.,.1),ln(14.6,.1))))*(cy>20.); mark=sel(mx((cy>1.)*(cy<5.),(cy>15.)*(cy<19.)),(mod(x/1.3,1.)>.5)*(ax<18.),lanes)*(ax<19.); pave=(ax>19.)*(ax<27.)
    col=cscale((.018,.020,.023),.7+.6*n3)
    if not deck: col=cmix(pave,col,cscale((.05,.05,.055),(.75+.35*hash4(floor(x/1.2),floor(y/1.2),1.)[0])*sel(mn(mod(x,1.2),mod(y,1.2))<.05,.4,1.)))
    put(p.inputs['Base Color'],cmix(mark*.75*(.5+.6*n3),col,(.42,.42,.42))); put(p.inputs['Roughness'],sel(pud,.055,.27)+.05*n3)
    b=new('ShaderNodeBump'); put(b.inputs['Height'],noise(x*1.7,y*1.7,2.,2.)*sel(pud,.10,1.)); b.inputs['Distance'].default_value=.05; b.inputs['Strength'].default_value=.5; put(p.inputs['Normal'],V(b.outputs[0]))
