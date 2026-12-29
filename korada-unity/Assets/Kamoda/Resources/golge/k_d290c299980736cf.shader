// Made by a tool out of the game's own shader texts, do not edit. 
Shader "Hidden/Korada/k_d290c299980736cf"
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

static uint4 f_o;

static float2 f_vUv;

uint2 f_spvTextureSize(Texture2D<float4> Tex, uint Level, out uint Param)
{
    uint2 ret;
    Tex.GetDimensions(Level, ret.x, ret.y, Param);
    return ret;
}

uint f_q565(float3 c)
{
    uint3 q = uint3((clamp(c, 0.0f.xxx, 1.0f.xxx) * float3(31.0f, 63.0f, 31.0f)) + 0.5f.xxx);
    return ((q.x << uint(11)) | (q.y << uint(5))) | q.z;
}

float3 f_d565(uint v)
{
    return float3(float(v >> uint(11)), float((v >> uint(5)) & 63u), float(v & 31u)) / float3(31.0f, 63.0f, 31.0f);
}

void f_frag_main()
{
    int2 b = int2(f_gl_FragCoord.xy) * int2(4, 4);
    uint _91_dummy_parameter;
    int2 m = int2(f_spvTextureSize(k_a, uint(0), _91_dummy_parameter)) - int2(1, 1);
    float3 av = 0.0f.xxx;
    float lo = 1.0f;
    float hi = 0.0f;
    float4 t[16];
    for (int i = 0; i < 16; i++)
    {
        t[i] = k_a.Load(int3(min((b + int2(i & 3, i >> 2)), m), 0));
        av += t[i].xyz;
        lo = min(lo, t[i].w);
        hi = max(hi, t[i].w);
    }
    av /= 16.0f.xxx;
    float3 c0 = 0.0f.xxx;
    float3 c1 = 0.0f.xxx;
    for (int i_1 = 0; i_1 < 16; i_1++)
    {
        float3 d = t[i_1].xyz - av;
        c0 += (d * d);
        c1 += float3(d.x * d.y, d.x * d.z, d.y * d.z);
    }
    float3 _203;
    if (c0.y > c0.x)
    {
        float3 _211;
        if (c0.y > c0.z)
        {
            _211 = float3(c1.x, c0.y, c1.z);
        }
        else
        {
            _211 = float3(c1.y, c1.z, c0.z);
        }
        _203 = _211;
    }
    else
    {
        float3 _236;
        if (c0.x > c0.z)
        {
            _236 = float3(c0.x, c1.x, c1.y);
        }
        else
        {
            _236 = float3(c1.y, c1.z, c0.z);
        }
        _203 = _236;
    }
    float3 ax = _203;
    ax += 9.9999999747524270787835121154785e-07f.xxx;
    for (int i_2 = 0; i_2 < 3; i_2++)
    {
        ax = float3(dot(float3(c0.x, c1.x, c1.y), ax), dot(float3(c1.x, c0.y, c1.z), ax), dot(float3(c1.y, c1.z, c0.z), ax));
        ax /= max(max(abs(ax.x), abs(ax.y)), max(abs(ax.z), 9.999999717180685365747194737196e-10f)).xxx;
    }
    float al = length(ax);
    float3 _320;
    if (al < 9.9999997473787516355514526367188e-05f)
    {
        _320 = 0.57700002193450927734375f.xxx;
    }
    else
    {
        _320 = ax / al.xxx;
    }
    ax = _320;
    float mn = 9.0f;
    float mx = -9.0f;
    for (int i_3 = 0; i_3 < 16; i_3++)
    {
        float d_1 = dot(t[i_3].xyz - av, ax);
        mn = min(mn, d_1);
        mx = max(mx, d_1);
    }
    float ins = (mx - mn) / 24.0f;
    mn += ins;
    mx -= ins;
    float3 param = av + (ax * mx);
    uint e0 = f_q565(param);
    float3 param_1 = av + (ax * mn);
    uint e1 = f_q565(param_1);
    if (e0 < e1)
    {
        uint x = e0;
        e0 = e1;
        e1 = x;
    }
    uint ci = 0u;
    if (e0 != e1)
    {
        uint param_2 = e0;
        float3 p0 = f_d565(param_2);
        uint param_3 = e1;
        float3 p1 = f_d565(param_3);
        float3 v = p1 - p0;
        float iv = 3.0f / dot(v, v);
        uint _446;
        uint _452;
        for (int i_4 = 0; i_4 < 16; i_4++)
        {
            int k = int(clamp((dot(t[i_4].xyz - p0, v) * iv) + 0.5f, 0.0f, 3.0f));
            if (k == 0)
            {
                _446 = 0u;
            }
            else
            {
                if (k == 3)
                {
                    _452 = 1u;
                }
                else
                {
                    _452 = (k == 1) ? 2u : 3u;
                }
                _446 = _452;
            }
            uint c = _446;
            ci |= (c << uint(2 * i_4));
        }
    }
    uint a0 = uint((hi * 255.0f) + 0.5f);
    uint a1 = uint((lo * 255.0f) + 0.5f);
    uint r = a0 | (a1 << uint(8));
    uint g = 0u;
    if (a0 != a1)
    {
        float iv_1 = 7.0f / (hi - lo);
        uint w0 = 0u;
        uint w1 = 0u;
        uint _523;
        uint _530;
        for (int i_5 = 0; i_5 < 16; i_5++)
        {
            int k_1 = int(clamp(((hi - t[i_5].w) * iv_1) + 0.5f, 0.0f, 7.0f));
            if (k_1 == 0)
            {
                _523 = 0u;
            }
            else
            {
                if (k_1 == 7)
                {
                    _530 = 1u;
                }
                else
                {
                    _530 = uint(k_1 + 1);
                }
                _523 = _530;
            }
            uint c_1 = _523;
            int s = 3 * i_5;
            if (s < 16)
            {
                w0 |= ((c_1 << uint(s)) & 65535u);
                if (s > 13)
                {
                    w1 |= (c_1 >> uint(16 - s));
                }
            }
            else
            {
                w1 |= (c_1 << uint(s - 16));
            }
        }
        r |= (w0 << uint(16));
        g = w1;
    }
    f_o = uint4(r, g, e0 | (e1 << uint(16)), ci);
}

struct k_Out { uint4 o : SV_Target0; };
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
