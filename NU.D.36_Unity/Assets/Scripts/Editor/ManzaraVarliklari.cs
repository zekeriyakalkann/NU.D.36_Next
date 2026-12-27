using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NU36.Editor
{
    /// <summary>
    /// Textures, meshes, materials and the post-processing profile of the scenery in Hafta 1–3 (Assets/Manzara). Everything is
    /// updated in place, so running it again keeps the references. The sky and the foliage pictures come from
    /// Tools/Blender/manzara; the ground photos from Poly Haven (VARLIKLAR.md).
    /// </summary>
    public static class ManzaraVarliklari
    {
        public const string Kok = "Assets/Manzara";
        public const string Dokular = Kok + "/Dokular", Malzemeler = Kok + "/Malzemeler", Meshler = Kok + "/Meshler", Golgelendirici = Kok + "/Shaderlar";
        const string Bolum4Doku = "Assets/Bolum4/Dokular", Bolum5Doku = "Assets/Bolum5/Dokular";

        /// <summary>Direction to the sun: azimuth from +Z towards +X, and its height in the sky photo.</summary>
        public const float GunesAzimut = 75f, GunesYukseklik = 47.9f;
        const float GunesFotoU = 0.5951f; // where the sun stands in the photo (Tools/Blender/manzara/gokyuzu.py prints it)
        public static readonly Color GunesRengi = new Color(1f, 0.955f, 0.88f);
        public const float GunesSiddeti = 1.6f;

        static string DisKlasor(string alt) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", alt));

        // ---- textures ---------------------------------------------------------------------

        public static void DokulariHazirla()
        {
            foreach (string k in new[] { Kok, Dokular, Malzemeler, Meshler }) Directory.CreateDirectory(k);
            foreach (string ad in new[] { "rocky_terrain_02_diff_2k.jpg", "rocky_terrain_02_nor_gl_2k.jpg", "forrest_ground_01_diff_2k.jpg",
                         "forrest_ground_01_nor_gl_2k.jpg", "snow_02_diff_2k.jpg" })
                Kopyala(DisKlasor("Indirilenler/Manzara/" + ad), Dokular + "/" + ad);
            foreach (string ad in new[] { "Gokyuzu_Kumulus.exr", "Ladin_Dal.png", "Yaprak_Kumesi.png", "Ot_Obegi.png" })
                Kopyala(DisKlasor("Exports/Manzara/" + ad), Dokular + "/" + ad);
            if (!File.Exists(Dokular + "/Gurultu.png")) GurultuYaz();
            if (!File.Exists(Dokular + "/Su_Dalga.png")) DalgaYaz();
            AssetDatabase.Refresh();

            foreach (string ad in new[] { "rocky_terrain_02", "forrest_ground_01" })
            {
                Ayarla($"{Dokular}/{ad}_diff_2k.jpg", t => { t.sRGBTexture = true; });
                Ayarla($"{Dokular}/{ad}_nor_gl_2k.jpg", t => { t.textureType = TextureImporterType.NormalMap; });
            }
            Ayarla($"{Dokular}/snow_02_diff_2k.jpg", t => { t.sRGBTexture = true; });
            foreach (string ad in new[] { "Ladin_Dal", "Yaprak_Kumesi", "Ot_Obegi" })
                Ayarla($"{Dokular}/{ad}.png", t =>
                {
                    t.sRGBTexture = true;
                    t.alphaIsTransparency = false; // the edges were filled when the picture was made
                    t.mipMapsPreserveCoverage = true;
                    t.alphaTestReferenceValue = 0.35f;
                    t.wrapMode = TextureWrapMode.Clamp;
                });
            Ayarla(Dokular + "/Gurultu.png", t => { t.sRGBTexture = false; });
            Ayarla(Dokular + "/Su_Dalga.png", t => { t.textureType = TextureImporterType.NormalMap; });
            Ayarla(Dokular + "/Gokyuzu_Kumulus.exr", t =>
            {
                t.sRGBTexture = false;
                t.mipmapEnabled = false;
                t.npotScale = TextureImporterNPOTScale.None;
                t.maxTextureSize = 8192;
                t.wrapModeU = TextureWrapMode.Repeat;
                t.wrapModeV = TextureWrapMode.Clamp;
                t.textureCompression = TextureImporterCompression.CompressedHQ; // BC6H
            });
        }

        static void Kopyala(string kaynak, string hedef)
        {
            if (!File.Exists(kaynak))
            {
                if (!File.Exists(hedef)) throw new FileNotFoundException("Missing texture source", kaynak);
                return; // a copy of the project without the download folder keeps the imported file
            }
            if (!File.Exists(hedef) || File.GetLastWriteTimeUtc(kaynak) > File.GetLastWriteTimeUtc(hedef))
                File.Copy(kaynak, hedef, true);
        }

        static void Ayarla(string yol, System.Action<TextureImporter> ayar)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(yol);
            string once = EditorJsonUtility.ToJson(t);
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            t.maxTextureSize = 2048;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            ayar(t);
            if (EditorJsonUtility.ToJson(t) != once) t.SaveAndReimport();
        }

        public static Texture2D Doku(string ad)
        {
            foreach (string k in new[] { Dokular, Bolum4Doku, Bolum5Doku })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(k + "/" + ad);
                if (t != null) return t;
            }
            throw new FileNotFoundException("Texture not found: " + ad);
        }

        static float Karma(int x, int y, uint t)
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u + t * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFFu) / 16777215f;
        }

        static float PeriyodikDeger(float x, float y, int p, uint t)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            fy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            int M(int i) => ((i % p) + p) % p;
            return Mathf.Lerp(Mathf.Lerp(Karma(M(xi), M(yi), t), Karma(M(xi + 1), M(yi), t), fx),
                Mathf.Lerp(Karma(M(xi), M(yi + 1), t), Karma(M(xi + 1), M(yi + 1), t), fx), fy);
        }

        static float PeriyodikFbm(float u, float v, int p, int oktav, uint t)
        {
            float s = 0f, a = 0.5f, n = 0f;
            for (int i = 0; i < oktav; i++, p *= 2, a *= 0.55f) { s += PeriyodikDeger(u * p, v * p, p, t + (uint)i) * a; n += a; }
            return s / n;
        }

        // r soft clouds, g fine grain, b cells (tree crowns, leather), stretched to use the whole range; tiles in both directions.
        static void GurultuYaz()
        {
            const int B = 512, Hucre = 22;
            var d = new float[3][];
            for (int i = 0; i < 3; i++) d[i] = new float[B * B];
            System.Threading.Tasks.Parallel.For(0, B, y =>
            {
                for (int x = 0; x < B; x++)
                {
                    float u = x / (float)B, v = y / (float)B;
                    d[0][y * B + x] = PeriyodikFbm(u, v, 5, 5, 11u);
                    d[1][y * B + x] = PeriyodikFbm(u, v, 24, 4, 47u);
                    float cx = u * Hucre, cy = v * Hucre, en = 9f;
                    int ix = Mathf.FloorToInt(cx), iy = Mathf.FloorToInt(cy);
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int mx = ((ix + i) % Hucre + Hucre) % Hucre, my = ((iy + j) % Hucre + Hucre) % Hucre;
                            float dx = ix + i + Karma(mx, my, 71u) - cx, dy = iy + j + Karma(mx, my, 72u) - cy;
                            en = Mathf.Min(en, Mathf.Sqrt(dx * dx + dy * dy) / (0.75f + 0.5f * Karma(mx, my, 73u)));
                        }
                    d[2][y * B + x] = 1f - en;
                }
            });
            for (int i = 0; i < 3; i++)
            {
                float a = d[i].Min(), b = d[i].Max();
                for (int j = 0; j < d[i].Length; j++) d[i][j] = Mathf.Clamp01((d[i][j] - a) / (b - a));
            }
            Yaz(Dokular + "/Gurultu.png", B, i => new Color(d[0][i], d[1][i], d[2][i], 1f));
        }

        static void DalgaYaz()
        {
            const int B = 512;
            var h = new float[B * B];
            System.Threading.Tasks.Parallel.For(0, B, y =>
            {
                for (int x = 0; x < B; x++)
                {
                    float u = x / (float)B, v = y / (float)B, s = 0f;
                    for (int k = 0; k < 22; k++) // waves with whole numbers of periods, mostly along one direction
                    {
                        int kx = 1 + (int)(Karma(k, 1, 5u) * 9f), ky = (int)((Karma(k, 2, 5u) - 0.5f) * 14f);
                        float faz = Karma(k, 3, 5u) * 6.283f;
                        s += (1f - Mathf.Abs(Mathf.Sin(Mathf.PI * (u * kx + v * ky) + faz))) / (1f + Mathf.Sqrt(kx * kx + ky * ky) * 0.7f);
                    }
                    h[y * B + x] = s + PeriyodikFbm(u, v, 9, 4, 91u) * 1.4f;
                }
            });
            Yaz(Dokular + "/Su_Dalga.png", B, i =>
            {
                int x = i % B, y = i / B;
                float dx = h[y * B + (x + 1) % B] - h[y * B + (x + B - 1) % B], dy = h[(y + 1) % B * B + x] - h[(y + B - 1) % B * B + x];
                Vector3 n = new Vector3(-dx * 6f, -dy * 6f, 1f).normalized;
                return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            });
        }

        static void Yaz(string yol, int boy, System.Func<int, Color> renk)
        {
            var t = new Texture2D(boy, boy, TextureFormat.RGBA32, false, true);
            t.SetPixels(Enumerable.Range(0, boy * boy).Select(renk).ToArray());
            File.WriteAllBytes(yol, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        // ---- materials --------------------------------------------------------------------

        public static Material Malzeme(string ad, string shader, System.Action<Material> ayar)
        {
            Shader s = Shader.Find(shader);
            if (s == null || ShaderUtil.ShaderHasError(s)) throw new System.InvalidOperationException("Shader missing or broken: " + shader);
            string yol = $"{Malzemeler}/{ad}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, yol); }
            m.shader = s;
            ayar(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static readonly string[] Turler = { "DUZ", "KUMAS", "GOVDE", "METAL", "AHSAP", "LASTIK", "DERI", "BALON", "HASIR" };

        /// <summary>Linear value → Inspector colour.</summary>
        public static Color C(float r, float g, float b) => new Color(r, g, b).gamma;

        public static Material Yuzey(string ad, Color renk, float metal, float parlak, string tur = "DUZ", float kir = 0.35f, Color? ikinci = null, System.Action<Material> ek = null) =>
            Malzeme(ad, "NU36/UcakYuzeyi", m =>
            {
                m.SetColor("_BaseColor", renk);
                m.SetColor("_IkinciRenk", ikinci ?? new Color(renk.r, renk.g, renk.b, 0f));
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", parlak);
                m.SetFloat("_Kir", kir);
                m.SetTexture("_Gurultu", Doku("Gurultu.png"));
                foreach (string t in Turler) m.DisableKeyword("_TUR_" + t);
                m.EnableKeyword("_TUR_" + tur);
                m.SetFloat("_Tur", System.Array.IndexOf(Turler, tur));
                ek?.Invoke(m);
            });

        public static Material Gokyuzu(float azimut = float.NaN) => Malzeme(float.IsNaN(azimut) ? "Gokyuzu" : $"Gokyuzu_{azimut:0}", "NU36/ManzaraGokyuzu", m =>
        {
            m.SetTexture("_Gok", Doku("Gokyuzu_Kumulus.exr"));
            m.SetFloat("_Donus", Mathf.Repeat(GunesFotoU - (float.IsNaN(azimut) ? GunesAzimut : azimut) / 360f, 1f));
            m.SetFloat("_Parlaklik", 1f);
            m.SetFloat("_Doygunluk", 1.04f);
            m.SetColor("_Ton", C(0.78f, 0.98f, 1.10f));
            m.SetFloat("_Ufuk", 15f);
        });

        public static Material Arazi(string ad = "Arazi", System.Action<Material> ek = null) => Malzeme(ad, "NU36/ManzaraArazi", m =>
        {
            m.SetTexture("_Cayir", Doku("rocky_terrain_02_diff_2k.jpg"));
            m.SetTexture("_CayirN", Doku("rocky_terrain_02_nor_gl_2k.jpg"));
            m.SetTexture("_Zemin", Doku("forrest_ground_01_diff_2k.jpg"));
            m.SetTexture("_ZeminN", Doku("forrest_ground_01_nor_gl_2k.jpg"));
            m.SetTexture("_Kaya", Doku("aerial_rocks_02_diff_2k.jpg"));
            m.SetTexture("_KayaN", Doku("aerial_rocks_02_nor_gl_2k.jpg"));
            m.SetTexture("_Ucurum", Doku("cliff_side_diff_2k.jpg"));
            m.SetTexture("_UcurumN", Doku("cliff_side_nor_gl_2k.jpg"));
            m.SetTexture("_Kum", Doku("coast_sand_01_diff_2k.jpg"));
            m.SetTexture("_Kar", Doku("snow_02_diff_2k.jpg"));
            m.SetColor("_CayirRenk", C(0.082f, 0.122f, 0.036f));
            m.SetColor("_KuruRenk", C(0.205f, 0.172f, 0.082f));
            m.SetColor("_OrmanRenk", C(0.026f, 0.046f, 0.017f));
            m.SetColor("_TasRenk", C(0.205f, 0.192f, 0.172f));
            m.SetColor("_TasRenk2", C(0.165f, 0.128f, 0.095f));
            m.SetColor("_ToprakRenk", C(0.098f, 0.070f, 0.042f));
            m.SetColor("_KumRenk", C(0.270f, 0.232f, 0.175f));
            ek?.Invoke(m);
        });

        public static Material Su(string ad = "Su", System.Action<Material> ek = null) => Malzeme(ad, "NU36/ManzaraSu", m =>
        {
            m.SetTexture("_Dalga", Doku("Su_Dalga.png"));
            ek?.Invoke(m);
        });

        static Material Bitki(string ad, string doku, Color renk, Color ikinci, float kesme, float gecirgen, float salinim, Vector4 solma, CullMode cull = CullMode.Off) =>
            Malzeme(ad, "NU36/ManzaraBitki", m =>
            {
                m.SetTexture("_BaseMap", doku == null ? null : Doku(doku));
                m.SetColor("_BaseColor", renk);
                m.SetColor("_IkinciRenk", ikinci);
                m.SetFloat("_Kesme", kesme);
                m.SetFloat("_Gecirgen", gecirgen);
                m.SetFloat("_Salinim", salinim);
                m.SetVector("_Solma", solma);
                m.SetFloat("_Cull", (float)cull);
                m.SetFloat("_Cim", ad == "Ot" ? 1f : 0f);
                m.enableInstancing = false; // BitkiOrtusu draws from its own buffer
            });

        // ---- plants -----------------------------------------------------------------------

        public static BitkiOrtusu.Tur[] Bitkiler()
        {
            var yok = new Vector4(-2f, -1f, 1e5f, 1e5f + 1f);
            Vector4 Yakin(float d) => new Vector4(-2f, -1f, d, d + 40f);
            Vector4 Uzak(float d, float son) => new Vector4(d, d + 40f, son * 0.9f, son);
            const float AgacYakin = 150f, AgacSon = 2000f;
            Color ladin = C(1.15f, 0.98f, 0.95f), ladin2 = C(0.80f, 0.80f, 0.90f);
            Color yaprak = C(0.82f, 0.68f, 0.80f), yaprak2 = C(0.50f, 0.52f, 0.72f);
            return new[]
            {
                new BitkiOrtusu.Tur { ad = "Ladin", yakinMesh = LadinYakin(), uzakMesh = LadinUzak(), yakinMesafe = AgacYakin, enUzak = AgacSon,
                    yakinMalzeme = Bitki("Ladin", "Ladin_Dal.png", ladin, ladin2, 0.35f, 0.25f, 0.16f, Yakin(AgacYakin)),
                    uzakMalzeme = Bitki("Ladin_Uzak", null, C(0.031f, 0.053f, 0.016f), C(0.021f, 0.042f, 0.015f), 0f, 0.05f, 0.1f, Uzak(AgacYakin, AgacSon), CullMode.Back) },
                new BitkiOrtusu.Tur { ad = "Genis Yaprakli", yakinMesh = GenisYakin(), uzakMesh = GenisUzak(), yakinMesafe = AgacYakin, enUzak = AgacSon,
                    yakinMalzeme = Bitki("Genis", "Yaprak_Kumesi.png", yaprak, yaprak2, 0.35f, 0.45f, 0.22f, Yakin(AgacYakin)),
                    uzakMalzeme = Bitki("Genis_Uzak", null, C(0.072f, 0.095f, 0.024f), C(0.044f, 0.072f, 0.021f), 0f, 0.05f, 0.1f, Uzak(AgacYakin, AgacSon), CullMode.Back) },
                new BitkiOrtusu.Tur { ad = "Cali", yakinMesh = CaliMesh(), yakinMesafe = 420f, enUzak = 460f,
                    yakinMalzeme = Bitki("Cali", "Yaprak_Kumesi.png", C(0.72f, 0.66f, 0.8f), C(1.05f, 0.62f, 0.9f), 0.35f, 0.4f, 0.1f, Yakin(420f)) },
                new BitkiOrtusu.Tur { ad = "Kaya", yakinMesh = KayaMesh(), yakinMesafe = 700f, enUzak = 760f,
                    yakinMalzeme = Bitki("Kaya", "aerial_rocks_02_diff_2k.jpg", C(1.05f, 1.36f, 2.7f), C(0.80f, 0.98f, 1.8f), 0f, 0f, 0f, Yakin(700f), CullMode.Back) },
                new BitkiOrtusu.Tur { ad = "Ot", yakinMesh = OtMesh(), yakinMesafe = 52f, enUzak = 92f, golge = false,
                    yakinMalzeme = Bitki("Ot", "Ot_Obegi.png", C(0.78f, 0.76f, 0.85f), C(1.45f, 0.90f, 1.6f), 0.3f, 0.25f, 0.08f, Yakin(52f)) },
            };
        }

        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        // 12 m spruce: whorls of drooping branch cards round a trunk.
        static Mesh LadinYakin()
        {
            var m = new ManzaraMesh();
            var r = new System.Random(36);
            const float H = 12f;
            m.Renk = new Color(0.6f, 0.05f, 0.5f);
            GovdeUv(m, Vector3.zero, new Vector3(0f, H * 0.93f, 0f), 0.19f, 0.03f, 6);
            float donus = 0f;
            for (float y = 1.0f; y < H - 0.5f;)
            {
                float t = y / H, boy = 2.75f * Mathf.Pow(1f - t, 0.82f) + 0.28f;
                int n = t < 0.75f ? 6 : 5;
                for (int i = 0; i < n; i++)
                {
                    float a = donus + (i + R(r, -0.18f, 0.18f)) * 2f * Mathf.PI / n, e = Mathf.Lerp(-0.10f, 0.42f, t * t) + R(r, -0.08f, 0.08f), b = boy * R(r, 0.82f, 1.12f);
                    var yon = new Vector3(Mathf.Cos(a), e, Mathf.Sin(a));
                    float ton = Mathf.Lerp(0.62f, 1f, t);
                    m.Dal(new Vector3(0f, y + R(r, -0.12f, 0.12f), 0f), yon, Vector3.up, b, b * 0.98f, 0.55f, Mathf.Lerp(0.26f, 0.05f, t), new Vector3(0f, y - 0.8f, 0f),
                        new Color(0.30f * ton, 0.1f, 0.5f), new Color(1.0f * ton, 1f, 0.5f));
                }
                donus += 2.4f;
                y += Mathf.Lerp(0.62f, 0.40f, t);
            }
            for (int i = 0; i < 2; i++)
                m.Dal(new Vector3(0f, H - 1.1f, 0f), Vector3.up + new Vector3(0.02f, 0f, 0.02f), i == 0 ? Vector3.right : Vector3.forward, 1.25f, 0.62f, 0f, 0f,
                    new Vector3(0f, H - 2f, 0f), new Color(0.8f, 0.6f, 0.5f), new Color(1f, 1f, 0.5f));
            return m.Kaydet(Meshler + "/Ladin.asset");
        }

        // The trunk uses the bark pixel at the left edge of the branch picture (twig), so one material does for the tree.
        static void GovdeUv(ManzaraMesh m, Vector3 a, Vector3 b, float ra, float rb, int dilim) => m.BoruSabitUv(a, b, ra, rb, dilim, new Vector2(0.045f, 0.497f));

        static Mesh LadinUzak()
        {
            var m = new ManzaraMesh();
            const int D = 6, Kat = 3;
            for (int k = 0; k < Kat; k++)
            {
                float alt = 0.7f + k * 3.3f, ust = Mathf.Min(12f, alt + 6.2f - k * 0.45f), r = 2.62f * Mathf.Pow(1f - alt / 12.4f, 0.78f);
                m.Koni(new Vector3(0f, alt, 0f), new Vector3(0f, ust, 0f), r, D, 0.17f, k * 1.3f, new Color(0.46f + 0.1f * k, 0.3f, 0.5f), new Color(1f, 1f, 0.5f));
            }
            return m.Kaydet(Meshler + "/Ladin_Uzak.asset");
        }

        static readonly (Vector3 yer, Vector3 yari)[] Taclar =
        {
            (new Vector3(0f, 6.6f, 0f), new Vector3(2.5f, 2.2f, 2.5f)), (new Vector3(1.7f, 5.0f, 0.6f), new Vector3(1.9f, 1.6f, 1.9f)),
            (new Vector3(-1.5f, 5.2f, 1.1f), new Vector3(1.9f, 1.7f, 1.8f)), (new Vector3(-0.5f, 4.8f, -1.8f), new Vector3(1.9f, 1.5f, 1.8f)), (new Vector3(0.7f, 5.4f, 1.9f), new Vector3(1.6f, 1.4f, 1.6f)),
        };

        // 9 m broadleaf tree: five crowns covered with leaf clusters.
        static Mesh GenisYakin()
        {
            var m = new ManzaraMesh();
            var r = new System.Random(63);
            m.Renk = new Color(0.55f, 0.02f, 0.5f);
            var bark = new Vector2(0.5f, 0.505f);
            m.BoruSabitUv(Vector3.zero, new Vector3(0.1f, 3.4f, 0f), 0.24f, 0.15f, 7, bark);
            foreach ((Vector3 yer, Vector3 _) in Taclar) m.BoruSabitUv(new Vector3(0.1f, 3.1f, 0f), yer, 0.12f, 0.04f, 5, bark);
            var orta = new Vector3(0f, 5.4f, 0f);
            for (int l = 0; l < Taclar.Length; l++)
            {
                (Vector3 yer, Vector3 yari) = Taclar[l];
                int n = l == 0 ? 34 : 21;
                for (int i = 0; i < n; i++)
                {
                    float h = 1f - 2f * (i + 0.5f) / n, a = i * 2.39996f + l, y = Mathf.Sqrt(1f - h * h);
                    var d = new Vector3(Mathf.Cos(a) * y, h, Mathf.Sin(a) * y);
                    if (h < -0.75f) continue;
                    Vector3 p = yer + Vector3.Scale(d, yari) * R(r, 0.70f, 0.95f), nn = (d * 0.7f + (p - orta).normalized * 0.6f + Vector3.up * 0.25f).normalized;
                    var bak = (d + new Vector3(R(r, -0.7f, 0.7f), R(r, -0.3f, 0.7f), R(r, -0.7f, 0.7f))).normalized;
                    float ao = Mathf.Clamp01(0.42f + 0.30f * (p.y - 3.4f) / 5f + 0.45f * Mathf.Clamp01((p - orta).magnitude / 3f) - 0.15f * Mathf.Max(0f, -h));
                    m.Kart(p, bak, R(r, 0f, 360f), R(r, 1.75f, 2.35f), nn, new Color(ao, 1f, 0.5f));
                }
            }
            return m.Kaydet(Meshler + "/Genis.asset");
        }

        static Mesh GenisUzak()
        {
            var m = new ManzaraMesh();
            m.Renk = new Color(0.35f, 0f, 0.5f);
            m.Boru(Vector3.zero, new Vector3(0f, 4f, 0f), 0.22f, 0.15f, 3, false);
            // One closed crown: in every direction the farthest of the five lobes. The leaf clumps come from the shader.
            var orta = new Vector3(0f, 5.5f, 0f);
            m.Kure(1, d =>
            {
                float en = 1.2f;
                foreach ((Vector3 yer, Vector3 yari) in Taclar)
                {
                    Vector3 o = new Vector3((orta.x - yer.x) / yari.x, (orta.y - yer.y) / yari.y, (orta.z - yer.z) / yari.z), y = new Vector3(d.x / yari.x, d.y / yari.y, d.z / yari.z);
                    float A = y.sqrMagnitude, B = Vector3.Dot(o, y), C2 = o.sqrMagnitude - 1f, D = B * B - A * C2;
                    if (D > 0f) en = Mathf.Max(en, (-B + Mathf.Sqrt(D)) / A);
                }
                return orta + d * en;
            }, p => new Color(Mathf.Clamp01(0.36f + 0.62f * (p.y - 3.4f) / 5f), 0.5f, 0.5f), false);
            return m.Kaydet(Meshler + "/Genis_Uzak.asset");
        }

        static Mesh CaliMesh()
        {
            var m = new ManzaraMesh();
            var r = new System.Random(5);
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.4f, u = Mathf.Sqrt((i + 0.5f) / 13f) * 0.75f;
                var p = new Vector3(Mathf.Cos(a) * u, 0.42f + 0.38f * (1f - u), Mathf.Sin(a) * u);
                var d = (new Vector3(p.x, 0.4f, p.z) + new Vector3(R(r, -0.4f, 0.4f), R(r, -0.2f, 0.4f), R(r, -0.4f, 0.4f))).normalized;
                m.Kart(p, d, R(r, 0f, 360f), R(r, 0.95f, 1.35f), (new Vector3(p.x, 0.5f, p.z)).normalized, new Color(0.62f + 0.38f * u, 0.8f, 0.5f));
            }
            return m.Kaydet(Meshler + "/Cali.asset");
        }

        static Mesh KayaMesh()
        {
            var m = new ManzaraMesh();
            m.Kure(2, d =>
            {
                float s = 0.75f + 0.5f * AraziUretici.Fbm(d.x * 1.3f + 4f, d.z * 1.3f + d.y * 1.7f, 3, 77u);
                Vector3 p = Vector3.Scale(d, new Vector3(0.95f, 0.62f, 0.75f)) * s;
                foreach (Vector3 kes in new[] { new Vector3(0.6f, 0.7f, 0.2f), new Vector3(-0.7f, 0.4f, 0.5f), new Vector3(0.1f, 0.5f, -0.8f), new Vector3(-0.2f, 0.95f, -0.1f) })
                {
                    Vector3 k = kes.normalized;
                    float f = Vector3.Dot(p, k) - 0.42f;
                    if (f > 0f) p -= k * f * 0.85f; // flat broken faces
                }
                return p;
            }, p => new Color(Mathf.Clamp01(0.55f + p.y * 0.9f), 0f, 0.5f), true);
            return m.Kaydet(Meshler + "/Kaya.asset");
        }

        static Mesh OtMesh()
        {
            var m = new ManzaraMesh();
            for (int i = 0; i < 3; i++)
                m.OtKarti(i * 60f, 0.62f, 0.34f);
            return m.Kaydet(Meshler + "/Ot.asset");
        }

        public static Mesh SuMeshi()
        {
            var m = new ManzaraMesh();
            m.Disk(new[] { 0f, 40f, 100f, 220f, 480f, 1000f, 2100f, 4400f, 9000f, 15000f }, 64);
            return m.Kaydet(Meshler + "/Su.asset");
        }

        // ---- light ------------------------------------------------------------------------

        /// <summary>Reflection of sky and land for water, metal and varnish, rendered from the sky material itself.</summary>
        public static Cubemap Yansima(Material gok)
        {
            const int Boy = 256;
            string yol = Dokular + (gok.name == "Gokyuzu" ? "/Yansima.asset" : $"/Yansima{gok.name.Substring(8)}.asset");
            var kup = AssetDatabase.LoadAssetAtPath<Cubemap>(yol);
            if (kup == null)
            {
                kup = new Cubemap(Boy, TextureFormat.RGBAHalf, true) { name = System.IO.Path.GetFileNameWithoutExtension(yol) };
                AssetDatabase.CreateAsset(kup, yol);
            }
            var go = new GameObject("Yansima Kamerasi") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.fieldOfView = 90f;
            cam.aspect = 1f;
            cam.farClipPlane = 100f;
            var parlak = new Material(gok);
            parlak.SetColor("_Zemin", new Color(0.13f, 0.155f, 0.075f, 1f));
            Material eski = RenderSettings.skybox;
            RenderSettings.skybox = parlak;
            var rt = new RenderTexture(Boy, Boy, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            var t = new Texture2D(Boy, Boy, TextureFormat.RGBAHalf, false, true);
            var yonler = new (CubemapFace f, Vector3 ileri, Vector3 yukari)[]
            {
                (CubemapFace.PositiveX, Vector3.right, Vector3.up), (CubemapFace.NegativeX, Vector3.left, Vector3.up),
                (CubemapFace.PositiveY, Vector3.up, Vector3.back), (CubemapFace.NegativeY, Vector3.down, Vector3.forward),
                (CubemapFace.PositiveZ, Vector3.forward, Vector3.up), (CubemapFace.NegativeZ, Vector3.back, Vector3.up),
            };
            foreach ((CubemapFace f, Vector3 ileri, Vector3 yukari) in yonler)
            {
                go.transform.rotation = Quaternion.LookRotation(ileri, yukari);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                t.ReadPixels(new Rect(0, 0, Boy, Boy), 0, 0);
                Color[] p = t.GetPixels();
                var q = new Color[p.Length];
                for (int y = 0; y < Boy; y++)       // cube faces are stored from the top row down
                    for (int x = 0; x < Boy; x++)
                    {
                        Color c = p[(Boy - 1 - y) * Boy + x];
                        q[y * Boy + x] = new Color(Mathf.Min(c.r, 20f), Mathf.Min(c.g, 20f), Mathf.Min(c.b, 20f), 1f);
                    }
                kup.SetPixels(q, f);
            }
            RenderTexture.active = null;
            cam.targetTexture = null;
            RenderSettings.skybox = eski;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(parlak);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(t);
            kup.filterMode = FilterMode.Trilinear;
            kup.Apply(true);
            EditorUtility.SetDirty(kup);
            return kup;
        }

        public static VolumeProfile Profil()
        {
            string yol = Kok + "/ManzaraVolume.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, yol); }
            T Al<T>() where T : VolumeComponent
            {
                if (!p.TryGet(out T c)) { c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); }
                c.active = true;
                return c;
            }
            var ton = Al<Tonemapping>();
            ton.mode.Override(TonemappingMode.Neutral);
            var renk = Al<ColorAdjustments>();
            renk.postExposure.Override(0.12f);
            renk.contrast.Override(15f);
            renk.saturation.Override(4f);
            renk.colorFilter.Override(Color.white);
            renk.hueShift.Override(0f);
            var isi = Al<WhiteBalance>();
            isi.temperature.Override(5f);
            isi.tint.Override(0f);
            var parilti = Al<Bloom>();
            parilti.threshold.Override(1.15f);
            parilti.intensity.Override(0.28f);
            parilti.scatter.Override(0.62f);
            parilti.clamp.Override(24f);
            parilti.highQualityFiltering.Override(true);
            var kenar = Al<Vignette>();
            kenar.intensity.Override(0.17f);
            kenar.smoothness.Override(0.55f);
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
