import sys; from fontTools.ttLib import TTFont; from fontTools.varLib import instancer; from fontTools.varLib.varStore import VarStoreInstancer; from fontTools.varLib.models import normalizeLocation, piecewiseLinearMap
import math
for i in (0,1):
    f=TTFont(f'fnt/f{i}.ttf'); ax=f['fvar'].axes[0]; print(i,ax.axisTag,ax.minValue,ax.defaultValue,ax.maxValue,'avar' in f, 'HVAR' in f, 'AdvWidthMap', f['HVAR'].table.AdvWidthMap is not None)
    for w in (400,500,600,700):
        n=normalizeLocation({'wght':w},{'wght':(ax.minValue,ax.defaultValue,ax.maxValue)})['wght']
        if 'avar' in f: n=piecewiseLinearMap(n,f['avar'].segments['wght'])
        n=round(n*16384)/16384; V=VarStoreInstancer(f['HVAR'].table.VarStore,f['fvar'].axes,{'wght':n}); g=instancer.instantiateVariableFont(TTFont(f'fnt/f{i}.ttf'),{'wght':w}); cm=f.getBestCmap(); rev={v:chr(k) for k,v in cm.items()}; m=f['HVAR'].table.AdvWidthMap; bad=[]
        for gi,name in enumerate(f.getGlyphOrder()):
            idx=m.mapping[name] if m else gi; d=V[idx]; a=f['hmtx'][name][0]+math.floor(d+.5); b=g['hmtx'][name][0]
            if a!=b: bad.append((rev.get(name,name),a,b,round(d,3)))
        print(w,'norm',n,len(bad),bad[:14])
print('---')
for i in (0,1):
    f=TTFont(f'fnt/f{i}.ttf'); ax=f['fvar'].axes[0]; seg=f['avar'].segments['wght']; print(seg); cm=f.getBestCmap(); rev={v:chr(k) for k,v in cm.items()}; m=f['HVAR'].table.AdvWidthMap
    for w in (500,600,700):
        n0=piecewiseLinearMap(normalizeLocation({'wght':w},{'wght':(ax.minValue,ax.defaultValue,ax.maxValue)})['wght'],seg)
        def adv(n): V=VarStoreInstancer(f['HVAR'].table.VarStore,f['fvar'].axes,{'wght':n}); return {g:(V[m.mapping[g]]) for g in f.getGlyphOrder()}
        a=adv(round(n0*16384)/16384); b=adv(n0); r=[(rev.get(g,g),round(a[g],4),round(b[g],4)) for g in a if math.floor(a[g]+.5)!=math.floor(b[g]+.5)]; near=[(rev.get(g,g),round(a[g],4)) for g in a if abs(a[g]-math.floor(a[g])-.5)<.02 and g in rev]; print(w,n0,'flips',r,'near',near[:30])
