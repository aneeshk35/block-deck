// Milky Way
#define STARLIGHT 1.3
#define FOG .4
#define FOGCOLOR float3(.30,.28,.44)
#define PARALLAX 5.
#define FOGBAND(y) exp(-pow((y-.8)/.08,2.))
#include "fx.hlsl"
