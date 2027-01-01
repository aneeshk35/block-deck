// Bamboo Shrine
#define SWAY 4.5
#define WATER 1.
#define FALLS 130.
#define WIND .7
#define LIGHTS .7
#define GLOW .7
#define GLOWCOLOR float3(1.,.6,.25)
#define RAYS 1.1
#define SUN float2(2700.,-560.)
#define SUNCOLOR float3(1.,.88,.6)
#define FOG .42
#define FOGCOLOR float3(.80,.84,.68)
#define FOGBAND(y) smoothstep(.2,.5,y)*smoothstep(.80,.55,y)
#define LEAVES .8
#define LEAFCOLOR float3(.72,.82,.30)
#define LEAFCOLOR2 float3(.84,.78,.32)
#define MOTES .6
#define MOTECOLOR float3(1.,.95,.7)
float3 spirit(float3 c,float2 p,float4 m,float4 z);
#define OVER(c,p,m,z) spirit(c,p,m,z)
#include "fx.hlsl"
// every half minute a light walks up the path, pair by pair, to the shrine: x, y, size, turn
static const float4 LAN[8]={float4(1383,1244,150,0),float4(2640,1245,150,0),float4(1578,1170,105,1),float4(2383,1175,105,1),float4(1898,1045,62,2),float4(2293,1045,62,2),float4(2022,1020,54,3),float4(1755,905,130,4.3)};
float3 spirit(float3 c,float2 p,float4 m,float4 z){float k=frac((t+2.)/32.)*32.;float g=0;[unroll]for(int i=0;i<8;i++){float2 d=(p-LAN[i].xy)/LAN[i].z;float w=k-1.5-LAN[i].w*1.5;g+=exp(-dot(d,d)*1.3)*smoothstep(-1.,0.,w)*exp(-max(w,0.)*.75);}return c+float3(1.,.58,.20)*g*(.30+.45*lum(c));}
