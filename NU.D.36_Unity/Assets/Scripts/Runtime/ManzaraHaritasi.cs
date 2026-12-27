using UnityEngine;

namespace NU36
{
    /// <summary>
    /// The land of one level for the scenery system (terrain meshes, far rings, plants, water): the later weeks keep their
    /// own map, so what is drawn lies where the wheels, bombs and rays already meet the ground. While
    /// <see cref="ManzaraUretici.Harita"/> is null the open country of Hafta 2 and 3 is used. Pure functions of the world
    /// position, called from worker threads.
    /// </summary>
    public abstract class ManzaraHaritasi
    {
        /// <summary>Water surface (m).</summary>
        public virtual float Su => ManzaraUretici.SuSeviyesi;
        /// <summary>No trees above this height (m).</summary>
        public virtual float AgacSiniri => ManzaraUretici.AgacSiniri;
        /// <summary>True if this map is also the ground that the aircraft touches where no collider exists.</summary>
        public virtual bool Temas => false;

        /// <param name="nehir">Distance to the water's middle line (m).</param>
        /// <param name="dag">How far the point lies in the mountains (m): bare rock from about 110 up.</param>
        public abstract float Yukseklik(float x, float z, out float nehir, out float dag);

        /// <summary>How the drawn squares are split into triangles. It must be the way of the ground collider, or the two part by
        /// metres at the foot of a cliff.</summary>
        public enum Kosegen { Dama, Tek, Kisa }
        /// <summary>Dama: alternating (SonsuzArazi's own colliders); Tek: always from the low x/z corner (Unity Terrain);
        /// Kisa: the diagonal with the smaller difference of height (GeceArazisi).</summary>
        public virtual Kosegen Bolme => Kosegen.Dama;

        /// <summary>Tree cover 0..1.</summary>
        public virtual float Orman(float x, float z, float yukseklik, float yuzeyY, float nehir) =>
            ManzaraUretici.OrmanGurultusu(x, z, yukseklik, yuzeyY, nehir, AgacSiniri) * ManzaraUretici.Yumusak(66f, 100f, Aciklik(x, z));

        /// <summary>Room for plants: below 46 nothing grows, bushes from 46, single trees from 70, forest from about 90.</summary>
        public virtual float Aciklik(float x, float z) => 1e4f;

        /// <summary>No grass blades here (runways, rail bed, sand).</summary>
        public virtual bool Otsuz(float x, float z) => Aciklik(x, z) < 40f;
    }

    /// <summary>
    /// Hafta 4 and 5: the open country with this level's own river and hills. Round the objects of the mission the ground is
    /// exactly the Lab 3 function they were placed on.
    /// </summary>
    public sealed class KirHaritasi : ManzaraHaritasi
    {
        readonly Vector2 nehirYeri;
        readonly Vector3[] sakin, acik;   // x, z, radius
        readonly TepeBicimi[] tepeler;

        /// <summary>Shape of a <see cref="Tepe"/>, readable from worker threads.</summary>
        public readonly struct TepeBicimi
        {
            public readonly Vector2 Yer;
            public readonly float Yukseklik, Yaricap, Duzensizlik;
            public readonly int Tohum, Halka, Dilim;
            public TepeBicimi(Vector2 yer, float yukseklik, float yaricap, float duzensizlik, int tohum, int halka, int dilim)
            { Yer = yer; Yukseklik = yukseklik; Yaricap = yaricap; Duzensizlik = duzensizlik; Tohum = tohum; Halka = halka; Dilim = dilim; }

            /// <summary>What the hill adds at a world position: the profile of the collider mesh with its unevenness.</summary>
            public float Katki(float wx, float wz)
            {
                float x = wx - Yer.x, z = wz - Yer.y, r = Mathf.Sqrt(x * x + z * z);
                if (r > Yaricap * 1.45f) return 0f;
                float aci = Mathf.Atan2(z, x);
                float u = r / (Yaricap * (1f + Duzensizlik * (0.6f * Mathf.Sin(3f * aci + Tohum * 1.7f) + 0.4f * Mathf.Sin(5f * aci + Tohum * 0.9f))));
                if (u >= 1f) return 0f;
                float v = 1f - u * u, i = u * Halka, j = Mathf.Repeat(aci / (2f * Mathf.PI), 1f) * Dilim;
                int i0 = (int)i, j0 = (int)j % Dilim, j1 = (j0 + 1) % Dilim;
                float fi = i - i0, fj = j - (int)j;
                float puruz = Mathf.Lerp(Mathf.Lerp(Puruz(i0, j0), Puruz(i0, j1), fj), Mathf.Lerp(Puruz(i0 + 1, j0), Puruz(i0 + 1, j1), fj), fi);
                return Yukseklik * v * v + puruz;
            }

            float Puruz(int i, int j) => i <= 0 || i >= Halka ? 0f : Yukseklik * 0.025f * Mathf.Sin(i * 2.3f + j * 1.1f + Tohum);
        }

        public KirHaritasi(Vector2 nehirYeri, Vector3[] sakin, Vector3[] acik, TepeBicimi[] tepeler)
        {
            this.nehirYeri = nehirYeri;
            this.sakin = sakin;
            this.acik = acik;
            this.tepeler = tepeler;
        }

        public override bool Temas => true;

        /// <summary>Ground without the hills (a <see cref="Tepe"/> stands on it).</summary>
        public float Taban(float x, float z, out float nehir, out float dag)
        {
            float dalga = 1f;
            foreach (Vector3 s in sakin)
                dalga = Mathf.Min(dalga, ManzaraUretici.Yumusak(s.z, s.z + 160f, Uzaklik(s, x, z)));
            return ManzaraUretici.Doga(x, z, nehirYeri.x, nehirYeri.y, dalga, out nehir, out dag);
        }

        public override float Yukseklik(float x, float z, out float nehir, out float dag)
        {
            float h = Taban(x, z, out nehir, out dag);
            foreach (TepeBicimi t in tepeler)
            {
                float k = t.Katki(x, z);
                h += k;
                dag = Mathf.Max(dag, k * 0.45f);
            }
            return h;
        }

        public override float Aciklik(float x, float z)
        {
            float d = 1e4f;
            foreach (Vector3 a in acik)
                d = Mathf.Min(d, 46f + Uzaklik(a, x, z) - a.z);
            return d;
        }

        public override bool Otsuz(float x, float z) => false; // tracks and pads are cut out by ManzaraOrtami's list

        static float Uzaklik(Vector3 a, float x, float z)
        {
            float dx = x - a.x, dz = z - a.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>
    /// Hafta 7 to 12: a level whose ground is a grid of heights (the Unity Terrain of Bölüm 4 and 5, the night map of Bölüm
    /// 3). The grid points are the vertices that are drawn, so the picture and the colliders agree. Beyond the edge the last
    /// heights run on into mountains; a sea stays a sea.
    /// </summary>
    public class KafesHaritasi : ManzaraHaritasi
    {
        readonly float[] h;             // row by row, [z * n + x]
        readonly int n;
        readonly float x0, z0, hucre, su, agacSiniri, kayaAlti, ormanlik;
        readonly byte[] bosluk;         // room for plants per grid point, 0..255 m; null = everywhere
        readonly System.Func<float, float, float> nehirUzakligi;
        public readonly float UfukYuksekligi;
        readonly Kosegen bolme;
        public override Kosegen Bolme => bolme;

        public KafesHaritasi(float[] h, int n, float x0, float z0, float hucre, float su, float agacSiniri, float kayaAlti, float ufuk,
            System.Func<float, float, float> nehirUzakligi, byte[] bosluk, float ormanlik = 0f, Kosegen bolme = Kosegen.Tek)
        {
            this.bolme = bolme;
            this.h = h; this.n = n; this.x0 = x0; this.z0 = z0; this.hucre = hucre;
            this.su = su; this.agacSiniri = agacSiniri; this.kayaAlti = kayaAlti; UfukYuksekligi = ufuk;
            this.nehirUzakligi = nehirUzakligi;
            this.bosluk = bosluk;
            this.ormanlik = ormanlik;
        }

        public override float Su => su;
        public override float AgacSiniri => agacSiniri;

        public override float Yukseklik(float x, float z, out float nehir, out float dag)
        {
            float u = (x - x0) / hucre, v = (z - z0) / hucre, en = n - 1.0001f;
            float cu = Mathf.Clamp(u, 0f, en), cv = Mathf.Clamp(v, 0f, en);
            int i = (int)cu, j = (int)cv, k = j * n + i;
            float fx = cu - i, fz = cv - j;
            float y00 = h[k], y10 = h[k + 1], y01 = h[k + n], y11 = h[k + n + 1];
            bool tek = bolme == Kosegen.Tek || Mathf.Abs(y00 - y11) <= Mathf.Abs(y10 - y01);
            float y = tek ? (fz >= fx ? y00 + fz * (y01 - y00) + fx * (y11 - y01) : y00 + fx * (y10 - y00) + fz * (y11 - y10))
                : fx + fz <= 1f ? y00 + fx * (y10 - y00) + fz * (y01 - y00) : y11 + (1f - fx) * (y01 - y11) + (1f - fz) * (y10 - y11);
            float dis = Mathf.Max(Mathf.Abs(u - cu), Mathf.Abs(v - cv)) * hucre;
            if (dis > 1f && y > su)
                y = Mathf.Lerp(y, UfukYuksekligi * (0.45f + 1.1f * ManzaraUretici.Sirt(x / 3100f, z / 3100f, 6, 419u)), ManzaraUretici.Yumusak(0f, 1800f, dis));
            nehir = nehirUzakligi(x, z);
            dag = Mathf.Max(0f, y - kayaAlti);
            return y;
        }

        public override float Orman(float x, float z, float yukseklik, float yuzeyY, float nehir) =>
            Mathf.Clamp01(ManzaraUretici.OrmanGurultusu(x, z, yukseklik, yuzeyY, 1e4f, agacSiniri, ormanlik)) * ManzaraUretici.Yumusak(50f, 78f, Aciklik(x, z));

        public override float Aciklik(float x, float z)
        {
            if (bosluk == null) return 1e4f;
            int i = Mathf.Clamp(Mathf.RoundToInt((x - x0) / hucre), 0, n - 1), j = Mathf.Clamp(Mathf.RoundToInt((z - z0) / hucre), 0, n - 1);
            return bosluk[j * n + i];
        }
    }
}
