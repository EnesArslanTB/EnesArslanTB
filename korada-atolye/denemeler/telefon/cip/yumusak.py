# the noise of the head is part of the dumped text: put the new one in
import glob,sys
D='/tmp/claude-0/s/501060920150/scratchpad/mali/'; d=sys.argv[1]
for f in glob.glob(D+d+'/yer.fs')+glob.glob(D+d+'_v/*.fs'):
    t=open(f).read()
    if 'vnoise' not in t: continue
    for a,b in [("uniform sampler2D uNz;","uniform mediump sampler2D uNz;"),("float vnoise(vec2 p){vec2 i","mediump float vnoise(vec2 p){vec2 i"),("\nfloat fbm(vec2 p){return NZ","\nmediump float fbm(vec2 p){return NZ"),("\nvec2 fbm2(vec2 p){return NZ","\nmediump vec2 fbm2(vec2 p){return NZ")]:
        assert a in t,(f,a); t=t.replace(a,b,1)
    open(f,'w').write(t)
for f in glob.glob(D+d+'/yer.vs')+glob.glob(D+d+'_v/*.vs'):
    t=open(f).read(); t=t.replace("uniform sampler2D uNz;","uniform mediump sampler2D uNz;"); open(f,'w').write(t)
