// Clears a part of a target: colour and depth exactly as given. Depth is kept as in OpenGL, 0 near and 1 far.
Shader "Hidden/Korada/temizle"
{
    Properties
    {
        [HideInInspector] k_DYaz ("", Float) = 0
        [HideInInspector] k_Maske ("", Float) = 15
    }
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite [k_DYaz]
            ZTest Always
            ColorMask [k_Maske]

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag

            float4 k_Renk;

            float4 k_vert(uint id : SV_VertexID) : SV_Position { return float4(float2((id << 1) & 2, id & 2) * 2.0 - 1.0, 1.0, 1.0); }
            struct k_Out { float4 a : SV_Target0; float4 b : SV_Target1; };
            k_Out k_frag() { k_Out o; o.a = k_Renk; o.b = k_Renk; return o; }
            ENDHLSL
        }
    }
    Fallback Off
}
