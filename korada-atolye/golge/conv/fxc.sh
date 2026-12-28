#!/bin/bash
# fxc.sh hlsldir outdir [flags hex] [threads] [asm] : compiles k_vert and k_frag of every *.hlsl with the genuine FXC, plain and with K_YEDEK
mkdir -p $2/y; L=$2/list.txt; : > $L; for f in $1/*.hlsl; do b=$(basename $f .hlsl); (echo "#define K_YEDEK 1"; cat $f) > $2/y/$b.hlsl
for v in "$(realpath $f)|$(realpath $2)/$b" "$(realpath $2)/y/$b.hlsl|$(realpath $2)/y/$b"; do s=${v%%|*}; o=${v##*|}; echo "$s|k_vert|vs_5_0|$o.vso|${3:-9000}" >> $L; echo "$s|k_frag|ps_5_0|$o.pso|${3:-9000}" >> $L; done; done
/tmp/claude-0/s/501060920150/scratchpad/gpu/tools/fxcb.sh $(realpath $L) ${4:-3} $5
