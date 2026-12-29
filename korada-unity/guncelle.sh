#!/bin/sh
# Copies the current game into the Unity project and packs the project: sh guncelle.sh [out.zip]
set -e; cd "$(dirname "$0")"; to=Assets/StreamingAssets/kamoda; rm -rf "$to"; mkdir -p "$to"; cp -R ../korada/index.html ../korada/basla.js ../korada/js ../korada/js-en ../korada/lib ../korada/css ../korada/data ../korada/tex ../korada/snd ../korada/ui "$to/"
[ -z "$1" ] || python3 - "$1" <<'P'
import os, sys, zipfile
skip = {'Library', 'Temp', 'Logs', 'Obj', 'Build', 'Builds', 'UserSettings'}; out = sys.argv[1]
native = {'Core', 'Engine', 'yazi', 'ses', 'golge', 'Game'}  # parts of the native version, not finished yet, stay out of the package
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for d, ds, fs in os.walk('.'):
        ds[:] = sorted(x for x in ds if not (d == '.' and x in skip) and not (d.startswith(os.path.join('.', 'Assets', 'Kamoda')) and x in native))
        for f in sorted(fs):
            if f in ('guncelle.sh', '.gitignore'): continue
            z.write(os.path.join(d, f), os.path.relpath(os.path.join(d, f), '.').replace(os.sep, '/'))
print(out, os.path.getsize(out))
P
