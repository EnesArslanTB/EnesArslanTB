// Shows the finished picture. The game writes values that are ready for the display (sRGB); a project in linear space gets them back as light, because it encodes them itself.
Shader "Hidden/Korada/ekran"
{
    Properties
    {
        [HideInInspector] _MainTex ("", 2D) = "black" {}
        [HideInInspector] k_Ust ("", 2D) = "black" {}
    }
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex k_vert
            #pragma fragment k_frag

            float4x4 unity_ObjectToWorld; float4x4 unity_MatrixVP;
            Texture2D<float4> _MainTex; SamplerState sampler_MainTex; Texture2D<float4> k_Ust; SamplerState samplerk_Ust;
            float k_Dogrusal; float k_Ters; float k_UstVar; float k_UstTers;

            struct k_Mid { float4 pos : SV_Position; float2 uv : TEXCOORD0; };
            k_Mid k_vert(float4 p : POSITION, float2 uv : TEXCOORD0) { k_Mid o; o.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(p.xyz, 1.0))); o.uv = uv; return o; }
            float4 k_frag(k_Mid i) : SV_Target
            {
                float2 u = i.uv; if (k_Ters > 0.5) u.y = 1.0 - u.y; float3 c = _MainTex.SampleLevel(sampler_MainTex, u, 0.0).rgb;
                if (k_UstVar > 0.5) { float4 t = k_Ust.SampleLevel(samplerk_Ust, float2(u.x, k_UstTers > 0.5 ? 1.0 - u.y : u.y), 0.0); c = c * (1.0 - t.a) + t.rgb; }
                c = saturate(c); if (k_Dogrusal > 0.5) { float3 a = c / 12.92, b = pow(abs((c + 0.055) / 1.055), 2.4), s = step(c, 0.04045); c = lerp(b, a, s); }
                return float4(c, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
