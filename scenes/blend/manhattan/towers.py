# Later towers (after the 2014 survey), modelled simply from general knowledge. APPROXIMATIONS, heights and places right to a few metres.
# add(poly bottom, poly top, z0, z1, **skin): polygons in local grid axes (a = east along the streets, b = north along the avenues), metres.
import numpy as np, math
A29=math.radians(28.9); EX=np.array([math.cos(A29),-math.sin(A29)]); NY=np.array([math.sin(A29),math.cos(A29)])
F=[]   # (verts list, uv list, dict)
def w(o,p,z): q=np.array(o)+EX*p[0]+NY*p[1]; return (q[0],q[1],z)
def rect(a,b,a2=None,b2=None): # half sizes, or a0,b0,a1,b1
    if a2 is None: return [(-a,-b),(a,-b),(a,b),(-a,b)]
    return [(a,b),(a2,b),(a2,b2),(a,b2)]
def add(o,P,z0,z1,Q=None,top=True,zt=None,**k):
    """zt: heights of the top corners for slanted roofs"""
    Q=Q or P; n=len(P); T=[(zt[i] if zt else z1) for i in range(n)]
    for i in range(n):
        j=(i+1)%n; v=[w(o,P[i],z0),w(o,P[j],z0),w(o,Q[j],T[j]),w(o,Q[i],T[i])]; L=math.dist(P[i],P[j]); M=math.dist(Q[i],Q[j]); F.append((v,[(0,z0),(L,z0),((L+M)/2,T[j]),((L-M)/2,T[i])],dict(k,uw=L,wall=1)))
    if top: F.append(([w(o,Q[i],T[i]) for i in range(n)],[(0,0)]*n,dict(k,uw=0,wall=0)))
def bar(o,a,b,r,z0,z1,**k): add(o,rect(a-r,b-r,a+r,b+r),z0,z1,**k)
GL=dict(cw=1.6,ch=4.0,ww=.94,lit=.42,temp=.10,style=1,wall=.12,wh=.90,tone=1); RES=dict(cw=3.0,ch=3.9,ww=.90,lit=.32,temp=.8,style=0,wall=.25,wh=.82,tone=1); ST=dict(cw=2.4,ch=3.7,ww=.55,lit=.34,temp=.85,style=0,wall=.85,wh=.66,tone=0); MET=dict(cw=9,ch=9,ww=0,lit=0,temp=1,style=2,wall=.35,wh=.1,tone=2)
kill=[]  # survey buildings to take away: (x,y,radius)
beac=[]; CROWN=[]
# 432 Park Avenue: 426 m, white concrete grid of ten-foot square windows, five open two-floor gaps
o=(1165,1465); kill.append((1172,1470,32)); C=dict(cw=4.75,ch=4.72,ww=.66,lit=.30,temp=.9,style=0,wall=1.,wh=.68,tone=0); z=15; H=(426-0)/6.
for i in range(6):
    t=15+(i+1)*68.4; add(o,rect(14.25,14.25),z,t-9.4,top=True,**C)
    for a in np.linspace(-13.9,13.9,7):
        for b in(-13.9,13.9): bar(o,a,b,.38,t-9.4,t,**dict(MET,wall=1.,flood=.25)); bar(o,b,a,.38,t-9.4,t,**dict(MET,wall=1.,flood=.25))
    add(o,rect(8,8),t-9.4,t,**dict(MET,wall=.5,flood=.5)); z=t
# One Vanderbilt: 427 m, four tapering volumes with slanted tops, spire
o=(608,511); kill.append((608,511,38)); V=dict(GL,cw=1.5,ch=4.4,wall=.55,lit=.5)
add(o,rect(28,32),15,95,rect(27,30),**V); add(o,rect(-27,-30,4,20),95,300,rect(-23,-26,3,17),zt=[285,300,318,303],**V); add(o,rect(-4,-26,26,24),95,340,rect(-3,-22,20,18),zt=[352,338,322,336],**V); add(o,rect(-18,-14,16,30),95,366,rect(-14,-11,12,22),zt=[362,372,384,374],**V); add(o,rect(-10,-12,10,14),300,397,rect(-7,-8,6,8),zt=[388,394,404,398],**dict(V,crown=1.)); bar(o,0,0,1.2,396,415,**MET); bar(o,0,0,.5,415,427,**MET); beac.append((*o,428))
# Central Park Tower: 472 m
o=(397,1987); kill.append((397,1987,30)); add(o,rect(26,24),20,100,**GL); add(o,rect(-13,-17,17,17),100,300,**dict(RES,ww=.95,cw=2.2,wall=.4)); add(o,rect(-13,-17,15,15),300,400,**dict(RES,ww=.95,cw=2.2,wall=.4)); add(o,rect(-11,-15,13,13),400,455,**dict(RES,ww=.95,cw=2.2,wall=.4)); add(o,rect(-9,-13,11,11),455,472,**dict(GL,crown=.55,lit=.05)); beac.append((*o,473))
# 111 West 57th: 435 m, very thin, sheer on the park side, feathered steps on the street side
o=(700,1820); kill.append((700,1820,18)); add(o,rect(9,-26,-9,12) and rect(-9,-26,9,14),20,150,**dict(RES,wall=.7)); b=-24.
for i in range(12):
    z0=150+i*20.; z1=z0+20.; add(o,rect(-8.8,b,8.8,14),z0,z1,**dict(RES,cw=2.9,ww=.8,wall=.75)); b+=2.35
add(o,rect(-8.8,b,8.8,14),390,412,**dict(RES,wall=.75,crown=.3)); add(o,rect(-8.8,b+3,8.8,14),412,435,rect(-8.8,10,8.8,14),**dict(MET,crown=.8)); beac.append((*o,436))
# 220 Central Park South: 290 m limestone
o=(414,2085); kill.append((414,2085,24)); add(o,rect(20,16),20,180,**ST); add(o,rect(17,14),180,240,**ST); add(o,rect(13,11),240,276,**ST); add(o,rect(9,8),276,290,**dict(ST,flood=.7))
# 53 West 53: 320 m, tapering shards
o=(616,1465); kill.append((616,1465,22)); add(o,rect(17,22),18,120,rect(16,18),**dict(RES,wall=.15)); add(o,rect(16,18),120,320,rect(-3,-3,2,5),**dict(RES,wall=.15)); add(o,rect(-16,-10,2,18),120,280,rect(-6,-2,0,8),**dict(RES,wall=.15))
# 270 Park Avenue: 423 m bronze steps on fanned legs
o=(813,857); kill.append((813,857,45)); D=dict(GL,ch=4.6,wall=.5,lit=.55,temp=.55); add(o,rect(38,20),15,40,rect(52,26),**D); add(o,rect(52,26),40,190,**D); add(o,rect(42,26),190,255,**D); add(o,rect(32,26),255,320,**D); add(o,rect(22,26),320,380,**D); add(o,rect(13,26),380,423,**dict(D,crown=1.)); beac.append((*o,424))
# Hudson Yards
o=(-1283,600); kill+=[(-1283,600,40),(-1283,480,34),(-1384,677,32),(-1502,577,30),(-1300,766,30)]; H3=dict(GL,cw=1.5,ch=4.1,lit=.42,temp=.93,wall=.2,rc=(.11,.12,.14))
add(o,rect(34,30),8,120,rect(33,27),**H3); add(o,rect(33,27),120,335,rect(24,20),**H3); add(o,rect(24,20),335,372,rect(20,14),zt=[387,346,352,392],**dict(H3,crown=.5)); add(o,[(20,-21),(20,-8),(46,-16),(40,-25)],331.5,335,**dict(MET,wall=.5,flood=.2)); add(o,[(20,-21),(20,-8),(46,-16),(40,-25)],335,337.6,top=False,**dict(MET,wall=.6,flood=.35)); beac.append((*w(o,(-20,14),392)[:2],393))   # Edge
o=(-1283,480); H1=dict(H3,temp=.08,lit=.36); add(o,rect(28,24),8,130,rect(25,22),**H1); add(o,rect(25,22),130,250,rect(17,16),zt=[240,262,268,246],**H1)
o=(-1384,677); add(o,rect(26,20),8,95,**dict(ST,wall=.6,ww=.7)); add(o,rect(22,18),95,190,**dict(ST,wall=.6,ww=.7)); add(o,rect(18,16),190,262,**dict(ST,wall=.6,ww=.7)); add(o,rect(14,13),262,308,**dict(ST,wall=.6,ww=.7,crown=.4)); beac.append((*o,309))
o=(-1502,577); ng=20
add(o,rect(24,20),8,120,**RES)
for a,b in((-11,-9),(11,-9),(-11,9),(11,9)): add(o,[(a+11.5*math.cos(t),b+10*math.sin(t)) for t in np.linspace(0,2*math.pi,ng,endpoint=False)],120,279,**dict(RES,cw=3.6/1.,ww=.96))
o=(-1300,766); add(o,rect(26,24),8,238,**dict(GL,cw=3,ww=.86,wh=.8))
o=(-1165,745); kill.append((*o,32)) # The Spiral, stepped
for i,z in enumerate(np.linspace(8,314,9)[:-1]): z1=z+38.3; add(o,rect(-32+i*1.8,-26+i*1.0,30-i*1.6,26-i*1.4),z,z1,**dict(GL,lit=.5))
beac.append((*o,315))
o=(-1080,400); kill.append((*o,34)); add(o,rect(29,26),10,303,rect(25,22),**GL); o=(-1165,345); kill.append((*o,28)); add(o,rect(27,24),10,285,rect(23,21),**GL)
# downtown: 3 World Trade Center 329 m, 30 Park Place 282 m, 56 Leonard 250 m
o=(-2203,-4163); add(o,rect(30,24),5,85,**GL); add(o,rect(24,18),85,300,**dict(GL,lit=.5)); add(o,rect(-24,-12,24,10),300,329,**dict(GL,crown=.3)); kill.append((*o,30)); beac.append((*o,330))
o=(-2000,-3930); kill.append((*o,18)); add(o,rect(16,13),6,235,**ST); add(o,rect(13,10),235,265,**ST); add(o,rect(9,7),265,282,**dict(ST,flood=.8))
o=(-1755,-3397); kill.append((*o,18))
for i in range(10): s=math.sin(i*2.7)*(.8 if i<6 else 3.); add(o,rect(-13+s,-13-s,13+s,13-s*.5),6+i*24.4,6+(i+1)*24.4,**RES)
def pack():
    v=np.array([p for f in F for p in f[0]],np.float32); uv=np.array([p for f in F for p in f[1]],np.float32); fl=np.array([len(f[0]) for f in F]); return v,uv,fl,[f[2] for f in F]
