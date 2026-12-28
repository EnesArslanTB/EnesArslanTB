#!/bin/sh
# compiles the platform and lists its functions for the translator
cd /tmp/claude-0/s/501060920150/scratchpad/port/cs; U=/home/user/EnesArslanTB/korada-unity/Assets/Korada; ../ucheck.sh lib.dll -unsafe $U/Engine/*.cs $U/Core/*.cs $U/Engine/Sound/*.cs $U/Engine/Data/*.cs $U/Engine/Dom/*.cs | grep -v "CS1718\|warning"; dotnet dump/bin/Release/net8.0/dump.dll lib.json lib.dll
