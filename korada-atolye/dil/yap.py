import json,re
S='/tmp/claude-0/s/501060920150/scratchpad/dil/'; O='/home/user/EnesArslanTB/korada-dil/'
P=json.load(open(S+'pairs.json',encoding='utf-8'))
skip=[k for k,v in P.items() if k==v]+['game/player.js|acı']; P.pop('acı',None)
en={k:v for k,v in P.items() if k!=v}
en['Tokluk']='Food'; en.pop('gündüz',None)
en.update({'Hammadde':'Raw materials','Parça':'Parts','Alet':'Tools','Silah':'Weapons','Görev':'Quest items','Kurulum':'Placeables'})
def f(file,**k): pass
extra={'ui/menus.js|gündüz':'daytime','ui/panels.js|Gövde':'Body',
 'Al':'Take','Su':'Water','Ye':'Eat','Ok':'Arrow',
 'audio/audio.js|, uzakta':', far away',
 'game/build.js|{0} {1} gerek':'Needs {0} {1}',
 'game/combat.js|{0} yok':'No {0}',
 'game/deploy.js|saat':'hours','game/deploy.js|dk':'min',
 'game/events.js|kuzey':'north',
 'game/horses.js|doru':'bay','game/horses.js|{0} ver':'Give {0}','game/horses.js|{0} geliyor':'{0} is coming','game/horses.js|{0} yoruldu':'{0} is tired','game/horses.js|Bin':'Mount','game/horses.js|İn':'Dismount',
 'game/notes.js|{Sol}: vur.':'{Sol}: hit.','game/notes.js|F ile':'with F','game/notes.js|T ile':'with T',
 'game/use.js|Topla':'Pick','game/quests.js|Sandık':'Crate','world/sites.js|Sandık':'Crate',
 'ui/hud.js|K':'N','ui/hud.js|KD':'NE','ui/hud.js|D':'E','ui/hud.js|GD':'SE','ui/hud.js|G':'S','ui/hud.js|GB':'SW','ui/hud.js|B':'W','ui/hud.js|KB':'NW','ui/hud.js|km/sa':'km/h',
 'ui/menus.js|1 ile 6, tekerlek':'1 to 6, wheel','ui/menus.js|12 Nisan 1932':'April 12, 1932','ui/menus.js|21 Haziran':'June 21','ui/menus.js|2 Ekim':'October 2','ui/menus.js|17 Ekim':'October 17',
 'ui/menus.js|{0} dk':'{0} min','ui/menus.js|bilgisayara':'on this computer','ui/menus.js|{0} / {1} sayfa':'{0} / {1} pages','ui/menus.js|{2} m uzakta':'{2} m away','ui/menus.js|gece':'night','ui/menus.js|Doldur':'Reload',
 'ui/sheets.js|{3} odun':'{3} wood','ui/tip.js|sn':'s','ui/trade.js|{0} kez':'{0} left',
}
en.update(extra)
fix=[
 ['core/host.js',"export const lang = 'tr'","export const lang = 'en'",1],
 ['game/events.js',"ITEMS[k].name + ' fit in'","'Fit the ' + ITEMS[k].name.toLowerCase()",1],
 ['game/combat.js',"`No ${ITEMS[it.ammo[0]].name}`","`No ${ITEMS[it.ammo[0]].name.toLowerCase()}`",1],
 ['game/deploy.js','`% ${Math.floor(D.grow * 100)}`','`${Math.floor(D.grow * 100)}%`',1],
 ['ui/menus.js','`% ${Math.round(v * 100)}`','`${Math.round(v * 100)}%`',1],
 ['ui/panels.js','%${Math.floor((D.cook[i] / c[1]) * 100)}`','${Math.floor((D.cook[i] / c[1]) * 100)}%`',1],
 ['ui/panels.js',"'%' + Math.round(I.armor * 100)","Math.round(I.armor * 100) + '%'",1],
 ['ui/tip.js',"'%' + Math.round(d.armor * 100)","Math.round(d.armor * 100) + '%'",1],
 ['ui/tip.js',"'%' + Math.ceil((s.hp / d.dur) * 100)","Math.ceil((s.hp / d.dur) * 100) + '%'",1],
 ['ui/hud.js','</b><span>su</span>','</b><span>drinks</span>',1],
 ['game/horses.js',"`Give ${ITEMS[f].name}`","`Give ${ITEMS[f].name.toLowerCase()}`",2],
]
import os
R='/home/user/EnesArslanTB/korada/js/'
for d,_,fs in os.walk(R):
    if '/lib' in d: continue
    for n in fs:
        if n.endswith('.js'):
            p=os.path.join(d,n); s=open(p,encoding='utf-8').read(); rel=os.path.relpath(p,R)
            for w in ("toLocaleLowerCase('tr')","toLocaleUpperCase('tr')"):
                c=s.count(w)
                if c: fix.append([rel,w,w.replace("'tr'","'en'"),c])
json.dump(en,open(O+'en.json','w',encoding='utf-8'),ensure_ascii=False,indent=0); json.dump(skip,open(O+'atla.json','w',encoding='utf-8'),ensure_ascii=False,indent=0); json.dump(fix,open(O+'en-kod.json','w',encoding='utf-8'),ensure_ascii=False,indent=0)
print(len(en),len(skip),len(fix))
