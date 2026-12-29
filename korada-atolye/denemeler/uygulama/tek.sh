#!/bin/bash
# tek.sh : a fresh Windows (wine), only KAMODA.exe lying on its desktop, opened twice. What is there afterwards?
S=/tmp/claude-0/s/501060920150/scratchpad; W=$S/app/wine; H=$W/t; O=$S/app/log/tek; mkdir -p $O; rm -rf "$H"; mkdir -p "$H"
run() { local t=$1; shift; env -i PATH=/usr/bin:/bin HOME=$H LANG=tr_TR.UTF-8 WINEDEBUG=-all DISPLAY=:71 WINEDLLOVERRIDES="mscoree,mshtml,windows.ui=" timeout $t "$@"; }
shot() { ffmpeg -loglevel error -y -f x11grab -video_size 1280x720 -i :71 -frames:v 1 $O/$1.png; }
procs() { ps -eo pid,etimes,args | grep -i 'kamoda' | grep -iv 'grep\|tek.sh\|bash' | cut -c1-150; }
T0=$(date +%s); say() { echo "[$(( $(date +%s) - T0 )) s] $*"; }
run 90 wineboot -i >/dev/null 2>&1; say "windows ready"; U=$H/.wine/drive_c/users/root; D=$U/Desktop; P=$U/AppData/Local/Programs/KAMODA; mkdir -p "$D"; cp $S/app/cikti/KAMODA.exe "$D/"; say "desktop: $(ls "$D" | tr '\n' ' ')"
(cd "$D"; run 150 wine 'C:\users\root\Desktop\KAMODA.exe' >$O/1.txt 2>&1 &) ; sleep 6; shot 1a; say "after 6 s: files $(find "$P" -type f 2>/dev/null | wc -l)"; procs
for i in $(seq 1 60); do procs | grep -qi 'Programs.KAMODA.KAMODA.exe' && break; sleep 1; done; say "installed game started"; procs; sleep 8; shot 1b; procs
say "desktop now: $(ls "$D" | tr '\n' ' ')"; say "debug.log files: $(find "$U" -name debug.log | tr '\n' ' ')"; [ -f "$P/debug.log" ] && head -3 "$P/debug.log"
diff -rq $S/app/win/KAMODA "$P" && say "installed files are the same as the built ones" ; say "files: $(find "$P" -type f | wc -l)"
grep -a -A12 'Uninstall\\\\KAMODA\]' $H/.wine/user.reg | head -16
env -i PATH=/usr/bin:/bin HOME=$H wineserver -k; sleep 2; say "stopped; second double click"; T1=$(date +%s%N); touch $O/mark
(cd "$D"; run 60 wine 'C:\users\root\Desktop\KAMODA.exe' >$O/2.txt 2>&1 &) ; for i in $(seq 1 100); do procs | grep -qi 'Programs.KAMODA.KAMODA.exe' && break; sleep 0.2; done; say "second start: game process after $(( ($(date +%s%N) - T1) / 1000000 )) ms"; sleep 5; shot 2; procs; say "program files written again: $(find "$P" -newer $O/mark -type f | wc -l)"
env -i PATH=/usr/bin:/bin HOME=$H wineserver -k; say done
