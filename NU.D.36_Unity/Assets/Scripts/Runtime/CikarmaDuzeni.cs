using UnityEngine;
using H = NU36.KartalGecidiHaritasi;

namespace NU36
{
    /// <summary>
    /// Lab 10 (Düşman Hattı): the landing layout made from one seed. Worksheet: "Gemilerin geliş sırası ve yanaşma yerleri bir
    /// tohum sayısından üretiliyor", "Aynı tohumla başlayan oyun aynı düzeni kuruyor". Pure data from
    /// <see cref="System.Random"/>: the same seed always gives the same berths, arrival order and delays. The layout is kept
    /// per lane, so it does not depend on what the player does.
    /// </summary>
    public sealed class CikarmaDuzeni
    {
        /// <summary>Berths lie within ±this along the beach; two lanes are at least <see cref="EnAzAralik"/> apart and a ship
        /// moves at most <see cref="EnCokKayma"/> from its lane, so ships never come closer than 250 m side by side.</summary>
        public const float YarimKiyi = 600f, EnAzAralik = 285f, EnCokKayma = 17f;
        const int SeritBasinaKayit = 12;

        public int Tohum { get; }
        /// <summary>Lane centres along the beach, south to north.</summary>
        public float[] SeritZ { get; }
        /// <summary>Distance from the berth at which each lane's first ship starts.</summary>
        public float[] IlkUzaklik { get; }
        /// <summary>Lanes in the order in which their first ships arrive (0-based).</summary>
        public int[] GelisSirasi { get; }
        readonly float[,] kayma, gecikme;

        CikarmaDuzeni(int tohum, int serit)
        {
            Tohum = tohum;
            SeritZ = new float[serit];
            IlkUzaklik = new float[serit];
            GelisSirasi = new int[serit];
            kayma = new float[serit, SeritBasinaKayit];
            gecikme = new float[serit, SeritBasinaKayit];
        }

        static void Karistir<T>(T[] d, System.Random r)
        {
            for (int i = d.Length - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                (d[i], d[j]) = (d[j], d[i]);
            }
        }

        public static CikarmaDuzeni Uret(int tohum)
        {
            int n = H.SeritZ.Length;
            var r = new System.Random(tohum);
            var d = new CikarmaDuzeni(tohum, n);

            // Berths: the free length of the beach is split at random between the gaps.
            float bosluk = 2f * YarimKiyi - (n - 1) * EnAzAralik;
            var kesim = new float[n];
            for (int i = 0; i < n; i++) kesim[i] = (float)r.NextDouble() * bosluk;
            System.Array.Sort(kesim);
            for (int i = 0; i < n; i++) d.SeritZ[i] = -YarimKiyi + i * EnAzAralik + kesim[i];

            // Arrival order: which lane gets the nearest start, the next one, …
            for (int i = 0; i < n; i++) d.GelisSirasi[i] = i;
            Karistir(d.GelisSirasi, r);
            var uzaklik = (float[])H.IlkUzakliklar.Clone();
            System.Array.Sort(uzaklik);
            for (int k = 0; k < n; k++)
                d.IlkUzaklik[d.GelisSirasi[k]] = uzaklik[k] + ((float)r.NextDouble() - 0.5f) * 160f;

            // The ships that follow in a lane: beside the berth of the one before (its wreck may lie there), after a varied delay.
            for (int i = 0; i < n; i++)
            {
                var yer = new[] { -EnCokKayma, 0f, EnCokKayma };
                Karistir(yer, r);
                for (int k = 0; k < SeritBasinaKayit; k++)
                {
                    d.kayma[i, k] = yer[k % 3];
                    d.gecikme[i, k] = 0.5f + (float)r.NextDouble() * 1.5f;
                }
            }
            return d;
        }

        /// <summary>Berth (z) of the <paramref name="k"/>-th ship of a lane.</summary>
        public float GemiZ(int serit, int k) => SeritZ[serit] + kayma[serit, k % SeritBasinaKayit];

        /// <summary>Factor on the replacement delay before the <paramref name="k"/>-th ship of a lane (0.5 … 2).</summary>
        public float GecikmeCarpani(int serit, int k) => gecikme[serit, k % SeritBasinaKayit];

        /// <summary>"3-1-4-2": the lanes (1-based) in order of arrival.</summary>
        public string SiraYazisi()
        {
            var s = new string[GelisSirasi.Length];
            for (int i = 0; i < s.Length; i++) s[i] = (GelisSirasi[i] + 1).ToString();
            return string.Join("-", s);
        }

        /// <summary>A fresh five-digit seed, different from <paramref name="onceki"/>.</summary>
        public static int YeniTohum(int onceki)
        {
            var r = new System.Random(System.Guid.NewGuid().GetHashCode());
            int t;
            do t = r.Next(10000, 100000); while (t == onceki);
            return t;
        }
    }
}
