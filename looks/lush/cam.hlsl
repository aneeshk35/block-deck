// camera of the lush_live render (3000 x 1920 pixels)
static const float3 CP=float3(150.370000,31.600000,222.410000),CX=float3(0.999997,0.000000,0.002246),CY=float3(-0.000075,0.999449,0.033181),CZ=float3(0.002245,0.033182,-0.999447),SUN=float3(-0.203859,0.947944,-0.244631);static const float FV=0.424475;static const float2 PC=float2(1700.0,960.0);
float3 ray(float2 p){float2 u=float2(p.x-PC.x,PC.y-p.y)/540.;return normalize(CX*u.x*FV+CY*u.y*FV+CZ);}
float2 proj(float3 w){float3 d=w-CP;float z=dot(d,CZ);return PC+float2(dot(d,CX),-dot(d,CY))/(z*FV)*540.;}
float depthOf(float3 w){return length(w-CP);}
