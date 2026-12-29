#!/bin/sh
# comp.sh : compiles the written game with the platform; errors grouped by kind
cd /tmp/claude-0/s/501060920150/scratchpad/port; U=/home/user/EnesArslanTB/korada-unity/Assets/Kamoda
./ucheck.sh out/game.dll -unsafe $U/Engine/*.cs $U/Core/*.cs $U/Engine/Sound/*.cs $U/Engine/Data/*.cs $U/Engine/Dom/*.cs out/Game/*.cs > out/errors.txt 2>&1
grep -c "error CS" out/errors.txt; grep -o "error CS[0-9]*" out/errors.txt | sort | uniq -c | sort -rn | head -${1:-25}
