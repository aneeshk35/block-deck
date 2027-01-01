// Rooftop Garden
#define SWAY 4.
#define WATER .85
#define CLOUDS 14.
#define RAYS .24
#define SUN float2(1801.,733.)
#define SUNCOLOR float3(1.,.62,.30)
#define MOTES .6
#define MOTECOLOR float3(1.,.72,.38)
#define GLOW .5
#define GLOWCOLOR float3(1.,.58,.24)
#define BIRDS 560.
#define OVER(c,p,m,z) roofLive(c,p,m,z)
float3 roofLive(float3 c,float2 p,float4 m,float4 z);
#include "fx.hlsl"
// Hot-air balloons made of blocks, drifting behind the towers. o = middle, b = size of one block, A and B = its stripes.
float3 balloon(float3 c,float2 p,float2 o,float b,float3 A,float3 B,float mist,float sky){
 float2 q=floor((p-o)/b)+.5;if(abs(q.x)>8.||q.y<-8.||q.y>14.)return c;float w=q.y<0.?sqrt(max(64.-q.y*q.y,0.)):q.y<9.?lerp(8.,2.6,pow(q.y/9.,1.5)):0.;float3 k;float a=0.;
 if(abs(q.x)<w){a=1.;float u=q.x/max(w,1.);float s=floor((asin(clamp(u,-1.,1.))/3.1416+.5)*6.999);k=fmod(s,2.)<.5?A:B;if(q.y>-3.&&q.y<-1.)k=lerp(k,float3(1.,.86,.60),.75);k*=.62+.30*u+.14*(1.-q.y/8.)+.06*h21(q);if(q.y>6.)k+=float3(.5,.24,.05)*(.6+.4*sin(t*.9+o.x*.01));}
 else if(q.y>11.&&abs(q.x)<2.){a=1.;k=float3(.36,.20,.11);}
 else if(q.y>=9.&&q.y<11.&&abs(abs(q.x)-1.5)<.6){a=1.;k=float3(.30,.18,.14);}
 return lerp(c,lerp(k,float3(.90,.58,.42),mist),a*sky);}
float3 roofLive(float3 c,float2 p,float4 m,float4 z){
 if(m.b>.3&&p.y<1000.){float s=smoothstep(.45,.75,m.b);float x0=frac(t/620.+.60)*3500.-250.,x1=frac(t/900.+.43)*3400.-200.,x2=frac(t/1100.+.17)*3400.-200.;
  c=balloon(c,p,float2(x2,500.+12.*sin(t*.10)),4.,float3(.96,.72,.30),float3(.30,.46,.62),.42,s);
  c=balloon(c,p,float2(x1,640.+10.*sin(t*.13+2.)),3.,float3(.42,.60,.50),float3(.96,.86,.70),.55,s);
  c=balloon(c,p,float2(x0,455.+16.*sin(t*.12+1.)),8.,float3(.86,.24,.20),float3(.98,.84,.62),.20,s);}
 // the strings of lights breathe along their length, windows go on as evening comes and off again
 if(z.g>.25&&c.r>c.b*1.25){if(z.r>.12||(c.g>c.b*2.2&&p.y>640.&&p.y<920.&&c.g>c.r*.88)){float k=.92+.16*sin(p.x*.011-t*1.3);c=lerp(c,float3(1.,.78,.42)*k,smoothstep(.25,.6,z.g));}else c*=lerp(.72,1.06,vn(float2(h21(floor(p/34.))*60.,t*.16)));}
 return c;}
