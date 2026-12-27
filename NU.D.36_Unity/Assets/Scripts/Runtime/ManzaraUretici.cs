using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Scenery of Hafta 2 and 3 (visual only), and the tile meshes of every level with a <see cref="ManzaraHaritasi"/>: the Lab 3 height function (<see cref="AraziUretici"/>, unchanged, because
    /// later weeks land on it) with eroded mountain ridges, high ranges on the horizon and a river valley added on top.
    /// Pure functions of the world position, safe to call from worker threads. Also builds the smooth, indexed tile meshes;
    /// the vertex colour carries what the terrain shader needs: r = forest, g = distance to the river, b = large patches,
    /// a = height of the mountain part.
    /// </summary>
    public static class ManzaraUretici
    {
        /// <summary>Water surface of the river and the lakes. The start plain lies at −1 m, two metres above it.</summary>
        public const float SuSeviyesi = -3.2f;
        const float YatakSeviyesi = -9f, OvaSeviyesi = -1.6f;

        // The river is the zero line of a slow noise; the offset puts it across the view of the Rota02 camera and keeps it
        // away from the start plain (ManzaraTests checks both).
        const float NehirX = 1330f, NehirZ = -640f, NehirOlcegi = 2300f;

        /// <summary>Tree line: no trees above this height.</summary>
        public const float AgacSiniri = 190f;

        /// <summary>Land of the running level; null = the open country of Hafta 2 and 3. Set by <see cref="ManzaraYeri"/>.</summary>
        public static ManzaraHaritasi Harita { get; set; }

        /// <summary>Water surface of the running level.</summary>
        public static float Su => Harita?.Su ?? SuSeviyesi;

        internal static float Yumusak(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Approximate distance to the middle of the river in metres.</summary>
        public static float NehirUzakligi(float x, float z) => NehirUzakligi(x, z, NehirX, NehirZ);

        static float NehirUzakligi(float x, float z, float ox, float oz)
        {
            const float e = 24f;
            float n = NehirGurultusu(x + ox, z + oz);
            float dx = NehirGurultusu(x + ox + e, z + oz) - n, dz = NehirGurultusu(x + ox, z + oz + e) - n;
            float egim = Mathf.Sqrt(dx * dx + dz * dz) / e;
            return Mathf.Abs(n) / Mathf.Max(egim, 0.00022f); // the floor keeps saddle points from becoming huge lakes
        }

        static float NehirGurultusu(float x, float z) =>
            AraziUretici.Fbm(x / NehirOlcegi, z / NehirOlcegi, 2, 137u);

        /// <summary>Ridged multifractal, 0..1, sharp crests and wide valleys.</summary>
        internal static float Sirt(float x, float z, int oktav, uint tohum)
        {
            float toplam = 0f, genlik = 0.5f, agirlik = 1f, norm = 0f;
            for (int i = 0; i < oktav; i++)
            {
                float n = 1f - Mathf.Abs(AraziUretici.Fbm(x, z, 1, tohum + (uint)i * 31u)) * 1.5f;
                n = Mathf.Max(0f, n);
                n *= n * agirlik;
                agirlik = Mathf.Clamp01(n * 1.8f);
                toplam += n * genlik;
                norm += genlik;
                x = x * 2.07f + 11.7f;
                z = z * 2.07f - 5.3f;
                genlik *= 0.52f;
            }
            return toplam / norm;
        }

        /// <summary>Terrain height at a world position.</summary>
        public static float Yukseklik(float x, float z) => Yukseklik(x, z, out _, out _);

        /// <param name="nehir">Distance to the river (m).</param>
        /// <param name="dag">Height that the mountains add (m), 0 in the plain.</param>
        public static float Yukseklik(float x, float z, out float nehir, out float dag)
        {
            ManzaraHaritasi harita = Harita;
            return harita != null ? harita.Yukseklik(x, z, out nehir, out dag) : Doga(x, z, NehirX, NehirZ, 1f, out nehir, out dag);
        }

        /// <summary>Height of the drawn terrain mesh (cells of <paramref name="hucre"/> m with alternating diagonals).</summary>
        public static float YuzeyYuksekligi(float x, float z, float hucre = 8f)
        {
            if (Harita is KafesHaritasi k) return k.Yukseklik(x, z, out _, out _);   // already that of the triangles
            float gx = x / hucre, gz = z / hucre;
            int i = Mathf.FloorToInt(gx), j = Mathf.FloorToInt(gz);
            float fx = gx - i, fz = gz - j;
            float y00 = Yukseklik(i * hucre, j * hucre), y10 = Yukseklik((i + 1) * hucre, j * hucre);
            float y01 = Yukseklik(i * hucre, (j + 1) * hucre), y11 = Yukseklik((i + 1) * hucre, (j + 1) * hucre);
            if (((i + j) & 1) == 0)
                return fz >= fx ? y00 + fz * (y01 - y00) + fx * (y11 - y01) : y00 + fx * (y10 - y00) + fz * (y11 - y10);
            return fx + fz <= 1f ? y00 + fx * (y10 - y00) + fz * (y01 - y00) : y11 + (1f - fx) * (y01 - y11) + (1f - fz) * (y10 - y11);
        }

        /// <summary>The open country. <paramref name="dalga"/> 0 = no swells: the ground is the Lab 3 function (plus river and mountains).</summary>
        internal static float Doga(float x, float z, float nehirX, float nehirZ, float dalga, out float nehir, out float dag)
        {
            float taban = AraziUretici.Yukseklik(x, z);
            float r = Mathf.Sqrt(x * x + z * z);
            if (taban < -1.5f) taban = -1.5f + (taban + 1.5f) * 0.2f;  // hollows stay above the water: only the river is wet

            // Mountains of the Lab 3 function: cut their smooth sides into ridges and gullies.
            float pay = Yumusak(26f, 150f, taban);
            if (pay > 0f)
            {
                taban = 26f + (taban - 26f) * 0.66f; // the later weeks fly round pillars; as scenery gentler slopes look natural
                float bukX = AraziUretici.Fbm(x / 420f, z / 420f, 2, 301u) * 90f, bukZ = AraziUretici.Fbm(x / 420f, z / 420f, 2, 317u) * 90f;
                taban += pay * (Sirt((x + bukX) / 560f, (z + bukZ) / 560f, 6, 331u) - 0.36f) * 165f;
                taban += pay * (Sirt((x + bukZ) / 175f, (z - bukX) / 175f, 3, 353u) - 0.34f) * 46f; // gullies
            }

            // High ranges far from the start: the skyline.
            float uzak = Yumusak(2600f, 6500f, r);
            if (uzak > 0f)
            {
                float kutle = Yumusak(-0.18f, 0.32f, AraziUretici.Fbm(x / 5200f + 3.7f, z / 5200f - 1.9f, 2, 401u));
                float wx = AraziUretici.Fbm(x / 1500f, z / 1500f, 2, 433u) * 260f, wz = AraziUretici.Fbm(x / 1500f, z / 1500f, 2, 439u) * 260f;
                float s = Sirt((x + wx) / 3700f, (z + wz) / 3700f, 7, 419u);
                if (s > 0.55f) s = 0.55f + (s - 0.55f) * 0.4f; // broad summits instead of needles
                taban += uzak * kutle * (90f + 1050f * Mathf.Pow(s, 1.35f));
            }
            dag = Mathf.Max(0f, taban - 26f);

            // Low swells that a 16 m grid could not show; none on the level start plain.
            taban += AraziUretici.Fbm(x / 62f, z / 62f, 2, 211u) * 1.5f * dalga * Yumusak(45f, 260f, r);

            // River: bed, flood plain, then a valley that rises to the surrounding land.
            nehir = NehirUzakligi(x, z, nehirX, nehirZ);
            float vadi = 210f + Mathf.Min(420f, dag * 1.6f);
            if (nehir < vadi)
            {
                float yukari = Yumusak(34f, vadi, nehir);
                float ova = OvaSeviyesi + 0.012f * nehir;
                float h = Mathf.Lerp(Mathf.Min(ova, taban), taban, yukari);
                taban = Mathf.Lerp(YatakSeviyesi, h, Yumusak(9f, 40f, nehir));
            }
            return taban;
        }

        /// <summary>Tree cover 0..1 from slow noise; the terrain shader paints the forest floor and, far away, the forest itself.</summary>
        public static float Orman(float x, float z, float yukseklik, float yuzeyY, float nehir)
        {
            ManzaraHaritasi harita = Harita;
            return harita != null ? harita.Orman(x, z, yukseklik, yuzeyY, nehir) : OrmanGurultusu(x, z, yukseklik, yuzeyY, nehir, AgacSiniri, 0f, true);
        }

        internal static float OrmanGurultusu(float x, float z, float yukseklik, float yuzeyY, float nehir, float agacSiniri, float pay = 0f, bool mevzi = false)
        {
            float buyuk = AraziUretici.Fbm(x / 640f - 7.7f, z / 640f + 2.3f, 2, 503u);
            float kucuk = AraziUretici.Fbm(x / 120f, z / 120f, 2, 521u);
            float o = Yumusak(-0.06f, 0.20f, pay + buyuk + kucuk * 0.32f + Mathf.Min(0.16f, Mathf.Max(0f, yukseklik - 18f) * 0.0022f));
            o *= 1f - Yumusak(agacSiniri - 70f, agacSiniri + 25f, yukseklik + kucuk * 45f);
            o *= Yumusak(0.66f, 0.80f, yuzeyY);
            o *= Yumusak(46f, 74f, nehir + kucuk * 22f);
            if (!mevzi) return o;
            float r = Mathf.Sqrt(x * x + z * z);
            return o * Yumusak(88f, 128f, r + kucuk * 26f); // the emplacement stands in a clearing
        }

        /// <summary>Large meadow patches, 0..1.</summary>
        public static float Yama(float x, float z) => Mathf.Clamp01(AraziUretici.Fbm(x / 210f + 5.5f, z / 210f - 3.1f, 3, 91u) * 0.9f + 0.5f);

        // ---- tile meshes ------------------------------------------------------------------

        public static int KoseSayisi(int hucre) => (hucre + 1) * (hucre + 1);

        /// <summary>Buffers of one tile; every worker thread needs its own.</summary>
        public sealed class Karo
        {
            public readonly int Hucre;
            public readonly Vector3[] Koseler, Normaller;
            public readonly Color32[] Renkler;
            public float EnAlcak, EnYuksek;
            readonly float[] yukseklik, nehir, dag;

            public Karo(int hucre)
            {
                Hucre = hucre;
                int n = KoseSayisi(hucre), k = (hucre + 3) * (hucre + 3);
                Koseler = new Vector3[n];
                Normaller = new Vector3[n];
                Renkler = new Color32[n];
                yukseklik = new float[k];
                nehir = new float[k];
                dag = new float[k];
            }

            /// <summary>Fills the buffers with tile (cx, cz); positions relative to the tile's corner. Neighbours sample the
            /// same world positions, one cell beyond the edge included, so heights and normals match at the seam.</summary>
            public void Uret(int cx, int cz, float boyut)
            {
                int h = Hucre, g = h + 3;
                float adim = boyut / h;
                for (int j = 0; j < g; j++)
                    for (int i = 0; i < g; i++)
                    {
                        int k = j * g + i;
                        yukseklik[k] = Yukseklik((cx * h + i - 1) * adim, (cz * h + j - 1) * adim, out nehir[k], out dag[k]);
                    }

                EnAlcak = float.MaxValue;
                EnYuksek = float.MinValue;
                for (int j = 0; j <= h; j++)
                    for (int i = 0; i <= h; i++)
                    {
                        int k = (j + 1) * g + i + 1, v = j * (h + 1) + i;
                        float y = yukseklik[k];
                        var n = new Vector3(yukseklik[k - 1] - yukseklik[k + 1], 2f * adim, yukseklik[k - g] - yukseklik[k + g]).normalized;
                        float wx = (cx * h + i) * adim, wz = (cz * h + j) * adim;
                        Koseler[v] = new Vector3(i * adim, y, j * adim);
                        Normaller[v] = n;
                        Renkler[v] = new Color32(
                            Bayt(Orman(wx, wz, y, n.y, nehir[k])), Bayt(nehir[k] / 255f), Bayt(Yama(wx, wz)), Bayt(dag[k] / 400f));
                        EnAlcak = Mathf.Min(EnAlcak, y);
                        EnYuksek = Mathf.Max(EnYuksek, y);
                    }
            }

            /// <summary>Triangles of this tile alone, each square split along the diagonal with the smaller difference of height.</summary>
            public int[] KisaIndeksler(int hucre)
            {
                var d = new int[hucre * hucre * 6];
                int n = hucre + 1, k = 0;
                for (int j = 0; j < hucre; j++)
                    for (int i = 0; i < hucre; i++)
                    {
                        int a = j * n + i, b = a + 1, c = a + n, e = c + 1;
                        if (Mathf.Abs(Koseler[a].y - Koseler[e].y) <= Mathf.Abs(Koseler[b].y - Koseler[c].y)) { d[k++] = a; d[k++] = c; d[k++] = e; d[k++] = a; d[k++] = e; d[k++] = b; }
                        else { d[k++] = a; d[k++] = c; d[k++] = b; d[k++] = b; d[k++] = c; d[k++] = e; }
                    }
                return d;
            }

            static byte Bayt(float x) => (byte)(Mathf.Clamp01(x) * 255f + 0.5f);

            /// <summary>Copies the buffers into <paramref name="mesh"/> (which keeps its index buffer once it has one).</summary>
            public void MesheYaz(Mesh mesh, int[] indeksler, float boyut, bool indeksYenile = false)
            {
                bool ilk = mesh.vertexCount != Koseler.Length;
                mesh.SetVertices(Koseler);
                mesh.SetNormals(Normaller);
                mesh.SetColors(Renkler);
                if (ilk || indeksYenile)
                    mesh.SetIndices(indeksler, MeshTopology.Triangles, 0, false);
                mesh.bounds = new Bounds(new Vector3(boyut * 0.5f, (EnAlcak + EnYuksek) * 0.5f, boyut * 0.5f),
                    new Vector3(boyut, EnYuksek - EnAlcak + 1f, boyut));
            }
        }

        /// <summary>Index buffer shared by every tile with this many cells; the diagonal alternates like a checkerboard, or with
        /// <paramref name="tek"/> always starts at the corner with the lowest x and z.</summary>
        public static int[] Indeksler(int hucre, bool tek = false)
        {
            var d = new int[hucre * hucre * 6];
            int n = hucre + 1, k = 0;
            for (int j = 0; j < hucre; j++)
                for (int i = 0; i < hucre; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, e = c + 1;
                    if (tek || ((i + j) & 1) == 0) { d[k++] = a; d[k++] = c; d[k++] = e; d[k++] = a; d[k++] = e; d[k++] = b; }
                    else { d[k++] = a; d[k++] = c; d[k++] = b; d[k++] = b; d[k++] = c; d[k++] = e; }
                }
            return d;
        }
    }
}
