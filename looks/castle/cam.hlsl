// camera of the castlelive render (3000 x 1920 pixels)
static const float3 CP=float3(126.370000,38.600000,238.410000),CX=float3(0.992546,0.000000,-0.121869),CY=float3(0.003472,0.999594,0.028276),CZ=float3(-0.121820,0.028488,-0.992143),SUN=float3(-0.803021,0.499175,0.325549);static const float FV=0.424475;static const float2 PC=float2(1980.0,1120.0);
float3 ray(float2 p){float2 u=float2(p.x-PC.x,PC.y-p.y)/540.;return normalize(CX*u.x*FV+CY*u.y*FV+CZ);}
float2 proj(float3 w){float3 d=w-CP;float z=dot(d,CZ);return PC+float2(dot(d,CX),-dot(d,CY))/(z*FV)*540.;}
float depthOf(float3 w){return length(w-CP);}
