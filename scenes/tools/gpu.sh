#!/bin/bash
# Runs one heavy GPU job at a time, also when several terminals ask:  bash tools/gpu.sh <command...>
L="$(dirname "$0")/.gpulock"; for i in $(seq 900); do if mkdir "$L" 2>/dev/null; then echo $$ > "$L/pid"; trap 'rm -rf "$L"' EXIT; "$@"; exit $?; fi; p=$(cat "$L/pid" 2>/dev/null); if [ -n "$p" ] && ! kill -0 "$p" 2>/dev/null; then rm -rf "$L"; fi; sleep 1; done; echo "gave up waiting for the GPU"; exit 1
