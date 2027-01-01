#!/bin/bash
# full build of looks/castle layers in one GPU turn:  bash blend/castle_render.sh [width height spp]
cd "$(dirname "$0")/.."; [ -z "$CASTLE_IN" ] && CASTLE_IN=1 exec bash tools/gpu.sh bash "$PWD/blend/castle_render.sh" "$@"
w=${1:-3000}; h=${2:-1920}; s=${3:-400}
python engine/render.py castlelive span $w $h $s castle layers | grep -E "DONE|ERR|TIME"
python engine/render.py castlelive nosun $w $h $s castle_ns layers | grep -E "DONE|ERR|TIME"
[ -f looks/castle_ns/t0.bdl ] && bash tools/blender.sh blend/castle_layers.py
