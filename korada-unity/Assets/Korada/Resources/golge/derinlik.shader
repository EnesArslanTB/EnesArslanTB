// Copies the depth of one target into another one.
Shader "Hidden/Korada/derinlik"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite On
            ZTest Always
            ColorMask 0

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag

            Texture2D<float4> k_Kaynak; float4 k_Olcek;

            float4 k_vert(uint id : SV_VertexID) : SV_Position { return float4(float2((id << 1) & 2, id & 2) * 2.0 - 1.0, 1.0, 1.0); }
            void k_frag(float4 p : SV_Position, out float4 c : SV_Target0, out float d : SV_Depth) { c = 0.0; d = k_Kaynak.Load(int3(int2(p.xy * k_Olcek.xy), 0)).x; }
            ENDHLSL
        }
    }
    Fallback Off
}
