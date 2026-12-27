using System;
using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Tells the scenery system which land this scene has (Hafta 4 to 12). Runs before anything asks for a height; when the
    /// scene is left, the land goes with it.
    /// </summary>
    [DefaultExecutionOrder(-250)]
    public class ManzaraYeri : MonoBehaviour
    {
        public enum Tur { Kir, KursunDaglari, KartalGecidi, GeceGorevi }

        [SerializeField] Tur tur;
        [Tooltip("Kir: shift of the river's course.")]
        [SerializeField] Vector2 nehirYeri = new Vector2(1330f, -640f);
        [Tooltip("Kir: x, z, radius (m) where the ground is exactly the one the objects were placed on.")]
        [SerializeField] Vector3[] sakin = Array.Empty<Vector3>();
        [Tooltip("x, z, radius (m) without trees and bushes.")]
        [SerializeField] Vector3[] acik = Array.Empty<Vector3>();
        [SerializeField] Tepe[] tepeler = Array.Empty<Tepe>();
        [Tooltip("Bölüm 4 and 5: the Unity Terrain; it keeps its collider and is no longer drawn.")]
        [SerializeField] Terrain arazi;
        [SerializeField] GeceArazisi gece;

        ManzaraHaritasi harita;

        public Tur Turu { get => tur; set => tur = value; }
        public Vector2 NehirYeri { get => nehirYeri; set => nehirYeri = value; }
        public Vector3[] Sakin { get => sakin; set => sakin = value; }
        public Vector3[] Acik { get => acik; set => acik = value; }
        public Tepe[] Tepeler { get => tepeler; set => tepeler = value; }
        public Terrain Arazi { get => arazi; set => arazi = value; }
        public GeceArazisi Gece { get => gece; set => gece = value; }

        void OnEnable() => ManzaraUretici.Harita = harita ??= Kur();

        void OnDisable()
        {
            if (ManzaraUretici.Harita == harita)
                ManzaraUretici.Harita = null;
        }

        /// <summary>Builds the land of this scene (public for tests and the scene builder).</summary>
        public ManzaraHaritasi Kur()
        {
            switch (tur)
            {
                case Tur.KursunDaglari:
                case Tur.KartalGecidi:
                    return AraziHaritasi();
                case Tur.GeceGorevi:
                    return GeceninHaritasi();
                default:
                    return new KirHaritasi(nehirYeri, sakin, acik, Array.ConvertAll(tepeler, t => t.Bicim));
            }
        }

        ManzaraHaritasi AraziHaritasi()
        {
            TerrainData veri = arazi.terrainData;
            int n = veri.heightmapResolution;
            float[,] o = veri.GetHeights(0, 0, n, n);
            var h = new float[n * n];
            Vector3 kose = arazi.transform.position;
            float boy = veri.size.y;
            for (int j = 0, k = 0; j < n; j++)
                for (int i = 0; i < n; i++, k++)
                    h[k] = kose.y + o[j, i] * boy;
            float hucre = veri.size.x / (n - 1);
            byte[] bosluk = Bos(n);
            if (tur == Tur.KursunDaglari)
            {
                RayEgrisi e = KursunDaglariHaritasi.Egri;
                for (float s = 0f; s <= e.Uzunluk; s += 6f)
                {
                    Vector3 p = e.Nokta(s);
                    Ac(bosluk, n, kose, hucre, p.x, p.z, 12f);
                }
                Serit(bosluk, n, kose, hucre, KursunDaglariHaritasi.PistBasi, KursunDaglariHaritasi.PistSonu, 95f);
                AciklariIsle(bosluk, n, kose, hucre);
                return new KafesHaritasi(h, n, kose.x, kose.z, hucre, KursunDaglariHaritasi.SuSeviyesi, 720f, 560f, 1150f, HatUzakligi(KursunDaglariHaritasi.NehirHatti), bosluk, 0.05f);
            }
            for (int j = 0, k = 0; j < n; j++)
                for (int i = 0; i < n; i++, k++)
                {
                    float x = kose.x + i * hucre, z = kose.z + j * hucre, ds = KartalGecidiHaritasi.DenizUzakligi(x, z);
                    float a = -ds - KartalGecidiHaritasi.KumsalGenisligi + 30f;                      // beach and sea
                    if (Mathf.Abs(z) < 660f && ds > -330f) a = Mathf.Min(a, 0f);                       // the landing and its assembly area
                    bosluk[k] = (byte)Mathf.Clamp(Mathf.Min(bosluk[k], a), 0f, 255f);
                }
            RayEgrisi g = KartalGecidiHaritasi.Gecit;
            for (float s = 0f; s <= g.Uzunluk; s += 12f)
            {
                Vector3 p = g.Nokta(s);
                Ac(bosluk, n, kose, hucre, p.x, p.z, 26f);
            }
            AciklariIsle(bosluk, n, kose, hucre);
            return new KafesHaritasi(h, n, kose.x, kose.z, hucre, KartalGecidiHaritasi.DenizSeviyesi, 780f, 620f, 1200f,
                (x, z) => Mathf.Max(0f, -KartalGecidiHaritasi.DenizUzakligi(x, z)), bosluk, 0.05f);
        }

        ManzaraHaritasi GeceninHaritasi()
        {
            float adim = gece.HucreBoyutu;
            int hucre = Mathf.RoundToInt(GeceHaritasi.Boyut / adim), m = hucre + 3, n = hucre + 1;
            float[] dolu = GeceArazisi.YukseklikIzgarasi(hucre, adim);
            var h = new float[n * n];
            for (int j = 0; j < n; j++)
                Array.Copy(dolu, (j + 1) * m + 1, h, j * n, n);
            var kose = new Vector3(-GeceHaritasi.YarimBoyut, 0f, -GeceHaritasi.YarimBoyut);
            byte[] bosluk = Bos(n);
            GeceHaritasi.YolUzakligi(0f, 0f); // builds its cache before the parallel rows
            System.Threading.Tasks.Parallel.For(0, n, j =>
            {
                for (int i = 0; i < n; i++)
                {
                    float x = kose.x + i * adim, z = kose.z + j * adim;
                    float a = 40f + Mathf.Min(GeceHaritasi.YolUzakligi(x, z) - 4f, GeceHaritasi.NehirUzakligi(x, z) - 52f);
                    a = Mathf.Min(a, GeceHaritasi.KoyUzakligi(x, z) - 110f, GeceHaritasi.MevziUzakligi(x, z) + 10f);
                    if (GeceHaritasi.PistMaskesi(x, z) > 0.01f) a = 0f;
                    if (a > 41f && GeceHaritasi.Tarla(x, z) > 0.3f) a = 41f; // crops: no trees or bushes
                    bosluk[j * n + i] = (byte)Mathf.Clamp(a, 0f, 255f);
                }
            });
            AciklariIsle(bosluk, n, kose, adim);
            return new KafesHaritasi(h, n, kose.x, kose.z, adim, GeceHaritasi.SuSeviyesi, 430f, 260f, 640f, GeceHaritasi.NehirUzakligi, bosluk, 0.02f, ManzaraHaritasi.Kosegen.Kisa);
        }

        // ---- room for plants ----------------------------------------------------------------

        static byte[] Bos(int n)
        {
            var b = new byte[n * n];
            for (int i = 0; i < b.Length; i++) b[i] = 255;
            return b;
        }

        void AciklariIsle(byte[] b, int n, Vector3 kose, float hucre)
        {
            foreach (Vector3 a in acik)
                Ac(b, n, kose, hucre, a.x, a.y, a.z);
        }

        static void Serit(byte[] b, int n, Vector3 kose, float hucre, Vector3 bas, Vector3 son, float yaricap)
        {
            int adet = Mathf.CeilToInt(Vector3.Distance(bas, son) / 30f);
            for (int i = 0; i <= adet; i++)
            {
                Vector3 p = Vector3.Lerp(bas, son, i / (float)adet);
                Ac(b, n, kose, hucre, p.x, p.z, yaricap);
            }
        }

        /// <summary>A clearing: nothing within the radius, bushes from its edge, trees a little further out.</summary>
        static void Ac(byte[] b, int n, Vector3 kose, float hucre, float x, float z, float yaricap)
        {
            const float Etki = 60f;
            int r = Mathf.CeilToInt((yaricap + Etki) / hucre), ci = Mathf.RoundToInt((x - kose.x) / hucre), cj = Mathf.RoundToInt((z - kose.z) / hucre);
            for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(n - 1, cj + r); j++)
                for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(n - 1, ci + r); i++)
                {
                    float dx = kose.x + i * hucre - x, dz = kose.z + j * hucre - z;
                    float a = 46f + Mathf.Sqrt(dx * dx + dz * dz) - yaricap;
                    int k = j * n + i;
                    if (a < b[k]) b[k] = (byte)Mathf.Max(0f, a);
                }
        }

        static Func<float, float, float> HatUzakligi(Vector2[] hat) => (x, z) =>
        {
            float en = float.MaxValue;
            for (int i = 0; i < hat.Length - 1; i++)
            {
                float ax = hat[i].x, az = hat[i].y, bx = hat[i + 1].x - ax, bz = hat[i + 1].y - az;
                float t = Mathf.Clamp01(((x - ax) * bx + (z - az) * bz) / (bx * bx + bz * bz));
                float dx = x - ax - bx * t, dz = z - az - bz * t;
                en = Mathf.Min(en, dx * dx + dz * dz);
            }
            return Mathf.Sqrt(en);
        };
    }
}
