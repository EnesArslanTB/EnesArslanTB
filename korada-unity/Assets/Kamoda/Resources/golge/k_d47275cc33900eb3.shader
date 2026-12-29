// Made by a tool out of the game's own shader texts, do not edit. VERT RNDA=.37 RNDB=.61 LIFT=.35
Shader "Hidden/Korada/k_d47275cc33900eb3"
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

float k_uTime;

float3 k_uCam;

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

float4 k_uLp[8];

float4 k_uLc[8];

float4 k_viewMatrix[4];

float4 k_projectionMatrix[4];

Texture2D<float4> k_uDep;

float4 k_uNF;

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

float k_Atan2(float y, float x) { return atan2(y, x == 0.0 && y == 0.0 ? 1.0 : x); }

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

ByteAddressBuffer k_B_q; float4 k_I_q, k_V_q;
ByteAddressBuffer k_B_a0; float4 k_I_a0, k_V_a0;
ByteAddressBuffer k_B_a1; float4 k_I_a1, k_V_a1;
ByteAddressBuffer k_B_a2; float4 k_I_a2, k_V_a2;
ByteAddressBuffer k_B_a3; float4 k_I_a3, k_V_a3;

#ifdef K_YEDEK
#define k_F_q uint(k_I_q.z)
#define k_F_a0 uint(k_I_a0.z)
#define k_F_a1 uint(k_I_a1.z)
#define k_F_a2 uint(k_I_a2.z)
#define k_F_a3 uint(k_I_a3.z)
#else
#define k_F_q 2u
#define k_F_a0 4u
#define k_F_a1 4u
#define k_F_a2 4u
#define k_F_a3 4u
#endif

struct k_Mid { float4 k_pos : SV_Position; float2 vU : TEXCOORD0; nointerpolation float4 vC : TEXCOORD1; nointerpolation float4 vK : TEXCOORD2; float3 vP : TEXCOORD3; nointerpolation float3 vL : TEXCOORD4; float vZ : TEXCOORD5; };

static float4 v_gl_Position;

static float2 v_vU;

static float2 v_q;

static float4 v_vC;

static float4 v_a2;

static float4 v_vK;

static float4 v_a3;

static float4 v_a0;

static float4 v_a1;

static float3 v_vP;

static float3 v_vL;

static float v_vZ;

static float4x4 v_viewMatrix;

static int v_uNL;

static float4x4 v_projectionMatrix;

float v_shTap(float3 c, int i)
{
    float4 a = k_uShPar[i];
    float3 _136 = float3(a.xy + (c.xy * a.z), c.z);
    return k_Compare(k_uShTex, _136.xy, _136.z);
}

float v_shadowCsm(float3 P, float3 N, float vd)
{
    float r = 2.3247470855712890625f;
    float2 rt = float2(cos(r), sin(r));
    float _274;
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
        bool _249 = max(e.x, e.y) < 0.48500001430511474609375f;
        bool _255;
        if (_249)
        {
            _255 = c.z < 1.0f;
        }
        else
        {
            _255 = _249;
        }
        if (_255)
        {
            c.z -= (0.00039999998989515006542205810546875f + (0.000600000028498470783233642578125f * float(i)));
            float s = 0.0f;
            if (i == 0)
            {
                _274 = 1.7000000476837158203125f;
            }
            else
            {
                _274 = (i == 1) ? 1.25f : 1.0f;
            }
            float w = k_uShInf.y * _274;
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
    float2 _521 = abs(u - 0.5f.xx);
    if (all(bool2(_521.x < 0.4979999959468841552734375f.xx.x, _521.y < 0.4979999959468841552734375f.xx.y)))
    {
        s = clamp(((P.y - t.x) * t.y) + 0.5f, 0.0f, 1.0f);
    }
    float2 q_1 = P.xz - ((k_uSunDir.xz / max(k_uSunDir.y, 0.119999997317790985107421875f).xx) * (P.y - 900.0f));
    float c = k_uCloudSh.SampleLevel(samplerk_uCloudSh, (q_1 / k_uCloudPar.x.xx) + k_uCloudPar.yz, 0.0f).x;
    return s * lerp(1.0f, c, k_uCloudPar.w);
}

float2 v_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _68;
    if (n.y >= 0.0f)
    {
        _68 = n.xz;
    }
    else
    {
        _68 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o = _68;
    return (o * 0.5f) + 0.5f.xx;
}

float3 v_irrad(float3 n)
{
    float3 param = n;
    float2 _586 = v_octE(param);
    return k_uIrr.SampleLevel(samplerk_uIrr, (_586 * 0.875f) + 0.0625f.xx, 0.0f).xyz;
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

void v_k_main()
{
    v_vU = v_q;
    v_vC = v_a2;
    v_vK = v_a3;
    int ty = int(v_a3.x + 0.5f);
    float3 P = v_a0.xyz;
    float3 X = float3(v_viewMatrix[0].x, v_viewMatrix[1].x, v_viewMatrix[2].x);
    float3 Y = float3(v_viewMatrix[0].y, v_viewMatrix[1].y, v_viewMatrix[2].y);
    float3 F = normalize(k_uCam - P);
    float2 h = v_a0.w.xx;
    float ln = length(v_a1.xyz);
    if ((((ty == 1) || (ty == 9)) || (ty == 11)) && (ln > 9.9999997473787516355514526367188e-05f))
    {
        Y = v_a1.xyz / ln.xxx;
        X = normalize(cross(Y, F));
        h = float2(v_a0.w, max(v_a0.w, ln));
    }
    else
    {
        bool _688 = ty == 3;
        bool _697;
        if (!_688)
        {
            _697 = (ty == 4) && (ln > 9.9999997473787516355514526367188e-05f);
        }
        else
        {
            _697 = _688;
        }
        if (_697)
        {
            float3 _702;
            if (ty == 3)
            {
                _702 = float3(v_a1.x, 1.0f, v_a1.z);
            }
            else
            {
                _702 = v_a1.xyz / ln.xxx;
            }
            Y = _702;
            X = normalize(cross(Y, F));
            float2 _723;
            if (ty == 3)
            {
                _723 = float2(v_a0.w, v_a0.w * 1.2200000286102294921875f);
            }
            else
            {
                _723 = v_a0.w.xx;
            }
            h = _723;
            P += ((Y * h.y) * ((ty == 3) ? 0.89999997615814208984375f : 0.5f));
        }
        else
        {
            if (ty == 10)
            {
                float3 n = v_a1.xyz;
                bool3 _766 = (abs(n.y) < 0.89999997615814208984375f).xxx;
                X = normalize(cross(n, float3(_766.x ? float3(0.0f, 1.0f, 0.0f).x : float3(1.0f, 0.0f, 0.0f).x, _766.y ? float3(0.0f, 1.0f, 0.0f).y : float3(1.0f, 0.0f, 0.0f).y, _766.z ? float3(0.0f, 1.0f, 0.0f).z : float3(1.0f, 0.0f, 0.0f).z)));
                Y = cross(n, X);
            }
            else
            {
                float c = cos(v_a1.w);
                float s = sin(v_a1.w);
                float3 x = (X * c) + (Y * s);
                Y = (Y * c) - (X * s);
                X = x;
            }
        }
    }
    float3 W = (P + ((X * v_q.x) * h.x)) + ((Y * v_q.y) * h.y);
    v_vP = W;
    v_vL = 0.0f.xxx;
    if (((((ty == 0) || (ty == 2)) || (ty == 5)) || (ty == 6)) || (ty == 9))
    {
        float3 param = P;
        float3 param_1 = 0.0f.xxx;
        float param_2 = distance(P, k_uCam);
        float3 param_3 = P;
        float sh = min(v_shadowCsm(param, param_1, param_2), v_farShadow(param_3));
        float3 param_4 = float3(0.0f, 1.0f, 0.0f);
        float3 param_5 = P;
        float3 param_6 = float3(0.0f, 1.0f, 0.0f);
        v_vL = (v_irrad(param_4) * lerp(0.449999988079071044921875f, 1.0f, v_skyVis(param_5, param_6))) + ((k_uSunCol * sh) * 0.300000011920928955078125f);
        for (int i = 0; i < 8; i++)
        {
            if (i >= v_uNL)
            {
                break;
            }
            float3 d = k_uLp[i].xyz - P;
            float l2 = dot(d, d);
            if (l2 < (k_uLp[i].w * k_uLp[i].w))
            {
                v_vL += (((k_uLc[i].xyz * 0.25f) * pow(clamp(1.0f - (l2 / (k_uLp[i].w * k_uLp[i].w)), 0.0f, 1.0f), 2.0f)) / (l2 + 0.60000002384185791015625f).xxx);
            }
        }
    }
    float4 v = mul(float4(W, 1.0f), v_viewMatrix);
    v_vZ = -v.z;
    v_gl_Position = mul(v, v_projectionMatrix);
}

void v_vert_main()
{
    v_uNL = int(floor(k_uNL + 0.5f));
    v_viewMatrix = float4x4(float4(k_viewMatrix[0]), float4(k_viewMatrix[1]), float4(k_viewMatrix[2]), float4(k_viewMatrix[3]));
    v_projectionMatrix = float4x4(float4(k_projectionMatrix[0]), float4(k_projectionMatrix[1]), float4(k_projectionMatrix[2]), float4(k_projectionMatrix[3]));
    v_k_main();
}

k_Mid k_vert(uint k_vid : SV_VertexID, uint k_iid : SV_InstanceID)
{
    k_vid += uint(k_Ilk);
    v_q = k_Get(k_B_q, k_I_q, k_V_q, k_F_q, k_vid, k_iid).xy;
    v_a0 = k_Get(k_B_a0, k_I_a0, k_V_a0, k_F_a0, k_vid, k_iid).xyzw;
    v_a1 = k_Get(k_B_a1, k_I_a1, k_V_a1, k_F_a1, k_vid, k_iid).xyzw;
    v_a2 = k_Get(k_B_a2, k_I_a2, k_V_a2, k_F_a2, k_vid, k_iid).xyzw;
    v_a3 = k_Get(k_B_a3, k_I_a3, k_V_a3, k_F_a3, k_vid, k_iid).xyzw;
    v_vert_main();
    k_Mid o; float4 p = v_gl_Position; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);
    o.vU = v_vU;
    o.vC = v_vC;
    o.vK = v_vK;
    o.vP = v_vP;
    o.vL = v_vL;
    o.vZ = v_vZ;
    return o;
}

static float4 f_gl_FragCoord;

static float4 f_vK;

static float2 f_vU;

static float f_vZ;

static float4 f_vC;

static float3 f_vL;

static float3 f_vP;

static float4 f_o;

static int f_uNL;

float f_linD(float d)
{
    return (k_uNF.x * k_uNF.y) / (k_uNF.y - (d * (k_uNF.y - k_uNF.x)));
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

float2 f_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _173;
    if (n.y >= 0.0f)
    {
        _173 = n.xz;
    }
    else
    {
        _173 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o_1 = _173;
    return (o_1 * 0.5f) + 0.5f.xx;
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
    float2 _313 = f_octE(param);
    float3 in_ = k_uEnv.SampleLevel(samplerk_uEnv, _313, 3.5f).xyz * k_uFogB.y;
    float g = max(dot(v, k_uSunDir), 0.0f);
    in_ += ((k_uSunCol * k_uFogA.z) * ((pow(g, 8.0f) * 0.3499999940395355224609375f) + (pow(g, 48.0f) * 0.60000002384185791015625f)));
    in_ = lerp(in_, k_uFogCol, k_uFogB.z.xxx);
    return (col * T) + (in_ * (1.0f - T));
}

void f_k_main()
{
    int ty = int(f_vK.x + 0.5f);
    float se = f_vK.y;
    float age = f_vK.z;
    float r = length(f_vU);
    float param = k_uDep.Load(int3(int2(f_gl_FragCoord.xy), 0)).x;
    float D = f_linD(param);
    float soft = clamp((D - f_vZ) / max(f_vK.w, 0.0199999995529651641845703125f), 0.0f, 1.0f);
    if (soft <= 0.0f)
    {
        discard;
    }
    float3 c = f_vC.xyz;
    float a = f_vC.w;
    float ad = 0.0f;
    if ((ty == 0) || (ty == 6))
    {
        if (r > 1.0f)
        {
            discard;
        }
        float2 param_1 = ((f_vU * 1.60000002384185791015625f) + (se * 37.0f).xx) + float2(0.0f, (-age) * 0.5f);
        float _469 = f_fbm(param_1);
        float n = _469;
        float d = clamp(((1.0f - (r * r)) * 1.25f) - ((1.0f - n) * ((ty == 0) ? 0.949999988079071044921875f : 0.60000002384185791015625f)), 0.0f, 1.0f);
        a *= ((d * d) * (3.0f - (2.0f * d)));
        c *= (f_vL * ((0.75f + (0.5f * n)) + (0.25f * f_vU.y)));
    }
    else
    {
        if ((ty == 1) || (ty == 11))
        {
            float w = 1.0f - abs(f_vU.x);
            float _526;
            if (ty == 11)
            {
                _526 = 1.0f;
            }
            else
            {
                _526 = smoothstep(-1.0f, 0.800000011920928955078125f, f_vU.y);
            }
            float t = _526;
            a *= (((w * w) * t) * (1.0f - smoothstep(0.800000011920928955078125f, 1.0f, abs(f_vU.y))));
            ad = 1.0f;
            c *= ((ty == 11) ? 6.0f : 9.0f);
        }
        else
        {
            if (ty == 2)
            {
                float2 p = f_vU + (float2(sin((se * 50.0f) + (f_vU.y * 4.0f)), cos((se * 31.0f) + (f_vU.x * 3.0f))) * 0.2199999988079071044921875f);
                if (max(abs(p.x) * 1.10000002384185791015625f, abs(p.y)) > 0.7200000286102294921875f)
                {
                    discard;
                }
                c *= (f_vL * (0.800000011920928955078125f + (0.5f * f_vU.y)));
                a = float(a > 0.0199999995529651641845703125f);
            }
            else
            {
                if (ty == 3)
                {
                    float y = (f_vU.y * 0.5f) + 0.5f;
                    float t_1 = (k_uTime * 1.5499999523162841796875f) + (se * 31.0f);
                    float2 param_2 = float2((y * 1.7000000476837158203125f) - (t_1 * 1.10000002384185791015625f), se * 17.0f);
                    float2 param_3 = float2((y * 4.19999980926513671875f) - (t_1 * 2.2999999523162841796875f), (se * 9.0f) + 3.0f);
                    float sw = ((((f_vnoise(param_2) - 0.5f) * 1.5f) * y) * y) + (((f_vnoise(param_3) - 0.5f) * 0.550000011920928955078125f) * y);
                    float x = f_vU.x - sw;
                    float2 param_4 = float2((x * 2.599999904632568359375f) + (se * 13.0f), (y * 2.2999999523162841796875f) - (t_1 * 1.5f));
                    float _687 = f_fbm(param_4);
                    float n_1 = _687;
                    float2 param_5 = float2((x * 8.5f) + (se * 5.0f), (y * 6.5f) - (t_1 * 3.400000095367431640625f));
                    float n2 = f_vnoise(param_5);
                    float w_1 = (0.800000011920928955078125f * pow(y + 0.014999999664723873138427734375f, 0.23999999463558197021484375f)) * pow(max(1.0f - y, 0.0f), 0.62000000476837158203125f);
                    float d_1 = 1.0f - (abs(x) / max(w_1, 0.014999999664723873138427734375f));
                    float f = ((((d_1 * 1.2799999713897705078125f) - ((1.0f - n_1) * lerp(0.4199999868869781494140625f, 1.5499999523162841796875f, y))) - ((1.0f - n2) * lerp(0.100000001490116119384765625f, 0.4199999868869781494140625f, y))) + 0.4000000059604644775390625f) - (0.300000011920928955078125f * y);
                    f = clamp(f * 1.35000002384185791015625f, 0.0f, 1.0f);
                    if (f <= 0.00999999977648258209228515625f)
                    {
                        discard;
                    }
                    float3 hot = lerp(float3(0.800000011920928955078125f, 0.07500000298023223876953125f, 0.008000000379979610443115234375f), float3(1.0f, 0.300000011920928955078125f, 0.0350000001490116119384765625f), smoothstep(0.0199999995529651641845703125f, 0.3499999940395355224609375f, f).xxx);
                    hot = lerp(hot, float3(1.0f, 0.60000002384185791015625f, 0.17000000178813934326171875f), smoothstep(0.319999992847442626953125f, 0.75f, f).xxx);
                    hot = lerp(hot, float3(1.0f, 0.86000001430511474609375f, 0.519999980926513671875f), (smoothstep(0.680000007152557373046875f, 1.0f, f) * (1.0f - (y * 0.800000011920928955078125f))).xxx);
                    float base = smoothstep(0.0f, 0.12999999523162841796875f, y);
                    c = (((hot * c) * float3(1.0f, 2.38000011444091796875f, 10.0f)) * lerp(0.550000011920928955078125f, 1.75f, f * f)) * lerp(0.5f, 1.0f, base);
                    a *= (smoothstep(0.0f, 0.23999999463558197021484375f, f) * lerp(0.20000000298023223876953125f, 1.0f, base));
                    ad = 0.62000000476837158203125f;
                }
                else
                {
                    if (ty == 4)
                    {
                        float an = k_Atan2(f_vU.y, f_vU.x);
                        float st = 0.550000011920928955078125f + (0.449999988079071044921875f * pow(abs(sin((an * (2.0f + floor(se * 3.0f))) + (se * 9.0f))), 2.0f));
                        float f_1 = clamp(1.0f - (r / st), 0.0f, 1.0f);
                        f_1 *= f_1;
                        c = (lerp(float3(1.0f, 0.5f, 0.1599999964237213134765625f), float3(1.0f, 0.89999997615814208984375f, 0.699999988079071044921875f), f_1.xxx) * c) * (f_1 * 22.0f);
                        a *= clamp(f_1 * 4.0f, 0.0f, 1.0f);
                        ad = 1.0f;
                    }
                    else
                    {
                        if (ty == 5)
                        {
                            float2 p_1 = f_vU;
                            if (abs(p_1.x) > (0.5f * (1.0f - (p_1.y * p_1.y))))
                            {
                                discard;
                            }
                            c *= (f_vL * (0.800000011920928955078125f + (0.4000000059604644775390625f * step(0.0f, p_1.x))));
                        }
                        else
                        {
                            if (ty == 7)
                            {
                                float f_2 = clamp(1.0f - r, 0.0f, 1.0f);
                                a *= (f_2 * f_2);
                                ad = 1.0f;
                                c *= 4.0f;
                            }
                            else
                            {
                                if (ty == 8)
                                {
                                    float f_3 = clamp(1.0f - r, 0.0f, 1.0f);
                                    f_3 *= f_3;
                                    c *= ((f_3 * 9.0f) * (0.60000002384185791015625f + (0.4000000059604644775390625f * sin((k_uTime * 17.0f) + (se * 60.0f)))));
                                    a *= clamp(f_3 * 3.0f, 0.0f, 1.0f);
                                    ad = 1.0f;
                                }
                                else
                                {
                                    if (ty == 9)
                                    {
                                        float w_2 = 1.0f - abs(f_vU.x);
                                        a *= (w_2 * (1.0f - smoothstep(0.5f, 1.0f, abs(f_vU.y))));
                                        c *= (f_vL * 1.2000000476837158203125f);
                                    }
                                    else
                                    {
                                        if (ty == 10)
                                        {
                                            float2 param_6 = (f_vU * 7.0f) + (se * 40.0f).xx;
                                            float n_2 = f_vnoise(param_6);
                                            float d_2 = smoothstep(0.949999988079071044921875f, 0.3499999940395355224609375f, r + ((n_2 - 0.5f) * 0.5f));
                                            a *= d_2;
                                            c *= 0.3499999940395355224609375f;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
    a *= soft;
    if (a <= 0.0030000000260770320892333984375f)
    {
        discard;
    }
    float3 q = c;
    float Tr;
    if (ad < 0.5f)
    {
        float3 param_7 = c;
        float3 param_8 = f_vP;
        float param_9;
        float3 _1027 = f_fogApply(param_7, param_8, param_9);
        Tr = param_9;
        q = _1027;
    }
    else
    {
        float3 param_10 = 0.0f.xxx;
        float3 param_11 = f_vP;
        float param_12;
        float3 _1035 = f_fogApply(param_10, param_11, param_12);
        Tr = param_12;
        q *= Tr;
    }
    f_o = float4(q * a, a * (1.0f - ad));
}

void f_frag_main()
{
    f_uNL = int(floor(k_uNL + 0.5f));
    f_k_main();
}

struct k_Out { float4 o : SV_Target0; };
k_Out k_frag(k_Mid i)
{
    f_gl_FragCoord = float4(i.k_pos.xyz, 1.0 / i.k_pos.w);
    f_vU = i.vU;
    f_vC = i.vC;
    f_vK = i.vK;
    f_vP = i.vP;
    f_vL = i.vL;
    f_vZ = i.vZ;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
