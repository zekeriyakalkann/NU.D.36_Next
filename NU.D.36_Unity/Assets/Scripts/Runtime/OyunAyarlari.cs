using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Player settings of the menu (Seçenekler) and of the pause menu (Ayarlar): graphics quality, full screen and master
    /// volume; Lab 11 adds music and effects volume apart from each other and the strength of the screen shake. Stored in
    /// PlayerPrefs; quality, screen and master volume are applied by <see cref="Uygula"/> when the main menu opens, the others
    /// are read where they are used. Both menus show <see cref="Liste"/>. The cycling rules are pure functions for the tests.
    /// </summary>
    public static class OyunAyarlari
    {
        // Lab 12: a new key. In the players before it "low" was missing, so a click stored 0 = high.
        public const string KaliteAnahtari = "NU36.Grafik", TamEkranAnahtari = "NU36.TamEkran", SesAnahtari = "NU36.Ses",
            MuzikAnahtari = "NU36.Muzik", EfektAnahtari = "NU36.Efekt", SarsintiAnahtari = "NU36.Sarsinti";

        /// <summary>Volume steps the SES button cycles through (1 → 0.75 → … → 0 → 1).</summary>
        public static readonly float[] SesAdimlari = { 1f, 0.75f, 0.5f, 0.25f, 0f };

        /// <summary>Screen shake steps: full, reduced, off.</summary>
        public static readonly float[] SarsintiAdimlari = { 1f, 0.5f, 0f };

        /// <summary>One settings button: object name, label, what a click does.</summary>
        public readonly struct Ayar
        {
            public readonly string Ad;
            public readonly System.Func<string> Yazi;
            readonly System.Action degistir;
            public Ayar(string ad, System.Func<string> yazi, System.Action degistir) { Ad = ad; Yazi = yazi; this.degistir = degistir; }
            /// <summary>Next value, applied at once and stored.</summary>
            public void Degistir() { degistir(); Kaydet(); }
        }

        /// <summary>The settings in the order both menus show them.</summary>
        public static readonly Ayar[] Liste =
        {
            new Ayar("Muzik", () => MuzikYazisi, () => MuzikSesi = SonrakiAdim(SesAdimlari, MuzikSesi)),
            new Ayar("Efekt", () => EfektYazisi, () => { EfektSesi = SonrakiAdim(SesAdimlari, EfektSesi); SesBankasi.Onizle(); }),
            new Ayar("Ses", () => SesYazisi, () => Ses = SonrakiSes(Ses)),
            new Ayar("Sarsinti", () => SarsintiYazisi, () => Sarsinti = SonrakiAdim(SarsintiAdimlari, Sarsinti)),
            new Ayar("Kalite", () => KaliteYazisi, () => Kalite = SonrakiKalite(Kalite, QualitySettings.names.Length)),
            new Ayar("Ekran", () => EkranYazisi, () => TamEkran = !TamEkran),
            // Lab 12: only after the player was told in the main menu what is logged (OlayKaydi.Izin not null).
            new Ayar("Kayit", () => KayitYazisi, () => { if (OlayKaydi.Izin != null) OlayKaydi.Izin = !OlayKaydi.Aciksa; }),
        };

        public static float MuzikSesi { get => Oku(MuzikAnahtari); set => PlayerPrefs.SetFloat(MuzikAnahtari, Mathf.Clamp01(value)); }
        /// <summary>Engine, guns, explosions, warning tone.</summary>
        public static float EfektSesi { get => Oku(EfektAnahtari); set => PlayerPrefs.SetFloat(EfektAnahtari, Mathf.Clamp01(value)); }
        /// <summary>Strength of the screen shake, 0 = off.</summary>
        public static float Sarsinti { get => Oku(SarsintiAnahtari); set => PlayerPrefs.SetFloat(SarsintiAnahtari, Mathf.Clamp01(value)); }
        static float Oku(string anahtar) => Mathf.Clamp01(PlayerPrefs.GetFloat(anahtar, 1f));

        public static int Kalite
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KaliteAnahtari, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
            set
            {
                int k = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
                PlayerPrefs.SetInt(KaliteAnahtari, k);
                if (QualitySettings.GetQualityLevel() != k)
                    QualitySettings.SetQualityLevel(k, true);
            }
        }

        public static bool TamEkran
        {
            get => PlayerPrefs.GetInt(TamEkranAnahtari, Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(TamEkranAnahtari, value ? 1 : 0);
                Screen.fullScreen = value;
            }
        }

        public static float Ses
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SesAnahtari, 1f));
            set
            {
                PlayerPrefs.SetFloat(SesAnahtari, Mathf.Clamp01(value));
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        /// <summary>Applies the stored settings (quality, screen mode, volume).</summary>
        public static void Uygula()
        {
            if (QualitySettings.GetQualityLevel() != Kalite)
                QualitySettings.SetQualityLevel(Kalite, true);
            if (PlayerPrefs.HasKey(TamEkranAnahtari) && Screen.fullScreen != TamEkran)
                Screen.fullScreen = TamEkran;
            AudioListener.volume = Ses;
        }

        public static void Kaydet() => PlayerPrefs.Save();

        /// <summary>Next quality level, wrapping to 0 after the last.</summary>
        public static int SonrakiKalite(int k, int sayi) => sayi <= 0 ? 0 : (k + 1) % sayi;

        /// <summary>Next volume step after <paramref name="ses"/> (the nearest step is taken as the current one).</summary>
        public static float SonrakiSes(float ses) => SonrakiAdim(SesAdimlari, ses);

        /// <summary>The step after the one nearest to <paramref name="deger"/>, wrapping to the first.</summary>
        public static float SonrakiAdim(float[] adimlar, float deger)
        {
            int en = 0;
            for (int i = 1; i < adimlar.Length; i++)
                if (Mathf.Abs(adimlar[i] - deger) < Mathf.Abs(adimlar[en] - deger))
                    en = i;
            return adimlar[(en + 1) % adimlar.Length];
        }

        /// <summary>Turkish label of a quality level: the project has Mobile (0) and PC (1).</summary>
        public static string KaliteAdi(int k, string[] adlar)
        {
            if (adlar == null || k < 0 || k >= adlar.Length) return "?";
            switch (adlar[k])
            {
                case "Mobile": return "DÜŞÜK";
                case "PC": return "YÜKSEK";
                default: return MenuArayuzu.Buyuk(adlar[k]);
            }
        }

        public static string KaliteYazisi => "GRAFİK: " + KaliteAdi(Kalite, QualitySettings.names);
        public static string EkranYazisi => TamEkran ? "EKRAN: TAM EKRAN" : "EKRAN: PENCERE";
        public static string SesYazisi => $"GENEL SES: {Yuzde(Ses)}";
        public static string MuzikYazisi => $"MÜZİK: {Yuzde(MuzikSesi)}";
        public static string EfektYazisi => $"EFEKT SESİ: {Yuzde(EfektSesi)}";
        public static string SarsintiYazisi => $"SARSINTI: {Yuzde(Sarsinti)}";
        public static string KayitYazisi => OlayKaydi.Izin == null ? "OYUN KAYDI: SORULMADI" : OlayKaydi.Aciksa ? "OYUN KAYDI: AÇIK" : "OYUN KAYDI: KAPALI";
        static string Yuzde(float x) => x <= 0f ? "KAPALI" : $"%{Mathf.RoundToInt(x * 100f)}";
    }
}
