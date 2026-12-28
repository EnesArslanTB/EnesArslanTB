// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_c7214bbe480311da"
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

Texture2D<float4> k_uD; SamplerState samplerk_uD;

float2 k_uS;

float3 k_uC;

float k_uI;

float k_uF;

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

static float4 f_gl_FragCoord;

static float4 f_o;

static float2 f_vUv;

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

void f_frag_main()
{
    if (k_uI < 0.00200000009499490261077880859375f)
    {
        f_o = 0.0f.xxxx;
        return;
    }
    float2 d = k_uS - f_vUv;
    float ln = length(d);
    d *= min(1.0f, 0.75f / max(ln, 0.001000000047497451305389404296875f));
    float s = 0.0f;
    float2 param = f_gl_FragCoord.xy + (k_uF * 5.587999820709228515625f).xx;
    float j = f_ign(param);
    for (int i = 0; i < 20; i++)
    {
        float2 u = f_vUv + ((d * (float(i) + j)) / 20.0f.xx);
        bool _108 = any(bool2(u.x < 0.0f.xx.x, u.y < 0.0f.xx.y));
        bool _116;
        if (!_108)
        {
            _116 = any(bool2(u.x > 1.0f.xx.x, u.y > 1.0f.xx.y));
        }
        else
        {
            _116 = _108;
        }
        if (_116)
        {
            break;
        }
        s += (step(0.999989986419677734375f, k_uD.SampleLevel(samplerk_uD, u, 0.0f).x) * (1.0f - (float(i) / 22.0f)));
    }
    s /= 20.0f;
    f_o = float4(((k_uC * s) * k_uI) * exp((-ln) * 2.2000000476837158203125f), 1.0f);
}

struct k_Out { float4 o : SV_Target0; };
k_Out k_frag(k_Mid i)
{
    f_gl_FragCoord = float4(i.k_pos.xyz, 1.0 / i.k_pos.w);
    f_vUv = i.vUv;
    f_frag_main();
    k_Out o; o.o = f_o; return o;
}

            ENDHLSL
        }
    }
    Fallback Off
}
