// Made by a tool out of the game's own shader texts, do not edit. PROP INST
Shader "Hidden/Korada/k_e57bf6649d73d8c3"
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

static float2 f_vUv;

static float f_vL;

static float4 f_vM;

void f_frag_main()
{
}

void k_frag(k_Mid i)
{
    f_vUv = i.vUv;
    f_vL = i.vL;
    f_vM = i.vM;
    f_frag_main();
}

            ENDHLSL
        }
    }
    Fallback Off
}
