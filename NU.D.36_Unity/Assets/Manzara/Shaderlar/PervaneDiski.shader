// Turning propeller: two blades smeared over the disc, lighter where the sun is behind it.
Shader "NU36/PervaneDiski"
{
    Properties { _Renk ("Blade colour", Color) = (0.20, 0.10, 0.05, 1) _Uc ("Tip colour", Color) = (0.42, 0.26, 0.10, 1) _Devir ("Angle (rad)", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Manzara.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Renk, _Uc;
                float _Devir;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0) { V o; o.positionCS = TransformObjectToHClip(positionOS.xyz); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float r = length(i.uv), a = atan2(i.uv.y, i.uv.x) - _Devir;
                half dilim = pow(abs(cos(a)), 6.0);                         // two soft blades
                half kapla = lerp(0.42, 0.10, smoothstep(0.12, 0.95, r)) * (0.55 + 0.9 * dilim);
                half kenar = smoothstep(1.0, 0.985, r) * smoothstep(0.08, 0.14, r);
                half uc = smoothstep(0.90, 0.925, r);
                half3 c = lerp(_Renk.rgb, _Uc.rgb, uc * 0.55) * (_MainLightColor.rgb * 0.5 + OrtamIsigi(half3(0, 1, 0)) + 0.05);
                c += _MainLightColor.rgb * 0.05 * pow(saturate(1 - abs(frac(a / PI - 0.18) - 0.5) * 2.0), 10) ;
                return half4(c, saturate(kapla) * kenar * (1 + uc * 0.10));
            }
            ENDHLSL
        }
    }
}
