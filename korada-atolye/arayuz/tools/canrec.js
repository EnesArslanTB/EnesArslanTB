window.CREC=()=>{ if(window.CLOG) return; window.CLOG=[]; const P=CanvasRenderingContext2D.prototype; const ids=new Map(); const cid=(c)=>{ if(!ids.has(c)) ids.set(c,ids.size); return ids.get(c); }; window.CIDS=ids;
 const P2=window.Path2D; window.Path2D=class extends P2{ constructor(d){ super(d); this.d=d; } };
 const enc=(a)=>a instanceof HTMLCanvasElement?{c:cid(a),w:a.width,h:a.height}:a instanceof P2?{p:a.d}:a instanceof ImageData?{im:[a.width,a.height]}:a;
 for(const k of Object.getOwnPropertyNames(P)){ const d=Object.getOwnPropertyDescriptor(P,k); if(k==='constructor'||k==='canvas') continue; if(typeof d.value==='function'){ const f=d.value; P[k]=function(...a){ if(window.CON){ if(k==='putImageData') window.CIM=a[0]; CLOG.push([cid(this.canvas),k,...a.map(enc)]); } return f.apply(this,a); }; } else if(d.set){ Object.defineProperty(P,k,{get:d.get,set(v){ if(window.CON) CLOG.push([cid(this.canvas),'='+k,v]); d.set.call(this,v); },configurable:true}); } } };
window.CGET=(cv,f)=>{ window.CLOG.length=0; window.CON=true; f(); window.CON=false; const r={w:cv.width,h:cv.height,id:window.CIDS.get(cv),log:window.CLOG.slice(),png:cv.toDataURL()}; return r; };
CREC(); return 1;
