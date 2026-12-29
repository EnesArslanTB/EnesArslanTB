#!/bin/bash
# gercek.sh <exe> <ev number> <name> [keep] : the real package on a fresh Windows desktop: when does its window come, when does the game start, what is on the disk?
S=/tmp/claude-0/s/501060920150/scratchpad; X=$1; I=$2; N=$3; H=$S/sahte/ev$I; [ $I = 1 ] && H=$S/sahte/ev; P=$H/.wine; D=:7$I; U=$P/drive_c/users/root; G=$U/AppData/Local/Programs/KAMODA; O=$S/sahte/r
W() { env -i PATH=/usr/bin:/bin HOME=$H LANG=tr_TR.UTF-8 WINEDEBUG=-all DISPLAY=$D WINEDLLOVERRIDES="mscoree,mshtml,windows.ui=" timeout 100 "$@"; }
[ "$4" = keep ] || { rm -rf "$G" $U/AppData/Roaming/KAMODA; W wine reg delete 'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\KAMODA' /f > /dev/null 2>&1; }
W wine reg add 'HKCU\Software\Wine' /v Version /d win10 /f > /dev/null 2>&1; cp "$X" $U/Desktop/KAMODA.exe; T0=$(date +%s%N); t() { echo "$N [$(( ($(date +%s%N) - T0) / 1000000 )) ms] $*"; }
(cd $U/Desktop; W wine 'C:\users\root\Desktop\KAMODA.exe' > $O/$N.txt 2>&1; t "KAMODA.exe is done, exit $?") &
for i in $(seq 1 400); do xwininfo -display $D -root -tree 2>/dev/null | grep -q '"KAMODA"' && break; sleep 0.1; done; t "first window"
B=0; for i in $(seq 1 700); do k=$(du -sm $U/AppData/Local/Temp 2>/dev/null | cut -f1); [ "${k:-0}" -gt $B ] && B=$k; ps -eo args | grep -v grep | grep -q "Programs.KAMODA.KAMODA.exe" && break; sleep 0.1; done; t "the game's process starts; most in the temporary folder: $B MB, game $(du -sm $G | cut -f1) MB, $(find $G -type f | wc -l) files"
for i in $(seq 1 ${KON:-50}); do [ -f $U/AppData/Roaming/KAMODA/rapor.txt ] && grep -q "hazir\|adim" $U/AppData/Roaming/KAMODA/rapor.txt && break; sleep 0.1; done; t "the game talks"; sleep ${BEKLE:-6}; ffmpeg -loglevel error -y -f x11grab -video_size 1280x720 -i $D -frames:v 1 $O/$N.png; cut -c1-200 $U/AppData/Roaming/KAMODA/rapor.txt | head -12
env -i PATH=/usr/bin:/bin HOME=$H WINEPREFIX=$P wineserver -k; wait
