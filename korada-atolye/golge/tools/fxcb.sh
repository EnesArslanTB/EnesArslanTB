#!/bin/bash
# fxcb.sh list.txt [threads] [asm] : genuine D3DCompiler_47 under wine; list lines source|entry|target|output|flags with unix paths
T=/tmp/claude-0/s/501060920150/scratchpad/gpu/tools; L=$(mktemp -p /tmp/claude-0/s/501060920150/scratchpad/gpu/tools list.XXXX)
sed -e 's#/#\\#g' -e 's#^#Z:#' -e 's#|\\#|Z:\\#g' "$1" > $L
env -i HOME=/root PATH=/usr/bin:/bin WINEPREFIX=/tmp/claude-0/s/501060920150/scratchpad/gpu/wine/p2 WINEARCH=win64 WINEDEBUG=-all /usr/lib/wine/wine64 $T/fxcb.exe "Z:$T/msfxc47.dll" "Z:$L" ${2:-2} $3 2>&1 | sed -e 's#Z:##g' -e 's#\\#/#g'; rm -f $L
