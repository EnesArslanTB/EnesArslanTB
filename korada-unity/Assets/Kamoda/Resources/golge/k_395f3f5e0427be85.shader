// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_395f3f5e0427be85"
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

Texture2D<float4> k_uPrev; SamplerState samplerk_uPrev;

float3 k_uSunDir;

float3 k_uCloudLit;

float3 k_uCloudAmb;

float k_uFrame;

float k_uFlash;

float k_uStorm;

float2 k_uAz;

Texture2D<float4> k_uSkyLut; SamplerState samplerk_uSkyLut;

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

static float2 f_vUv;

static float4 f_o;

float3 f_hemiD(inout float2 u)
{
    u = (u * 2.0f) - 1.0f.xx;
    float2 p = float2(u.x + u.y, u.x - u.y) * 0.5f;
    return normalize(float3(p.x, (1.0f - abs(p.x)) - abs(p.y), p.y));
}

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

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
    float _214 = f_fbm(param);
    float2 param_1 = (q * 2.7000000476837158203125f) - 3.099999904632568359375f.xx;
    float _224 = f_fbm(param_1);
    float n = (_214 * 0.62000000476837158203125f) + (_224 * 0.37999999523162841796875f);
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

float3 f_skyLut(float3 d)
{
    float az = acos(clamp(dot(normalize(d.xz + 9.9999997473787516355514526367188e-06f.xx), k_uAz), -1.0f, 1.0f)) / 3.1415927410125732421875f;
    float e = asin(clamp(d.y, -1.0f, 1.0f)) / 1.57079637050628662109375f;
    return k_uSkyLut.SampleLevel(samplerk_uSkyLut, float2((az * 0.994791686534881591796875f) + 0.00260416674427688121795654296875f, ((sign(e) * sqrt(abs(e))) * 0.5f) + 0.5f), 0.0f).xyz;
}

void f_frag_main()
{
    float2 param = f_vUv;
    float3 _415 = f_hemiD(param);
    float3 d = _415;
    d.y = max(d.y, 0.01200000010430812835693359375f);
    d = normalize(d);
    float a = 900.0f;
    float b = 2400.0f;
    float s = 900000.0f * d.y;
    float t0 = (-s) + sqrt(((s * s) + (1800000.0f * a)) + (a * a));
    float t1 = (-s) + sqrt(((s * s) + (1800000.0f * b)) + (b * b));
    t1 = min(t1, t0 + 9000.0f);
    int N = 36;
    float dt = (t1 - t0) / float(N);
    float2 param_1 = f_gl_FragCoord.xy;
    float j = frac(f_ign(param_1) + (k_uFrame * 0.617999970912933349609375f));
    float T = 1.0f;
    float3 L = 0.0f.xxx;
    float mu = dot(d, k_uSunDir);
    float hg = lerp(0.040596000850200653076171875f / pow(1.4900000095367431640625f - (1.39999997615814208984375f * mu), 1.5f), 0.072435997426509857177734375f / pow(1.09000003337860107421875f + (0.60000002384185791015625f * mu), 1.5f), 0.449999988079071044921875f) * 12.5659999847412109375f;
    float wd = 0.0f;
    float ws = 0.0f;
    for (int i = 0; i < N; i++)
    {
        float t = t0 + ((float(i) + j) * dt);
        float3 p = d * t;
        float hh = length(float2(t * length(d.xz), 900000.0f + (d.y * t))) - 900000.0f;
        p.y = hh;
        float3 param_2 = p;
        bool param_3 = true;
        float c = f_cdens(param_2, param_3);
        if (c > 0.0f)
        {
            float od = 0.0f;
            float ls = 60.0f;
            float3 lp = p;
            for (int k = 0; k < 4; k++)
            {
                lp += (k_uSunDir * ls);
                float3 param_4 = lp;
                bool param_5 = false;
                od += (f_cdens(param_4, param_5) * ls);
                ls *= 1.89999997615814208984375f;
            }
            float sg = 0.02199999988079071044921875f;
            float be = (exp((-od) * sg) * 0.75f) + (exp(((-od) * sg) * 0.2199999988079071044921875f) * 0.25f);
            float pw = 1.0f - (exp((((-c) * sg) * 2.0f) * 160.0f) * 0.60000002384185791015625f);
            float hf = clamp((hh - 900.0f) / 1500.0f, 0.0f, 1.0f);
            float3 S = ((((k_uCloudLit * be) * pw) * hg) + (k_uCloudAmb * (0.449999988079071044921875f + (0.75f * hf)))) + ((float3(0.800000011920928955078125f, 0.89999997615814208984375f, 1.2000000476837158203125f) * k_uFlash) * 3.0f);
            float e = exp(((-c) * sg) * dt);
            L += ((S * T) * (1.0f - e));
            wd += ((T * (1.0f - e)) * t);
            ws += (T * (1.0f - e));
            T *= e;
            if (T < 0.0199999995529651641845703125f)
            {
                break;
            }
        }
    }
    float _709;
    if (ws > 0.0f)
    {
        _709 = wd / ws;
    }
    else
    {
        _709 = t0;
    }
    float D = _709;
    float fz = exp((-D) * (2.2000000171829015016555786132812e-05f + (2.9999999242136254906654357910156e-05f * k_uStorm)));
    float3 param_6 = d;
    float3 bg = f_skyLut(param_6);
    L = lerp(bg * (1.0f - T), L, fz.xxx);
    float4 n = float4(L, T);
    float4 q = k_uPrev.Sample(samplerk_uPrev, f_vUv);
    bool _760 = q.w == 0.0f;
    bool _766;
    if (_760)
    {
        _766 = q.x == 0.0f;
    }
    else
    {
        _766 = _760;
    }
    f_o = lerp(q, n, (_766 ? 1.0f : 0.550000011920928955078125f).xxxx);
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
