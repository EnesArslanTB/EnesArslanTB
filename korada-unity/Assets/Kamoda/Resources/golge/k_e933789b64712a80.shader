// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_e933789b64712a80"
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

float k_On; float k_Ilk;

Texture2D<float4> k_t; SamplerState samplerk_t;

float2 k_uPx;

float k_uK;

struct k_Mid { float4 k_pos : SV_Position; float2 vUv : TEXCOORD0; };

static float4 v_gl_Position;

static int v_gl_VertexIndex;

static float2 v_vUv;

void v_vert_main()
{
    float2 p = float2(float((v_gl_VertexIndex << 1) & 2), float(v_gl_VertexIndex & 2));
    v_vUv = p;
    v_gl_Position = float4((p * 2.0f) - 1.0f.xx, 0.0f, 1.0f);
}

k_Mid k_vert(uint k_vid : SV_VertexID, uint k_iid : SV_InstanceID)
{
    k_vid += uint(k_Ilk);
    v_gl_VertexIndex = int(k_vid);
    v_vert_main();
    k_Mid o; float4 p = v_gl_Position; o.k_pos = float4(p.x, -p.y, (p.z + p.w) * 0.5, p.w);
    o.vUv = v_vUv;
    return o;
}

static float2 f_vUv;

static float4 f_o;

float3 f_S(float x, float y)
{
    float3 c = min(k_t.Sample(samplerk_t, f_vUv + (float2(x, y) * k_uPx)).xyz, 400.0f.xxx);
    float3 _51;
    if (k_uK > 0.5f)
    {
        _51 = c / (1.0f + (max(c.x, max(c.y, c.z)) * 0.119999997317790985107421875f)).xxx;
    }
    else
    {
        _51 = c;
    }
    return _51;
}

void f_frag_main()
{
    float param = -2.0f;
    float param_1 = -2.0f;
    float param_2 = 2.0f;
    float param_3 = -2.0f;
    float param_4 = -2.0f;
    float param_5 = 2.0f;
    float param_6 = 2.0f;
    float param_7 = 2.0f;
    float3 a = ((f_S(param, param_1) + f_S(param_2, param_3)) + f_S(param_4, param_5)) + f_S(param_6, param_7);
    float param_8 = 0.0f;
    float param_9 = -2.0f;
    float param_10 = -2.0f;
    float param_11 = 0.0f;
    float param_12 = 2.0f;
    float param_13 = 0.0f;
    float param_14 = 0.0f;
    float param_15 = 2.0f;
    float3 b = ((f_S(param_8, param_9) + f_S(param_10, param_11)) + f_S(param_12, param_13)) + f_S(param_14, param_15);
    float param_16 = -1.0f;
    float param_17 = -1.0f;
    float param_18 = 1.0f;
    float param_19 = -1.0f;
    float param_20 = -1.0f;
    float param_21 = 1.0f;
    float param_22 = 1.0f;
    float param_23 = 1.0f;
    float3 c = ((f_S(param_16, param_17) + f_S(param_18, param_19)) + f_S(param_20, param_21)) + f_S(param_22, param_23);
    float param_24 = 0.0f;
    float param_25 = 0.0f;
    float3 d = f_S(param_24, param_25);
    f_o = float4((((a * 0.03125f) + (b * 0.0625f)) + (c * 0.125f)) + (d * 0.125f), 1.0f);
}

struct k_Out { float4 o : SV_Target0; };
k_Out k_frag(k_Mid i)
{
    f_vUv = i.vUv;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
