// Harbour Morning
#define WATER .9
#define SWAY 3.
#define CLOUDS 12.
#define LIGHTS .3
#define GLOW .6
#define GLOWCOLOR float3(1.,.6,.25)
#define RAYS .2
#define SUN float2(1365.,787.)
#define SUNCOLOR float3(1.,.72,.42)
#define FOG .45
#define FOGCOLOR float3(1.,.80,.60)
#define FOGBAND(y) exp(-pow((y-.545)/.045,2.))
#define SMOKE PLUME(470.,482.,250.,8.) PLUME(2420.,586.,210.,6.) PLUME(2234.,634.,150.,5.)
#define SMOKECOLOR float3(.93,.80,.76)
#define WINDSPEED .7
float3 quay(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) quay(c,p,m,z)
#include "fx.hlsl"
float qb(float2 d,float2 h){float2 q=saturate(h-abs(d)+.5);return q.x*q.y;}
// a boat on its mooring: everything inside the box at that distance goes up and down and leans a little
float3 bob(float3 c,float2 p,float4 m,float4 z,float2 o,float2 h,float2 nr,float amp,float ph){float2 d=p-o;if(any(abs(d)>h))return c;
 float2 s=float2(0.,amp*sin(t*.85+ph)+amp*.4*sin(t*1.37+ph*2.));float r=.006*amp*.35*sin(t*.63+ph);s+=float2(d.y-h.y*.6,-d.x)*r;float2 q=p+s;float4 zq=more(q);float mq=whats(q).g;
 float a=smoothstep(nr.x,nr.x+.012,z.r)*smoothstep(nr.y,nr.y-.012,z.r)*(1.-m.g),b=smoothstep(nr.x,nr.x+.012,zq.r)*smoothstep(nr.y,nr.y-.012,zq.r)*(1.-mq);float2 e=saturate((h-abs(d))/10.);return lerp(c,pic(q).rgb,max(a,b)*e.x*e.y);}
// a gull made of a few blocks, wings beating now and then
float3 gull(float3 c,float2 p,float2 o,float s,float dir,float sd,float vis){float2 d=(p-o)*float2(1./(abs(dir)<.18?.18*(dir<0.?-1.:1.):dir),1.)/s;if(any(abs(d)>3.4)||vis<.01)return c;
 float beat=sin(t*(5.2+sd))*smoothstep(-.35,.45,sin(t*.5+sd*9.))*.75+.12;float k=s;float3 w=float3(1.,.95,.90),g=float3(.62,.58,.62);
 float body=qb(d*k,float2(1.0,.26)*k),head=qb((d-float2(1.05,-.18))*k,float2(.28,.24)*k),beak=qb((d-float2(1.48,-.10))*k,float2(.18,.08)*k),tail=qb((d+float2(1.2,.02))*k,float2(.28,.12)*k);
 float w1=qb((d-float2(-.05,-.35*beat-.15))*k,float2(.50,.12+.30*abs(beat))*k),w2=qb((d-float2(-.25,-1.05*beat-.15))*k,float2(.42,.12+.38*abs(beat))*k),w3=qb((d-float2(-.5,-1.75*beat-.1))*k,float2(.26,.10+.26*abs(beat))*k);
 c=lerp(c,g,tail*vis);c=lerp(c,w*.93,body*vis);c=lerp(c,w,head*vis);c=lerp(c,float3(.95,.55,.12),beak*vis);c=lerp(c,g*1.25,w1*vis);c=lerp(c,g*1.1,w2*vis);c=lerp(c,float3(.20,.18,.22),w3*vis);return c;}
float3 quay(float3 c,float2 p,float4 m,float4 z){
 // the sun's path on the water breaks into sparks
 if(m.g>.3){float w=70.+.55*max(p.y-1010.,0.);float x=(p.x-1365.)/w;float s=.55+max(p.y-1010.,0.)/330.;float n=vn(float2(p.x/(9.*s),p.y/(2.8*s))+float2(t*.45,-t*.35))*vn(float2(p.x/(21.*s),p.y/(6.*s))-float2(t*.35,t*.2));float g=exp(-x*x)*smoothstep(.46,.62,n)*(1.-.45*smoothstep(1100.,1900.,p.y));c+=float3(1.,.80,.50)*g*.75*m.g;}
 // somebody sails out behind the breakwater
 {float u=frac(t/150.+.02)*150.;float2 o=float2(1235.+u*4.3,1030.+1.5*sin(t*.9));float2 d=p-o;if(abs(d.x)<60.&&d.y>-110.&&d.y<40.){float vis=smoothstep(.041,.034,z.r)*(1.-.0*m.b);float a=0;[unroll]for(int i=0;i<7;i++){a=max(a,qb(d-float2(7.+(6-i)*2.6,-22.-i*11.),float2((6-i)*2.6+3.,5.6)));if(i<5)a=max(a,qb(d-float2(-9.-(4-i)*2.2,-22.-i*11.),float2((4-i)*2.2+2.,5.6)));}
  float h=max(qb(d-float2(0.,-4.),float2(34.,6.)),qb(d-float2(0.,4.),float2(27.,4.)));c=lerp(c,float3(.98,.66,.44),a*.85*vis);c=lerp(c,float3(.36,.17,.15),max(h,qb(d-float2(0.,-50.),float2(1.5,46.)))*.9*vis);}}
 c=bob(c,p,m,z,float2(2240.,1080.),float2(262.,300.),float2(.248,.47),6.,0.);
 c=bob(c,p,m,z,float2(1148.,1070.),float2(165.,180.),float2(.195,.285),4.,2.1);
 c=bob(c,p,m,z,float2(1360.,1235.),float2(195.,90.),float2(.285,.40),5.,4.2);
 // gulls
 float v=saturate(m.b+smoothstep(.16,.13,z.r));
 [loop]for(int i=0;i<6;i++){float h=h11(i+2.),a=t*(.075+.05*h)*(i%2?1.:-1.)+h*40.+i;float2 o=float2(i<4?1750.+190.*i*.6:520.+160.*(i-4),i<4?610.+34.*i:470.+70.*(i-4))+float2(cos(a)*(420.+200.*h),sin(a)*(70.+40.*h)+14.*sin(t*.4+i));float s=(13.+9.*h)*(1.+.28*sin(a));c=gull(c,p,o,s,(i%2?-1.:1.)*clamp(sin(a)*3.,-1.,1.),h,v);}
 return c;}
