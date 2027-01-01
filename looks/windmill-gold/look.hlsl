// Golden Windmill
#define SWAY 4.5
#define WATER 1.
#define CLOUDS 12.
#define WINDSPEED .9
#define LIGHTS .7
#define GLOW .7
#define GLOWCOLOR float3(1.,.6,.25)
#define RAYS .3
#define SUN float2(955.,804.)
#define SUNCOLOR float3(1.,.72,.38)
#define SMOKE PLUME(2590.,1020.,420.,46.)
#define SMOKECOLOR float3(1.,.95,.92)
#define BIRDS 620.
#define MOTES .8
#define MOTECOLOR float3(1.,.78,.40)
float3 millGold(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) millGold(c,p,m,z)
#include "fx.hlsl"
// the sails: a real plane in the world, seen with the camera of the picture, turned block by block
static const float3 mCP=float3(112.3,39.6,214.4),mHUB=float3(144.5,64.5,162.3);
float4 sailAt(float2 q,float ang,float aa,float back){float cs=cos(ang),sn=sin(ang);q=float2(cs*q.x+sn*q.y,-sn*q.x+cs*q.y);float arm=0.;if(abs(q.x)<abs(q.y)){q=float2(q.y,-q.x);arm=1.;}if(q.x<0.){q=-q;arm+=2.;}
 #define BX_(x0,x1,y0,y1) (saturate((q.x-(x0))/aa+.5)*saturate(((x1)-q.x)/aa+.5)*saturate((q.y-(y0))/aa+.5)*saturate(((y1)-q.y)/aa+.5))
 float2 b=floor(q*2.)*.5;float n=h21(b*7.3+arm*31.);float beam=BX_(-.6,15.4,-.48,.48),cloth=BX_(4.,15.,.48,3.7),hub=saturate((1.35-max(abs(q.x),abs(q.y)))/aa+.5);
 float2 g=abs(frac(float2(q.x/1.5,(q.y-.48)/1.61))-.5);float fw=aa/1.5;float lat=max(smoothstep(.40-fw,.40+fw,g.x),smoothstep(.41-fw,.41+fw,g.y));float gap=0.*step(.93,h21(floor(float2(q.x/1.5,(q.y-.48)/1.61))+arm*9.))*(1.-lat);
 float3 wood=float3(.36,.215,.125)*(.82+.36*n),linen=float3(.97,.86,.66)*(.90+.14*n);float3 k=lerp(linen,wood*1.05,lat);k=lerp(k,wood,beam);k=lerp(k,float3(.27,.155,.09)*(.9+.3*n),hub);
 float a=max(max(beam,hub),cloth*(1.-gap));return float4(lerp(k,float3(.20,.115,.07)*(.9+.3*n),back),a);}
float3 millGold(float3 c,float2 p,float4 m,float4 z){
 if(p.x>1500.&&p.y<1250.){float3 cz=normalize(float3(16.7,13.9,-98.4)),cx=normalize(float3(98.4,0.,16.7)),cy=cross(cx,cz);float2 u=float2(p.x-1700.,1010.-p.y)/540.*.445229;float3 d=cx*u.x+cy*u.y+cz;
  float ang=-t*.30+.12*sin(t*.21);[unroll]for(int i=1;i>=0;i--){float s=(mHUB.z-i*.55-mCP.z)/d.z;float2 q=(mCP+d*s).xy-mHUB.xy;if(dot(q,q)<260.){float4 k=sailAt(q,ang,.07,i);
   k.rgb*=1.+.16*saturate(-q.x/15.)+.08*q.y/15.;k.rgb=lerp(k.rgb,float3(.86,.68,.52),.08);c=lerp(c,k.rgb,k.a);}}}
 // a balloon drifting over, now and then
 {float cell=8.;float2 o=float2(3260.-fmod(t*9.+1100.,3900.),560.+26.*sin(t*.09));float2 q=floor((p-o)/cell)+.5;if(abs(q.x)<9.&&abs(q.y)<14.){float a=0.;float3 k=0.;float y=q.y+3.;float r=7.5*sqrt(saturate(1.-y*y/90.))*(y>2.?1.-(y-2.)*.055:1.);
   if(abs(y)<9.&&abs(q.x)<r){a=1.;float st=floor(asin(clamp(q.x/r,-1.,1.))*1.6+10.);k=fmod(st,2.)<1.?float3(.80,.26,.16):float3(.97,.84,.58);k*=(1.05-.045*q.x)*(.93+.12*h21(q));k*=y>5.?.82:1.;}
   else if(abs(q.x)<2.&&y>11.&&y<14.){a=1.;k=float3(.42,.26,.14)*(.9+.25*h21(q));}else if(abs(abs(q.x)-1.5)<.6&&y>=8.&&y<=11.){a=.55;k=float3(.3,.2,.14);}
   c=lerp(c,lerp(k,float3(.93,.78,.72),.22),a*smoothstep(.6,.95,m.b));}}
 return c;}
