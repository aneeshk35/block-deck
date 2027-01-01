// Nether fortress: a flowing crusted lava sea, streaming lava falls, heat light breathing on the walls, fog banks between depths, embers and ash.
#include "cam.hlsl"
#define LAVA 19.
static float tm=0.;   // time used everywhere here: t, or t-7200 while the two-hour clock wrap is blended
float flickT(float seed,float amt,float hz){return 1.+amt*(2.*vn(float2(tm*hz,seed*13.7+.5))-1.);}
float windT(float base,float gust){return base*tm+gust*(sin(tm*.19)*2.1+sin(tm*.083+1.)*4.7);}
float ash(float2 p,float cell,float size,float v,float wd,float sway,float dens,float sd){p.x-=wd;p.y-=v*tm;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(i+sd*31.);if(h.z>dens)return 0.;
 float2 f=(frac(p/cell)-.5)*cell,c=(h.xy-.5)*2.*float2(max(cell*.5-size-abs(sway),0.),cell*.5-size);c.x+=sway*sin(tm*(.6+.7*h.x)+h.y*6.28);float s=size*(.65+.35*h.y);return saturate(1.-smoothstep(s*.35,s,length(f-c)));}
static const float2 OFS[8]={float2(1.5,0),float2(-1.5,0),float2(0,1.5),float2(0,-1.5),float2(2,2),float2(-2,2),float2(2,-2),float2(-2,-2)};
static const float4 FALL[6]={float4(17,29,121,1.),float4(93,106,106,1.),float4(172,177,58,.5),float4(203,205,148.5,.45),float4(66,70,62,.5),float4(136,140,36,.4)}; // x0,x1,z,strength
static const float TOP[6]={84.,86.,78.,42.,80.,82.};
// temperature 0-1 -> light
float3 heat(float k){k=saturate(k);return lerp(float3(.010,.0028,.0022),float3(.62,.055,.006),smoothstep(.02,.34,k))+float3(2.1,.46,.030)*smoothstep(.28,.70,k)+float3(1.7,1.55,.42)*smoothstep(.68,1.,k);}
static float calm=1.; // cooler crust behind the dock and the calendar
// nearest and second nearest plate centre on a wandering grid: x,y = distances, z = plate number 0-1
float3 plates(float2 q,float sd){float2 i=floor(q),f=q-i;float a=9.,b=9.;float2 id=0;
 [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){float2 g=float2(x,y),c=fmod(i+g+4096.,1024.)+sd;float2 h=h22(c);float2 o=g+.5+.40*sin(tm*(.05+.10*h.yx)+h*6.283)-f;float e=dot(o,o);if(e<a){b=a;a=e;id=c;}else if(e<b)b=e;}
 return float3(sqrt(a),sqrt(b),h21(id));}
// the sea: great rafts of cooled crust with bright seams, small dull cracks inside them, and cold regions that drift by; w = world x,z ; d = distance
float2 sea(float2 w,float d){
 float px=smoothstep(95.,60.,d);w-=float2(.055,.483)*tm;       // the whole surface slides towards the viewer, pixels and all
 float2 tx=floor(w*8.);w=lerp(w,(tx+.5)/8.,px);float2 q=w/4.6;
 float grain=h21(fmod(tx+65536.,4096.)),stone=h21(fmod(floor(w*2.+.001)+65536.,4096.)+71.);
 float young=smoothstep(.40,.63,fbm(q*.15+float2(tm*.004,31.),3));  // 0 = cold thick crust, 1 = fresh and open; travels with the surface
 young*=lerp(.12,1.,calm);
 q+=(vn2(q*.55+float2(tm*.016,3.))-.5)*1.0+(vn2(q*1.9+float2(7.,-tm*.03))-.5)*.34;
 float fine=fbm(q*4.3+float2(0,tm*.05),3);
 float3 A=plates(q*.40+5.,0.),B=plates(q*1.12,511.);
 float ea=(A.y-A.x)*2.5+(fine-.5)*.20,eb=B.y-B.x+(fine-.5)*.20;
 float along=vn(q*.75+float2(9.,tm*.05));                      // seams open and close along their length
 float wide=lerp(.55,1.5,young)*lerp(.45,1.45,along);
 float main1=exp(-max(ea,0.)*6.5/wide)*lerp(.37,.84,young)*lerp(.60,1.12,along)+exp(-max(ea,0.)*34.)*lerp(.10,.20,young)*(.5+along)*smoothstep(80.,45.,d);  // dull glow with a thin hot core
 float small=exp(-max(eb,0.)*15.)*lerp(.07,.46,young)*(.45+.8*B.z)*(.75+.4*vn(float2(B.z*61.+tm*.31,7.)));
 float vein=smoothstep(.09,.0,abs(fine-.5))*.15*young;         // hairline glow inside a plate
 float pool=smoothstep(.80,1.,young)*smoothstep(.50,.72,along)*.26*(.6+.8*fine);  // rare open pools
 float k=max(main1,small)+.35*min(main1,small)+vein+pool+.10*exp(-max(ea,0.)*1.6)*(.35+young);
 k*=lerp(.62,1.,calm)*lerp(1.,.74,smoothstep(45.,115.,d));
 float nr=smoothstep(75.,35.,d);k*=1.-.20*nr*young;k=min(k,.56)+max(k-.56,0.)*lerp(.75,.34,nr);  // big near seams stay orange instead of burning out
 float g=(.30+.85*smoothstep(.32,.68,fine))*(.30+.85*grain+.35*stone)*smoothstep(.04,.30,min(ea,eb+.15))*(.45+.9*B.z)*(.7+.6*A.z);
 return float2(lerp(k,.36+.16*young,smoothstep(80.,190.,d)),g*smoothstep(110.,60.,d));}
// a lava fall: long streaks rushing down, clots of crust, white-hot core
float pour(float3 w,float sd,float e){float y=(floor((w.y+tm*7.5)*3.)+.5)/3.;float x0=(floor(w.x*4.)+.5)/4.;float x=x0+(vn(float2(y*.10,sd))-.5)*1.2;
 float s=fbm(float2(x*1.25+sd*9.,y*.12),3),u=vn(float2(x*3.4,y*.26+sd*5.)),v=vn(float2(x*1.1+20.,y*.13+sd));
 float k=.40+.62*smoothstep(.36,.80,s*.6+u*.4)-.34*smoothstep(.55,.85,v+.30*(u-.5));return saturate(k*lerp(.62,1.,smoothstep(0.,1.3,e))+.06);}
// one layer of embers rising with a wandering path
float ember(float2 p,float cell,float size,float v,float dens,float sd){p.y+=v*tm;p.x-=windT(3.,2.)*v/40.;float cx=floor(p.x/cell);p.y+=h11(cx+sd*7.)*cell*9.;float2 i=float2(cx,floor(p.y/cell));float3 h=h33(fmod(i+9000.,4096.)+sd*31.);if(h.z>dens)return 0.;
 float2 f=(frac(p/cell)-.5)*cell,c=(h.xy-.5)*cell*.36;c.x+=cell*.13*sin(tm*(.5+h.x)+h.y*6.3);float2 e=f-c;e.y*=.62;float r=size*(.35+.95*h.y*h.y);
 return (.35+.65*vn(float2(tm*(1.5+3.*h.x),h.y*63.)))*(smoothstep(r,r*.3,length(e))+.10*exp(-dot(e,e)/(r*r*6.))*smoothstep(cell*.19,cell*.10,length(f-c)));}
// lava bubbles: every few seconds one swells somewhere on the sea, bursts and throws droplets. xyz = place, w = seconds since it burst
float4 burst(int j){float per=7.3+j*3.1,x=tm/per+j*.37,n=fmod(floor(x),4096.);float2 h=h22(float2(n+3.,j*7.+1.));float z=lerp(168.,196.,h.y),dz=CP.z-z;return float4(CP.x+dz*lerp(j==0?-1.15:-.42,j==0?-.55:.80,h.x),LAVA,z,frac(x)*per-1.6);}
float3 drops(float2 p,float d){float3 s=0;[loop]for(int j=0;j<3;j++){float4 b=burst(j);if(b.w<0.||b.w>2.2)continue;float2 o=proj(b.xyz);float k=1272./(CP.z-b.z);float2 e=(p-o)/k;if(abs(e.x)>6.||e.y>1.||e.y<-6.||d<depthOf(b.xyz)-1.5)continue;
 [loop]for(int i=0;i<9;i++){float2 h=h22(float2(i*3.1+j*17.,fmod(floor(b.x*9.),977.)));float T=b.w-h.y*.18;float vy=3.2+4.6*h.x;float2 c=float2((h.y-.5)*4.6*T,-(vy*T-4.6*T*T));if(T<0.||c.y>.1)continue;float2 v=e-c;float q=dot(v,v),rr=.03+.10*h.y*h.y;s+=float3(3.2,1.05,.16)*(smoothstep(rr,rr*.4,sqrt(q))+.10*exp(-q/(rr*rr*9.)));}}return s;}
float3 haze(float3 rd){float y=rd.y;float3 c=lerp(float3(.40,.030,.012),float3(.020,.0035,.0060),smoothstep(-.02,.34,y));return c+float3(.50,.115,.013)*exp(-abs(y+.055)*17.);}
float3 view(float2 p){
 {float2 a=(p-float2(2040.,1420.))/float2(480.,150.),b=(p-float2(540.,1575.))/float2(420.,340.);calm=1.-.8*max(exp(-dot(a,a)),exp(-dot(b,b)));}
 float3 rd=ray(p);float d=tex(T4,p).r;float wy=CP.y+rd.y*min(d,300.);
 // heat shimmer: only in the hot air just above the lava, growing with distance
 float hot=exp(-max(wy-LAVA,0.)*.16)*smoothstep(45.,130.,d);
 float2 q=p+hot*float2(vn(float2(p.x*.035,p.y*.055+tm*1.7))-.5,(vn(float2(p.x*.03+9.,p.y*.05+tm*1.3))-.5)*.6)*5.;
 float4 m=tex(T3,q);d=tex(T4,q).r;rd=ray(q);float3 w=CP+rd*d;
 float3 c=0;float lava=m.a;float cov=m.a+m.r;float2 qr=q;float dl=d;
 // on outlines, take the rock from the rock side and the lava from the lava side, so nothing leaks across
 if((cov>.01&&cov<.99)||(m.a>.01&&m.a<.99)){float lo=cov,hi=m.a;[loop]for(int j=0;j<8;j++){float2 o=OFS[j];float4 mm=tex(T3,q+o);if(mm.a+mm.r<lo){lo=mm.a+mm.r;qr=q+o;}if(mm.a>hi){hi=mm.a;dl=tex(T4,q+o).r;}}}
 // rock and brick lit by the lava: the glow swells and fades in slow patches, stronger near the surface
 float br=vn(w.xz*.045+float2(tm*.11,-tm*.07)),b2=vn(float2(tm*.55,w.x*.03+w.z*.02));
 float low=exp(-max(w.y-LAVA,0.)*.045);
 float3 heatL=tex(T0,qr).rgb;
 {float g=dot(heatL,float3(.3,.6,.1));heatL=lerp(heatL,g*float3(1.25,.92,1.0),.22);}
 c=heatL*1.05*lerp(.42,1.,exp(-max(w.y-52.,0.)*.030))*lerp(1.,.45+.95*br+.22*(b2-.5),.45+.5*low);
 // lamps, windows and crystals: each window has its own fire
 float3 cell=floor((w+rd*.05)/float3(2.5,7.,2.5));float wh=h21(cell.xz+cell.y*17.);float fire=1.+m.b*(1.-lava)*(.42*(vn(float2(tm*(1.6+wh*2.),wh*61.))-.5)*2.+.12*(vn(float2(tm*8.,wh*47.))-.5));
 float3 warm=lerp(float3(1.,.66,.40),1.,saturate(m.b*2.));c+=warm*(tex(T1,qr).rgb*flickT(1.,.13,1.6)*flickT(5.,.05,7.)+tex(T2,qr).rgb*flickT(2.,.13,1.3)*flickT(6.,.05,6.))*fire;
 // lava, wherever the render says there is some
 float3 lv=0;float crust=0,open=0,far=0;
 if(lava>.004){w=CP+rd*dl;if(w.y>LAVA+.35){float s=0;[loop]for(int i=0;i<6;i++)if(abs(w.z-FALL[i].z)<4.&&w.x>FALL[i].x-1.&&w.x<FALL[i].y+1.)s=i+1.;float3 u=w;int fi=max((int)s-1,0);if(s>.5)u=CP+rd*(FALL[fi].z-CP.z)/rd.z;lv=heat(pour(u,s,s>.5?min(u.x-FALL[fi].x,FALL[fi].y-u.x):1.))*1.15;}else {if(rd.y<-.01)w=CP+rd*(LAVA-CP.y)/rd.y;float2 sk=sea(w.xz,dl);float k=sk.x;crust=sk.y;[loop]for(int j=0;j<3;j++){float4 b=burst(j);float2 e=w.xz-b.xz;float r2=dot(e,e);if(r2<30.){float g=b.w<0.?smoothstep(-1.6,0.,b.w):exp(-b.w*1.4);k+=g*.75*exp(-r2/1.1);if(b.w>0.){float rr=sqrt(r2)-b.w*1.5;k+=.45*exp(-rr*rr*14.-b.w*1.5);}}}lv=heat(k)+crust*float3(.050,.017,.013)*(1.-smoothstep(.2,.5,k));}}
 // beyond the edge of the block world the sea simply goes on
 if(m.r>.004&&rd.y<-.001){float dd=(LAVA-CP.y)/rd.y;float3 g=CP+rd*dd;open=1;far=smoothstep(180.,900.,dd)*step(.5,m.r);float3 o=heat(sea(g.xz,dd).x);d=lerp(d,min(dd,600.),step(.5,m.r));lv=lerp(o,lv,saturate(lava/max(lava+m.r,.001)));}
 lv*=1.-far;float lm=saturate(lava+m.r*open);c=c*(1.-saturate(lava+m.r))+lv*lm;
 // air: even haze plus drifting banks that sit between fixed depths
 float cx=(p.x-1500.)/900.;float3 hz=haze(rd)*(.75+1.0*exp(-cx*cx)+.9*(fbm(float2(p.x*.0032-tm*.012,p.y*.008+tm*.006),4)-.5));float sky=m.r*(1.-open);float rz=-rd.z,zd=d*rz,dd=lerp(zd,600.,sky);
 float tr=exp(-max(dd-104.,0.)*.0062);
 static const float PL[5]={80.,104.,128.,160.,208.};
 [loop]for(int k=0;k<5;k++){float in0=smoothstep(PL[k]-7.,PL[k]+9.,dd);if(in0>0.){float3 f=CP+rd*PL[k]/rz;float dir=(k&1)?-1.:1.;float am=k<2?.17:.36;float n=fbm(float2(f.x*.028+dir*tm*(.030+.006*k)+k*13.,f.y*.060-tm*.012+k*7.),4);
  tr*=1.-in0*am*smoothstep(.36,.78,n)*exp(-max(f.y-24.,0.)*.030);}}
 c=lerp(hz*(.92+.16*vn(float2(tm*.23,3.))),c,tr);
 // where the falls hit the sea: a boiling glow and hot mist
 [loop]for(int f=0;f<6;f++){float z=FALL[f].z,dz=CP.z-z;if(zd<dz-3.)continue;float k=1272./dz;float2 o=float2(1700.+(clamp(CP.x+(p.x-1700.)/k,FALL[f].x,FALL[f].y)-CP.x)*k,960.+(CP.y-LAVA)*k);float2 e=(p-o)/k;if(dot(e,e)>420.)continue;float n=.55+.9*vn(float2(p.x/k*.35+f*9.,p.y/k*.35+tm*1.5));c+=FALL[f].w*float3(1.05,.19,.018)*(.55*exp(-length(e*float2(1.,e.y<0.?.8:2.2))*.38)*n+.10*exp(-abs(p.x-o.x)/k*.30)*smoothstep(1.5,-1.5,e.y))*saturate(1.3-dot(e,e)/323.);}
 [loop]for(int g=0;g<6;g++){float dz=CP.z-FALL[g].z;if(zd<dz-3.)continue;float k=1272./dz,x0=1700.+(FALL[g].x-CP.x)*k,x1=1700.+(FALL[g].y-CP.x)*k;float dx=max(max(x0-p.x,p.x-x1),0.)/k;if(dx>26.)continue;c+=FALL[g].w*(g==3?.35:1.)*float3(.30,.050,.006)*exp(-dx*.26)*saturate(1.-dx/26.)*(.8+.4*vn(float2(tm*.9+g*7.,wy*.12+tm*.8)))*(1.-lava*step(zd,dz+4.))*smoothstep(TOP[g]+3.,TOP[g]-26.,CP.y+(960.-p.y)/k)*smoothstep(LAVA-6.,LAVA+4.,CP.y+(960.-p.y)/k);}
 c+=tex(T5,p).rgb*float3(.50,.20,.085)*(.92+.16*vn(float2(tm*1.4,p.x*.004)));c+=drops(p,d);
 // embers and ash at real distances
 float up=saturate(1.15-p.y/-1.);up=smoothstep(-100.,1500.,p.y)*(.25+1.3*smoothstep(.35,.7,vn(float2(p.x*.0042+tm*.02,p.y*.002+tm*.05))));
 float e=ember(p,44.,1.5,26.,.24*up+.02,1.)*.8*step(100.,d)+ember(p+31.,84.,2.3,44.,.22*up+.02,2.)*step(55.,d)+ember(p+77.,170.,3.4,74.,.20*up+.01,3.)*1.4*step(24.,d);
 c+=e*float3(3.2,.85,.10);
 float wd=windT(6.,3.);float as=ash(p,58.,1.7,15.,wd*.6,9.,.40,5.)*step(60.,d)*.5+ash(p+40.,130.,2.7,27.,wd,16.,.34,6.)*.6;
 c=lerp(c,float3(.17,.075,.055),as*.8);
 return film(c,p);}

// the engine's clock restarts every two hours: melt the last seconds into the first ones so nothing jumps
float3 scene(float2 p){float3 c=0;float k=smoothstep(7193.,7199.9,t);[loop]for(int i=0;i<2;i++){float w=i?k:1.-k;if(w<=0.)continue;tm=t-7200.*i;c+=w*view(p);}return c;}
