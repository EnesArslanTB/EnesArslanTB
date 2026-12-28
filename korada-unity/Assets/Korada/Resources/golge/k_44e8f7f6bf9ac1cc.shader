// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_44e8f7f6bf9ac1cc"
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

float2 k_uAz;

Texture2D<float4> k_uTr; SamplerState samplerk_uTr;

float3 k_uS1;

float3 k_uS2;

float3 k_uE1;

float3 k_uE2;

float k_uHaze;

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

float3 f_trLut(float h, float mu)
{
    return k_uTr.SampleLevel(samplerk_uTr, float2(sqrt(clamp((mu + 0.20000000298023223876953125f) / 1.2000000476837158203125f, 0.0f, 1.0f)), sqrt(clamp(h / 60000.0f, 0.0f, 1.0f))), 0.0f).xyz;
}

float3 f_atmos(float3 d, float h0)
{
    float r = 6360000.0f + h0;
    float b = r * d.y;
    float dist = (-b) + sqrt(((b * b) - (r * r)) + 41731600941056.0f);
    float q = ((b * b) - (r * r)) + 40449599340544.0f;
    if ((d.y < 0.0f) && (q > 0.0f))
    {
        dist = (-b) - sqrt(q);
    }
    dist = min(dist, 420000.0f);
    float3 T = 1.0f.xxx;
    float3 L = 0.0f.xxx;
    float m1 = dot(d, k_uS1);
    float m2 = dot(d, k_uS2);
    float2 ph = (1.0f.xx + float2(m1 * m1, m2 * m2)) * 0.0597000010311603546142578125f;
    float g = 0.7599999904632568359375f;
    float2 hg = (0.079599998891353607177734375f * (1.0f - (g * g))).xx / pow((1.0f + (g * g)).xx - (float2(m1, m2) * (2.0f * g)), 1.5f.xx);
    float tp = 0.0f;
    for (int i = 0; i < 18; i++)
    {
        float t1 = pow(float(i + 1) / 18.0f, 2.400000095367431640625f) * dist;
        float t = (tp + t1) * 0.5f;
        float dt = t1 - tp;
        tp = t1;
        float rr = sqrt(((r * r) + (t * t)) + (((2.0f * r) * t) * d.y));
        float h = max(rr - 6360000.0f, 0.0f);
        float3 up = float3(d.x * t, r + (d.y * t), d.z * t) / rr.xxx;
        float a = exp((-h) / 8000.0f);
        float m = exp((-h) / 1200.0f) * k_uHaze;
        float oz = max(0.0f, 1.0f - (abs(h - 25000.0f) / 15000.0f));
        float3 ex = ((float3(5.8020000324177090078592300415039e-06f, 1.355800031888065859675407409668e-05f, 3.3100001019192859530448913574219e-05f) * a) + (4.8400002015114296227693557739258e-06f * m).xxx) + (float3(6.500000040432496462017297744751e-07f, 1.88100000286794966086745262146e-06f, 8.5000003480217856122180819511414e-08f) * oz);
        float3 st = exp((-ex) * dt);
        float param = h;
        float param_1 = dot(up, k_uS1);
        float3 s1 = f_trLut(param, param_1) * k_uE1;
        float param_2 = h;
        float param_3 = dot(up, k_uS2);
        float3 s2 = f_trLut(param_2, param_3) * k_uE2;
        float3 ms = (((k_uE1 * smoothstep(-0.180000007152557373046875f, 0.3499999940395355224609375f, k_uS1.y)) + (k_uE2 * smoothstep(-0.180000007152557373046875f, 0.3499999940395355224609375f, k_uS2.y))) * 0.02199999988079071044921875f) * exp((-ex) * 9000.0f);
        float3 S = (((float3(5.8020000324177090078592300415039e-06f, 1.355800031888065859675407409668e-05f, 3.3100001019192859530448913574219e-05f) * a) * ((s1 * ph.x) + (s2 * ph.y))) + (((s1 * hg.x) + (s2 * hg.y)) * (4.3999998524668626487255096435547e-06f * m))) + (((float3(5.8020000324177090078592300415039e-06f, 1.355800031888065859675407409668e-05f, 3.3100001019192859530448913574219e-05f) * a) + (4.3999998524668626487255096435547e-06f * m).xxx) * ms);
        L += (((T * S) * (1.0f.xxx - st)) / max(ex, 9.999999717180685365747194737196e-10f.xxx));
        T *= st;
    }
    return L;
}

void f_frag_main()
{
    float az = f_vUv.x * 3.1415927410125732421875f;
    float e = (f_vUv.y - 0.5f) * 2.0f;
    e = (((sign(e) * e) * e) * 3.1415927410125732421875f) * 0.5f;
    float2 s = float2(-k_uAz.y, k_uAz.x);
    float2 h = (k_uAz * cos(az)) + (s * sin(az));
    float3 param = float3(h.x * cos(e), sin(e), h.y * cos(e));
    float param_1 = 60.0f;
    f_o = float4(f_atmos(param, param_1), 1.0f);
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
