// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_9078df84edf69811"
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

Texture2D<float4> k_ao; SamplerState samplerk_ao;

Texture2D<float4> k_uIrr; SamplerState samplerk_uIrr;

Texture2D<float4> k_uD; SamplerState samplerk_uD;

float k_on;

float k_uTime;

float4 k_uUw;

float3 k_uCam;

float3 k_uSunCol;

float3 k_uSunDir;

float4 k_uInvVP[4];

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

static float4x4 f_uInvVP;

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

void f_k_main()
{
    float4 c = k_a.Sample(samplerk_a, f_vUv);
    float _125;
    if (k_on > 0.0f)
    {
        _125 = k_ao.Sample(samplerk_ao, f_vUv).x;
    }
    else
    {
        _125 = 1.0f;
    }
    float k = _125;
    float3 r = c.xyz * lerp(1.0f, k, clamp(c.w * 1.14999997615814208984375f, 0.0f, 1.0f));
    if (k_uUw.w > 0.5f)
    {
        float d0 = k_uD.SampleLevel(samplerk_uD, f_vUv, 0.0f).x;
        if (d0 > 0.0500000007450580596923828125f)
        {
            float4 p = mul(float4((f_vUv * 2.0f) - 1.0f.xx, (d0 * 2.0f) - 1.0f, 1.0f), f_uInvVP);
            float3 P = p.xyz / p.w.xxx;
            float d = distance(P, k_uCam);
            float3 w = k_uUw.xyz * (k_uIrr.SampleLevel(samplerk_uIrr, 0.5f.xx, 0.0f).xyz + ((k_uSunCol * max(k_uSunDir.y, 0.0f)) * 0.550000011920928955078125f));
            if (d0 < 1.0f)
            {
                float2 q = (P.xz - ((k_uSunDir.xz / max(k_uSunDir.y, 0.300000011920928955078125f).xx) * P.y)) * 1.10000002384185791015625f;
                float2 param = q + (float2(0.310000002384185791015625f, 0.2199999988079071044921875f) * k_uTime);
                float n1 = abs(f_vnoise(param) - 0.5f);
                float2 param_1 = ((q * 1.7000000476837158203125f) - (float2(0.2700000107288360595703125f, 0.3499999940395355224609375f) * k_uTime)) + 7.0f.xx;
                float n2 = abs(f_vnoise(param_1) - 0.5f);
                r *= (0.85000002384185791015625f + (((2.599999904632568359375f * pow(1.0f - min(n1 + n2, 1.0f), 7.0f)) * clamp(k_uSunDir.y * 3.0f, 0.0f, 1.0f)) * exp((-d) * 0.039999999105930328369140625f)));
            }
            r = lerp(w, r * exp((float3(-0.4199999868869781494140625f, -0.085000000894069671630859375f, -0.061999998986721038818359375f) * d) * 0.20000000298023223876953125f), exp((-d) * 0.04500000178813934326171875f).xxx);
        }
    }
    f_o = float4(r, 1.0f);
}

void f_frag_main()
{
    f_uInvVP = float4x4(float4(k_uInvVP[0]), float4(k_uInvVP[1]), float4(k_uInvVP[2]), float4(k_uInvVP[3]));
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
