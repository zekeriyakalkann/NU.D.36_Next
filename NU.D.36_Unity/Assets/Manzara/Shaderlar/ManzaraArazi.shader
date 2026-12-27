// Ground of Hafta 2 and 3. Layers from height, steepness and the vertex colour of ManzaraUretici (r forest, g distance to the
// river /255 m, b patches, a mountain height /400 m); two texture scales and noise hide the tiling; dirt tracks are drawn from
// line segments. Far away the forest itself is painted where the trees end.
Shader "NU36/ManzaraArazi"
{
    Properties
    {
        [NoScaleOffset] _Cayir ("Meadow (90 m)", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _CayirN ("Meadow normal", 2D) = "bump" {}
        [NoScaleOffset] _Zemin ("Close ground (2 m)", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _ZeminN ("Close ground normal", 2D) = "bump" {}
        [NoScaleOffset] _Kaya ("Rocky slope", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _KayaN ("Rocky slope normal", 2D) = "bump" {}
        [NoScaleOffset] _Ucurum ("Cliff", 2D) = "gray" {}
        [NoScaleOffset] [Normal] _UcurumN ("Cliff normal", 2D) = "bump" {}
        [NoScaleOffset] _Kum ("Sand", 2D) = "gray" {}
        [NoScaleOffset] _Kar ("Snow", 2D) = "white" {}
        _CayirRenk ("Lush meadow", Color) = (0.30, 0.37, 0.19, 1)
        _KuruRenk ("Dry meadow", Color) = (0.48, 0.44, 0.30, 1)
        _OrmanRenk ("Distant forest", Color) = (0.18, 0.25, 0.14, 1)
        _TasRenk ("Rock", Color) = (0.48, 0.46, 0.43, 1)
        _TasRenk2 ("Rock, second", Color) = (0.42, 0.37, 0.32, 1)
        _ToprakRenk ("Soil", Color) = (0.33, 0.28, 0.21, 1)
        _KumRenk ("Gravel", Color) = (0.55, 0.51, 0.44, 1)
        _KarSiniri ("Snow line (m)", Float) = 285
        _AgacSonu ("Trees end at (m)", Float) = 2000
        _DagKaya ("Bare rock in the mountains: from, full (m)", Vector) = (110, 270, 0, 0)
        [Toggle(_ORTU)] _OrtuVar ("Cover map", Float) = 0
        [NoScaleOffset] _Ortu ("Cover map: r gravel, g sand, b soil, a fields", 2D) = "black" {}
        _OrtuAlan ("Cover map: corner x, z, 1/size", Vector) = (0, 0, 0.001, 0)
        [HideInInspector] _Gomme ("Sink: half size, band, depth", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #include "Manzara.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _CayirRenk, _KuruRenk, _OrmanRenk, _TasRenk, _TasRenk2, _ToprakRenk, _KumRenk;
            float _KarSiniri, _AgacSonu;
            float4 _Gomme, _DagKaya, _OrtuAlan;
        CBUFFER_END
        float4 _ManzaraMerkez;       // xy centre of the finer inner window

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
        };

        // Coarse tiles sink below the finer window that covers the same ground.
        float3 KonumWS(float3 positionOS)
        {
            float3 p = TransformObjectToWorld(positionOS);
            if (_Gomme.z > 0)
            {
                float2 d = abs(p.xz - _ManzaraMerkez.xy);
                p.y -= _Gomme.z * (1 - smoothstep(_Gomme.x - _Gomme.y, _Gomme.x, max(d.x, d.y)));
            }
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _MANZARA_SADE
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma shader_feature_local_fragment _ORTU

            TEXTURE2D(_Cayir); TEXTURE2D(_CayirN); TEXTURE2D(_Zemin); TEXTURE2D(_ZeminN);
            TEXTURE2D(_Kaya); TEXTURE2D(_KayaN); TEXTURE2D(_Ucurum); TEXTURE2D(_UcurumN);
            TEXTURE2D(_Kum); TEXTURE2D(_Kar); TEXTURE2D(_Ortu); SAMPLER(sampler_linear_clamp);
            #define ORNEK(t, uv) DOKU(t, sampler_trilinear_repeat_aniso8, uv)
            #define YAPI(t, uv, guc) Yapi(TEXTURE2D_ARGS(t, sampler_trilinear_repeat_aniso8), uv, guc)

            // Rock, snow and sand lie on a part of the pixels only. Reads that find their mip level from the neighbouring pixels
            // cannot be skipped, so low graphics gives the level itself (IzKur) and really jumps over what is not there.
            // m: metres on the surface, karo: metres per tile.
        #if defined(_MANZARA_SADE)
            #define DAL [branch]
            static float Iz;     // log2 of the metres a pixel covers
            void IzKur(float3 p)
            {
                float3 x = ddx(p), y = ddy(p);
                float a = log2(max(dot(x, x), 1e-8)), b = log2(max(dot(y, y), 1e-8));
                Iz = max(0.25 * (a + b), 0.5 * max(a, b) - 1.0);   // between sharp and calm where the ground is seen at a low angle
            }
            float Kat(TEXTURE2D(t), float karo) { float w, h; t.GetDimensions(w, h); return max(0, Iz + log2(w / karo)); }
            half4 OrnekM(TEXTURE2D(t), float2 m, float karo) { return SAMPLE_TEXTURE2D_LOD(t, sampler_trilinear_repeat, m / karo, Kat(t, karo)); }
            half3 YapiM(TEXTURE2D(t), float2 m, float karo, half guc) { return YapiOrani(OrnekM(t, m, karo).rgb, SAMPLE_TEXTURE2D_LOD(t, sampler_trilinear_repeat, m / karo, 7).rgb, guc); }
            half4 GurultuM(float2 uv, float karo) { return SAMPLE_TEXTURE2D_LOD(_ManzaraGurultu, sampler_trilinear_repeat, uv, Kat(_ManzaraGurultu, karo)); }
        #else
            #define DAL
            #define OrnekM(t, m, karo) ORNEK(t, (m) / karo)
            #define YapiM(t, m, karo, guc) YAPI(t, (m) / karo, guc)
            #define GurultuM(uv, karo) Gurultu(uv)
        #endif

            float4 _Yollar[24];       // track segments: x0 z0 x1 z1
            float4 _YolGenislik[24];  // x half width, y edge softness
            int _YolSayisi;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 veri : TEXCOORD2;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = KonumWS(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = i.normalOS;      // tiles are never rotated or scaled
                o.veri = i.color;
                return o;
            }

            half2 NormalXY(half4 t) { half3 n = UnpackNormal(t); return n.xy; }

            half Yol(float2 p, half kenar)
            {
                half yol = 0;
                for (int k = 0; k < _YolSayisi; k++)
                {
                    float2 a = _Yollar[k].xy, ab = _Yollar[k].zw - a;
                    float t = saturate(dot(p - a, ab) / max(dot(ab, ab), 1e-4));
                    float d = length(p - a - ab * t) + (kenar - 0.5) * _YolGenislik[k].y * 2.2;
                    yol = max(yol, 1 - smoothstep(_YolGenislik[k].x - _YolGenislik[k].y, _YolGenislik[k].x + _YolGenislik[k].y, d));
                }
                return yol;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float2 xz = p.xz;
                half3 ng = normalize(i.normalWS);
                float uzak = distance(p, _WorldSpaceCameraPos);
            #if defined(_MANZARA_SADE)
                IzKur(p);
            #endif
                half4 g1 = Gurultu(xz / 173.0), g2 = Gurultu(xz / 37.0 + 0.31), g3 = Gurultu(xz / 9.1 + 0.77);
                half orman = i.veri.r, yama = i.veri.b, dag = i.veri.a * 400.0;
                float nehir = i.veri.g * 255.0;
                half yakin = 1 - smoothstep(60.0, 420.0, uzak);

                // Meadow: the aerial photo at two sizes and angles, swapped by noise.
                float2 uvA = xz / 90.0, uvB = float2(xz.x * 0.809 - xz.y * 0.588, xz.x * 0.588 + xz.y * 0.809) / 61.0;
                half sec = smoothstep(0.42h, 0.58h, g1.r);
                half kuru = saturate(CayirKuru(xz) + (yama - 0.5h) * 0.25h);
                half egim = ng.y + (g2.r - 0.5h) * 0.16h + (g3.g - 0.5h) * 0.05h;
                half ucurumPay = smoothstep(0.84h, 0.69h, egim);
                half3 cayir = lerp(_CayirRenk.rgb, _KuruRenk.rgb, kuru);
            #if defined(_MANZARA_SADE)
                half2 nxy = 0;
                half3 doku = 0;
                [branch] if (ucurumPay < 0.99h && sec < 0.99h)
                {
                    doku += YapiM(_Cayir, uvA * 90.0, 90.0, 0.75h) * (1 - sec);
                    nxy += NormalXY(OrnekM(_CayirN, uvA * 90.0, 90.0)) * (0.8h * (1 - sec));
                }
                [branch] if (ucurumPay < 0.99h && sec > 0.01h)
                {
                    doku += YapiM(_Cayir, uvB * 61.0, 61.0, 0.75h) * sec;
                    nxy += NormalXY(OrnekM(_CayirN, uvB * 61.0, 61.0)) * (0.8h * sec);
                }
                cayir *= doku;
            #else
                cayir *= lerp(YAPI(_Cayir, uvA, 0.75h), YAPI(_Cayir, uvB, 0.75h), sec);
                half2 nxy = lerp(NormalXY(ORNEK(_CayirN, uvA)), NormalXY(ORNEK(_CayirN, uvB)), sec) * 0.8h;
            #endif
                cayir *= (0.80h + 0.40h * g2.g) * (0.86h + 0.28h * g1.g);

            #if !defined(_MANZARA_SADE)
                // Close ground: blades and twigs, only where a pixel can show them.
                cayir *= lerp(1.0h, YAPI(_Zemin, xz / 3.7, 0.9h), yakin);
                nxy += NormalXY(ORNEK(_ZeminN, xz / 3.7)) * yakin * 0.9h;
            #endif

                half puruz = 0.0h;     // smoothness
                half3 renk = cayir;

                // Forest floor under the trees; beyond the last tree the canopy itself.
                half tepe = smoothstep(_AgacSonu * 0.72, _AgacSonu, uzak);
                half4 tac = Gurultu(xz / 46.0);
                half3 tabanRenk = lerp(cayir * 0.62h, _ToprakRenk.rgb * (0.7h + 0.6h * g3.g), 0.34h);
                half3 tacRenk = _OrmanRenk.rgb * (0.45h + 1.1h * tac.b) * (0.75h + 0.5h * g1.g);
                half ort = smoothstep(0.28h, 0.62h, orman + (g3.r - 0.5h) * 0.35h);
                renk = lerp(renk, lerp(tabanRenk, tacRenk, max(tepe, 0.85h * smoothstep(170.0, 620.0, uzak))), ort);
                nxy = lerp(nxy, (half2(tac.b, tac.g) - 0.5h) * 1.1h, ort * tepe);

                // Rocky slopes and cliffs. The colour is weathered grey rock with rust and lichen from slow noise.
                half kayaPay = max(smoothstep(0.86h, 0.71h, egim), smoothstep(_DagKaya.x, _DagKaya.y, dag + (g1.r - 0.5h) * 170.0h) * 0.85h) * (1 - ort * 0.7h);
                half3 tas = lerp(_TasRenk.rgb, _TasRenk2.rgb, smoothstep(0.35h, 0.70h, Gurultu(xz / 410.0 + p.y / 700.0).r));
            #if defined(_MANZARA_SADE)
                kayaPay *= step(ucurumPay, 0.99h);    // hidden by the cliff
            #endif
                DAL if (kayaPay > 0.004h)
                {
                    half3 k = YapiM(_Kaya, xz, 34.0, 0.85h) * YapiM(_Kaya, xz.yx, 151.0, 0.7h);
                    half yosun = smoothstep(0.50h, 0.72h, g2.g + g1.r * 0.25h) * smoothstep(0.62h, 0.85h, ng.y);
                    renk = lerp(renk, lerp(tas * 0.95h, _CayirRenk.rgb * 1.1h, yosun * 0.55h) * k, kayaPay);
                    nxy = lerp(nxy, NormalXY(OrnekM(_KayaN, xz, 34.0)) + NormalXY(OrnekM(_KayaN, xz.yx, 151.0)).yx * 0.7h, kayaPay);
                }
                half3 n = normalize(half3(ng.x + nxy.x * ng.y, ng.y, ng.z + nxy.y * ng.y));
                DAL if (ucurumPay > 0.004h)
                {
                    half3 w = pow(abs(ng), 4); w /= w.x + w.y + w.z;
                    float bukum = (g1.r - 0.5) * 17.0 + (g2.r - 0.5) * 3.0;      // the beds are folded, never level lines
                    float2 ux = float2(p.z, p.y + bukum), uz = float2(p.x, p.y + bukum);
                    half ayrinti = 0.75h * (1 - smoothstep(450.0, 1700.0, uzak)), iri = 0.8h * (1 - 0.65h * smoothstep(1200.0, 4200.0, uzak));
                #if defined(_MANZARA_SADE)
                    // One side where it is clear which one the wall faces, both only near the corners.
                    half2 ww = max(w.xz - 0.18h, 0); ww /= max(ww.x + ww.y, 1e-3h);
                    half3 c = 0, nc = 0;
                    [branch] if (ww.x > 0)
                    {
                        c += YapiM(_Ucurum, ux, 23.0, ayrinti) * YapiM(_Kaya, ux, 118.0, iri) * ww.x;
                        half2 nx = NormalXY(OrnekM(_UcurumN, ux, 23.0)) * (1 - smoothstep(500.0, 1900.0, uzak)) + NormalXY(OrnekM(_KayaN, ux, 118.0)) * 0.7h;
                        nc += half3(0, nx.y, nx.x) * ww.x;
                    }
                    [branch] if (ww.y > 0)
                    {
                        c += YapiM(_Ucurum, uz, 23.0, ayrinti) * YapiM(_Kaya, uz, 118.0, iri) * ww.y;
                        half2 nz = NormalXY(OrnekM(_UcurumN, uz, 23.0)) * (1 - smoothstep(500.0, 1900.0, uzak)) + NormalXY(OrnekM(_KayaN, uz, 118.0)) * 0.7h;
                        nc += half3(nz.x, nz.y, 0) * ww.y;
                    }
                    nc = normalize(ng + nc * (1 - w.y) * 1.1h);
                #else
                    half3 c = YAPI(_Ucurum, ux / 23.0, ayrinti) * w.x + YAPI(_Ucurum, uz / 23.0, ayrinti) * w.z + YAPI(_Kaya, xz / 34.0, 0.8h) * w.y;
                    c *= YAPI(_Kaya, float2(ux.x * 0.966 - ux.y * 0.259, ux.x * 0.259 + ux.y * 0.966) / 118.0, iri) * w.x + YAPI(_Kaya, float2(uz.x * 0.966 + uz.y * 0.259, uz.y * 0.966 - uz.x * 0.259) / 118.0, iri) * w.z + w.y;
                #endif
                    // Water runs down in streaks; beds of rock differ a little.
                    float yatay = dot(xz, float2(-ng.z, ng.x)) ;
                    half akinti = GurultuM(float2(yatay / 61.0, p.y / 420.0), 61.0).r;
                    half katman = GurultuM(float2(xz.x / 900.0 + xz.y / 1300.0, p.y / 260.0), 260.0).r;
                    half makro = GurultuM(float2(yatay / 1700.0 + p.y / 2900.0, p.y / 830.0 + 0.2), 830.0).r, catlak = GurultuM(float2(yatay / 230.0, p.y / 1500.0), 230.0).g;
                    c *= (0.70h + 0.60h * akinti) * (0.88h + 0.24h * katman) * (0.52h + 0.80h * makro) * (0.72h + 0.42h * smoothstep(0.30h, 0.62h, catlak));
                #if !defined(_MANZARA_SADE)
                    half incelen = 1 - smoothstep(500.0, 1900.0, uzak), irilen = 0.9h * (1 - 0.85h * smoothstep(900.0, 3200.0, uzak)); // or the tiling shows as rows of dots
                    half2 nx = NormalXY(ORNEK(_UcurumN, ux / 23.0)) * incelen + NormalXY(ORNEK(_KayaN, ux / 118.0)) * irilen;
                    half2 nz = NormalXY(ORNEK(_UcurumN, uz / 23.0)) * incelen + NormalXY(ORNEK(_KayaN, uz / 118.0)) * irilen;
                    half3 nc = normalize(ng + (half3(0, nx.y, nx.x) * w.x + half3(nz.x, nz.y, 0) * w.z) * 1.1h);
                #endif
                    half raf = smoothstep(0.47h, 0.62h, GurultuM(float2(yatay / 97.0, (p.y + bukum * 2.0) / 41.0), 41.0).r * 0.55h + g2.g * 0.45h) * smoothstep(0.30h, 0.60h, ng.y); // green ledges
                    half3 duvar = lerp(tas * c, lerp(_CayirRenk.rgb, _KuruRenk.rgb, 0.4h * g1.g) * (0.55h + 0.6h * g2.r), raf * 0.75h * (1 - smoothstep(_KarSiniri - 320.0, _KarSiniri - 120.0, p.y)));
                    renk = lerp(renk, duvar, ucurumPay);
                    n = normalize(lerp(n, nc, ucurumPay));
                }

                // Snow lies on what is high and not too steep.
                half kar = smoothstep(_KarSiniri - 55.0, _KarSiniri + 70.0, p.y + (g1.r - 0.5h) * 190.0h + (g2.g - 0.5h) * 60.0h) *
                           smoothstep(0.50h, 0.72h, n.y + (g3.r - 0.5h) * 0.12h);
                DAL if (kar > 0.004h)
                    renk = lerp(renk, half3(0.78h, 0.81h, 0.87h) * YapiM(_Kar, xz, 23.0, 0.6h), kar);
                puruz = lerp(puruz, 0.35h, kar);

                // River bank: gravel and sand, wet at the water line.
                half suUstu = p.y - _SuSeviyesi;
                half kum = (1 - smoothstep(1.45, 2.25, suUstu + (g3.r - 0.5h) * 0.9h + (g2.r - 0.5h) * 1.1h)) * (1 - smoothstep(70.0, 110.0, nehir)) * (1 - ucurumPay);
                DAL if (kum > 0.004h)
                    renk = lerp(renk, _KumRenk.rgb * YapiM(_Kum, xz, 6.3, 0.9h) * (0.8h + 0.4h * g3.g), kum);
                half islak = 1 - smoothstep(0.1, 0.75, suUstu + (g3.g - 0.5h) * 0.3h);
                renk *= 1 - 0.52h * islak;
                puruz = lerp(puruz, 0.62h, islak);

            #if defined(_ORTU)
                {
                    half4 o = SAMPLE_TEXTURE2D(_Ortu, sampler_linear_clamp, (xz - _OrtuAlan.xy) * _OrtuAlan.z);
                    half4 k = saturate((o + (half4(g3.r, g3.g, g3.r, g2.g) - 0.5h) * 0.35h * step(0.02h, o)) * 1.5h - 0.25h);
                    half3 ince = YAPI(_Kum, xz / 5.1, 0.9h) * (0.75h + 0.5h * g3.g);
                    // Fields: strips of the valley floor, each with its own crop and furrows.
                    float2 f = float2(xz.x * 0.913 + xz.y * 0.408, xz.y * 0.913 - xz.x * 0.408) / float2(210.0, 95.0);
                    half urun = frac(sin(dot(floor(f), float2(12.9898, 78.233))) * 43758.5);
                    float2 kenar = abs(frac(f) - 0.5) * float2(210.0, 95.0);
                    half cit = smoothstep(0.0, 3.0, min(105.0 - kenar.x, 47.5 - kenar.y));
                    half iz = lerp(1.0h, 0.86h + 0.28h * frac(f.y * 38.0), 1 - smoothstep(150.0, 700.0, uzak));
                    half3 tarla = lerp(_CayirRenk.rgb * 0.7h, lerp(_KuruRenk.rgb * 1.25h, urun > 0.55h ? _ToprakRenk.rgb * 1.5h : _CayirRenk.rgb * 1.35h, smoothstep(0.3h, 0.36h, urun)) * iz, cit) * (0.8h + 0.4h * g2.g);
                    renk = lerp(renk, tarla, k.a);
                    renk = lerp(renk, _ToprakRenk.rgb * 1.5h * ince, k.b * 0.9h);
                    renk = lerp(renk, _KumRenk.rgb * 0.62h * YAPI(_Kaya, xz / 4.3, 1.0h), k.r * 0.92h);
                    renk = lerp(renk, _KumRenk.rgb * 1.25h * ince * (1 - 0.5h * islak), k.g);
                    nxy *= 1 - max(k.g, k.b) * 0.6h;
                    n = normalize(lerp(n, ng, max(max(k.g, k.b), k.a * 0.5h) * 0.6h));
                }
            #endif

                // Dirt tracks and the trodden ground round the emplacement.
                if (_YolSayisi > 0 && uzak < 1500)
                {
                    half yol = Yol(xz, g3.r * 0.65h + Gurultu(xz / 2.3).g * 0.35h);
                    half3 toprak = _ToprakRenk.rgb * 1.5h * YAPI(_Kum, xz / 5.1, 0.9h) * (0.7h + 0.6h * g3.g);
                    renk = lerp(renk, toprak, yol * 0.88h);
                }

                half3 gunes = _MainLightPosition.xyz;
                half golge = GunesGolgesi(p);
                half ao = EkranKarartmasi(i.positionCS) * lerp(1.0h, 0.72h, ort * (1 - tepe));
                half ndl = saturate(dot(n, gunes));
                half3 isik = _MainLightColor.rgb * (ndl * golge);
                half3 col = renk * (isik + OrtamIsigi(n) * ao + EkIsiklar(p, n, i.positionCS));
                if (puruz > 0.05h)
                {
                    half3 v = normalize(_WorldSpaceCameraPos - p), hv = normalize(v + gunes);
                    col += isik * pow(saturate(dot(n, hv)), 8.0h + puruz * 90.0h) * puruz * 0.35h;
                }
                return half4(HavaUygula(col, p), 1);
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
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Attributes i) : SV_POSITION { return TransformWorldToHClip(KonumWS(i.positionOS.xyz)); }
            half4 frag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(Attributes i)
            {
                V o;
                o.positionCS = TransformWorldToHClip(KonumWS(i.positionOS.xyz));
                o.n = i.normalOS;
                return o;
            }
            half4 frag(V i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}
