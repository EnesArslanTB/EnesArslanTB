#!/usr/bin/env python3
"""Turns the game's GLSL ES 3.00 programs into Unity shaders.

  python3 golge.py programs.json [more.json ..] outdir    writes outdir/k_*.shader, outdir/dizin.txt and the hand-made shaders of the folder "el"
  python3 golge.py programs.json outdir --hlsl D   writes the bare HLSL of every program to D as well (for the checks)
  python3 golge.py programs.json outdir --keep     leaves shaders in outdir that are no longer needed

programs.json: {"progs":[{"vs":..,"fs":..,"seen":[..]}]} or just the list; "seen" is optional (known vertex formats, one text per draw state as
port/glrec.js writes them, or a list of {"inputs":{name:[components, "FLOAT"|"UNSIGNED_BYTE"|.., normalized, stride, offset, divisor]}}).
Needs glslangValidator and spirv-cross in the PATH, nothing else.

How it works: the text is preprocessed, inputs, outputs and uniforms get explicit places, matrices and arrays arrive as rows of vec4 (one per GLSL
column), glslang makes SPIR-V of it, spirv-cross HLSL, and the parts of both stages are put into one file with entry functions written here:
k_vert fetches the vertex inputs from raw buffers and mirrors y (rows of a target stay as in OpenGL), k_frag hands over gl_FrontFacing.
"""
import json, os, re, shutil, subprocess, sys, tempfile, concurrent.futures as cf

ID = r'[A-Za-z_]\w*'
SEP = '\u0001'
KIND = {'FLOAT': 0, 'UNSIGNED_BYTE': 2, 'BYTE': 4, 'UNSIGNED_SHORT': 6, 'SHORT': 8}  # normalised: one less
SIZE = {'float': 1, 'vec2': 2, 'vec3': 3, 'vec4': 4, 'int': 1, 'ivec2': 2, 'ivec3': 3, 'ivec4': 4, 'uint': 1, 'uvec2': 2, 'uvec3': 3, 'uvec4': 4}
HL = {'float': 'float', 'vec2': 'float2', 'vec3': 'float3', 'vec4': 'float4', 'int': 'int', 'ivec2': 'int2', 'ivec3': 'int3', 'ivec4': 'int4', 'uint': 'uint', 'uvec2': 'uint2', 'uvec3': 'uint3', 'uvec4': 'uint4'}
SAMPLER = {'sampler2D': ('2', 'Texture2D<float4>'), 'sampler2DArray': ('a', 'Texture2DArray<float4>'), 'sampler3D': ('3', 'Texture3D<float4>'), 'sampler2DShadow': ('s', 'Texture2D<float4>'), 'samplerCube': ('c', 'TextureCube<float4>'),
           'usampler2D': ('u', 'Texture2D<uint4>'), 'isampler2D': ('i', 'Texture2D<int4>'), 'usampler2DArray': ('U', 'Texture2DArray<uint4>'), 'isampler2DArray': ('I', 'Texture2DArray<int4>')}


# Textures of the game that never have mipmaps: read at level 0 without derivatives, which is the same and spares the compiler from unrolling loops around them.
NOMIP = {'uN3', 'uD', 'uDep', 'uCol', 'uHm', 'uGm', 'uTShadow', 'uCloudSh', 'uIrr', 'uSkyLut', 'uClouds', 'uTr', 'h'}


class Bad(Exception): pass


def key(vs, fs):
    """The text by which GpuUnity finds a program: both texts without their version line and without carriage returns."""
    cut = lambda s: re.sub(r'^\s*#version 300 es[ \t]*\n', '', s.replace('\r', ''))
    return cut(vs) + SEP + cut(fs)


def fnv(s):
    h = 14695981039346656037; b = s.encode('utf-16-le')
    for i in range(0, len(b), 2): h = ((h ^ (b[i] | b[i + 1] << 8)) * 1099511628211) & 0xffffffffffffffff
    return '%016x' % h


def tool(args, what):
    r = subprocess.run(args, capture_output=True, text=True)
    if r.returncode: raise Bad(what + ':\n' + (r.stdout + r.stderr).strip()[:4000])
    return r.stdout


def preprocess(text, stage, tmp):
    f = os.path.join(tmp, 'pp.' + stage)
    with open(f, 'w') as h: h.write('#version 300 es\n' + text)
    return re.sub(r'^\s*#version[^\n]*', '', tool(['glslangValidator', '-E', f], 'preprocessor'))


def split_top(t):
    """Cuts a preprocessed text into its statements on the outermost level."""
    out = []; d = 0; a = 0; i = 0; n = len(t)
    while i < n:
        c = t[i]
        if c in '{(': d += 1
        elif c in ')}':
            d -= 1
            if d == 0 and c == '}':
                j = i + 1
                while j < n and t[j].isspace(): j += 1
                head = t[a:i].lstrip()
                if not re.match(r'(struct|uniform|const|layout)\b', head) and not re.match(r'[^{(]*=', head): out.append(t[a:i + 1]); a = i + 1  # a function
        elif c == ';' and d == 0: out.append(t[a:i + 1]); a = i + 1
        i += 1
    if t[a:].strip(): out.append(t[a:])
    return out


DECL = re.compile(r'^\s*(?:layout\s*\(([^)]*)\)\s*)?((?:(?:flat|smooth|centroid|invariant|highp|mediump|lowp)\s+)*)(in|out|uniform)\s+((?:(?:highp|mediump|lowp)\s+)*)(' + ID + r')\s+(.*?);\s*$', re.S)


def declarators(s):
    """'a, b[4]' -> [('a', None), ('b', 4)]"""
    r = []
    for x in s.split(','):
        m = re.match(r'^\s*(' + ID + r')\s*(?:\[\s*(\d+)\s*\])?\s*$', x)
        if not m: raise Bad('declaration not understood: ' + s)
        r.append((m.group(1), int(m.group(2)) if m.group(2) else None))
    return r


def close(t, i):
    """Index of the bracket that closes the one at i."""
    o = t[i]; c = {'[': ']', '(': ')', '{': '}'}[o]; d = 0
    while i < len(t):
        if t[i] == o: d += 1
        elif t[i] == c:
            d -= 1
            if d == 0: return i
        i += 1
    raise Bad('bracket is not closed')


class Stage: pass


def analyse(text):
    s = Stage(); s.ins = []; s.outs = []; s.uni = []; s.rest = []
    for st in split_top(text):
        if re.match(r'^\s*precision\b', st) or not st.strip() or st.strip() == ';': continue
        if re.match(r'^\s*invariant\s+' + ID + r'\s*;', st): continue
        m = DECL.match(st)
        if not m: s.rest.append(st.strip()); continue
        lay, qual, what, _, typ, names = m.groups()
        for name, n in declarators(names):
            if what == 'uniform': s.uni.append((name, typ, n))
            else:
                if typ not in SIZE: raise Bad('%s %s %s: type is not supported here' % (what, typ, name))
                if n is not None: raise Bad('%s %s: arrays between the stages are not supported' % (what, name))
                loc = re.search(r'location\s*=\s*(\d+)', lay or ''); (s.ins if what == 'in' else s.outs).append((name, typ, 'flat' in qual.split() or typ[0] in 'iu', 'centroid' in qual.split(), int(loc.group(1)) if loc else None))
    return s


def index_arrays(t, name, f):
    """Replaces name[expr] by f(expr); any other use of the name is an error."""
    out = []; i = 0; pat = re.compile(r'(?<![\w.])' + re.escape(name) + r'\b')
    while True:
        m = pat.search(t, i)
        if not m: out.append(t[i:]); return ''.join(out)
        out.append(t[i:m.start()]); j = m.end()
        while j < len(t) and t[j].isspace(): j += 1
        if j >= len(t) or t[j] != '[': raise Bad('array uniform %s is used as a whole or hidden by another variable' % name)
        e = close(t, j); out.append(f(index_arrays(t[j + 1:e], name, f))); i = e + 1


PRE = '#version 310 es\nprecision highp float; precision highp int; precision highp sampler2D; precision highp sampler2DArray; precision highp sampler2DShadow; precision highp sampler3D; precision highp samplerCube; precision highp usampler2D; precision highp isampler2D; precision highp usampler2DArray; precision highp isampler2DArray;\n'


def to_hlsl(stage, s, uni, locs, tmp):
    """GLSL for glslang: explicit places, one block of uniforms. Then HLSL of it."""
    body = '\n'.join(s.rest); block = []; glob = []; init = []; tex = []
    for name, typ, n in uni:
        if typ in SAMPLER:
            if n is not None: raise Bad('arrays of samplers are not supported: ' + name)
            tex.append((name, typ)); continue
        used = re.search(r'(?<![\w.])' + re.escape(name) + r'\b', body)
        if n is None:
            if typ in ('float', 'vec2', 'vec3', 'vec4'): block.append('%s %s;' % (typ, name))
            elif typ in ('int', 'uint', 'bool'):
                block.append('float k_%s;' % name)
                if used: glob.append('%s %s;' % (typ, name)); init.append('%s = %s;' % (name, 'k_%s > .5' % name if typ == 'bool' else '%s(floor(k_%s + .5))' % (typ, name)))
            elif typ in ('ivec2', 'ivec3', 'ivec4'):
                v = 'vec' + typ[-1]; block.append('%s k_%s;' % (v, name))
                if used: glob.append('%s %s;' % (typ, name)); init.append('%s = %s(floor(k_%s + .5));' % (name, typ, name))
            elif typ in ('mat4', 'mat3'):
                k = int(typ[-1]); block.append('vec4 k_%s[%d];' % (name, k)); sw = '.xyz' if k == 3 else ''
                if used: glob.append('%s %s;' % (typ, name)); init.append('%s = %s(%s);' % (name, typ, ', '.join('k_%s[%d]%s' % (name, i, sw) for i in range(k))))
            else: raise Bad('uniform %s %s: type is not supported' % (typ, name))
        else:
            body = re.sub(r'(?<![\w.])' + re.escape(name) + r'\s*\.\s*length\s*\(\s*\)', str(n), body)
            if typ in ('float', 'vec2', 'vec3', 'vec4', 'int'):
                sw = {'float': '.x', 'int': '.x', 'vec2': '.xy', 'vec3': '.xyz', 'vec4': ''}[typ]; block.append('vec4 k_%s[%d];' % (name, n))
                body = index_arrays(body, name, (lambda e, nm=name, sw=sw, t=typ: ('int(floor(k_%s[%s].x + .5))' if t == 'int' else 'k_%s[%s]' + sw) % (nm, e)))
            elif typ == 'mat4':
                block.append('vec4 k_%s[%d];' % (name, n * 4)); body = index_arrays(body, name, lambda e, nm=name: 'mat4(%s)' % ', '.join('k_%s[(%s) * 4 + %d]' % (nm, e, i) for i in range(4)))
            else: raise Bad('uniform %s %s[%d]: type is not supported' % (typ, name, n))
    o = [PRE]
    if block: o.append('layout(std140, binding = 0) uniform K_ { %s };' % ' '.join(block))
    for i, (name, typ) in enumerate(tex): o.append('layout(binding = %d) uniform highp %s %s;' % (i + 1, typ, name))
    if stage == 'vert':
        body = re.sub(r'\bgl_VertexID\b', 'gl_VertexIndex', body); body = re.sub(r'\bgl_InstanceID\b', 'gl_InstanceIndex', body)
        for i, (name, typ, *_) in enumerate(s.ins): o.append('layout(location = %d) in %s %s;' % (i, typ, name))
        for name, typ, flat, cen, _ in s.outs: o.append('layout(location = %d) %s%sout %s %s;' % (locs[name], 'flat ' if flat else '', 'centroid ' if cen else '', typ, name))
    else:
        for name, typ, flat, cen, _ in s.ins: o.append('layout(location = %d) %s%sin %s %s;' % (locs[name], 'flat ' if flat else '', 'centroid ' if cen else '', typ, name))
        for i, (name, typ, _, _, loc) in enumerate(s.outs): o.append('layout(location = %d) out %s %s;' % (loc if loc is not None else i, typ, name))
    if init:
        body, k = re.subn(r'\bvoid\s+main\s*\(\s*(?:void)?\s*\)', 'void k_main()', body)
        if k != 1: raise Bad('no main function')
    o += glob; o.append(body)
    if init: o.append('void main() { %s k_main(); }' % ' '.join(init))
    f = os.path.join(tmp, 'x.' + stage)
    with open(f, 'w') as h: h.write('\n'.join(o))
    tool(['glslangValidator', '-V', f, '-o', f + '.spv'], 'glslang (' + stage + ')')
    return tool(['spirv-cross', '--hlsl', '--shader-model', '50', f + '.spv'], 'spirv-cross (' + stage + ')'), [t[0] for t in tex]


def tidy(h, pre, tex):
    """Takes away the declarations that both stages share and renames everything global so that both stages fit into one text."""
    h = re.sub(r'(?m)[ \t]*//[^\n]*$', '', h)  # spirv-cross explains its own helpers
    if '#' in h: raise Bad('unexpected directive in the HLSL')
    m = re.search(r'cbuffer K_[^{]*\{(.*?)\};\n', h, re.S)
    if m:
        mem = re.findall(r'\b(_\d+_)(' + ID + r')(?:\[\d+\])?\s*:\s*packoffset', m.group(1)); h = h[:m.start()] + h[m.end():]
        for p, name in mem: h = re.sub(r'(?<![\w.])' + p + name + r'\b', name if name.startswith('k_') else 'k_' + name, h)
    for t in tex:  # textures: only those the stage really uses are left in the text
        h = re.sub(r'(?m)^(?:Texture\w+<\w+>|Sampler(?:Comparison)?State)\s+(?:%s|_%s_sampler)\s*:\s*register\([^)]*\);\n' % (t, t), '', h)
    left = re.search(r'(?m)^.*\bregister\(.*$', h)
    if left: raise Bad('declaration not understood: ' + left.group(0))
    parts = split_hlsl(h); names = set(); keep = []
    for kind, name, text in parts:
        if name in ('SPIRV_Cross_Input', 'SPIRV_Cross_Output', 'main'): continue
        names.add(name); keep.append((kind, name, text))
    entry = [p for p in parts if p[1] == 'main'][0][2]; ren = {n: pre + n.lstrip('_') if not n.startswith('spv') else pre + n for n in names}
    clash = {}
    for n, r in ren.items():
        while r in clash: r += '_'
        clash[r] = n; ren[n] = r
    used = set(); tx = {t: 'k_' + t for t in tex}; tx.update({'_%s_sampler' % t: 'samplerk_' + t for t in tex})

    def swap(m):
        w = m.group(0)
        if w in ren: return ren[w]
        if w in tx: used.add(tx[w]); return tx[w]
        return w
    out = []
    for kind, name, text in keep:
        if kind == 'struct':  # member names stay
            a, b = text.index('{'), text.rindex('}'); mem = [re.sub(r'^(\s*(?:nointerpolation\s+|row_major\s+)*)(' + ID + ')', lambda m: m.group(1) + ren.get(m.group(2), m.group(2)), x) for x in text[a + 1:b].split('\n')]
            text = 'struct ' + ren[name] + '\n{' + '\n'.join(mem) + '};'
        else: text = re.sub(r'(?<![\w.])' + ID, swap, text)
        out.append(text)
    t = '\n\n'.join(out) if out else ''
    t = re.sub(r'\batan2\(', 'k_Atan2(', t)
    t = re.sub(r'\b(k_\w+)\.SampleCmp(?:LevelZero)?\(samplerk_\w+, ', r'k_Compare(\1, ', t); t = re.sub(r'\.SampleCmp(?:LevelZero)?\(', '.k_unsupported(', t)
    for n in tex:
        if n in NOMIP: t = level0(t, 'k_' + n)
    for u in list(used):
        if u.startswith('samplerk_') and not re.search(r'\b' + u + r'\b', t): used.discard(u)
    return t, ren, entry, used


def level0(t, name):
    """name.Sample(s, uv) -> name.SampleLevel(s, uv, 0.0f)"""
    pat = re.compile(r'\b' + name + r'\.Sample\('); i = 0
    while True:
        m = pat.search(t, i)
        if not m: return t
        e = close(t, m.end() - 1); t = t[:m.start()] + name + '.SampleLevel(' + t[m.end():e] + ', 0.0f' + t[e:]; i = m.end()


def split_hlsl(h):
    """The global declarations of spirv-cross' HLSL: (kind, name, text)."""
    out = []; i = 0; n = len(h)
    while i < n:
        while i < n and h[i].isspace(): i += 1
        if i >= n: break
        m = re.compile(r'struct\s+(' + ID + r')\s*\{').match(h, i)
        if m: e = h.index(';', close(h, m.end() - 1)); out.append(('struct', m.group(1), h[i:e + 1])); i = e + 1; continue
        m = re.compile(r'(?:static\s+)(?:const\s+)?(?:row_major\s+)?' + ID + r'\s+(' + ID + r')[^;{=]*(=|;)').match(h, i)
        if m:
            e = m.end() - 1; d = 0
            while not (h[e] == ';' and d == 0): d += h[e] in '({'; d -= h[e] in ')}'; e += 1
            out.append(('var', m.group(1), h[i:e + 1])); i = e + 1; continue
        m = re.compile(ID + r'\s+(' + ID + r')\s*\(').match(h, i)
        if m: b = h.index('{', close(h, m.end() - 1)); e = close(h, b); out.append(('func', m.group(1), h[i:e + 1])); i = e + 1; continue
        raise Bad('HLSL not understood at: ' + h[i:i + 200])
    return out


GET = '''
// One vertex input out of a raw buffer. I: first byte, bytes per vertex, format, divisor (0: per vertex); V: what missing components are, or the whole value if there is no buffer.
// Format: components + 8 * (0 float, 1 ubyte 0..1, 2 ubyte, 3 byte -1..1, 4 byte, 5 ushort 0..1, 6 ushort, 7 short -1..1, 8 short).
float4 k_Get(ByteAddressBuffer b, float4 I, float4 V, uint f, uint vid, uint iid)
{
    uint n = f & 7u, k = f >> 3, a = uint(I.x) + uint(I.y) * (I.w > 0.0 ? iid / uint(max(I.w, 1.0)) : vid); float4 r;
    if (k == 0u) r = asfloat(b.Load4(a));
    else if (k <= 4u)
    {
        uint s = (a & 3u) * 8u, w = b.Load(a & ~3u) >> s; if (n > 1u && s > 0u) w |= b.Load((a & ~3u) + 4u) << (32u - s);
        if (k <= 2u) { r = float4(w & 255u, (w >> 8) & 255u, (w >> 16) & 255u, w >> 24); if (k == 1u) r /= 255.0; }
        else { r = float4(int(w << 24) >> 24, int(w << 16) >> 24, int(w << 8) >> 24, int(w) >> 24); if (k == 3u) r = max(r / 127.0, -1.0); }
    }
    else
    {
        uint3 q = b.Load3(a & ~3u); if ((a & 2u) != 0u) q = uint3((q.x >> 16) | (q.y << 16), (q.y >> 16) | (q.z << 16), 0u);
        if (k <= 6u) { r = float4(q.x & 65535u, q.x >> 16, q.y & 65535u, q.y >> 16); if (k == 5u) r /= 65535.0; }
        else { r = float4(int(q.x << 16) >> 16, int(q.x) >> 16, int(q.y << 16) >> 16, int(q.y) >> 16); if (k == 7u) r = max(r / 32767.0, -1.0); }
    }
    return float4(n > 0u ? r.x : 0.0, n > 1u ? r.y : 0.0, n > 2u ? r.z : 0.0, n > 3u ? r.w : 0.0) + V;
}
'''
CMP = '''
// Shadow map: 1 where z <= depth, weighted over four texels like a linear sampler2DShadow. k_Cmp: how this machine's comparison sampler behaves (measured at start).
#ifdef K_YEDEK
float k_Compare(Texture2D<float4> t, float2 uv, float z)
{
    uint w, h; t.GetDimensions(w, h); float2 p = uv * float2(w, h) - 0.5, f = frac(p); int2 i = int2(floor(p)), m = int2(w, h) - 1, a = clamp(i, 0, m), b = clamp(i + 1, 0, m); z = saturate(z);
    float4 c = step(z.xxxx, float4(t.Load(int3(a, 0)).x, t.Load(int3(b.x, a.y, 0)).x, t.Load(int3(a.x, b.y, 0)).x, t.Load(int3(b, 0)).x)); return lerp(lerp(c.x, c.y, f.x), lerp(c.z, c.w, f.x), f.y);
}
#else
SamplerComparisonState k_sampler_linear_clamp_compare; float4 k_Cmp;
float k_Compare(Texture2D<float4> t, float2 uv, float z) { z = saturate(z); return k_Cmp.x + k_Cmp.y * t.SampleCmpLevelZero(k_sampler_linear_clamp_compare, uv, k_Cmp.z > 0.5 ? (z > 0.0 ? asfloat(asuint(z) - 1u) : -1.0) : z); }
#endif
'''


SRGB = '''
// Array textures with colours in sRGB: decoded by the graphics card, by hand only where it does not do that (a project in gamma space).
#ifdef K_YEDEK
float4 k_Renk(float4 c, float on) { float3 l = c.rgb <= 0.04045 ? c.rgb / 12.92 : pow(abs((c.rgb + 0.055) / 1.055), 2.4); return on > 0.5 ? float4(l, c.a) : c; }
#else
#define k_Renk(c, on) (c)
#endif
'''


def wrap_srgb(t, name):
    """k_uA.SampleX(..) -> k_Renk(k_uA.SampleX(..), k_G_uA)"""
    pat = re.compile(r'\bk_' + name + r'\.Sample\w*\('); i = 0
    while True:
        m = pat.search(t, i)
        if not m: return t
        e = close(t, m.end() - 1); t = t[:m.start()] + 'k_Renk(' + t[m.start():e + 1] + ', k_G_' + name + ')' + t[e + 1:]; i = m.end() + 7


def parse_seen(seen, inputs):
    """Known formats: {input: format code} if all draws agree, else nothing for that input."""
    r = {}; bad = set()
    for s in seen or []:
        if isinstance(s, dict): it = [(k, v[0], v[1], bool(v[2])) for k, v in s.get('inputs', {}).items() if v]
        else: it = [(m.group(1), int(m.group(2)), m.group(3), bool(m.group(4))) for m in re.finditer(r'(\w+):\w+:(\d)x([A-Z_]+)(n?) s', s)]
        for name, n, typ, norm in it:
            if typ not in KIND: bad.add(name); continue
            c = n + 8 * (KIND[typ] - (1 if norm and typ != 'FLOAT' else 0))
            if r.setdefault(name, c) != c: bad.add(name)
    if not r and not seen: return None
    return {name: (None if name in bad else r.get(name, SIZE[typ])) for name, typ, *_ in inputs}


def usual(todo):
    """Formats for programs that nobody has seen drawing yet: what every other program uses for an input of that name and type."""
    r = {}
    for _, vs, _, seen in todo.values():
        ins = [(n.strip(), m.group(1)) for m in re.finditer(r'(?m)(?:^|;)\s*in\s+(?:highp\s+|mediump\s+|lowp\s+)?(\w+)\s+([\w\s,]+)(?=;)', vs) for n in m.group(2).split(',')]
        for (n, t), c in ((x, (parse_seen(seen, ins) or {}).get(x[0])) for x in ins if x[1] in SIZE):
            if seen and any(n in (s.get('inputs', {}) if isinstance(s, dict) else s) for s in seen): r.setdefault((n, t), set()).add(c)
    return {k: next(iter(v)) for k, v in r.items() if len(v) == 1 and None not in v}


def convert(vs, fs, seen, tmp, common={}):
    v = analyse(preprocess(vs, 'vert', tmp)); f = analyse(preprocess(fs, 'frag', tmp)); uni = list(v.uni)
    for u in f.uni:
        o = [x for x in uni if x[0] == u[0]]
        if not o: uni.append(u)
        elif o[0] != u: raise Bad('uniform %s differs between the stages' % u[0])
    outs = {o[0]: o for o in v.outs}; locs = {}
    for o in v.outs: locs[o[0]] = len(locs)
    lost = [i for i in f.ins if i[0] not in outs]
    for i in lost: locs[i[0]] = len(locs)
    for i in f.ins:
        if i[0] in outs and outs[i[0]][1] != i[1]: raise Bad('%s has two types' % i[0])
    vh, vt = to_hlsl('vert', v, uni, locs, tmp); fh, ft = to_hlsl('frag', f, uni, locs, tmp)
    vh, vr, ve, vu = tidy(vh, 'v_', vt); fh, fr, fe, fu = tidy(fh, 'f_', ft); used = vu | fu; both = vh + '\n' + fh
    # shared declarations; uniforms that the text never uses are left out
    decl = []; ulist = []; tlist = []
    for name, typ, n in uni:
        if typ in SAMPLER:
            if 'k_' + name not in used: continue
            low = name.lower()
            if any(w in low for w in ('point', 'linear')) and any(w in low for w in ('clamp', 'repeat', 'mirror')): raise Bad('sampler name %s means something special in Unity' % name)
            code, h = SAMPLER[typ]; decl.append('%s k_%s;' % (h, name) + (' SamplerState samplerk_%s;' % name if 'samplerk_' + name in used else '')); tlist.append(name + ':' + code + ('!' if name in NOMIP else '')); continue
        if not re.search(r'(?<![\w.])k_' + re.escape(name) + r'\b', both): continue
        if n is not None: k = n * (4 if typ == 'mat4' else 1); decl.append('float4 k_%s[%d];' % (name, k)); ulist.append('%s:%s:%d' % (name, {'float': '1', 'int': '1', 'vec2': '2', 'vec3': '3', 'vec4': '4', 'mat4': 'm'}[typ], n))
        elif typ in ('mat4', 'mat3'): decl.append('float4 k_%s[%s];' % (name, typ[-1])); ulist.append('%s:%s:0' % (name, 'm' if typ == 'mat4' else 'M'))
        elif typ in ('int', 'uint', 'bool'): decl.append('float k_%s;' % name); ulist.append(name + ':1:0')
        else: k = SIZE[typ]; decl.append('float%s k_%s;' % ('' if k == 1 else k, name)); ulist.append('%s:%d:0' % (name, k))
    arr = [t.split(':')[0] for t in tlist if t.split(':')[1][0] == 'a']
    for n in arr: vh = wrap_srgb(vh, n); fh = wrap_srgb(fh, n); decl.append('float k_G_%s;' % n)
    code = ['float k_On; float k_Ilk;'] + decl
    if 'k_Compare(' in both: code.append(CMP.strip())
    if arr: code.append(SRGB.strip())
    if 'k_Atan2(' in both: code.append('float k_Atan2(float y, float x) { return atan2(y, x == 0.0 && y == 0.0 ? 1.0 : x); }')
    # vertex inputs; the ones the text never reads are left out
    assign = set(re.findall(r'stage_input\.(\w+)', ve)); body = vh; ins = []
    for name, typ, *_ in v.ins:
        g = vr.get(name)
        if name in assign and g and len(re.findall(r'\b' + g + r'\b', body)) > 1: ins.append((name, typ, g))
    base = parse_seen(seen, [(a, b) for a, b, _ in ins]) or {a: common.get((a, b)) for a, b, _ in ins}; fixed = bool(base) and all(base.get(n) for n, _, _ in ins)
    if ins:
        code.append(GET.strip()); code.append('\n'.join('ByteAddressBuffer k_B_%s; float4 k_I_%s, k_V_%s;' % (n, n, n) for n, _, _ in ins))
        gen = '\n'.join('#define k_F_%s uint(k_I_%s.z)' % (n, n) for n, _, _ in ins)
        code.append('#ifdef K_YEDEK\n%s\n#else\n%s\n#endif' % (gen, '\n'.join('#define k_F_%s %du' % (n, base[n]) for n, _, _ in ins)) if fixed else gen)
    st = ['float4 k_pos : SV_Position;']; inter = v.outs + lost
    for name, typ, flat, cen, _ in inter: fl = flat or any(i[0] == name and i[2] for i in f.ins); st.append('%s%s%s %s : TEXCOORD%d;' % ('nointerpolation ' if fl else '', 'centroid ' if cen else '', HL[typ], name, locs[name]))
    code.append('struct k_Mid { %s };' % ' '.join(st)); code.append(vh)
    e = ['k_Mid k_vert(uint k_vid : SV_VertexID, uint k_iid : SV_InstanceID)', '{', '    k_vid += uint(k_Ilk);']
    if 'gl_VertexIndex' in assign: e.append('    %s = int(k_vid);' % vr['gl_VertexIndex'])
    if 'gl_InstanceIndex' in assign: e.append('    %s = int(k_iid);' % vr['gl_InstanceIndex'])
    for name, typ, g in ins: e.append('    %s = %sk_Get(k_B_%s, k_I_%s, k_V_%s, k_F_%s, k_vid, k_iid).%s%s;' % (g, '' if typ[0] in 'fv' else HL[typ] + '(', name, name, name, name, 'xyzw'[:SIZE[typ]], '' if typ[0] in 'fv' else ')'))
    e.append('    %s();' % vr['vert_main']); e.append('    k_Mid o; float4 p = %s; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);' % vr['gl_Position'])
    done = set(re.findall(r'stage_output\.(\w+) =', ve))
    for name, typ, *_ in inter: e.append('    o.%s = %s;' % (name, vr[name] if name in done and name in vr else '(%s)0' % HL[typ]))
    code.append('\n'.join(e + ['    return o;', '}'])); code.append(fh)
    fin = set(re.findall(r'stage_input\.(\w+)', fe)); fout = re.findall(r'stage_output\.(\w+) = (\w+);', fe); loc = {n: (l if l is not None else i) for i, (n, _, _, _, l) in enumerate(f.outs)}; ty = {n: t for n, t, *_ in f.outs}; ty['gl_FragDepth'] = 'float'
    e = []
    if fout: e.append('struct k_Out { %s };' % ' '.join('%s %s : %s;' % (HL[ty[n]], n, 'SV_Depth' if n == 'gl_FragDepth' else 'SV_Target%d' % loc[n]) for n, _ in fout))
    front = 'gl_FrontFacing' in fin; e += ['%s k_frag(k_Mid i%s)' % ('k_Out' if fout else 'void', ', bool k_front : SV_IsFrontFace' if front else ''), '{']
    if 'gl_FragCoord' in fin: e.append('    %s = float4(i.k_pos.xyz, 1.0 / i.k_pos.w);' % fr['gl_FragCoord'])
    if front: e.append('    %s = k_front == (k_On > 0.0);' % fr['gl_FrontFacing'])
    for name, *_ in f.ins:
        if name in fin: e.append('    %s = i.%s;' % (fr[name], name))
    e.append('    %s();' % fr['frag_main'])
    if fout: e.append('    k_Out o; %s return o;' % ' '.join('o.%s = %s;' % (n, fr[n]) for n, _ in fout))
    code.append('\n'.join(e + ['}'])); r = Stage(); r.code = '\n\n'.join(code) + '\n'; unknown = [x for x in fin if x not in ('gl_FragCoord', 'gl_FrontFacing') and x not in [i[0] for i in f.ins]]
    if unknown: raise Bad('built-in values not supported: ' + ', '.join(unknown))
    r.compare = 'k_Compare(' in both; r.keys = ['K_YEDEK'] if (ins and fixed) or r.compare or arr else []; r.flat = any(i[2] for i in inter if any(j[0] == i[0] for j in f.ins)); r.uniforms = ulist; r.textures = tlist
    r.inputs = ['%s:%d:%d' % (n, SIZE[t], base[n] if fixed else 0) for n, t, _ in ins]; r.targets = max([loc[n] + 1 for n, _ in fout if n in loc], default=0); return r


SHADER = '''// Made by a tool out of the game's own shader texts, do not edit. %(note)s
Shader "Hidden/Korada/%(name)s"
{
    Properties
    {
        [HideInInspector] k_Yuz ("", Float) = 0
        [HideInInspector] k_DYaz ("", Float) = 0
        [HideInInspector] k_DBak ("", Float) = 8
        [HideInInspector] k_KR ("", Float) = 1
        [HideInInspector] k_HR ("", Float) = 0
        [HideInInspector] k_KA ("", Float) = 1
        [HideInInspector] k_HA ("", Float) = 0
        [HideInInspector] k_Maske ("", Float) = 15
    }
    SubShader
    {
        Pass
        {
            Cull [k_Yuz]
            ZWrite [k_DYaz]
            ZTest [k_DBak]
            Blend [k_KR] [k_HR], [k_KA] [k_HA]
            ColorMask [k_Maske]

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag
            #pragma warning (disable : 3571)
%(keys)s
%(code)s
            ENDHLSL
        }
    }
    Fallback Off
}
'''


def main():
    a = [x for x in sys.argv[1:]]; hl = None
    if '--hlsl' in a: i = a.index('--hlsl'); hl = a[i + 1]; del a[i:i + 2]; os.makedirs(hl, exist_ok=True)
    keep = '--keep' in a; a = [x for x in a if x != '--keep']
    if len(a) < 2: print(__doc__); return 2
    out = a[-1]; progs = []; os.makedirs(out, exist_ok=True); todo = {}
    for src in a[:-1]: d = json.load(open(src, encoding='utf-8')); progs += (d.get('progs') or d.get('programs')) if isinstance(d, dict) else d
    own = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'el')
    for f in sorted(os.listdir(own)): shutil.copyfile(os.path.join(own, f), os.path.join(out, f))
    for i, p in enumerate(progs):
        if 'SHADER_TYPE' not in p['vs'] and 'gl_Position' not in p['vs']: continue
        k = key(p['vs'], p['fs']); e = todo.setdefault(k, [i, p['vs'], p['fs'], []]); e[3] += p.get('seen') or []
    strip = lambda s: re.sub(r'^\s*#version 300 es[ \t]*\r?\n', '', s); common = usual(todo)

    def one(it):
        k, (i, vs, fs, seen) = it
        with tempfile.TemporaryDirectory() as tmp:
            try: return i, k, convert(strip(vs), strip(fs), seen, tmp, common), None
            except Bad as e: return i, k, None, str(e)
    with cf.ThreadPoolExecutor(3) as ex: res = sorted(ex.map(one, todo.items()), key=lambda x: x[0])
    bad = 0; shaders = {}; lines = []; info = []; known = {}

    def note_text(kind, k, what):
        # texts recorded in a browser begin with two lines that the 3D library puts there; the game in Unity does not have them, so both forms are listed
        for t in (k, re.sub(r'(?m)^#define SHADER_(TYPE|NAME)\b.*\n', '', k)):
            n = fnv(t)
            if known.setdefault(n, t) != t: raise SystemExit('two programs have the same number: change the hash')
            l = '%s|%s|%s' % (kind, n, what)
            if l not in lines: lines.append(l)
    for i, k, r, err in res:
        if err: bad += 1; print('program %d: %s' % (i, err)); why = [l for l in err.split('\n') if 'ERROR' in l]; note_text('X', k, re.sub(r'^ERROR: \S+?:(\d+):', r'\1:', why[0] if why else err.split('\n')[0]).replace('|', '/')[:200]); continue
        ident = fnv(r.code + '|' + '|'.join(r.keys)); name = 'k_' + ident
        if ident not in shaders:
            shaders[ident] = r; defs = re.findall(r'(?m)^#define (\w+) *(.*)$', k.split(SEP)[0]); note = ' '.join((a + ('=' + b if b not in ('', '1') else '')) for a, b in defs if a not in ('SHADER_TYPE', 'SHADER_NAME', 'PI', 'sat') and '(' not in b)
            keys = '\n'.join('            #pragma multi_compile_local _ ' + x for x in r.keys)
            text = SHADER % dict(note=note, name=name, keys=keys, code=r.code)
            with open(os.path.join(out, name + '.shader'), 'w', encoding='utf-8', newline='\n') as h: h.write(re.sub(r'\n{3,}', '\n\n', text))
            if hl:
                with open(os.path.join(hl, name + '.hlsl'), 'w') as h: h.write(r.code)
            info.append('S|%s|%d|%d|%d|%d|%s|%s|%s' % (name, r.flat, r.targets, r.compare, len(r.keys), ','.join(r.inputs), ','.join(r.uniforms), ','.join(r.textures)))
        note_text('P', k, name)
    with open(os.path.join(out, 'dizin.txt'), 'w', encoding='utf-8', newline='\n') as h: h.write('\n'.join(['KORADA GOLGE 1'] + info + lines) + '\n')
    if not keep:
        for f in os.listdir(out):
            m = re.match(r'(k_[0-9a-f]{16})\.shader(\.meta)?$', f)
            if m and m.group(1)[2:] not in shaders: os.remove(os.path.join(out, f))
    print('%d programs -> %d shaders, %d failed' % (len(res), len(shaders), bad)); return 1 if bad else 0


if __name__ == '__main__': sys.exit(main())
