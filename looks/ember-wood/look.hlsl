// Ember Wood
#define SWAY 4.
#define LEAVES .8
#define LEAFCOLOR float3(.86,.22,.12)
#define LEAFCOLOR2 float3(.95,.52,.16)
#define FOG .55
#define FOGCOLOR float3(.98,.78,.50)
#define MOTES .8
#define MOTECOLOR float3(1.,.8,.45)
#define PARALLAX 8.
#define FOGBAND(y) exp(-pow((y-.7)/.2,2.))
#include "fx.hlsl"
