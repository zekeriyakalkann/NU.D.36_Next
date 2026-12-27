// Photographic sky (Poly Haven, upper part of an equirectangular HDR) whose horizon melts into the haze colour of
// Manzara.hlsl, so the far ground ends without an edge. The sun disc is drawn here, where the directional light points.
Shader "NU36/ManzaraGokyuzu"
{
    Properties
    {
        [NoScaleOffset] _Gok ("Sky (upper part of a lat-long)", 2D) = "black" {}
        _Donus ("Rotation (0..1)", Range(0, 1)) = 0
        _EnAlt ("Lowest elevation in the picture (deg)", Float) = -5.625
        _Parlaklik ("Exposure", Range(0, 4)) = 1
        _Doygunluk ("Saturation", Range(0, 2)) = 1
        _Ton ("Tint", Color) = (1, 1, 1, 1)
        _Ufuk ("Haze height", Range(1, 60)) = 16
        _Zemin ("Below the horizon (reflection only)", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Manzara.hlsl"

            TEXTURE2D(_Gok);
            SAMPLER(sampler_linear_repeatU_clampV);
            CBUFFER_START(UnityPerMaterial)
                float _Donus, _EnAlt;
                half _Parlaklik, _Doygunluk, _Ufuk;
                half4 _Zemin, _Ton;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 yon : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.yon = positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.yon);
                float2 uv;
                uv.x = atan2(d.x, d.z) * INV_TWO_PI + _Donus;
                uv.y = (degrees(asin(clamp(d.y, -1, 1))) - _EnAlt) / (90.0 - _EnAlt);
                half3 c = SAMPLE_TEXTURE2D_LOD(_Gok, sampler_linear_repeatU_clampV, uv, 0).rgb;
                c = lerp(dot(c, half3(0.2126h, 0.7152h, 0.0722h)).xxx, c, _Doygunluk) * _Parlaklik;
                // Only the blue between the clouds takes the tint; white stays white.
                half mavi = saturate((c.b - c.r) / max(c.b, 1e-3h) * 2.2h);
                c *= lerp(1.0h, _Ton.rgb, mavi);
                half s = saturate(dot(d, _MainLightPosition.xyz));
                c += _MainLightColor.rgb * (smoothstep(0.99985, 0.99997, s) * 14.0 + pow(s, 900.0) * 0.9);
                half ufuk = d.y > 0 ? exp(-d.y * _Ufuk) : 1;
                c = lerp(c, HavaRengi(normalize(float3(d.x, max(d.y, 0.0), d.z))), ufuk);
                c = lerp(c, _Zemin.rgb, _Zemin.a * smoothstep(0.0, -0.06, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
