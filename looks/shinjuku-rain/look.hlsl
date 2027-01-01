// Neon Rain
#define WATER .0
#define LIGHTS .35
#define GLOW .7
#define GLOWCOLOR float3(.35,.45,1.)
#define RAINFALL 1.
#define WETROAD 1.
static const float4 r0[4]={float4(1890,1011.84,10,0),float4(2070,1098.24,34,0),float4(2400,1276.8,110,0),float4(3240,1737.6,330,0)};
static const float4 r1[4]={float4(1944,1006.08,9,0),float4(2220,1084.8,34,0),float4(2700,1228.8,110,0),float4(3600,1516.8,300,0)};
#define TRAFFIC .9
#define ONROAD .3
#define CARS ROAD(r0,4,1.,4.,.16,1.0) ROAD(r1,4,1.,4.,.13,2.0)
#include "fx.hlsl"
