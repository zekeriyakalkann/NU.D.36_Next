// Things built by hand in the later weeks (hangars, towers, bridge, station, railway, ships, sandbags): the flat colour of the
// material plus structure at real size. The pattern lies on the object's own faces in metres, whatever its scale, so the same
// material fits a crate and a 600 m bridge. Lit by the sun, the sky and the clustered lights (searchlights, fires).
Shader "NU36/YapiYuzeyi"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.5, 0.5, 0.5, 1)
        [NoScaleOffset] _BaseMap ("Own texture (white = none)", 2D) = "white" {}
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        _Yapi ("Structure", Float) = 0
        _Kir ("Dirt and wear", Range(0, 1)) = 0.5
        _Pas ("Rust", Range(0, 1)) = 0
        _Boyut ("Size of the pattern", Range(0.1, 10)) = 1
        [NoScaleOffset] _Gurultu ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #include "Manzara.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Metallic, _Smoothness, _Kir, _Pas, _Yapi;
            float _Boyut;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _YAPI_BOYA _YAPI_BETON _YAPI_TAS _YAPI_AHSAP _YAPI_SAC _YAPI_KIREMIT _YAPI_ASFALT _YAPI_PLAKA _YAPI_KOMUR _YAPI_CUVAL _YAPI_CAM _YAPI_KAYA
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Gurultu);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 p : TEXCOORD1;                 // object position in metres
                float3 n : TEXCOORD2;                 // object normal
                float3 normalWS : TEXCOORD3;
                float2 uv : TEXCOORD4;
                nointerpolation float2 kayma : TEXCOORD5;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                float4x4 m = GetObjectToWorldMatrix();
                float3 olcek = float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
                o.p = i.positionOS.xyz * olcek;
                o.n = i.normalOS / max(olcek, 1e-5);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.kayma = frac(m._m03_m23 * 0.0713) * 17.0; // neighbours do not show the same stains
                return o;
            }

            half4 N(float2 uv) { return SAMPLE_TEXTURE2D(_Gurultu, sampler_trilinear_repeat_aniso8, uv); }
            float Karma(float2 h) { return frac(sin(dot(h, float2(12.9898, 78.233))) * 43758.5453); }
            half Ic(float d, float yari, float fw) { return 1 - smoothstep(yari, yari + max(fw, 1e-4), d); }

            // Height of the relief (m); q = metres on the face, x along, y up (or along z on level faces).
            float Kabart(float2 q, bool duz)
            {
            #if defined(_YAPI_TAS)
                float s = floor(q.y / 0.42), x = q.x + Karma(float2(s, 3)) * 0.9;
                float en = 0.62 + 0.36 * Karma(float2(s, 7));
                float2 f = float2(frac(x / en), frac(q.y / 0.42));
                float2 k = min(f, 1 - f) * float2(en, 0.42);
                return 0.035 * smoothstep(0.0, 0.05, min(k.x, k.y)) + 0.02 * (N(q / 1.3).g - 0.5);
            #elif defined(_YAPI_SAC)
                return 0.018 * sin(q.x * 6.2832 / 0.17);
            #elif defined(_YAPI_KIREMIT)
                float2 f = frac(q / float2(0.24, 0.36));
                return 0.045 * sqrt(saturate(1 - pow(abs(f.x * 2 - 1), 2))) + 0.035 * f.y;
            #elif defined(_YAPI_AHSAP)
                float f = frac(q.y / 0.21);
                return -0.010 * (1 - smoothstep(0.0, 0.06, min(f, 1 - f))) + 0.002 * N(float2(q.x * 0.12, q.y * 2.3)).g;
            #elif defined(_YAPI_BETON)
                float2 f = frac(q / float2(2.4, 1.2));
                f = min(f, 1 - f) * float2(2.4, 1.2);
                return -0.012 * (1 - smoothstep(0.0, 0.03, min(f.x, f.y))) + 0.004 * N(q / 0.7).g;
            #elif defined(_YAPI_PLAKA)
                float2 b = float2(3.0, 1.5), r = q;
                r.x += frac(floor(q.y / b.y) * 0.5) * b.x;
                float2 f = frac(r / b), k = min(f, 1 - f) * b;
                float2 z = abs(frac(r / 0.16) - 0.5) * 0.16;
                float percin = min(k.x, k.y) < 0.11 && min(k.x, k.y) > 0.045 ? 1 - smoothstep(0.010, 0.020, length(z)) : 0;
                return -0.008 * (1 - smoothstep(0.0, 0.018, min(k.x, k.y))) + 0.007 * percin + 0.010 * N(q / 2.9).r;
            #elif defined(_YAPI_KOMUR)
                return 0.10 * N(q / 0.9).b + 0.05 * N(q / 0.37 + 0.3).b;
            #elif defined(_YAPI_CUVAL)
                float s = floor(q.y / 0.21), x = q.x + frac(s * 0.5) * 0.62 + 0.06 * Karma(float2(s, 1));
                float2 f = float2(frac(x / 0.62), frac(q.y / 0.21)) * 2 - 1;
                f *= f; f *= f;
                return 0.085 * sqrt(saturate(1 - f.x)) * sqrt(saturate(1 - f.y));
            #elif defined(_YAPI_KAYA)
                float e = q.y + 1.6 * N(q / 23.0).r;
                return 0.55 * N(float2(q.x / 9.0, e / 5.0)).r + 0.16 * N(q / 2.7).b + 0.10 * N(float2(q.x / 31.0, e / 1.7)).g;
            #elif defined(_YAPI_ASFALT)
                return 0.004 * N(q / 0.31).g;
            #else
                return 0.002 * N(q / 0.8).g;
            #endif
            }

            half4 frag(Varyings i, bool on : SV_IsFrontFace) : SV_Target
            {
                float3 nO = normalize(i.n), a = abs(nO);
                half3 nW = normalize(i.normalWS) * (on ? 1 : -1);
                bool duz = a.y > 0.75 && a.y > max(a.x, a.z);
                float2 q = duz ? (i.p.zx) : (a.x > a.z ? i.p.zy : i.p.xy);     // level: planks and tiles run along z
                q = q / _Boyut + i.kayma;
                float fw = max(length(ddx(q)), length(ddy(q)));
                half4 kaba = N(q / 5.3), ince = N(q / 0.83 + 0.37);
                half leke = kaba.r * 0.6h + ince.g * 0.4h;
                half3 renk = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half parlak = _Smoothness, metal = _Metallic, kapanma = 1;

                float h = Kabart(q, duz);
            #if defined(_YAPI_TAS)
                float s = floor(q.y / 0.42), en = 0.62 + 0.36 * Karma(float2(s, 7));
                float tk = Karma(float2(floor((q.x + Karma(float2(s, 3)) * 0.9) / en), s));
                half gor = saturate(1.3 - fw * 6);
                renk *= lerp(0.86h, (0.68h + 0.5h * tk) * (0.55h + 0.45h * smoothstep(0.008, 0.035, h)), gor);
                renk = lerp(renk, renk * half3(1.08h, 1.0h, 0.86h), tk * 0.7h * gor);
            #elif defined(_YAPI_AHSAP)
                float t = Karma(float2(floor(q.y / 0.21), 5));
                half lif = N(float2(q.x * 0.10 + t * 7, q.y * 2.1)).g;
                renk *= lerp(0.92h, (0.66h + 0.44h * t) * (0.70h + 0.6h * lif) * (0.45h + 0.55h * smoothstep(-0.009, -0.002, h)), saturate(1.3 - fw * 9));
            #elif defined(_YAPI_KIREMIT)
                float t = Karma(floor(q / float2(0.24, 0.36)));
                renk *= lerp(0.85h, (0.66h + 0.6h * t) * (0.5h + 0.5h * saturate(h / 0.035)), saturate(1.3 - fw * 7));
            #elif defined(_YAPI_SAC)
                renk *= lerp(1.0h, 0.82h + 0.18h * saturate(h / 0.018), saturate(1.3 - fw * 9));
            #elif defined(_YAPI_BETON)
                renk *= (0.84h + 0.32h * ince.g) * lerp(1.0h, 0.72h + 0.28h * smoothstep(-0.010, 0.0, h), saturate(1.4 - fw * 12));
            #elif defined(_YAPI_PLAKA)
                float2 b = float2(3.0, 1.5), r = q; r.x += frac(floor(q.y / b.y) * 0.5) * b.x;
                float t = Karma(floor(r / b));
                renk *= (0.92h + 0.14h * t) * lerp(1.0h, 0.62h + 0.38h * smoothstep(-0.004, 0.002, h), saturate(1.4 - fw * 14));
            #elif defined(_YAPI_KOMUR)
                renk *= 0.45h + 1.0h * saturate(h / 0.12);
                parlak = 0.15h + 0.4h * ince.g;
            #elif defined(_YAPI_CUVAL)
                float s = floor(q.y / 0.21);
                float t = Karma(float2(floor((q.x + frac(s * 0.5) * 0.62) / 0.62), s));
                renk *= lerp(0.85h, (0.80h + 0.32h * t) * (0.38h + 0.62h * smoothstep(0.012, 0.055, h)), saturate(1.3 - fw * 7));
            #elif defined(_YAPI_ASFALT)
                half catlak = 1 - smoothstep(0.0, 0.035, abs(N(q / 9.0).r - 0.5) + 0.10 * N(q / 1.1).g - 0.02);
                renk *= (0.78h + 0.44h * ince.g) * (0.82h + 0.36h * kaba.r) * (1 - 0.45h * catlak * saturate(1.3 - fw * 9));
                parlak += 0.12h * (1 - ince.g);
            #elif defined(_YAPI_KAYA)
                renk *= (0.45h + 1.1h * saturate(h / 0.75)) * (0.60h + 0.8h * N(q / 13.0).r) * (0.75h + 0.5h * ince.b);
                renk *= 1 - 0.55h * smoothstep(2.6, 0.4, i.positionWS.y - _SuSeviyesi) * step(0.0, i.positionWS.y - _SuSeviyesi);     // wet foot
                renk = lerp(renk, half3(0.085h, 0.105h, 0.040h) * (0.7h + 0.6h * ince.g), smoothstep(0.62h, 0.86h, nW.y + (ince.r - 0.5h) * 0.5h) * 0.7h);
            #elif defined(_YAPI_CAM)
                parlak = 0.93h;
            #else
                renk *= 0.92h + 0.16h * ince.r;
            #endif

                // Rain streaks on upright faces, dust on level ones, rust where the paint fails.
                half akinti = duz ? 0 : smoothstep(0.50h, 0.72h, N(float2(q.x / 1.9, q.y / 19.0)).g) * smoothstep(0.35h, 0.7h, N(float2(q.x / 0.47, q.y / 13.0 + 0.4)).r + 0.15h);
                renk *= 1 - _Kir * (0.34h * akinti + 0.30h * smoothstep(0.45h, 0.75h, leke));
                parlak = saturate(parlak * (1 - 0.55h * _Kir * leke));
                half pas = _Pas * smoothstep(0.62h - 0.28h * _Pas, 0.80h - 0.2h * _Pas, leke + 0.30h * akinti);
                renk = lerp(renk, half3(0.135h, 0.048h, 0.018h) * (0.6h + 0.9h * ince.g), pas);
                metal *= 1 - pas;
                parlak *= 1 - 0.7h * pas;

                // Relief from the screen derivatives of the height, faded out before it can flicker.
            #if !defined(_YAPI_CAM)
                float3 sx = ddx(i.positionWS), sy = ddy(i.positionWS);
                float3 r1 = cross(sy, nW), r2 = cross(nW, sx);
                float det = dot(sx, r1);
                float hx = ddx(h), hy = ddy(h);
                float3 g = sign(det) * (hx * r1 + hy * r2) * _Boyut;
                half3 nK = normalize(abs(det) * nW - g);
                nW = normalize(lerp(nW, nK, saturate(1.1 - fw * 14)));
            #endif

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = nW;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = 1;
                d.bakedGI = SampleSH(nW);
                SurfaceData s_ = (SurfaceData)0;
                s_.albedo = saturate(renk);
                s_.metallic = metal;
                s_.smoothness = parlak;
                s_.occlusion = kapanma;
                s_.alpha = 1;
                half3 c = UniversalFragmentPBR(d, s_).rgb;
                return half4(HavaUygula(c, i.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 vert(Attributes i) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
            #else
                float3 l = _LightDirection;
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(i.normalOS), l)));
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
