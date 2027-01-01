// Autumn Gorge
#define SWAY 4.5
#define WATER .9
#define CLOUDS 16.
#define SHADE .45
#define FOG .55
#define FOGCOLOR float3(.80,.72,.78)
#define FOGBAND(y) smoothstep(.50,.66,y)*smoothstep(1.02,.80,y)*smoothstep(1000.,1300.,at.x)*smoothstep(2380.,2060.,at.x)
#define BIRDS 330.
#define LIGHTS .6
#define GLOW .7
#define GLOWCOLOR float3(1.,.55,.2)
#define LEAVES .8
#define LEAFCOLOR float3(.95,.26,.08)
#define LEAFCOLOR2 float3(1.,.62,.14)
#define PARALLAX 5.
float3 gorge(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) gorge(c,p,m,z)
#include "fx.hlsl"
// the fall as running threads with spray at its foot, and now and then a gust that carries a stream of leaves through the gorge
float3 gorge(float3 c,float2 p,float4 m,float4 z){
 if(z.b>.01){float n=vn(float2(p.x/5.,p.y/90.-t*2.3))*.55+vn(float2(p.x/14.,p.y/170.-t*1.6))*.45,e=vn(float2(p.x/3.,p.y/30.-t*4.2));float3 f=c*(.70+.50*n)+float3(1.,.96,.94)*.26*smoothstep(.55,.85,n*.7+e*.35);c=lerp(c,f,z.b);}
 {float2 d=(p-float2(1925.,1235.))/float2(190.,95.);float a=fbm(float2(p.x/95.,p.y/80.+t*.30),4),b=fbm(float2(p.x/48.-t*.10,p.y/44.+t*.5)+5.,3);c=lerp(c,float3(.93,.90,.95),saturate(exp(-dot(d,d)*1.5)*smoothstep(.28,.72,a*.65+b*.35)*.85));}
 {float k=floor(t/37.),u=(t-k*37.-6.)/15.;if(u>0.&&u<1.){float h=h11(k+3.);float3 s=0;float2 q=p;q.y+=110.*sin(p.x/420.+h*6.)+60.*sin(p.x/170.+t*.6);float y0=lerp(880.,1180.,h);float band=exp(-pow((q.y-y0)/190.,2.))*smoothstep(0.,.25,u-p.x/REF.x*.45)*smoothstep(1.,.72,u+(1.-p.x/REF.x)*.3);if(band>.02){float2 a=leafBit(float2(q.x-t*330.,q.y),62.,7.5,26.,0.,.62,11.);c=lerp(c,float3(1.,.45,.10)*a.y,a.x*band*.95);a=leafBit(float2(q.x-t*420.,q.y),108.,12.,40.,0.,.5,12.);c=lerp(c,float3(.92,.22,.07)*a.y,a.x*band);}}}
 return c;}
