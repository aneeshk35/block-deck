// Event Horizon: a black hole with a real bent-light disc. Light paths are baked (blend/blackhole_bake.py, own code); gas, stars, dust, planet and ship move live.
#include "cam.hlsl"
// The engine's clock restarts every 7200 s. All motion here runs on tt, and the last ten seconds melt into the first moment, so nothing jumps.
static float tt=0;
#define t tt
#define LOW 4
static const float TAU=6.2831853;
// where a pixel really looks after the hole has bent its light, in sky pixels round the hole; w = 0 inside the shadow
float3 sky(float2 p){float2 a=p-HC;float l=max(length(a),1e-3),th=atan(l/FL);float x=pow(saturate((th-THC)/(TMX-THC)),1./3.);float b=T4.SampleLevel(S,float2((x*4095.+.5)/4096.,.25),0).r;return float3(a/l*(th-b)*FL,saturate((l-SHR)*.8+.5));}
// pin-sharp stars: J turns sky offsets back into screen pixels, so stars stay points while the hole drags them about
float3 starfield(float2 q,float2x2 Ji,float cell,float dens,float size,float gain,float sd){
 float2 i=floor(q/cell);float3 h=h33(i+sd*11.),k=h33(i*1.7+sd*5.+3.);if(h.z>dens)return 0.;
 float2 d=mul((frac(q/cell)-.5)*cell-(h.xy-.5)*cell*.72,Ji);float m=pow(k.x,6.);float s=size*(.75+.8*m);float r2=dot(d,d);
 float tw=k.y>.72?1.+.38*sin(t*(.7+2.*k.z)+k.x*40.):1.;float3 c=k.z<.25?float3(1.,.72,.46):k.z<.5?float3(1.,.93,.84):float3(.66,.80,1.);
 return c*tw*gain*(.10+1.5*m)*(exp(-r2/(s*s))+.035*m*exp(-r2/(s*s*22.)));}
float4 lowA(float2 p){float2 q=sky(p).xy/430.;q+=float2(t*.0024,t*.0006);
 float2 w=float2(fbm(q*1.3+float2(3.,t*.006),4),fbm(q*1.3+float2(t*.005,41.),4))-.5;float a=fbm(q*1.1+w*2.6+7.,6),b=fbm(q*2.3-w*1.9+23.+float2(0,t*.004),6),d=fbm(q*2.9+w*3.2+60.,6);
 float body=smoothstep(.30,.80,a),wisp=smoothstep(.22,.80,fbm(q*4.6+w*4.+90.,5)),dk=smoothstep(.70,.34,d);
 float3 c=lerp(float3(.007,.023,.040),float3(.034,.020,.034),smoothstep(.30,.72,fbm(q*.8+w*.6+77.,3)))*body*(.30+1.25*wisp*wisp+.5*b*b)*(.15+.85*dk)+float3(.0007,.0013,.0026);
 c*=lerp(.22,1.,smoothstep(40.,420.,length(sky(p).xy)))*(p.x<1300.?1.35:1.35-.35*saturate((p.x-1300.)/300.));
 return float4(lerp(float3(.002,.004,.007),c,smoothstep(1.35,2.1,length(p-HC)/SHR)),1);}
#undef t
float4 low(float2 p){tt=t;float4 c=lowA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,lowA(p),k);}return c;}
#define t tt
// the kit's drifting specks, on this look's own clock
float specks(float2 p,float cell,float size,float2 v,float dens,float sd){p-=v*t;float2 i=floor(p/cell);float3 h=h33(i+sd*17.);if(h.z>dens)return 0.;float2 c=(h.xy-.5)*cell*.5+cell*.14*float2(sin(t*(.4+h.x)+h.y*6.),cos(t*(.3+h.y)+h.x*6.));float l=.5+.5*sin(t*(.5+h.y*1.3)+h.x*40.);return l*smoothstep(size,0.,length((frac(p/cell)-.5)*cell-c));}
// the gas orbits a little flatter than Kepler, so the outer disc still visibly drifts; two copies of the gas, each sheared by its own orbit speed, faded into each other before they wind up
float3 heat(float r,float sh){float k=saturate(log(max(r,5.)/6.)/log(8.)-sh);return k<.4?lerp(float3(1.,.82,.58),float3(1.,.60,.27),k/.4):lerp(float3(1.,.60,.27),float3(1.,.36,.115),(k-.4)/.6);}
float4 gasTap(float u,float v){return (T2.SampleLevel(SW,float2(u,v),0)-.5)*6.;}
// four samples inside the pixel for the threads, bright ones held back, so hair-thin filaments stay unbroken lines; everything smooth is worked out once
static const float2 RG[4]={float2(-.125,-.375),float2(.375,-.125),float2(.125,.375),float2(-.375,.125)};
float4 disc4(Texture2D m,float2 uv,float2 px,float bz,out float r){
 float2 h[4];float4 rs;int i;[unroll]for(i=0;i<4;i++){h[i]=(m.SampleLevel(S,uv+RG[i]*px,0).rg-.5)*192.;rs[i]=length(h[i]);}
 r=dot(rs,.25);if(r<5.2||r>88.)return 0.;
 float2 g=float2(dot(rs,float4(-.125,.375,.125,-.375)),dot(rs,float4(-.375,-.125,.375,.125)))/.3125;float fp=min(length(g),4.)*.5/(r*2.89);
 const float P=24.;float a=frac(t/P),b=frac(a+.5),n0=floor(t/P),n1=floor(t/P+.5);float w=smoothstep(0.,1.,abs(2.*a-1.)),wn=6./sqrt(w*w+(1.-w)*(1.-w));
 float v=log(r/5.)/2.89,e=3.3*smoothstep(5.7,7.6,r)*pow(8./r,2.2)*(1.-smoothstep(55.,88.,r));
 // rings of thinner gas far out
 e*=1.-.55*smoothstep(14.,24.,r)*smoothstep(.45,.75,vn(float2(v*42.,3.)));
 float gd=sqrt(max(1.-3./max(r,3.05),.02))/(1.-bz*pow(max(r,3.),-1.5));
 // a rare flare: one arc brightens as it orbits
 float fk=floor(t/210.),fa=frac(t/210.)*210.-60.,fl=0.;[branch]if(fa>0.&&fa<22.){float fr=9.+7.*h11(fk);float dp=frac(atan2(h[0].y,h[0].x)/TAU-fa*pow(6./fr,1.2)/24.+h11(fk+7.)+.5)-.5;fl=smoothstep(0.,5.,fa)*smoothstep(22.,8.,fa)*exp(-dp*dp*160.-(r-fr)*(r-fr)*.35);}
 float3 hc=heat(r,.35*log(max(gd,.3)))*e*pow(gd,1.7)*(1.+1.1*fl)*(1.+.05*sin(t*.31)*sin(t*.113+1.));float hm=max(hc.r,hc.b),kd=.80+.30*smoothstep(16.,8.,r);
 float ad=smoothstep(5.7,8.,r)*2.4*pow(9./max(r,9.),1.25);float4 f=smoothstep(.55,.16,fp*float4(9.,45.,140.,360.));
 float I=0.,al=0.;[unroll]for(i=0;i<4;i++){float ri=rs[i],q=6./ri,om=pow(q,1.2)/24.,o0=5.3*q*sqrt(q)/24.,ph=atan2(h[i].y,h[i].x)/TAU,vi=log(ri/5.)/2.89;
  float4 x=(lerp(T2.SampleLevel(SW,float2(ph-om*a*P-o0+n0*.377,vi+n0*.21),0),T2.SampleLevel(SW,float2(ph-om*b*P-o0+n1*.377+.19,vi+n1*.21+.43),0),w)-.5)*wn*f;
  float k=exp(dot(x,float4(.50,.52,.44,.34))*kd-.32);I+=k/(1.+k*hm);al+=1.-exp(-ad*exp(dot(x.xy,float2(.36,.30))));}
 I*=.25;return float4(hc*I/max(1.-I*hm,.02),al*.25*(1.-smoothstep(50.,86.,r)));}
float3 planet(float2 p,float3 c){
 const float2 PC=float2(300,2010);const float PR=720.;const float3 L=normalize(float3(.84,.44,-.20));float2 o=float2(p.x-PC.x,PC.y-p.y)/PR;float l=length(o);if(l>1.16)return c;
 float px=1./PR;float cov=saturate((1.-l)/px+.5);float lit=saturate(dot(o/max(l,1e-3),normalize(L.xy))*1.15-.12);
 float h=max(l-1.,0.)*PR;float3 air=float3(.30,.56,1.)*(.22*exp(-h/5.)+.055*exp(-h/22.))*lit*lit;c+=air*(1.-cov);
 if(cov>0.){float3 n=float3(o,sqrt(max(1.-l*l,1e-4)));const float3 ax=normalize(float3(-.32,.94,.12));float3 ex=normalize(cross(ax,float3(0,0,1))),ez=cross(ex,ax);float3 m=float3(dot(n,ex),dot(n,ax),dot(n,ez));
  float2 uv=float2(atan2(m.z,m.x)/TAU+t*3./7200.,acos(clamp(m.y,-1.,1.))/3.14159265);float4 x=T6.SampleLevel(SW,uv,0);float3 e=normalize(cross(n,ax)),s=cross(e,n);s*=dot(s,ax)>0.?-1.:1.;
  float2 g=(x.xy-.5)*4.3;float3 N=normalize(n-(e*g.x+s*g.y)*.17);float nl=dot(n,L);float df=saturate(dot(N,L))*smoothstep(-.05,.10,nl);
  float3 al=lerp(float3(.13,.125,.13),float3(.50,.47,.44),saturate((x.z-.28)*1.9));float3 k=al*df*float3(1.,.74,.46)*.95+al*float3(.0016,.0022,.0036);
  float fr=pow(1.-n.z,4.);k+=float3(.25,.50,1.)*fr*saturate(nl*2.+.25)*.35;c=lerp(c,k,cov);}
 return c;}
float glowdot(float2 d,float s){float r=dot(d,d);return exp(-r/(s*s))+.045/(1.+r*r/(s*s*s*s*40.))*exp(-r/(s*s*70.));}
float3 ship(float2 p,float3 c){
 // whole turns per 7200 s, here and on the planet, so neither doubles up while the clock restarts
 const float2 SZ=float2(270,150);float2 o=float2(760,1128)+float2(52.*sin(t*TAU*31./7200.),10.*sin(t*TAU*47./7200.+1.)+1.5*sin(t*TAU*264./7200.));float2 d=p-o;if(abs(d.x)>330.||abs(d.y)>150.)return c;
 // engine glow: a thin blue breath that wavers
 float2 e=d-(float2(.085,.466)-.5)*SZ;float2 ax=normalize(float2(-1.,-.083)),tn=float2(-ax.y,ax.x);float x=dot(e,ax),y=dot(e,tn);float w=3.6+max(x,0.)*.045;
 float pl=smoothstep(-6.,1.,x)*exp(-max(x,0.)/46.)*exp(-y*y/(w*w))*(.75+.5*vn(float2(x*.09-t*9.,3.+t)))*(1.+.10*(vn(float2(t*7.,.5))-.5));c+=float3(.22,.50,1.)*pl*.75+float3(.3,.6,1.)*.55*exp(-dot(e,e)/70.);
 float2 u=d/SZ+.5;
 if(all(abs(u-.5)<.5)){float2 k=.25/SZ;float4 s=.25*(T7.SampleLevel(S,u+k,0)+T7.SampleLevel(S,u-k,0)+T7.SampleLevel(S,u+float2(k.x,-k.y),0)+T7.SampleLevel(S,u+float2(-k.x,k.y),0));c=c*(1.-s.a)+s.rgb;}
 // beacon: a short white flash every four seconds; wing lamps breathe red
 float f=frac(t/4.)*4.;float fl=smoothstep(0.,.04,f)*smoothstep(.26,.12,f)+.7*smoothstep(.34,.38,f)*smoothstep(.56,.44,f);c+=float3(1.,.95,.88)*(5.*fl+.10)*glowdot(d-(float2(.840,.238)-.5)*SZ,2.3);
 float rd=pow(.5+.5*sin(t*TAU*1948./7200.),3.);c+=float3(1.,.10,.05)*(.25+1.7*rd)*(glowdot(d-(float2(.314,.055)-.5)*SZ,1.5)+glowdot(d-(float2(.358,.915)-.5)*SZ,1.5));
 return c;}
// specks of dust close to us, catching the light of the disc
float3 dust(float2 p){float g=.35+.65*exp(-abs(p.y-1250.+(p.x-1080.)*.12)/420.);float a=specks(p,190.,1.7,float2(9.,-2.2),.42,3.)*.30+specks(p+77.,330.,2.4,float2(17.,-4.5),.36,5.)*.42;return float3(1.,.62,.32)*a*g;}
// every three minutes a small craft leaves the ship and drops toward the planet
float3 shuttle(float2 p,float3 c){float f=frac(t/180.+.35)*180.;if(f>75.)return c;float k=f/75.;float2 a=float2(745,1150),m=float2(700,1330),b=float2(420,1560);float2 o=lerp(lerp(a,m,k),lerp(m,b,k),k),v=normalize(lerp(m-a,b-m,k));float2 d=p-o;if(dot(d,d)>3600.)return c;
 float e=smoothstep(0.,4.,f)*smoothstep(75.,66.,f);float x=-dot(d,v),y=dot(d,float2(-v.y,v.x));c+=float3(.30,.58,1.)*e*(.7*smoothstep(-1.,2.,x)*exp(-max(x,0.)/11.)*exp(-y*y/2.2));c+=float3(1.,.93,.82)*e*(1.3+.5*sin(t*5.)*sin(t*3.1))*glowdot(d,1.25);return c;}
float3 sceneA(float2 p){
 float3 sk=sky(p);float2 q=sk.xy;float2 jx=ddx_fine(q),jy=ddy_fine(q);float det=jx.x*jy.y-jx.y*jy.x;float mag=max(abs(det),1e-4);float2x2 Ji=float2x2(jy.y,-jx.y,-jy.x,jx.x)/(det<0.?-mag:mag);
 float2 s=q+float2(.7,.16)*t;float3 c=0;
 float3 st=starfield(s,Ji,23.,.55,.62,.55,1.)+starfield(s*1.+400.,Ji,61.,.55,.80,1.3,2.)+starfield(s*1.+900.,Ji,210.,.42,1.15,3.2,3.);
 float3 ne=tex(LO,p).rgb;
 float3 ry=normalize(float3((p-HC)/FL,1.));float bz=dot(BX.xyz,float3(ry.z,ry.xy));float rr=length(p-HC),r1,r2;
 float4 e1=disc4(T0,p/REF,1./REF,bz,r1);
 // photon ring, then the disc seen under the hole, then the disc itself
 float2 bu=(p-HC+BOXR)/(2.*BOXR);bool bx=all(bu>0.)&&all(bu<1.);float4 e2=0;float3 ring=0;
 if(bx){float an=atan2(p.y-HC.y,p.x-HC.x);float2 b=.45/(2.*BOXR);
  // the innermost images are thinner than a pixel: above the disc, hold the last clean one and end it on one smooth edge
  float up=smoothstep(-10.,120.,HC.y-p.y-.17*(p.x-HC.x)),ie=smoothstep(SHR+.6,SHR+3.6,rr);ie*=ie;float2 rs=(HC-p)*(1.-max(rr,SHR+3.2)/max(rr,1.))/(2.*BOXR);
  if(abs(rr-SHR)<18.){[unroll]for(int i=0;i<4;i++){float2 o=bu+(float2(i&1,i>>1)*2.-1.)*b;ring+=.25*lerp(T5.SampleLevel(S,o,0).rgb,ie*T5.SampleLevel(S,o+rs,0).rgb,up);}ring*=1.+.22*(vn(float2(an*9.,t*.9))-.5)+.25*(vn(float2(an*3.-t*.25,7.))-.5);}
  // close to the shadow this image is only a few pixels thick: sixteen samples keep its edge smooth
  [branch]if(abs(rr-SHR-4.)<20.){float w;[loop]for(int k=0;k<4;k++){float4 q4=disc4(T1,bu+(float2(k&1,k>>1)-.5)*.6/(2.*BOXR),.6/(2.*BOXR),bz,w);q4.rgb/=1.+max(q4.r,q4.b);e2+=q4*.25;}e2.rgb*=lerp(1.,ie,up)/max(1.-max(e2.r,e2.b),.02);}
  else if(rr<BOXR)e2=disc4(T1,bu,1./(2.*BOXR),bz,r2);}
 // dense gas hides the sky behind it
 c+=(st*smoothstep(12.,3.,mag)*(.75+14.*ne.b)+ne)*sk.z*pow((1.-e1.a)*(1.-e2.a),1.8)*exp(-2.5*max(e1.r,e2.r));
 c=(c+ring)*(1.-e2.a)+e2.rgb;c=c*(1.-e1.a)+e1.rgb;
 // glow, fading to true black in the gap and in the shadow
 c+=tex(T3,p).rgb*(1.+.06*sin(t*.31)*sin(t*.113+1.))*min(lerp(.12,1.,smoothstep(SHR-40.,SHR+8.,rr)),lerp(.10,1.,smoothstep(3.6,6.6,r1)));
 // hold the hottest gas just under white so its threads still show
 float pk=max(c.r,c.b);c/=1.+.30*max(pk-.6,0.);
 if(p.x<1200.){c=planet(p,c);c=shuttle(p,c);c=ship(p,c);}
 c+=dust(p)*smoothstep(250.,420.,rr);
 // the gas is a little calmer behind the clock
 float2 k=(p-float2(2180,650))/float2(560,115);c*=1.-.50*exp(-dot(k,k));
 return film(c,p);}
#undef t
float3 scene(float2 p){tt=t;float3 c=sceneA(p);float k=smoothstep(7190.,7200.,t);[branch]if(k>0.){tt=t-7200.;c=lerp(c,sceneA(p),k);}return c+(h21(p+frac(t)*61.)-.5)/255.;}

