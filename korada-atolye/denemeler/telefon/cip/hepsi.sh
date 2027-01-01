#!/bin/bash
# hepsi.sh <mali|adreno> <gpu id> <folder> <out prefix> : all programs of the folder in four groups side by side
S=/tmp/claude-0/s/501060920150/scratchpad/mali; cd $S; P="$4"
g() { for n in $2; do bash ./kos.sh $A $B $D $n 2>&1; done > ${P}_$1.txt; }
A=$1; B=$2; D=$3; export ZAMAN=${ZAMAN:-95}
g a "yer su" & g b "cim agackart gok son golge_" & g c "mal_" & g d "pas bulut" &
wait; cat ${P}_a.txt ${P}_b.txt ${P}_c.txt ${P}_d.txt | python3 -I ozet.py
