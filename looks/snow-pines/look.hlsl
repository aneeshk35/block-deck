// Snow Pines
#define SNOW .9
#define FOG .8
#define FOGCOLOR float3(.88,.92,.93)
#define SWAY 2.5
#define PARALLAX 9.
#define FOGBAND(y) exp(-pow((y-.4)/.3,2.))
#include "fx.hlsl"
