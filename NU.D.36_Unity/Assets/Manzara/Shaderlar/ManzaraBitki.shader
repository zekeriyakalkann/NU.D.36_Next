// Trees, bushes, grass and rocks of Hafta 2 and 3, drawn by BitkiOrtusu from a buffer on the graphics card. Vertex colour: r = self-shadowing,
// g = sway, b = random hue. Near and far versions of a tree cross-fade with a dither.
Shader "NU36/ManzaraBitki"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Colour + alpha", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _IkinciRenk ("Second tint (per plant)", Color) = (1, 1, 1, 1)
        _Kesme ("Alpha cut", Range(0, 1)) = 0.35
        _Gecirgen ("Light through leaves", Range(0, 1)) = 0.35
        _Salinim ("Sway (m)", Range(0, 1)) = 0.12
        [Toggle] _Cim ("Grass: hue from the ground", Float) = 0
        _Solma ("Fade: in from, in to, out from, out to (m)", Vector) = (-2, -1, 100000, 100001)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Manzara.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        float4 _BaseMap_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _IkinciRenk;
            half _Kesme, _Gecirgen, _Salinim, _Cim;
            float4 _Solma;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
            uint numara : SV_InstanceID;
        };

        // All plants round the camera, and the numbers of those that this draw call shows (BitkiOrtusu).
        struct Bitki { float4 yer; float4 donus; };       // xyz position, w size; quaternion
        StructuredBuffer<Bitki> _Bitkiler;
        StructuredBuffer<uint> _Gorunen;

        float3 Dondur(float4 q, float3 v) { return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            half4 veri : TEXCOORD3;      // x self-shadow, y hue, z fade in, w fade out
        };

        Varyings Donustur(Attributes i)
        {
            Varyings o;
            Bitki b = _Bitkiler[_Gorunen[i.numara]];
            float3 kok = b.yer.xyz;
            float3 p = kok + Dondur(b.donus, i.positionOS.xyz * b.yer.w);
            float faz = dot(kok.xz, float2(0.13, 0.17));
            float esinti = Gurultu(kok.xz / 260.0 - _Ruzgar.xy * _Time.y * 0.02).r;
            float s = (sin(_Time.y * 1.3 + faz) * 0.6 + sin(_Time.y * 3.1 + faz * 2.3 + p.y) * 0.25 + esinti * 1.6 - 0.4) * _Ruzgar.z;
            p.xz += _Ruzgar.xy * (s * _Salinim * i.color.g);
            o.positionWS = p;
            o.normalWS = Dondur(b.donus, i.normalOS);
            o.uv = i.uv;
            float d = distance(kok, _WorldSpaceCameraPos);
            o.veri = half4(i.color.r, frac(i.color.b + frac(sin(dot(kok.xz, float2(12.99, 78.23))) * 43.7)),
                           saturate((d - _Solma.x) / (_Solma.y - _Solma.x)), 1 - saturate((d - _Solma.z) / (_Solma.w - _Solma.z)));
            if (_Cim > 0.5) o.veri.y = saturate(CayirKuru(kok.xz) * 0.85h + o.veri.y * 0.3h - 0.07h);
            o.positionCS = TransformWorldToHClip(p);
            return o;
        }

        // Alpha test that keeps the foliage full when mipmaps thin it out, and the dithered cross-fade.
        half4 Kes(float4 positionCS, float2 uv, half4 veri)
        {
            half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            float2 dx = ddx(uv * _BaseMap_TexelSize.zw), dy = ddy(uv * _BaseMap_TexelSize.zw);
            float mip = max(0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))));
            c.a = c.a * (1 + mip * 0.28);
            half kenar = _Kesme > 0 ? saturate((c.a - _Kesme) / max(fwidth(c.a), 1e-3) + 0.5) : 1;
            c.a = kenar;                       // smooth edge through alpha-to-coverage
            clip(kenar - 0.02);
            half t = Titreme(positionCS);
            clip(min(veri.z - t, veri.w - 1 + t) + 0.001);
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Donustur
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = Kes(i.positionCS, i.uv, i.veri);
                half3 renk = c.rgb * lerp(_BaseColor.rgb, _IkinciRenk.rgb, i.veri.y);
                half3 n = normalize(i.normalWS);
                half ic = i.veri.x;
                if (_Kesme <= 0 && _Salinim > 0)
                {
                    // Far trees have no leaf cards: clumps of foliage from noise, darker in between.
                    float3 q = i.positionWS / 34.0;
                    half ust = smoothstep(0.35h, 0.75h, abs(n.y));
                    half yaprak = lerp(Gurultu(abs(n.x) > abs(n.z) ? q.zy : q.xy).b, Gurultu(q.xz).b, ust);
                    yaprak = smoothstep(0.34h, 0.86h, yaprak);
                    ic *= 0.34h + 0.92h * yaprak;
                    renk *= 0.66h + 0.68h * yaprak;
                    half4 yon = Gurultu(q.xz * 1.7 + q.y);
                    n = normalize(n + half3(yon.g - 0.5h, yaprak * 0.5h - 0.2h, yon.r - 0.5h) * 1.3h);
                }
                half3 l = _MainLightPosition.xyz, v = normalize(_WorldSpaceCameraPos - i.positionWS);
                half golge = GunesGolgesi(i.positionWS);
                half ndl = saturate(dot(n, l) * 0.8h + 0.2h);
                half arka = pow(saturate(dot(-v, l)), 4.0h) * 0.8h + 0.2h;
                half3 isik = _MainLightColor.rgb * golge;
                half3 col = renk * (isik * ndl * lerp(0.45h, 1.0h, ic) + (OrtamIsigi(n) + EkIsiklar(i.positionWS, n, i.positionCS)) * ic);
                col += renk * renk * isik * (arka * _Gecirgen * 5.0h * ic);
                return half4(HavaUygula(col, i.positionWS), c.a);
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
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            Varyings vert(Attributes i)
            {
                Varyings o = Donustur(i);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, _LightDirection)));
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Kesme * 0.8h);
                clip(min(i.veri.z, i.veri.w) - 0.5h);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Donustur
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { Kes(i.positionCS, i.uv, i.veri); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Donustur
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { Kes(i.positionCS, i.uv, i.veri); return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
