using System;
using System.IO;
using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 12 (Hafta 12), worksheet: "İlerleme (açılan bölümler, itibar) sürüm numaralı bir kayıt dosyasına yazılıyor". One
    /// JSON file, <see cref="DosyaAdi"/>, with the format number in <c>surum</c>. Written to a temporary file first and then
    /// swapped in, the previous one kept as .yedek, so a crash while writing cannot lose the progress. A file that cannot be
    /// read, or that a newer version of the game wrote, is moved aside (never deleted) and the backup or a new start is used.
    /// In the editor the file is in its own folder, so tests and trial runs never touch the player's progress.
    /// </summary>
    public static class Ilerleme
    {
        public const int Surum = 1;
        public const string DosyaAdi = "ilerleme.json";

        [Serializable]
        public class Veri
        {
            public int surum = Surum;
            public int itibar;
            /// <summary>Per chapter (index 0 = Bölüm 1): opened, completed, best reputation.</summary>
            public bool[] acik = new bool[Sefer.Bolumler.Length];
            public bool[] tamam = new bool[Sefer.Bolumler.Length];
            public int[] enIyi = new int[Sefer.Bolumler.Length];
        }

        static Veri veri;
        static string klasor;

        public static string VarsayilanKlasor => Application.isEditor
            ? Path.Combine(Application.persistentDataPath, "Editor") : Application.persistentDataPath;

        /// <summary>Folder of the file. Setting it (tests) forgets what was loaded.</summary>
        public static string Klasor
        {
            get => klasor ?? VarsayilanKlasor;
            set { klasor = value; veri = null; }
        }
        public static string Yol => Path.Combine(Klasor, DosyaAdi);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Baslat() { veri = null; klasor = null; }

        static Veri V => veri ??= Yukle();

        public static int Itibar => V.itibar;
        public static bool AcikMi(int bolum) => Gecerli(bolum) && V.acik[bolum - 1];
        public static bool TamamMi(int bolum) => Gecerli(bolum) && V.tamam[bolum - 1];
        public static int EnIyi(int bolum) => Gecerli(bolum) ? V.enIyi[bolum - 1] : 0;
        static bool Gecerli(int bolum) => bolum >= 1 && bolum <= Sefer.Bolumler.Length;

        /// <summary>Takes in the end of a chapter and stores it. Returns the reputation gained; the best flight of a chapter
        /// counts, so repeating one does not add up. <paramref name="acilan"/> = chapter opened by it (0 = none).</summary>
        public static int Isle(BolumSonucu s, out int acilan)
        {
            acilan = 0;
            if (!Gecerli(s.Bolum)) return 0;
            Veri v = V;
            int i = s.Bolum - 1, onceki = v.itibar;
            v.enIyi[i] = Mathf.Max(v.enIyi[i], Sefer.Itibar(s));
            v.tamam[i] |= s.Basari;
            v.itibar = Topla(v);
            for (int b = 0; b < v.acik.Length; b++)
                if (!v.acik[b] && v.itibar >= Sefer.Esikler[b])
                {
                    v.acik[b] = true;
                    acilan = b + 1;
                }
            Kaydet();
            return v.itibar - onceki;
        }

        /// <summary>A new player: everything back to the start. The old file stays next to it as .yedek.</summary>
        public static void Sifirla()
        {
            veri = Yeni();
            Kaydet();
        }

        /// <summary>Forgets the loaded values: the next access reads the file again (as after a restart of the game).</summary>
        public static void YenidenOku() => veri = null;

        static int Topla(Veri v)
        {
            int t = 0;
            foreach (int x in v.enIyi) t += x;
            return t;
        }

        static Veri Yeni()
        {
            var v = new Veri();
            Duzelt(v);
            return v;
        }

        /// <summary>Opens every chapter whose threshold is reached (a threshold lowered later); an open one is never closed.</summary>
        static void Duzelt(Veri v)
        {
            v.itibar = Topla(v);
            for (int b = 0; b < v.acik.Length; b++) v.acik[b] |= v.itibar >= Sefer.Esikler[b];
        }

        static Veri Yukle()
        {
            foreach (string yol in new[] { Yol, Yol + ".yedek" })
            {
                if (!File.Exists(yol)) continue;
                Veri v = Coz(yol, out string sorun);
                if (v != null)
                {
                    Duzelt(v);
                    return v;
                }
                if (yol == Yol) KenaraAl(yol, sorun);
            }
            return Yeni();
        }

        static Veri Coz(string yol, out string sorun)
        {
            sorun = null;
            try
            {
                var v = JsonUtility.FromJson<Veri>(File.ReadAllText(yol));
                int n = Sefer.Bolumler.Length;
                if (v == null || v.surum < 1 || v.acik?.Length != n || v.tamam?.Length != n || v.enIyi?.Length != n) sorun = "bozuk";
                else if (v.surum > Surum) sorun = "surum" + v.surum;   // written by a newer game
                return sorun == null ? v : null;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                sorun = "bozuk";
                return null;
            }
        }

        static void KenaraAl(string yol, string sorun)
        {
            string hedef = $"{yol}.{sorun}_{DateTime.Now:yyyyMMdd_HHmmss}";
            try
            {
                File.Move(yol, hedef);
                Debug.LogWarning($"[Ilerleme] Kayıt okunamadı ({sorun}), kenara alındı: {Path.GetFileName(hedef)}");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("[Ilerleme] " + e.Message); }
        }

        static void Kaydet()
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                string gecici = Yol + ".yeni";
                File.WriteAllText(gecici, JsonUtility.ToJson(veri, true));
                if (File.Exists(Yol)) File.Replace(gecici, Yol, Yol + ".yedek");
                else File.Move(gecici, Yol);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Ilerleme] Kayıt yazılamadı: " + e.Message);
            }
        }
    }
}
