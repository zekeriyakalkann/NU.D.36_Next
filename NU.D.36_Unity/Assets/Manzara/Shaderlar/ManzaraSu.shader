// River and lakes of Hafta 2 and 3: two moving ripple maps, colour from the water depth, refraction, sky reflection, sun
// glitter and a thin foam line at the bank.
Shader "NU36/ManzaraSu"
{
    Properties
    {
        [NoScaleOffset] [Normal] _Dalga ("Ripples", 2D) = "bump" {}
        _Sig ("Shallow", Color) = (0.16, 0.30, 0.25, 1)
        _Derin ("Deep", Color) = (0.012, 0.050, 0.062, 1)
        _Berraklik ("Clear depth (m)", Range(0.2, 10)) = 2.2
        _DalgaGucu ("Ripple strength", Range(0, 1)) = 0.32
        _Kirilma ("Breakers on the shore", Range(0, 1)) = 0
        _Kopukler ("White caps", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _MANZARA_SADE
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Manzara.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_Dalga);
            TEXTURECUBE(_ManzaraYansima); SAMPLER(sampler_ManzaraYansima);
            CBUFFER_START(UnityPerMaterial)
                half4 _Sig, _Derin;
                float _Berraklik;
                half _DalgaGucu, _Kirilma, _Kopukler;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            // Every octave lies at its own angle, so no two tilings line up into a grid.
            float2 Don(float2 p, float c, float s) { return float2(p.x * c - p.y * s, p.x * s + p.y * c); }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float3 v = _WorldSpaceCameraPos - p;
                float uzak = length(v);
                v /= uzak;
                float2 xz = p.xz;
                float t = _Time.y;
                half2 a = UnpackNormal(SAMPLE_TEXTURE2D(_Dalga, sampler_trilinear_repeat_aniso8, xz / 7.0 + t * float2(0.035, 0.021))).xy * saturate(1.2 - uzak / 600.0);
                half2 b = UnpackNormal(SAMPLE_TEXTURE2D(_Dalga, sampler_trilinear_repeat_aniso8, Don(xz, 0.7986, 0.6018) / 19.0 - t * float2(0.013, 0.024))).xy * saturate(1.2 - uzak / 2200.0);
                half2 c = UnpackNormal(SAMPLE_TEXTURE2D(_Dalga, sampler_trilinear_repeat_aniso8, Don(xz, 0.9336, -0.3584) / 83.0 + t * float2(0.004, -0.006))).xy * saturate(1.25 - uzak / 6000.0);
                half2 e = UnpackNormal(SAMPLE_TEXTURE2D(_Dalga, sampler_trilinear_repeat_aniso8, Don(xz, 0.3420, 0.9397) / 317.0 + t * float2(-0.0012, 0.0017))).xy;
                half2 egim = (a * 0.7h + b + c * 0.7h + e * 0.5h) * _DalgaGucu * (0.65h + 0.7h * Gurultu(Don(xz, 0.8829, 0.4695) / 890.0 + t * 0.0007).r);
                half3 n = normalize(half3(egim.x, 1, egim.y));

                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float suGoz = i.positionCS.w;
                float zeminGoz = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float2 uvK = uv + n.xz * 0.035 * saturate((zeminGoz - suGoz) * 0.3) * saturate(30.0 / uzak);
                float zeminK = LinearEyeDepth(SampleSceneDepth(uvK), _ZBufferParams);
                if (zeminK < suGoz) { uvK = uv; zeminK = zeminGoz; }
                float yol = max(0, zeminK - suGoz) * (uzak / suGoz);         // metres of water along the view ray
                float dik = max(0, zeminGoz - suGoz) * (uzak / suGoz) * saturate(v.y); // and straight down

                half golge = GunesGolgesi(p);
                half3 isik = _MainLightColor.rgb * golge;
                half kalan = exp(-yol / _Berraklik);
                half3 govde = lerp(_Derin.rgb, _Sig.rgb, exp(-dik / 1.6)) * (isik * 0.75h + OrtamIsigi(half3(0, 1, 0)));
            #if defined(_MANZARA_SADE)
                half3 dip = govde;
            #else
                half3 dip = SampleSceneColor(uvK) * half3(0.80h, 0.95h, 0.92h);
            #endif
                half3 renk = lerp(govde, dip, kalan);

                half3 r = reflect(-v, normalize(half3(egim.x * 0.6h, 1, egim.y * 0.6h)));
                r.y = abs(r.y);
                half3 yansi = SAMPLE_TEXTURECUBE_LOD(_ManzaraYansima, sampler_ManzaraYansima, r, 1.0).rgb;
                yansi = lerp(yansi, _YansimaGun.rgb, _YansimaGun.a);
                half f = 0.02h + 0.98h * pow(1 - saturate(dot(half3(egim.x * 0.4h, 1, egim.y * 0.4h), v)), 5);
                renk = lerp(renk, yansi, f * 0.92h);

                half3 hv = normalize(v + _MainLightPosition.xyz);
                half par = pow(saturate(dot(n, hv)), 420.0) * 5.0h + pow(saturate(dot(n, hv)), 60.0) * 0.10h;
                renk += isik * par;

                half kopuk = saturate(1 - dik / (0.16 + 0.22 * Gurultu(xz / 5.0 + t * 0.02).g)) * smoothstep(0.35h, 0.62h, Gurultu(xz / 1.7 - t * 0.03).g) * saturate(1 - uzak / 500.0);
                if (_Kirilma > 0)
                {
                    // Lines of surf that run up the beach: bands of equal depth moving towards the shore.
                    half g = Gurultu(xz / 61.0).r, ince = Gurultu(xz / 4.1 + t * 0.03).g;
                    half faz = frac(dik * 0.62h + t * 0.11h + g * 1.7h);
                    half serit = smoothstep(0.62h, 0.94h, faz) * (1 - smoothstep(0.94h, 1.0h, faz)) * smoothstep(2.3h, 0.5h, dik);
                    kopuk = max(kopuk, saturate(serit * 1.5h) * smoothstep(0.30h, 0.58h, ince) * _Kirilma * saturate(1 - uzak / 2600.0));
                    kopuk = max(kopuk, smoothstep(0.35h, 0.02h, dik) * smoothstep(0.25h, 0.6h, ince) * _Kirilma);
                }
                if (_Kopukler > 0)
                {
                    half tepe = Gurultu(Don(xz, 0.7986, 0.6018) / 211.0 + t * 0.004).r * 0.34h + Gurultu(Don(xz, 0.4067, -0.9135) / 733.0).r * 0.30h + Gurultu(Don(xz, 0.9336, -0.3584) / 27.0 - t * 0.011).g * 0.36h;
                    kopuk = max(kopuk, smoothstep(0.57h, 0.66h, tepe) * smoothstep(0.40h, 0.75h, Gurultu(Don(xz, 0.3420, 0.9397) / 6.3 + t * 0.02).b) * _Kopukler * smoothstep(3.0h, 9.0h, dik) * saturate(1 - uzak / 3000.0));
                }
                renk += EkIsiklar(p, half3(0, 1, 0), i.positionCS) * (govde + 0.02h);
                renk = lerp(renk, (isik + _ManzaraGok) * 0.62h, kopuk * 0.6h);
                return half4(HavaUygula(renk, p), 1);
            }
            ENDHLSL
        }
    }
}
