// autumn-lake
#define SWAY 5.
#define WATER 1.
#define PARALLAX 6.
#define LEAVES 1.
#define LEAFCOLOR float3(.93,.58,.16)
#define LEAFCOLOR2 float3(.80,.32,.12)
#define FOG .6
#define FOGCOLOR float3(.90,.92,.94)
#define BIRDS 260.
#define FOGBAND(y) exp(-pow((y-.12)/.13,2.))
#include "fx.hlsl"
