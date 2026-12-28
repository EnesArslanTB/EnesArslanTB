// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_e30cf84225a3a994"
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

float3 k_uSunCol;

float3 k_uSunDir;

float2 k_uAz;

Texture2D<float4> k_uSkyLut; SamplerState samplerk_uSkyLut;

Texture2D<float4> k_uClouds; SamplerState samplerk_uClouds;

float3 k_uS1;

float3 k_uS2;

float3 k_uE1;

float3 k_uE2;

float3 k_uStormCol;

float k_uNight;

float k_uAurora;

float k_uStorm;

float k_uTime;

float k_uFlash;

float k_uFrame;

float2 k_uStarRot;

float4 k_uVol;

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

float3 f_octD(inout float2 u)
{
    u = (u * 2.0f) - 1.0f.xx;
    float3 n = float3(u.x, (1.0f - abs(u.x)) - abs(u.y), u.y);
    if (n.y < 0.0f)
    {
        float3 _270 = n;
        float _276 = n.x;
        float _280 = n.z;
        float2 _284 = (1.0f.xx - abs(_270.zx)) * float2((_276 >= 0.0f) ? 1.0f : (-1.0f), (_280 >= 0.0f) ? 1.0f : (-1.0f));
        n.x = _284.x;
        n.z = _284.y;
    }
    return normalize(n);
}

float3 f_skyLut(float3 d)
{
    float az = acos(clamp(dot(normalize(d.xz + 9.9999997473787516355514526367188e-06f.xx), k_uAz), -1.0f, 1.0f)) / 3.1415927410125732421875f;
    float e = asin(clamp(d.y, -1.0f, 1.0f)) / 1.57079637050628662109375f;
    return k_uSkyLut.SampleLevel(samplerk_uSkyLut, float2((az * 0.994791686534881591796875f) + 0.00260416674427688121795654296875f, ((sign(e) * sqrt(abs(e))) * 0.5f) + 0.5f), 0.0f).xyz;
}

float2 f_hemiE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    return (float2(n.x + n.z, n.x - n.z) * 0.5f) + 0.5f.xx;
}

float2 f_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _218;
    if (n.y >= 0.0f)
    {
        _218 = n.xz;
    }
    else
    {
        _218 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o_1 = _218;
    return (o_1 * 0.5f) + 0.5f.xx;
}

float3 f_h32(float2 p)
{
    float3 q = frac(p.xyx * float3(0.103100001811981201171875f, 0.10300000011920928955078125f, 0.097300000488758087158203125f));
    q += dot(q, q.yxz + 33.3300018310546875f.xxx).xxx;
    return frac((q.xxy + q.yzz) * q.zyx);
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

float3 f_stars(float3 d)
{
    float3 q = float3((d.x * k_uStarRot.x) - (d.y * k_uStarRot.y), (d.x * k_uStarRot.y) + (d.y * k_uStarRot.x), d.z);
    float3 c = 0.0f.xxx;
    for (int k = 0; k < 2; k++)
    {
        float3 param = q;
        float2 _425 = f_octE(param);
        float2 p = _425 * ((k == 0) ? 210.0f : 470.0f);
        float2 i = floor(p);
        float2 param_1 = i + (float(k) * 91.0f).xx;
        float3 h = f_h32(param_1);
        float m = pow(h.z, (k == 0) ? 14.0f : 9.0f);
        float2 f = ((p - i) - 0.20000000298023223876953125f.xx) - (h.xy * 0.60000002384185791015625f);
        float tw = 0.75f + (0.25f * sin((k_uTime * (2.0f + (5.0f * h.x))) + (h.y * 40.0f)));
        c += ((lerp(float3(1.0f, 0.819999992847442626953125f, 0.660000026226043701171875f), float3(0.7200000286102294921875f, 0.839999973773956298828125f, 1.0f), h.x.xxx) * ((m * tw) * exp((-dot(f, f)) * ((k == 0) ? 330.0f : 230.0f)))) * ((k == 0) ? 3.599999904632568359375f : 1.2999999523162841796875f));
    }
    float mw = exp(-pow(dot(q, float3(0.353391170501708984375f, 0.504844486713409423828125f, -0.787557423114776611328125f)) * 3.400000095367431640625f, 2.0f));
    float3 param_2 = q;
    float2 _537 = f_octE(param_2);
    float2 param_3 = _537 * 18.0f;
    float _541 = f_fbm(param_3);
    float n = _541;
    return (c * (1.0f + (mw * 2.0f))) + ((float3(0.0350000001490116119384765625f, 0.0379999987781047821044921875f, 0.054999999701976776123046875f) * ((mw * n) * n)) * 3.0f);
}

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

float3 f_aurora(float3 d)
{
    if (d.y < 0.0500000007450580596923828125f)
    {
        return 0.0f.xxx;
    }
    float3 c = 0.0f.xxx;
    float2 param = f_gl_FragCoord.xy;
    float j = frac(f_ign(param) + (k_uFrame * 0.617999970912933349609375f));
    for (int i = 0; i < 14; i++)
    {
        float h = (9.0f + ((float(i) + j) * 1.10000002384185791015625f)) / (d.y + 0.07999999821186065673828125f);
        float2 p = (d.xz * h) * 0.10999999940395355224609375f;
        float2 param_1 = float2((p.x * 0.550000011920928955078125f) + (k_uTime * 0.01200000010430812835693359375f), p.y * 0.4199999868869781494140625f);
        float _627 = f_fbm(param_1);
        float w = _627;
        float r = pow(1.0f - abs(sin(((p.x * 0.800000011920928955078125f) + (w * 6.30000019073486328125f)) + (k_uTime * 0.0199999995529651641845703125f))), 14.0f);
        float2 param_2 = float2((p.x * 9.0f) + (w * 20.0f), k_uTime * 0.3499999940395355224609375f);
        float ray = 0.550000011920928955078125f + (0.449999988079071044921875f * f_vnoise(param_2));
        float f = float(i) / 14.0f;
        c += (((lerp(float3(0.100000001490116119384765625f, 0.949999988079071044921875f, 0.550000011920928955078125f), float3(0.449999988079071044921875f, 0.1599999964237213134765625f, 0.75f), (f * f).xxx) * (r * ray)) * exp((-f) * 3.400000095367431640625f)) * smoothstep(0.0500000007450580596923828125f, 0.300000011920928955078125f, d.y));
    }
    return c * 0.10999999940395355224609375f;
}

float3 f_skyColor(float3 d, bool disk)
{
    float3 u = normalize(float3(d.x, max(d.y, 0.0040000001899898052215576171875f), d.z));
    float3 param = float3(d.x, max(d.y, 0.001000000047497451305389404296875f), d.z);
    float3 c = f_skyLut(param);
    float3 param_1 = u;
    float2 _729 = f_hemiE(param_1);
    float4 cl = k_uClouds.SampleLevel(samplerk_uClouds, _729, 0.0f);
    float4 _737 = cl;
    float3 _739 = _737.xyz * smoothstep(-0.02999999932944774627685546875f, 0.02999999932944774627685546875f, d.y + 0.02999999932944774627685546875f);
    cl.x = _739.x;
    cl.y = _739.y;
    cl.z = _739.z;
    float ex = lerp(1.0f, cl.w, smoothstep(0.0f, 0.039999999105930328369140625f, u.y));
    if (k_uNight > 0.00999999977648258209228515625f)
    {
        float3 param_2 = u;
        float3 n = (f_stars(param_2) * 0.0500000007450580596923828125f) * clamp(u.y * 6.0f, 0.0f, 1.0f);
        float3 param_3 = u;
        n += ((f_aurora(param_3) * k_uAurora) * 0.550000011920928955078125f);
        c += (n * k_uNight);
    }
    float m2 = dot(d, k_uS2);
    if (k_uE2.x > 9.9999997473787516355514526367188e-05f)
    {
        float r = acos(clamp(m2, -1.0f, 1.0f));
        float3 mc = k_uE2;
        c += (mc * ((0.5f * exp((-r) * 28.0f)) + (0.119999997317790985107421875f * exp((-r) * 7.0f))));
        if (disk && (r < 0.0164999999105930328369140625f))
        {
            float3 x = normalize(cross(k_uS2, float3(0.0f, 1.0f, 0.00999999977648258209228515625f)));
            float3 y = cross(x, k_uS2);
            float2 p = float2(dot(d, x), dot(d, y)) / 0.0164999999105930328369140625f.xx;
            float z = sqrt(max(0.0f, 1.0f - dot(p, p)));
            float2 param_4 = (p * 2.2999999523162841796875f) + 4.0f.xx;
            float _870 = f_fbm(param_4);
            float2 param_5 = (p * 6.0f) + 9.0f.xx;
            float _877 = f_fbm(param_5);
            float cr = (_870 * 0.60000002384185791015625f) + (_877 * 0.4000000059604644775390625f);
            float ph = smoothstep(-0.119999997317790985107421875f, 0.1599999964237213134765625f, (z * 0.7200000286102294921875f) + (p.x * 0.689999997615814208984375f));
            c += ((((mc * 26.0f) * lerp(0.449999988079071044921875f, 1.0f, smoothstep(0.36000001430511474609375f, 0.60000002384185791015625f, cr))) * ph) * smoothstep(1.0f, 0.930000007152557373046875f, length(p)));
        }
    }
    if (disk)
    {
        float r_1 = acos(clamp(dot(d, k_uS1), -1.0f, 1.0f));
        c += (((k_uE1 * (((smoothstep(0.00850000046193599700927734375f, 0.0068000000901520252227783203125f, r_1) * 900.0f) + (0.89999997615814208984375f * exp((-r_1) * 46.0f))) + (0.119999997317790985107421875f * exp((-r_1) * 9.0f)))) * float3(1.0f, 0.89999997615814208984375f, 0.7200000286102294921875f)) * step(-0.0199999995529651641845703125f, d.y));
    }
    c = (c * ex) + (cl.xyz * smoothstep(0.0f, 0.02999999932944774627685546875f, u.y));
    float vg = max(0.0f, dot(normalize(float3(d.x, d.y, d.z)), k_uVol.xyz));
    c += ((float3(1.0f, 0.2599999904632568359375f, 0.0500000007450580596923828125f) * k_uVol.w) * ((pow(vg, 18.0f) * 0.4000000059604644775390625f) + (pow(vg, 160.0f) * 1.2000000476837158203125f)));
    float2 param_6 = ((d.xz / (abs(d.y) + 0.25f).xx) * 2.2000000476837158203125f) + float2(k_uTime * 0.0500000007450580596923828125f, 0.0f);
    float _1016 = f_fbm(param_6);
    float3 sc = (k_uStormCol * (0.550000011920928955078125f + (0.64999997615814208984375f * _1016))) * (1.0f + (0.800000011920928955078125f * pow(max(dot(d, k_uS1), 0.0f), 3.0f)));
    c = lerp(c, sc, (k_uStorm * 0.9700000286102294921875f).xxx);
    return c + (((float3(0.5f, 0.550000011920928955078125f, 0.699999988079071044921875f) * k_uFlash) * (1.0f - ex)) * 1.5f);
}

void f_frag_main()
{
    float2 param = f_vUv;
    float3 _1058 = f_octD(param);
    float3 d = _1058;
    float3 param_1 = float3(d.x, abs(d.y), d.z);
    bool param_2 = false;
    float3 c = f_skyColor(param_1, param_2);
    if (d.y < 0.0f)
    {
        float3 param_3 = float3(0.0f, 1.0f, 0.0f);
        bool param_4 = false;
        float3 up = f_skyColor(param_3, param_4) * 2.2000000476837158203125f;
        float3 g = float3(0.07500000298023223876953125f, 0.078000001609325408935546875f, 0.06599999964237213134765625f) * (up + (((k_uSunCol * max(k_uSunDir.y, 0.0f)) * 0.310000002384185791015625f) * (1.0f - k_uStorm)));
        c = lerp(c, g, smoothstep(0.0f, 0.100000001490116119384765625f, -d.y).xxx);
    }
    f_o = float4(min(c, 60.0f.xxx), 1.0f);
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
