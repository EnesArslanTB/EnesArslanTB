// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_d6cbe83525dc7c76"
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
            #pragma multi_compile_local _ K_YEDEK
float k_On; float k_Ilk;

float4 k_viewMatrix[4];

float4 k_projectionMatrix[4];

float3 k_uCam;

float k_uTime;

float k_uAmp;

float k_uSea;

Texture2D<float4> k_uHm;

float k_uFrame;

float k_uWet;

float3 k_uSunDir;

float3 k_uSunCol;

float4 k_uFogA;

float4 k_uFogB;

float3 k_uFogCol;

Texture2D<float4> k_uShTex;

float4 k_uShMat[16];

float4 k_uShPar[4];

float4 k_uShInf;

Texture2D<float4> k_uTShadow; SamplerState samplerk_uTShadow;

Texture2D<float4> k_uCloudSh; SamplerState samplerk_uCloudSh;

Texture2D<float4> k_uEnv; SamplerState samplerk_uEnv;

Texture2D<float4> k_uIrr; SamplerState samplerk_uIrr;

float4 k_uCloudPar;

float k_uNL;

Texture2D<float4> k_uCol; SamplerState samplerk_uCol;

Texture2D<float4> k_uWvN; SamplerState samplerk_uWvN;

Texture2D<float4> k_uDep; SamplerState samplerk_uDep;

float4 k_uInvVP[4];

float4 k_uVP[4];

float2 k_uRes;

float k_uSsr;

float4 k_uBt[8];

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

ByteAddressBuffer k_B_position; float4 k_I_position, k_V_position;
ByteAddressBuffer k_B_aux; float4 k_I_aux, k_V_aux;

#ifdef K_YEDEK
#define k_F_position uint(k_I_position.z)
#define k_F_aux uint(k_I_aux.z)
#else
#define k_F_position 3u
#define k_F_aux 4u
#endif

struct k_Mid { float4 k_pos : SV_Position; float3 vP : TEXCOORD0; float4 vA : TEXCOORD1; float3 vN : TEXCOORD2; };

static const float4 v_146[5] = { float4(0.90618002414703369140625f, 0.422890007495880126953125f, 0.13659000396728515625f, 0.4199999868869781494140625f), float4(0.622240006923675537109375f, 0.7828199863433837890625f, 0.23271000385284423828125f, 0.23999999463558197021484375f), float4(0.99287998676300048828125f, -0.11914999783039093017578125f, 0.369599997997283935546875f, 0.1500000059604644775390625f), float4(0.301129996776580810546875f, 0.95358002185821533203125f, 0.57120001316070556640625f, 0.0900000035762786865234375f), float4(0.864509999752044677734375f, -0.5026199817657470703125f, 0.86071002483367919921875f, 0.054999999701976776123046875f) };

static const float v_167[5] = { 1.15757000446319580078125f, 1.510920047760009765625f, 1.904139995574951171875f, 2.3671600818634033203125f, 2.9057800769805908203125f };

static float4 v_gl_Position;

static float3 v_position;

static float3 v_vN;

static float4 v_vA;

static float4 v_aux;

static float3 v_vP;

static float4x4 v_projectionMatrix;

static float4x4 v_viewMatrix;

float v_hm(float2 p)
{
    float2 u = clamp(p + 1024.0f.xx, 0.0f.xx, 2046.989990234375f.xx);
    int2 i = int2(u);
    float2 f = u - float2(i);
    float4 h = float4(k_uHm.Load(int3(i, 0)).x, k_uHm.Load(int3(i + int2(1, 0), 0)).x, k_uHm.Load(int3(i + int2(0, 1), 0)).x, k_uHm.Load(int3(i + int2(1, 1), 0)).x);
    float2 a = lerp(h.xz, h.yw, f.x.xx);
    return lerp(a.x, a.y, f.y);
}

float3 v_wave(float2 p, float amp, inout float3 N)
{
    float3 d = 0.0f.xxx;
    float2 g = 0.0f.xx;
    float j = 0.0f;
    for (int i = 0; i < 5; i++)
    {
        float4 w = v_146[i];
        float f = (dot(w.xy, p) * w.z) - (v_167[i] * k_uTime);
        float a = w.w * amp;
        float s = sin(f);
        float c = cos(f);
        d += float3(((w.x * a) * c) * (-0.800000011920928955078125f), a * s, ((w.y * a) * c) * (-0.800000011920928955078125f));
        g += (((w.xy * w.z) * a) * c);
        j += ((w.z * a) * s);
    }
    N = normalize(float3(-g.x, 1.0f - (0.60000002384185791015625f * j), -g.y));
    return d;
}

void v_k_main()
{
    float3 p = v_position;
    v_vN = float3(0.0f, 1.0f, 0.0f);
    v_vA = v_aux;
    if (k_uSea > 0.5f)
    {
        float3 _292 = p;
        float2 _294 = _292.xz + (floor(k_uCam.xz / 2.0f.xx) * 2.0f);
        p.x = _294.x;
        p.z = _294.y;
        float2 a = abs(p.xz);
        float _311;
        if (max(a.x, a.y) < 1020.0f)
        {
            float2 param = p.xz;
            _311 = max(0.0f, -v_hm(param));
        }
        else
        {
            _311 = 60.0f;
        }
        float dep = _311;
        float k = (smoothstep(0.0f, 7.0f, dep) * 0.87999999523162841796875f) + (0.119999997317790985107421875f * smoothstep(0.0f, 0.800000011920928955078125f, dep));
        float far = smoothstep(900.0f, 250.0f, distance(p.xz, k_uCam.xz));
        float2 param_1 = p.xz;
        float param_2 = (k_uAmp * k) * far;
        float3 param_3;
        float3 _359 = v_wave(param_1, param_2, param_3);
        float3 n = param_3;
        float3 d = _359;
        p += d;
        v_vN = n;
        v_vA = float4(dep, d.y, k, 0.0f);
    }
    v_vP = p;
    v_gl_Position = mul(float4(p, 1.0f), mul(v_viewMatrix, v_projectionMatrix));
}

void v_vert_main()
{
    v_viewMatrix = float4x4(float4(k_viewMatrix[0]), float4(k_viewMatrix[1]), float4(k_viewMatrix[2]), float4(k_viewMatrix[3]));
    v_projectionMatrix = float4x4(float4(k_projectionMatrix[0]), float4(k_projectionMatrix[1]), float4(k_projectionMatrix[2]), float4(k_projectionMatrix[3]));
    v_k_main();
}

k_Mid k_vert(uint k_vid : SV_VertexID, uint k_iid : SV_InstanceID)
{
    k_vid += uint(k_Ilk);
    v_position = k_Get(k_B_position, k_I_position, k_V_position, k_F_position, k_vid, k_iid).xyz;
    v_aux = k_Get(k_B_aux, k_I_aux, k_V_aux, k_F_aux, k_vid, k_iid).xyzw;
    v_vert_main();
    k_Mid o; float4 p = v_gl_Position; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);
    o.vP = v_vP;
    o.vA = v_vA;
    o.vN = v_vN;
    return o;
}

static float4 f_gl_FragCoord;

static bool f_gl_FrontFacing;

static float3 f_vP;

static float4 f_vA;

static float3 f_vN;

static float4 f_o;

static float4x4 f_uInvVP;

static float4x4 f_uVP;

static int f_uNL;

float3 f_h32(float2 p)
{
    float3 q = frac(p.xyx * float3(0.103100001811981201171875f, 0.10300000011920928955078125f, 0.097300000488758087158203125f));
    q += dot(q, q.yxz + 33.3300018310546875f.xxx).xxx;
    return frac((q.xxy + q.yzz) * q.zyx);
}

float3 f_wp(float2 u, float d)
{
    float4 p = mul(float4((u * 2.0f) - 1.0f.xx, (d * 2.0f) - 1.0f, 1.0f), f_uInvVP);
    return p.xyz / p.w.xxx;
}

float2 f_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _242;
    if (n.y >= 0.0f)
    {
        _242 = n.xz;
    }
    else
    {
        _242 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o_1 = _242;
    return (o_1 * 0.5f) + 0.5f.xx;
}

float3 f_envMap(float3 r, float rough)
{
    float l = (rough * (1.7000000476837158203125f - (0.699999988079071044921875f * rough))) * 6.0f;
    float3 param = r;
    float2 _676 = f_octE(param);
    return k_uEnv.SampleLevel(samplerk_uEnv, _676, l).xyz;
}

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

float f_shTap(float3 c, int i)
{
    float4 a = k_uShPar[i];
    float3 _322 = float3(a.xy + (c.xy * a.z), c.z);
    return k_Compare(k_uShTex, _322.xy, _322.z);
}

float f_shadowCsm(float3 P, float3 N, float vd)
{
    float2 param = f_gl_FragCoord.xy + (k_uFrame * 5.588237762451171875f).xx;
    float r = f_ign(param) * 6.283100128173828125f;
    float2 rt = float2(cos(r), sin(r));
    float _471;
    for (int i = 0; i < 3; i++)
    {
        if (float(i) >= k_uShInf.x)
        {
            break;
        }
        float4 a = k_uShPar[i];
        float3 Q = P + ((N * a.w) * 1.7999999523162841796875f);
        float3 c = mul(float4(Q, 1.0f), float4x4(float4(k_uShMat[(i * 4) + 0]), float4(k_uShMat[(i * 4) + 1]), float4(k_uShMat[(i * 4) + 2]), float4(k_uShMat[(i * 4) + 3]))).xyz;
        float2 e = abs(c.xy - 0.5f.xx);
        bool _446 = max(e.x, e.y) < 0.48500001430511474609375f;
        bool _452;
        if (_446)
        {
            _452 = c.z < 1.0f;
        }
        else
        {
            _452 = _446;
        }
        if (_452)
        {
            c.z -= (0.00039999998989515006542205810546875f + (0.000600000028498470783233642578125f * float(i)));
            float s = 0.0f;
            if (i == 0)
            {
                _471 = 1.7000000476837158203125f;
            }
            else
            {
                _471 = (i == 1) ? 1.25f : 1.0f;
            }
            float w = k_uShInf.y * _471;
            float2 d = rt * w;
            float2 n = float2(-d.y, d.x);
            float3 param_1 = c + float3(d * 0.3499999940395355224609375f, 0.0f);
            int param_2 = i;
            float3 param_3 = c - float3(d * 0.550000011920928955078125f, 0.0f);
            int param_4 = i;
            float3 param_5 = c + float3(n * 0.800000011920928955078125f, 0.0f);
            int param_6 = i;
            float3 param_7 = c - float3(n, 0.0f);
            int param_8 = i;
            float3 param_9 = c + float3((d + n) * 0.949999988079071044921875f, 0.0f);
            int param_10 = i;
            s += ((((f_shTap(param_1, param_2) + f_shTap(param_3, param_4)) + f_shTap(param_5, param_6)) + f_shTap(param_7, param_8)) + f_shTap(param_9, param_10));
            return s * 0.20000000298023223876953125f;
        }
    }
    return 1.0f;
}

float f_farShadow(float3 P)
{
    float2 u = (P.xz + 1024.0f.xx) / 2048.0f.xx;
    float4 t = k_uTShadow.SampleLevel(samplerk_uTShadow, u, 0.0f);
    float s = 1.0f;
    float2 _588 = abs(u - 0.5f.xx);
    if (all(bool2(_588.x < 0.4979999959468841552734375f.xx.x, _588.y < 0.4979999959468841552734375f.xx.y)))
    {
        s = clamp(((P.y - t.x) * t.y) + 0.5f, 0.0f, 1.0f);
    }
    float2 q = P.xz - ((k_uSunDir.xz / max(k_uSunDir.y, 0.119999997317790985107421875f).xx) * (P.y - 900.0f));
    float c = k_uCloudSh.SampleLevel(samplerk_uCloudSh, (q / k_uCloudPar.x.xx) + k_uCloudPar.yz, 0.0f).x;
    return s * lerp(1.0f, c, k_uCloudPar.w);
}

float3 f_irrad(float3 n)
{
    float3 param = n;
    float2 _653 = f_octE(param);
    return k_uIrr.SampleLevel(samplerk_uIrr, (_653 * 0.875f) + 0.0625f.xx, 0.0f).xyz;
}

float3 f_ggx(float3 N, float3 V, float3 L, float a2, float3 F0, inout float nl)
{
    nl = clamp(dot(N, L), 0.0f, 1.0f);
    float3 H = normalize(V + L);
    float nh = clamp(dot(N, H), 0.0f, 1.0f);
    float lh = clamp(dot(L, H), 0.0f, 1.0f);
    float nv = clamp(dot(N, V), 0.0f, 1.0f) + 0.0199999995529651641845703125f;
    float d = ((nh * nh) * (a2 - 1.0f)) + 1.0f;
    float D = a2 / ((3.1415927410125732421875f * d) * d);
    float k = (a2 + 0.0199999995529651641845703125f) * 0.5f;
    float G = 0.25f / (((nl * (1.0f - k)) + k) * ((nv * (1.0f - k)) + k));
    float3 Fg = max((1.0f - sqrt(sqrt(a2))).xxx, F0);
    return (F0 + ((Fg - F0) * pow(1.0f - lh, 5.0f))) * min(D * G, 60.0f);
}

float f_h12(float2 p)
{
    float3 q = frac(p.xyx * 0.103100001811981201171875f);
    q += dot(q, q.yzx + 33.3300018310546875f.xxx).xxx;
    return frac((q.x + q.y) * q.z);
}

float f_vnoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = (f * f) * (3.0f.xx - (f * 2.0f));
    float2 param = i;
    float2 param_1 = i + float2(1.0f, 0.0f);
    float2 param_2 = i + float2(0.0f, 1.0f);
    float2 param_3 = i + 1.0f.xx;
    return lerp(lerp(f_h12(param), f_h12(param_1), f.x), lerp(f_h12(param_2), f_h12(param_3), f.x), f.y);
}

float f_fbm(inout float2 p)
{
    float s = 0.0f;
    float a = 0.5f;
    for (int i = 0; i < 4; i++)
    {
        float2 param = p;
        s += (a * f_vnoise(param));
        p = (p * 2.0299999713897705078125f) + float2(17.1000003814697265625f, -9.69999980926513671875f);
        a *= 0.5f;
    }
    return s;
}

float3 f_fogApply(float3 col, float3 P, inout float T)
{
    float3 v = P - k_uCam;
    float d = length(v);
    v /= max(d, 0.001000000047497451305389404296875f).xxx;
    d *= (d / (d + 110.0f));
    float k = max(abs(v.y), 0.00200000009499490261077880859375f) * sign(v.y + 9.9999999747524270787835121154785e-07f);
    float h0 = max(k_uCam.y, 0.0f) * k_uFogA.y;
    float od = ((k_uFogA.x * exp(-h0)) * (1.0f - exp(-min((k * k_uFogA.y) * d, 40.0f)))) / (k * k_uFogA.y);
    od = clamp(od, 0.0f, 40.0f) + (k_uFogB.x * d);
    T = exp(-od);
    float3 param = normalize(float3(v.x, max(v.y, 0.02999999932944774627685546875f) + 0.0500000007450580596923828125f, v.z));
    float2 _773 = f_octE(param);
    float3 in_ = k_uEnv.SampleLevel(samplerk_uEnv, _773, 3.5f).xyz * k_uFogB.y;
    float g = max(dot(v, k_uSunDir), 0.0f);
    in_ += ((k_uSunCol * k_uFogA.z) * ((pow(g, 8.0f) * 0.3499999940395355224609375f) + (pow(g, 48.0f) * 0.60000002384185791015625f)));
    in_ = lerp(in_, k_uFogCol, k_uFogB.z.xxx);
    return (col * T) + (in_ * (1.0f - T));
}

void f_k_main()
{
    for (int i = 0; i < 2; i++)
    {
        float4 l = mul(float4(f_vP, 1.0f), float4x4(float4(k_uBt[(i * 4) + 0]), float4(k_uBt[(i * 4) + 1]), float4(k_uBt[(i * 4) + 2]), float4(k_uBt[(i * 4) + 3])));
        bool _995 = l.w < 0.5f;
        bool _1004;
        if (!_995)
        {
            _1004 = abs(l.z) > 2.2000000476837158203125f;
        }
        else
        {
            _1004 = _995;
        }
        bool _1011;
        if (!_1004)
        {
            _1011 = l.y > 0.949999988079071044921875f;
        }
        else
        {
            _1011 = _1004;
        }
        bool _1019;
        if (!_1011)
        {
            _1019 = l.y < (-0.20000000298023223876953125f);
        }
        else
        {
            _1019 = _1011;
        }
        if (_1019)
        {
            continue;
        }
        float v = 0.60000002384185791015625f;
        float u = 0.0f;
        for (int j = 0; j < 3; j++)
        {
            u = l.z / (2.2000000476837158203125f * (1.0f - ((0.100000001490116119384765625f * (1.0f - v)) * ((l.z > 0.0f) ? 1.0f : 0.300000011920928955078125f))));
            float y = max((l.y - ((pow(abs(u), 2.400000095367431640625f) * 0.285600006580352783203125f) * (0.4000000059604644775390625f + (0.60000002384185791015625f * v)))) / 0.680000007152557373046875f, 0.0f);
            v = min(((-0.180000007152557373046875f) + sqrt(0.0324000008404254913330078125f + (3.2799999713897705078125f * y))) / 1.63999998569488525390625f, 1.0f);
        }
        bool _1081 = v > 0.00999999977648258209228515625f;
        bool _1106;
        if (_1081)
        {
            _1106 = abs(l.x) < ((0.74500000476837158203125f * (1.0f - pow(abs(u) * ((u > 0.0f) ? 1.0f : 0.800000011920928955078125f), 2.599999904632568359375f))) * pow(sin(v * 1.57079994678497314453125f), 0.62000000476837158203125f));
        }
        else
        {
            _1106 = _1081;
        }
        if (_1106)
        {
            discard;
        }
    }
    float2 sc = f_gl_FragCoord.xy / k_uRes;
    float3 V = normalize(k_uCam - f_vP);
    float vd = distance(k_uCam, f_vP);
    bool _1139 = k_uCam.y < (f_vP.y - 0.0199999995529651641845703125f);
    bool _1146;
    if (_1139)
    {
        _1146 = !f_gl_FrontFacing;
    }
    else
    {
        _1146 = _1139;
    }
    bool und = _1146;
    float2 q = f_vP.xz;
    float2 _1155;
    if (k_uSea > 0.5f)
    {
        _1155 = 0.0f.xx;
    }
    else
    {
        _1155 = f_vA.xy;
    }
    float2 fl = _1155;
    float2 a1;
    float2 a2;
    float2 a3;
    if (k_uSea > 0.5f)
    {
        a1 = k_uWvN.Sample(samplerk_uWvN, (q * 0.0309999994933605194091796875f) + (float2(0.010999999940395355224609375f, 0.007000000216066837310791015625f) * k_uTime)).xy;
        a2 = k_uWvN.Sample(samplerk_uWvN, (q * 0.082999996840953826904296875f) - (float2(0.01400000043213367462158203125f, -0.0170000009238719940185546875f) * k_uTime)).xy;
        a3 = k_uWvN.Sample(samplerk_uWvN, (q * 0.310000002384185791015625f) + (float2(0.0500000007450580596923828125f, 0.02999999932944774627685546875f) * k_uTime)).xy;
    }
    else
    {
        float sp = length(fl);
        float t0 = frac(k_uTime * 0.449999988079071044921875f);
        float t1 = frac((k_uTime * 0.449999988079071044921875f) + 0.5f);
        float2 f = fl * 1.60000002384185791015625f;
        float2 k0 = k_uWvN.Sample(samplerk_uWvN, (q - (f * t0)) * 0.23000000417232513427734375f).xy;
        float2 k1 = k_uWvN.Sample(samplerk_uWvN, ((q - (f * t1)) * 0.23000000417232513427734375f) + 0.37000000476837158203125f.xx).xy;
        a1 = lerp(k0, k1, abs((t0 * 2.0f) - 1.0f).xx);
        a2 = k_uWvN.Sample(samplerk_uWvN, (q * 0.071000002324581146240234375f) + (k_uTime * 0.008000000379979610443115234375f).xx).xy;
        a3 = lerp(k_uWvN.Sample(samplerk_uWvN, (q - (f * t0)) * 0.709999978542327880859375f).xy, k_uWvN.Sample(samplerk_uWvN, ((q - (f * t1)) * 0.709999978542327880859375f) + 0.20999999344348907470703125f.xx).xy, abs((t0 * 2.0f) - 1.0f).xx);
    }
    float2 dn = (((a1 - 0.5f.xx) * 1.10000002384185791015625f) + ((a2 - 0.5f.xx) * 0.89999997615814208984375f)) + (((a3 - 0.5f.xx) * 0.550000011920928955078125f) * exp((-vd) * 0.01200000010430812835693359375f));
    float _1329;
    if (k_uSea > 0.5f)
    {
        _1329 = lerp(0.3499999940395355224609375f, 1.0f, clamp(k_uAmp, 0.0f, 1.0f)) * lerp(0.550000011920928955078125f, 1.0f, f_vA.z);
    }
    else
    {
        _1329 = 0.3499999940395355224609375f + (length(fl) * 0.699999988079071044921875f);
    }
    float ch = _1329;
    dn *= ch;
    if (k_uWet > 0.0500000007450580596923828125f)
    {
        float2 c = q * 3.0f;
        float2 i_1 = floor(c);
        float2 param = i_1;
        float3 r = f_h32(param);
        float t = frac((k_uTime * 1.2999999523162841796875f) + r.z);
        float2 e = ((c - i_1) - 0.5f.xx) - ((r.xy - 0.5f.xx) * 0.5f);
        float l_1 = length(e);
        dn += (((((((e / (l_1 + 0.00999999977648258209228515625f).xx) * sin((l_1 - (t * 0.5f)) * 42.0f)) * smoothstep(0.0900000035762786865234375f, 0.0f, abs(l_1 - (t * 0.5f)))) * (1.0f - t)) * k_uWet) * 0.89999997615814208984375f) * exp((-vd) * 0.0599999986588954925537109375f));
    }
    float3 N = normalize(float3(f_vN.x + dn.x, f_vN.y, f_vN.z + dn.y));
    if (und)
    {
        N = -N;
    }
    float d0 = k_uDep.SampleLevel(samplerk_uDep, sc, 0.0f).x;
    float2 param_1 = sc;
    float param_2 = d0;
    float3 S0 = f_wp(param_1, param_2);
    float th = distance(S0, k_uCam) - vd;
    float2 rf = ((N.xz * lerp(0.0500000007450580596923828125f, 0.01200000010430812835693359375f, clamp(vd / 60.0f, 0.0f, 1.0f))) * clamp(th * 0.60000002384185791015625f, 0.0f, 1.0f)) * (und ? (-1.0f) : 1.0f);
    float2 u2 = clamp(sc + rf, 0.001000000047497451305389404296875f.xx, 0.999000012874603271484375f.xx);
    float d1 = k_uDep.SampleLevel(samplerk_uDep, u2, 0.0f).x;
    if (d1 < f_gl_FragCoord.z)
    {
        u2 = sc;
        d1 = d0;
    }
    float2 param_3 = u2;
    float param_4 = d1;
    float3 S = f_wp(param_3, param_4);
    float dist = max(distance(S, k_uCam) - vd, 0.0f);
    float3 bg = k_uCol.SampleLevel(samplerk_uCol, u2, 0.0f).xyz;
    float nv = clamp(dot(N, V), 0.0f, 1.0f);
    float F = 0.0199999995529651641845703125f + (0.980000019073486328125f * pow(1.0f - nv, 5.0f));
    float3 R = reflect(-V, N);
    R.y = abs(R.y) + 0.00999999977648258209228515625f;
    float rg = lerp(0.0599999986588954925537109375f, 0.2199999988079071044921875f, clamp(vd / 500.0f, 0.0f, 1.0f));
    float3 param_5 = normalize(R);
    float param_6 = rg;
    float3 rc = f_envMap(param_5, param_6);
    if (((k_uSsr > 0.5f) && (!und)) && (vd < 260.0f))
    {
        float3 p = f_vP + (N * 0.0500000007450580596923828125f);
        float st = 0.3499999940395355224609375f + (vd * 0.01200000010430812835693359375f);
        float2 param_7 = f_gl_FragCoord.xy + (k_uFrame * 5.587999820709228515625f).xx;
        float j_1 = f_ign(param_7);
        p += ((R * st) * j_1);
        for (int i_2 = 0; i_2 < 22; i_2++)
        {
            p += (R * st);
            st *= 1.17999994754791259765625f;
            float4 c_1 = mul(float4(p, 1.0f), f_uVP);
            float2 u_1 = ((c_1.xy / c_1.w.xx) * 0.5f) + 0.5f.xx;
            bool _1634 = any(bool2(u_1.x < 0.0f.xx.x, u_1.y < 0.0f.xx.y));
            bool _1641;
            if (!_1634)
            {
                _1641 = any(bool2(u_1.x > 1.0f.xx.x, u_1.y > 1.0f.xx.y));
            }
            else
            {
                _1641 = _1634;
            }
            bool _1648;
            if (!_1641)
            {
                _1648 = c_1.w < 0.0f;
            }
            else
            {
                _1648 = _1641;
            }
            if (_1648)
            {
                break;
            }
            float z = ((c_1.z / c_1.w) * 0.5f) + 0.5f;
            float zs = k_uDep.SampleLevel(samplerk_uDep, u_1, 0.0f).x;
            if ((zs < z) && (zs > 0.0500000007450580596923828125f))
            {
                float2 param_8 = u_1;
                float param_9 = zs;
                float3 h = f_wp(param_8, param_9);
                if (distance(h, p) < ((st * 2.2000000476837158203125f) + 0.300000011920928955078125f))
                {
                    float2 e_1 = smoothstep(0.0f.xx, 0.119999997317790985107421875f.xx, u_1) * smoothstep(0.0f.xx, 0.119999997317790985107421875f.xx, 1.0f.xx - u_1);
                    rc = lerp(rc, min(k_uCol.SampleLevel(samplerk_uCol, u_1, 0.0f).xyz, 30.0f.xxx), (e_1.x * e_1.y).xxx);
                }
                break;
            }
        }
    }
    float3 param_10 = f_vP;
    float3 param_11 = float3(0.0f, 1.0f, 0.0f);
    float param_12 = vd;
    float3 param_13 = f_vP;
    float sh = min(f_shadowCsm(param_10, param_11, param_12), f_farShadow(param_13));
    bool3 _1739 = (k_uSea > 0.5f).xxx;
    float3 wcol = float3(_1739.x ? float3(0.01200000010430812835693359375f, 0.06599999964237213134765625f, 0.07400000095367431640625f).x : float3(0.02199999988079071044921875f, 0.05200000107288360595703125f, 0.0419999994337558746337890625f).x, _1739.y ? float3(0.01200000010430812835693359375f, 0.06599999964237213134765625f, 0.07400000095367431640625f).y : float3(0.02199999988079071044921875f, 0.05200000107288360595703125f, 0.0419999994337558746337890625f).y, _1739.z ? float3(0.01200000010430812835693359375f, 0.06599999964237213134765625f, 0.07400000095367431640625f).z : float3(0.02199999988079071044921875f, 0.05200000107288360595703125f, 0.0419999994337558746337890625f).z);
    bool3 _1751 = (k_uSea > 0.5f).xxx;
    float3 ab = float3(_1751.x ? float3(0.4199999868869781494140625f, 0.085000000894069671630859375f, 0.061999998986721038818359375f).x : float3(0.550000011920928955078125f, 0.20000000298023223876953125f, 0.189999997615814208984375f).x, _1751.y ? float3(0.4199999868869781494140625f, 0.085000000894069671630859375f, 0.061999998986721038818359375f).y : float3(0.550000011920928955078125f, 0.20000000298023223876953125f, 0.189999997615814208984375f).y, _1751.z ? float3(0.4199999868869781494140625f, 0.085000000894069671630859375f, 0.061999998986721038818359375f).z : float3(0.550000011920928955078125f, 0.20000000298023223876953125f, 0.189999997615814208984375f).z);
    float3 param_14 = float3(0.0f, 1.0f, 0.0f);
    float3 lit_ = f_irrad(param_14) + (((k_uSunCol * max(k_uSunDir.y, 0.0f)) * sh) * 0.550000011920928955078125f);
    float3 tr = exp((-ab) * dist);
    float _1776;
    if (k_uSea > 0.5f)
    {
        _1776 = clamp((f_vA.y * 0.89999997615814208984375f) + 0.1500000059604644775390625f, 0.0f, 1.0f) * clamp((dot(-V, normalize(k_uSunDir * float3(1.0f, 0.20000000298023223876953125f, 1.0f))) * 0.5f) + 0.5f, 0.0f, 1.0f);
    }
    else
    {
        _1776 = 0.0f;
    }
    float cs = _1776;
    float3 body = ((bg * tr) + (((wcol * lit_) * (1.0f.xxx - tr)) * 1.35000002384185791015625f)) + ((((float3(0.0199999995529651641845703125f, 0.1599999964237213134765625f, 0.12999999523162841796875f) * k_uSunCol) * sh) * cs) * 0.070000000298023223876953125f);
    float3 col;
    if (und)
    {
        float cr = smoothstep(0.62000000476837158203125f, 0.7200000286102294921875f, nv);
        col = lerp((wcol * lit_) * 1.60000002384185791015625f, bg, (cr * 0.85000002384185791015625f).xxx);
        float3 param_15 = float3(0.0f, 1.0f, 0.0f);
        col = lerp(col, wcol * (f_irrad(param_15) + ((k_uSunCol * max(k_uSunDir.y, 0.0f)) * 0.550000011920928955078125f)), (1.0f - exp((-vd) * 0.070000000298023223876953125f)).xxx);
        f_o = float4(col, 1.0f);
        return;
    }
    float3 param_16 = N;
    float3 param_17 = V;
    float3 param_18 = k_uSunDir;
    float param_19 = 0.0010999999940395355224609375f + (0.0040000001899898052215576171875f * clamp(vd / 300.0f, 0.0f, 1.0f));
    float3 param_20 = 0.0199999995529651641845703125f.xxx;
    float param_21;
    float3 _1893 = f_ggx(param_16, param_17, param_18, param_19, param_20, param_21);
    float nl = param_21;
    float3 sp_1 = ((_1893 * nl) * k_uSunCol) * sh;
    col = lerp(body, rc, F.xxx) + min(sp_1, 90.0f.xxx);
    float fm = 0.0f;
    float2 fq = q + (dn * 1.39999997615814208984375f);
    float2 param_22 = (fq * 1.7000000476837158203125f) + (k_uTime * 0.119999997317790985107421875f).xx;
    float2 param_23 = (fq * 4.30000019073486328125f) - (k_uTime * 0.20000000298023223876953125f).xx;
    float2 param_24 = fq * 11.0f;
    float ft = ((f_vnoise(param_22) * 0.5f) + (f_vnoise(param_23) * 0.319999992847442626953125f)) + (f_vnoise(param_24) * 0.180000007152557373046875f);
    float vdp = max(f_vP.y - S0.y, 0.0f);
    float hl = 0.0f;
    for (int i_3 = 0; i_3 < 2; i_3++)
    {
        float4 b = mul(float4(S0, 1.0f), float4x4(float4(k_uBt[(i_3 * 4) + 0]), float4(k_uBt[(i_3 * 4) + 1]), float4(k_uBt[(i_3 * 4) + 2]), float4(k_uBt[(i_3 * 4) + 3])));
        bool _2017 = b.w > 0.5f;
        bool _2024;
        if (_2017)
        {
            _2024 = abs(b.x) < 0.89999997615814208984375f;
        }
        else
        {
            _2024 = _2017;
        }
        bool _2032;
        if (_2024)
        {
            _2032 = abs(b.z) < 2.349999904632568359375f;
        }
        else
        {
            _2032 = _2024;
        }
        bool _2039;
        if (_2032)
        {
            _2039 = b.y > (-0.119999997317790985107421875f);
        }
        else
        {
            _2039 = _2032;
        }
        bool _2045;
        if (_2039)
        {
            _2045 = b.y < 1.0f;
        }
        else
        {
            _2045 = _2039;
        }
        if (_2045)
        {
            hl = 1.0f;
        }
    }
    float vf = vdp + (hl * 9.0f);
    if (k_uSea > 0.5f)
    {
        float ed = smoothstep(0.62000000476837158203125f, 0.0f, vf);
        float2 param_25 = q * 0.12999999523162841796875f;
        float _2077 = f_fbm(param_25);
        float ln = 0.5f + (0.5f * sin(((f_vA.x * 5.19999980926513671875f) - (k_uTime * 1.14999997615814208984375f)) + (_2077 * 7.0f)));
        float2 param_26 = (fq * 0.85000002384185791015625f) + (k_uTime * 0.0599999986588954925537109375f).xx;
        float l1 = abs(f_vnoise(param_26) - 0.5f) * 2.0f;
        float2 param_27 = (fq * 2.099999904632568359375f) - (k_uTime * 0.0900000035762786865234375f).xx;
        float l2 = abs(f_vnoise(param_27) - 0.5f) * 2.0f;
        float2 param_28 = (fq * 5.30000019073486328125f) + (k_uTime * 0.12999999523162841796875f).xx;
        float l3 = abs(f_vnoise(param_28) - 0.5f) * 2.0f;
        float lace = 1.0f - smoothstep(0.02999999932944774627685546875f, 0.4600000083446502685546875f, (min(l1, l2 * 1.14999997615814208984375f) + (l3 * 0.2199999988079071044921875f)) - 0.100000001490116119384765625f);
        fm = max(max((ed * lace) * smoothstep(0.0f, 0.3499999940395355224609375f, ed), (smoothstep(0.20000000298023223876953125f, 0.0199999995529651641845703125f, vf) * smoothstep(0.300000011920928955078125f, 0.62000000476837158203125f, ft + 0.119999997317790985107421875f)) * 0.85000002384185791015625f), (((smoothstep(3.400000095367431640625f, 0.300000011920928955078125f, f_vA.x) * ln) * ln) * lace) * 0.75f);
        fm = max(fm, ((smoothstep(0.300000011920928955078125f, 0.62000000476837158203125f, (f_vA.y / max(k_uAmp, 0.20000000298023223876953125f)) * 0.800000011920928955078125f) * smoothstep(0.550000011920928955078125f, 0.85000002384185791015625f, ft + (f_vA.y * 0.2199999988079071044921875f))) * clamp(k_uAmp - 0.449999988079071044921875f, 0.0f, 1.0f)) * 1.39999997615814208984375f);
    }
    else
    {
        fm = (smoothstep(0.2199999988079071044921875f, 0.0f, vf) * smoothstep(0.3499999940395355224609375f, 0.699999988079071044921875f, ft)) * (0.25f + length(fl));
        fm = max(fm, clamp(length(fl) - 0.75f, 0.0f, 1.0f) * smoothstep(0.4199999868869781494140625f, 0.699999988079071044921875f, ft));
    }
    fm = max(fm, ((hl * smoothstep(0.085000000894069671630859375f, 0.0f, vdp)) * smoothstep(0.25f, 0.60000002384185791015625f, ft)) * 0.699999988079071044921875f);
    float3 param_29 = float3(0.0f, 1.0f, 0.0f);
    float3 fc = float3(0.819999992847442626953125f, 0.87999999523162841796875f, 0.87999999523162841796875f) * ((f_irrad(param_29) * 1.0f) + (((k_uSunCol * max(k_uSunDir.y, 0.0f)) * sh) * 0.310000002384185791015625f));
    col = lerp(col, fc, clamp(fm, 0.0f, 1.0f).xxx);
    float3 param_30 = col;
    float3 param_31 = f_vP;
    float param_32;
    float3 _2246 = f_fogApply(param_30, param_31, param_32);
    float T = param_32;
    col = _2246;
    float _2252;
    if (k_uSea > 0.5f)
    {
        _2252 = 1.0f;
    }
    else
    {
        _2252 = clamp(f_vA.w + smoothstep(0.0f, 0.100000001490116119384765625f, vdp), 0.0f, 1.0f);
    }
    float ea = _2252;
    col = lerp(k_uCol.SampleLevel(samplerk_uCol, sc, 0.0f).xyz, col, (lerp(clamp(vdp * 9.0f, 0.0f, 1.0f), 1.0f, step(0.5f, k_uSea) * clamp((vdp * 14.0f) + 0.0f, 0.0f, 1.0f)) * ea).xxx);
    f_o = float4(col, 1.0f);
}

void f_frag_main()
{
    f_uNL = int(floor(k_uNL + 0.5f));
    f_uInvVP = float4x4(float4(k_uInvVP[0]), float4(k_uInvVP[1]), float4(k_uInvVP[2]), float4(k_uInvVP[3]));
    f_uVP = float4x4(float4(k_uVP[0]), float4(k_uVP[1]), float4(k_uVP[2]), float4(k_uVP[3]));
    f_k_main();
}

struct k_Out { float4 o : SV_Target0; };
k_Out k_frag(k_Mid i, bool k_front : SV_IsFrontFace)
{
    f_gl_FragCoord = float4(i.k_pos.xyz, 1.0 / i.k_pos.w);
    f_gl_FrontFacing = k_front == (k_On > 0.0);
    f_vP = i.vP;
    f_vA = i.vA;
    f_vN = i.vN;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
