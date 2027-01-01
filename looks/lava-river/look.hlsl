// Lava River
#define LAVA 20.
#define EMBERS 1.1
#define FOG .5
#define FOGCOLOR float3(.34,.31,.31)
#define PARALLAX 5.
#define FOGBAND(y) exp(-pow((y-.15)/.15,2.))
#include "fx.hlsl"
