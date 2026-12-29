#!/bin/sh
# compiles the engine files like Unity does; the three old warnings of Js.cs are left out
K=/home/user/EnesArslanTB/korada-unity/Assets/Kamoda; /tmp/claude-0/s/501060920150/scratchpad/port/ucheck.sh /tmp/claude-0/s/501060920150/scratchpad/dom/uc.dll $K/Engine/Dom/*.cs $K/Core/*.cs 2>&1 | grep -v 'Js.cs.*CS1718' | sort -u | head -${1:-30}
