"""misty-peaks layers from photos/src/watzmann.jpg (run blend/photos_fit.py peaks first)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from photos_lib import *
o=out('misty-peaks'); up=np.load(TMP+'/peaks_up.npy').astype(np.float32); lo=np.load(TMP+'/peaks_lo.npy').astype(np.float32); K=1.24688
Y,X=np.mgrid[0:H,0:W].astype(np.float32)
# --- sky matte: hand ridge line, then the photo decides inside a narrow band
R=np.array([(0,800),(60,805),(120,790),(170,735),(230,695),(300,697),(330,680),(355,682),(400,655),(470,632),(490,640),(520,635),(545,580),(580,565),(610,558),(650,520),(690,490),(735,477),(750,487),(765,530),(780,570),(795,597),(830,587),(850,612),(880,612),(905,603),(930,577),(945,592),(958,620),(985,605),(1010,635),(1060,610),(1085,602),(1105,605),(1165,575),(1190,515),(1215,500),(1235,445),(1275,395),(1295,385),(1310,395),(1348,372),(1400,405),(1480,465),(1530,500),(1585,550),(1680,595),(1760,645),(1830,700),(1880,703),(1960,737),(2040,740),(2150,780),(2280,797),(2340,822),(2385,848),(2415,862)],float)*K
g=poly(np.vstack([R,[(W+9,H),(-9,H)]])); sure=1-dil(g,20); inner=ero(g,16)
top=poly([(1270*K,-9),(1410*K,-9),(1410*K,45*K),(1270*K,45*K)]); sure*=1-top
sky=inpaint(up,sure); h_=ss(.0,.8,blur(1-sure,24)); sky=lerp(sky,blur(sky,70),h_); sky=lerp(sky,blur(sky,24),ss(.0,.3,h_)*(1-sure)); L=lum(up); d=lum(sky)-L; sat=np.abs(up-sky).max(-1)
fg=np.maximum(inner,ss(.045,.13,np.maximum(d,sat*.8)))*(1-(sure>.5)); fg[:60*2]*=0
fg=np.maximum(fg,ero(dil((fg>.5).astype(np.float32),3),3)*(1-ss(.0,.04,.05-sat)*.6)); fg=np.where(inner>.5,1,fg)
ed=(1-inner)*(sure<.5)*((X>1840*K)|(X<520*K)); fg=np.where(ed>.5,np.minimum(fg,ss(.12,.36,d)),fg)   # tree tops on the ridge: no bright fringe
skym=1-np.clip(fg,0,1)
# sky plate: photo sky everywhere, the hidden part filled softly, then a little life added back
p=resize(blur(sky,2),H//2,W//2)
# --- join the raised mountain to the foreground valley along the forest
rng=np.random.default_rng(1); wob=blur(rng.random((1,W)).astype(np.float32).repeat(9,0),6)[4]; wob=(wob-wob.mean())*160
seam=1262+wob; M=ss(-9,9,Y-seam[None]); base=lerp(up,lo,M)
# colour under the matte edge: pull mountain colour outward so no light fringe is left
solid=(skym<.02).astype(np.float32); col=inpaint(base,solid); e=np.clip(skym*(1-ss(.9,1,skym))*1.6,0,1); base=lerp(base,col,np.where(skym>.02,np.maximum(e,ss(.5,1,skym)),0))
# --- fog plate: brightest fog around each point; base = plate + (trees - plate) * how clear the air is
Ls=blur(lum(lo),3,2); lvl=half(half(Ls)); clo=ero(dil(lvl,34),30); clo=resize(blur(clo,14),H,W); w=ss(.10,.03,clo-Ls)*ss(1400,1440,Y)*(1-poly([(2560,1380),(3010,1380),(3010,1930),(2560,1930)])); A=inpaint(blur(lo,3,2),w); A=blur(A,26); A=lerp(A,A*(np.maximum(clo,.42)/np.maximum(lum(A),.05))[...,None],.5)
fogz=ss(1380,1450,Y+ (X<1000)*0)
con=np.clip(1-lum(base)/np.maximum(lum(A),.05),0,1); near=ss(.42,.70,con)*ss(1455,1500,Y)
# golden tree and the sharp trees in front
gt=poly([(2610,1590),(2640,1520),(2680,1440),(2760,1405),(2880,1415),(3010,1400),(3010,1930),(2660,1930),(2650,1760),(2610,1660)],8); wb=(lo[...,0]+lo[...,1])/2-lo[...,2]; tr=np.maximum(ss(.05,.13,wb),ss(.30,.18,lum(lo))*ss(1490,1530,Y))*gt
near=np.clip(np.maximum(near,blur(dil(tr,2),1,1)),0,1); near=np.maximum(near*.999,blur(near,1,1)*.7)
forest=(1-skym)*(1-ss(1240,1410,Y))
for x,y in [(1945,1506),(1901,1480),(636,1626),(833,1729)]: k=ss(26,14,np.hypot(X-x,Y-y)); base=lerp(base,blur(dil(lum(lo),6),8)[...,None]*A/np.maximum(lum(A),.05)[...,None],k)
base=sharpen(base,1,.3)
save_mask(o('t0.bdl'),rgba(base,skym)); save_hdr(o('t1.bdl'),dith(p,1/400)); save_hdr(o('t2.bdl'),dith(resize(A,H//4,W//4),1/400)); save_mask(o('t3.bdl'),np.dstack([fogz,near,forest,blur(near,5)]))
show('peaks_sky',p); show('peaks_A',A,s=3); show('peaks_mask',np.dstack([skym,near,fogz]),s=1); show('peaks_edge',np.dstack([skym]*3),(1500,440,2300,900)); show('peaks_base',base)
