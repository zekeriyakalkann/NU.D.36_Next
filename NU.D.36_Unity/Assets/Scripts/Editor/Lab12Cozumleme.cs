using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using H = NU36.KartalGecidiHaritasi;

namespace NU36.Editor
{
    /// <summary>
    /// Lab 12 (Hafta 12): turns the flight logs of the play test into the picture and the numbers the balance note needs.
    /// Menu NU36 → Lab 12 → Oyun Testini Çöz, or -executeMethod NU36.Editor.Lab12Cozumleme.Calistir
    /// [-nu36Kayitlar folder] [-nu36Sonuc folder]. Reads OyunTesti/kayitlar/*.csv, writes to OyunTesti/sonuc:
    /// vurulma_haritasi.png (hits on the map of Bölüm 5: heat and dots), sonuc.html (map, legend, tables).
    /// It only counts what is in the files; with no file it stops.
    /// </summary>
    public static class Lab12Cozumleme
    {
        public struct Olay
        {
            public string Oturum, Ad, Ayrinti;
            public int Ucus, Bolum;
            public float Zaman, Deger;
            public Vector3 Konum;

            /// <summary>Value of a key in "a=1;b=2" (null = not there).</summary>
            public string Al(string anahtar)
            {
                foreach (string p in Ayrinti.Split(';'))
                    if (p.StartsWith(anahtar + "=", StringComparison.Ordinal)) return p.Substring(anahtar.Length + 1);
                return null;
            }
            public float Sayi(string anahtar) => float.TryParse(Al(anahtar), NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0f;
        }

        const int Boy = 1024;
        const float YariBoy = 3300f;      // the same square as the GPS map
        const float IsiYaricapi = 150f;   // m

        static string Kok => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        static string Arg(string ad, string yoksa)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, ad);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : yoksa;
        }

        [MenuItem("NU36/Lab 12/Oyun Testini Çöz")]
        public static void Calistir()
        {
            string kayitlar = Arg("-nu36Kayitlar", Path.Combine(Kok, "OyunTesti", "kayitlar"));
            string sonuc = Arg("-nu36Sonuc", Path.Combine(Kok, "OyunTesti", "sonuc"));
            string[] dosyalar = Directory.Exists(kayitlar) ? Directory.GetFiles(kayitlar, "*.csv", SearchOption.AllDirectories) : new string[0];
            if (dosyalar.Length == 0)
            {
                Debug.LogError($"[NU36 Lab12] {kayitlar} içinde kayıt yok.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            List<Olay> olaylar = dosyalar.SelectMany(d => Oku(File.ReadAllLines(d))).ToList();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/Scenes/Bolum5_KartalGecidi.unity");
            Directory.CreateDirectory(sonuc);
            byte[] png = HaritaCiz(olaylar.Where(o => o.Bolum == 5 && o.Ad == OlayKaydi.Vurulma).ToList());
            File.WriteAllBytes(Path.Combine(sonuc, "vurulma_haritasi.png"), png);
            File.WriteAllText(Path.Combine(sonuc, "sonuc.html"), Rapor(olaylar, png), new UTF8Encoding(false));
            Debug.Log($"[NU36 Lab12] {dosyalar.Length} kayıt, {olaylar.Count} olay → {sonuc}");
        }

        public static List<Olay> Oku(IEnumerable<string> satirlar)
        {
            var l = new List<Olay>();
            CultureInfo c = CultureInfo.InvariantCulture;
            foreach (string s in satirlar)
            {
                string[] p = s.Split(new[] { ',' }, 11);
                if (p.Length < 11 || p[0] != OlayKaydi.Surum.ToString(c)) continue;   // heading, broken last line, another format
                l.Add(new Olay
                {
                    Oturum = p[1], Ucus = int.Parse(p[2], c), Bolum = int.Parse(p[3], c), Zaman = float.Parse(p[4], c), Ad = p[5],
                    Konum = new Vector3(float.Parse(p[6], c), float.Parse(p[7], c), float.Parse(p[8], c)), Deger = float.Parse(p[9], c), Ayrinti = p[10],
                });
            }
            return l;
        }

        // ------------------------------------------------------------------ the map

        public static readonly (string kaynak, string ad, Color renk)[] Kaynaklar =
        {
            (Mermi.KaynakAvci, "Avcı uçağı", new Color(0.1f, 0.9f, 1f)),
            (Mermi.KaynakUcaksavar, "Uçaksavar", new Color(1f, 0.4f, 1f)),
            (Mermi.KaynakTank, "Tank", new Color(0.5f, 1f, 0.3f)),
            ("diger", "Diğer (kendi bombası, çarpma)", Color.white),
        };

        static byte[] HaritaCiz(List<Olay> vurulmalar)
        {
            Texture2D t = Bolum5Gps.HaritaCiz(H.HaritaMerkezi, YariBoy, Boy);
            Color[] px = t.GetPixels();
            for (int i = 0; i < px.Length; i++)   // calmer ground, so the heat stands out
            {
                float g = px[i].grayscale;
                px[i] = Color.Lerp(px[i], new Color(g, g, g), 0.45f) * 0.8f;
            }
            float hucre = 2f * YariBoy / Boy;
            var isi = new float[Boy * Boy];
            int r = Mathf.CeilToInt(2.5f * IsiYaricapi / hucre);
            foreach (Olay o in vurulmalar)
            {
                Vector2Int m = Piksel(o.Konum, hucre);
                for (int y = Mathf.Max(0, m.y - r); y <= Mathf.Min(Boy - 1, m.y + r); y++)
                    for (int x = Mathf.Max(0, m.x - r); x <= Mathf.Min(Boy - 1, m.x + r); x++)
                    {
                        float d2 = ((x - m.x) * (x - m.x) + (y - m.y) * (y - m.y)) * hucre * hucre;
                        isi[y * Boy + x] += Mathf.Exp(-d2 / (2f * IsiYaricapi * IsiYaricapi));
                    }
            }
            float enCok = Mathf.Max(1e-3f, isi.Max());
            for (int i = 0; i < px.Length; i++)
            {
                float k = isi[i] / enCok;
                if (k < 0.04f) continue;
                Color c = k < 0.5f ? Color.Lerp(new Color(1f, 0.95f, 0.2f), new Color(1f, 0.55f, 0f), k * 2f) : Color.Lerp(new Color(1f, 0.55f, 0f), new Color(0.85f, 0f, 0f), k * 2f - 1f);
                px[i] = Color.Lerp(px[i], c, Mathf.Clamp01(0.25f + k * 0.5f));
            }
            foreach (Olay o in vurulmalar)
            {
                Color renk = Kaynaklar.Last().renk;
                foreach (var k in Kaynaklar) if (k.kaynak == o.Al("kaynak")) renk = k.renk;
                Vector2Int m = Piksel(o.Konum, hucre);
                for (int y = -5; y <= 5; y++)
                    for (int x = -5; x <= 5; x++)
                    {
                        int X = m.x + x, Y = m.y + y, d2 = x * x + y * y;
                        if (d2 <= 25 && X >= 0 && Y >= 0 && X < Boy && Y < Boy) px[Y * Boy + X] = d2 <= 10 ? renk : Color.black;
                    }
            }
            t.SetPixels(px);
            t.Apply();
            byte[] png = t.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(t);
            return png;
        }

        static Vector2Int Piksel(Vector3 p, float hucre) => new Vector2Int(
            Mathf.FloorToInt((p.x - H.HaritaMerkezi.x + YariBoy) / hucre), Mathf.FloorToInt((p.z - H.HaritaMerkezi.z + YariBoy) / hucre));

        /// <summary>Part of Bölüm 5 a point lies in (the answer to "nerede").</summary>
        public static string Bolge(Vector3 p) =>
            p.x < H.SirtBati ? "Geçit öncesi" : p.x < H.SirtDogu + 150f ? "Geçit" : p.x < H.KiyiX(p.z) + 400f ? "Kıyı (gemilerin önü)" : "Açık koy";

        // ------------------------------------------------------------------ the numbers

        public static string Rapor(List<Olay> o, byte[] png)
        {
            var b = new StringBuilder();
            CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
            string S(float x, string f = "0.#") => x.ToString(f, tr);
            string E(string s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;");
            void Tablo(string baslik, string[] kolon, IEnumerable<string[]> satir)
            {
                b.Append($"<h2>{baslik}</h2><table><tr>").Append(string.Concat(kolon.Select(k => $"<th>{E(k)}</th>"))).Append("</tr>");
                foreach (string[] r in satir) b.Append("<tr>").Append(string.Concat(r.Select(h => $"<td>{E(h)}</td>"))).Append("</tr>");
                b.AppendLine("</table>");
            }
            List<Olay> v5 = o.Where(x => x.Bolum == 5 && x.Ad == OlayKaydi.Vurulma).ToList();
            List<Olay> son = o.Where(x => x.Ad == OlayKaydi.BolumSonu).ToList();
            List<Olay> son5 = son.Where(x => x.Bolum == 5).ToList();

            b.AppendLine("<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><title>Oyun testi sonucu</title><style>" +
                "body{font-family:Segoe UI,Arial,sans-serif;max-width:1060px;margin:24px auto;padding:0 16px;color:#222}table{border-collapse:collapse;margin:8px 0 20px}" +
                "td,th{border:1px solid #bbb;padding:5px 10px;text-align:left}th{background:#eee}img{width:100%;border:1px solid #555}" +
                ".n{display:inline-block;width:12px;height:12px;border-radius:50%;border:2px solid #000;margin:0 6px 0 16px;vertical-align:middle}</style></head><body>");
            b.AppendLine("<h1>Oyun testi sonucu: Bölüm 5 · Kartal Geçidi</h1>");
            b.AppendLine($"<p>{o.Select(x => x.Oturum).Distinct().Count()} oyuncu (oturum), {o.Select(x => (x.Oturum, x.Ucus)).Distinct().Count()} uçuş, Bölüm 5'te {v5.Count} vurulma.</p>");
            b.AppendLine($"<img alt=\"Vurulma haritası\" src=\"data:image/png;base64,{Convert.ToBase64String(png)}\">");
            b.Append("<p>Kuzey yukarıda, harita 6,6 × 6,6 km. Sarıdan kırmızıya: vurulma yoğunluğu. Noktalar:");
            foreach (var k in Kaynaklar) b.Append($"<span class=\"n\" style=\"background:#{ColorUtility.ToHtmlStringRGB(k.renk)}\"></span>{E(k.ad)}");
            b.AppendLine("</p>");

            Tablo("Nerede vuruldular?", new[] { "Yer", "Vurulma", "Pay", "Toplam hasar", "Ort. yükseklik (m)" },
                v5.GroupBy(x => Bolge(x.Konum)).OrderByDescending(g => g.Count()).Select(g => new[] { g.Key, g.Count().ToString(), "%" + S(100f * g.Count() / v5.Count, "0"), S(g.Sum(x => x.Deger)), S(g.Average(x => x.Konum.y), "0") }));
            Tablo("Neden vuruldular?", new[] { "Kaynak", "Vurulma", "Toplam hasar" },
                v5.GroupBy(x => x.Al("kaynak")).OrderByDescending(g => g.Count()).Select(g => new[] { Kaynaklar.Where(k => k.kaynak == g.Key).Select(k => k.ad).DefaultIfEmpty(g.Key).First(), g.Count().ToString(), S(g.Sum(x => x.Deger)) }));

            float dakika = son5.Sum(x => x.Sayi("sure")) / 60f, atis = son5.Sum(x => x.Sayi("avci_atis")), isabet = son5.Sum(x => x.Sayi("avci_isabet"));
            Tablo("Avcının saldırganlığı (denge notu için)", new[] { "Ölçü", "Değer" }, new[]
            {
                new[] { "Bölüm 5'te toplam süre (dakika)", S(dakika) },
                new[] { "Avcıların attığı mermi", S(atis) },
                new[] { "İsabet", S(isabet) + (atis > 0f ? $" (%{S(100f * isabet / atis)})" : "") },
                new[] { "Dakikada avcıdan vurulma", dakika > 0f ? S(isabet / dakika, "0.0") : "—" },
                new[] { "Vurularak biten uçuş", $"{son5.Count(x => x.Al("neden") == nameof(KartalGecidiGorevi.Asama.Vuruldun))} / {son5.Count}" },
            });
            Tablo("İtibar (denge notu için)", new[] { "Bölüm", "Biten uçuş", "Tamamlanan", "Kazanılan itibar: en az / ortalama / en çok", "Sıradaki bölümün eşiği" },
                son.Where(x => x.Al("sonuc") != "yarida").GroupBy(x => x.Bolum).OrderBy(g => g.Key).Select(g => new[]
                {
                    $"{g.Key} · {Sefer.Bolumler[g.Key - 1].Ad}", g.Count().ToString(), g.Count(x => x.Al("sonuc") == "tamam").ToString(),
                    $"{S(g.Min(x => x.Deger))} / {S(g.Average(x => x.Deger))} / {S(g.Max(x => x.Deger))}", g.Key < Sefer.Bolumler.Length ? Sefer.Esik(g.Key + 1).ToString() : "—",
                }));
            Tablo("Uçuşlar", new[] { "Oturum", "Uçuş", "Bölüm", "Sonuç", "Neden", "Süre (s)", "Can", "İtibar", "Vurulma", "Düşürülen avcı", "Durdurulan gemi", "Karada tank" },
                son.OrderBy(x => x.Oturum).ThenBy(x => x.Ucus).Select(x => new[]
                {
                    x.Oturum, x.Ucus.ToString(), x.Bolum.ToString(), x.Al("sonuc"), x.Al("neden"), x.Al("sure"), x.Al("can"), S(x.Deger),
                    o.Count(y => y.Ad == OlayKaydi.Vurulma && y.Oturum == x.Oturum && y.Ucus == x.Ucus).ToString(), x.Al("dusurulen") ?? "—", x.Al("gemi_durdurulan") ?? "—", x.Al("karada_tank") ?? "—",
                }));
            return b.AppendLine("</body></html>").ToString();
        }
    }
}
