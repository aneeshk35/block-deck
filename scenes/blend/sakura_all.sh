#!/bin/bash
# bash tools/gpu.sh bash blend/sakura_all.sh [spp] -> final layers t0..t4, then the lamp glow t5, t6
cd "$(dirname "$0")/.."; python engine/scenes/sakura_render.py 3000 1920 ${1:-450} sakura | tail -2; bash tools/blender.sh blend/sakura_glow.py | tail -1
