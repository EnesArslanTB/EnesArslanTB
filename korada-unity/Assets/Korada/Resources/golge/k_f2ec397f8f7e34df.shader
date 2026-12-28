// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_f2ec397f8f7e34df"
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

Texture2D<float4> k_h; SamplerState samplerk_h;

float3 k_L;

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
    float2 d = normalize(k_L.xz + 9.9999997473787516355514526367188e-06f.xx);
    float tn = max(k_L.y, 0.0f) / max(length(k_L.xz), 0.001000000047497451305389404296875f);
    float r = -99.0f;
    float b = 0.0f;
    float t = 5.0f;
    for (int i = 0; i < 56; i++)
    {
        float2 u = f_vUv + ((d * t) / 2048.0f.xx);
        bool _70 = u.x < 0.0f;
        bool _77;
        if (!_70)
        {
            _77 = u.y < 0.0f;
        }
        else
        {
            _77 = _70;
        }
        bool _85;
        if (!_77)
        {
            _85 = u.x > 1.0f;
        }
        else
        {
            _85 = _77;
        }
        bool _92;
        if (!_85)
        {
            _92 = u.y > 1.0f;
        }
        else
        {
            _92 = _85;
        }
        if (_92)
        {
            break;
        }
        float e = k_h.SampleLevel(samplerk_h, u, 0.0f).x - (t * tn);
        if (e > r)
        {
            r = e;
            b = t;
        }
        t += (3.0f + (t * 0.07500000298023223876953125f));
    }
    f_o = float4(r - 0.550000011920928955078125f, 1.0f / (0.699999988079071044921875f + (b * 0.02199999988079071044921875f)), 0.0f, 1.0f);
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
