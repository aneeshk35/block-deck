// Misty River
#define SWAY 4.
#define FALLS 46.
#define FOG .8
#define FOGCOLOR float3(.78,.87,.84)
#define PARALLAX 7.
#define BIRDS 330.
#define FOGBAND(y) exp(-pow((y-.35)/.2,2.))
#include "fx.hlsl"
