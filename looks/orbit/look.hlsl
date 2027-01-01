// Orbital Station: a great ring station over a turning planet.
#include "planet.hlsl"
#include "beacons.hlsl"
#include "ships.hlsl"
#define LOW 4
float4 low(float2 p){float2 q=mul(p/420.,float2x2(.82,.57,-.57,.82));float w=(fbm(q*.8+3.,4)-.5)*1.5;float b=exp(-pow((q.x-.55+w*.55)/1.0,2.));float n=fbm(q*2.3+w,5),k=smoothstep(.40,.72,fbm(q*3.1+40.+w*.5,5));
 float3 c=lerp(float3(.030,.045,.110),float3(.100,.060,.105),smoothstep(.35,.7,fbm(q*.9+20.,3)))*b*(.25+1.5*n*n)*(1.-.75*k*b);return float4(c+float3(.0025,.0040,.0090),1);}
float fit(float per){return 7200./round(7200./per);}
float pulse(float x,float per){per=fit(per);float f=frac(x/per)*per;return smoothstep(0.,.10,f)*exp(-max(f-.10,0.)*3.6);}
// one craft from the atlas (t3 sunlit, t4 lamps, t7 coverage): o = place, k = size, box = left, top, width, height in the atlas, en = engine spot from its centre, th = thrust
void craft(inout float3 c,float2 p,float2 o,float k,float4 box,float2 en,float th,float sd){
 if(abs(p.x-o.x)>box.z*.5+150.||abs(p.y-o.y)>box.w*.5+150.)return;float2 q=(p-o)/k,u=q+box.zw*.5;float2 g=q-en;float el=length(g);if(el<150.){c+=float3(.16,.46,1.)*th*(exp(-el/(5.+box.w*.03))*.75+exp(-el/(10.+box.w*.06))*.16)*flick(sd,.16,9.)*smoothstep(150.,60.,el);}
 if(any(u<1.)||any(u>box.zw-1.))return;u=(box.xy+u)/float2(960.,560.);float a=T7.SampleLevel(S,u,0).r;float3 E=T4.SampleLevel(S,u,0).rgb;E/=1.+dot(E,float3(.10,.10,.10));c=c*(1.-a)+T3.SampleLevel(S,u,0).rgb*.80+E*float3(.62,.88,1.12)*lerp(1.,flick(sd,.2,8.),saturate(E.b-1.));
 c+=float3(.22,.52,1.)*th*exp(-el/(6.+box.w*.045))*.45;}
void lamp(inout float3 c,float2 p,float2 o,float3 col,float per,float ph,float z){float2 d=p-o;float r2=dot(d,d);if(r2<2500.){float k=pulse(t-ph,per);c+=col*(k*(exp(-r2/(5.*z*z))*6.+exp(-r2/(60.*z*z))*.6)+.18*exp(-r2/(2.5*z*z)));}}
float ease(float x){x=saturate(x);return x*x*x*(x*(x*6.-15.)+10.);}
void traffic(inout float3 c,float2 p){
 // long haul: small freighter crossing in front of the planet, both screens, about 15 px/s
 {float per=288.,x=frac(t/per+.30),e=fmod(floor(t/per+.30),25.);float2 o=float2(-200.+3500.*x,1390.-190.*x+30.*(h11(e)-.5)-70.*sin(x*3.14));craft(c,p,o,.80,float4(480,440,240,120),SC_E,.75,3.);[unroll]for(int i=0;i<NSC;i++)lamp(c,p,o+SCA[i].xy*.80,SCB[i].rgb,SCA[i].z,SCA[i].w,.7);}
 // shuttles between the ring and the big freighter: leave, coast, brake
 {float per=96.,f=frac(t/per)*per;if(f<70.){float x=ease(f/70.);float2 a=float2(1785,1000),b=float2(2560,1030);float2 o=lerp(a,b,x)+float2(0,-46.*sin(x*3.14));float th=.35+1.5*smoothstep(26.,4.,f);craft(c,p,o,lerp(.44,.58,x),float4(0,440,240,120),SA_E,th,11.);}}
 {float per=7200./52.,f=frac(t/per+.55)*per;if(f<110.){float x=f/110.;float2 o=lerp(float2(3120,700),float2(930,640),x)+float2(0,-60.*sin(x*3.14));craft(c,p,o,.46-.16*x,float4(240,440,240,120),SB_E,1.1,17.);}}}
float win(float sd,float per,float on){float x=t/per+h11(sd)*7.,n=round(7200./per),i=floor(x),f=frac(x)*per;return lerp(step(h11(sd*3.1+fmod(i+n-1.,n)),on),step(h11(sd*3.1+fmod(i,n)),on),smoothstep(0.,.5,f));}
// stars: many faint, few bright, each with its own colour; the twinkle fits the clock
float3 starry(float2 p,float cell,float dens,float sd,float lo,float hi){float2 i=floor(p/cell);float3 h=h33(i+sd*11.);if(h.z>dens)return 0.;float3 g=h33(i+sd*5.+70.);float2 d=(frac(p/cell)-.5)*cell-(h.xy-.5)*(cell-7.);float b=lo*(.25+g.y)+hi*pow(g.x,9.),r2=dot(d,d);
 float k=exp(-r2/(.42+.30*saturate(b)))*b+exp(-r2/5.)*.05*b*b;return k*lerp(float3(1.,.78,.55),float3(.66,.80,1.),smoothstep(.10,.55,g.z))*(1.+.35*sin(t*WK(round(800.+1500.*h.x))+h.y*40.));}
// trams on the ring deck: real positions on the 3D ring (same axes as blend/orbit_station.py)
static const float3 ST=float3(-66.12500,-2.87500,-345.00000),SX=float3(-0.94297,-0.01410,0.33257),SY=float3(0.32588,-0.24269,0.91373),SZ=float3(0.06783,0.97000,0.23345);
void trams(inout float3 c,float2 p){
 if(p.x>1900.||p.y<730.||p.y>1330.)return;
 if(p.y<960.&&p.x>810.&&p.x<1046.)return;   // the spine hides the far side
 float3 r=float3((p.x-1500.)/3000.,(960.-p.y)/3000.,-1.),col=0.;float cov=0.;
 [loop]for(int k=0;k<4;k++){float z=5.0+k*.50;float3 P=r*(dot(ST,SZ)+z)/dot(r,SZ)-ST;float2 q=float2(dot(P,SX),dot(P,SY));float R=length(q);if(abs(R-99.)>7.5)continue;
  float2 L=R>99.?float2(103.4,1.):float2(95.2,-1.);float n=R>99.?4.:3.,laps=R>99.?44.:-35.;
  float s=(frac((atan2(q.y,q.x)/6.2831853-t*laps/7200.)*n+.5)-.5)/n*6.2831853*L.x*L.y;       // units along the track from the nearest tram, + = ahead
  if(k==0){float g=exp(-pow((R-L.x)/1.9,2.))*exp(-pow(max(abs(s)-6.,0.)/3.,2.));c*=1.-.45*g;c+=g*float3(.16,.10,.045)+float3(.8,.95,1.2)*exp(-pow((R-L.x)/1.1,2.))*exp(-max(s-6.,0.)*.42)*step(6.,s)*.55;}
  float w=saturate((.95-abs(R-L.x))/.40+.5)*saturate((6.-abs(s))/.12+.5);float car=smoothstep(.10,.22,abs(abs(s)-2.));
  float3 m=k==0?float3(.03,.032,.038):k==1?lerp(float3(.05,.055,.065),float3(1.9,1.25,.60),smoothstep(.10,.20,abs(frac(s*.8)-.5))*step(abs(s),5.6)):k==2?float3(.42,.43,.46):lerp(float3(.66,.155,.022),float3(.72,.72,.74),smoothstep(5.15,5.3,abs(s)));
  m*=lerp(.12,1.,car);col=lerp(col,m,w);cov=max(cov,w);}
 c=lerp(c,col,cov);}
float3 scene(float2 p){
 float3 rd=ray(p);float cov,air;float3 c=planet(p,rd,cov,air);
 float sp=(1.-cov);if(sp>0.){float3 sk=tex(LO,p).rgb;float vis=1.-saturate(air*1.4);sk+=(starry(p,17.,.34,1.,.16,.9)+starry(p+500.,47.,.40,2.,.45,2.6)+starry(p+900.,230.,.50,3.,1.6,3.4))*vis;
  float2 mq=p-float2(2800,600)+120.;if(all(mq>1.)&&all(mq<239.)){float2 mu=(mq+float2(720,0))/float2(960,560);float ma=T7.SampleLevel(S,mu,0).r;sk=sk*(1.-ma)+T3.SampleLevel(S,mu,0).rgb;}c+=sk*sp;}
 traffic(c,p);
 // the big freighter keeps station on the right, drifting a little
 {float2 o=float2(2640.+13.*sin(t*WK(52)),1020.+5.*sin(t*WK(70)+1.));craft(c,p,o,1.,float4(0,0,720,440),FR_E,.55+.25*sin(t*WK(241)),7.);[loop]for(int i=0;i<NFR;i++)lamp(c,p,o+FRA[i].xy,FRB[i].rgb,FRA[i].z,FRA[i].w,1.);}
 // station: sunlight, then its own lamps
 if(p.x<1959.){float2 u=p/float2(1959.,1920.);float a=T2.SampleLevel(S,u,0).r;float3 A=T0.SampleLevel(S,u,0).rgb,E=T1.SampleLevel(S,u,0).rgb;float id=T6.SampleLevel(S,u,0).r;
  float l=dot(A,.333);float sw=frac(t/48.)*48.*75.-300.;float g=exp(-pow((p.x+p.y*.35-sw)/110.,2.));A*=1.+.04*sin(t*WK(126))+g*saturate(l*.9)*.4;
  float on=id>.02?.05+.95*win(floor(id*255.+.5)*1.7,7200./190.,.86):1.;
  // solar wings: more planet light on the cells, and a slow sheen that slides from cell to cell
  float wg=smoothstep(262.,268.,p.y+(p.x<900.?46.-p.x*.045:20.-p.x*.03))*smoothstep(562.,556.,p.y)*(p.x<850.?smoothstep(850.,838.,p.x):smoothstep(1036.,1046.,p.x))*step(p.y,560.)*a;
  if(wg>0.){float cell=smoothstep(2.2,5.,A.b/(A.r+.0015)),hh=h21(floor(float2(p.x/22.,(p.y+p.x*-.045)/14.)));float sx=-500.+3300.*frac(t/40.),dx=(p.x+p.y*.7-sx)/300.;float sh=exp(-dx*dx);
   A*=1.+wg*(.55+1.15*cell);A+=wg*cell*dot(A,float3(.3,.3,1.))*(float3(.20,.42,.80)*.35+float3(.55,.80,1.10)*sh*2.2);}
  c=c*(1.-a)+A+E*on*(1.+.03*sin(t*WK(1031)+id*50.));}
 trams(c,p);
 float3 bc=0;[loop]for(int i=0;i<NBS;i++){float2 d=p-BSA[i].xy;float r2=dot(d,d);if(r2<8000.){float k=pulse(t-BSA[i].w,BSA[i].z),z=BSB[i].w;bc+=BSB[i].rgb*(k*(exp(-r2/(5.*z*z))*7.+exp(-r2/(70.*z*z))*.8+exp(-r2/900.)*.16)+.25*exp(-r2/(2.5*z*z)));}}c+=bc;
 // sunlit dust drifting past the camera
 float wd=windDist(7.,3.);c+=float3(1.,.93,.80)*(motes(p+float2(0,wd*.6),88.,1.5,float2(9.,-3.),.34,1.)*.30+motes(p-float2(wd,0),170.,2.2,float2(17.,6.),.30,2.)*.42)*smoothstep(2300.,400.,p.x)*smoothstep(0.,4.,t)*smoothstep(7200.,7196.,t);
 return film(c,p);}
