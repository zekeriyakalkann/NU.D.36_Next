using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 11 (Kokpit), worksheet: "Dost ve düşman yalnız renkle değil, şekille de ayrılıyor (bakır üçgen, gri altıgen)".
    /// The marker shapes of the HUD and the GPS, drawn in code once (no image files): friend = copper triangle pointing
    /// ahead, enemy = grey hexagon; also the hexagon outline round the selected target and the gun sight. The shapes have a
    /// dark rim, which stays dark under any tint, so they can be told apart on every background and without colour.
    /// </summary>
    public static class HudSekil
    {
        public static readonly Color DostRengi = new Color(0.90f, 0.53f, 0.27f);     // copper
        public static readonly Color DusmanRengi = new Color(0.74f, 0.76f, 0.78f);   // grey
        public static readonly Color SecimRengi = new Color(1f, 0.9f, 0.3f);

        static Sprite ucgen, altigen, altigenCizgi, nisangah;

        public static Sprite Ucgen => ucgen != null ? ucgen : ucgen = Ciz("DostUcgen", 64, UcgenMesafe, 0.17f, false);
        public static Sprite Altigen => altigen != null ? altigen : altigen = Ciz("DusmanAltigen", 64, AltigenMesafe, 0.17f, false);
        public static Sprite AltigenCizgi => altigenCizgi != null ? altigenCizgi : altigenCizgi = Ciz("SecimAltigen", 96, AltigenMesafe, 0.13f, true);
        public static Sprite Nisangah => nisangah != null ? nisangah : nisangah = Ciz("Nisangah", 128, NisangahMesafe, 0.045f, false);

        /// <summary>Signed distances on the square −1 … 1 (negative inside).</summary>
        public static float UcgenMesafe(float x, float y) =>
            Mathf.Max(-0.82f - y, (Mathf.Abs(x) * 1.75f + (y - 0.95f) * 0.8f) / 1.924f);

        public static float AltigenMesafe(float x, float y) =>
            Mathf.Max(Mathf.Abs(y), Mathf.Abs(x) * 0.8660f + Mathf.Abs(y) * 0.5f) - 0.82f;

        /// <summary>Gun sight: a ring, four ticks outside it, a dot in the middle.</summary>
        static float NisangahMesafe(float x, float y)
        {
            const float yarimKalinlik = 0.075f;   // with the dark rim
            float r = Mathf.Sqrt(x * x + y * y), ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            float halka = Mathf.Abs(r - 0.52f) - yarimKalinlik;
            float uzun = Mathf.Max(ax, ay), kisa = Mathf.Min(ax, ay);
            float cizgi = Mathf.Max(kisa - yarimKalinlik, Mathf.Max(0.66f - uzun, uzun - 0.96f));
            return Mathf.Min(Mathf.Min(halka, cizgi), r - 0.10f);
        }

        /// <summary>White shape with a dark rim of width <paramref name="kenar"/>; or only an outline of that width.</summary>
        static Sprite Ciz(string ad, int n, System.Func<float, float, float> mesafe, float kenar, bool yalnizCizgi)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = ad, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float yumusak = n * 0.5f;   // one pixel of anti-aliasing
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = mesafe((i + 0.5f) / n * 2f - 1f, (j + 0.5f) / n * 2f - 1f);
                    float alfa = Mathf.Clamp01(0.5f - d * yumusak), ic = Mathf.Clamp01(0.5f - (d + kenar) * yumusak);
                    t.SetPixel(i, j, yalnizCizgi ? new Color(1f, 1f, 1f, alfa * (1f - ic))
                        : Color.Lerp(new Color(0.04f, 0.04f, 0.05f, alfa), new Color(1f, 1f, 1f, alfa), ic));
                }
            t.Apply();
            var s = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.name = ad;
            return s;
        }
    }
}
