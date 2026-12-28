// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_29a5215d3a4fdeb5"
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

Texture2D<float4> k_b; SamplerState samplerk_b;

Texture2D<float4> k_e; SamplerState samplerk_e;

Texture2D<float4> k_rays; SamplerState samplerk_rays;

float k_uTime;

float k_uHurt;

float k_uCold;

float k_uUnder;

float k_uFade;

float k_uSat;

float k_uExpo;

float k_uBlur;

float k_uDark;

float k_uDim;

float3 k_uTint;

float2 k_uOut;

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

float3 f_agx(inout float3 v)
{
    v = mul(v, float3x3(float3(0.842479050159454345703125f, 0.0423282422125339508056640625f, 0.0423756539821624755859375f), float3(0.0784336030483245849609375f, 0.87846863269805908203125f, 0.0784336030483245849609375f), float3(0.079223744571208953857421875f, 0.07916612923145294189453125f, 0.8791429996490478515625f)));
    v = clamp(log2(max(v, 1.0000000133514319600180897396058e-10f.xxx)), (-12.47393035888671875f).xxx, 4.026069164276123046875f.xxx);
    v = (v + 12.47393035888671875f.xxx) / 16.5f.xxx;
    float3 x2 = v * v;
    float3 x4 = x2 * x2;
    return (((((((x4 * 15.5f) * x2) - ((x4 * 40.1399993896484375f) * v)) + (x4 * 31.95999908447265625f)) - ((x2 * 6.868000030517578125f) * v)) + (x2 * 0.4298000037670135498046875f)) + (v * 0.119099996984004974365234375f)) - 0.002319999970495700836181640625f.xxx;
}

float3 f_agxE(float3 v)
{
    return mul(v, float3x3(float3(1.19687902927398681640625f, -0.0528968535363674163818359375f, -0.0529716350138187408447265625f), float3(-0.0980208814144134521484375f, 1.1519031524658203125f, -0.098043449223041534423828125f), float3(-0.099029742181301116943359375f, -0.098961174488067626953125f, 1.1510736942291259765625f)));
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

void f_frag_main()
{
    float2 u = f_vUv;
    if (k_uUnder > 0.00999999977648258209228515625f)
    {
        u += ((float2(sin((u.y * 22.0f) + (k_uTime * 2.099999904632568359375f)), cos((u.x * 19.0f) + (k_uTime * 1.7000000476837158203125f))) * 0.002799999900162220001220703125f) * k_uUnder);
    }
    float2 q = u - 0.5f.xx;
    float r2 = dot(q, q);
    float2 px = 1.0f.xx / k_uOut;
    float3 c = k_t.Sample(samplerk_t, u).xyz;
    float3 n = (((k_t.Sample(samplerk_t, u + float2(px.x, 0.0f)).xyz + k_t.Sample(samplerk_t, u - float2(px.x, 0.0f)).xyz) + k_t.Sample(samplerk_t, u + float2(0.0f, px.y)).xyz) + k_t.Sample(samplerk_t, u - float2(0.0f, px.y)).xyz) * 0.25f;
    float3 lc = c / (1.0f.xxx + c);
    float3 ln = n / (1.0f.xxx + n);
    c = max(c + (((lc - ln) * (1.0f.xxx + c)) * 0.4199999868869781494140625f), 0.0f.xxx);
    if (k_uBlur > 0.00999999977648258209228515625f)
    {
        float3 s = c;
        for (int i = 0; i < 10; i++)
        {
            float a = float(i) * 2.400000095367431640625f;
            float k = (sqrt(float(i) + 0.5f) * 3.099999904632568359375f) * k_uBlur;
            s += k_t.Sample(samplerk_t, u + ((float2(cos(a), sin(a)) * k) * px)).xyz;
        }
        c = lerp(c, s / 11.0f.xxx, clamp(k_uBlur, 0.0f, 1.0f).xxx);
    }
    c = lerp(c, k_b.Sample(samplerk_b, u).xyz, (0.054999999701976776123046875f + (0.0500000007450580596923828125f * k_uUnder)).xxx);
    float ex = k_e.Sample(samplerk_e, 0.5f.xx).x;
    c += (k_rays.Sample(samplerk_rays, u).xyz * min(1.0f, 0.85000002384185791015625f / ex));
    c *= (ex * k_uExpo);
    c *= (1.0f - (r2 * 0.550000011920928955078125f));
    c *= k_uTint;
    if (k_uDark > 0.00999999977648258209228515625f)
    {
        float L = dot(c, float3(0.25f, 0.60000002384185791015625f, 0.1500000059604644775390625f));
        c = lerp(c, float3(0.5f, 0.7200000286102294921875f, 1.10000002384185791015625f) * L, ((k_uDark * 0.62000000476837158203125f) * exp((-L) * 5.0f)).xxx);
    }
    if (k_uUnder > 0.00999999977648258209228515625f)
    {
        c = lerp(c, c * float3(0.3499999940395355224609375f, 0.7799999713897705078125f, 0.85000002384185791015625f), k_uUnder.xxx);
    }
    float3 param = c;
    float3 _527 = f_agx(param);
    float3 a_1 = _527;
    float l = dot(a_1, float3(0.2125999927520751953125f, 0.715200006961822509765625f, 0.072200000286102294921875f));
    a_1 = pow(a_1, 1.12999999523162841796875f.xxx);
    a_1 = l.xxx + (((a_1 - l.xxx) * 1.15999996662139892578125f) * k_uSat);
    float3 param_1 = a_1;
    a_1 = f_agxE(param_1);
    a_1 = clamp(a_1, 0.0f.xxx, 1.0f.xxx);
    a_1 = pow(a_1, 2.2000000476837158203125f.xxx);
    a_1 = lerp(a_1 * 12.9200000762939453125f, (pow(max(a_1, 9.9999997473787516355514526367188e-06f.xxx), 0.4166666567325592041015625f.xxx) * 1.05499994754791259765625f) - 0.054999999701976776123046875f.xxx, step(0.003130800090730190277099609375f.xxx, a_1));
    a_1 = lerp(a_1, (a_1 * float3(0.9700000286102294921875f, 1.0f, 1.019999980926513671875f)) + float3(0.0f, 0.0030000000260770320892333984375f, 0.008000000379979610443115234375f), (1.0f - smoothstep(0.0f, 0.4000000059604644775390625f, l)).xxx);
    float2 param_2 = (u * 9.0f) + (k_uTime * 0.20000000298023223876953125f).xx;
    float ed = smoothstep(0.119999997317790985107421875f, 0.62000000476837158203125f, (r2 * 1.89999997615814208984375f) + (0.0900000035762786865234375f * f_vnoise(param_2)));
    a_1 = lerp(a_1, float3(0.2599999904632568359375f, 0.014999999664723873138427734375f, 0.00999999977648258209228515625f) * (0.4000000059604644775390625f + l), ((ed * k_uHurt) * 0.85000002384185791015625f).xxx);
    float2 param_3 = u * 13.0f;
    float _643 = f_fbm(param_3);
    float ic = smoothstep(0.1599999964237213134765625f, 0.75f, ((r2 * 1.7999999523162841796875f) + (0.300000011920928955078125f * _643)) - 0.070000000298023223876953125f);
    a_1 = lerp(a_1, float3(0.800000011920928955078125f, 0.89999997615814208984375f, 0.959999978542327880859375f), ((ic * k_uCold) * 0.5f).xxx);
    if (k_uDim > 0.004999999888241291046142578125f)
    {
        float gl = dot(a_1, float3(0.300000011920928955078125f, 0.60000002384185791015625f, 0.100000001490116119384765625f));
        a_1 = lerp(a_1, gl.xxx * float3(0.980000019073486328125f, 1.0f, 1.0f), (k_uDim * 0.37999999523162841796875f).xxx);
        a_1 = lerp(a_1, ((a_1 * lerp(0.5f, 0.2700000107288360595703125f, smoothstep(0.07999999821186065673828125f, 0.519999980926513671875f, abs(f_vUv.x - 0.5f)))) * (1.0f - (0.25f * smoothstep(0.550000011920928955078125f, 0.0f, f_vUv.y)))) + float3(0.01200000010430812835693359375f, 0.0170000009238719940185546875f, 0.0170000009238719940185546875f), k_uDim.xxx);
    }
    float2 param_4 = f_gl_FragCoord.xy + (frac(k_uTime) * 311.0f).xx;
    a_1 += ((f_h12(param_4) - 0.5f) * ((0.02199999988079071044921875f * (1.0f - l)) + 0.006000000052154064178466796875f)).xxx;
    a_1 *= (1.0f - k_uFade);
    f_o = float4(a_1, 1.0f);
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
