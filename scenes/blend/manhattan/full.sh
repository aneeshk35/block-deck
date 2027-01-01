#!/bin/bash
# full.sh <temp dir> <spp>: render, then bake the layers. (run from the scenes folder)
bash tools/gpu.sh bash tools/blender.sh blend/manhattan/city.py "$(cygpath -m "$1")" 3000 $2 base,street,win,flood,id 2>&1 | grep -E "Error|line [0-9]|ready| s$"
bash tools/blender.sh blend/manhattan/bake.py "$(cygpath -m "$1")" looks/manhattan
