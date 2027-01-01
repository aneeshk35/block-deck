// Rush Hour
#define LIGHTS .25
#define GLOW .5
#define GLOWCOLOR float3(1.,.6,.3)
static const float4 r0[4]={float4(1479,816,3,0),float4(1434,998.4,26,0),float4(1320,1305.6,90,0),float4(1065,1977.6,210,0)};
static const float4 r1[4]={float4(1473,816,3,0),float4(1356,1017.6,26,0),float4(1050,1382.4,92,0),float4(510,1996.8,200,0)};
static const float4 r2[4]={float4(1527,816,3,0),float4(1620,1075.2,46,0),float4(1770,1382.4,110,0),float4(2070,1996.8,230,0)};
static const float4 r3[4]={float4(1539,816,3,0),float4(1770,1075.2,46,0),float4(2100,1382.4,108,0),float4(2790,1996.8,230,0)};
#define TRAFFIC 1.
#define ONROAD .2
#define CARS ROAD(r0,4,1.,9.,.55,1.0) ROAD(r1,4,1.,9.,.48,2.0) ROAD(r2,4,-1.,8.,.40,3.0) ROAD(r3,4,-1.,8.,.45,4.0)
#include "fx.hlsl"
