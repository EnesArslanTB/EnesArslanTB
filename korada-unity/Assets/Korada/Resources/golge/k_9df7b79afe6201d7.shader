// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_9df7b79afe6201d7"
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

Texture2D<float4> k_p; SamplerState samplerk_p;

float k_dt;

float k_uRst;

float k_uKey;

float k_uLo;

float k_uHi;

struct k_Mid { float4 k_pos : SV_Position; float2 vUv : TEXCOORD0; };

static float4 v_gl_Position;

static int v_gl_VertexIndex;

static float2 v_vUv;

void v_vert_main()
{
    float2 p_1 = float2(float((v_gl_VertexIndex << 1) & 2), float(v_gl_VertexIndex & 2));
    v_vUv = p_1;
    v_gl_Position = float4((p_1 * 2.0f) - 1.0f.xx, 0.0f, 1.0f);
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

static float4 f_o;

static float2 f_vUv;

void f_frag_main()
{
    float s = 0.0f;
    float w = 0.0f;
    for (int y = 0; y < 8; y++)
    {
        for (int x = 0; x < 8; x++)
        {
            float2 u = (float2(float(x), float(y)) + 0.5f.xx) / 8.0f.xx;
            float k = 1.0f - (0.60000002384185791015625f * length(u - float2(0.5f, 0.449999988079071044921875f)));
            float3 c = k_t.Sample(samplerk_t, u).xyz;
            s += (log2(max(dot(c, float3(0.25f, 0.60000002384185791015625f, 0.1500000059604644775390625f)), 9.9999997473787516355514526367188e-05f)) * k);
            w += k;
        }
    }
    float e = clamp(k_uKey / exp2(s / w), k_uLo, k_uHi);
    float q = k_p.Sample(samplerk_p, 0.5f.xx).x;
    float r = (e < q) ? 2.599999904632568359375f : 1.10000002384185791015625f;
    float _128;
    if (k_uRst > 0.5f)
    {
        _128 = e;
    }
    else
    {
        _128 = q * exp2((log2(e) - log2(q)) * (1.0f - exp((-k_dt) * r)));
    }
    f_o = float4(_128, 0.0f, 0.0f, 1.0f);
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
