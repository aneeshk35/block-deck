# Neon Rain: original procedural megacity.  city.py <out dir> <width> <spp> <groups comma list: base,win,sign,fault,screen,id>
# keep id LAST in the list: it switches off smoothing and changes the file type for everything after it
import bpy, sys, os, math, random, numpy as np, time
from bdl import *
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE)
import nodes as nd; from nodes import V; import signs
OUT, W, SPP, GR = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4].split(',')
os.makedirs(OUT,exist_ok=True); rnd=random.Random(11); R=rnd.random
def U(a,b): return a+(b-a)*R()
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
F,PCX,PCY=1700.,1500.,830.; CAM=(-5.,0.,170.); YAW=math.atan((1500-850)/F); SN,CS=math.sin(YAW),math.cos(YAW)
def cs(x,y): dx=x-CAM[0]; return dx*CS-y*SN, dx*SN+y*CS
def pr(x,y,z): X,Z=cs(x,y); return PCX+F*X/Z, PCY+F*(CAM[2]-z)/Z, Z
def inv(px,Z): X=(px-PCX)/F*Z; return X*CS+Z*SN+CAM[0], -X*SN+Z*CS
# ---------------------------------------------------------------- geometry collector
Q={}
def quad(m,v,uv,**at): Q.setdefault(m,[]).append((v,uv,at))
Z0=(0,0,0)
def box(m,x0,y0,z0,x1,y1,z1,top=None,bottom=False,**at):
    w,d=x1-x0,y1-y0
    quad(m,((x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)),((0,z0),(w,z0),(w,z1),(0,z1)),**at)
    quad(m,((x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)),((w,z0),(w+d,z0),(w+d,z1),(w,z1)),**at)
    quad(m,((x0,y1,z0),(x0,y0,z0),(x0,y0,z1),(x0,y1,z1)),((-d,z0),(0,z0),(0,z1),(-d,z1)),**at)
    if z1>CAM[2]+40 and not bottom: pass
    quad(m,((x1,y1,z0),(x0,y1,z0),(x0,y1,z1),(x1,y1,z1)),((0,z0),(w,z0),(w,z1),(0,z1)),**at)
    quad(top or m,((x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)),((x0,y0),(x1,y0),(x1,y1),(x0,y1)),**at)
    if bottom: quad(m,((x0,y1,z0),(x1,y1,z0),(x1,y0,z0),(x0,y0,z0)),((0,0),(w,0),(w,d),(0,d)),**at)
def prism(m,cx,cy,r,z0,z1,n=16,r1=None,**at):
    r1=r if r1 is None else r1; P=[(math.cos(2*math.pi*i/n),math.sin(2*math.pi*i/n)) for i in range(n+1)]; s=2*math.pi*r/n
    for i in range(n):
        a,b=P[i],P[i+1]; quad(m,((cx+a[0]*r,cy+a[1]*r,z0),(cx+b[0]*r,cy+b[1]*r,z0),(cx+b[0]*r1,cy+b[1]*r1,z1),(cx+a[0]*r1,cy+a[1]*r1,z1)),((i*s,z0),((i+1)*s,z0),((i+1)*s,z1),(i*s,z1)),**at)
        if r1>0: quad(m,((cx,cy,z1),(cx+a[0]*r1,cy+a[1]*r1,z1),(cx+b[0]*r1,cy+b[1]*r1,z1),(cx,cy,z1)),((0,0),)*4,**at)
TEAL,AMB,MAG,RED,ICE,VIO=(.03,.85,.80),(1.,.40,.07),(1.,.05,.34),(1.,.06,.04),(.25,.62,1.),(.45,.12,1.)
PAL=[TEAL,TEAL,AMB,AMB,MAG,ICE,RED,VIO]
def trim(*b,c=.05,**k): box('trim',*b,A=(c,c*1.03,c*1.12),**k)
def neon(*b,col=TEAL,s=6.): box('neon',*b,bottom=True,A=tuple(x*s for x in col))
beac=[]
def sgn(face,x0,y0,z0,w,h,col=None,st=None,k=None,g=1.,th=.5,mat='sign',sd=None):
    """panel; face 's' looks at -y (towards us), 'e' looks at +x, 'w' at -x"""
    col=col or rnd.choice(PAL); st=st if st is not None else rnd.choice([0,0,0,0,1,2,3,3,4]); k=k or min(w,h)*.045; sd=sd if sd is not None else R(); at={}; uv=[(w,h,st,sd,k,col,g)]*4
    if face=='s': v=((x0,y0,z0),(x0+w,y0,z0),(x0+w,y0,z0+h),(x0,y0,z0+h)); trim(x0-.1,y0+.03,z0-.1,x0+w+.1,y0+th,z0+h+.1,c=.02,bottom=True)
    if face=='e': v=((x0,y0,z0),(x0,y0+w,z0),(x0,y0+w,z0+h),(x0,y0,z0+h)); trim(x0-th,y0-.1,z0-.1,x0-.03,y0+w+.1,z0+h+.1,c=.02,bottom=True)
    if face=='w': v=((x0,y0+w,z0),(x0,y0,z0),(x0,y0,z0+h),(x0,y0+w,z0+h)); trim(x0+.03,y0-.1,z0-.1,x0+th,y0+w+.1,z0+h+.1,c=.02,bottom=True)
    quad(mat,v,uv,**at)
def skin(kind=None,lit=None):
    kind=kind or rnd.choice('rrroogm'); sd=R()
    if kind=='r': return dict(A=(U(2.8,3.8),U(3.1,3.5),U(.42,.62)),B=(lit or U(.14,.42),U(.7,.95),0),C=(sd,R(),U(.45,.62)))
    if kind=='o': return dict(A=(U(2.4,3.4),U(3.6,4.1),U(.86,.95)),B=(lit or U(.12,.5),U(.15,.6),1),C=(sd,R()*.4,U(.5,.7)))
    if kind=='g': return dict(A=(U(1.5,2.2),U(3.6,4.),.95),B=(lit or U(.10,.35),U(.2,.7),1),C=(sd,0,.93))
    return dict(A=(U(3.,5.),U(4.,5.),U(.6,.8)),B=(lit or U(.12,.3),.8,0),C=(sd,1,U(.25,.4)))
def roofstuff(x0,y0,x1,y1,z,dense=1.):
    w,d=x1-x0,y1-y0; t=.35; ph=U(.7,1.3)
    for b in ((x0,y0,x1,y0+t),(x0,y1-t,x1,y1),(x0,y0+t,x0+t,y1-t),(x1-t,y0+t,x1,y1-t)): trim(b[0],b[1],z,b[2],b[3],z+ph,c=.07)
    n=int(w*d/70*dense)+2
    for _ in range(min(n,26)):
        a,b=U(1.2,4.5),U(1.2,3.2); h=U(.8,2.4); x,y=U(x0+1,max(x0+1.1,x1-a-1)),U(y0+1,max(y0+1.1,y1-b-1)); trim(x,y,z,x+a,y+b,z+h,c=U(.05,.13))
        if R()<.5:
            prism('trim',x+a*.5,y+b*.5,min(a,b)*.38,z+h,z+h+.25,12,A=(.02,.02,.022))
        if R()<.18: box('lamp',x-.12,y+b*.3,z+h*.5,x,y+b*.3+.5,z+h*.5+.25,A=(30,17,7))
    for _ in range(int(n*.3)+1): # ducts
        y=U(y0+1,y1-1.5); trim(x0+1+R()*w*.3,y,z+.4,x1-1-R()*w*.3,y+.5,z+.9,c=.10)
    a,b=U(4,7),U(4,6)
    if w>12 and d>12:
        x,y=U(x0+2,x1-a-2),U(y0+2,y1-b-2); h=U(3,5.5); box('fac',x,y,z,x+a,y+b,z+h,top='roof',**skin('m',.25)); box('lamp',x+a*.5-.4,y-.12,z+2.6,x+a*.5+.4,y,z+2.8,A=(60,36,16))
        if R()<.4: cx,cy=U(x0+4,x1-4),U(y0+4,y1-4); [trim(cx+i-.1,cy+j-.1,z,cx+i+.1,cy+j+.1,z+3) for i in(-1.5,1.5) for j in(-1.5,1.5)]; prism('trim',cx,cy,2.3,z+3,z+7,18,A=(.10,.075,.055)); prism('trim',cx,cy,2.5,z+7,z+8.2,18,r1=.1,A=(.06,.05,.045))
def mast(x,y,z,h,b=True):
    trim(x-.35,y-.35,z,x+.35,y+.35,z+h*.6,c=.03); trim(x-.13,y-.13,z+h*.6,x+.13,y+.13,z+h,c=.03)
    for k in (.3,.5,.75): trim(x-1.2,y-.06,z+h*k,x+1.2,y+.06,z+h*k+.12,c=.03)
    if b: beac.append((x,y,z+h+.3))
def drum(x0,y0,x1,y1,h,det):
    cx,cy=(x0+x1)/2,(y0+y1)/2; r=min(x1-x0,y1-y0)/2; n=28; sk=skin(rnd.choice('ogo')); sk['A']=(2*math.pi*r/n/2,)+sk['A'][1:]; z=0; q=rnd.choice([1,2]); col=rnd.choice(PAL)
    for i in range(q):
        zt=h if i==q-1 else h*U(.55,.85); prism('fac',cx,cy,r,z,zt,n,**sk)
        if det>1:
            k=math.ceil(z/sk['A'][1]/2)*2
            while k*sk['A'][1]<zt: prism('trim',cx,cy,r+.35,k*sk['A'][1]-.18,k*sk['A'][1]+.18,n,A=(.06,.06,.068)); k+=2
        prism('trim',cx,cy,r+.6,zt-.3,zt+1.4,n,A=(.05,.05,.056)); prism('neon',cx,cy,r+.7,zt+.4,zt+.75,n,A=tuple(c*3 for c in col)); z=zt; r*=.78
    if R()<.6: prism('trim',cx,cy,r*.9,h+1.4,h+r*.9,n,r1=r*.15,A=(.06,.06,.07))
    mast(cx,cy,h+1,U(12,30),h>170)
def tower(x0,y0,x1,y1,h,sk=None,det=1,steps=None,neo=.12):
    if sk is None and h>75 and R()<.20: return drum(x0,y0,x1,y1,h,det)
    own=sk is None; sk=sk or skin(); z=0; w,d=x1-x0,y1-y0; steps=steps if steps is not None else (0 if h<50 else rnd.choice([0,1,1,2,3])); hs=sorted([U(.45,.93)*h for _ in range(steps)])+[h]
    for i,zt in enumerate(hs):
        box('fac',x0,y0,z,x1,y1,zt,top='roof',**sk); c=U(.03,.09)
        if det>1: # real floor ledges and piers
            cw,ch=sk['A'][0],sk['A'][1]; e=U(.18,.45)
            if R()<.75:
                st=rnd.choice([1,1,2,3]); k=math.ceil(z/ch/st)*st
                while k*ch<zt: trim(x0-e,y0-e,k*ch-.16,x1+e,y1+e,k*ch+.16,c=c,bottom=k*ch>CAM[2]-20); k+=st
            if R()<.7:
                st=rnd.choice([1,2,3,4]); n=int((x1-x0)/cw/st); p=U(.3,.7)
                for k in range(n+1): xx=min(x0+k*st*cw,x1-.15); trim(xx-.17,y0-p,z,xx+.17,y0,zt,c=c)
                n=int((y1-y0)/cw/st)
                for k in range(n+1):
                    yy=min(y0+((x0-x1)%cw)*0+k*st*cw,y1-.15); 
                    trim(x1,yy-.17,z,x1+p,yy+.17,zt,c=c); trim(x0-p,yy-.17,z,x0,yy+.17,zt,c=c)
            if sk['B'][2]==0:
                for _ in range(int((zt-z)*w/90)): # air conditioners
                    kx,kz=int(U(0,w/cw)),int(U(z/ch+1,max(z/ch+1.1,zt/ch-1))); trim(x0+kx*cw+.2,y0-.7,kz*ch+.2,x0+kx*cw+1.2,y0,kz*ch+.9,c=.14)
        if det>0: roofstuff(x0,y0,x1,y1,zt,1. if i==len(hs)-1 else .4)
        if R()<neo and zt>40:
            col=rnd.choice(PAL); neon(x0-.55,y0-.6,zt-.5,x1+.55,y0-.4,zt-.2,col=col,s=3); neon(x1+.4,y0-.6,zt-.5,x1+.6,y1,zt-.2,col=col,s=3); neon(x0-.6,y0-.6,zt-.5,x0-.4,y1,zt-.2,col=col,s=3)
        if R()<neo*.6 and h>90: xx=rnd.choice([x0+.2,x1-.2,(x0+x1)/2]); neon(xx-.18,y0-.95,max(z,20),xx+.18,y0-.7,zt,col=rnd.choice(PAL),s=4)
        z=zt; a,b=U(.06,.2)*w,U(.06,.2)*d; x0+=a*U(.3,1);x1-=a*U(.3,1);y0+=b*U(.3,1);y1-=b*U(.3,1)
        if i<len(hs)-1: sk=dict(sk)
    if own and h>85 and R()<.30: # slanted crown
        k=U(.35,.8)*(x1-x0); a,b=(k,0) if R()<.5 else (0,k); at=skin('g',.5); neon_=rnd.choice(PAL)
        quad('fac',((x0,y0,h),(x1,y0,h),(x1,y0,h+b),(x0,y0,h+a)),((0,h),(x1-x0,h),(x1-x0,h+b),(0,h+a)),**at); quad('trim',((x0,y0,h+a),(x1,y0,h+b),(x1,y1,h+b),(x0,y1,h+a)),((0,0),)*4,A=(.06,.06,.07))
        for X_,H_ in((x0,h+a),(x1,h+b)):
            if H_>h: quad('fac',((X_,y0,h),(X_,y1,h),(X_,y1,H_),(X_,y0,H_)),((0,h),(y1-y0,h),(y1-y0,H_),(0,H_)),**at)
        return
    if h>120 and R()<.8: mast((x0+x1)/2+U(-4,4),(y0+y1)/2,h,U(12,45),h>180)
# ---------------------------------------------------------------- highway: straight along +y, quarter turn, straight along +x
HZ,HX,HY,HR=34.,170.,350.,110.; HW=15.2
def hw(s,l): # s runs from the far left end towards us and off to the right; l = metres to the right of travel
    L1=2600-(HY+HR)
    if s<L1: return HX-l,2600-s
    a=(s-L1)/HR
    if a<math.pi/2: r=HR+l; return HX+HR-r*math.cos(a),HY+HR-r*math.sin(a)
    return HX+HR+(s-L1-HR*math.pi/2),HY-l
SM=2600-(HY+HR)+HR*math.pi/2+1100
def hdist(x,y): # distance from the centre line
    if y>HY+HR: return abs(x-HX) if x<HX+HR else 999
    if x>HX+HR: return abs(y-HY)
    return abs(math.hypot(x-HX-HR,y-HY-HR)-HR) if x>HX-60 and y>HY-60 else 999
hs=[]; s=0
while s<SM: hs.append(s); s+=20 if s<1500 or s>3000 else 3
def ribbon(m,pts,**at): # pts: list of (l,z) cross-section
    for i in range(len(hs)-1):
        for j in range(len(pts)-1):
            a,b=hw(hs[i],pts[j][0]),hw(hs[i],pts[j+1][0]); c,d=hw(hs[i+1],pts[j+1][0]),hw(hs[i+1],pts[j][0])
            quad(m,((*a,pts[j][1]),(*b,pts[j+1][1]),(*c,pts[j+1][1]),(*d,pts[j][1])),((pts[j][0],hs[i]),(pts[j+1][0],hs[i]),(pts[j+1][0],hs[i+1]),(pts[j][0],hs[i+1])),**at)
ribbon('deck',[(-HW,HZ),(HW,HZ)]); gc=(.075,.078,.085)
for sg in(-1,1): ribbon('trim',[(sg*HW,HZ),(sg*HW,HZ+.95),(sg*(HW+.35),HZ+.95),(sg*(HW+.6),HZ-1.4),(sg*(HW-3),HZ-2.6)],A=gc); ribbon('neon',[(sg*(HW+.42),HZ+.35),(sg*(HW+.48),HZ+.12)],A=tuple(c*5 for c in TEAL))
ribbon('trim',[(-8,HZ-2.6),(8,HZ-2.6)],A=gc); ribbon('trim',[(-.3,HZ),(-.2,HZ+.8),(.2,HZ+.8),(.3,HZ)],A=gc)
s=1000.
while s<SM-20:
    x,y=hw(s,0)
    if s%36<12 or True: prism('trim',x,y,1.6,0,HZ-2.6,14,A=gc)
    for sg in(-1,1):
        a=hw(s+18,sg*(HW-.1)); b=hw(s+18,sg*(HW-2.6)); trim(a[0]-.12,a[1]-.12,HZ,a[0]+.12,a[1]+.12,HZ+9,c=.04); m=((a[0]+b[0])/2,(a[1]+b[1])/2); trim(min(a[0],b[0])-.06,min(a[1],b[1])-.06,HZ+8.9,max(a[0],b[0])+.06,max(a[1],b[1])+.06,HZ+9.05,c=.04); box('lamp',b[0]-.45,b[1]-.45,HZ+8.75,b[0]+.45,b[1]+.45,HZ+8.9,bottom=True,A=(190,112,46))
    s+=36
# ---------------------------------------------------------------- hero buildings (portrait side)
occ=[]  # taken rectangles
def take(*r): occ.append(r)
# the giant on the left: front face at y=200, real piers, slabs, balconies
gx0,gx1,gy0,gy1=-66.,-28.,200.,262.; GS=dict(A=(3.1667,3.6,.86),B=(.50,.80,0),C=(.37,.25,.72)); take(-140,150,-27,275)
box('fac',gx0,gy0,0,gx1,gy1,470,top='roof',**GS)
for k in range(1,131):
    z=k*3.6
    if k%14 in(0,1): # plant floors
        if k%14==0: trim(gx0-1.1,gy0-1.1,z-.3,gx1+1.1,gy1,z+6.9,c=.035); [trim(gx0-1.3,gy0-1.35,z+.5+j*.8,gx1+1.3,gy1,z+.8+j*.8,c=.09) for j in range(8)]; box('lamp',gx0,gy0-1.5,z+7.0,gx1+1.2,gy0-1.36,z+7.14,bottom=True,A=(7,4.4,2.2)); neon(gx0-1.4,gy0-1.5,z-.35,gx1+1.4,gy0-1.35,z-.15,col=TEAL,s=5)
        continue
    trim(gx0-.5,gy0-.5,z-.22,gx1+.5,gy1,z+.16,c=.06,bottom=z>150)
for i in range(13):
    x=gx0+i*3.1667; w=.55 if i%4==0 else .16; p=1.0 if i%4==0 else .62; trim(x-w/2,gy0-p,0,x+w/2,gy0,470,c=.065 if i%4==0 else .04)
for i in range(20): y=gy0+i*3.1667; w=.5 if i%4==0 else .16; trim(gx1,y-w/2,0,gx1+(1.0 if i%4==0 else .6),y+w/2,470,c=.06)
for k in range(1,130): # balconies, AC units, washing-line clutter
    if k%14 in(0,1): continue
    z=k*3.6
    for b in(1,2,5,6,9,10):
        if (b//4)==1 and k%2: continue
        x=gx0+b*3.1667
        if R()<.80:
            trim(x+.1,gy0-1.9,z-.2,x+3.05,gy0,z+.05,c=.08,bottom=True); trim(x+.1,gy0-1.9,z+.95,x+3.05,gy0-1.82,z+1.05,c=.05); [trim(x+.1+j*.36,gy0-1.88,z,x+.14+j*.36,gy0-1.84,z+1.,c=.05) for j in range(9)]
            if R()<.35: trim(x+.4,gy0-1.5,z+.05,x+1.4,gy0-.8,z+.8,c=.16)
            if R()<.25: box('trim',x+1.8,gy0-1.4,z+.05,x+2.3,gy0-.9,z+1.1,A=(.03,.09,.04))
    if R()<.8: b=rnd.choice([0,3,4,7,8,11]); trim(gx0+b*3.1667+.5,gy0-1.15,z+.25,gx0+b*3.1667+1.7,gy0-.3,z+1.1,c=.17)
for x in(-65.,-52.9,-40.4): trim(x+.6,gy0-.95,0,x+.85,gy0-.7,470,c=.10)
# its corner signs, dropping towards the street
sgn('s',-27.2,200.2,232,7.2,44,AMB,0,.34,1.15,sd=.21); sgn('s',-27.2,201.2,150,6.6,66,MAG,0,.32,1.15,mat='signf',sd=.63); sgn('s',-27.2,202.2,112,5.2,28,TEAL,3,.25,1.,sd=.4); sgn('s',-27.2,203,66,6.,38,TEAL,0,.28,1.1,sd=.83)
for z in(234,272,154,182,212,115,136,70,100): trim(-28,203.6,z,-21.6,203.9,z+.35,c=.05)   # brackets, behind the signs
sgn('s',-50,197.7,176.8,18,6.4,ICE,0,.24,.8,sd=.12); sgn('s',-61,197.7,75.8,10,10,AMB,1,.24,.8,sd=.31)
# left wing and what is behind it
tower(-118,214,-67.5,262,178,skin('r',.42),2,1,.0); sgn('s',-88,213,168,16,7,TEAL,0,.25,.9,sd=.5)
take(-140,275,-27,300)
# avenue walls beyond, both sides, with blade signs
def avenue(side,y0,y1):
    y=y0
    while y<y1:
        d=U(26,48); w=U(28,48); h=U(110,260) if side<0 else U(120,300)
        if side>0 and y<400: h=U(28,46)
        x0,x1=(-28-w,-28+U(-2,0)) if side<0 else (28+U(0,2),28+w)
        Z=cs(0,y)[1]; tower(x0,y,x1,y+d,h,None,2 if Z<750 else 1,None,.2); take(x0,y,x1,y+d)
        n=int(U(2,5)) if Z<1200 else 1
        for _ in range(n):
            sh=min(h*.5,U(10,42)); sw=U(3.2,6.5)*(1+Z/1500); z=U(12,max(14,h-sh-4)); yy=y+U(0,d*.7)
            if side>0 and h<60: sh=min(sh,16);z=U(8,h-sh+6)
            sgn('s',(-27.5 if side<0 else 27.5-sw),yy,z,sw,sh)
        if R()<.6: sgn('e' if side<0 else 'w',-27.2 if side<0 else 27.2,y+3,U(6,14),d-6,U(4,7),None,rnd.choice([0,3,4,2]))
        y+=d+U(1,3)
        if (y-90)%100<20 or (y-90)%100>92: y+=22
avenue(-1,300,2200); avenue(1,205,330)
# right-hand giant that crosses the gap between the screens
RS=dict(A=(3.2,3.8,.93),B=(.42,.35,1),C=(.71,.1,.66)); take(28,335,72,392); tower(29,338,66,388,335,RS,2,2,.0)
for x in(29.2,65.8): neon(x-.25,336.9,40,x+.25,337.15,300,col=TEAL,s=4.5)
sgn('s',21.0,339,120,6.6,60,TEAL,0,.3,1.1,sd=.92); sgn('s',22.0,340,76,5.4,34,AMB,3,.3,1.,sd=.15); sgn('s',37,336.6,246,22,22,AMB,1,.34,.9,sd=.77)
# big screen tower
take(82,418,140,470); tower(84,420,138,466,232,skin('g',.3),2,1,.4)
SX0,SX1,SZ0,SZ1,SY=88.,134.,62.,152.,418.4
trim(SX0-1.2,SY+.1,SZ0-1.2,SX1+1.2,SY+1.5,SZ1+1.2,c=.03,bottom=True); quad('screen',((SX0,SY,SZ0),(SX1,SY,SZ0),(SX1,SY,SZ1),(SX0,SY,SZ1)),((0,0),(1,0),(1,1),(0,1)),A=(.12,.75,.95)); neon(SX0-1.4,SY-.1,SZ0-1.6,SX1+1.4,SY+.2,SZ0-1.3,col=AMB,s=5); neon(SX0-1.4,SY-.1,SZ1+1.3,SX1+1.4,SY+.2,SZ1+1.6,col=AMB,s=5)
avenue(1,395,2200)
# sky bridges over the avenue
for y,z in((345,128),(640,95),(900,150)):
    trim(-30,y,z,30,y+7,z+.8,c=.05,bottom=True); box('fac',-30,y+.3,z+.8,30,y+6.7,z+4.6,top='roof',A=(2.5,3.8,.95),B=(.95,.8,0),C=(R(),0,.8)); trim(-30,y,z+4.6,30,y+7,z+5.2,c=.05); neon(-28,y-.1,z+.1,28,y,z+.35,col=TEAL if y!=640 else MAG,s=5)
# ---------------------------------------------------------------- landmark (main screen, right): twin blades holding a ring of light
cx,cy=inv(2640,640); lx0,lx1=cx-54,cx+54; take(lx0-14,cy-34,lx1+14,cy+34); LS=dict(A=(2.4,3.8,.94),B=(.38,.30,1),C=(.55,.1,.8))
box('fac',lx0-10,cy-30,0,lx1+10,cy+30,72,top='roof',**skin('o',.6)); roofstuff(lx0-10,cy-30,lx1+10,cy+30,72)
for a,b,h in((lx0,lx0+30,292),(lx1-30,lx1,262)):
    box('fac',a,cy-22,72,b,cy+22,h,top='roof',**LS); roofstuff(a,cy-22,b,cy+22,h)
    k=19
    while k*3.8<h: trim(a-.5,cy-22.5,k*3.8-.2,b+.5,cy+22,k*3.8+.2,c=.05,bottom=k*3.8>150); k+=1
    for i in range(6): x=a+i*6.; trim(x-.3,cy-23.2,72,x+.3,cy-22,h+(5 if i in(0,5) else 2),c=.05)
    for y in range(8): trim(b,cy-22+y*6,72,b+1.,cy-21.5+y*6,h+2,c=.05); trim(a-1.,cy-22+y*6,72,a,cy-21.5+y*6,h+2,c=.05)
    neon(a-.3,cy-23.6,78,a+.3,cy-23.2,h+5,col=TEAL,s=3); neon(b-.3,cy-23.6,78,b+.3,cy-23.2,h+5,col=TEAL,s=3)
for z in(110,150,190,): box('fac',lx0+30,cy-12,z,lx1-30,cy+12,z+7.6,top='roof',**skin('o',.9)); neon(lx0+30,cy-12.3,z-.4,lx1-30,cy-12,z-.1,col=AMB,s=5)
RZ,RR=226,35.; n=128
for i in range(n): # the ring
    a,b=2*math.pi*i/n,2*math.pi*(i+1)/n
    for r0,r1,y,m,at in((RR-1.3,RR+1.3,cy-24.6,'neon',tuple(c*6 for c in AMB)),(RR+1.1,RR+3.2,cy-24.4,'trim',(.05,.05,.055)),(RR-3.0,RR-1.1,cy-24.4,'trim',(.05,.05,.055))):
        quad(m,((cx+r0*math.cos(a),y,RZ+r0*math.sin(a)),(cx+r1*math.cos(a),y,RZ+r1*math.sin(a)),(cx+r1*math.cos(b),y,RZ+r1*math.sin(b)),(cx+r0*math.cos(b),y,RZ+r0*math.sin(b))),((0,0),)*4,A=at)
    quad('trim',((cx+(RR+3.2)*math.cos(a),cy-24.4,RZ+(RR+3.2)*math.sin(a)),(cx+(RR+3.2)*math.cos(b),cy-24.4,RZ+(RR+3.2)*math.sin(b)),(cx+(RR+3.2)*math.cos(b),cy-19,RZ+(RR+3.2)*math.sin(b)),(cx+(RR+3.2)*math.cos(a),cy-19,RZ+(RR+3.2)*math.sin(a))),((0,0),)*4,A=(.06,.06,.065))
mast(lx0+15,cy,292,46); mast(lx1-15,cy,262,30); sgn('s',lx0+6,cy-23.9,104,18,60,MAG,0,.75,.8,sd=.66); sgn('s',lx0+4,cy-30.6,50,62,13,TEAL,0,.6,1.,sd=.27)
# ---------------------------------------------------------------- the rest of the city
hwp=[]  # highway as seen: px -> nearest depth, for keeping sight lines open
for i in range(1200,int(SM),4):
    x,y=hw(i,0); X,Z=cs(x,y)
    if Z>50: hwp.append((PCX+F*X/Z,Z))
def skyline(px): # highest allowed roof line (pixel y)
    if px<1080: return -900
    if px<1420: return 250+R()*350
    if px<2380: return 610+170*abs(math.sin(px*.011))+R()*130
    if px<2960: return 640+R()*160
    return 300+R()*300
def cap(x0,y0,x1,y1):
    pts=[pr(x,y,0) for x in(x0,x1) for y in(y0,y1)]; Zm=min(p[2] for p in pts)
    if Zm<40: return 0,Zm,pts
    a,b=min(p[0] for p in pts),max(p[0] for p in pts); h=170-(skyline((a+b)/2)-PCY)*Zm/F
    for px,Zh in hwp:
        if a-25<px<b+25 and Zh>Zm-6: h=min(h,170-(170-HZ+7)*max(p[2] for p in pts)/Zh)
    return h,Zm,pts
nb=0
for gx in range(-14,46):
    for gy in range(1,28):
        bx,by=27+gx*82,110+gy*100-100
        lots=[(0,0,34,38),(36,0,68,36),(0,42,30,80),(33,40,68,80)] if R()<.6 else [(0,0,68,38),(0,41,68,80)]
        if R()<.18: lots=[(0,0,68,80)]
        for l in lots:
            j=U(0,3); x0,y0,x1,y1=bx+l[0]+j,by+l[1]+j,bx+l[2]-U(0,3),by+l[3]-U(0,3)
            if any(x0<o[2]+2 and x1>o[0]-2 and y0<o[3]+2 and y1>o[1]-2 for o in occ) or (x1>-28 and x0<28): continue
            if min(hdist(x,y) for x in np.linspace(x0,x1,6) for y in np.linspace(y0,y1,6))<HW+5: continue
            h,Zm,pts=cap(x0,y0,x1,y1); px=[p[0] for p in pts]
            if max(px)<-300 or min(px)>3400 or Zm<120: continue
            hh=min(h,rnd.choice([U(30,70),U(50,110),U(90,190),U(150,330)])*(1+Zm/2600))
            if hh<12: hh=max(h,8) if h>8 else 0
            if hh<=0: continue
            det=2 if Zm<560 else 1 if Zm<900 else 0; tower(x0,y0,x1,y1,hh,None,det,None,.13); nb+=1
            vis=-200<sum(px)/4<3200
            if vis and Zm<1300 and hh>26:
                for _ in range(rnd.choice([0,1,1,2,3])):
                    if R()<.55: sw=U(3,7)*(1+Zm/900); sh=min(hh*.6,sw*U(2.5,6)); xx=rnd.choice([x0,x1-sw]) if x1-x0>sw else x0; sgn('s',xx,y0-.9,U(hh*.3,hh-sh-1),sw,sh)
                    else: sw=min(x1-x0-2,U(9,24)); sh=sw*U(.22,.6); sgn('s',U(x0,x1-sw),y0-.9,hh+U(-sh*.8,1.5),sw,sh)
# far giants that melt into the cloud
for px,Z,w,h in((1500,1500,75,520),(1905,1750,90,610),(2250,1350,60,430),(2990,1000,80,480),(1290,1100,60,430),(930,1500,80,640),(740,1200,46,520),(60,900,60,520)):
    x,y=inv(px,Z); 
    if abs(x)<w/2+30: x=30+w/2 if x>0 else -30-w/2
    tower(x-w/2,y-w/2,x+w/2,y+w/2,h,skin('o',.4),0,3,.9)
# ground, street lamps
quad('road',((-3000,-200,0),(4500,-200,0),(4500,5000,0),(-3000,5000,0)),((-3000,-200),(4500,-200),(4500,5000),(-3000,5000)))
for y in range(150,2000,30):
    for sg in(-1,1): x=sg*20.5; trim(x-.1,y-.1,0,x+.1,y+.1,9,c=.04); trim(min(x,x-sg*3),y-.06,8.9,max(x,x-sg*3),y+.06,9.05,c=.04); box('lamp',x-sg*3-.5,y-.3,8.7,x-sg*3+.5,y+.3,8.88,bottom=True,A=(200,112,42))
for gy in range(1,16):
    for x in range(-600,1500,42):
        if abs(x)>30:
            y=100+gy*100+5-105+10; box('lamp',x-.4,y-.4,8,x+.4,y+.4,8.3,bottom=True,A=(120,72,32))
# paint every sign at about twice the size it is seen at, and pack them into one sheet
AW=8192; jobs=[]
for mm in('sign','signf'):
    for i,(v,uv,at) in enumerate(Q[mm]):
        w,h,*rest=uv[0]; Zs=max(60,min(cs(p[0],p[1])[1] for p in v)); res=min(2*F/Zs,2040/max(w,h)); jobs.append((h*res,mm,i,w,h,rest,res))
jobs.sort(key=lambda j:-j[0]); X=Y=sh=0; tiles=[]
for hh,mm,i,w,h,rest,res in jobs:
    im=signs.paint(w,h,*rest,res); a,b=im.shape[:2]
    if X+b+4>AW: X=0; Y+=sh+4; sh=0
    tiles.append((X,Y,im)); sh=max(sh,a); q=Q[mm][i]; Q[mm][i]=(q[0],[(X,Y,b,a)],q[2]); X+=b+4
AH=Y+sh+4; AT=np.zeros((AH,AW,3),np.float32)
for X,Y,im in tiles: AT[Y:Y+im.shape[0],X:X+im.shape[1]]=im
for mm in('sign','signf'):
    for i,(v,uv,at) in enumerate(Q[mm]): x,y,b,a=uv[0]; e=.5; x0,x1,y0,y1=(x+e)/AW,(x+b-e)/AW,1-(y+a-e)/AH,1-(y+e)/AH; Q[mm][i]=(v,((x0,y0),(x1,y0),(x1,y1),(x0,y1)),at)
px=np.ones((AH,AW,4),np.float32); px[...,:3]=np.clip(AT/5,0,1)[::-1]**(1/2.2); save_png(os.path.join(OUT,'atlas.png'),px[::-1]); atlas=bpy.data.images.load(os.path.join(OUT,'atlas.png')); atlas.colorspace_settings.name='Non-Color'; print('sign sheet',AW,AH)
print('buildings',nb,'quads',{k:len(v) for k,v in Q.items()})
# ---------------------------------------------------------------- meshes and materials
sc.render.engine='CYCLES'; mats={}; G={}
def mat(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); L=nt.links.new; o=nt.nodes.new('ShaderNodeOutputMaterial'); p=nt.nodes.new('ShaderNodeBsdfPrincipled'); V.nt=nt; L(p.outputs[0],o.inputs[0]); p.inputs['Emission Strength'].default_value=0
    def gain(grp,mul): G.setdefault(grp,[]).append((p.inputs['Emission Strength'],mul)); m.cycles.emission_sampling='AUTO'
    if name=='fac':
        i=nd.facade(p); gain('win',1.35); a=nt.nodes.new('ShaderNodeOutputAOV'); a.aov_name='wid'; L(i.x,a.inputs['Value'])
    elif name in('sign','signf'):
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=atlas; t.extension='EXTEND'; L(nd.attr('UV').x,t.inputs[0]); g=nt.nodes.new('ShaderNodeGamma'); g.inputs[1].default_value=2.2; L(t.outputs[0],g.inputs[0]); L(g.outputs[0],p.inputs['Emission Color']); p.inputs['Base Color'].default_value=(.012,.012,.014,1); p.inputs['Roughness'].default_value=.2; gain('sign' if name=='sign' else 'fault',9.)
    elif name in('neon','lamp'): L(nd.attr('A','Color').x,p.inputs['Emission Color']); p.inputs['Base Color'].default_value=(.02,.02,.02,1); gain('sign' if name=='neon' else 'base',1.)
    elif name=='screen':
        p.inputs['Base Color'].default_value=(.004,.004,.005,1); p.inputs['Roughness'].default_value=.15; lp=nt.nodes.new('ShaderNodeLightPath'); mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; L(lp.outputs['Is Camera Ray'],mx.inputs[0]); L(nd.attr('A','Color').x,mx.inputs[6]); mx.inputs[7].default_value=(0,0,0,1); L(mx.outputs[2],p.inputs['Emission Color']); gain('screen',2.6)
    elif name in('road','deck'):
        nd.road(p,name=='deck')
    elif name=='roof':
        n=nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=.16; n.inputs['Detail'].default_value=8; g=nt.nodes.new('ShaderNodeNewGeometry'); L(g.outputs['Position'],n.inputs['Vector']); r=nt.nodes.new('ShaderNodeMapRange'); L(n.outputs[0],r.inputs[0]); r.inputs[1].default_value=.42; r.inputs[2].default_value=.6; r.inputs[3].default_value=.42; r.inputs[4].default_value=.05; L(r.outputs[0],p.inputs['Roughness']); r2=nt.nodes.new('ShaderNodeMapRange'); L(n.outputs[0],r2.inputs[0]); r2.inputs[1].default_value=.3; r2.inputs[2].default_value=.7; r2.inputs[3].default_value=.09; r2.inputs[4].default_value=.03; L(r2.outputs[0],p.inputs['Base Color'])
    else: L(nd.attr('A','Color').x,p.inputs['Base Color']); p.inputs['Roughness'].default_value=.33
    return m
for name,q in Q.items():
    n=len(q); v=np.array([x[0] for x in q],np.float32).reshape(-1,3); me=bpy.data.meshes.new(name); me.vertices.add(n*4); me.vertices.foreach_set('co',v.ravel()); me.loops.add(n*4); me.loops.foreach_set('vertex_index',np.arange(n*4,dtype=np.int32)); me.polygons.add(n); me.polygons.foreach_set('loop_start',np.arange(0,n*4,4,dtype=np.int32)); me.update(calc_edges=True)
    a=me.attributes.new('UV','FLOAT_VECTOR','CORNER'); u=np.zeros((n*4,3),np.float32); u[:,:2]=np.array([x[1] for x in q],np.float32).reshape(-1,2); a.data.foreach_set('vector',u.ravel())
    for k in 'ABCD':
        if any(k in x[2] for x in q): a=me.attributes.new(k,'FLOAT_COLOR','FACE') if False else me.attributes.new(k,'FLOAT_VECTOR','FACE'); a.data.foreach_set('vector',np.array([x[2].get(k,Z0) for x in q],np.float32).ravel())
    me.materials.append(mat(name)); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob)
# camera (level, shifted, so verticals stay vertical)
c=bpy.data.cameras.new('c'); co=bpy.data.objects.new('c',c); sc.collection.objects.link(co); sc.camera=co; co.location=CAM; co.rotation_euler=(math.pi/2,0,-YAW); c.lens=F/3000*36; c.sensor_width=36; c.shift_y=-(960-PCY)/3000; c.clip_end=20000; c.clip_start=1
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; nt=w.node_tree; bg=nt.nodes['Background'] if 'Background' in nt.nodes else nt.nodes.new('ShaderNodeBackground')
tc=nt.nodes.new('ShaderNodeTexCoord'); sx=nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Generated'],sx.inputs[0]); rp=nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(sx.outputs[2],rp.inputs[0]); e=rp.color_ramp.elements; e[0].position=0; e[0].color=(.075,.115,.16,1); e[1].position=.7; e[1].color=(.018,.035,.065,1); nt.links.new(rp.outputs[0],bg.inputs[0])
G.setdefault('base',[]).append((bg.inputs[1],2.3))
# export everything the live shader needs
with open(os.path.join(OUT,'cam.hlsl'),'w') as f:
    f.write('// written by blend/neonrain/city.py: camera, big screen, beacons (metres, z up)\nstatic const float3 CP=float3(%f,%f,%f),CX=float3(%f,%f,0),CZ=float3(%f,%f,0);static const float2 PC=float2(1500.,830.);static const float FP=1700.;\n'%(*CAM,CS,-SN,SN,CS))
    f.write('static const float4 SCR=float4(%f,%f,%f,%f);static const float SCRY=%f;\n'%(SX0,SX1,SZ0,SZ1,SY)); vb=[]
    for b in beac:
        p=pr(*b)
        if p[2]>50 and -10<p[0]<3010 and (0<p[1]<1920 if p[0]<1090 else 420<p[1]<1530): vb.append((*b,p[2]))
    vb.sort(key=lambda b:b[3]); vb=vb[:22]; f.write('#define NB %d\nstatic const float3 BC[NB]={%s};\n'%(len(vb),','.join('float3(%.2f,%.2f,%.2f)'%b[:3] for b in vb)))
# ---------------------------------------------------------------- render
pr_=bpy.context.preferences.addons['cycles'].preferences; pr_.compute_device_type='OPTIX'; pr_.get_devices()
for d in pr_.devices: d.use=d.type=='OPTIX'
r=sc.render; C=sc.cycles; C.device='GPU'; r.resolution_x=W; r.resolution_y=W*1920//3000; r.resolution_percentage=100; r.image_settings.file_format='OPEN_EXR'; r.image_settings.color_depth='32'; r.image_settings.color_mode='RGBA'; r.film_transparent=True; r.use_persistent_data=True
sc.view_settings.view_transform='Raw' if 'Raw' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] or True else 'Standard'
C.max_bounces=5; C.diffuse_bounces=2; C.glossy_bounces=4; C.sample_clamp_indirect=6; C.sample_clamp_direct=0; C.caustics_reflective=False; C.use_light_tree=True; C.pixel_filter_type='BLACKMAN_HARRIS'; C.filter_width=1.25; vl=sc.view_layers[0]
CROP={'fault':(420,150,1000,1100),'screen':(1050,700,1750,1700)}
import json; json.dump(CROP,open(os.path.join(OUT,'crop.json'),'w'))
for g in GR:
    t0=time.time()
    for k,l in G.items():
        for s,m in l: s.default_value=m if k==g else 0.
    r.use_border=r.use_crop_to_border=g in CROP
    if g in CROP: a=CROP[g]; r.border_min_x,r.border_max_x,r.border_min_y,r.border_max_y=a[0]/3000,a[2]/3000,1-a[3]/1920,1-a[1]/1920
    if g=='id':
        C.samples=1; C.use_denoising=False; C.filter_width=.01; vl.use_pass_z=True; a=vl.aovs.add(); a.name='wid'; a.type='VALUE'; r.image_settings.media_type='MULTI_LAYER_IMAGE'; r.image_settings.file_format='OPEN_EXR_MULTILAYER'
    else: C.samples=SPP; C.use_adaptive_sampling=True; C.adaptive_threshold=.012; C.use_denoising=True; C.denoiser='OPENIMAGEDENOISE'; C.denoising_input_passes='RGB_ALBEDO_NORMAL'; C.denoising_prefilter='ACCURATE'; C.denoising_use_gpu=True
    r.filepath=os.path.join(OUT,g+'.exr'); bpy.ops.render.render(write_still=True); print(g,'%.1f s'%(time.time()-t0))
