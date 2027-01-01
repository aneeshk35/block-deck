// Bridge Lights
#define LIGHTS .25
#define WATER .8
#define CLOUDS 22.
static const float4 r0[5]={float4(870,1136.64,11,0),float4(1200,1290.24,24,0),float4(1680,1520.64,42,0),float4(2400,1789.44,62,0),float4(2940,1968,80,0)};
static const float4 r1[5]={float4(936,1123.2,11,0),float4(1290,1282.56,24,0),float4(1830,1520.64,40,0),float4(2490,1743.36,58,0),float4(3030,1904.64,76,0)};
static const float4 r2[3]={float4(615,1248,16,0),float4(750,1478.4,46,0),float4(990,1920,120,0)};
static const float4 r3[3]={float4(495,1344,18,0),float4(570,1574.4,48,0),float4(675,1939.2,110,0)};
#define TRAFFIC .8
#define ONROAD .0
#define CARS ROAD(r0,5,-1.,11.,.42,1.0) ROAD(r1,5,1.,11.,.46,2.0) ROAD(r2,3,-1.,6.,.40,3.0) ROAD(r3,3,1.,6.,.36,4.0)
#include "fx.hlsl"
