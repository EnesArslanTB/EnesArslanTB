window.KEY=(c,on)=>{ K.input.k[c]=on; if(on) K.input.hit.add(c); };
window.run=async(s,dt=1/30,f)=>{ const n=Math.max(1,Math.round(s/dt)); K.skip=true; for(let i=0;i<n;i++){ f?.(i*dt); K.frame(dt); if(i%30===0) await new Promise(r=>setTimeout(r)); } };
window.wait=(ms)=>new Promise(r=>setTimeout(r,ms));
window.SNAPSHEET=true;
window.SNAP=async()=>{
  const all=[...document.querySelectorAll('body *')].filter(e=>e.id!=='view'&&e.tagName!=='SCRIPT'); const ui=[...document.body.children].filter(e=>e.id!=='view'&&e.tagName!=='SCRIPT');
  const html=ui.map(e=>e.outerHTML).join('\n'); const L=ui.flatMap(e=>[e,...e.querySelectorAll('*')]);
  const o={w:innerWidth,h:innerHeight,html,root:document.documentElement.getAttribute('style')||'',inputs:[],scroll:[],canvas:[],focus:L.indexOf(document.activeElement)};
  L.forEach((e,i)=>{ if(e.tagName==='INPUT') o.inputs.push([i,e.value,e.checked]); if(e.scrollTop||e.scrollLeft) o.scroll.push([i,e.scrollTop,e.scrollLeft]); if(e.tagName==='CANVAS') o.canvas.push([i,e.width,e.height,e.width&&e.height&&e.clientWidth?e.toDataURL():'']); });
  const m=/--sheet:\s*url\("?([^")]+)"?\)/.exec(o.root); if(window.SNAPSHEET&&m){ const b=await (await fetch(m[1])).blob(); o.sheet=await new Promise(r=>{const f=new FileReader(); f.onload=()=>r(f.result); f.readAsDataURL(b);}); window.SNAPSHEET=false; }
  o.anim=document.getAnimations().map(a=>[a.constructor.name,a.animationName||a.transitionProperty,a.currentTime,a.playState]); return o; };
'ok'
