"""neon-city layers from photos/neon-city.jpg (run blend/photos_fit.py city first)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from photos_lib import *
o=out('neon-city'); I=np.load(TMP+'/city.npy').astype(np.float32); K=1.24688; P=lambda l:[(x*K,y*K) for x,y in l]; RL=1419
Y,X=np.mgrid[0:H,0:W].astype(np.float32); box=lambda x0,y0,x1,y1,s=1:poly(P([(x0,y0),(x1,y0),(x1,y1),(x0,y1)]),s)
# street lamps and a tree of the near bank: replaced by the clean promenade beside them
for x0,x1,dx in [(-9,212,206),(684,876,190),(1856,2022,-172),(2018,2186,172)]:
    J=np.roll(I,int(-dx*K),1); I=lerp(I,J,poly(P([(x0,1089),(x1,1089),(x1,1140),(x0,1140)]),3)*ss(1088*K,1094*K,Y) if x0>=0 else ss(212*K,206*K,X)*ss(1092*K,1098*K,Y))
B=[(172,1007),(172,652),(190,652),(190,488),(303,502),(300,795),(322,770),(345,768),(345,640),(348,612),(388,540),(393,540),(428,612),(434,625),(434,672),(450,672),(474,652),(497,672),(500,600),(515,420),(515,350),(533,350),(533,313),(587,325),(588,420),(588,700),(612,1000),(612,1010),(625,1010),(625,942),(703,942),(712,780),(720,655),(770,647),(825,655),(832,800),(855,812),(856,833),(888,836),(887,965),(920,962),(923,800),(927,680),(1000,677),(1030,684),(1035,900),(1045,905),(1040,860),(1048,840),(1075,805),(1075,490),(1050,460),(1045,420),(1060,385),(1095,364),(1098,250),(1087,235),(1092,205),(1103,195),(1102,130),(1100,20),(1106,-9),(1116,-9),(1124,20),(1122,130),(1122,200),(1135,210),(1136,240),(1128,255),(1132,365),(1165,390),(1180,430),(1172,465),(1142,490),(1142,805),(1170,820),(1188,850),(1188,825),(1200,800),(1238,790),(1240,803),(1292,803),(1294,835),(1312,838),(1318,822),(1395,817),(1396,935),(1410,930),(1412,915),(1430,910),(1420,870),(1440,855),(1458,850),(1460,800),(1463,800),(1465,850),(1478,855),(1482,782),(1490,770),(1505,745),(1508,710),(1514,710),(1525,750),(1540,775),(1548,785),(1550,860),(1574,862),(1575,945),(1596,945),(1596,930),(1728,930),(1728,1010),(1850,1008),(1866,1006),(1885,991),(1905,982),(1935,977),(1965,980),(1990,988),(2009,996),(2030,987),(2055,980),(2085,977),(2115,981),(2140,989),(2160,1000),(2178,1012),(2332,1006),(2332,932),(2415,930),(2415,1160),(-9,1160),(-9,1007),(58,1007),(58,828),(101,828),(101,1007)]
g=poly(P(B)); hole=np.maximum(poly(P([(205,508),(284,518),(268,564),(220,560)])),box(1092,494,1122,800)); hole=np.maximum(hole,poly(P([(343,622),(389,530),(393,530),(436,622)]))); hole=np.maximum(hole,poly(P([(1476,782),(1500,700),(1522,700),(1546,778)]))); inner=ero(g,9)*(1-hole); outer=1-dil(g,14)
sky=inpaint(I,outer); d=np.abs(I-blur(sky,3)).max(-1); rule=np.where(g*(1-hole)>.5,ss(.055,.13,d),ss(.13,.24,d))
fg=np.maximum(inner,rule*(1-outer)); fg=np.maximum(fg,ero(g,4)*(1-hole)); fg=np.minimum(fg,1-outer); fg*=1-box(1852,950,2182,1030)*(1-np.clip(g*2,0,1)); fg=np.maximum(fg,(Y>1100*K).astype(np.float32)); fg=np.clip(blur(fg,1,1)*1.3-.15,0,1); skym=1-fg
# clean evening sky without its clouds; the clouds become their own drifting layer
q=half(half(sky)); R=q[...,0]; lowR=blur(ero(R,40),30); cl=ss(.012,.05,R-lowR); wq=half(half(outer))*(1-dil(cl,3)); wq[:24]=0; bg=inpaint(q,(wq>.9).astype(np.float32)); bg=blur(bg,22); bg=resize(bg,H//2,W//2)
full=resize(sky,H//2,W//2); add=np.clip(blur(full,1,1)-bg,0,1); hy,hx=np.mgrid[0:H//2,0:W//2].astype(np.float32)*2+1; win=np.zeros_like(hx)
for x,y,rx,ry in [(728,212,150,115),(1265,275,46,34),(1318,368,150,85),(1232,562,66,46),(1455,554,142,66),(1797,580,150,50),(1535,676,60,26),(785,572,60,34),(405,35,40,30)]:
    win=np.maximum(win,ss(1.12,.42,np.hypot((hx-x*K)/(rx*K),(hy-y*K)/(ry*K))))
add*=win[...,None]
# colour under soft edges comes from the building, never the old sky
solid=(skym<.02).astype(np.float32); col=inpaint(I,solid); base=lerp(I,col,ss(.02,.35,skym)); base=sharpen(base,1,.22)
# windows: every lit pane gets its own number
L=lum(I); bl=fg*(1-ss(1078*K,1086*K,Y))*ss(480*K,490*K,Y); win=ss(.05,.12,L-blur(L,8,2))*ss(.30,.42,L)*bl
no=np.zeros_like(L)
for b in [(400,740,480,780),(314,762,356,790),(1234,808,1284,832),(1314,818,1400,864),(266,782,408,1048),(1358,882,1400,992),(1290,832,1314,860),(512,308,592,424),(1408,914,1434,938),(1010,684,1032,706),(566,1015,626,1045),(188,486,305,705),(345,540,430,622),(720,1050,785,1076),(425,650,522,738)]: no=np.maximum(no,box(*b))
pearl=poly(P([(1104,-9),(1118,-9),(1140,205),(1142,360),(1186,400),(1186,480),(1146,500),(1146,800),(1194,840),(1196,900),(1170,930),(1250,1072),(1034,1072),(1062,930),(1038,900),(1038,840),(1072,800),(1070,500),(1042,480),(1042,400),(1090,360),(1085,205)]),2)*fg
win*=(1-no)*(1-dil((pearl>.1).astype(np.float32),4)); on=win>.35; on&=~((X.astype(int)%34==0)|(Y.astype(int)%22==0))
rng=np.random.default_rng(5); idm=rng.random((H,W),np.float32)*on
for _ in range(34): 
    a=idm.copy(); a[1:]=np.maximum(a[1:],idm[:-1]); a[:-1]=np.maximum(a[:-1],idm[1:]); a[:,1:]=np.maximum(a[:,1:],idm[:,:-1]); a[:,:-1]=np.maximum(a[:,:-1],idm[:,1:]); idm=a*on
idm=(np.floor(idm*1e5)*.6180339)%1*on; idg=dil(idm,2); idm=np.where(on,idm,idg)
neon=np.clip(sum(box(*b,s=2) for b in [(266,782,408,1048),(1360,884,1399,990),(514,310,592,424),(190,488,304,705)]),0,1)*fg
# what the river mirrors: the skyline smeared a little up and down
full2=lerp(base,resize(bg+add*.5,H,W),skym); m=half(half(full2)); 
for _ in range(2):
    c=np.cumsum(np.pad(m,((7,6),(0,0),(0,0)),mode='edge'),0); m=(c[13:]-np.concatenate([c[:1]*0,c[:-13]])[:c.shape[0]-13])/13 if False else m
r4=blur(m,2,2); v=np.stack([np.roll(r4,s,0) for s in range(-5,6)]).mean(0); v[:6]=r4[:6]; v[-6:]=r4[-6:]
save_mask(o('t0.bdl'),rgba(base,skym)); save_hdr(o('t1.bdl'),dith(bg,1/400)); save_mask(o('t2.bdl'),np.dstack([win,idm,pearl,neon])); save_hdr(o('t3.bdl'),add); save_hdr(o('t4.bdl'),v)
show('city_mask',np.dstack([skym,win,pearl*.6+neon*.4])); show('city_bg',bg); show('city_add',add*2); show('city_base',base)
