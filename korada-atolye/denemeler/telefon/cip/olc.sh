#!/bin/bash
# olc.sh <folder> : the whole ground program and its usual points on G57 and G52, four at a time
cd /tmp/claude-0/s/501060920150/scratchpad/mali; d=$1
(ZAMAN=100 bash ./kos.sh mali 9091 $d yer > $d.g57_yer.txt 2>&1) & (ZAMAN=100 bash ./kos.sh mali 9091 ${d}_v yol > $d.g57_yol.txt 2>&1) & (ZAMAN=100 bash ./kos.sh mali 9091 ${d}_v cim2 > $d.g57_cim2.txt 2>&1) & (ZAMAN=100 bash ./kos.sh mali 7212 $d yer > $d.g52_yer.txt 2>&1) & wait
for k in g57_yer g57_yol g57_cim2 g52_yer; do echo -n "$k: "; python3 -I ozet.py < $d.$k.txt | grep -o "MESA_SHADER_FRAGMENT[^}]*\|FS .*komut.*dokulme *[0-9:]*" | cut -c1-260; grep -i "error" $d.$k.txt | head -3; done
