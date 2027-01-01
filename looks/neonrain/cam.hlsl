// written by blend/neonrain/city.py: camera, big screen, beacons (metres, z up)
static const float3 CP=float3(-5.000000,0.000000,170.000000),CX=float3(0.934052,-0.357137,0),CZ=float3(0.357137,0.934052,0);static const float2 PC=float2(1500.,830.);static const float FP=1700.;
static const float4 SCR=float4(88.000000,134.000000,62.000000,152.000000);static const float SCRY=418.400000;
#define NB 22
static const float3 BC[NB]={float3(-51.72,316.92,278.72),float3(-52.12,357.60,201.85),float3(-49.17,487.95,275.59),float3(46.96,464.00,261.32),float3(116.97,442.70,274.80),float3(-49.39,528.56,223.65),float3(246.82,428.60,210.64),float3(-122.00,630.25,240.64),float3(405.92,428.98,221.36),float3(368.15,469.47,240.18),float3(-245.52,728.49,377.99),float3(286.11,530.59,230.21),float3(50.76,632.50,328.66),float3(-250.43,770.12,256.71),float3(390.83,529.18,244.54),float3(-184.27,752.37,329.18),float3(-119.67,729.52,206.25),float3(663.44,444.52,292.30),float3(-52.43,736.78,219.05),float3(228.46,631.30,255.28),float3(-283.81,829.35,413.26),float3(-247.76,828.91,238.72)};
static const float4 FAULTC=float4(420.,150.,1000.,1100.);
static const float4 SCREENC=float4(1050.,700.,1750.,1700.);
