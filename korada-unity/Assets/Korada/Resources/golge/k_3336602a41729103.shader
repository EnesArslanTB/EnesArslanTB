// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_3336602a41729103"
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

Texture3D<float4> k_uN3; SamplerState samplerk_uN3;

float4 k_uCl;

float3 k_uClOff;

float k_uStorm;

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

float f_fbm(inout float2 p)
{
    float s = 0.0f;
    float a = 0.5f;
    for (int i = 0; i < 4; i++)
    {
        float2 param = p;
        s += (a * f_vnoise(param));
        p = (p * 2.0299999713897705078125f) + float2(17.1000003814697265625f, -9.69999980926513671875f);
        a *= 0.5f;
    }
    return s;
}

float f_cover(float2 p)
{
    float2 q = p * 0.00011000000085914507508277893066406f;
    float2 param = (q * 1.0f) + 7.30000019073486328125f.xx;
    float _159 = f_fbm(param);
    float2 param_1 = (q * 2.7000000476837158203125f) - 3.099999904632568359375f.xx;
    float _169 = f_fbm(param_1);
    float n = (_159 * 0.62000000476837158203125f) + (_169 * 0.37999999523162841796875f);
    return clamp(((n - ((1.0f - k_uCl.x) * 0.7799999713897705078125f)) - 0.07999999821186065673828125f) * 3.400000095367431640625f, 0.0f, 1.0f);
}

float f_cdens(float3 p, bool hi)
{
    float h = (p.y - 900.0f) / 1500.0f;
    if ((h < 0.0f) || (h > 1.0f))
    {
        return 0.0f;
    }
    float3 q = p + k_uClOff;
    float2 param = q.xz;
    float c = f_cover(param);
    if (c <= 0.00999999977648258209228515625f)
    {
        return 0.0f;
    }
    float4 n = k_uN3.SampleLevel(samplerk_uN3, (q * float3(1.0f, 1.60000002384185791015625f, 1.0f)) * 0.00023999999393709003925323486328125f, 0.0f);
    float gr = smoothstep(0.0f, 0.100000001490116119384765625f, h) * smoothstep(1.0f, 0.2199999988079071044921875f + (0.5f * c), h);
    float d = clamp(((((n.x + (n.y * 0.3499999940395355224609375f)) - 0.25f) * gr) - ((1.0f - c) * 0.920000016689300537109375f)) + (0.119999997317790985107421875f * c), 0.0f, 1.0f);
    if (hi && (d > 0.0f))
    {
        float4 m = k_uN3.SampleLevel(samplerk_uN3, (q * 0.001599999959580600261688232421875f) + float3(0.0f, (-k_uCl.w) * 0.0040000001899898052215576171875f, 0.0f), 0.0f);
        d = clamp(d - (((1.0f - m.z) * 0.2599999904632568359375f) * (1.0f - d)), 0.0f, 1.0f);
    }
    return d * k_uCl.y;
}

void f_frag_main()
{
    float2 p = (f_vUv - 0.5f.xx) * 6144.0f;
    float d = 0.0f;
    for (int i = 0; i < 6; i++)
    {
        float3 param = float3(p.x, 1000.0f + (float(i) * 190.0f), p.y) - float3(k_uClOff.x, 0.0f, k_uClOff.z);
        bool param_1 = false;
        d += f_cdens(param, param_1);
    }
    f_o = lerp(exp((-d) * 0.949999988079071044921875f), 0.25f, k_uStorm * 0.60000002384185791015625f).xxxx;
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
