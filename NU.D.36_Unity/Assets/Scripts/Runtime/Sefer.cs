using UnityEngine;

namespace NU36
{
    /// <summary>How a chapter ended: what the reputation and the flight log need to know.</summary>
    public struct BolumSonucu
    {
        public int Bolum;        // 1 … 5
        public bool Basari;
        public string Neden;
        /// <summary>Share of the chapter's targets done (0 … 1).</summary>
        public float Oran;
        /// <summary>Health left, 0 … 100 %.</summary>
        public float CanYuzdesi;
        public float Sure;
    }

    /// <summary>
    /// Lab 12 (Hafta 12): the campaign. Five chapters, each opened by reputation ("itibar"). The thresholds are the numbers
    /// the balance note changes after the play test (<see cref="Esikler"/>); everything here is INFERRED, the worksheet gives
    /// no numbers (Documentation/Lab12_Plan.md §2). Pure functions, so the tests and the analysis use the same rules.
    /// </summary>
    public static class Sefer
    {
        public readonly struct SeferBolumu
        {
            public readonly int No;
            public readonly string Ad, Sahne;
            public SeferBolumu(int no, string ad, string sahne) { No = no; Ad = ad; Sahne = sahne; }
        }

        public static readonly SeferBolumu[] Bolumler =
        {
            new SeferBolumu(1, "Çakıl Burnu", "Rota04Hud"),
            new SeferBolumu(2, "Sınır Hattı", "Rota05"),
            new SeferBolumu(3, "Gece Görevi", "Rota07"),
            new SeferBolumu(4, "Kurşun Dağları", "Bolum4_KursunDaglari"),
            new SeferBolumu(5, "Kartal Geçidi", "Bolum5_KartalGecidi"),
        };

        /// <summary>Reputation that opens chapter 1 … 5. First values, before the play test.</summary>
        public static readonly int[] Esikler = { 0, 80, 180, 300, 420 };

        public const int TamamItibari = 100, EnCokCanItibari = 50, EnCokTeselli = 40;

        public static int Esik(int bolum) => bolum >= 1 && bolum <= Esikler.Length ? Esikler[bolum - 1] : int.MaxValue;

        /// <summary>Chapter number of a scene (0 = not a chapter of the campaign).</summary>
        public static int BolumNo(string sahne)
        {
            foreach (SeferBolumu b in Bolumler)
                if (b.Sahne == sahne) return b.No;
            return 0;
        }

        /// <summary>Reputation of one flight: completed = 100 + half the health left (%); failed = up to 40 for the work done.</summary>
        public static int Itibar(BolumSonucu s) => s.Basari
            ? TamamItibari + Mathf.RoundToInt(Mathf.Clamp(s.CanYuzdesi, 0f, 100f) / 100f * EnCokCanItibari)
            : Mathf.RoundToInt(Mathf.Clamp01(s.Oran) * EnCokTeselli);
    }
}
