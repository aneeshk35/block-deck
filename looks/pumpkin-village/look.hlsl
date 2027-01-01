// Pumpkin Village
#define SWAY 4.
#define WATER .5
#define CLOUDS 12.
#define GLOW .8
#define GLOWCOLOR float3(1.,.48,.14)
#define FOG .55
#define FOGCOLOR float3(.50,.32,.48)
#define FOGBAND(y) (smoothstep(.46,.58,y)*(1.-smoothstep(.66,.80,y)))
#define SMOKE PLUME(2780.,590.,420.,40.) PLUME(2370.,810.,330.,26.)
#define SMOKECOLOR float3(.72,.55,.74)
#define LEAVES .9
#define LEAFCOLOR float3(.95,.42,.12)
#define LEAFCOLOR2 float3(.85,.22,.10)
float3 pumpkinNight(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) pumpkinNight(c,p,m,z)
#include "fx.hlsl"
float3 pumpkinNight(float3 c,float2 p,float4 m,float4 z){
 // the candle inside the giant pumpkin breathes, and once in a while it winks
 {float2 d=(p-float2(1994.,1070.))/float2(300.,230.);float k=exp(-dot(d,d)*1.3);float f=vn(float2(t*1.5,3.))*.7+vn(float2(t*3.9,8.))*.3;c*=1.+k*(f-.5)*.42;
  if(z.g>.01&&dot(d,d)>1.05){float2 w=floor(p/float2(64.,88.));c*=1.+z.g*.34*(vn(float2(t*1.1+h21(w)*50.,h21(w+7.)*50.))-.5);}
  float u=fmod(t+25.,53.);float shut=smoothstep(0.,.22,u)*(1.-smoothstep(.75,1.05,u));float2 e=abs(p-float2(1880.,966.));if(shut>0.&&e.x<106.&&e.y<66.){float lid=lerp(900.,1006.,shut);float l=smoothstep(.25,.6,lum(c));c=lerp(c,float3(.66,.29,.07)*(.85+.3*h21(floor(p/18.))),l*step(p.y,lid));}}
 // bats, drawn in little squares, round the clock tower
 if(m.b>.01){float a=0.;[unroll]for(int i=0;i<7;i++){float h=h11(i*3.7+1.),s=t*(.16+.07*h)+i*2.1;float2 o=float2(1560.+(330.+260.*h)*sin(s)+60.*sin(s*2.7),470.+(120.+90.*h)*cos(s*1.37+i)+26.*sin(t*1.1+i));float cell=4.+2.5*h;float2 q=floor((p-o)/cell)+.5;q.x=abs(q.x);if(q.x>10.||abs(q.y)>9.)continue;float fl=sin(t*(7.+2.*h)+i*2.);
   float y=q.y-fl*q.x*.5*(q.x<5.?1.:.55)-.5;float w=q.x<1.6?step(abs(q.y+.5),2.1):step(q.x,9.)*step(-1.5,y)*step(y,1.6-.9*fmod(floor(q.x),3.)*.5+(q.x<5.?1.:0.));w=max(w,step(abs(q.x-1.5),.6)*step(abs(q.y+3.),.6));a=max(a,w);}
  c=lerp(c,float3(.07,.035,.10),a*smoothstep(.5,.95,m.b)*.93);}
 // somebody lives in the old tree
 {float u=fmod(t+9.,31.);float o=smoothstep(0.,.25,u)*(1.-smoothstep(7.,7.3,u))*(1.-smoothstep(.0,.08,sin(u*2.1)-.97));float2 q=abs(p-float2(560.,545.));q.x=abs(q.x-19.);c+=float3(.95,.85,.22)*o*(step(max(q.x,q.y),8.)*step(2.5,max(q.x,q.y*.4))+.25*exp(-dot(q,q)/260.));}
 return c;}
