#!/bin/sh
# cmpall.sh <regex> [n]: pictures of all matching pages against the browser, sorted
cd /tmp/claude-0/s/501060920150/scratchpad/dom; timeout 118 dotnet T/bin/Release/net8.0/T.dll pic "$1" ${2:-3} > pic.txt 2>&1; grep "pages, mean" pic.txt; grep "^[0-9]*_.*mean\|CRASH" pic.txt | sed 's/ mean / /' | awk '{print $1,$2,$4,$6,$8,$10,$12}' | sort -k2 -r | head -${3:-60}
