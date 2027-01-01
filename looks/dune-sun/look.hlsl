// Dune Sun
#define MOTES .35
#define MOTECOLOR float3(1.,.7,.4)
#define PARALLAX 8.
#define OVER(c,p,m,z) sandOver(c,p,m,z)
float3 sandOver(float3 c,float2 p,float4 m,float4 z);
#include "fx.hlsl"
// sand lifted off the crests and running down the slopes
float3 sandOver(float3 c,float2 p,float4 m,float4 z){float2 q=float2(p.x-windDist(150.,80.),p.y+p.x*.06);float n=fbm(q/float2(420.,34.),4)*fbm(q/float2(900.,150.)+5.,3)*2.;float g=smoothstep(.42,.95,n);float low=(1.-m.b)*smoothstep(.0,.35,z.r);float near=0.;[unroll]for(int i=1;i<=4;i++)near+=(1.-whats(p+float2(-14.*i,11.*i)).b)*(1.-i*.2);float puff=smoothstep(.52,.95,fbm(float2(q.x/150.,p.y/40.),4));return c+float3(.95,.56,.30)*(g*low*.16+m.b*saturate(near*.5)*puff*.28);}
