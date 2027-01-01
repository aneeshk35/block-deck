#!/bin/bash
# Runs a Python script inside Blender with no window and waits for it:  bash tools/blender.sh <script.py> [args...]
# Made with Blender 5.3.1 from the Microsoft Store. For another copy, set BLENDER to its blender.exe.
# print() goes to the terminal afterwards. For GPU renders use:  bash tools/gpu.sh bash tools/blender.sh ...
T="$(cd "$(dirname "$0")" && pwd)"; id=$$; log="$T/.b$id.log"; dn="$T/.b$id.done"; s="$(cygpath -wa "$1")"; shift
mkdir -p "$T/../renders/shots"; "${BLENDER:-$LOCALAPPDATA/Microsoft/WindowsApps/blender-launcher.exe}" -b --factory-startup --python "$(cygpath -w "$T/_blend_main.py")" -- "$(cygpath -w "$log")" "$(cygpath -w "$dn")" "$s" "$@"
for i in $(seq ${BLENDER_WAIT:-560}); do [ -f "$dn" ] && break; sleep 1; done; cat "$log" 2>/dev/null; r=$(cat "$dn" 2>/dev/null || echo 124); rm -f "$log" "$dn"; exit $r
