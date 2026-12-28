// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_caba2d906874ed60"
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

Texture2D<float4> k_uD;

Texture2D<float4> k_c;

Texture2D<float4> k_h; SamplerState samplerk_h;

float4 k_uRe[4];

float2 k_uIn;

float2 k_uOut;

float2 k_uJ;

float k_uReset;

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

static float4x4 f_uRe;

float3 f_tm(float3 c_1)
{
    return c_1 / (1.0f + max(c_1.x, max(c_1.y, c_1.z))).xxx;
}

float3 f_Y(float3 c_1)
{
    return float3(dot(c_1, float3(0.25f, 0.5f, 0.25f)), dot(c_1, float3(0.5f, 0.0f, -0.5f)), dot(c_1, float3(-0.25f, 0.5f, -0.25f)));
}

float3 f_I(float3 c_1)
{
    float t = c_1.x - c_1.z;
    return float3(t + c_1.y, c_1.x + c_1.z, t - c_1.y);
}

float3 f_ti(float3 c_1)
{
    return c_1 / max(1.0f - max(c_1.x, max(c_1.y, c_1.z)), 0.001000000047497451305389404296875f).xxx;
}

float3 f_cub(Texture2D<float4> t, SamplerState _t_sampler, float2 u)
{
    float2 p = u * k_uOut;
    float2 c1 = floor(p - 0.5f.xx) + 0.5f.xx;
    float2 f = p - c1;
    float2 w0 = f * ((-0.5f).xx + (f * (1.0f.xx - (f * 0.5f))));
    float2 w1 = 1.0f.xx + ((f * f) * ((-2.5f).xx + (f * 1.5f)));
    float2 w2 = f * (0.5f.xx + (f * (2.0f.xx - (f * 1.5f))));
    float2 w3 = (f * f) * ((-0.5f).xx + (f * 0.5f));
    float2 w12 = w1 + w2;
    float2 t0 = (c1 - 1.0f.xx) / k_uOut;
    float2 t3 = (c1 + 2.0f.xx) / k_uOut;
    float2 t12 = (c1 + (w2 / w12)) / k_uOut;
    float3 r = (((((t.Sample(_t_sampler, float2(t12.x, t0.y)).xyz * w12.x) * w0.y) + ((t.Sample(_t_sampler, float2(t0.x, t12.y)).xyz * w0.x) * w12.y)) + ((t.Sample(_t_sampler, t12).xyz * w12.x) * w12.y)) + ((t.Sample(_t_sampler, float2(t3.x, t12.y)).xyz * w3.x) * w12.y)) + ((t.Sample(_t_sampler, float2(t12.x, t3.y)).xyz * w12.x) * w3.y);
    float w = ((((w12.x * w0.y) + (w0.x * w12.y)) + (w12.x * w12.y)) + (w3.x * w12.y)) + (w12.x * w3.y);
    return max(r / w.xxx, 0.0f.xxx);
}

void f_k_main()
{
    float2 q = f_vUv * k_uIn;
    int2 b = int2(floor(q));
    int2 mx = int2(k_uIn) - int2(1, 1);
    float md = 1.0f;
    int2 mp = b;
    float3 m1 = 0.0f.xxx;
    float3 m2 = 0.0f.xxx;
    float3 s = 0.0f.xxx;
    float3 mn = 1000000000.0f.xxx;
    float3 mxx = (-1000000000.0f).xxx;
    float ws = 0.0f;
    float wm = 0.0f;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            int2 i = clamp(b + int2(x, y), int2(0, 0), mx);
            float d = k_uD.Load(int3(i, 0)).x;
            if (d < md)
            {
                md = d;
                mp = i;
            }
            float3 param = max(k_c.Load(int3(i, 0)).xyz, 0.0f.xxx);
            float3 param_1 = f_tm(param);
            float3 v = f_Y(param_1);
            m1 += v;
            m2 += (v * v);
            mn = min(mn, v);
            mxx = max(mxx, v);
            float2 dd = ((float2(i) + 0.5f.xx) - k_uJ) - q;
            float w = exp((-dot(dd, dd)) * 2.400000095367431640625f);
            s += (v * w);
            ws += w;
            wm = max(wm, w);
        }
    }
    s /= ws.xxx;
    m1 /= 9.0f.xxx;
    float3 sg = sqrt(max((m2 / 9.0f.xxx) - (m1 * m1), 0.0f.xxx));
    float2 pu = f_vUv;
    if (md >= 0.0500000007450580596923828125f)
    {
        float4 p = mul(float4((f_vUv * 2.0f) - 1.0f.xx, (md * 2.0f) - 1.0f, 1.0f), f_uRe);
        pu = ((p.xy / p.w.xx) * 0.5f) + 0.5f.xx;
    }
    bool _514 = any(bool2(pu.x < 0.0f.xx.x, pu.y < 0.0f.xx.y));
    bool _522;
    if (!_514)
    {
        _522 = any(bool2(pu.x > 1.0f.xx.x, pu.y > 1.0f.xx.y));
    }
    else
    {
        _522 = _514;
    }
    bool _531;
    if (!_522)
    {
        _531 = k_uReset > 0.5f;
    }
    else
    {
        _531 = _522;
    }
    bool off = _531;
    if (off)
    {
        float3 param_2 = s;
        float3 param_3 = f_I(param_2);
        f_o = float4(f_ti(param_3), 1.0f);
        return;
    }
    float2 param_4 = pu;
    float3 param_5 = f_cub(k_h, samplerk_h, param_4);
    float3 param_6 = f_tm(param_5);
    float3 h_ = f_Y(param_6);
    float mv = length((pu - f_vUv) * k_uOut);
    float gam = lerp(1.35000002384185791015625f, 0.949999988079071044921875f, clamp(mv * 0.119999997317790985107421875f, 0.0f, 1.0f));
    float3 lo = max(m1 - (sg * gam), mn);
    float3 hi = min(m1 + (sg * gam), mxx);
    float3 ce = (lo + hi) * 0.5f;
    float3 ex = ((hi - lo) * 0.5f) + 9.9999997473787516355514526367188e-05f.xxx;
    float3 dv = h_ - ce;
    float3 un = abs(dv / ex);
    float mu = max(un.x, max(un.y, un.z));
    if (mu > 1.0f)
    {
        h_ = ce + (dv / mu.xxx);
    }
    float al = clamp(wm * lerp(0.085000000894069671630859375f, 0.1599999964237213134765625f, clamp(mv * 0.07999999821186065673828125f, 0.0f, 1.0f)), 0.0199999995529651641845703125f, 0.20000000298023223876953125f);
    if (md < 0.0500000007450580596923828125f)
    {
        al = max(al, 0.14000000059604644775390625f);
    }
    float3 param_7 = lerp(h_, s, al.xxx);
    float3 r = f_I(param_7);
    float3 param_8 = clamp(r, 0.0f.xxx, 0.999000012874603271484375f.xxx);
    f_o = float4(f_ti(param_8), 1.0f);
}

void f_frag_main()
{
    f_uRe = float4x4(float4(k_uRe[0]), float4(k_uRe[1]), float4(k_uRe[2]), float4(k_uRe[3]));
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
