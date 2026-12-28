// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_6d2855d30fa755c3"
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

Texture2D<float4> k_a;

float k_srgb;

float k_cover;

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

static int f_srgb;

uint2 f_spvTextureSize(Texture2D<float4> Tex, uint Level, out uint Param)
{
    uint2 ret;
    Tex.GetDimensions(Level, ret.x, ret.y, Param);
    return ret;
}

float3 f_L(float3 c)
{
    return lerp(c / 12.9200000762939453125f.xxx, pow((c + 0.054999999701976776123046875f.xxx) / 1.05499994754791259765625f.xxx, 2.400000095367431640625f.xxx), step(0.040449999272823333740234375f.xxx, c));
}

float3 f_S(float3 c)
{
    return lerp(c * 12.9200000762939453125f, (pow(c, 0.4166666567325592041015625f.xxx) * 1.05499994754791259765625f) - 0.054999999701976776123046875f.xxx, step(0.003130800090730190277099609375f.xxx, c));
}

void f_k_main()
{
    int2 p = int2(f_gl_FragCoord.xy) * int2(2, 2);
    uint _77_dummy_parameter;
    int2 m = int2(f_spvTextureSize(k_a, uint(0), _77_dummy_parameter)) - int2(1, 1);
    float4 s = 0.0f.xxxx;
    float3 w3 = 0.0f.xxx;
    float w = 0.0f;
    float _141;
    for (int i = 0; i < 4; i++)
    {
        float4 c = k_a.Load(int3(min((p + int2(i & 1, i >> 1)), m), 0));
        if (f_srgb == 1)
        {
            float3 param = c.xyz;
            float3 _122 = f_L(param);
            c.x = _122.x;
            c.y = _122.y;
            c.z = _122.z;
            if (k_cover > 0.0f)
            {
                _141 = c.w + 0.0199999995529651641845703125f;
            }
            else
            {
                _141 = 1.0f;
            }
            float k = _141;
            w3 += (c.xyz * k);
            w += k;
            s.w += (c.w * 0.25f);
        }
        else
        {
            s += (c * 0.25f);
        }
    }
    if (f_srgb == 1)
    {
        float3 param_1 = w3 / w.xxx;
        float3 _185 = f_S(param_1);
        s.x = _185.x;
        s.y = _185.y;
        s.z = _185.z;
        if (k_cover > 0.0f)
        {
            s.w = clamp(((s.w - 0.5f) * k_cover) + 0.5f, 0.0f, 1.0f);
        }
    }
    f_o = s;
}

void f_frag_main()
{
    f_srgb = int(floor(k_srgb + 0.5f));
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
