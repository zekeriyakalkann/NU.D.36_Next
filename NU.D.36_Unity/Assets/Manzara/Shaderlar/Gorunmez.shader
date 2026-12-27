// Draws nothing in the picture; the mesh still casts its shadow.
Shader "NU36/Gorunmez"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert() : SV_POSITION { return float4(2, 2, 2, 1); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
