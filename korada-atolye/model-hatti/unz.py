import sys, zipfile, os
z = zipfile.ZipFile(sys.argv[1]); out = os.path.realpath(sys.argv[2]); os.makedirs(out, exist_ok=True)
for i in z.infolist():
    p = os.path.realpath(os.path.join(out, i.filename))
    if not p.startswith(out + os.sep) or i.is_dir() or i.file_size > 300e6: continue
    os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(z.read(i))
print(out)
