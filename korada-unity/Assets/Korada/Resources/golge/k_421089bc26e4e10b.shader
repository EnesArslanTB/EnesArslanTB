// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_421089bc26e4e10b"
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

Texture2D<float4> k_e; SamplerState samplerk_e;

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

float3 f_octD(inout float2 u)
{
    u = (u * 2.0f) - 1.0f.xx;
    float3 n = float3(u.x, (1.0f - abs(u.x)) - abs(u.y), u.y);
    if (n.y < 0.0f)
    {
        float3 _99 = n;
        float _105 = n.x;
        float _109 = n.z;
        float2 _113 = (1.0f.xx - abs(_99.zx)) * float2((_105 >= 0.0f) ? 1.0f : (-1.0f), (_109 >= 0.0f) ? 1.0f : (-1.0f));
        n.x = _113.x;
        n.z = _113.y;
    }
    return normalize(n);
}

float2 f_octE(inout float3 n)
{
    n /= ((abs(n.x) + abs(n.y)) + abs(n.z)).xxx;
    float2 _44;
    if (n.y >= 0.0f)
    {
        _44 = n.xz;
    }
    else
    {
        _44 = (1.0f.xx - abs(n.zx)) * float2((n.x >= 0.0f) ? 1.0f : (-1.0f), (n.z >= 0.0f) ? 1.0f : (-1.0f));
    }
    float2 o_1 = _44;
    return (o_1 * 0.5f) + 0.5f.xx;
}

void f_frag_main()
{
    float2 param = (f_vUv - 0.0625f.xx) / 0.875f.xx;
    float3 _133 = f_octD(param);
    float3 n = _133;
    bool3 _144 = (abs(n.y) < 0.89999997615814208984375f).xxx;
    float3 t = normalize(cross(n, float3(_144.x ? float3(0.0f, 1.0f, 0.0f).x : float3(1.0f, 0.0f, 0.0f).x, _144.y ? float3(0.0f, 1.0f, 0.0f).y : float3(1.0f, 0.0f, 0.0f).y, _144.z ? float3(0.0f, 1.0f, 0.0f).z : float3(1.0f, 0.0f, 0.0f).z)));
    float3 b = cross(n, t);
    float3 s = 0.0f.xxx;
    for (int i = 0; i < 64; i++)
    {
        float r = (float(i) + 0.5f) / 64.0f;
        float a = float(i) * 2.399960041046142578125f;
        float q = sqrt(r);
        float3 param_1 = normalize((((t * cos(a)) * q) + ((b * sin(a)) * q)) + (n * sqrt(1.0f - r)));
        float2 _206 = f_octE(param_1);
        s += k_e.SampleLevel(samplerk_e, _206, 3.0f).xyz;
    }
    f_o = float4(s / 64.0f.xxx, 1.0f);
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
