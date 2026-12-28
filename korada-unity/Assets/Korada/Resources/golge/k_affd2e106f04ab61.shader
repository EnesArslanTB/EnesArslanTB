// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_affd2e106f04ab61"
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

Texture2D<float4> k_a; SamplerState samplerk_a;

Texture2D<float4> k_b; SamplerState samplerk_b;

float4 k_rc;

float k_mode;

float k_hs;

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

static int f_mode;

float f_P(float2 u, float4 r)
{
    return k_b.SampleLevel(samplerk_b, r.xy + (u * r.zw), 0.0f).y;
}

void f_k_main()
{
    float4 c = k_a.SampleLevel(samplerk_a, k_rc.xy + (f_vUv * k_rc.zw), 0.0f);
    float2 u = k_rc.xy + (f_vUv * k_rc.zw);
    float2 w = k_rc.xy + (clamp(f_vUv, k_hs.xx, (1.0f - k_hs).xx) * k_rc.zw);
    if (f_mode == 0)
    {
        float2 param = w;
        float4 param_1 = float4(0.0f, 0.666666686534881591796875f, 0.25f, 0.3333333432674407958984375f);
        f_o = float4(c.xyz, f_P(param, param_1));
    }
    else
    {
        if (f_mode == 2)
        {
            f_o = c;
        }
        else
        {
            if (f_mode == 5)
            {
                f_o = float4(c.xyz, clamp((c.w - 0.2700000107288360595703125f) / 0.699999988079071044921875f, 0.0f, 1.0f));
            }
            else
            {
                float2 param_2 = u;
                float4 param_3 = float4(0.0f, 0.0f, 0.5f, 0.666666686534881591796875f);
                float2 param_4 = u;
                float4 param_5 = float4(0.5f, 0.0f, 0.5f, 0.666666686534881591796875f);
                float2 n = float2(f_P(param_2, param_3), f_P(param_4, param_5));
                float2 param_6 = w;
                float4 param_7 = float4(0.0f, 0.666666686534881591796875f, 0.25f, 0.3333333432674407958984375f);
                float r = f_P(param_6, param_7);
                float2 param_8 = w;
                float4 param_9 = float4(0.25f, 0.666666686534881591796875f, 0.25f, 0.3333333432674407958984375f);
                float e = f_P(param_8, param_9);
                float4 _168;
                if (f_mode == 1)
                {
                    _168 = float4(n, e, 1.0f);
                }
                else
                {
                    float4 _180;
                    if (f_mode == 3)
                    {
                        _180 = float4(n, r, e);
                    }
                    else
                    {
                        _180 = float4(n, r, 1.0f);
                    }
                    _168 = _180;
                }
                f_o = _168;
            }
        }
    }
}

void f_frag_main()
{
    f_mode = int(floor(k_mode + 0.5f));
    f_k_main();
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
