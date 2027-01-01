// Cloud Forest
#define SWAY 3.5
#define FOG 1.
#define FOGCOLOR float3(.72,.75,.74)
#define PARALLAX 8.
#define BIRDS 420.
#define FOGBAND(y) exp(-pow((y-.42)/.3,2.))
#include "fx.hlsl"
