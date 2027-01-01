// the same sight again and again, each time one thing left out: what lays the veil over the figure
const D='/tmp/claude-0/s/501060920150/scratchpad/yk/h/', T=window.TAG, g=K.pipe.g, r=g.r, U=(await import('/js/gfx/gfx.js')).U; const half=(h)=>{const s=h>>15&1,e=h>>10&31,f=h&1023;return (s?-1:1)*(e?2**(e-15)*(1+f/1024):2**-14*(f/1024));};
const d0=window.D0||(window.D0=g.draw.bind(g)), r0=window.R0||(window.R0=K.pipe.run.bind(K.pipe)); let M={};
g.draw=(m,t)=>{ if(m===K.pipe.pFin&&M.bloom===0){ r.setRenderTarget(K.pipe.bloom[0]); r.setClearColor(0,0); r.clear(true,false,false); } return d0(m,t); };
K.pipe.run=(...a)=>{ if(M.fog===0){ U.uFogA.value.x=0; U.uFogB.value.x=0; } return r0(...a); };
const out=[]; for(const [n,m] of [['hepsi',{}],['isiltisiz',{bloom:0}],['sissiz',{fog:0}]]){ M=m; await pic(D+T+'_'+n+'.png',window.NP||6); const t=K.pipe.exp[0],b=new Uint16Array(4); r.readRenderTargetPixels(t,0,0,1,1,b); r.setRenderTarget(null); out.push([n,+half(b[0]).toFixed(3)]); }
M={}; g.draw=d0; K.pipe.run=r0; return [T,out,U.uFogA.value.toArray().map(x=>+x.toFixed(5)),U.uFogB.value.toArray()];
