//# where things are
const S = K.sites; const l = (S.list || S.all || []).map?.((s) => [s.name || s.id || s.kind, Math.round(s.x), Math.round(s.z)]); return { keys: Object.keys(S).slice(0, 40), l: l?.slice(0, 60), types: Object.keys(K.chars.types).slice(0, 40), w: K.pipe.w, h: K.pipe.h, W: K.pipe.W };
