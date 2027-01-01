// camera of the skylive render (3000 x 1920 pixels)
static const float3 CP=float3(122.370000,75.600000,234.410000),CX=float3(0.997176,0.000000,-0.075103),CY=float3(-0.003967,0.998604,-0.052678),CZ=float3(-0.074998,-0.052827,-0.995783),SUN=float3(0.576609,0.177237,-0.797564);static const float FV=0.424475;static const float2 PC=float2(1700.0,960.0);
float3 ray(float2 p){float2 u=float2(p.x-PC.x,PC.y-p.y)/540.;return normalize(CX*u.x*FV+CY*u.y*FV+CZ);}
float2 proj(float3 w){float3 d=w-CP;float z=dot(d,CZ);return PC+float2(dot(d,CX),-dot(d,CY))/(z*FV)*540.;}
float depthOf(float3 w){return length(w-CP);}
