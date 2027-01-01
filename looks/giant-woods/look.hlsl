// Giant Woods
#define SWAY 4.5
#define WATER .9
#define MOTES 1.25
#define MOTECOLOR float3(1.,.92,.55)
#define FOG .28
#define FOGCOLOR float3(.62,.70,.44)
#define FOGBAND(y) smoothstep(.30,.52,y)*smoothstep(.78,.58,y)
#define PARALLAX 5.
float3 woods(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) woods(c,p,m,z)
#include "fx.hlsl"
// falling water drawn as running threads; sunbeams that stay behind the great tree; square-winged butterflies
float3 woods(float3 c,float2 p,float4 m,float4 z){
 if(z.b>.01){float n=vn(float2(p.x/5.,p.y/70.-t*2.6))*.55+vn(float2(p.x/13.,p.y/130.-t*1.9))*.45,e=vn(float2(p.x/3.,p.y/26.-t*4.5));float3 f=c*(.62+.62*n)+float3(.85,.95,1.)*.42*smoothstep(.55,.85,n*.7+e*.35);c=lerp(c,f,z.b);}
 {float2 d=p-float2(2085.,250.);float a=atan2(d.y,d.x),r=length(d)/REF.x;float b=vn(float2(a*8.+t*.045,3.+t*.05))*.6+vn(float2(a*19.-t*.06,8.))*.4;float k=smoothstep(.24,.12,z.r)*smoothstep(.03,.12,r);c+=float3(1.,.88,.50)*.30*smoothstep(.45,.85,b)*exp(-r*2.)*k;}
 [unroll]for(int i=0;i<5;i++){float3 h=h33(float2(i*3.1+1.,8.));float u=t*(.045+.02*h.x)+h.y*50.;float2 o=float2(lerp(400.,2800.,.5+.5*sin(u*1.3+i*1.7)),1130.+230.*sin(u*2.1+h.z*9.)+34.*sin(t*.9+i)+12.*sin(t*2.3+i*2.));float s=3.6+2.*h.x;float2 d=(p-o)/s;if(abs(d.x)>8.||abs(d.y)>8.)continue;
  float a=.35*sin(t*.7+i*2.);d=float2(d.x*cos(a)-d.y*sin(a),d.x*sin(a)+d.y*cos(a));float f=.2+.8*abs(sin(t*(4.6+h.y)+i*2.));float x=floor(abs(d.x)/f),y=floor(d.y+.5);
  float lo=y<-3.?9.:y<-2.?2.:y<1.?0.:y<2.?0.:y<4.?0.:9.,hi=y<-3.?-1.:y<-2.?4.:y<-1.?5.:y<0.?4.:y<1.?2.:y<2.?3.:y<3.?3.:y<4.?2.:-1.;float on=step(lo,x)*step(x,hi),rim=max(step(hi-.5,x),step(y,-2.5));
  float3 w=h.z>.5?float3(.25,.62,1.):float3(1.,.70,.22);w=lerp(w*(x<1.5?1.25:1.),w*.16,rim)*(.7+.4*f);c=lerp(c,w,on*.96);c=lerp(c,float3(.07,.06,.05),step(abs(d.x),.55)*step(-3.6,d.y)*step(d.y,3.));}
 return c;}
