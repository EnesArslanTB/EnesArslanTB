#!/bin/sh
# go.sh args : builds the runner and plays
cd /tmp/claude-0/s/501060920150/scratchpad/port/play; timeout 100 dotnet build -c Release -v q -nologo 2>&1 | grep -E " error " | sort -u | head -12; timeout ${T:-60} dotnet bin/Release/net8.0/play.dll "$@" 2>&1 | cut -c1-300 | head -${L:-90}
