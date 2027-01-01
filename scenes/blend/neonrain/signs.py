# invented neon script and emblems, painted from distance fields (numpy)
import numpy as np, random
def seg(x,y,ax,ay,bx,by): dx,dy=bx-ax,by-ay; k=np.clip(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy),0,1); return np.hypot(x-ax-dx*k,y-ay-dy*k)
def arc(x,y,cx,cy,r,a0,a1):
    a=np.mod(np.arctan2(y-cy,x-cx),2*np.pi); e=np.minimum(np.hypot(x-cx-r*np.cos(a0),y-cy-r*np.sin(a0)),np.hypot(x-cx-r*np.cos(a1),y-cy-r*np.sin(a1))); return np.where((a>=a0)&(a<=a1),np.abs(np.hypot(x-cx,y-cy)-r),e)
P=np.pi
TOP=[lambda x,y:np.minimum(seg(x,y,-.36,.36,.36,.36),seg(x,y,0,.36,0,-.08)),lambda x,y:np.minimum(seg(x,y,-.3,.4,-.3,-.4),seg(x,y,-.3,.12,.32,.12)),lambda x,y:arc(x,y,0,.14,.25,0,2*P),lambda x,y:np.minimum(seg(x,y,-.36,.4,.05,.02),seg(x,y,.36,.4,-.05,.02)),
 lambda x,y:np.minimum(arc(x,y,0,.10,.30,0,P),seg(x,y,-.3,.1,.3,.1)),lambda x,y:np.minimum(np.minimum(seg(x,y,-.3,.4,-.3,.06),seg(x,y,.3,.4,.3,.06)),seg(x,y,-.3,.24,.3,.24)),lambda x,y:np.minimum(seg(x,y,0,.42,-.36,.05),seg(x,y,0,.42,.36,.05))]
BOT=[lambda x,y:arc(x,y,0,-.16,.24,P,2*P),lambda x,y:np.minimum(seg(x,y,-.34,-.4,.34,-.4),seg(x,y,.18,-.4,.18,-.05)),lambda x,y:np.minimum(seg(x,y,0,-.05,-.34,-.42),seg(x,y,0,-.05,.34,-.42)),lambda x,y:arc(x,y,.02,-.2,.2,P*.5,P*1.8),lambda x,y:np.minimum(np.minimum(seg(x,y,-.26,-.08,-.26,-.4),seg(x,y,.26,-.08,.26,-.4)),seg(x,y,-.26,-.4,.26,-.4)),lambda x,y:np.minimum(np.minimum(seg(x,y,-.2,-.1,-.2,-.4),seg(x,y,0,-.1,0,-.4)),seg(x,y,.2,-.1,.2,-.4))]
MID=[lambda x,y:seg(x,y,-.38,-.05,.38,-.05),lambda x,y:np.maximum(np.hypot(x-.36,y+.3)-.025,0),lambda x,y:np.maximum(np.hypot(x+.36,y+.22)-.025,0),None,None]
def glyph(r,x,y):
    d=np.minimum(r.choice(TOP)(x,y),r.choice(BOT)(x,y)); q=r.choice(MID); return np.minimum(d,q(x,y)) if q else d
def sstep(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def paint(w,h,st,sd,k,col,gain,res):
    nx,ny=max(2,int(w*res)),max(2,int(h*res)); x,y=np.meshgrid((np.arange(nx)+.5)/nx*w,h-(np.arange(ny)+.5)/ny*h); r=random.Random(int(sd*1e6)); m=min(w,h); ed=np.minimum(np.minimum(x,w-x),np.minimum(y,h-y)); d=np.full((ny,nx),9.); fill=np.zeros((ny,nx)); col=np.array(col); C=np.broadcast_to(col,(ny,nx,3)).copy(); alt=np.array(r.choice([(1.,.75,.4),(.35,.8,.95),(1.,.85,.75),(1.,.3,.2)])); px=1/res; k=max(k,px*1.1)
    vert=h>w; c=m*.86; ln=h if vert else w; n=max(1,int((ln-m*.10)/c)); off=(ln-n*c)/2
    def cells(s):
        D=np.full((ny,nx),9.)
        for i in range(n):
            M=((h-off-y)/c if vert else (x-off)/c); M=(M>=i)&(M<i+1)
            if not M.any(): continue
            gx,gy=((x[M]-w/2)/c,.5-((h-off-y[M])/c-i)) if vert else ((x[M]-off)/c-i-.5,(y[M]-h/2)/c)
            D[M]=glyph(r,gx*s,gy*s)*c/s
            if r.random()<.16: C[M]=alt
        return D
    if st==0:
        d=cells(1.2)
        if r.random()<.65: fill=np.exp(-((ed-m*.045)/(k*.6))**2)
    elif st==1:
        X,Y=(x-w/2)/m,(y-h/2)/m; R=np.hypot(X,Y); a=np.arctan2(Y,X); q=r.randint(3,8); d=np.minimum(np.abs(R-.43),np.abs(R-.36)); d=np.minimum(d,np.abs(R-.2-.09*np.cos(a*q)))*m; d=np.where(R<.05,0,d); C[R<.31]=alt
    elif st==2:
        q=max(3,int(h/max(k*7,px*5))); i=np.floor(y/h*q).astype(int).clip(0,q-1); f=y/h*q-i; L=np.array([r.uniform(.25,.95) for _ in range(q)])[i]; B=np.array([r.uniform(.3,.95) for _ in range(q)])[i]; fill=(x/w<L)*(x/w>.06)*sstep(.12,.2,f)*sstep(.62,.54,f)*B; C[np.array([r.random()<.3 for _ in range(q)])[i]]=alt
    elif st==3:
        D=cells(1.25); fill=.30*sstep(m*.05,m*.05+px*1.5,D)*(ed>m*.03)*(.75+.25*np.sin(y/h*9+sd*40))
    else:
        s=max(k*2.,px*3.4); X,Y=np.floor(x/s).astype(int),np.floor(y/s).astype(int); g=np.random.default_rng(int(sd*1e6)).random((Y.max()//4+3,X.max()//4+3)); on=g[Y//4,X//4]*.6+g[Y//4+1,(X+Y)//4%g.shape[1]]*.4; fill=sstep(.44,.30,np.hypot(x/s-X-.5,y/s-Y-.5))*np.where(on>.48,.9,.05)*(ed>m*.05); C[on>.68]=alt
    core=np.exp(-(d/(k*.5))**2); mid=np.exp(-(d/(k*1.))**2); halo=np.exp(-d/(k*3.2)); hot=C*.5+.5
    return (hot*(core*2.4)[...,None]+C*(mid*1.4+halo*.14+fill*1.6+.012)[...,None])*gain
