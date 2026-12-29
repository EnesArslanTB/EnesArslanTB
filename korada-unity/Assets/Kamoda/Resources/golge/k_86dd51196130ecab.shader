// Made by a tool out of the game's own shader texts, do not edit. VERT RNDA=.37 RNDB=.61 LIFT=.35
Shader "Hidden/Korada/k_86dd51196130ecab"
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

float4 k_uTread[4];

float4 k_uLodI;

Texture2DArray<float4> k_uTA; SamplerState samplerk_uTA;

float k_uTime;

float k_uWet;

float3 k_uCam;

float3 k_uSunDir;

float3 k_uSunCol;

float3 k_uWind;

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

float4 k_uLp[8];

float4 k_uLc[8];

float4 k_uSpP;

float4 k_uSpD;

float4 k_uSpC;

Texture2D<float4> k_uWN; SamplerState samplerk_uWN;

Texture2D<float4> k_uM1; SamplerState samplerk_uM1;

Texture2D<float4> k_uM2; SamplerState samplerk_uM2;

Texture2D<float4> k_uHm;

Texture2D<float4> k_uGm; SamplerState samplerk_uGm;

float4 k_uGmP;

float k_G_uTA;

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

// Array textures with colours in sRGB: decoded by the graphics card, by hand only where it does not do that (a project in gamma space).
#ifdef K_YEDEK
float4 k_Renk(float4 c, float on) { float3 l = c.rgb <= 0.04045 ? c.rgb / 12.92 : pow(abs((c.rgb + 0.055) / 1.055), 2.4); return on > 0.5 ? float4(l, c.a) : c; }
#else
#define k_Renk(c, on) (c)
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
ByteAddressBuffer k_B_aR; float4 k_I_aR, k_V_aR;
ByteAddressBuffer k_B_aO; float4 k_I_aO, k_V_aO;
ByteAddressBuffer k_B_iG; float4 k_I_iG, k_V_iG;

#ifdef K_YEDEK
#define k_F_position uint(k_I_position.z)
#define k_F_aR uint(k_I_aR.z)
#define k_F_aO uint(k_I_aO.z)
#define k_F_iG uint(k_I_iG.z)
#else
#define k_F_position 3u
#define k_F_aR 4u
#define k_F_aO 2u
#define k_F_iG 4u
#endif

struct k_Mid { float4 k_pos : SV_Position; float3 vC : TEXCOORD0; float4 vF : TEXCOORD1; };

static float4 v_gl_Position;

static float2 v_aO;

static float4 v_iG;

static float4 v_aR;

static float3 v_vC;

static float4 v_vF;

static float3 v_position;

static int v_uNL;

static float4x4 v_projectionMatrix;

static float4x4 v_viewMatrix;

float v_mod(float x, float y)
{
    return x - y * floor(x / y);
}

float2 v_mod(float2 x, float2 y)
{
    return x - y * floor(x / y);
}

float3 v_mod(float3 x, float3 y)
{
    return x - y * floor(x / y);
}

float4 v_mod(float4 x, float4 y)
{
    return x - y * floor(x / y);
}

float v_hm(float2 p)
{
    float2 u = clamp(p + 1024.0f.xx, 0.0f.xx, 2046.989990234375f.xx);
    int2 i = int2(u);
    float2 f = u - float2(i);
    float4 h = float4(k_uHm.Load(int3(i, 0)).x, k_uHm.Load(int3(i + int2(1, 0), 0)).x, k_uHm.Load(int3(i + int2(0, 1), 0)).x, k_uHm.Load(int3(i + int2(1, 1), 0)).x);
    float2 a = lerp(h.xz, h.yw, f.x.xx);
    return lerp(a.x, a.y, f.y);
}

float v_h12(float2 p)
{
    float3 q = frac(p.xyx * 0.103100001811981201171875f);
    q += dot(q, q.yzx + 33.3300018310546875f.xxx).xxx;
    return frac((q.x + q.y) * q.z);
}

float v_vnoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = (f * f) * (3.0f.xx - (f * 2.0f));
    float2 param = i;
    float2 param_1 = i + float2(1.0f, 0.0f);
    float2 param_2 = i + float2(0.0f, 1.0f);
    float2 param_3 = i + 1.0f.xx;
    return lerp(lerp(v_h12(param), v_h12(param_1), f.x), lerp(v_h12(param_2), v_h12(param_3), f.x), f.y);
}

float v_fbm(inout float2 p)
{
    float s = 0.0f;
    float a = 0.5f;
    for (int i = 0; i < 4; i++)
    {
        float2 param = p;
        s += (a * v_vnoise(param));
        p = (p * 2.0299999713897705078125f) + float2(17.1000003814697265625f, -9.69999980926513671875f);
        a *= 0.5f;
    }
    return s;
}

float4 v_gInfo(float2 p)
{
    float2 param = p * 0.010999999940395355224609375f;
    float _977 = v_fbm(param);
    float big = _977;
    float2 param_1 = p * 0.0599999986588954925537109375f;
    float mid = v_vnoise(param_1);
    float2 param_2 = p * 0.3499999940395355224609375f;
    return float4(big, mid, v_vnoise(param_2), 0.0f);
}

float v_grassDen(float2 p, float4 g, float4 m1, float4 m2, float h, float ny)
{
    float d = smoothstep(2.150000095367431640625f, 2.9500000476837158203125f, h + ((g.z - 0.5f) * 0.89999997615814208984375f)) * smoothstep(0.680000007152557373046875f, 0.839999973773956298828125f, ny);
    d *= (1.0f - smoothstep(0.119999997317790985107421875f, 0.5f, m2.x));
    d *= (1.0f - smoothstep(0.25f, 0.75f, m1.z));
    d *= (1.0f - (0.7200000286102294921875f * smoothstep(0.300000011920928955078125f, 0.89999997615814208984375f, m1.x)));
    d *= (1.0f - (0.449999988079071044921875f * m1.y));
    d *= (1.0f - (0.75f * smoothstep(0.449999988079071044921875f, 0.89999997615814208984375f, m2.y)));
    d *= lerp(0.449999988079071044921875f, 1.0f, smoothstep(0.25f, 0.60000002384185791015625f, (g.z * 0.5f) + (g.y * 0.5f)));
    return d;
}

float v_grassMask(float2 p)
{
    float2 u = (p - k_uGmP.xy) * k_uGmP.z;
    float2 _1071 = abs(u - 0.5f.xx);
    if (any(bool2(_1071.x > 0.4900000095367431640625f.xx.x, _1071.y > 0.4900000095367431640625f.xx.y)))
    {
        return 1.0f;
    }
    return 1.0f - k_uGm.SampleLevel(samplerk_uGm, u, 0.0f).x;
}

float3 v_grassTint(float2 p, float4 g, float4 m1, float4 m2, float h)
{
    float dry = clamp((((g.x - 0.37999999523162841796875f) * 2.400000095367431640625f) + (0.25f * (g.y - 0.5f))) - (m2.z * 0.800000011920928955078125f), 0.0f, 1.0f);
    float3 c = lerp(float3(0.5f, 0.660000026226043701171875f, 0.4000000059604644775390625f), float3(0.980000019073486328125f, 0.829999983310699462890625f, 0.550000011920928955078125f), dry.xxx);
    float2 param = (p * 0.02099999971687793731689453125f) + 31.0f.xx;
    float _1029 = v_fbm(param);
    c = lerp(c, float3(0.949999988079071044921875f, 0.62000000476837158203125f, 0.7200000286102294921875f), ((smoothstep(0.519999980926513671875f, 0.660000026226043701171875f, _1029) * 0.37999999523162841796875f) * (1.0f - m1.x)).xxx);
    c = lerp(c, float3(0.62000000476837158203125f, 0.7799999713897705078125f, 0.5f), (m1.x * 0.60000002384185791015625f).xxx);
    c = lerp(c, float3(1.35000002384185791015625f, 1.2000000476837158203125f, 0.60000002384185791015625f), (m2.y * 0.60000002384185791015625f).xxx);
    return c;
}

float v_shTap(float3 c, int i)
{
    float4 a = k_uShPar[i];
    float3 _292 = float3(a.xy + (c.xy * a.z), c.z);
    return k_Compare(k_uShTex, _292.xy, _292.z);
}

float v_shadowCsm(float3 P, float3 N, float vd)
{
    float r = 2.3247470855712890625f;
    float2 rt = float2(cos(r), sin(r));
    float _427;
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
        bool _402 = max(e.x, e.y) < 0.48500001430511474609375f;
        bool _408;
        if (_402)
        {
            _408 = c.z < 1.0f;
        }
        else
        {
            _408 = _402;
        }
        if (_408)
        {
            c.z -= (0.00039999998989515006542205810546875f + (0.000600000028498470783233642578125f * float(i)));
            float s = 0.0f;
            if (i == 0)
            {
                _427 = 1.7000000476837158203125f;
            }
            else
            {
                _427 = (i == 1) ? 1.25f : 1.0f;
            }
            float w = k_uShInf.y * _427;
            float2 d = rt * w;
            float2 n = float2(-d.y, d.x);
            float3 param = c + float3(d * 0.3499999940395355224609375f, 0.0f);
            int param_1 = i;
            float3 param_2 = c - float3(d * 0.550000011920928955078125f, 0.0f);
            int param_3 = i;
            float3 param_4 = c + float3(n * 0.800000011920928955078125f, 0.0f);
            int param_5 = i;
            float3 param_6 = c - float3(n, 0.0f);
            int param_7 = i;
            float3 param_8 = c + float3((d + n) * 0.949999988079071044921875f, 0.0f);
            int param_9 = i;
            s += ((((v_shTap(param, param_1) + v_shTap(param_2, param_3)) + v_shTap(param_4, param_5)) + v_shTap(param_6, param_7)) + v_shTap(param_8, param_9));
            return s * 0.20000000298023223876953125f;
        }
    }
    return 1.0f;
}

float v_farShadow(float3 P)
{
    float2 u = (P.xz + 1024.0f.xx) / 2048.0f.xx;
    float4 t = k_uTShadow.SampleLevel(samplerk_uTShadow, u, 0.0f);
    float s = 1.0f;
    float2 _675 = abs(u - 0.5f.xx);
    if (all(bool2(_675.x < 0.4979999959468841552734375f.xx.x, _675.y < 0.4979999959468841552734375f.xx.y)))
    {
        s = clamp(((P.y - t.x) * t.y) + 0.5f, 0.0f, 1.0f);
    }
    float2 q = P.xz - ((k_uSunDir.xz / max(k_uSunDir.y, 0.119999997317790985107421875f).xx) * (P.y - 900.0f));
    float c = k_uCloudSh.SampleLevel(samplerk_uCloudSh, (q / k_uCloudPar.x.xx) + k_uCloudPar.yz, 0.0f).x;
    return s * lerp(1.0f, c, k_uCloudPar.w);
}

float v_skyVis(float3 P, float3 N)
{
    if (k_uShInf.z < 0.5f)
    {
        return 1.0f;
    }
    float3 c = mul(float4((P + (N * 0.25f)) + float3(0.0f, 0.3499999940395355224609375f * smoothstep(0.7200000286102294921875f, 0.949999988079071044921875f, N.y), 0.0f), 1.0f), float4x4(float4(k_uShMat[12]), float4(k_uShMat[13]), float4(k_uShMat[14]), float4(k_uShMat[15]))).xyz;
    float2 e = abs(c.xy - 0.5f.xx);
    float f = max(e.x, e.y);
    if (f > 0.4900000095367431640625f)
    {
        return 1.0f;
    }
    float r = 3.8326909542083740234375f;
    float s = 0.0f;
    for (int i = 0; i < 6; i++)
    {
        float a = r + (float(i) * 2.400000095367431640625f);
        float k = sqrt((float(i) + 0.5f) / 6.0f) * k_uShInf.w;
        float3 param = c + float3(cos(a) * k, sin(a) * k, 0.0f);
        int param_1 = 3;
        s += v_shTap(param, param_1);
    }
    return lerp(s / 6.0f, 1.0f, smoothstep(0.4000000059604644775390625f, 0.4900000095367431640625f, f));
}

float2 v_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _227;
    if (n.y >= 0.0f)
    {
        _227 = n.xz;
    }
    else
    {
        _227 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o = _227;
    return (o * 0.5f) + 0.5f.xx;
}

float3 v_irrad(float3 n)
{
    float3 param = n;
    float2 _739 = v_octE(param);
    return k_uIrr.SampleLevel(samplerk_uIrr, (_739 * 0.875f) + 0.0625f.xx, 0.0f).xyz;
}

float3 v_envMap(float3 r, float rough)
{
    float l = (rough * (1.7000000476837158203125f - (0.699999988079071044921875f * rough))) * 6.0f;
    float3 param = r;
    float2 _761 = v_octE(param);
    return k_uEnv.SampleLevel(samplerk_uEnv, _761, l).xyz;
}

float3 v_fogApply(float3 col, float3 P, inout float T)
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
    float2 _858 = v_octE(param);
    float3 in_ = k_uEnv.SampleLevel(samplerk_uEnv, _858, 3.5f).xyz * k_uFogB.y;
    float g = max(dot(v, k_uSunDir), 0.0f);
    in_ += ((k_uSunCol * k_uFogA.z) * ((pow(g, 8.0f) * 0.3499999940395355224609375f) + (pow(g, 48.0f) * 0.60000002384185791015625f)));
    in_ = lerp(in_, k_uFogCol, k_uFogB.z.xxx);
    return (col * T) + (in_ * (1.0f - T));
}

void v_k_main()
{
    float2 of = v_aO;
    float sw = v_iG.w;
    if (v_mod(sw, 2.0f) > 0.5f)
    {
        of = of.yx;
    }
    if (v_mod(floor(sw * 0.5f), 2.0f) > 0.5f)
    {
        of.x = 1.0f - of.x;
    }
    if (sw > 3.5f)
    {
        of.y = 1.0f - of.y;
    }
    float2 r = v_iG.xy + (of * v_iG.z);
    float d = distance(r, k_uCam.xz);
    float2 uw = (r + 1024.0f.xx) / 2048.0f.xx;
    float4 m1 = k_uM1.SampleLevel(samplerk_uM1, uw, 0.0f);
    float4 m2 = k_uM2.SampleLevel(samplerk_uM2, uw, 0.0f);
    float2 param = r;
    float h = v_hm(param);
    float4 wn = k_uWN.SampleLevel(samplerk_uWN, uw + 0.000244140625f.xx, 0.0f);
    float2 _1239 = ((wn.xy * 255.0f) - 128.0f.xx) / 127.0f.xx;
    float3 gn;
    gn.x = _1239.x;
    gn.z = _1239.y;
    gn.y = sqrt(max(1.0f - dot(gn.xz, gn.xz), 0.0500000007450580596923828125f));
    float2 param_1 = r;
    float4 g = v_gInfo(param_1);
    float2 param_2 = r;
    float4 param_3 = g;
    float4 param_4 = m1;
    float4 param_5 = m2;
    float param_6 = h;
    float param_7 = gn.y;
    float2 param_8 = r;
    float den = v_grassDen(param_2, param_3, param_4, param_5, param_6, param_7) * v_grassMask(param_8);
    float fade = smoothstep(k_uLodI.y, k_uLodI.y * 0.86000001430511474609375f, d + ((v_aR.x * k_uLodI.y) * 0.100000001490116119384765625f)) * smoothstep(k_uLodI.x * 0.89999997615814208984375f, k_uLodI.x, (d + ((v_aR.x * k_uLodI.x) * 0.100000001490116119384765625f)) + (step(k_uLodI.x, 0.00999999977648258209228515625f) * 9.0f));
    float keep = den;
    if ((v_aR.x > keep) || (fade <= 0.00999999977648258209228515625f))
    {
        v_gl_Position = float4(2.0f, 2.0f, 2.0f, 1.0f);
        v_vC = 0.0f.xxx;
        v_vF = 0.0f.xxxx;
        return;
    }
    float dry = clamp((((g.x - 0.37999999523162841796875f) * 2.400000095367431640625f) + (0.25f * (g.y - 0.5f))) - (m2.z * 0.800000011920928955078125f), 0.0f, 1.0f);
    float H = ((lerp(0.17000000178813934326171875f, 0.660000026226043701171875f, ((v_aR.y * v_aR.y) * 0.550000011920928955078125f) + ((0.449999988079071044921875f * g.z) * g.y)) * lerp(0.60000002384185791015625f, 1.41999995708465576171875f, smoothstep(0.300000011920928955078125f, 0.7200000286102294921875f, g.y))) * lerp(0.62000000476837158203125f, 1.10000002384185791015625f, den)) * lerp(1.0f, 0.7200000286102294921875f, m1.x);
    H *= (fade * lerp(1.0f, 1.25f, smoothstep(12.0f, 60.0f, d)));
    float a = (v_aR.z * 6.283100128173828125f) + (g.y * 3.0f);
    float2 fd = float2(cos(a), sin(a));
    float2 sd = float2(-fd.y, fd.x);
    float t = v_position.y;
    float W = ((k_uLodI.z * (0.64999997615814208984375f + (0.699999988079071044921875f * v_aR.w))) * (1.0f - ((t * t) * 0.85000002384185791015625f))) * v_position.x;
    float2 param_9 = (r * 0.070000000298023223876953125f) - ((k_uWind.xy * k_uTime) * 1.10000002384185791015625f);
    float gust = (v_vnoise(param_9) * 0.89999997615814208984375f) + (0.3499999940395355224609375f * sin((((k_uTime * 2.7000000476837158203125f) + (r.x * 1.2999999523162841796875f)) + (r.y * 0.89999997615814208984375f)) + (v_aR.w * 3.0f)));
    float2 lean = ((fd * (0.180000007152557373046875f + (0.449999988079071044921875f * v_aR.w))) * H) + (((k_uWind.xy * k_uWind.z) * (0.100000001490116119384765625f + (0.3400000035762786865234375f * gust))) * H);
    float2 push = 0.0f.xx;
    float fl = 0.0f;
    for (int i = 0; i < 4; i++)
    {
        float2 e = r - k_uTread[i].xz;
        float q = length(e);
        float k = smoothstep(k_uTread[i].w, k_uTread[i].w * 0.25f, q) * step(abs(k_uTread[i].y - h), 1.39999997615814208984375f);
        push += (((e / (q + 0.0500000007450580596923828125f).xx) * k) * 0.300000011920928955078125f);
        fl = max(fl, k);
    }
    lean = lerp(lean, push, fl.xx);
    float yy = (t * (1.0f - (((0.319999992847442626953125f * dot(lean, lean)) / ((H * H) + 0.001000000047497451305389404296875f)) * t))) * lerp(1.0f, 0.4199999868869781494140625f, fl);
    float3 P = float3(r.x, h - 0.0199999995529651641845703125f, r.y) + float3(((lean.x * t) * t) + (sd.x * W), H * max(yy, t * 0.20000000298023223876953125f), ((lean.y * t) * t) + (sd.y * W));
    float3 N = normalize(float3((fd.x * 0.3499999940395355224609375f) + ((sd.x * v_position.x) * 0.550000011920928955078125f), 0.0f, (fd.y * 0.3499999940395355224609375f) + ((sd.y * v_position.x) * 0.550000011920928955078125f)) + (gn * 1.0f));
    float3 V = normalize(k_uCam - P);
    float2 param_10 = r;
    float4 param_11 = g;
    float4 param_12 = m1;
    float4 param_13 = m2;
    float param_14 = h;
    float3 tint = v_grassTint(param_10, param_11, param_12, param_13, param_14);
    float3 gc = ((k_Renk(k_uTA.SampleLevel(samplerk_uTA, float3(r / 2.2999999523162841796875f.xx, 2.0f), 5.0f), k_G_uTA).xyz * float3(0.920000016689300537109375f, 0.949999988079071044921875f, 0.800000011920928955078125f)) * tint) * ((0.800000011920928955078125f + (0.4199999868869781494140625f * g.x)) + (0.2199999988079071044921875f * (g.y - 0.5f)));
    float3 al = (gc * lerp(0.75f, 1.4500000476837158203125f, smoothstep(0.0f, 0.89999997615814208984375f, t))) * (0.7200000286102294921875f + (0.560000002384185791015625f * v_aR.w));
    al = lerp(al, al * float3(1.35000002384185791015625f, 1.12000000476837158203125f, 0.62000000476837158203125f), (((smoothstep(0.550000011920928955078125f, 1.0f, t) * dry) * 0.800000011920928955078125f) + (step(0.930000007152557373046875f, v_aR.w) * 0.60000002384185791015625f)).xxx);
    al *= (1.0f - (0.4000000059604644775390625f * k_uWet));
    float sh = 1.0f;
    if (d < 75.0f)
    {
        float3 param_15 = P;
        float3 param_16 = gn;
        float param_17 = d;
        sh = v_shadowCsm(param_15, param_16, param_17);
    }
    float3 param_18 = P;
    sh = min(sh, v_farShadow(param_18));
    float _1751;
    if (d < 48.0f)
    {
        float3 param_19 = P;
        float3 param_20 = gn;
        _1751 = v_skyVis(param_19, param_20);
    }
    else
    {
        _1751 = 1.0f;
    }
    float sv = _1751;
    float nl = clamp((dot(N, k_uSunDir) * 0.64999997615814208984375f) + 0.3499999940395355224609375f, 0.0f, 1.0f);
    float bk = pow(clamp(-dot(V, k_uSunDir), 0.0f, 1.0f), 4.0f);
    float ao = lerp(0.37999999523162841796875f, 1.0f, ((t * t) * 0.4000000059604644775390625f) + (t * 0.60000002384185791015625f)) * lerp(0.300000011920928955078125f, 1.0f, sv);
    float3 param_21 = N;
    float3 c = al * ((v_irrad(param_21) * ao) + ((k_uSunCol * sh) * (((nl * lerp(0.550000011920928955078125f, 1.0f, t)) / 3.1415927410125732421875f).xxx + (float3(1.10000002384185791015625f, 1.10000002384185791015625f, 0.5f) * ((bk * t) * 0.300000011920928955078125f)))));
    float3 R = reflect(-V, N);
    float3 param_22 = R;
    float param_23 = 0.5f;
    c += ((((v_envMap(param_22, param_23) * 0.0280000008642673492431640625f) * t) * ao) + ((((k_uSunCol * sh) * pow(clamp(dot(R, k_uSunDir), 0.0f, 1.0f), 18.0f)) * 0.0280000008642673492431640625f) * t));
    for (int i_1 = 0; i_1 < 8; i_1++)
    {
        if (i_1 >= v_uNL)
        {
            break;
        }
        float3 e_1 = k_uLp[i_1].xyz - P;
        float q_1 = dot(e_1, e_1);
        float rr = k_uLp[i_1].w;
        if (q_1 < (rr * rr))
        {
            c += (((((al / 3.1415927410125732421875f.xxx) * k_uLc[i_1].xyz) * pow(clamp(1.0f - pow(q_1 / (rr * rr), 2.0f), 0.0f, 1.0f), 2.0f)) / (q_1 + 0.25f).xxx) * 0.699999988079071044921875f);
        }
    }
    if (k_uSpC.w > 0.0f)
    {
        float3 e_2 = k_uSpP.xyz - P;
        float q_2 = dot(e_2, e_2);
        float l = sqrt(q_2);
        float cn = dot((-e_2) / l.xxx, k_uSpD.xyz);
        c += (((((al * 0.5f) * k_uSpC.xyz) * (smoothstep(k_uSpD.w, lerp(k_uSpD.w, 1.0f, 0.550000011920928955078125f), cn) + (0.119999997317790985107421875f * smoothstep(k_uSpD.w - 0.25f, 1.0f, cn)))) * pow(clamp(1.0f - (l / k_uSpP.w), 0.0f, 1.0f), 2.0f)) / ((q_2 * 0.0599999986588954925537109375f) + 1.0f).xxx);
    }
    float3 param_24 = c;
    float3 param_25 = P;
    float param_26;
    float3 _1993 = v_fogApply(param_24, param_25, param_26);
    float T = param_26;
    float3 q_3 = _1993;
    v_vC = q_3;
    v_vF = float4(T, 0.0f, 0.0f, 0.0f);
    v_gl_Position = mul(float4(P, 1.0f), mul(v_viewMatrix, v_projectionMatrix));
}

void v_vert_main()
{
    v_viewMatrix = float4x4(float4(k_viewMatrix[0]), float4(k_viewMatrix[1]), float4(k_viewMatrix[2]), float4(k_viewMatrix[3]));
    v_projectionMatrix = float4x4(float4(k_projectionMatrix[0]), float4(k_projectionMatrix[1]), float4(k_projectionMatrix[2]), float4(k_projectionMatrix[3]));
    v_uNL = int(floor(k_uNL + 0.5f));
    v_k_main();
}

k_Mid k_vert(uint k_vid : SV_VertexID, uint k_iid : SV_InstanceID)
{
    k_vid += uint(k_Ilk);
    v_position = k_Get(k_B_position, k_I_position, k_V_position, k_F_position, k_vid, k_iid).xyz;
    v_aR = k_Get(k_B_aR, k_I_aR, k_V_aR, k_F_aR, k_vid, k_iid).xyzw;
    v_aO = k_Get(k_B_aO, k_I_aO, k_V_aO, k_F_aO, k_vid, k_iid).xy;
    v_iG = k_Get(k_B_iG, k_I_iG, k_V_iG, k_F_iG, k_vid, k_iid).xyzw;
    v_vert_main();
    k_Mid o; float4 p = v_gl_Position; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);
    o.vC = v_vC;
    o.vF = v_vF;
    return o;
}

static float4 f_o;

static float3 f_vC;

static float4 f_vF;

void f_frag_main()
{
    f_o = float4(f_vC, f_vF.x * 0.3499999940395355224609375f);
}

struct k_Out { float4 o : SV_Target0; };
k_Out k_frag(k_Mid i)
{
    f_vC = i.vC;
    f_vF = i.vF;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
