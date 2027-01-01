#!/bin/sh
# Builds BlockDeckLive.exe with the C# compiler of Visual Studio (or its Build Tools), no downloads needed.  sh build.sh [output.exe]
cd "$(dirname "$0")" || exit 1
out=${1:-BlockDeckLive.exe}
for csc in "/c/Program Files"*"/Microsoft Visual Studio/"*/*/MSBuild/Current/Bin/Roslyn/csc.exe; do [ -f "$csc" ] && break; done
[ -f "$csc" ] || { echo "No C# compiler found. Use: dotnet build -c Release"; exit 1; }
MSYS2_ARG_CONV_EXCL='*' exec "$csc" /nologo /target:winexe /platform:x64 /optimize /unsafe /win32icon:app.ico /res:kit.hlsl,kit.hlsl /res:tail.hlsl,tail.hlsl /res:glass.hlsl,glass.hlsl /res:fx.hlsl,fx.hlsl /r:System.Drawing.dll "/out:$(cygpath -w "$out")" Live.cs
