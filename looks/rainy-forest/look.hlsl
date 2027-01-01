// rainy-forest
#define SWAY 4.
#define FOG .7
#define FOGCOLOR float3(.80,.85,.86)
#define PARALLAX 8.
#define FOGBAND(y) exp(-pow((y-.45)/.25,2.))
#include "fx.hlsl"
