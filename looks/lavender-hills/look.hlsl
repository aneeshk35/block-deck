// Lavender Hills
#define SWAY 4.5
#define CLOUDS 14.
#define WINDSPEED .85
#define SHADE .42
#define BIRDS 470.
#define MOTES .45
#define MOTECOLOR float3(1.,.95,.75)
#define SMOKE PLUME(2290.,590.,300.,24.)
#define SMOKECOLOR float3(.97,.97,1.)
float3 lavender(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) lavender(c,p,m,z)
#include "fx.hlsl"
static const float3 vCP=float3(118.4,31.6,222.5);
float3 lavender(float3 c,float2 p,float4 m,float4 z){
 // a little steam train over the viaduct, a real plane in the world; trees and house in front hide it
 if(p.y>560.&&p.y<860.&&p.x>900.&&p.x<2150.){float3 cz=normalize(float3(6.6,-9.1,-100.5)),cx=normalize(float3(100.5,0.,6.6)),cy=cross(cx,cz);float2 u=float2(p.x-1700.,960.-p.y)/540.*.445229;float3 d=cx*u.x+cy*u.y+cz;float2 w=(vCP+d*((73.-vCP.z)/d.z)).xy;
  float seen=1.-smoothstep(.070,.084,z.r);float head=40.+fmod(t*4.6+252.,300.);float x=head-w.x,y=w.y-45.;
  if(seen>0.&&head<235.){float a=0.;float3 k=0.;float aa=.13;
   #define BT_(x0,x1,y0,y1) (saturate((x-(x0))/aa+.5)*saturate(((x1)-x)/aa+.5)*saturate((y-(y0))/aa+.5)*saturate(((y1)-y)/aa+.5))
   float b;b=BT_(0.,6.,1.,3.6);k=lerp(k,float3(.17,.30,.25)*(1.+.25*step(2.8,y)),b);a=max(a,b);b=BT_(.8,1.8,3.6,5.2);k=lerp(k,float3(.13,.14,.16),b);a=max(a,b);b=BT_(5.,8.4,1.,5.2);k=lerp(k,y>4.6?float3(.15,.15,.17):x>6.&&x<7.5&&y>3.?float3(.85,.90,.95):float3(.19,.34,.28),b);a=max(a,b);b=BT_(-.4,8.4,.3,1.);k=lerp(k,float3(.72,.20,.14),b);a=max(a,b);
   float q=x-9.2;if(q>0.&&q<37.){float n=floor(q/9.3),f=q-n*9.3;b=saturate(f/aa+.5)*saturate((8.5-f)/aa+.5)*saturate((y-.8)/aa+.5)*saturate((4.9-y)/aa+.5);float3 body=fmod(n,2.)<1.?float3(.78,.24,.17):float3(.93,.82,.58);body=y>4.3?float3(.40,.38,.40):y>2.5&&y<3.8&&abs(frac(f/2.1)-.5)<.33&&f>.6&&f<8.?float3(.72,.84,.94):body;k=lerp(k,body,b);a=max(a,b);}
   b=step(-.2,x)*step(x,46.)*step(y,1.)*step(0.,y)*smoothstep(.42,.34,abs(frac(x/1.55)-.5));k=lerp(k,float3(.12,.12,.13),b*(1.-a));a=max(a,b);
   c=lerp(c,lerp(k,float3(.62,.72,.90),.22),a*seen);
   float s=0.;[unroll]for(int i=0;i<12;i++){float g=(i+frac(t*1.6))/12.;float id=floor(t*1.6)-i;float h=h11(fmod(id,97.)+3.);float2 o=float2(1.3+g*30.,5.4+g*7.+h*1.2*g);float2 e=(float2(x,y)-o)/(.8+3.2*g);s=max(s,smoothstep(1.,.35,max(abs(e.x),abs(e.y)))*(1.-g)*smoothstep(0.,.06,g));}c=lerp(c,float3(.98,.98,1.),s*.8*seen);}}
 // bees round the hives and over the rows
 {[unroll]for(int i=0;i<13;i++){float h=h11(i*1.7+2.),g=h11(i*3.1+5.);float2 o=i<6?float2(2640.+90.*i*.6,1090.+40.*g):float2(1180.+1250.*h,1060.+330.*g);o+=(vn2(float2(t*(.33+.2*h),i*5.3))-.5)*float2(430.,250.)+7.*float2(sin(t*5.+i),cos(t*6.3+i*2.));float s=3.+1.6*g;float2 q=(p-o)/s;float dir=vn(float2(t*(.33+.2*h)+.15,i*5.3))>vn(float2(t*(.33+.2*h),i*5.3))?1.:-1.;q.x*=dir;if(abs(q.x)>4.||abs(q.y)>4.)continue;float body=step(abs(q.x),2.6)*step(abs(q.y),1.6);float3 k=fmod(floor(q.x+10.5),2.)<1.?float3(1.,.76,.16):float3(.16,.10,.05);k*=q.y>.8?.8:1.;float wing=step(abs(q.x+.2),1.2)*step(abs(q.y+2.5),.95);c=lerp(c,float3(.95,.97,1.),wing*(.50+.2*sin(t*9.+i)));c=lerp(c,k,body);}}
 // butterflies, bigger and slower, also over the left screen
 {[unroll]for(int i=0;i<6;i++){float h=h11(i*2.3+7.),g=h11(i*4.9+1.);float2 o=float2(220.+430.*i,1120.+240.*g)+(vn2(float2(t*.13,i*7.7+2.))-.5)*float2(900.,420.)+float2(0.,10.*sin(t*2.6+i));float s=3.4+1.7*g;float2 q=p-o;q=float2(q.x+.22*q.y,q.y-.12*q.x)/s;float f=.28+.72*abs(sin(t*(2.9+h)+i*1.9));float x=abs(q.x)/f;if(x>6.||abs(q.y)>5.5)continue;x=floor(x)+.5;float y=floor(q.y)+.5;float w=step(x,5.6)*step(-1.3-.75*x,y)*step(y,.9-.45*x)+step(x,4.)*step(.4*x-.6,y)*step(y,4.4-.9*abs(x-1.7));float3 k=i%3==0?float3(1.,.97,.88):i%3==1?float3(1.,.66,.18):float3(.55,.80,1.);k*=(x>5.||y<-4.4)?.38:(x>2.&&x<3.&&y>-3.&&y<-1.5)?.75:1.;k*=.72+.28*f;c=lerp(c,k,saturate(w));c=lerp(c,float3(.12,.09,.08),step(abs(q.x),.55)*step(abs(q.y+.2),2.6));}}
 return c;}
