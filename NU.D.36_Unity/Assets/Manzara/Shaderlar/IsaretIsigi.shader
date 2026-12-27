// Markers the player looks for, as light instead of painted solids: the column over a target, its lantern, rings on the
// ground. Additive-over-blend, brighter towards the rim, fading at both ends of the column; no shadows.
Shader "NU36/IsaretIsigi"
{
    Properties
    {
        [HDR] _Renk ("Colour", Color) = (1, 0.45, 0.08, 1)
        _Guc ("Opacity", Range(0, 1)) = 0.5
        _Kenar ("Rim power", Range(0.2, 6)) = 1.6
        _Boy ("Fade along local y: from, to, top from, top to", Vector) = (-2, -1.9, 1.9, 2)
        _Halka ("Ring (local xz radius from, to; 0 = solid)", Vector) = (0, 0, 0, 0)
        _Akis ("Moving bands", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Renk;
                half _Guc, _Kenar, _Akis;
                float4 _Boy, _Halka;
            CBUFFER_END

            struct V { float4 positionCS : SV_POSITION; float3 os : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; };
            V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                V o;
                o.os = positionOS.xyz;
                o.ws = TransformObjectToWorld(positionOS.xyz);
                o.n = TransformObjectToWorldNormal(normalOS);
                o.positionCS = TransformWorldToHClip(o.ws);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half a;
                if (_Halka.y > 0)
                {
                    float r = length(i.os.xz), e = fwidth(r);
                    half cizgi = smoothstep(_Halka.x - e, _Halka.x + e, r) * (1 - smoothstep(_Halka.y - e, _Halka.y + e, r));
                    float b = atan2(i.os.z, i.os.x) * 0.15915;
                    half ic = (1 - smoothstep(0.0, _Halka.x, r)) * 0.0h + 0.10h * step(r, _Halka.x);
                    half tarama = smoothstep(0.35, 0.65, abs(frac(b + _Time.y * 0.05) - 0.5) * 2) * 0.25h;
                    a = max(cizgi * (0.75h + tarama), ic);
                }
                else
                {
                    half3 v = normalize(_WorldSpaceCameraPos - i.ws);
                    half k = pow(saturate(abs(dot(normalize(i.n), v))), _Kenar);          // soft at the silhouette, like a beam
                    half uc = smoothstep(_Boy.x, _Boy.y, i.os.y) * (1 - smoothstep(_Boy.z, _Boy.w, i.os.y));
                    half bant = 1 - _Akis + _Akis * smoothstep(0.2, 1.0, 0.5 + 0.5 * sin(i.ws.y * 0.16 - _Time.y * 2.2));
                    a = k * uc * bant * smoothstep(6.0, 70.0, distance(_WorldSpaceCameraPos, i.ws)); // never blinds the pilot inside it
                }
                return half4(_Renk.rgb, saturate(a * _Guc * _Renk.a));
            }
            ENDHLSL
        }
    }
}
