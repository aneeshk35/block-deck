// camera of the aurora render (3000 x 1920 pixels)
static const float3 CP=float3(125.370000,32.600000,236.410000),CX=float3(0.999296,0.000000,-0.037513),CY=float3(0.001416,0.999287,0.037717),CZ=float3(-0.037487,0.037744,-0.998584),SUN=float3(-0.356291,0.814379,0.458088);static const float FV=0.424475;static const float2 PC=float2(1700.0,960.0);
float3 ray(float2 p){float2 u=float2(p.x-PC.x,PC.y-p.y)/540.;return normalize(CX*u.x*FV+CY*u.y*FV+CZ);}
float2 proj(float3 w){float3 d=w-CP;float z=dot(d,CZ);return PC+float2(dot(d,CX),-dot(d,CY))/(z*FV)*540.;}
float depthOf(float3 w){return length(w-CP);}
