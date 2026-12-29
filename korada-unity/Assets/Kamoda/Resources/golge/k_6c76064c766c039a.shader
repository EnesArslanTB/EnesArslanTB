// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_6c76064c766c039a"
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

float k_uRange;

Texture2D<float4> k_uHm;

float k_uTime;

float k_uFrame;

float k_uWet;

float k_uAshOn;

float3 k_uSunDir;

float3 k_uSunCol;

float4 k_uFogA;

float4 k_uFogB;

float3 k_uFogCol;

float3 k_uLava;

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

Texture2D<float4> k_uGm; SamplerState samplerk_uGm;

float4 k_uGmP;

Texture2DArray<float4> k_uTA; SamplerState samplerk_uTA;

Texture2DArray<float4> k_uTN; SamplerState samplerk_uTN;

Texture2D<float4> k_uRd; SamplerState samplerk_uRd;

float k_G_uTA;

float k_G_uTN;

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
ByteAddressBuffer k_B_iPatch; float4 k_I_iPatch, k_V_iPatch;

#ifdef K_YEDEK
#define k_F_position uint(k_I_position.z)
#define k_F_iPatch uint(k_I_iPatch.z)
#else
#define k_F_position 2u
#define k_F_iPatch 4u
#endif

struct k_Mid { float4 k_pos : SV_Position; float3 vP : TEXCOORD0; };

static float4 v_gl_Position;

static float4 v_iPatch;

static float2 v_position;

static float3 v_vP;

static float4x4 v_projectionMatrix;

static float4x4 v_viewMatrix;

void v_k_main()
{
    float s = v_iPatch.z;
    float st = s / 32.0f;
    float2 g = v_position;
    float2 w = v_iPatch.xy + (g * st);
    float R = k_uRange * s;
    float d = distance(w, k_uCam.xz);
    float k = smoothstep(0.7200000286102294921875f, 0.980000019073486328125f, d / R);
    float2 odd = frac(g * 0.5f) * 2.0f;
    float2 w2 = v_iPatch.xy + ((g - odd) * st);
    float2 q = lerp(w, w2, k.xx);
    float2 a = v_iPatch.xy + (g * st);
    float h0 = k_uHm.Load(int3(int2(clamp(a + 1024.0f.xx, 0.0f.xx, 2047.0f.xx)), 0)).x;
    float2 lo = v_iPatch.xy + ((g - odd) * st);
    float2 hi = v_iPatch.xy + ((g + odd) * st);
    float h1 = (k_uHm.Load(int3(int2(clamp(lo + 1024.0f.xx, 0.0f.xx, 2047.0f.xx)), 0)).x + k_uHm.Load(int3(int2(clamp(hi + 1024.0f.xx, 0.0f.xx, 2047.0f.xx)), 0)).x) * 0.5f;
    float y = lerp(h0, h1, k);
    v_vP = float3(a.x, y, a.y);
    v_gl_Position = mul(float4(v_vP, 1.0f), mul(v_viewMatrix, v_projectionMatrix));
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
    v_position = k_Get(k_B_position, k_I_position, k_V_position, k_F_position, k_vid, k_iid).xy;
    v_iPatch = k_Get(k_B_iPatch, k_I_iPatch, k_V_iPatch, k_F_iPatch, k_vid, k_iid).xyzw;
    v_vert_main();
    k_Mid o; float4 p = v_gl_Position; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);
    o.vP = v_vP;
    return o;
}

struct f_Surf
{
    float3 P;
    float3 N;
    float3 V;
    float3 alb;
    float3 emis;
    float rough;
    float metal;
    float ao;
    float trans;
    float vd;
    float sky;
    float spec;
};

static const float f_2388[12] = { 2.400000095367431640625f, 2.2000000476837158203125f, 2.2999999523162841796875f, 2.7000000476837158203125f, 2.2000000476837158203125f, 2.5f, 6.400000095367431640625f, 3.599999904632568359375f, 2.7000000476837158203125f, 2.2999999523162841796875f, 2.900000095367431640625f, 3.400000095367431640625f };

static const float3 f_3189[12] = { float3(0.23000000417232513427734375f, 0.23499999940395355224609375f, 0.25f), float3(0.5f, 0.5099999904632568359375f, 0.540000021457672119140625f), float3(0.7400000095367431640625f, 0.769999980926513671875f, 0.63999998569488525390625f), float3(0.85000002384185791015625f, 0.85000002384185791015625f, 0.800000011920928955078125f), float3(1.12000000476837158203125f, 0.7400000095367431640625f, 0.4600000083446502685546875f), float3(0.85000002384185791015625f, 0.920000016689300537109375f, 0.75f), float3(0.86000001430511474609375f, 0.87000000476837158203125f, 0.920000016689300537109375f), float3(0.62000000476837158203125f, 0.62000000476837158203125f, 0.660000026226043701171875f), float3(0.439999997615814208984375f, 0.4199999868869781494140625f, 0.4199999868869781494140625f), float3(0.7400000095367431640625f, 0.660000026226043701171875f, 0.560000002384185791015625f), float3(0.519999980926513671875f, 0.4799999892711639404296875f, 0.4600000083446502685546875f), float3(0.660000026226043701171875f, 0.7200000286102294921875f, 0.62000000476837158203125f) };

static float4 f_gl_FragCoord;

static float3 f_vP;

static float4 f_o;

static int f_uNL;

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

float4 f_gInfo(float2 p)
{
    float2 param = p * 0.010999999940395355224609375f;
    float _1713 = f_fbm(param);
    float big = _1713;
    float2 param_1 = p * 0.0599999986588954925537109375f;
    float mid = f_vnoise(param_1);
    float2 param_2 = p * 0.3499999940395355224609375f;
    return float4(big, mid, f_vnoise(param_2), 0.0f);
}

float3 f_grassTint(float2 p, float4 g, float4 m1, float4 m2, float h)
{
    float dry = clamp((((g.x - 0.37999999523162841796875f) * 2.400000095367431640625f) + (0.25f * (g.y - 0.5f))) - (m2.z * 0.800000011920928955078125f), 0.0f, 1.0f);
    float3 c = lerp(float3(0.5f, 0.660000026226043701171875f, 0.4000000059604644775390625f), float3(0.980000019073486328125f, 0.829999983310699462890625f, 0.550000011920928955078125f), dry.xxx);
    float2 param = (p * 0.02099999971687793731689453125f) + 31.0f.xx;
    float _1764 = f_fbm(param);
    c = lerp(c, float3(0.949999988079071044921875f, 0.62000000476837158203125f, 0.7200000286102294921875f), ((smoothstep(0.519999980926513671875f, 0.660000026226043701171875f, _1764) * 0.37999999523162841796875f) * (1.0f - m1.x)).xxx);
    c = lerp(c, float3(0.62000000476837158203125f, 0.7799999713897705078125f, 0.5f), (m1.x * 0.60000002384185791015625f).xxx);
    c = lerp(c, float3(1.35000002384185791015625f, 1.2000000476837158203125f, 0.60000002384185791015625f), (m2.y * 0.60000002384185791015625f).xxx);
    return c;
}

float f_grassDen(float2 p, float4 g, float4 m1, float4 m2, float h, float ny)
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

float f_grassMask(float2 p)
{
    float2 u = (p - k_uGmP.xy) * k_uGmP.z;
    float2 _1805 = abs(u - 0.5f.xx);
    if (any(bool2(_1805.x > 0.4900000095367431640625f.xx.x, _1805.y > 0.4900000095367431640625f.xx.y)))
    {
        return 1.0f;
    }
    return 1.0f - k_uGm.SampleLevel(samplerk_uGm, u, 0.0f).x;
}

void f_weather(inout float3 alb, inout float rough, inout float metal, float3 P, float3 N, float sky)
{
    float up = smoothstep(0.3499999940395355224609375f, 0.85000002384185791015625f, N.y) * sky;
    if (k_uAshOn > 0.00999999977648258209228515625f)
    {
        float2 param = P.xz * 3.099999904632568359375f;
        float2 param_1 = P.xz * 11.0f;
        float n = f_vnoise(param) + (0.5f * f_vnoise(param_1));
        float a = smoothstep(1.35000002384185791015625f - (k_uAshOn * 1.2999999523162841796875f), 1.5499999523162841796875f - (k_uAshOn * 1.10000002384185791015625f), (n * 0.670000016689300537109375f) + (up * 0.75f));
        alb = lerp(alb, float3(0.104999996721744537353515625f, 0.097999997437000274658203125f, 0.0949999988079071044921875f), (a * 0.920000016689300537109375f).xxx);
        rough = lerp(rough, 0.949999988079071044921875f, a);
        metal *= (1.0f - a);
    }
    if (k_uWet > 0.00999999977648258209228515625f)
    {
        float w = (k_uWet * lerp(0.3499999940395355224609375f, 1.0f, up)) * sky;
        alb *= lerp(1.0f, 0.550000011920928955078125f, w * (1.0f - metal));
        rough = lerp(rough, max(0.119999997317790985107421875f, rough * 0.4199999868869781494140625f), w * 0.85000002384185791015625f);
    }
}

float f_farShadow(float3 P)
{
    float2 u = (P.xz + 1024.0f.xx) / 2048.0f.xx;
    float4 t = k_uTShadow.SampleLevel(samplerk_uTShadow, u, 0.0f);
    float s = 1.0f;
    float2 _733 = abs(u - 0.5f.xx);
    if (all(bool2(_733.x < 0.4979999959468841552734375f.xx.x, _733.y < 0.4979999959468841552734375f.xx.y)))
    {
        s = clamp(((P.y - t.x) * t.y) + 0.5f, 0.0f, 1.0f);
    }
    float2 q = P.xz - ((k_uSunDir.xz / max(k_uSunDir.y, 0.119999997317790985107421875f).xx) * (P.y - 900.0f));
    float c = k_uCloudSh.SampleLevel(samplerk_uCloudSh, (q / k_uCloudPar.x.xx) + k_uCloudPar.yz, 0.0f).x;
    return s * lerp(1.0f, c, k_uCloudPar.w);
}

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

float f_shTap(float3 c, int i)
{
    float4 a = k_uShPar[i];
    float3 _326 = float3(a.xy + (c.xy * a.z), c.z);
    return k_Compare(k_uShTex, _326.xy, _326.z);
}

float f_shadowCsm(float3 P, float3 N, float vd)
{
    float2 param = f_gl_FragCoord.xy + (k_uFrame * 5.588237762451171875f).xx;
    float r = f_ign(param) * 6.283100128173828125f;
    float2 rt = float2(cos(r), sin(r));
    float _475;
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
        bool _450 = max(e.x, e.y) < 0.48500001430511474609375f;
        bool _456;
        if (_450)
        {
            _456 = c.z < 1.0f;
        }
        else
        {
            _456 = _450;
        }
        if (_456)
        {
            c.z -= (0.00039999998989515006542205810546875f + (0.000600000028498470783233642578125f * float(i)));
            float s = 0.0f;
            if (i == 0)
            {
                _475 = 1.7000000476837158203125f;
            }
            else
            {
                _475 = (i == 1) ? 1.25f : 1.0f;
            }
            float w = k_uShInf.y * _475;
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

float f_skyVis(float3 P, float3 N)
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
    float2 param = f_gl_FragCoord.yx + (k_uFrame * 3.7000000476837158203125f).xx;
    float r = f_ign(param) * 6.283100128173828125f;
    float s = 0.0f;
    for (int i = 0; i < 6; i++)
    {
        float a = r + (float(i) * 2.400000095367431640625f);
        float k = sqrt((float(i) + 0.5f) / 6.0f) * k_uShInf.w;
        float3 param_1 = c + float3(cos(a) * k, sin(a) * k, 0.0f);
        int param_2 = 3;
        s += f_shTap(param_1, param_2);
    }
    return lerp(s / 6.0f, 1.0f, smoothstep(0.4000000059604644775390625f, 0.4900000095367431640625f, f));
}

float2 f_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _251;
    if (n.y >= 0.0f)
    {
        _251 = n.xz;
    }
    else
    {
        _251 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o_1 = _251;
    return (o_1 * 0.5f) + 0.5f.xx;
}

float3 f_irrad(float3 n)
{
    float3 param = n;
    float2 _798 = f_octE(param);
    return k_uIrr.SampleLevel(samplerk_uIrr, (_798 * 0.875f) + 0.0625f.xx, 0.0f).xyz;
}

float3 f_envMap(float3 r, float rough)
{
    float l = (rough * (1.7000000476837158203125f - (0.699999988079071044921875f * rough))) * 6.0f;
    float3 param = r;
    float2 _820 = f_octE(param);
    return k_uEnv.SampleLevel(samplerk_uEnv, _820, l).xyz;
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
    float2 _915 = f_octE(param);
    float3 in_ = k_uEnv.SampleLevel(samplerk_uEnv, _915, 3.5f).xyz * k_uFogB.y;
    float g = max(dot(v, k_uSunDir), 0.0f);
    in_ += ((k_uSunCol * k_uFogA.z) * ((pow(g, 8.0f) * 0.3499999940395355224609375f) + (pow(g, 48.0f) * 0.60000002384185791015625f)));
    in_ = lerp(in_, k_uFogCol, k_uFogB.z.xxx);
    return (col * T) + (in_ * (1.0f - T));
}

float4 f_shade(f_Surf s)
{
    float r = clamp(s.rough, 0.04500000178813934326171875f, 1.0f);
    float a2 = ((r * r) * r) * r;
    float3 F0 = lerp(0.039999999105930328369140625f.xxx, s.alb, s.metal.xxx);
    float3 dif = s.alb * (1.0f - s.metal);
    float3 col = 0.0f.xxx;
    float3 param = s.P;
    float fs = f_farShadow(param);
    float3 param_1 = s.P;
    float3 param_2 = s.N;
    float param_3 = s.vd;
    float sh = min(f_shadowCsm(param_1, param_2, param_3), fs);
    float3 param_4 = s.N;
    float3 param_5 = s.V;
    float3 param_6 = k_uSunDir;
    float param_7 = a2;
    float3 param_8 = F0;
    float param_9;
    float3 _1117 = f_ggx(param_4, param_5, param_6, param_7, param_8, param_9);
    float nl = param_9;
    float3 sp = _1117 * s.spec;
    if (sh > 0.0f)
    {
        float3 L = k_uSunCol * sh;
        float w = nl;
        if (s.trans > 0.0f)
        {
            float b = clamp(((-dot(s.N, k_uSunDir)) * 0.800000011920928955078125f) + 0.20000000298023223876953125f, 0.0f, 1.0f);
            float f = pow(clamp(-dot(s.V, k_uSunDir), 0.0f, 1.0f), 4.0f);
            col += (((((dif * float3(1.0499999523162841796875f, 1.12000000476837158203125f, 0.550000011920928955078125f)) * L) * ((b * 0.550000011920928955078125f) + (f * 0.89999997615814208984375f))) * s.trans) / 3.1415927410125732421875f.xxx);
            w = clamp((dot(s.N, k_uSunDir) + 0.3499999940395355224609375f) / 1.35000002384185791015625f, 0.0f, 1.0f);
        }
        col += ((((dif / 3.1415927410125732421875f.xxx) * w) + (sp * nl)) * L);
    }
    float3 param_10 = s.P;
    float3 param_11 = s.N;
    float sky = s.sky * f_skyVis(param_10, param_11);
    float ao = s.ao * lerp(0.2199999988079071044921875f, 1.0f, sky);
    float3 param_12 = float3(s.N.x, -abs(s.N.y), s.N.z);
    float3 bnc = f_irrad(param_12);
    float3 param_13 = s.N;
    float3 am = (((f_irrad(param_13) * ao) + ((bnc * 0.119999997317790985107421875f) * s.ao)) + ((((((k_uSunCol * float3(0.0500000007450580596923828125f, 0.04500000178813934326171875f, 0.02999999932944774627685546875f)) * fs) * max(k_uSunDir.y, 0.0f)) * (0.5f - (0.5f * s.N.y))) * s.ao) * lerp(0.300000011920928955078125f, 1.0f, sky))) * dif;
    float nv = clamp(dot(s.N, s.V), 0.0f, 1.0f);
    float3 R = reflect(-s.V, s.N);
    float so = clamp((pow(nv + ao, exp2(((-8.0f) * r) - 1.0f)) - 1.0f) + ao, 0.0f, 1.0f);
    float4 c0 = float4(-1.0f, -0.0274999998509883880615234375f, -0.572000026702880859375f, 0.02199999988079071044921875f);
    float4 c1 = float4(1.0f, 0.0425000004470348358154296875f, 1.03999996185302734375f, -0.039999999105930328369140625f);
    float4 q = (c0 * r) + c1;
    float a = (min(q.x * q.x, exp2((-9.27999973297119140625f) * nv)) * q.x) + q.y;
    float2 ab = (float2(-1.03999996185302734375f, 1.03999996185302734375f) * a) + q.zw;
    float3 param_14 = R;
    float param_15 = r;
    am += (((f_envMap(param_14, param_15) * ((F0 * ab.x) + ab.y.xxx)) * so) * lerp(0.119999997317790985107421875f, 1.0f, sky));
    float param_21;
    for (int i = 0; i < 8; i++)
    {
        if (i >= f_uNL)
        {
            break;
        }
        float3 d = k_uLp[i].xyz - s.P;
        float q_1 = dot(d, d);
        float rr = k_uLp[i].w;
        if (q_1 < (rr * rr))
        {
            float l = sqrt(q_1);
            float at = pow(clamp(1.0f - pow(q_1 / (rr * rr), 2.0f), 0.0f, 1.0f), 2.0f) / (q_1 + 0.25f);
            float3 ld = d / l.xxx;
            float3 param_16 = s.N;
            float3 param_17 = s.V;
            float3 param_18 = ld;
            float param_19 = a2;
            float3 param_20 = F0;
            float3 _1438 = f_ggx(param_16, param_17, param_18, param_19, param_20, param_21);
            float n2 = param_21;
            float3 s2 = _1438;
            float wr = clamp((dot(s.N, ld) + 0.25f) / 1.25f, 0.0f, 1.0f);
            col += (((((dif / 3.1415927410125732421875f.xxx) * lerp(n2, wr, 0.5f)) + (s2 * n2)) * k_uLc[i].xyz) * at);
        }
    }
    if (k_uSpC.w > 0.0f)
    {
        float3 d_1 = k_uSpP.xyz - s.P;
        float q_2 = dot(d_1, d_1);
        float l_1 = sqrt(q_2);
        float3 ld_1 = d_1 / l_1.xxx;
        float cn = dot(-ld_1, k_uSpD.xyz);
        float c = smoothstep(k_uSpD.w, lerp(k_uSpD.w, 1.0f, 0.550000011920928955078125f), cn) + (0.119999997317790985107421875f * smoothstep(k_uSpD.w - 0.25f, 1.0f, cn));
        bool _1521 = c > 0.0f;
        bool _1528;
        if (_1521)
        {
            _1528 = l_1 < k_uSpP.w;
        }
        else
        {
            _1528 = _1521;
        }
        if (_1528)
        {
            float3 param_22 = s.N;
            float3 param_23 = s.V;
            float3 param_24 = ld_1;
            float param_25 = a2;
            float3 param_26 = F0;
            float param_27;
            float3 _1546 = f_ggx(param_22, param_23, param_24, param_25, param_26, param_27);
            float n2_1 = param_27;
            float3 s2_1 = _1546;
            col += (((((((dif / 3.1415927410125732421875f.xxx) + s2_1) * n2_1) * k_uSpC.xyz) * c) * pow(clamp(1.0f - (l_1 / k_uSpP.w), 0.0f, 1.0f), 2.0f)) / ((q_2 * 0.0599999986588954925537109375f) + 1.0f).xxx);
        }
    }
    float3 tot = (col + am) + s.emis;
    float af = dot(am, 0.3300000131130218505859375f.xxx) / max(dot(tot, 0.3300000131130218505859375f.xxx), 9.9999997473787516355514526367188e-05f);
    float3 param_28 = tot;
    float3 param_29 = s.P;
    float param_30;
    float3 _1602 = f_fogApply(param_28, param_29, param_30);
    float T = param_30;
    float3 o_1 = _1602;
    return float4(o_1, clamp(af, 0.0f, 1.0f) * T);
}

void f_k_main()
{
    float3 P = f_vP;
    float2 p = P.xz;
    float2 uw = (p + 1024.0f.xx) / 2048.0f.xx;
    float4 wn = k_uWN.Sample(samplerk_uWN, uw + 0.000244140625f.xx);
    float2 _1913 = ((wn.xy * 255.0f) - 128.0f.xx) / 127.0f.xx;
    float3 N;
    N.x = _1913.x;
    N.z = _1913.y;
    N.y = sqrt(max(1.0f - dot(N.xz, N.xz), 0.0199999995529651641845703125f));
    N = normalize(N);
    float4 m1 = k_uM1.Sample(samplerk_uM1, uw);
    float4 m2 = k_uM2.Sample(samplerk_uM2, uw);
    float2 param = p;
    float4 g = f_gInfo(param);
    float vd = distance(P, k_uCam);
    float cav = wn.z - 0.5f;
    float sl = 1.0f - N.y;
    float h = P.y;
    float2 param_1 = p * 1.10000002384185791015625f;
    float2 param_2 = p * 3.7000000476837158203125f;
    float nz = ((g.z - 0.5f) * 0.800000011920928955078125f) + ((((f_vnoise(param_1) - 0.5f) * 0.60000002384185791015625f) + ((f_vnoise(param_2) - 0.5f) * 0.5f)) * exp((-vd) * 0.008000000379979610443115234375f));
    float cl = smoothstep(0.23499999940395355224609375f, 0.3300000131130218505859375f, (sl + (nz * 0.070000000298023223876953125f)) - (cav * 0.0500000007450580596923828125f));
    float ro = smoothstep(0.100000001490116119384765625f, 0.20999999344348907470703125f, ((sl + (nz * 0.07999999821186065673828125f)) + (cav * 0.100000001490116119384765625f)) + ((g.x - 0.5f) * 0.0599999986588954925537109375f)) * (1.0f - cl);
    float sand = 1.0f - smoothstep(1.89999997615814208984375f, 2.7999999523162841796875f, h + (nz * 0.89999997615814208984375f));
    float land = (1.0f - cl) * (1.0f - ro);
    float pa = smoothstep(0.25f, 0.75f, m2.x + (nz * 0.3499999940395355224609375f));
    float ash = smoothstep(0.3499999940395355224609375f, 0.62000000476837158203125f, m1.z + (nz * 0.4000000059604644775390625f));
    float su = smoothstep(0.3499999940395355224609375f, 0.699999988079071044921875f, m2.y + (nz * 0.449999988079071044921875f));
    float fo = smoothstep(0.300000011920928955078125f, 0.7200000286102294921875f, m1.x + (nz * 0.5f));
    float bi = smoothstep(0.2800000011920928955078125f, 0.660000026226043701171875f, m1.y + (nz * 0.5f));
    float2 param_3 = (p * 0.0900000035762786865234375f) + 9.0f.xx;
    float _2074 = f_fbm(param_3);
    float pe = smoothstep(0.550000011920928955078125f, 0.800000011920928955078125f, _2074 + (nz * 0.300000011920928955078125f)) * 0.89999997615814208984375f;
    float bed = smoothstep(0.550000011920928955078125f, 0.949999988079071044921875f, m2.z) * smoothstep(2.0f, 4.5f, h);
    float w[12];
    w[0] = ((sand * (1.0f - pe)) * (1.0f - cl)) * (1.0f - (0.60000002384185791015625f * ro));
    w[1] = ((sand * pe) * (1.0f - cl)) + ((bed * land) * 0.89999997615814208984375f);
    float in_ = (1.0f - sand) * (1.0f - (bed * 0.89999997615814208984375f));
    float un = ((1.0f - ash) * (1.0f - su)) * (1.0f - pa);
    w[2] = (((land * in_) * un) * (1.0f - fo)) * (1.0f - bi);
    w[3] = ((((land * in_) * un) * fo) * (1.0f - bi)) * (1.0f - smoothstep(0.449999988079071044921875f, 0.60000002384185791015625f, g.y));
    w[5] = ((((land * in_) * un) * fo) * (1.0f - bi)) * smoothstep(0.449999988079071044921875f, 0.60000002384185791015625f, g.y);
    w[4] = ((land * in_) * un) * bi;
    float mo = (smoothstep(0.449999988079071044921875f, 0.75f, (((m2.z * 0.800000011920928955078125f) + (m1.x * 0.5f)) + (g.x * 0.3499999940395355224609375f)) - (N.z * 0.20000000298023223876953125f)) * (1.0f - ash)) * smoothstep(130.0f, 70.0f, h);
    w[6] = cl * (1.0f - (mo * 0.449999988079071044921875f));
    w[7] = ((ro * (1.0f - mo)) * (1.0f - (0.75f * sand))) * (1.0f - (ash * 0.5f));
    w[11] = ((ro * mo) * (1.0f - (0.75f * sand))) + ((cl * mo) * 0.449999988079071044921875f);
    w[8] = (((land * in_) * ash) * (1.0f - pa)) + ((ro * ash) * 0.5f);
    w[9] = (land * in_) * pa;
    w[10] = (((land * in_) * su) * (1.0f - ash)) * (1.0f - pa);
    int a = 0;
    int b = 0;
    int c = 0;
    float wa = -1.0f;
    float wb = -1.0f;
    float wc = -1.0f;
    for (int i = 0; i < 12; i++)
    {
        float v = w[i];
        if (v > wa)
        {
            wc = wb;
            c = b;
            wb = wa;
            b = a;
            wa = v;
            a = i;
        }
        else
        {
            if (v > wb)
            {
                wc = wb;
                c = b;
                wb = v;
                b = i;
            }
            else
            {
                if (v > wc)
                {
                    wc = v;
                    c = i;
                }
            }
        }
    }
    float3 al = 0.0f.xxx;
    float3 nn = 0.0f.xxx;
    float ru = 0.0f;
    float W = 0.0f;
    float mxh = 0.0f;
    float3 px = ddx(P);
    float3 py = ddy(P);
    int _2338[3] = { a, b, c };
    int id[3] = _2338;
    float _2345[3] = { wa, wb, wc };
    float ww[3] = _2345;
    float4 cA[3];
    float4 cN[3];
    float3 cD[3];
    float2 _2461;
    float2 _2484;
    float4 A;
    float4 B;
    float3 D;
    float3 _2540;
    float2 _2577;
    float2 _2600;
    float3 _2660;
    float2 _2744;
    float2 _2771;
    float2 _2797;
    float3 _2875;
    float2 _3060;
    float2 _3102;
    float2 _3123;
    for (int i_1 = 0; i_1 < 3; i_1++)
    {
        cA[i_1] = 0.0f.xxxx;
        cN[i_1] = 0.0f.xxxx;
        cD[i_1] = 0.0f.xxx;
        if (ww[i_1] < 0.0199999995529651641845703125f)
        {
            continue;
        }
        int l = id[i_1];
        float s = 1.0f / f_2388[l];
        bool _2395 = l == 6;
        bool _2407;
        if (!_2395)
        {
            _2407 = ((l == 7) || (l == 11)) && (sl > 0.20000000298023223876953125f);
        }
        else
        {
            _2407 = _2395;
        }
        if (_2407)
        {
            float2 q = abs(N.xz);
            q = pow(q, 3.0f.xx);
            q /= ((q.x + q.y) + 9.9999997473787516355514526367188e-05f).xx;
            float2 u1 = float2(P.z, -P.y) * s;
            float2 u2 = float2(P.x, -P.y) * s;
            float kk = smoothstep(0.4199999868869781494140625f, 0.579999983310699462890625f, q.x);
            bool2 _2455 = (q.x > 0.5f).xx;
            float2 u = float2(_2455.x ? u1.x : u2.x, _2455.y ? u1.y : u2.y);
            if (q.x > 0.5f)
            {
                _2461 = float2(px.z, -px.y);
            }
            else
            {
                _2461 = float2(px.x, -px.y);
            }
            float2 gx = _2461 * s;
            if (q.x > 0.5f)
            {
                _2484 = float2(py.z, -py.y);
            }
            else
            {
                _2484 = float2(py.x, -py.y);
            }
            float2 gy = _2484 * s;
            A = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(u, float(l)), gx, gy), k_G_uTA);
            B = k_Renk(k_uTN.SampleGrad(samplerk_uTN, float3(u, float(l)), gx, gy), k_G_uTN);
            float2 t = (B.xy * 2.0f) - 1.0f.xx;
            if (q.x > 0.5f)
            {
                _2540 = float3(0.0f, t.y, t.x);
            }
            else
            {
                _2540 = float3(t.x, t.y, 0.0f);
            }
            D = _2540;
            float f = min(q.x, q.y);
            if (f > 0.300000011920928955078125f)
            {
                bool2 _2571 = (q.x > 0.5f).xx;
                float2 v_1 = float2(_2571.x ? u2.x : u1.x, _2571.y ? u2.y : u1.y);
                if (q.x > 0.5f)
                {
                    _2577 = float2(px.x, -px.y);
                }
                else
                {
                    _2577 = float2(px.z, -px.y);
                }
                float2 hx = _2577 * s;
                if (q.x > 0.5f)
                {
                    _2600 = float2(py.x, -py.y);
                }
                else
                {
                    _2600 = float2(py.z, -py.y);
                }
                float2 hy = _2600 * s;
                float m = smoothstep(0.300000011920928955078125f, 0.5f, f) * 0.5f;
                float4 A2 = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(v_1, float(l)), hx, hy), k_G_uTA);
                float4 B2 = k_Renk(k_uTN.SampleGrad(samplerk_uTN, float3(v_1, float(l)), hx, hy), k_G_uTN);
                A = lerp(A, A2, m.xxxx);
                float2 t2 = (B2.xy * 2.0f) - 1.0f.xx;
                if (q.x > 0.5f)
                {
                    _2660 = float3(t2.x, t2.y, 0.0f);
                }
                else
                {
                    _2660 = float3(0.0f, t2.y, t2.x);
                }
                D = lerp(D, _2660, m.xxx);
                B = lerp(B, B2, m.xxxx);
            }
        }
        else
        {
            float2 u_1 = p * s;
            float2 gx_1 = px.xz * s;
            float2 gy_1 = py.xz * s;
            A = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(u_1, float(l)), gx_1, gy_1), k_G_uTA);
            B = k_Renk(k_uTN.SampleGrad(samplerk_uTN, float3(u_1, float(l)), gx_1, gy_1), k_G_uTN);
            float2 t_1 = (B.xy * 2.0f) - 1.0f.xx;
            D = float3(t_1.x, 0.0f, -t_1.y);
        }
        if (l == 6)
        {
            float2 q_1 = abs(N.xz);
            if (q_1.x > q_1.y)
            {
                _2744 = float2(P.z, -P.y);
            }
            else
            {
                _2744 = float2(P.x, -P.y);
            }
            float2 u_2 = (_2744 * s) * 5.30000019073486328125f;
            if (q_1.x > q_1.y)
            {
                _2771 = float2(px.z, -px.y);
            }
            else
            {
                _2771 = float2(px.x, -px.y);
            }
            float2 gx_2 = (_2771 * s) * 5.30000019073486328125f;
            if (q_1.x > q_1.y)
            {
                _2797 = float2(py.z, -py.y);
            }
            else
            {
                _2797 = float2(py.x, -py.y);
            }
            float2 gy_2 = (_2797 * s) * 5.30000019073486328125f;
            float k5 = smoothstep(60.0f, 8.0f, vd);
            if (k5 > 0.0f)
            {
                float4 A5 = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(u_2, 11.0f), gx_2, gy_2), k_G_uTA);
                float4 B5 = k_Renk(k_uTN.SampleGrad(samplerk_uTN, float3(u_2, 7.0f), gx_2, gy_2), k_G_uTN);
                float lu = dot(A5.xyz, float3(0.300000011920928955078125f, 0.5f, 0.20000000298023223876953125f));
                float4 _2855 = A;
                float3 _2857 = _2855.xyz * lerp(1.0f, clamp(lu * 5.19999980926513671875f, 0.449999988079071044921875f, 1.7000000476837158203125f), k5 * 0.4199999868869781494140625f);
                A.x = _2857.x;
                A.y = _2857.y;
                A.z = _2857.z;
                float2 t5 = (B5.xy * 2.0f) - 1.0f.xx;
                if (q_1.x > q_1.y)
                {
                    _2875 = float3(0.0f, t5.y, t5.x);
                }
                else
                {
                    _2875 = float3(t5.x, t5.y, 0.0f);
                }
                D += ((_2875 * k5) * 0.75f);
                B.w = lerp(B.w, B5.w, 0.3499999940395355224609375f * k5);
            }
            float2 param_4 = p * 0.0130000002682209014892578125f;
            float _2908 = f_fbm(param_4);
            float2 param_5 = p * 0.0599999986588954925537109375f;
            float _2914 = f_fbm(param_5);
            float wv = (_2908 * 17.0f) + (_2914 * 3.2000000476837158203125f);
            float2 param_6 = (p * 0.007000000216066837310791015625f) + 3.099999904632568359375f.xx;
            float bw = lerp(0.17000000178813934326171875f, 0.439999997615814208984375f, f_vnoise(param_6));
            float2 param_7 = ((p * 0.010999999940395355224609375f) + (P.y * 0.0170000009238719940185546875f).xx) + 9.0f.xx;
            float _2941 = f_fbm(param_7);
            float ba = smoothstep(0.300000011920928955078125f, 0.62000000476837158203125f, _2941);
            float hy_1 = P.y + dot(p, float2(0.10999999940395355224609375f, -0.070000000298023223876953125f));
            float2 param_8 = float2((hy_1 * bw) + (wv * 0.550000011920928955078125f), dot(p, float2(0.0430000014603137969970703125f, 0.0309999994933605194091796875f)));
            float _2966 = f_fbm(param_8);
            float st = _2966;
            float2 param_9 = float2((hy_1 * 2.2999999523162841796875f) + (wv * 2.400000095367431640625f), (p.x * 0.0900000035762786865234375f) + (p.y * 0.070000000298023223876953125f));
            float s2 = f_vnoise(param_9);
            float2 param_10 = (p * 0.085000000894069671630859375f) + float2(P.y * 0.10999999940395355224609375f, (-P.y) * 0.070000000298023223876953125f);
            float _2997 = f_fbm(param_10);
            float gn = _2997;
            float4 _3014 = A;
            float3 _3016 = _3014.xyz * ((lerp(1.0f, lerp(0.60000002384185791015625f, 1.39999997615814208984375f, st), lerp(0.300000011920928955078125f, 1.0f, ba)) * lerp(1.0f, lerp(0.839999973773956298828125f, 1.13999998569488525390625f, s2), ba * 0.800000011920928955078125f)) * lerp(0.800000011920928955078125f, 1.2000000476837158203125f, gn));
            A.x = _3016.x;
            A.y = _3016.y;
            A.z = _3016.z;
            float2 param_11 = ((p * 0.0170000009238719940185546875f) + (P.y * 0.02999999932944774627685546875f).xx) + 4.0f.xx;
            float _3034 = f_fbm(param_11);
            float ru5 = smoothstep(0.5f, 0.680000007152557373046875f, _3034);
            float4 _3036 = A;
            float4 _3038 = A;
            float3 _3046 = lerp(_3036.xyz, _3038.xyz * float3(1.41999995708465576171875f, 0.980000019073486328125f, 0.800000011920928955078125f), (ru5 * 0.5f).xxx);
            A.x = _3046.x;
            A.y = _3046.y;
            A.z = _3046.z;
        }
        if (i_1 == 0)
        {
            if (l == 6)
            {
                _3060 = float2(P.x + P.z, -P.y);
            }
            else
            {
                _3060 = float2((p.x * 0.800000011920928955078125f) - (p.y * 0.60000002384185791015625f), (p.x * 0.60000002384185791015625f) + (p.y * 0.800000011920928955078125f));
            }
            float2 u_3 = (_3060 * s) * 0.20999999344348907470703125f;
            if (l == 6)
            {
                _3102 = float2(px.x + px.z, -px.y);
            }
            else
            {
                _3102 = px.xz;
            }
            if (l == 6)
            {
                _3123 = float2(py.x + py.z, -py.y);
            }
            else
            {
                _3123 = py.xz;
            }
            float3 f_1 = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(u_3, float(l)), (_3102 * s) * 0.20999999344348907470703125f, (_3123 * s) * 0.20999999344348907470703125f), k_G_uTA).xyz;
            float4 _3144 = A;
            float4 _3148 = A;
            float3 _3158 = lerp(_3144.xyz, (f_1 * 0.60000002384185791015625f) + (_3148.xyz * 0.4000000059604644775390625f), (0.3499999940395355224609375f + (0.449999988079071044921875f * smoothstep(12.0f, 70.0f, vd))).xxx);
            A.x = _3158.x;
            A.y = _3158.y;
            A.z = _3158.z;
        }
        float4 _3195 = A;
        float3 _3197 = _3195.xyz * f_3189[l];
        A.x = _3197.x;
        A.y = _3197.y;
        A.z = _3197.z;
        if (l == 2)
        {
            float2 param_12 = p;
            float4 param_13 = g;
            float4 param_14 = m1;
            float4 param_15 = m2;
            float param_16 = h;
            float4 _3219 = A;
            float3 _3221 = _3219.xyz * f_grassTint(param_12, param_13, param_14, param_15, param_16);
            A.x = _3221.x;
            A.y = _3221.y;
            A.z = _3221.z;
        }
        if (l == 10)
        {
            float4 _3232 = A;
            float4 _3239 = A;
            float3 _3245 = lerp(dot(_3232.xyz, float3(0.300000011920928955078125f, 0.5f, 0.20000000298023223876953125f)).xxx * float3(1.15999996662139892578125f, 1.0f, 0.800000011920928955078125f), _3239.xyz, (0.449999988079071044921875f + (0.550000011920928955078125f * su)).xxx);
            A.x = _3245.x;
            A.y = _3245.y;
            A.z = _3245.z;
            float4 _3252 = A;
            float4 _3254 = A;
            float3 _3265 = lerp(_3252.xyz, (_3254.xyz * float3(1.9500000476837158203125f, 1.7799999713897705078125f, 1.2000000476837158203125f)) + float3(0.02999999932944774627685546875f, 0.0280000008642673492431640625f, 0.008000000379979610443115234375f), su.xxx);
            A.x = _3265.x;
            A.y = _3265.y;
            A.z = _3265.z;
        }
        if (l == 4)
        {
            float4 _3276 = A;
            float4 _3278 = A;
            float3 _3286 = lerp(_3276.xyz, _3278.xyz * float3(1.25f, 0.85000002384185791015625f, 0.5f), (g.y * 0.60000002384185791015625f).xxx);
            A.x = _3286.x;
            A.y = _3286.y;
            A.z = _3286.z;
        }
        cA[i_1] = A;
        cN[i_1] = B;
        cD[i_1] = D;
        mxh = max(mxh, ww[i_1] + (B.w * 0.800000011920928955078125f));
    }
    for (int i_2 = 0; i_2 < 3; i_2++)
    {
        float k = max(((ww[i_2] + (cN[i_2].w * 0.800000011920928955078125f)) - mxh) + 0.300000011920928955078125f, 0.0f);
        if (ww[i_2] < 0.0199999995529651641845703125f)
        {
            k = 0.0f;
        }
        al += (cA[i_2].xyz * k);
        ru += (cA[i_2].w * k);
        nn += (cD[i_2] * k);
        W += k;
    }
    W = max(W, 9.9999997473787516355514526367188e-05f);
    al /= W.xxx;
    ru /= W;
    nn /= W.xxx;
    float4 rd = k_uRd.Sample(samplerk_uRd, uw);
    float rk = rd.x * 12.0f;
    float asph = 0.0f;
    if (rk < 6.0f)
    {
        float2 param_17 = p * 0.550000011920928955078125f;
        float n1 = f_vnoise(param_17);
        float2 param_18 = p * 2.2999999523162841796875f;
        float n2 = f_vnoise(param_18);
        float2 param_19 = p * 7.099999904632568359375f;
        float n3 = f_vnoise(param_19);
        float2 param_20 = (p * 0.189999997615814208984375f) + 7.0f.xx;
        float _3417 = f_fbm(param_20);
        float lo = _3417;
        float ed = (((2.7799999713897705078125f + ((n1 - 0.5f) * 0.699999988079071044921875f)) + ((n2 - 0.5f) * 0.3400000035762786865234375f)) + ((n3 - 0.5f) * 0.119999997317790985107421875f)) - ((1.0f - rd.w) * (1.2000000476837158203125f + (2.400000095367431640625f * n1)));
        asph = smoothstep(ed + 0.0500000007450580596923828125f, ed - 0.070000000298023223876953125f, rk);
        float hole = smoothstep(0.60000002384185791015625f, 0.63999998569488525390625f, ((lo + ((n2 - 0.5f) * 0.1599999964237213134765625f)) + ((n3 - 0.5f) * 0.0500000007450580596923828125f)) + ((1.0f - rd.w) * 0.1599999964237213134765625f));
        asph *= (1.0f - hole);
        float rim = (smoothstep(0.100000001490116119384765625f, 0.0f, abs(rk - ed) - 0.0199999995529651641845703125f) * 0.5f) + (smoothstep(0.550000011920928955078125f, 0.60000002384185791015625f, (lo + ((n2 - 0.5f) * 0.1599999964237213134765625f)) + ((n3 - 0.5f) * 0.0500000007450580596923828125f)) * 0.3499999940395355224609375f);
        if (asph > 0.0040000001899898052215576171875f)
        {
            float s_1 = 0.322580635547637939453125f;
            float2 u_4 = p * s_1;
            float4 A_1 = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(u_4, 12.0f), px.xz * s_1, py.xz * s_1), k_G_uTA);
            float4 B_1 = k_Renk(k_uTN.SampleGrad(samplerk_uTN, float3(u_4, 12.0f), px.xz * s_1, py.xz * s_1), k_G_uTN);
            float2 u2_1 = ((float2(p.y, -p.x) * s_1) * 0.37000000476837158203125f) + 0.300000011920928955078125f.xx;
            float3 A2_1 = k_Renk(k_uTA.SampleGrad(samplerk_uTA, float3(u2_1, 12.0f), (float2(px.z, -px.x) * s_1) * 0.37000000476837158203125f, (float2(py.z, -py.x) * s_1) * 0.37000000476837158203125f), k_G_uTA).xyz;
            float3 c_1 = lerp(A_1.xyz, (A2_1 * 0.550000011920928955078125f) + (A_1.xyz * 0.449999988079071044921875f), (0.4000000059604644775390625f + (0.300000011920928955078125f * smoothstep(8.0f, 50.0f, vd))).xxx);
            c_1 *= (float3(0.60000002384185791015625f, 0.584999978542327880859375f, 0.560000002384185791015625f) * ((0.7400000095367431640625f + (0.5f * lo)) + (0.1599999964237213134765625f * n1)));
            float sd = (rd.y - 0.5f) * 8.0f;
            float q_2 = abs(abs(sd) - 1.37999999523162841796875f) - 0.7200000286102294921875f;
            c_1 *= lerp(1.0f, 0.800000011920928955078125f, exp(((-q_2) * q_2) * 9.0f));
            float2 param_21 = (p * 0.310000002384185791015625f) + 40.0f.xx;
            float oil = smoothstep(0.62000000476837158203125f, 0.7799999713897705078125f, f_vnoise(param_21)) * exp((-pow(abs(sd) - 1.39999997615814208984375f, 2.0f)) * 2.2000000476837158203125f);
            c_1 *= (1.0f - (0.4199999868869781494140625f * oil));
            float2 param_22 = (p * 0.4199999868869781494140625f) + 3.0f.xx;
            float _3644 = f_fbm(param_22);
            float2 param_23 = (p * 1.14999997615814208984375f) + 11.0f.xx;
            float _3657 = f_fbm(param_23);
            float cr = pow(1.0f - abs((_3644 * 2.0f) - 1.0f), 26.0f) + (pow(1.0f - abs((_3657 * 2.0f) - 1.0f), 34.0f) * 0.550000011920928955078125f);
            cr *= smoothstep(0.36000001430511474609375f, 0.560000002384185791015625f, lo + ((n2 - 0.5f) * 0.20000000298023223876953125f));
            c_1 *= (1.0f - (0.7200000286102294921875f * clamp(cr, 0.0f, 1.0f)));
            float ds = (smoothstep(0.085000000894069671630859375f, 0.054999999701976776123046875f, abs(sd + ((n1 - 0.5f) * 0.039999999105930328369140625f))) * smoothstep(0.4000000059604644775390625f, 0.519999980926513671875f, rd.z)) * rd.w;
            ds *= (smoothstep(0.4000000059604644775390625f, 0.7200000286102294921875f, ((n3 * 0.5f) + (n2 * 0.4000000059604644775390625f)) + (n1 * 0.300000011920928955078125f)) * 0.550000011920928955078125f);
            c_1 = lerp(c_1, float3(0.5f, 0.4749999940395355224609375f, 0.4099999964237213134765625f), ds.xxx);
            float2 param_24 = (p * 0.3300000131130218505859375f) + 21.0f.xx;
            float _3730 = f_fbm(param_24);
            float di = clamp((smoothstep(1.7000000476837158203125f, 3.0f, rk + ((n2 - 0.5f) * 1.10000002384185791015625f)) * 0.75f) + (smoothstep(0.5f, 0.660000026226043701171875f, _3730) * 0.550000011920928955078125f), 0.0f, 1.0f);
            c_1 = lerp(c_1, al * 1.019999980926513671875f, (di * 0.7200000286102294921875f).xxx);
            c_1 = lerp(c_1, (c_1 * 0.550000011920928955078125f) + float3(0.02999999932944774627685546875f, 0.03599999845027923583984375f, 0.0130000002682209014892578125f), (((smoothstep(0.449999988079071044921875f, 0.85000002384185791015625f, (m1.x + (m2.z * 0.4000000059604644775390625f)) + (g.x * 0.300000011920928955078125f)) * smoothstep(1.5f, 2.900000095367431640625f, rk + ((n1 - 0.5f) * 1.39999997615814208984375f))) * smoothstep(0.4199999868869781494140625f, 0.62000000476837158203125f, ((n2 * 0.5f) + (n3 * 0.300000011920928955078125f)) + (n1 * 0.25f))) * 0.75f).xxx);
            c_1 *= (1.0f - (rim * 0.3499999940395355224609375f));
            float2 t_2 = (B_1.xy * 2.0f) - 1.0f.xx;
            float3 D_1 = float3(t_2.x, 0.0f, -t_2.y) * 0.89999997615814208984375f;
            al = lerp(al, c_1, asph.xxx);
            nn = lerp(nn, D_1, asph.xxx);
            ru = lerp(ru, lerp(A_1.w * 0.920000016689300537109375f, 0.949999988079071044921875f, di), asph);
            cav *= (1.0f - asph);
        }
    }
    al *= ((0.800000011920928955078125f + (0.4199999868869781494140625f * g.x)) + (0.2199999988079071044921875f * (g.y - 0.5f)));
    al *= (1.0f + (cav * 0.5f));
    float wet = (smoothstep(1.14999997615814208984375f, 0.25f, h + (nz * 0.60000002384185791015625f)) * step(h, 3.0f)) + (bed * 0.5f);
    al *= lerp(1.0f, 0.5f, clamp(wet, 0.0f, 1.0f));
    ru = lerp(ru, 0.2800000011920928955078125f, clamp(wet, 0.0f, 1.0f) * 0.85000002384185791015625f);
    float crg = smoothstep(95.0f, 55.0f, distance(p, float2(-70.0f, -300.0f))) * step(120.0f, h);
    float3 em = 0.0f.xxx;
    if (crg > 0.0f)
    {
        float2 param_25 = p * 0.12999999523162841796875f;
        float _3883 = f_fbm(param_25);
        float2 param_26 = (p * 0.4099999964237213134765625f) + 5.0f.xx;
        float _3895 = f_fbm(param_26);
        float cr_1 = pow(1.0f - abs((_3883 * 2.0f) - 1.0f), 30.0f) + (pow(1.0f - abs((_3895 * 2.0f) - 1.0f), 44.0f) * 0.5f);
        float2 param_27 = (p * 0.0500000007450580596923828125f) + 3.0f.xx;
        float _3909 = f_fbm(param_27);
        cr_1 *= smoothstep(0.4199999868869781494140625f, 0.62000000476837158203125f, _3909);
        float ht = smoothstep(30.0f, 5.0f, distance(p, float2(-70.0f, -300.0f)));
        em = (((k_uLava * cr_1) * crg) * (0.17000000178813934326171875f + (0.449999988079071044921875f * ht))) * (0.75f + (0.25f * sin((k_uTime * 0.699999988079071044921875f) + (g.z * 9.0f))));
        al *= lerp(1.0f, 0.4000000059604644775390625f, crg);
    }
    float3 Nn = normalize(N + (nn * lerp(0.949999988079071044921875f, 0.449999988079071044921875f, smoothstep(20.0f, 160.0f, vd))));
    f_Surf s_2;
    s_2.P = P;
    s_2.N = Nn;
    s_2.V = normalize(k_uCam - P);
    s_2.alb = al;
    s_2.rough = ru;
    s_2.metal = 0.0f;
    float2 param_28 = p;
    float4 param_29 = g;
    float4 param_30 = m1;
    float4 param_31 = m2;
    float param_32 = h;
    float param_33 = N.y;
    float2 param_34 = p;
    s_2.ao = clamp(0.86000001430511474609375f + (cav * 0.89999997615814208984375f), 0.0f, 1.0f) * (1.0f - ((((0.4600000083446502685546875f * (1.0f - asph)) * f_grassDen(param_28, param_29, param_30, param_31, param_32, param_33)) * f_grassMask(param_34)) * smoothstep(80.0f, 20.0f, vd)));
    s_2.trans = 0.0f;
    s_2.vd = vd;
    s_2.sky = 1.0f;
    s_2.spec = lerp(0.1599999964237213134765625f, 1.0f, clamp(wet + (k_uWet * 0.800000011920928955078125f), 0.0f, 1.0f)) * smoothstep(-0.300000011920928955078125f, 0.0199999995529651641845703125f, P.y);
    s_2.emis = em;
    float3 param_35 = s_2.alb;
    float param_36 = s_2.rough;
    float param_37 = s_2.metal;
    float3 param_38 = P;
    float3 param_39 = N;
    float param_40 = 1.0f;
    f_weather(param_35, param_36, param_37, param_38, param_39, param_40);
    s_2.alb = param_35;
    s_2.rough = param_36;
    s_2.metal = param_37;
    if (k_uWet > 0.300000011920928955078125f)
    {
        float2 param_41 = p * 0.5f;
        float _4052 = f_fbm(param_41);
        float pd = (smoothstep(0.519999980926513671875f, 0.439999997615814208984375f, _4052) * smoothstep(0.0599999986588954925537109375f, 0.0f, sl)) * smoothstep(0.300000011920928955078125f, 1.0f, k_uWet);
        s_2.rough = lerp(s_2.rough, 0.0500000007450580596923828125f, pd);
        s_2.N = normalize(lerp(s_2.N, float3(0.0f, 1.0f, 0.0f), (pd * 0.89999997615814208984375f).xxx));
        s_2.alb *= (1.0f - (0.3499999940395355224609375f * pd));
    }
    f_Surf param_42 = s_2;
    f_o = f_shade(param_42);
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
    f_vP = i.vP;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
