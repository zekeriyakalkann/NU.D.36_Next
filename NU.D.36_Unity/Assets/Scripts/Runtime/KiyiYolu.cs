using System.Collections.Generic;
using UnityEngine;
using H = NU36.KartalGecidiHaritasi;

namespace NU36
{
    /// <summary>
    /// Lab 10: the way of a landed tank to the assembly area. A* over a 4 m grid of the beach and the plain behind it: the sea,
    /// the woods and steep ground are closed, and so is everything nearer than <see cref="Pay"/> to a <see cref="YolEngeli"/>.
    /// The grid path is then straightened: corners are dropped while the straight line between two points stays clear.
    /// </summary>
    public static class KiyiYolu
    {
        public const float Hucre = 4f, X0 = 1050f, X1 = 1474f, Z0 = -700f, Z1 = 700f;
        /// <summary>Clearance between the tank's centre and an obstacle's edge (the tank is about 4 m wide).</summary>
        public const float Pay = 4.5f;
        /// <summary>Steepest ground (rise / run) and how far inland a tank drives (woods start behind it).</summary>
        const float EnCokEgim = 0.45f, EnIceri = 310f, SuPayi = 2f;

        static readonly int Nx = Mathf.RoundToInt((X1 - X0) / Hucre), Nz = Mathf.RoundToInt((Z1 - Z0) / Hucre);
        static bool[] arazi, kapali;
        static int surum = -1;

        static float X(int i) => X0 + (i + 0.5f) * Hucre;
        static float Z(int j) => Z0 + (j + 0.5f) * Hucre;

        /// <summary>Evaluates the ground once (about 37 000 cells); call it while the level loads.</summary>
        public static void Hazirla()
        {
            if (arazi != null) return;
            var h = new float[Nx + 1, Nz + 1];
            for (int i = 0; i <= Nx; i++)
                for (int j = 0; j <= Nz; j++)
                    h[i, j] = H.Yukseklik(X0 + i * Hucre, Z0 + j * Hucre);
            arazi = new bool[Nx * Nz];
            for (int i = 0; i < Nx; i++)
                for (int j = 0; j < Nz; j++)
                {
                    float ds = H.DenizUzakligi(X(i), Z(j));
                    float egim = Mathf.Max(Mathf.Abs(h[i + 1, j] - h[i, j]), Mathf.Abs(h[i, j + 1] - h[i, j])) / Hucre;
                    arazi[j * Nx + i] = ds > -SuPayi || ds < -EnIceri || egim > EnCokEgim;
                }
        }

        static void Guncelle()
        {
            Hazirla();
            if (surum == YolEngeli.Surum) return;
            surum = YolEngeli.Surum;
            kapali = (bool[])arazi.Clone();
            foreach (YolEngeli e in YolEngeli.Hepsi)
            {
                YolEngeli.Iz iz = e.Al();
                for (int j = 0; j < Nz; j++)
                {
                    // Only the rows near the obstacle (60 m covers the longest one, a ship).
                    if (Mathf.Abs(Z(j) - iz.Z) > 60f) continue;
                    for (int i = 0; i < Nx; i++)
                        if (Mathf.Abs(X(i) - iz.X) <= 60f && iz.Uzaklik(X(i), Z(j)) < Pay)
                            kapali[j * Nx + i] = true;
                }
            }
        }

        static int HucreBul(float x, float z) =>
            Mathf.Clamp((int)((z - Z0) / Hucre), 0, Nz - 1) * Nx + Mathf.Clamp((int)((x - X0) / Hucre), 0, Nx - 1);

        static int EnYakinAcik(float x, float z)
        {
            int c = HucreBul(x, z);
            if (!kapali[c]) return c;
            int ci = c % Nx, cj = c / Nx, enIyi = -1;
            float enIyiD = float.MaxValue;
            for (int r = 1; r <= 12 && enIyi < 0; r++)
                for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(Nz - 1, cj + r); j++)
                    for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(Nx - 1, ci + r); i++)
                    {
                        if (kapali[j * Nx + i]) continue;
                        float d = (X(i) - x) * (X(i) - x) + (Z(j) - z) * (Z(j) - z);
                        if (d < enIyiD) { enIyiD = d; enIyi = j * Nx + i; }
                    }
            return enIyi;
        }

        /// <summary>Distance to the edge of the nearest obstacle.</summary>
        public static float EngelUzakligi(float x, float z)
        {
            float d = float.MaxValue;
            foreach (YolEngeli e in YolEngeli.Hepsi) d = Mathf.Min(d, e.Uzaklik(x, z));
            return d;
        }

        static readonly List<YolEngeli.Iz> izler = new List<YolEngeli.Iz>(), yakin = new List<YolEngeli.Iz>();

        static void IzleriAl()
        {
            izler.Clear();
            foreach (YolEngeli e in YolEngeli.Hepsi) izler.Add(e.Al());
        }

        /// <summary>True when a tank can drive straight from a to b.</summary>
        public static bool DuzYolAcik(Vector3 a, Vector3 b)
        {
            Hazirla();
            IzleriAl();
            return DuzAcik(a, b);
        }

        /// <summary>The check itself, against the obstacles read by <see cref="IzleriAl"/>. Lab 12: the profile of the crowded
        /// beach showed 170 ms in one frame here, because every 1.5 m asked every obstacle in the scene; now only those
        /// near the line are asked. The answer is the same.</summary>
        static bool DuzAcik(Vector3 a, Vector3 b)
        {
            float ux = b.x - a.x, uz = b.z - a.z, kare = ux * ux + uz * uz;
            yakin.Clear();
            foreach (YolEngeli.Iz e in izler)
            {
                float t = kare > 1e-6f ? Mathf.Clamp01(((e.X - a.x) * ux + (e.Z - a.z) * uz) / kare) : 0f;
                float dx = a.x + t * ux - e.X, dz = a.z + t * uz - e.Z, r = e.Yaricap + e.Yarim + Pay + 0.1f;
                if (dx * dx + dz * dz <= r * r) yakin.Add(e);
            }
            float boy = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(boy / 1.5f));
            for (int k = 0; k <= n; k++)
            {
                float x = Mathf.Lerp(a.x, b.x, (float)k / n), z = Mathf.Lerp(a.z, b.z, (float)k / n);
                if (arazi[HucreBul(x, z)]) return false;
                foreach (YolEngeli.Iz e in yakin)
                    if (e.Uzaklik(x, z) < Pay) return false;
            }
            return true;
        }

        /// <summary>Way points from <paramref name="bas"/> (not included) to <paramref name="son"/>, or null when there is none.</summary>
        public static List<Vector3> Bul(Vector3 bas, Vector3 son)
        {
            Guncelle();
            IzleriAl();
            int a = EnYakinAcik(bas.x, bas.z), b = EnYakinAcik(son.x, son.z);
            if (a < 0 || b < 0) return null;

            int n = Nx * Nz;
            var g = new float[n];
            var once = new int[n];
            var bitti = new bool[n];
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; once[i] = -1; }
            float Tahmin(int c)
            {
                float dx = Mathf.Abs(c % Nx - b % Nx), dz = Mathf.Abs(c / Nx - b / Nx);
                return Mathf.Max(dx, dz) + 0.41421f * Mathf.Min(dx, dz);
            }
            var acik = new Yigin();
            g[a] = 0f;
            acik.Ekle(a, Tahmin(a));
            while (acik.Sayi > 0)
            {
                int c = acik.Al();
                if (c == b) break;
                if (bitti[c]) continue;
                bitti[c] = true;
                int ci = c % Nx, cj = c / Nx;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int i = ci + di, j = cj + dj;
                        if ((di == 0 && dj == 0) || i < 0 || j < 0 || i >= Nx || j >= Nz) continue;
                        int q = j * Nx + i;
                        if (kapali[q] || bitti[q]) continue;
                        // No squeezing diagonally past a closed corner.
                        if (di != 0 && dj != 0 && (kapali[cj * Nx + i] || kapali[j * Nx + ci])) continue;
                        float yeni = g[c] + (di != 0 && dj != 0 ? 1.41421f : 1f);
                        if (yeni >= g[q]) continue;
                        g[q] = yeni;
                        once[q] = c;
                        acik.Ekle(q, yeni + Tahmin(q));
                    }
            }
            if (a != b && once[b] < 0) return null;

            var ham = new List<Vector3>();
            for (int c = b; c >= 0; c = once[c]) ham.Add(new Vector3(X(c % Nx), 0f, Z(c / Nx)));
            ham.Reverse();
            // The exact end point, unless an obstacle stands on it.
            if (EngelUzakligi(son.x, son.z) > 2.5f) ham.Add(new Vector3(son.x, 0f, son.z));

            // Straighten: from each point on to the farthest one that can be reached in a straight line.
            var yol = new List<Vector3>();
            Vector3 p = bas;
            int k = 0;
            while (k < ham.Count)
            {
                int uzak = k;
                for (int m = ham.Count - 1; m > k; m--)
                    if (DuzAcik(p, ham[m])) { uzak = m; break; }
                p = ham[uzak];
                yol.Add(p);
                k = uzak + 1;
            }
            return yol;
        }

        /// <summary>Binary heap of cells, smallest key first.</summary>
        sealed class Yigin
        {
            readonly List<(float k, int c)> d = new List<(float, int)>();
            public int Sayi => d.Count;

            public void Ekle(int c, float k)
            {
                d.Add((k, c));
                int i = d.Count - 1;
                while (i > 0 && d[(i - 1) / 2].k > d[i].k)
                {
                    (d[i], d[(i - 1) / 2]) = (d[(i - 1) / 2], d[i]);
                    i = (i - 1) / 2;
                }
            }

            public int Al()
            {
                int c = d[0].c;
                d[0] = d[d.Count - 1];
                d.RemoveAt(d.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, kucuk = i;
                    if (l < d.Count && d[l].k < d[kucuk].k) kucuk = l;
                    if (l + 1 < d.Count && d[l + 1].k < d[kucuk].k) kucuk = l + 1;
                    if (kucuk == i) break;
                    (d[i], d[kucuk]) = (d[kucuk], d[i]);
                    i = kucuk;
                }
                return c;
            }
        }
    }
}
