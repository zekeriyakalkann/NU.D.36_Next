// Shared by the scenery shaders of Hafta 1-3: sun with shadows and drifting cloud shadows, hemisphere light, haze that
// matches the sky at the horizon. The globals are set by ManzaraOrtami.cs.
#ifndef NU36_MANZARA_INCLUDED
#define NU36_MANZARA_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

half3 _ManzaraGok, _ManzaraYan, _ManzaraZemin;   // ambient light from above, the side, below (linear)
half3 _HavaRenk, _HavaGunes;                      // haze away from the sun and towards it (linear)
float4 _Hava;                                     // x density at sea level (1/m), y 1/scale height, z sea level, w: density of a scene with exponential-squared fog (night)
half4 _YansimaGun;                                // rgb sky colour that replaces the baked reflection, a how much of it (dawn)
float4 _BulutGolge;                               // xy drift (m), z 1/size, w darkness 0..1
float4 _Ruzgar;                                   // xy direction, z strength, w unused
float _SuSeviyesi;                                // water surface (m)
TEXTURE2D(_ManzaraGurultu);                       // tileable noise: r soft, g fine, b cells
SAMPLER(sampler_linear_repeat);
SAMPLER(sampler_trilinear_repeat_aniso8);
// Low graphics: integrated chips spend most of the frame on the anisotropic reads of the ground, so they read once, a little sharper.
#if defined(_MANZARA_SADE)
SAMPLER(sampler_trilinear_repeat);
#define DOKU(t, s, uv) SAMPLE_TEXTURE2D_BIAS(t, sampler_trilinear_repeat, uv, -0.6)
#else
#define DOKU(t, s, uv) SAMPLE_TEXTURE2D(t, s, uv)
#endif

// Pixels take the right mip level (no shimmer far away); vertices have no derivatives.
#if defined(SHADER_STAGE_FRAGMENT)
half4 Gurultu(float2 uv) { return DOKU(_ManzaraGurultu, sampler_trilinear_repeat_aniso8, uv); }
#else
half4 Gurultu(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_ManzaraGurultu, sampler_linear_repeat, uv, 0); }
#endif

// How dry the meadow is, 0..1; the ground and the grass standing on it use the same function.
half CayirKuru(float2 xz)
{
    half n = Gurultu(xz / 640.0 + 0.13).r * 0.62h + Gurultu(xz / 97.0 + 0.31).r * 0.38h;
    return smoothstep(0.36h, 0.66h, n);
}

// A ground photo reduced to its fine structure: divided by its own local average, so neither its colour cast nor its large
// stains (which would show the tiling) remain. 1 = average.
half3 YapiOrani(half3 c, half3 o, half guc)
{
    half3 k = half3(0.3h, 0.59h, 0.11h);
    half a = dot(c, k) / max(dot(o, k), 0.01h);
    half3 r = lerp(a.xxx, c / max(o, 0.015h), 0.16h);
    return max(0.0h, 1.0h + (min(r, 3.0h) - 1.0h) * guc);
}

half3 Yapi(TEXTURE2D_PARAM(t, s), float2 uv, half guc)
{
    return YapiOrani(DOKU(t, s, uv).rgb, SAMPLE_TEXTURE2D_LOD(t, s, uv, 7).rgb, guc);
}

// 1 = full sun, less under a cloud.
half BulutGolgesi(float3 positionWS)
{
    float2 p = (positionWS.xz + _MainLightPosition.xz / max(_MainLightPosition.y, 0.2) * (600.0 - positionWS.y) + _BulutGolge.xy) * _BulutGolge.z;
    half n = Gurultu(p).r * 0.7h + Gurultu(p * 2.7 + 0.37).r * 0.3h;
    return 1.0h - _BulutGolge.w * smoothstep(0.52h, 0.68h, n);
}

half3 OrtamIsigi(half3 n)
{
    half3 yan = _ManzaraYan;
    return n.y > 0 ? lerp(yan, _ManzaraGok, n.y) : lerp(yan, _ManzaraZemin, -n.y);
}

// Shadow of the main light with the distance fade, times the cloud shadow.
half GunesGolgesi(float3 positionWS)
{
    half golge = 1;
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    float4 sc = TransformWorldToShadowCoord(positionWS);
    golge = MainLightRealtimeShadow(sc);
    golge = lerp(golge, 1, GetMainLightShadowFade(positionWS));
#endif
    return golge * BulutGolgesi(positionWS);
}

half EkranKarartmasi(float4 positionCS)
{
#if defined(_SCREEN_SPACE_OCCLUSION)
    return SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
#else
    return 1;
#endif
}

half3 HavaRengi(half3 yon)
{
    half s = saturate(dot(yon, _MainLightPosition.xyz));
    return lerp(_HavaRenk, _HavaGunes, s * s * s * 0.55h + pow(s, 24.0h) * 0.35h);
}

// Aerial perspective: density falls with height; blue light is scattered a little more than red.
half3 HavaUygula(half3 renk, float3 positionWS)
{
    float3 v = positionWS - _WorldSpaceCameraPos;
    float uzaklik = length(v);
    if (_Hava.w > 0)
    {
        half sis = exp(-_Hava.w * _Hava.w * uzaklik * uzaklik);
        return renk * sis + _HavaRenk * (1 - sis);
    }
    float h0 = max(0, _WorldSpaceCameraPos.y - _Hava.z) * _Hava.y, dh = v.y * _Hava.y;
    float ort = exp(-h0) * (abs(dh) > 1e-3 ? (1 - exp(-dh)) / dh : 1);
    float derinlik = _Hava.x * uzaklik * ort;
    half3 gecen = exp(-derinlik * float3(0.82, 1.0, 1.24));
    return renk * gecen + HavaRengi(v / max(uzaklik, 1e-3)) * (1 - gecen);
}

// Searchlights, landing light, fires: the clustered lights near a point.
half3 EkIsiklar(float3 positionWS, half3 n, float4 positionCS)
{
    half3 toplam = 0;
#if USE_CLUSTER_LIGHT_LOOP
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    LIGHT_LOOP_BEGIN(0u)
        Light l = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
        toplam += l.color * (l.distanceAttenuation * l.shadowAttenuation * saturate(dot(n, l.direction)));
    LIGHT_LOOP_END
#endif
    return toplam;
}

// Ordered dither 0..1 for cross-fades without blending.
half Titreme(float4 positionCS)
{
    return InterleavedGradientNoise(positionCS.xy, 0);
}

#endif
