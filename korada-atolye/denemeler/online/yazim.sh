#!/bin/bash
# checks the syntax of every module of the game
cd /home/user/EnesArslanTB/korada/js; t=$(mktemp -d); n=0; for f in $(find . -name '*.js'); do cp $f $t/a.mjs; node --check $t/a.mjs 2>&1 | grep -v "^$" | head -5 | sed "s|^|$f: |"; n=$((n+1)); done; echo "$n files checked"; rm -rf $t
