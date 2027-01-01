// Veil Falls
#define FALLS 95.
#define SWAY 5.
#define FOG .9
#define FOGCOLOR float3(.82,.87,.87)
#define PARALLAX 8.
#define FOGBAND(y) exp(-pow((y-.4)/.25,2.))
#include "fx.hlsl"
