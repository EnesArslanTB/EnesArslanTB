#!/bin/bash
# ret.sh dir "params" [w h] : opens the page of that name as on a phone (tel.mjs), closing an older one first
cd /tmp/claude-0/s/501060920150/scratchpad/stu
if [ -d "$1" ]; then echo STOP > "$1/zz.js"; sleep 1; mv "$1" "eski_$1_$RANDOM"; fi
mkdir "$1"
(setsid nohup node tel.mjs "$2" ${3:-915} ${4:-412} "$1" > "$1.log" 2>&1 &)
for i in $(seq 1 180); do grep -q ready "$1/log.txt" 2>/dev/null && break; sleep 0.5; done
cat "$1/log.txt" "$1.log"
