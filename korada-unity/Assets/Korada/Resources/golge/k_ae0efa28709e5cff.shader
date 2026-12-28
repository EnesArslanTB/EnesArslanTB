// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_ae0efa28709e5cff"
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

float k_z;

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

static float3 f_uP;

float f_mod(float x, float y)
{
    return x - y * floor(x / y);
}

float2 f_mod(float2 x, float2 y)
{
    return x - y * floor(x / y);
}

float3 f_mod(float3 x, float3 y)
{
    return x - y * floor(x / y);
}

float4 f_mod(float4 x, float4 y)
{
    return x - y * floor(x / y);
}

float3 f_H(inout float3 p)
{
    p = f_mod(p, f_uP);
    p = frac((p * float3(0.103100001811981201171875f, 0.10300000011920928955078125f, 0.097300000488758087158203125f)) + 0.12999999523162841796875f.xxx);
    p += dot(p, p.yxz + 33.3300018310546875f.xxx).xxx;
    return frac((p.xxy + p.yxx) * p.zyx);
}

float f_perlin(inout float3 p, float n)
{
    p *= n;
    float3 i = floor(p);
    float3 f = p - i;
    float3 u = ((f * f) * f) * ((f * ((f * 6.0f) - 15.0f.xxx)) + 10.0f.xxx);
    f_uP = n.xxx;
    float3 param = i + 0.0f.xxx;
    float3 _176 = f_H(param);
    float3 param_1 = i + float3(1.0f, 0.0f, 0.0f);
    float3 _188 = f_H(param_1);
    float3 param_2 = i + float3(0.0f, 1.0f, 0.0f);
    float3 _204 = f_H(param_2);
    float3 param_3 = i + float3(1.0f, 1.0f, 0.0f);
    float3 _215 = f_H(param_3);
    float3 param_4 = i + float3(0.0f, 0.0f, 1.0f);
    float3 _233 = f_H(param_4);
    float3 param_5 = i + float3(1.0f, 0.0f, 1.0f);
    float3 _244 = f_H(param_5);
    float3 param_6 = i + float3(0.0f, 1.0f, 1.0f);
    float3 _258 = f_H(param_6);
    float3 param_7 = i + 1.0f.xxx;
    float3 _269 = f_H(param_7);
    return lerp(lerp(lerp(dot((_176 * 2.0f) - 1.0f.xxx, f - 0.0f.xxx), dot((_188 * 2.0f) - 1.0f.xxx, f - float3(1.0f, 0.0f, 0.0f)), u.x), lerp(dot((_204 * 2.0f) - 1.0f.xxx, f - float3(0.0f, 1.0f, 0.0f)), dot((_215 * 2.0f) - 1.0f.xxx, f - float3(1.0f, 1.0f, 0.0f)), u.x), u.y), lerp(lerp(dot((_233 * 2.0f) - 1.0f.xxx, f - float3(0.0f, 0.0f, 1.0f)), dot((_244 * 2.0f) - 1.0f.xxx, f - float3(1.0f, 0.0f, 1.0f)), u.x), lerp(dot((_258 * 2.0f) - 1.0f.xxx, f - float3(0.0f, 1.0f, 1.0f)), dot((_269 * 2.0f) - 1.0f.xxx, f - 1.0f.xxx), u.x), u.y), u.z);
}

float f_worley(inout float3 p, float n)
{
    p *= n;
    float3 i = floor(p);
    float3 f = p - i;
    float d = 9.0f;
    for (int a = -1; a < 2; a++)
    {
        for (int b = -1; b < 2; b++)
        {
            for (int c = -1; c < 2; c++)
            {
                float3 g = float3(float(a), float(b), float(c));
                f_uP = n.xxx;
                float3 param = (i + g) + n.xxx;
                float3 _119 = f_H(param);
                float3 r = (g + _119) - f;
                d = min(d, dot(r, r));
            }
        }
    }
    return 1.0f - sqrt(d);
}

void f_frag_main()
{
    float3 p = float3(f_vUv, k_z);
    float pf = 0.0f;
    float a = 0.5f;
    for (int i = 0; i < 4; i++)
    {
        float3 param = p;
        float param_1 = float(4 << i);
        float _322 = f_perlin(param, param_1);
        pf += (a * _322);
        a *= 0.5f;
    }
    pf = clamp((pf * 1.14999997615814208984375f) + 0.5f, 0.0f, 1.0f);
    float3 param_2 = p;
    float param_3 = 4.0f;
    float _340 = f_worley(param_2, param_3);
    float3 param_4 = p;
    float param_5 = 8.0f;
    float _347 = f_worley(param_4, param_5);
    float3 param_6 = p;
    float param_7 = 16.0f;
    float _355 = f_worley(param_6, param_7);
    float w = ((_340 * 0.625f) + (_347 * 0.25f)) + (_355 * 0.125f);
    float3 param_8 = p;
    float param_9 = 8.0f;
    float _363 = f_worley(param_8, param_9);
    float3 param_10 = p;
    float param_11 = 16.0f;
    float _368 = f_worley(param_10, param_11);
    float3 param_12 = p;
    float param_13 = 32.0f;
    float _375 = f_worley(param_12, param_13);
    float w2 = ((_363 * 0.625f) + (_368 * 0.25f)) + (_375 * 0.125f);
    f_o = float4(clamp((((((pf - (w - 1.0f)) / (2.0f - w)) * 1.0499999523162841796875f) * pf) * 1.2999999523162841796875f) + (w * 0.25f), 0.0f, 1.0f), w, w2, pf);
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
