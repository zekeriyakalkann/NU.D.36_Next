// Studio backdrop behind the model of Hafta 6: a soft vertical gradient, no clouds, no sun.
Shader "NU36/MaketGok"
{
    Properties
    {
        _Ust ("Top", Color) = (0.20, 0.36, 0.56, 1)
        _Ufuk ("Horizon", Color) = (0.74, 0.82, 0.90, 1)
        _Alt ("Below", Color) = (0.55, 0.57, 0.60, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ust, _Ufuk, _Alt;
            CBUFFER_END
            struct V { float4 c : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.c = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                half y = normalize(i.d).y;
                half3 c = y > 0 ? lerp(_Ufuk.rgb, _Ust.rgb, pow(saturate(y), 0.55)) : lerp(_Ufuk.rgb, _Alt.rgb, saturate(-y * 6));
                c += (frac(sin(dot(i.c.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5) / 255.0;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
