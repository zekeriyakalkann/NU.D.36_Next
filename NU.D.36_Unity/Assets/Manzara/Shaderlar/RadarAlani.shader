// Field of view of the Hafta 2 radar on the ground: border, range rings every quarter, a sweep and a faint fill.
Shader "NU36/RadarAlani"
{
    Properties { _Renk ("Colour", Color) = (1, 0.3, 0.2, 1) _Menzil ("Range (m)", Float) = 100 _YariAci ("Half-angle (rad)", Float) = 0.785 }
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
            #include "Manzara.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Renk;
                float _Menzil, _YariAci;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            V vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                V o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = uv;
                return o;
            }
            half Cizgi(float d, float yari, float pay) { float w = max(fwidth(d), 1e-4); return 1 - smoothstep(yari, yari + w * pay, abs(d)); }
            half4 frag(V i) : SV_Target
            {
                float r = i.uv.y * _Menzil;                              // metres from the radar
                float yan = (1 - abs(i.uv.x)) * _YariAci * r;            // metres to the side border
                half cizgi = max(Cizgi(yan, 0.16, 1.4), Cizgi(_Menzil - r, 0.22, 1.4));
                half halka = 0;
                for (int k = 1; k < 4; k++) halka = max(halka, Cizgi(r - _Menzil * 0.25 * k, 0.07, 1.4));
                float tarama = frac(_Time.y * 0.28);                     // sweep from side to side
                float s = (tarama * 2 - 1) - i.uv.x;
                half kuyruk = s > 0 ? exp(-s * 5.0) : 0;
                half dolgu = 0.045 + 0.05 * smoothstep(0.4, 1.0, i.uv.y);
                half a = max(max(cizgi * 0.62, halka * 0.26), dolgu + kuyruk * 0.09) * smoothstep(0.03, 0.10, i.uv.y);
                half3 c = _Renk.rgb * _Renk.rgb * (0.8 + cizgi * 0.5 + kuyruk * 0.4);
                return half4(HavaUygula(c, i.positionWS), a * _Renk.a);
            }
            ENDHLSL
        }
    }
}
