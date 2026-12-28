// Made by a tool out of the game's own shader texts, do not edit. WIND TREE INST
Shader "Hidden/Korada/k_96a836dda430ac40"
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

float k_uTime;

float3 k_uWind;

float3 k_uCam;

float k_uFrame;

float k_uWet;

float k_uAshOn;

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

float4 k_uSpP;

float4 k_uSpD;

float4 k_uSpC;

Texture2DArray<float4> k_uA; SamplerState samplerk_uA;

Texture2DArray<float4> k_uB; SamplerState samplerk_uB;

Texture2DArray<float4> k_uFA; SamplerState samplerk_uFA;

Texture2DArray<float4> k_uFB; SamplerState samplerk_uFB;

float k_G_uA;

float k_G_uB;

float k_G_uFA;

float k_G_uFB;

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
ByteAddressBuffer k_B_normal; float4 k_I_normal, k_V_normal;
ByteAddressBuffer k_B_uv; float4 k_I_uv, k_V_uv;
ByteAddressBuffer k_B_layer; float4 k_I_layer, k_V_layer;
ByteAddressBuffer k_B_color; float4 k_I_color, k_V_color;
ByteAddressBuffer k_B_iA; float4 k_I_iA, k_V_iA;
ByteAddressBuffer k_B_iQ; float4 k_I_iQ, k_V_iQ;
ByteAddressBuffer k_B_iT; float4 k_I_iT, k_V_iT;
ByteAddressBuffer k_B_iM; float4 k_I_iM, k_V_iM;

#ifdef K_YEDEK
#define k_F_position uint(k_I_position.z)
#define k_F_normal uint(k_I_normal.z)
#define k_F_uv uint(k_I_uv.z)
#define k_F_layer uint(k_I_layer.z)
#define k_F_color uint(k_I_color.z)
#define k_F_iA uint(k_I_iA.z)
#define k_F_iQ uint(k_I_iQ.z)
#define k_F_iT uint(k_I_iT.z)
#define k_F_iM uint(k_I_iM.z)
#else
#define k_F_position 3u
#define k_F_normal 28u
#define k_F_uv 2u
#define k_F_layer 17u
#define k_F_color 12u
#define k_F_iA 4u
#define k_F_iQ 4u
#define k_F_iT 12u
#define k_F_iM 12u
#endif

struct k_Mid { float4 k_pos : SV_Position; float3 vP : TEXCOORD0; float3 vN : TEXCOORD1; float2 vUv : TEXCOORD2; nointerpolation float vL : TEXCOORD3; float4 vC : TEXCOORD4; float4 vT : TEXCOORD5; nointerpolation float4 vM : TEXCOORD6; float3 vR : TEXCOORD7; float vSh : TEXCOORD8; };

static float4 v_gl_Position;

static float3 v_position;

static float4 v_normal;

static float2 v_vUv;

static float2 v_uv;

static float v_vL;

static float v_layer;

static float4 v_vC;

static float4 v_color;

static float4 v_vT;

static float4 v_vM;

static float3 v_vR;

static float v_vSh;

static float4 v_iA;

static float4 v_iQ;

static float4 v_iT;

static float4 v_iM;

static float3 v_vP;

static float3 v_vN;

static float4x4 v_projectionMatrix;

static float4x4 v_viewMatrix;

float3 v_qrot(float4 q, float3 v)
{
    float3 t = cross(q.xyz, v) * 2.0f;
    return (v + (t * q.w)) + cross(q.xyz, t);
}

void v_k_main()
{
    float3 p = v_position;
    float3 n = v_normal.xyz;
    v_vUv = v_uv;
    v_vL = v_layer;
    v_vC = v_color;
    v_vT = float4(0.5f, 0.5f, 0.5f, 1.0f);
    v_vM = float4(1.0f, 0.0f, 0.0f, 0.0f);
    v_vR = p;
    v_vSh = 0.0f;
    float4 A = v_iA;
    float4 Q = v_iQ;
    v_vT = v_iT;
    v_vM = v_iM;
    float ph = dot(A.xz, float2(0.12999999523162841796875f, 0.17000000178813934326171875f));
    float gu = (0.550000011920928955078125f + (0.449999988079071044921875f * sin((k_uTime * 0.89999997615814208984375f) + (ph * 1.2999999523162841796875f)))) + (0.3499999940395355224609375f * sin((k_uTime * 2.2999999523162841796875f) + (ph * 3.099999904632568359375f)));
    float hh = max(p.y, 0.0f);
    float bend = (((((hh * hh) * 0.0004199999966658651828765869140625f) * k_uWind.z) * gu) * v_color.z) * 4.0f;
    float4 param = float4(-Q.xyz, Q.w);
    float3 param_1 = float3(k_uWind.x, 0.0f, k_uWind.y);
    float3 wl = v_qrot(param, param_1);
    p += (wl * bend);
    float fl = v_color.w * k_uWind.z;
    p += ((((((wl * 0.60000002384185791015625f) + float3(0.0f, 0.5f, 0.0f)) * fl) * 0.10999999940395355224609375f) * sin(((k_uTime * (3.099999904632568359375f + (v_color.y * 2.0f))) + dot(v_position, float3(2.099999904632568359375f, 1.7000000476837158203125f, 2.599999904632568359375f))) + (ph * 5.0f))) + (((float3(0.0f, 1.0f, 0.0f) * fl) * 0.02999999932944774627685546875f) * sin((k_uTime * 7.30000019073486328125f) + dot(v_position, float3(9.1000003814697265625f, 5.30000019073486328125f, 7.69999980926513671875f)))));
    float4 param_2 = Q;
    float3 param_3 = p * A.w;
    float3 P = A.xyz + v_qrot(param_2, param_3);
    float4 param_4 = Q;
    float3 param_5 = n;
    float3 N = v_qrot(param_4, param_5);
    v_vP = P;
    v_vN = N;
    v_gl_Position = mul(float4(P, 1.0f), mul(v_viewMatrix, v_projectionMatrix));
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
    v_normal = k_Get(k_B_normal, k_I_normal, k_V_normal, k_F_normal, k_vid, k_iid).xyzw;
    v_uv = k_Get(k_B_uv, k_I_uv, k_V_uv, k_F_uv, k_vid, k_iid).xy;
    v_layer = k_Get(k_B_layer, k_I_layer, k_V_layer, k_F_layer, k_vid, k_iid).x;
    v_color = k_Get(k_B_color, k_I_color, k_V_color, k_F_color, k_vid, k_iid).xyzw;
    v_iA = k_Get(k_B_iA, k_I_iA, k_V_iA, k_F_iA, k_vid, k_iid).xyzw;
    v_iQ = k_Get(k_B_iQ, k_I_iQ, k_V_iQ, k_F_iQ, k_vid, k_iid).xyzw;
    v_iT = k_Get(k_B_iT, k_I_iT, k_V_iT, k_F_iT, k_vid, k_iid).xyzw;
    v_iM = k_Get(k_B_iM, k_I_iM, k_V_iM, k_F_iM, k_vid, k_iid).xyzw;
    v_vert_main();
    k_Mid o; float4 p = v_gl_Position; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);
    o.vP = v_vP;
    o.vN = v_vN;
    o.vUv = v_vUv;
    o.vL = v_vL;
    o.vC = v_vC;
    o.vT = v_vT;
    o.vM = v_vM;
    o.vR = v_vR;
    o.vSh = v_vSh;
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

static float4 f_gl_FragCoord;

static bool f_gl_FrontFacing;

static float4 f_vM;

static float2 f_vUv;

static float3 f_vN;

static float3 f_vP;

static float4 f_vC;

static float f_vL;

static float4 f_vT;

static float4 f_o;

static float3 f_vR;

static float f_vSh;

static int f_uNL;

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

float3 f_perturb(float3 N, float3 P, float2 uv, float2 nxy)
{
    float3 p1 = ddx(P);
    float3 p2 = ddy(P);
    float2 u1 = ddx(uv);
    float2 u2 = ddy(uv);
    float3 a = cross(p2, N);
    float3 b = cross(N, p1);
    float3 T = (a * u1.x) + (b * u2.x);
    float3 B = (a * u1.y) + (b * u2.y);
    float m = max(dot(T, T), dot(B, B));
    if (m < 9.9999996826552253889678874634872e-21f)
    {
        return N;
    }
    m = rsqrt(m);
    float2 q = (nxy * 2.0f) - 1.0f.xx;
    return normalize((((T * m) * q.x) + ((B * m) * q.y)) + (N * sqrt(max(1.0f - dot(q, q), 0.0500000007450580596923828125f))));
}

float3 f_autumn(float3 c, float au, float h)
{
    if (au < 0.0199999995529651641845703125f)
    {
        return c;
    }
    float isL = smoothstep(-0.01200000010430812835693359375f, 0.0199999995529651641845703125f, c.y - (c.x * 0.939999997615814208984375f)) * smoothstep(0.0f, 0.02999999932944774627685546875f, c.y - c.z);
    float gr = dot(c, float3(0.3400000035762786865234375f, 0.5f, 0.1599999964237213134765625f));
    float3 e = lerp(float3(2.7000000476837158203125f, 0.699999988079071044921875f, 0.119999997317790985107421875f), float3(3.099999904632568359375f, 1.4500000476837158203125f, 0.20000000298023223876953125f), h.xxx);
    e = lerp(e, float3(2.2000000476837158203125f, 0.3300000131130218505859375f, 0.0900000035762786865234375f), (smoothstep(0.7200000286102294921875f, 0.949999988079071044921875f, au) * step(0.449999988079071044921875f, h)).xxx);
    return lerp(c, e * ((gr * 1.0499999523162841796875f) + 0.01200000010430812835693359375f), (isL * clamp(au * 1.60000002384185791015625f, 0.0f, 1.0f)).xxx);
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
    float2 _683 = abs(u - 0.5f.xx);
    if (all(bool2(_683.x < 0.4979999959468841552734375f.xx.x, _683.y < 0.4979999959468841552734375f.xx.y)))
    {
        s = clamp(((P.y - t.x) * t.y) + 0.5f, 0.0f, 1.0f);
    }
    float2 q = P.xz - ((k_uSunDir.xz / max(k_uSunDir.y, 0.119999997317790985107421875f).xx) * (P.y - 900.0f));
    float c = k_uCloudSh.SampleLevel(samplerk_uCloudSh, (q / k_uCloudPar.x.xx) + k_uCloudPar.yz, 0.0f).x;
    return s * lerp(1.0f, c, k_uCloudPar.w);
}

float f_shTap(float3 c, int i)
{
    float4 a = k_uShPar[i];
    float3 _278 = float3(a.xy + (c.xy * a.z), c.z);
    return k_Compare(k_uShTex, _278.xy, _278.z);
}

float f_shadowCsm(float3 P, float3 N, float vd)
{
    float2 param = f_gl_FragCoord.xy + (k_uFrame * 5.588237762451171875f).xx;
    float r = f_ign(param) * 6.283100128173828125f;
    float2 rt = float2(cos(r), sin(r));
    float _430;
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
        bool _405 = max(e.x, e.y) < 0.48500001430511474609375f;
        bool _411;
        if (_405)
        {
            _411 = c.z < 1.0f;
        }
        else
        {
            _411 = _405;
        }
        if (_411)
        {
            c.z -= (0.00039999998989515006542205810546875f + (0.000600000028498470783233642578125f * float(i)));
            float s = 0.0f;
            if (i == 0)
            {
                _430 = 1.7000000476837158203125f;
            }
            else
            {
                _430 = (i == 1) ? 1.25f : 1.0f;
            }
            float w = k_uShInf.y * _430;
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
    float3 c = mul(float4((P + (N * 0.25f)) + float3(0.0f, 0.3499999940395355224609375f, 0.0f), 1.0f), float4x4(float4(k_uShMat[12]), float4(k_uShMat[13]), float4(k_uShMat[14]), float4(k_uShMat[15]))).xyz;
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
    float2 _201;
    if (n.y >= 0.0f)
    {
        _201 = n.xz;
    }
    else
    {
        _201 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o_1 = _201;
    return (o_1 * 0.5f) + 0.5f.xx;
}

float3 f_irrad(float3 n)
{
    float3 param = n;
    float2 _747 = f_octE(param);
    return k_uIrr.SampleLevel(samplerk_uIrr, (_747 * 0.875f) + 0.0625f.xx, 0.0f).xyz;
}

float3 f_envMap(float3 r, float rough)
{
    float l = (rough * (1.7000000476837158203125f - (0.699999988079071044921875f * rough))) * 6.0f;
    float3 param = r;
    float2 _769 = f_octE(param);
    return k_uEnv.SampleLevel(samplerk_uEnv, _769, l).xyz;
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
    float2 _865 = f_octE(param);
    float3 in_ = k_uEnv.SampleLevel(samplerk_uEnv, _865, 3.5f).xyz * k_uFogB.y;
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
    float3 _1068 = f_ggx(param_4, param_5, param_6, param_7, param_8, param_9);
    float nl = param_9;
    float3 sp = _1068 * s.spec;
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
            float3 _1389 = f_ggx(param_16, param_17, param_18, param_19, param_20, param_21);
            float n2 = param_21;
            float3 s2 = _1389;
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
        bool _1472 = c > 0.0f;
        bool _1479;
        if (_1472)
        {
            _1479 = l_1 < k_uSpP.w;
        }
        else
        {
            _1479 = _1472;
        }
        if (_1479)
        {
            float3 param_22 = s.N;
            float3 param_23 = s.V;
            float3 param_24 = ld_1;
            float param_25 = a2;
            float3 param_26 = F0;
            float param_27;
            float3 _1497 = f_ggx(param_22, param_23, param_24, param_25, param_26, param_27);
            float n2_1 = param_27;
            float3 s2_1 = _1497;
            col += (((((((dif / 3.1415927410125732421875f.xxx) + s2_1) * n2_1) * k_uSpC.xyz) * c) * pow(clamp(1.0f - (l_1 / k_uSpP.w), 0.0f, 1.0f), 2.0f)) / ((q_2 * 0.0599999986588954925537109375f) + 1.0f).xxx);
        }
    }
    float3 tot = (col + am) + s.emis;
    float af = dot(am, 0.3300000131130218505859375f.xxx) / max(dot(tot, 0.3300000131130218505859375f.xxx), 9.9999997473787516355514526367188e-05f);
    float3 param_28 = tot;
    float3 param_29 = s.P;
    float param_30;
    float3 _1553 = f_fogApply(param_28, param_29, param_30);
    float T = param_30;
    float3 o_1 = _1553;
    return float4(o_1, clamp(af, 0.0f, 1.0f) * T);
}

void f_k_main()
{
    if (f_vM.x < 0.99500000476837158203125f)
    {
        float2 param = f_gl_FragCoord.xy + (k_uFrame * 3.099999904632568359375f).xx;
        float d = f_ign(param);
        bool _1835;
        if (f_vM.x > 0.5f)
        {
            _1835 = d > ((f_vM.x - 0.5f) * 2.0f);
        }
        else
        {
            _1835 = d < (1.0f - (f_vM.x * 2.0f));
        }
        if (_1835)
        {
            discard;
        }
    }
    float2 t = float2(f_vUv.x, 1.0f - f_vUv.y);
    float2 gx = ddx(t);
    float2 gy = ddy(t);
    float3 N = normalize(f_vN);
    float3 V = normalize(k_uCam - f_vP);
    float vd = distance(k_uCam, f_vP);
    f_Surf s;
    s.spec = 1.0f;
    s.trans = 0.0f;
    s.emis = 0.0f.xxx;
    s.metal = 0.0f;
    s.sky = 1.0f;
    float ao = 1.0f - f_vC.x;
    float4 A;
    float4 B;
    if (f_vL > 199.5f)
    {
        bool _1905 = vd < 1.7000000476837158203125f;
        bool _1922;
        if (_1905)
        {
            float2 param_1 = f_gl_FragCoord.yx + (k_uFrame * 2.2999999523162841796875f).xx;
            _1922 = vd < (0.449999988079071044921875f + (1.25f * f_ign(param_1)));
        }
        else
        {
            _1922 = _1905;
        }
        if (_1922)
        {
            discard;
        }
        float3 tc = float3(t, f_vL - 200.0f);
        A = k_Renk(k_uFA.SampleGrad(samplerk_uFA, tc, gx * 0.4199999868869781494140625f, gy * 0.4199999868869781494140625f), k_G_uFA);
        float2 param_2 = f_gl_FragCoord.xy + (k_uFrame * 2.7000000476837158203125f).xx;
        if (A.w < (0.3400000035762786865234375f + (0.2199999988079071044921875f * f_ign(param_2))))
        {
            discard;
        }
        B = k_Renk(k_uFB.SampleGrad(samplerk_uFB, tc, gx, gy), k_G_uFB);
        float3 Ng = N;
        if (!f_gl_FrontFacing)
        {
            N = -N;
        }
        float3 param_3 = N;
        float3 param_4 = f_vP;
        float2 param_5 = f_vUv;
        float2 param_6 = B.xy;
        s.N = normalize(lerp(normalize(f_perturb(param_3, param_4, param_5, param_6)), normalize(f_vN), 0.449999988079071044921875f.xxx));
        float3 c = (A.xyz * f_vT.xyz) * 2.0f;
        if (f_vL < 200.5f)
        {
            c = (c * 1.25f) + float3(0.0040000001899898052215576171875f, 0.006000000052154064178466796875f, 0.0f);
            float3 param_7 = c;
            float param_8 = f_vT.w;
            float param_9 = f_vC.y;
            c = f_autumn(param_7, param_8, param_9);
            if (f_vT.w < 0.0199999995529651641845703125f)
            {
                c *= lerp(float3(0.5f, 0.7400000095367431640625f, 0.62000000476837158203125f), float3(0.920000016689300537109375f, 0.939999997615814208984375f, 0.660000026226043701171875f), f_vC.y.xxx);
            }
        }
        else
        {
            c *= lerp(1.0f.xxx, float3(1.12000000476837158203125f, 1.03999996185302734375f, 0.7200000286102294921875f), clamp(f_vC.y, 0.0f, 1.0f).xxx);
        }
        s.alb = c * lerp(1.0f, 0.7200000286102294921875f, f_vC.x);
        s.rough = clamp(B.z, 0.449999988079071044921875f, 0.949999988079071044921875f);
        s.spec = 0.449999988079071044921875f;
        s.trans = 0.75f * (1.0f - (f_vC.x * 0.699999988079071044921875f));
        ao = lerp(1.0f, 0.319999992847442626953125f, f_vC.x);
    }
    else
    {
        float3 tc_1 = float3(t, f_vL);
        A = k_Renk(k_uA.SampleGrad(samplerk_uA, tc_1, gx, gy), k_G_uA);
        B = k_Renk(k_uB.SampleGrad(samplerk_uB, tc_1, gx, gy), k_G_uB);
        float ro = A.w;
        s.rough = ro;
        s.metal = B.z;
        float3 param_10 = N;
        float3 param_11 = f_vP;
        float2 param_12 = f_vUv;
        float2 param_13 = B.xy;
        s.N = f_perturb(param_10, param_11, param_12, param_13);
        s.alb = A.xyz;
    }
    if (f_vL < 199.5f)
    {
        s.alb *= (f_vT.xyz * 2.0f);
    }
    s.P = f_vP;
    s.V = V;
    s.ao = ao;
    s.vd = vd;
    s.N = normalize(s.N);
    float3 param_14 = s.alb;
    float param_15 = s.rough;
    float param_16 = s.metal;
    float3 param_17 = f_vP;
    float3 param_18 = N;
    float param_19 = 1.0f;
    f_weather(param_14, param_15, param_16, param_17, param_18, param_19);
    s.alb = param_14;
    s.rough = param_15;
    s.metal = param_16;
    f_Surf param_20 = s;
    f_o = f_shade(param_20);
}

void f_frag_main()
{
    f_uNL = int(floor(k_uNL + 0.5f));
    f_k_main();
}

struct k_Out { float4 o : SV_Target0; };
k_Out k_frag(k_Mid i, bool k_front : SV_IsFrontFace)
{
    f_gl_FragCoord = float4(i.k_pos.xyz, 1.0 / i.k_pos.w);
    f_gl_FrontFacing = k_front == (k_On > 0.0);
    f_vP = i.vP;
    f_vN = i.vN;
    f_vUv = i.vUv;
    f_vL = i.vL;
    f_vC = i.vC;
    f_vT = i.vT;
    f_vM = i.vM;
    f_vR = i.vR;
    f_vSh = i.vSh;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
