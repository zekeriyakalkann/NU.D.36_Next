using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace NU36.Editor
{
    /// <summary>Bakes the cover map of a level for NU36/ManzaraArazi: r gravel, g sand, b trodden soil, a fields.</summary>
    static class OrtuHaritasi
    {
        public const int Boy = 4096;

        /// <summary>Distance (m) to a polyline for every pixel within <paramref name="enCok"/>; far pixels keep 1e4.</summary>
        public static float[] Uzaklik(Vector2 kose, float boyut, Func<float, Vector2> egri, float uzunluk, float enCok)
        {
            var d = new float[Boy * Boy];
            Array.Fill(d, 1e4f);
            float px = boyut / Boy;
            int r = Mathf.CeilToInt(enCok / px) + 1;
            for (float s = 0f; s <= uzunluk; s += px * 0.5f)
            {
                Vector2 p = egri(s);
                int ci = Mathf.FloorToInt((p.x - kose.x) / px), cj = Mathf.FloorToInt((p.y - kose.y) / px);
                for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(Boy - 1, cj + r); j++)
                    for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(Boy - 1, ci + r); i++)
                    {
                        float dx = kose.x + (i + 0.5f) * px - p.x, dz = kose.y + (j + 0.5f) * px - p.y, u = Mathf.Sqrt(dx * dx + dz * dz);
                        if (u < d[j * Boy + i]) d[j * Boy + i] = u;
                    }
            }
            return d;
        }

        public static Texture2D Yaz(string ad, Vector2 kose, float boyut, Func<float, float, int, Color> deger)
        {
            string yol = $"{ManzaraVarliklari.Dokular}/{ad}.png";
            var p = new Color32[Boy * Boy];
            float px = boyut / Boy;
            Parallel.For(0, Boy, j =>
            {
                for (int i = 0; i < Boy; i++)
                    p[j * Boy + i] = deger(kose.x + (i + 0.5f) * px, kose.y + (j + 0.5f) * px, j * Boy + i);
            });
            var t = new Texture2D(Boy, Boy, TextureFormat.RGBA32, false, true);
            t.SetPixels32(p);
            byte[] png = t.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(t);
            if (!File.Exists(yol) || !Ayni(File.ReadAllBytes(yol), png)) File.WriteAllBytes(yol, png);
            AssetDatabase.ImportAsset(yol);
            var ti = (TextureImporter)AssetImporter.GetAtPath(yol);
            if (ti.sRGBTexture || ti.maxTextureSize != Boy || ti.wrapMode != TextureWrapMode.Clamp || ti.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                ti.sRGBTexture = false;
                ti.alphaIsTransparency = false;
                ti.maxTextureSize = Boy;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        }

        static bool Ayni(byte[] a, byte[] b) => a.AsSpan().SequenceEqual(b);

        /// <summary>1 inside <paramref name="yari"/>, 0 beyond yari + kenar.</summary>
        public static float Ic(float d, float yari, float kenar) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yari, yari + kenar, d));
    }
}
