// Made by a tool out of the game's own shader texts, do not edit. TREE BAKE
Shader "Hidden/Korada/k_b9833e24b644a063"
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

float4 k_uObjA;

float4 k_uObjQ;

float k_uFrame;

float k_uWet;

float k_uAshOn;

float k_uNL;

Texture2DArray<float4> k_uA; SamplerState samplerk_uA;

Texture2DArray<float4> k_uB; SamplerState samplerk_uB;

Texture2DArray<float4> k_uFA; SamplerState samplerk_uFA;

Texture2DArray<float4> k_uFB; SamplerState samplerk_uFB;

float k_G_uA;

float k_G_uB;

float k_G_uFA;

float k_G_uFB;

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

#ifdef K_YEDEK
#define k_F_position uint(k_I_position.z)
#define k_F_normal uint(k_I_normal.z)
#define k_F_uv uint(k_I_uv.z)
#define k_F_layer uint(k_I_layer.z)
#define k_F_color uint(k_I_color.z)
#else
#define k_F_position 3u
#define k_F_normal 28u
#define k_F_uv 2u
#define k_F_layer 17u
#define k_F_color 12u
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
    float4 A = k_uObjA;
    float4 Q = k_uObjQ;
    float4 param = Q;
    float3 param_1 = p * A.w;
    float3 P = A.xyz + v_qrot(param, param_1);
    float4 param_2 = Q;
    float3 param_3 = n;
    float3 N = v_qrot(param_2, param_3);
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

static float4 f_o2;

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

void f_k_main()
{
    if (f_vM.x < 0.99500000476837158203125f)
    {
        float2 param = f_gl_FragCoord.xy + (k_uFrame * 3.099999904632568359375f).xx;
        float d = f_ign(param);
        bool _1762;
        if (f_vM.x > 0.5f)
        {
            _1762 = d > ((f_vM.x - 0.5f) * 2.0f);
        }
        else
        {
            _1762 = d < (1.0f - (f_vM.x * 2.0f));
        }
        if (_1762)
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
        float3 tc = float3(t, f_vL - 200.0f);
        A = k_Renk(k_uFA.SampleGrad(samplerk_uFA, tc, gx * 1.0f, gy * 1.0f), k_G_uFA);
        float2 param_1 = f_gl_FragCoord.xy + (k_uFrame * 2.7000000476837158203125f).xx;
        if (A.w < (0.3400000035762786865234375f + (0.2199999988079071044921875f * f_ign(param_1))))
        {
            discard;
        }
        B = k_Renk(k_uFB.SampleGrad(samplerk_uFB, tc, gx, gy), k_G_uFB);
        float3 Ng = N;
        if (!f_gl_FrontFacing)
        {
            N = -N;
        }
        float3 param_2 = N;
        float3 param_3 = f_vP;
        float2 param_4 = f_vUv;
        float2 param_5 = B.xy;
        s.N = normalize(lerp(normalize(f_perturb(param_2, param_3, param_4, param_5)), normalize(f_vN), 0.449999988079071044921875f.xxx));
        float3 c = (A.xyz * f_vT.xyz) * 2.0f;
        if (f_vL < 200.5f)
        {
            c = (c * 1.25f) + float3(0.0040000001899898052215576171875f, 0.006000000052154064178466796875f, 0.0f);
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
        float3 param_6 = N;
        float3 param_7 = f_vP;
        float2 param_8 = f_vUv;
        float2 param_9 = B.xy;
        s.N = f_perturb(param_6, param_7, param_8, param_9);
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
    float3 param_10 = s.alb;
    float param_11 = s.rough;
    float param_12 = s.metal;
    float3 param_13 = f_vP;
    float3 param_14 = N;
    float param_15 = 1.0f;
    f_weather(param_10, param_11, param_12, param_13, param_14, param_15);
    s.alb = param_10;
    s.rough = param_11;
    s.metal = param_12;
    f_o = float4(sqrt(clamp(s.alb, 0.0f.xxx, 1.0f.xxx)), 1.0f);
    f_o2 = float4((s.N * 0.5f) + 0.5f.xxx, s.ao);
}

void f_frag_main()
{
    f_uNL = int(floor(k_uNL + 0.5f));
    f_k_main();
}

struct k_Out { float4 o : SV_Target0; float4 o2 : SV_Target1; };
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
    k_Out o; o.o = f_o; o.o2 = f_o2; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
