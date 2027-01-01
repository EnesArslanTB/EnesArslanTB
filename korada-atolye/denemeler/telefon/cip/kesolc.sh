#!/bin/bash
# kesolc.sh <folder> names... : G57, side by side
cd /tmp/claude-0/s/501060920150/scratchpad/mali; d=$1; shift
for n in "$@"; do (ZAMAN=100 bash ./kos.sh mali 9091 ${d}_k kes_$n > ${d}_k/$n.txt 2>&1) & done; wait
for n in "$@"; do echo -n "$n: "; python3 -I ozet.py < ${d}_k/$n.txt | grep -o "MESA_SHADER_FRAGMENT[^}]*" | cut -c24-230; grep -i "error" ${d}_k/$n.txt | head -2; done
