// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_67c431c1f639d4e6"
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

float2 k_p;

float k_uIn;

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
    float4 c = 0.0f.xxxx;
    for (int y = 0; y < 2; y++)
    {
        for (int x = 0; x < 2; x++)
        {
            float4 s = k_t.Sample(samplerk_t, f_vUv + ((float2(float(x), float(y)) - 0.5f.xx) * k_p));
            bool _66 = s.w > 0.0f;
            bool _77;
            if (!_66)
            {
                _77 = dot(s.xyz, 1.0f.xxx) > 0.0f;
            }
            else
            {
                _77 = _66;
            }
            float a = float(_77);
            c += float4(min(s.xyz, 20.0f.xxx) * a, a);
        }
    }
    c /= 4.0f.xxxx;
    float3 _107;
    if (c.w > 0.0f)
    {
        _107 = c.xyz / c.w.xxx;
    }
    else
    {
        _107 = 0.0f.xxx;
    }
    float3 k = _107;
    k *= 0.560000002384185791015625f;
    k = (k * ((k * 2.5099999904632568359375f) + 0.02999999932944774627685546875f.xxx)) / ((k * ((k * 2.4300000667572021484375f) + 0.589999973773956298828125f.xxx)) + 0.14000000059604644775390625f.xxx);
    k = pow(k, 0.4545454680919647216796875f.xxx);
    float2 e = (f_vUv - float2(0.5f, 0.05200000107288360595703125f)) / float2(0.4000000059604644775390625f, 0.034000001847743988037109375f);
    float sh = (0.62000000476837158203125f * exp((-dot(e, e)) * 1.60000002384185791015625f)) * (1.0f - c.w);
    f_o = float4(k * c.w, c.w + sh) * k_uIn;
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
