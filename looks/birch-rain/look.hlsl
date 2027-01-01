// Birch Rain
#define SWAY 4.5
#define WATER .75
#define RAINFALL .9
#define CLOUDS 20.
#define LIGHTS .7
#define GLOW 1.
#define GLOWCOLOR float3(1.,.52,.18)
#define FOG .45
#define FOGCOLOR float3(.50,.58,.64)
#define FOGBAND(y) smoothstep(.38,.56,y)*smoothstep(.76,.62,y)
#define SMOKECOLOR float3(.90,.92,.96)
#define SMOKE PLUME(2085.,738.,520.,95.)
#define PARALLAX 5.
#define GRADE(c) (c*float3(.97,1.,1.04))
float3 boat(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) boat(c,p,m,z)
#include "fx.hlsl"
// a folded paper boat with a candle in it, drifting to and fro over the pond
float3 boat(float3 c,float2 p,float4 m,float4 z){
 float u=t*.021;float2 o=float2(1330.+330.*sin(u),1392.+13.*sin(u*2.3+1.)+1.6*sin(t*1.3));float2 d=p-o;if(abs(d.x)>230.||abs(d.y)>150.)return c;
 float fl=flick(3.,.25,2.6);float a=.05*sin(t*1.1);float2 q=float2(d.x*cos(a)-d.y*sin(a),d.x*sin(a)+d.y*cos(a))/5.;float2 g=floor(q);
 c+=float3(1.,.55,.2)*fl*(.20*exp(-dot(d,d)/2600.)+m.g*.42*exp(-pow((d.x+5.*sin(d.y*.35+t*2.))/15.,2.))*smoothstep(4.,16.,d.y)*exp(-max(d.y,0.)/46.));
 float ax=abs(g.x+.5);float rim=ax>7.?-3.:ax>5.?-2.:ax>3.?-1.:0.;float hull=step(rim,g.y)*step(g.y,3.)*step(ax,9.-max(g.y+1.,0.)*1.1);float sail=step(-9.,g.y)*step(g.y,0.)*step(ax,(g.y+9.)*.42+.6)*(1.-hull);
 float3 w=lerp(float3(.66,.70,.76),float3(.92,.93,.95),step(0.,g.x+.5*sail));w=lerp(w,float3(.80,.83,.88)*(g.y>1.?.68:g.y<rim+.5?1.12:.88),hull);w=lerp(w,float3(1.,.74,.40),.62*fl*exp(-dot(q-float2(0.,-1.5),q-float2(0.,-1.5))/22.));
 return lerp(c,w,max(hull,sail)*.97);}
