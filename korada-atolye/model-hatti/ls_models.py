import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
import json
for n in sys.argv[1:]:
    g=json.load(open(PH+f'{n}/{n}.gltf')); nodes=[(x.get('name'),x.get('mesh')) for x in g['nodes'] if 'mesh' in x]
    mats=[m.get('name') for m in g.get('materials',[])]; am=[m.get('alphaMode','') for m in g.get('materials',[])]
    print(n,len(nodes),'nodes',[a for a,_ in nodes][:14],'| mats',list(zip(mats,am))[:6],'| tex',len(g.get('images',[])))
