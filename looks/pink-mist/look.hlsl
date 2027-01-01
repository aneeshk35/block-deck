// Pink Mist
#define FOG 1.
#define FOGCOLOR float3(.93,.72,.70)
#define SWAY 2.
#define PARALLAX 8.
#define BIRDS 250.
#define FOGBAND(y) exp(-pow((y-.42)/.25,2.))
#include "fx.hlsl"
