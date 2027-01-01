#!/bin/bash
# Rebuilds the whole cloudsea look from nothing. detail and samples can be lowered for a quick try: bash blend/cloudsea_all.sh 1.0 1.0 200
cd "$(dirname "$0")/.."; B="bash tools/blender.sh"; G="bash tools/gpu.sh"
$B blend/cloudsea_rock.py ${1:-1.0} && $B blend/cloudsea_clouds.py && $G $B blend/cloudsea_shoot.py ${2:-1.0} ${3:-200} && $G $B blend/cloudsea_shoot.py ${2:-1.0} 1 save dist || exit 1
[ -n "$4" ] && { $B blend/cloudsea_meadow.py build 1 && $G $B blend/cloudsea_meadow.py shoot 256; }
$B blend/cloudsea_pack.py
