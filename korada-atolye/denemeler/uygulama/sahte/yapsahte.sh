#!/bin/bash
# yapsahte.sh <out.exe> <behaviour> [makensis defines…] : a small package with the stand-in instead of the game
S=/tmp/claude-0/s/501060920150/scratchpad; O=$1; B=$2; shift 2; T=$(mktemp -d); mkdir -p $T/resources/app/oyun/js $T/locales; for f in icudtl.dat resources.pak v8_context_snapshot.bin ffmpeg.dll d3dcompiler_47.dll resources/app/main.js resources/app/oyun/index.html resources/app/oyun/js/main.js OKU.txt; do head -c 20000 /dev/urandom > $T/$f; done
if [ "$B" = degil ]; then echo "bu bir program değil" > $T/KAMODA.exe; else cp $S/sahte/sahte.exe $T/KAMODA.exe; echo "$B" > $T/davran.txt; fi
D="-DNEED=450"; for a in "$@"; do case $a in -DNEED=*) D="";; esac; done
${NSIS:-makensis} -V2 -DHIZLI -DDIR=$T -DOUT=$O -DVER=0.22.1 -DSTAMP=$(( $(date +%s) / 60 )) -DICON=/home/user/EnesArslanTB/korada-uygulama/simge/simge.ico -DKB=500 $D "$@" ${NSI:-/home/user/EnesArslanTB/korada-uygulama/kurulum.nsi}; r=$?; rm -rf $T; exit $r
