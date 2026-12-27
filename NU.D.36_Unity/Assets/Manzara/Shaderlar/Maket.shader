// The grey box of Hafta 6 as an architect's model: matt card with a faint grain, a drawn edge on every block, and the
// map's grid (200 m squares, 50 m sub-lines) on the ground sheet.
Shader "NU36/Maket"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.6, 0.6, 0.6, 1)
        _Smoothness ("Gloss", Range(0, 1)) = 0.12
        [Toggle] _Izgara ("Map grid", Float) = 0
        _Kose ("Grid: corner x, z, square (m)", Vector) = (0, 0, 200, 0)
        [NoScaleOffset] _Gurultu ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Smoothness, _Izgara;
            float4 _Kose;
        CBUFFER_END
        TEXTURE2D(_Gurultu); SAMPLER(sampler_Gurultu);
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half fog : TEXCOORD2; float2 uv : TEXCOORD3; };
            V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                V o;
                o.ws = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.uv = uv;
                return o;
            }

            // Lines of a grid with their own width in metres, never thinner than a pixel (then paler instead).
            half Cizgiler(float2 p, float aralik, float en)
            {
                float2 f = abs(frac(p / aralik + 0.5) - 0.5) * aralik, w = max(fwidth(p), 1e-4);
                float2 g = max(en, w);
                float2 a = (1 - smoothstep(g * 0.5, g * 0.5 + w, f)) * saturate(en / w);
                return max(a.x, a.y);
            }

            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float2 duz = abs(n.y) > 0.6 ? i.ws.xz : float2(i.ws.x + i.ws.z, i.ws.y);
                half doku = SAMPLE_TEXTURE2D(_Gurultu, sampler_Gurultu, duz / 37.0).g * 0.5h + SAMPLE_TEXTURE2D(_Gurultu, sampler_Gurultu, duz / 260.0).r * 0.5h;
                half3 renk = _BaseColor.rgb * (0.91h + 0.18h * doku);
                if (_Izgara > 0.5)
                {
                    float2 p = i.ws.xz - _Kose.xy;
                    renk = lerp(renk, renk * 0.72h, Cizgiler(p, _Kose.z * 0.25, 0.5) * 0.55h);
                    renk = lerp(renk, half3(0.045h, 0.07h, 0.10h), Cizgiler(p, _Kose.z, 1.6) * 0.8h);
                }
                else
                {
                    // Drawn edges: where the face ends.
                    float2 k = min(i.uv, 1 - i.uv), w = max(fwidth(i.uv), 1e-5);
                    half kenar = 1 - smoothstep(0.6, 1.8, min(k.x / w.x, k.y / w.y));
                    renk *= 1 - 0.45h * kenar;
                }
                Light isik = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, half4(1, 1, 1, 1));
                half ao = 1;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                ao = f.indirectAmbientOcclusion;
            #endif
                half3 h = normalize(v + isik.direction);
                half us = exp2(3 + _Smoothness * 7);
                half parilti = pow(saturate(dot(n, h)), us) * _Smoothness * _Smoothness * 0.6h;
                half fr = pow(1 - saturate(dot(n, v)), 5) * _Smoothness;
                half3 g = isik.color * isik.shadowAttenuation * saturate(dot(n, isik.direction));
                half3 col = renk * (g + SampleSH(n) * ao) + g * parilti + SampleSH(reflect(-v, n)) * fr;
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float4 c = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(positionOS.xyz), TransformObjectToWorldNormal(normalOS), _LightDirection));
            #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
            #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return c;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 frag(float4 c : SV_POSITION) : SV_Target { return c.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 c : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) { V o; o.c = TransformObjectToHClip(positionOS.xyz); o.n = TransformObjectToWorldNormal(normalOS); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
