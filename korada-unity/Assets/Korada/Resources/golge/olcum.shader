// Small test drawings that GpuUnity makes once at start to learn how this machine and this Unity behave: which way round a viewport counts, which faces are
// culled, which way depth is compared, what the comparison sampler answers, whether sRGB textures are decoded.
Shader "Hidden/Korada/olcum"
{
    Properties
    {
        [HideInInspector] k_Yuz ("", Float) = 0
        [HideInInspector] k_DBak ("", Float) = 8
    }
    HLSLINCLUDE
    float k_Z; Texture2D<float4> k_Kaynak; Texture2DArray<float4> k_Dizi; SamplerState samplerk_Dizi; SamplerComparisonState k_sampler_linear_clamp_compare;
    float4 k_Full(uint id, float z) { return float4(float2((id << 1) & 2, id & 2) * 2.0 - 1.0, z, 1.0); }
    float4 k_vert(uint id : SV_VertexID) : SV_Position { return k_Full(id, k_Z); }
    ENDHLSL
    SubShader
    {
        Pass // 0: every pixel holds its own place, as the graphics card counts it
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag
            float4 k_frag(float4 p : SV_Position) : SV_Target { return float4((floor(p.y) + 1.0) / 255.0, (floor(p.x) + 1.0) / 255.0, 64.0 / 255.0, 1.0); }
            ENDHLSL
        }
        Pass // 1: left a triangle that is a front face for OpenGL, right one that is a back face
        {
            Cull [k_Yuz] ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_iki
            #pragma fragment k_frag
            float4 k_iki(uint id : SV_VertexID) : SV_Position
            {
                float2 p = id == 0 ? float2(-1.0, -1.0) : id == 1 ? float2(0.0, -1.0) : id == 2 ? float2(-1.0, 1.0) : id == 3 ? float2(0.0, -1.0) : id == 4 ? float2(0.0, 1.0) : float2(1.0, -1.0);
                return float4(p.x, -p.y, 0.5, 1.0);
            }
            float4 k_frag(float4 p : SV_Position, bool f : SV_IsFrontFace) : SV_Target { return float4(f ? 1.0 : 128.0 / 255.0, 1.0, 1.0, 1.0); }
            ENDHLSL
        }
        Pass // 2: draws at depth k_Z and leaves that number as colour
        {
            Cull Off ZWrite On ZTest [k_DBak]
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag
            float4 k_frag(float4 p : SV_Position) : SV_Target { return float4(k_Z, k_Z, k_Z, 1.0); }
            ENDHLSL
        }
        Pass // 3: shows a depth texture
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag
            float4 k_frag(float4 p : SV_Position) : SV_Target { return float4(k_Kaynak.Load(int3(int2(p.xy), 0)).xxx, 1.0); }
            ENDHLSL
        }
        Pass // 4: asks the comparison sampler with numbers below, at and above the stored depth 0.5
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag
            float4 k_frag(float4 p : SV_Position) : SV_Target
            {
                return float4(k_Kaynak.SampleCmpLevelZero(k_sampler_linear_clamp_compare, float2(0.5, 0.5), 0.25), k_Kaynak.SampleCmpLevelZero(k_sampler_linear_clamp_compare, float2(0.5, 0.5), 0.75), k_Kaynak.SampleCmpLevelZero(k_sampler_linear_clamp_compare, float2(0.5, 0.5), 0.5), 1.0);
            }
            ENDHLSL
        }
        Pass // 5: shows an array texture
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag
            float4 k_frag(float4 p : SV_Position) : SV_Target { return k_Dizi.SampleLevel(samplerk_Dizi, float3(0.5, 0.5, 0.0), 0.0); }
            ENDHLSL
        }
    }
    Fallback Off
}
