// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_cce0229f4309690e"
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

float4 k_uNF;

float4 k_uInvP[4];

float2 k_uPx;

float k_uF;

float k_uProjY;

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

static float4x4 f_uInvP;

float3 f_vp(float2 u)
{
    float d = k_uD.SampleLevel(samplerk_uD, u, 0.0f).x;
    float4 p = mul(float4((u * 2.0f) - 1.0f.xx, (d * 2.0f) - 1.0f, 1.0f), f_uInvP);
    return p.xyz / p.w.xxx;
}

float f_ign(float2 p)
{
    return frac(52.98291778564453125f * frac(dot(p, float2(0.067110560834407806396484375f, 0.005837149918079376220703125f))));
}

float f_linD(float d)
{
    return (k_uNF.x * k_uNF.y) / (k_uNF.y - (d * (k_uNF.y - k_uNF.x)));
}

void f_k_main()
{
    float d0 = k_uD.SampleLevel(samplerk_uD, f_vUv, 0.0f).x;
    if ((d0 >= 1.0f) || (d0 < 0.0500000007450580596923828125f))
    {
        f_o = 1.0f.xxxx;
        return;
    }
    float2 param = f_vUv;
    float3 P = f_vp(param);
    float2 param_1 = f_vUv + float2(k_uPx.x, 0.0f);
    float3 a = f_vp(param_1) - P;
    float2 param_2 = f_vUv - float2(k_uPx.x, 0.0f);
    float3 b = P - f_vp(param_2);
    float2 param_3 = f_vUv + float2(0.0f, k_uPx.y);
    float3 c = f_vp(param_3) - P;
    float2 param_4 = f_vUv - float2(0.0f, k_uPx.y);
    float3 d = P - f_vp(param_4);
    bool3 _182 = (abs(a.z) < abs(b.z)).xxx;
    bool3 _193 = (abs(c.z) < abs(d.z)).xxx;
    float3 N = normalize(cross(float3(_182.x ? a.x : b.x, _182.y ? a.y : b.y, _182.z ? a.z : b.z), float3(_193.x ? c.x : d.x, _193.y ? c.y : d.y, _193.z ? c.z : d.z)));
    float3 V = normalize(-P);
    float rad = clamp(0.550000011920928955078125f + ((-P.z) * 0.02999999932944774627685546875f), 0.5f, 3.0f);
    float sr = min((rad * k_uProjY) / (-P.z), 0.2199999988079071044921875f);
    float2 param_5 = f_gl_FragCoord.xy + (k_uF * 5.588237762451171875f).xx;
    float n = f_ign(param_5);
    float vis = 0.0f;
    float n2 = frac((n * 7.13000011444091796875f) + (k_uF * 0.617999970912933349609375f));
    for (int s = 0; s < 2; s++)
    {
        float an = ((float(s) + n) * 3.1415927410125732421875f) * 0.5f;
        float2 dir = float2(cos(an), sin(an));
        float3 sd = float3(dir, 0.0f);
        float3 ax = cross(sd, V);
        float3 oD = normalize(sd - (V * dot(sd, V)));
        float3 pn = N - ((ax * dot(N, ax)) / max(dot(ax, ax), 9.9999997473787516355514526367188e-06f).xxx);
        float pl = length(pn);
        float cn = clamp(dot(pn, V) / max(pl, 9.9999997473787516355514526367188e-05f), -1.0f, 1.0f);
        float gm = sign(dot(oD, pn)) * acos(cn);
        float2 hz = (-1.0f).xx;
        float2 st = (dir * float2(k_uPx.x / k_uPx.y, 1.0f)) * sr;
        for (int i = 0; i < 5; i++)
        {
            float t = (float(i) + n2) / 5.0f;
            t = (t * t) + 0.01200000010430812835693359375f;
            for (int k = 0; k < 2; k++)
            {
                float2 u = f_vUv + ((st * t) * ((k == 0) ? 1.0f : (-1.0f)));
                float2 param_6 = u;
                float3 q = f_vp(param_6) - P;
                float l = length(q);
                float h = dot(q, V) / max(l, 9.9999997473787516355514526367188e-05f);
                float fo = clamp(1.60000002384185791015625f - ((l / rad) * 1.2000000476837158203125f), 0.0f, 1.0f);
                h = lerp(-1.0f, h, fo);
                if (k == 0)
                {
                    hz.x = max(hz.x, h);
                }
                else
                {
                    hz.y = max(hz.y, h);
                }
            }
        }
        float h1 = gm + max((-acos(hz.y)) - gm, -1.57079637050628662109375f);
        float h2 = gm + min(acos(hz.x) - gm, 1.57079637050628662109375f);
        vis += ((pl * 0.25f) * (((cn + ((2.0f * h1) * sin(gm))) - cos((2.0f * h1) - gm)) + ((cn + ((2.0f * h2) * sin(gm))) - cos((2.0f * h2) - gm))));
    }
    float param_7 = d0;
    f_o = float4(clamp(vis * 0.5f, 0.0f, 1.0f), f_linD(param_7) / 400.0f, 0.0f, 1.0f);
}

void f_frag_main()
{
    f_uInvP = float4x4(float4(k_uInvP[0]), float4(k_uInvP[1]), float4(k_uInvP[2]), float4(k_uInvP[3]));
    f_k_main();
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
