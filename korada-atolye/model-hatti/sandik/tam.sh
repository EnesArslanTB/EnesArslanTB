# all rows of all skins at full quality, four at a time, then the sheets into the folder $1
cd /tmp/claude-0/s/501060920150/scratchpad/sandik; B=/tmp/claude-0/s/501060920150/scratchpad/bl/bin/python; T0=$(date +%s)
export SS=2 OMP_NUM_THREADS=1 OPENBLAS_NUM_THREADS=1
for p in ${2:-yanardag kurt kor}; do for r in ${3:-A B P C T G}; do echo "$p $r"; done; done | sort -k2 | xargs -P 4 -L 1 timeout 400 sh -c "$B \$0.py \$1"
$B - "$1" ${2:-yanardag kurt kor} <<'PY'
import sys; sys.path.insert(0,'.')
import numpy as np
from ortak import assemble
for p in sys.argv[2:]:
    n = ['yanardag', 'kurt', 'kor'].index(p); l = 'ykn'[n]; R = {}
    for r in 'ABCTGP': z = np.load(f'{l}_{r}.npz'); R[r] = {k: z[k].astype(np.float32) / (127 if k in ('nx', 'ny') else 255) for k in z.files}
    assemble(R, sys.argv[1], n)
PY
echo "done $(( $(date +%s) - T0 )) s"
