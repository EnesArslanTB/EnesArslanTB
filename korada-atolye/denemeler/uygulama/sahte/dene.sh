#!/bin/bash
# dene.sh <exe> <name> <seconds> [version of Windows] : opens the exe on a wine desktop, takes a picture after some seconds and says what is there
S=/tmp/claude-0/s/501060920150/scratchpad; H=$S/sahte/${EV:-ev}; X=$1; N=$2; T=$3; V=${4:-win10}; DISP=${DISP:-:71}; mkdir -p $H $S/sahte/r
W() { env -i PATH=/usr/bin:/bin HOME=$H LANG=${DIL:-tr_TR.UTF-8} WINEARCH=${ARCH:-win64} WINEPREFIX=${PFX:-$H/.wine} WINEDEBUG=-all DISPLAY=$DISP WINEDLLOVERRIDES="mscoree,mshtml,windows.ui=" timeout ${TT:-60} "$@"; }
P=${PFX:-$H/.wine}; [ -d $P/drive_c ] || W wineboot -i > /dev/null 2>&1; U=$P/drive_c/users/root; G=$U/AppData/Local/Programs/KAMODA
if [ -z "$KAL" ]; then rm -rf "$G"; W wine reg delete 'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\KAMODA' /f > /dev/null 2>&1; fi
W wine reg add 'HKCU\Software\Wine' /v Version /d $V /f > /dev/null 2>&1; cp "$X" $U/Desktop/KAMODA.exe
(cd $U/Desktop; W wine 'C:\users\root\Desktop\KAMODA.exe' $ARGS > $S/sahte/r/$N.txt 2>&1; echo "exit $?" >> $S/sahte/r/$N.txt) & 
[ -n "$ARA" ] && (sleep ${ARA%%:*}; eval "${ARA#*:}") &
sleep $T; ffmpeg -loglevel error -y -f x11grab -video_size 1280x720 -i $DISP -frames:v 1 $S/sahte/r/$N.png; echo "$N: files $(find "$G" -type f 2>/dev/null | wc -l), $(tail -n 1 $S/sahte/r/$N.txt | cut -c1-80), running: $(ps -eo args | grep -i 'kamoda.exe' | grep -v 'grep\|bash\|dene.sh\|timeout' | cut -c1-70 | sort -u | tr '\n' '|')"
env -i PATH=/usr/bin:/bin HOME=$H WINEPREFIX=$P wineserver -k; wait
