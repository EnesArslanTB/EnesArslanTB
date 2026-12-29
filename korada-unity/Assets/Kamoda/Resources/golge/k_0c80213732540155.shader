// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_0c80213732540155"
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

void f_frag_main()
{
    float2 c = k_t.Sample(samplerk_t, f_vUv).xy;
    float s = 0.0f;
    float w = 0.0f;
    for (int y = -2; y <= 1; y++)
    {
        for (int x = -2; x <= 1; x++)
        {
            float2 v = k_t.Sample(samplerk_t, f_vUv + ((float2(float(x), float(y)) + 0.5f.xx) * k_uPx)).xy;
            float k = exp((-abs(v.y - c.y)) / ((c.y * 0.039999999105930328369140625f) + 9.9999997473787516355514526367188e-05f));
            s += (v.x * k);
            w += k;
        }
    }
    float _104;
    if (w > 0.0f)
    {
        _104 = s / w;
    }
    else
    {
        _104 = c.x;
    }
    f_o = float4(_104, c.y, 0.0f, 1.0f);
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
