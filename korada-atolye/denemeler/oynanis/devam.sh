#!/bin/bash
# opens page $1 with the present code and goes on from the kept game $2 (made with "devam.sh sakla <page> <file>")
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu
if [ "$1" = sakla ]; then bash do.sh $2 kayit 30 < in/kayit.js | head -1 > $3; ls -la $3; exit; fi
./re.sh $1 "${3:-q=low&tex=0.25&res=0.4&dil=tr&new=1}" ${4:-1280} ${5:-720} | tail -1; (echo -n "const D = JSON.parse("; cat $2; echo "); K.save.load(D); K.jump = true; return [K.player.pos.map(Math.round), K.build.list.size, K.wx.hour];") | bash do.sh $1 yukle 40; bash do.sh $1 ilk0 60 < in/ilk0.js | cut -c1-120
