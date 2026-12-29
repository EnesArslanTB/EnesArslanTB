#!/bin/bash
# saniye.sh <exe> <ev number> <name> : a picture every half second after the double click
S=/tmp/claude-0/s/501060920150/scratchpad; X=$1; I=$2; N=$3; H=$S/sahte/ev$I; [ $I = 1 ] && H=$S/sahte/ev; P=$H/.wine; D=:7$I; U=$P/drive_c/users/root; G=$U/AppData/Local/Programs/KAMODA; O=$S/sahte/r/$N; rm -rf $O; mkdir -p $O
W() { env -i PATH=/usr/bin:/bin HOME=$H LANG=tr_TR.UTF-8 WINEDEBUG=-all DISPLAY=$D WINEDLLOVERRIDES="mscoree,mshtml,windows.ui=" timeout 50 "$@"; }
rm -rf "$G" $U/AppData/Roaming/KAMODA; (W wine cmd /c "timeout 45 >nul" > /dev/null 2>&1 &); sleep 3; W wine reg delete 'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\KAMODA' /f > /dev/null 2>&1; cp "$X" $U/Desktop/KAMODA.exe; T0=$(date +%s%N)
(cd $U/Desktop; W wine 'C:\users\root\Desktop\KAMODA.exe' > $O/out.txt 2>&1; echo "$N done after $(( ($(date +%s%N) - T0) / 1000000 )) ms, exit $?") &
for i in $(seq 0 32); do ffmpeg -loglevel error -y -f x11grab -video_size 1280x720 -i $D -frames:v 1 $O/$(printf %02d $i)_$(( ($(date +%s%N) - T0) / 1000000 )).png; sleep 0.35; done
env -i PATH=/usr/bin:/bin HOME=$H WINEPREFIX=$P wineserver -k; wait
