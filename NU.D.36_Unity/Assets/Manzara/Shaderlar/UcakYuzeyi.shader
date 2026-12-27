// Surface detail for models without texture coordinates (the NU.D.36 has none): everything is computed from the position in
// the model. The base colour, metal and gloss values stay those of the Blender materials; the shader adds the relief of
// ribs, stringers, panel seams and rivets, brushed metal, wood grain and a little wear. Also used by the balloon (gores)
// and the props of the emplacement.
Shader "NU36/UcakYuzeyi"
{
    Properties
    {
        _BaseColor ("Base colour", Color) = (0.7, 0.7, 0.7, 1)
        _IkinciRenk ("Second colour (balloon, bags)", Color) = (0.7, 0.7, 0.7, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5
        [KeywordEnum(Duz, Kumas, Govde, Metal, Ahsap, Lastik, Deri, Balon, Hasir)] _Tur ("Kind", Float) = 0
        _Kabartma ("Relief", Range(0, 2)) = 1
        _Kir ("Wear", Range(0, 1)) = 0.35
        _Aralik ("Rib / plank spacing (m)", Float) = 0.3
        _Olcu ("x axis height, y firewall z, z tail z; w = 1: ribs / grain across the other axis", Vector) = (0, 2.4, -3.6, 0)
        [NoScaleOffset] _Gurultu ("Noise", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off   // the model is one skin: cockpit and cowling are open to the eye

        HLSLINCLUDE
        #include "Manzara.hlsl"
        TEXTURE2D(_Gurultu);
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _IkinciRenk;
            half _Metallic, _Smoothness, _Tur, _Kabartma, _Kir;
            float _Aralik;
            float4 _Olcu;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _TUR_DUZ _TUR_KUMAS _TUR_GOVDE _TUR_METAL _TUR_AHSAP _TUR_LASTIK _TUR_DERI _TUR_BALON _TUR_HASIR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalOS : TEXCOORD2;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionOS = i.positionOS.xyz;
                o.normalOS = i.normalOS;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 N(float2 uv) { return SAMPLE_TEXTURE2D(_Gurultu, sampler_trilinear_repeat_aniso8, uv); }

            // Noise laid on along the dominant axis of the surface.
            half4 Uc(float3 p, float3 n, float s)
            {
                float3 w = pow(abs(n), 6); w /= w.x + w.y + w.z;
                return N(p.zy * s) * w.x + N(p.xz * s) * w.y + N(p.xy * s) * w.z;
            }

            float Tekrar(float x, float a) { return abs(frac(x / a + 0.5) - 0.5) * a; }  // distance to the nearest multiple of a
            float Cizgi(float d, float yari, float fw) { return 1 - smoothstep(yari, yari + max(fw * 1.2, 0.0012), d); }

            // Relief height in metres.
            float Kabart(float3 p, float fw)
            {
            #if defined(_TUR_KUMAS)
                float k = _Olcu.w > 0.5 ? p.y : p.x;
                return -0.0065 * pow(abs(sin(frac(k / _Aralik) * PI)), 0.8) + 0.0012 * Cizgi(Tekrar(k, _Aralik), 0.013, fw);
            #elif defined(_TUR_GOVDE)
                float a = atan2(p.x, p.y - _Olcu.x);
                float arka = smoothstep(_Olcu.y - 0.05, _Olcu.y - 0.30, p.z);              // fabric over stringers behind the metal nose
                float kiris = -0.0075 * pow(abs(sin(a * 9.0)), 0.8) * arka * smoothstep(_Olcu.z, _Olcu.z + 1.2, p.z);
                float dikis = Cizgi(Tekrar(p.z - _Olcu.y, 0.56), 0.0035, fw);
                return kiris - 0.0022 * dikis;
            #elif defined(_TUR_AHSAP)
                return 0;
            #elif defined(_TUR_HASIR)
                return 0.006 * sin((p.x + p.z) * 105) * sin(p.y * 90 + (frac((p.x + p.z) * 105 / TWO_PI) < 0.5 ? 0 : PI));
            #elif defined(_TUR_BALON)
                float a = atan2(p.x, p.z) / TWO_PI * 16.0;                                 // sixteen gores; a sphere of radius 0.5
                float yanal = sqrt(saturate(1 - 4 * p.y * p.y));
                float s = 0.0135 * pow(abs(sin(a * PI)), 0.55) * yanal;
                return s + 0.0016 * Cizgi(Tekrar(p.y, 0.125), 0.002, fw);
            #else
                return 0;
            #endif
            }

            half4 frag(Varyings i, bool on : SV_IsFrontFace) : SV_Target
            {
                float3 p = i.positionOS, n = normalize(i.normalOS) * (on ? 1 : -1);
                float fw = max(length(ddx(p)), length(ddy(p)));
                float yakin = saturate(1.2 - fw * 40.0);                                   // 1 = millimetres per pixel, 0 = several centimetres
                half4 ince = Uc(p, n, 1.7), kaba = Uc(p, n, 0.23);
                half3 renk = _BaseColor.rgb;
                half parlak = _Smoothness, metal = _Metallic, kapanma = 1;

                float e = max(0.004, fw);
                float h0 = Kabart(p, fw);
                float3 g = float3(Kabart(p + float3(e, 0, 0), fw), Kabart(p + float3(0, e, 0), fw), Kabart(p + float3(0, 0, e), fw)) - h0;
                g /= e;
                half leke = kaba.r * 0.6h + ince.g * 0.4h;

            #if defined(_TUR_KUMAS)
                float kaburga = _Olcu.w > 0.5 ? p.y : p.x;
                float bant = Cizgi(Tekrar(kaburga, _Aralik), 0.014, fw);
                half kose = saturate(1 - abs(Tekrar(kaburga, _Aralik) - 0.019) / max(0.006, fw * 0.7)); // dust along the tapes
                renk *= 0.90h + 0.04h * bant - 0.10h * kose - 0.20h * _Kir * smoothstep(0.40h, 0.72h, leke) - 0.10h * _Kir * ince.r;
                float dokuma = (sin(p.x * 1900) * sin(p.z * 1900)) * saturate(1 - fw * 1500);
                renk *= 1 + 0.05 * dokuma;
                parlak -= 0.12h * leke;
                kapanma = 1 - 0.10h * (1 - pow(abs(sin(frac(kaburga / _Aralik) * PI)), 0.25)) * yakin;
            #elif defined(_TUR_GOVDE)
                float dik = Tekrar(p.z - _Olcu.y, 0.56), a = atan2(p.x, p.y - _Olcu.x);
                float on_ = smoothstep(_Olcu.y - 0.28, _Olcu.y - 0.22, p.z);
                float dikis = Cizgi(dik, 0.0028, fw);
                float percin = Cizgi(length(float2(abs(dik - 0.022), Tekrar(a * 0.45, 0.045))), 0.0045, fw) * saturate(1 - fw * 160);
                renk *= 1 - 0.50 * dikis * saturate(1 - fw * 45) - 0.22 * percin;
                g += n * 0;
                // Oil and exhaust behind the engine, dust under the belly and at the tail.
                float yag = smoothstep(_Olcu.y - 2.4, _Olcu.y + 0.5, p.z) * smoothstep(0.05, -0.75, n.y + ince.r * 0.25 - 0.12);
                float iz = smoothstep(0.42h, 0.72h, N(float2(a * 0.9, p.z * 0.07)).r);
                renk = lerp(renk, renk * half3(0.40h, 0.35h, 0.30h), saturate(yag * (0.25 + 0.75 * iz)) * _Kir);
                renk *= 0.91h - 0.20h * _Kir * smoothstep(0.40h, 0.72h, leke) - 0.08h * _Kir * ince.r;
                parlak = lerp(parlak + 0.12h * on_, 0.25h, _Kir * smoothstep(0.5h, 0.8h, leke) * 0.5h);
                metal = lerp(metal, 0.35h, on_ * 0.5h);
            #elif defined(_TUR_METAL)
                float a = atan2(p.x, p.y - _Olcu.x);
                half fir = N(float2(a * 0.3, p.z * 9.0)).g;                                // brushed round the ring
                parlak = saturate(parlak - 0.22h * fir - 0.18h * _Kir * leke);
                renk *= 0.80h + 0.16h * fir - 0.30h * _Kir * smoothstep(0.5h, 0.8h, leke);
            #elif defined(_TUR_AHSAP)
                // Grain along the plank (_Olcu.w = 1: along x, otherwise along y).
                float3 q = _Olcu.w > 0.5 ? p.yxz : p;
                half damar = N(float2((q.x + q.z * 0.8) * 1.7, q.y * 0.10)).r, lif = N(float2((q.x + q.z) * 6.0, q.y * 0.35)).g;
                half yil = 0.5h + 0.5h * sin((q.x + q.z * 0.7) * 75.0 + damar * 21.0);
                renk *= lerp(1.0h, 0.72h + 0.46h * yil, saturate(1 - fw * 120)) * (0.72h + 0.56h * lif);
                parlak -= 0.10h * lif;
            #elif defined(_TUR_HASIR)
                half orgu = sin((p.x + p.z) * 105) * sin(p.y * 90 + (frac((p.x + p.z) * 105 / TWO_PI) < 0.5 ? 0 : PI));
                renk *= lerp(1.0h, 0.68h + 0.5h * orgu, saturate(1 - fw * 60)) * (0.75h + 0.5h * ince.g);
            #elif defined(_TUR_LASTIK)
                renk = lerp(renk, half3(0.17h, 0.15h, 0.12h), _Kir * smoothstep(0.42h, 0.7h, leke) * 0.7h);
            #elif defined(_TUR_DERI)
                half gren = Uc(p, n, 11.0).b;
                renk *= 0.78h + 0.40h * gren;
                parlak = saturate(parlak - 0.20h * gren);
            #elif defined(_TUR_BALON)
                float d = atan2(p.x, p.z) / TWO_PI * 16.0;
                half serit = step(0.5, frac(floor(d) * 0.5));
                float dikis = Cizgi(abs(frac(d + 0.5) - 0.5) / 16.0 * TWO_PI * sqrt(saturate(0.25 - p.y * p.y)), 0.0022, fw);
                renk = lerp(_BaseColor.rgb, _IkinciRenk.rgb, serit);
                renk = lerp(renk, _BaseColor.rgb * 0.55h, smoothstep(0.445, 0.452, abs(p.y)));  // crown and skirt
                renk *= (1 - 0.30 * dikis) * (0.93h + 0.14h * ince.r) * (1 - 0.18h * _Kir * leke);
                kapanma = 1 - 0.25h * (1 - pow(abs(sin(d * PI)), 0.3)) * sqrt(saturate(1 - 4 * p.y * p.y));
            #else
                half4 orta = Uc(p, n, 0.9);
                renk = lerp(renk, _IkinciRenk.rgb, _IkinciRenk.a * smoothstep(0.35h, 0.65h, orta.r));
                renk *= 0.86h + 0.28h * ince.g - 0.20h * _Kir * smoothstep(0.5h, 0.8h, leke);
                parlak = saturate(parlak - 0.18h * _Kir * leke);
            #endif

                if (!on) { renk *= 0.30h; parlak *= 0.5h; kapanma *= 0.45h; }                // inside of the skin
                g -= n * dot(g, n);
                n = normalize(n - g * _Kabartma);

                InputData d_ = (InputData)0;
                d_.positionWS = i.positionWS;
                d_.positionCS = i.positionCS;
                d_.normalWS = normalize(TransformObjectToWorldNormal(n));
                d_.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d_.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d_.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d_.shadowMask = 1;
                d_.bakedGI = SampleSH(d_.normalWS);

                SurfaceData s = (SurfaceData)0;
                s.albedo = saturate(renk);
                s.metallic = metal;
                s.smoothness = saturate(parlak);
                s.occlusion = kapanma;
                s.alpha = 1;
                half3 c = UniversalFragmentPBR(d_, s).rgb;
            #if defined(_TUR_BALON)
                // Sun through the thin fabric.
                half arka = saturate(dot(-d_.normalWS, _MainLightPosition.xyz) * 0.7h + 0.3h);
                c += renk * renk * _MainLightColor.rgb * arka * 0.22h;
            #endif
                return half4(HavaUygula(c, i.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(Attributes i) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(i.normalOS), _LightDirection)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half4 frag(float4 c : SV_POSITION) : SV_Target { return c.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(Attributes i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
