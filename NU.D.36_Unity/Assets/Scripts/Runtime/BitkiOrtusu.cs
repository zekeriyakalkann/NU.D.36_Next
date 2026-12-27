using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace NU36
{
    /// <summary>
    /// Forest, bushes, rocks and grass of Hafta 2 and 3: placed by a pure function of the world position (the forest of
    /// <see cref="ManzaraUretici.Orman"/>), generated in cells round the camera on worker threads. No GameObjects exist for
    /// them: the plants stay in a buffer on the graphics card, and each frame only the numbers of the visible ones are sent,
    /// so a forest of forty thousand trees costs the main thread next to nothing. Each kind has a detailed mesh nearby and a
    /// simple one far away; the shader cross-fades them.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public class BitkiOrtusu : MonoBehaviour
    {
        [Serializable]
        public class Tur
        {
            public string ad;
            public Mesh yakinMesh, uzakMesh;
            public Material yakinMalzeme, uzakMalzeme;
            [Tooltip("The detailed mesh ends here (m).")] public float yakinMesafe = 200f;
            [Tooltip("Not drawn beyond this (m).")] public float enUzak = 2000f;
            public bool golge = true;
        }

        public const int Ladin = 0, Genis = 1, Cali = 2, Kaya = 3, Ot = 4, TurSayisi = 5;

        [SerializeField] Transform hedef;
        [Tooltip("Order: spruce, broadleaf, bush, rock, grass.")]
        [SerializeField] Tur[] turler = new Tur[TurSayisi];
        [Tooltip("Cell edge of the trees (m).")]
        [SerializeField] float hucreBoyutu = 96f;
        [Tooltip("Trees are kept within this distance (m).")]
        [SerializeField] float yaricap = 2050f;
        [Tooltip("Grass is kept within this distance (m). Off on the low quality level.")]
        [SerializeField] float otYaricapi = 96f;

        const float OtHucre = 24f, AgacAraligi = 8.7f, OtAraligi = 0.92f, GecisBandi = 40f;
        const float GolgeMesafesi = 360f;     // end of the sun's shadow (ManzaraOrtami)
        const float AyrintiliGolge = 75f;     // nearer than this the detailed mesh casts the shadow, beyond it the simple one

        /// <summary>One plant as the shader reads it (NU36/ManzaraBitki).</summary>
        struct Bitki
        {
            public Vector4 yer;      // xyz position, w size
            public Vector4 donus;    // quaternion
        }

        sealed class Hucre
        {
            public Bitki[] bitkiler; // sorted by kind; null once it is on the graphics card
            public readonly int[] bas = new int[TurSayisi], say = new int[TurSayisi];
            public int yer = -1;     // place in the buffer
            public Bounds sinir;
            public bool bos;
        }

        sealed class Tabaka
        {
            public float boyut, yaricap;
            public bool ot;
            public readonly Dictionary<Vector2Int, Hucre> hucreler = new Dictionary<Vector2Int, Hucre>();
            public readonly List<Vector2Int> eksik = new List<Vector2Int>();
            public Vector2Int merkez;
            public bool kuruldu;
            public Task<Hucre>[] isler;
            public Vector2Int[] yerler;
            public GraphicsBuffer veri;
            public int hucreKapasitesi;
            public readonly Stack<int> bosYerler = new Stack<int>();
        }

        // One draw call: a kind of plant in one way of drawing, with the numbers of the plants to draw.
        sealed class Liste
        {
            public Mesh mesh;
            public Material malzeme;
            public ShadowCastingMode golge;
            public uint[] numaralar = new uint[4096];
            public int say;
            public GraphicsBuffer tampon;
            public MaterialPropertyBlock blok = new MaterialPropertyBlock();
        }

        Tabaka agaclar, otlar;
        Camera kamera;
        readonly Plane[] duzlemler = new Plane[6];
        readonly List<Vector2Int> silinecek = new List<Vector2Int>();
        Material[] golgeMalzeme; // far material without its fade, for shadows only
        Liste[] listeler;        // kind × way of drawing
        const int Yakin = 0, YakinGolgeli = 1, Uzak = 2, YalnizGolge = 3;
        static readonly int BitkilerId = Shader.PropertyToID("_Bitkiler"), GorunenId = Shader.PropertyToID("_Gorunen");

        public Transform Hedef { get => hedef; set => hedef = value; }
        public Tur[] Turler { get => turler; set => turler = value; }
        /// <summary>Plants submitted for drawing in the last frame.</summary>
        public int CizilenSayi { get; private set; }
        public int HucreSayisi => agaclar == null ? 0 : agaclar.hucreler.Count;

        void Start()
        {
            golgeMalzeme = new Material[TurSayisi];
            for (int i = 0; i < TurSayisi; i++)
                if (turler[i].uzakMalzeme != null)
                {
                    golgeMalzeme[i] = new Material(turler[i].uzakMalzeme) { name = turler[i].uzakMalzeme.name + " Golge" };
                    golgeMalzeme[i].SetVector("_Solma", new Vector4(-2f, -1f, 1e5f, 1e5f + 1f));
                }
            bool sade = ManzaraOrtami.Sade;
            agaclar = Kur(hucreBoyutu, sade ? yaricap * 0.55f : yaricap, false, 6);
            otlar = Kur(OtHucre, sade ? 0f : otYaricapi, true, 4);
            listeler = new Liste[TurSayisi * 4];
            for (int i = 0; i < listeler.Length; i++)
            {
                Tur t = turler[i / 4];
                int c = i & 3;
                listeler[i] = new Liste
                {
                    mesh = c >= Uzak ? t.uzakMesh : t.yakinMesh,
                    malzeme = c == YalnizGolge ? golgeMalzeme[i / 4] : c == Uzak ? t.uzakMalzeme : t.yakinMalzeme,
                    golge = c == YalnizGolge ? ShadowCastingMode.ShadowsOnly : c == YakinGolgeli ? ShadowCastingMode.On : ShadowCastingMode.Off,
                };
            }
            Guncelle(agaclar, true);
            Guncelle(otlar, true);
        }

        static Tabaka Kur(float boyut, float yaricap, bool ot, int isSayisi)
        {
            var t = new Tabaka { boyut = boyut, yaricap = yaricap, ot = ot, isler = new Task<Hucre>[isSayisi], yerler = new Vector2Int[isSayisi] };
            if (yaricap <= 0f)
                return t;
            int r = Mathf.CeilToInt(yaricap / boyut) + 2, n = Mathf.RoundToInt(boyut / (ot ? OtAraligi : AgacAraligi)), hucre = 0;
            for (int z = -r; z <= r; z++)
                for (int x = -r; x <= r; x++)
                    if (x * x + z * z <= (r - 0.5f) * (r - 0.5f)) // as many as Guncelle keeps
                        hucre++;
            t.hucreKapasitesi = n * n;
            hucre += isSayisi;
            for (int i = hucre - 1; i >= 0; i--)
                t.bosYerler.Push(i);
            t.veri = new GraphicsBuffer(GraphicsBuffer.Target.Structured, hucre * t.hucreKapasitesi, 32);
            return t;
        }

        /// <summary>Puts a finished cell on the graphics card.</summary>
        static void Yerlestir(Tabaka t, Vector2Int k, Hucre h)
        {
            if (!h.bos)
            {
                if (t.bosYerler.Count == 0)
                    return; // cannot happen: Kur counts the cells that Guncelle keeps
                h.yer = t.bosYerler.Pop();
                t.veri.SetData(h.bitkiler, 0, h.yer * t.hucreKapasitesi, h.bitkiler.Length);
                h.bitkiler = null;
            }
            t.hucreler[k] = h;
        }

        void OnDestroy()
        {
            agaclar?.veri?.Dispose();
            otlar?.veri?.Dispose();
            if (listeler != null)
                foreach (Liste l in listeler)
                    l.tampon?.Dispose();
            if (golgeMalzeme != null)
                foreach (Material m in golgeMalzeme)
                    Destroy(m);
        }

        void LateUpdate()
        {
            Guncelle(agaclar, false);
            Guncelle(otlar, false);
            Ciz();
        }

        Vector3 Merkez
        {
            get
            {
                if (kamera == null) kamera = Camera.main;
                return kamera != null ? kamera.transform.position : hedef != null ? hedef.position : transform.position;
            }
        }

        void Guncelle(Tabaka t, bool hepsi)
        {
            if (t == null || t.yaricap <= 0f)
                return;
            Vector2Int yeni = SonsuzArazi.ChunkKoordu(Merkez, t.boyut);
            if (!t.kuruldu || yeni != t.merkez)
            {
                t.merkez = yeni;
                t.kuruldu = true;
                int r = Mathf.CeilToInt(t.yaricap / t.boyut);
                silinecek.Clear();
                foreach (Vector2Int k in t.hucreler.Keys)
                    if ((k - yeni).sqrMagnitude > (r + 1.5f) * (r + 1.5f))
                        silinecek.Add(k);
                foreach (Vector2Int k in silinecek)
                {
                    if (t.hucreler[k].yer >= 0)
                        t.bosYerler.Push(t.hucreler[k].yer);
                    t.hucreler.Remove(k);
                }
                t.eksik.Clear();
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                        if (x * x + z * z <= r * r)
                        {
                            var k = new Vector2Int(yeni.x + x, yeni.y + z);
                            if (!t.hucreler.ContainsKey(k))
                                t.eksik.Add(k);
                        }
                t.eksik.Sort((a, b) => (b - yeni).sqrMagnitude.CompareTo((a - yeni).sqrMagnitude)); // nearest last
            }

            if (hepsi)
            {
                var sonuc = new Hucre[t.eksik.Count];
                Parallel.For(0, sonuc.Length, i => sonuc[i] = Uret(t.eksik[i], t.boyut, t.ot));
                for (int i = 0; i < sonuc.Length; i++)
                    Yerlestir(t, t.eksik[i], sonuc[i]);
                t.eksik.Clear();
                return;
            }

            for (int i = 0; i < t.isler.Length; i++)
            {
                if (t.isler[i] != null)
                {
                    if (!t.isler[i].IsCompleted)
                        continue;
                    Hucre h = t.isler[i].GetAwaiter().GetResult();
                    t.isler[i] = null;
                    // The camera may have moved on meanwhile (or jumped away).
                    int en = Mathf.CeilToInt(t.yaricap / t.boyut);
                    if ((t.yerler[i] - t.merkez).sqrMagnitude <= (en + 1.5f) * (en + 1.5f) && !t.hucreler.ContainsKey(t.yerler[i]))
                        Yerlestir(t, t.yerler[i], h);
                }
                while (t.eksik.Count > 0)
                {
                    Vector2Int k = t.eksik[t.eksik.Count - 1];
                    t.eksik.RemoveAt(t.eksik.Count - 1);
                    if (t.hucreler.ContainsKey(k) || Array.IndexOf(t.yerler, k) >= 0 && t.isler[Array.IndexOf(t.yerler, k)] != null)
                        continue;
                    t.yerler[i] = k;
                    float b = t.boyut;
                    bool ot = t.ot;
                    t.isler[i] = Task.Run(() => Uret(k, b, ot));
                    break;
                }
            }
        }

        // ---- placement (worker threads) ---------------------------------------------------

        static Hucre Uret(Vector2Int k, float boyut, bool ot)
        {
            var liste = new List<Bitki>[TurSayisi];
            float aralik = ot ? OtAraligi : AgacAraligi;
            int n = Mathf.RoundToInt(boyut / aralik);
            aralik = boyut / n;
            float alt = float.MaxValue, ust = float.MinValue;
            ManzaraHaritasi harita = ManzaraUretici.Harita;
            bool kafes = harita is KafesHaritasi;
            float su = ManzaraUretici.Su, sinir = harita?.AgacSiniri ?? ManzaraUretici.AgacSiniri;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int gx = k.x * n + i, gz = k.y * n + j;
                    uint tohum = ot ? 900u : 700u;
                    float x = (gx + 0.12f + 0.76f * AraziUretici.Rastgele01(gx, gz, tohum)) * aralik;
                    float z = (gz + 0.12f + 0.76f * AraziUretici.Rastgele01(gx, gz, tohum + 1u)) * aralik;
                    float s = AraziUretici.Rastgele01(gx, gz, tohum + 2u), s2 = AraziUretici.Rastgele01(gx, gz, tohum + 3u);
                    float y = ManzaraUretici.Yukseklik(x, z, out float nehir, out float dag);
                    if (y < su + (ot ? 1.15f : 0.55f) || y > sinir + 120f)
                        continue;
                    int tur;
                    float olcek;
                    var n1 = Vector3.up;
                    if (ot)
                    {
                        if (Yolda(x, z, 0.6f) || s < 0.12f || harita != null && harita.Otsuz(x, z)) continue;
                        if ((dag > 0f || kafes) && Mathf.Abs(ManzaraUretici.Yukseklik(x + 2f, z) - y) + Mathf.Abs(ManzaraUretici.Yukseklik(x, z + 2f) - y) > (kafes ? 1.3f : 1.7f)) continue; // rock
                        tur = Ot;
                        olcek = 0.55f + 0.75f * s2;
                    }
                    else
                    {
                        const float e = 3f;
                        float ex = ManzaraUretici.Yukseklik(x + e, z), ez = ManzaraUretici.Yukseklik(x, z + e);
                        n1 = new Vector3(y - ex, e, y - ez).normalized;
                        float orman = ManzaraUretici.Orman(x, z, y, n1.y, nehir);
                        float r = harita?.Aciklik(x, z) ?? Mathf.Sqrt(x * x + z * z); // room to the emplacement or clearing
                        if (r < 40f || Yolda(x, z, 3.5f)) continue;
                        if (s < orman * 0.93f)
                        {
                            // Spruce on the heights and in dark patches, broadleaf along the river.
                            float ibre = 0.42f + (harita == null ? dag * 0.012f : y / sinir * 0.75f - 0.1f) + AraziUretici.Fbm(x / 170f + 31f, z / 170f, 2, 733u) * 1.5f - Mathf.Max(0f, 160f - nehir) * 0.004f;
                            tur = s2 < ibre ? Ladin : Genis;
                            olcek = tur == Ladin ? 0.72f + 0.62f * AraziUretici.Rastgele01(gx, gz, 704u) : 0.75f + 0.5f * AraziUretici.Rastgele01(gx, gz, 704u);
                            if (orman < 0.5f) olcek *= 0.75f; // smaller at the edge
                        }
                        else if (n1.y > 0.8f && r > 46f && y < sinir && s > 0.965f - orman * 0.25f)
                        {
                            tur = s2 < 0.60f ? Cali : s2 < 0.80f && r > 70f ? Genis : s2 < 0.86f && r > 70f ? Ladin : Kaya;
                            olcek = 0.6f + 0.7f * AraziUretici.Rastgele01(gx, gz, 704u);
                        }
                        else if (dag > 60f && s > 0.90f || nehir < 48f && nehir > 24f && s > 0.90f)
                        {
                            tur = Kaya;
                            olcek = 0.5f + 1.6f * s2 * s2;
                        }
                        else
                            continue;
                    }
                    float aci = AraziUretici.Rastgele01(gx, gz, tohum + 5u) * 360f;
                    Quaternion don = Quaternion.AngleAxis(aci, Vector3.up);
                    if (tur == Kaya)
                        don = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n1, 0.7f)) * don;
                    float batma = tur == Kaya ? 0.22f * olcek : tur == Ot ? 0.03f : 0.12f;
                    liste[tur] ??= new List<Bitki>();
                    liste[tur].Add(new Bitki { yer = new Vector4(x, y - batma, z, olcek), donus = new Vector4(don.x, don.y, don.z, don.w) });
                    alt = Mathf.Min(alt, y);
                    ust = Mathf.Max(ust, y);
                }

            var h = new Hucre { bos = alt > ust };
            var hepsi = new List<Bitki>();
            for (int t = 0; t < TurSayisi; t++)
            {
                h.bas[t] = hepsi.Count;
                if (liste[t] == null) continue;
                h.say[t] = liste[t].Count;
                hepsi.AddRange(liste[t]);
            }
            h.bitkiler = hepsi.ToArray();
            if (!h.bos)
            {
                float pay = ot ? 1f : 16f;
                h.sinir.SetMinMax(new Vector3(k.x * boyut - 4f, alt - 1f, k.y * boyut - 4f),
                    new Vector3((k.x + 1) * boyut + 4f, ust + pay, (k.y + 1) * boyut + 4f));
            }
            return h;
        }

        // Tracks and the emplacement stay free; set by ManzaraOrtami before anything is generated.
        internal static Vector4[] Yollar = Array.Empty<Vector4>();
        internal static float[] YolGenisligi = Array.Empty<float>();

        static bool Yolda(float x, float z, float pay)
        {
            Vector4[] y = Yollar;
            for (int i = 0; i < y.Length; i++)
            {
                float ax = y[i].x, az = y[i].y, bx = y[i].z - ax, bz = y[i].w - az;
                float t = Mathf.Clamp01(((x - ax) * bx + (z - az) * bz) / Mathf.Max(bx * bx + bz * bz, 1e-4f));
                float dx = x - ax - bx * t, dz = z - az - bz * t, g = YolGenisligi[i] + pay;
                if (dx * dx + dz * dz < g * g)
                    return true;
            }
            return false;
        }

        // ---- drawing ----------------------------------------------------------------------

        void Ciz()
        {
            CizilenSayi = 0;
            Vector3 goz = Merkez; // also finds the camera
            if (kamera == null)
                return;
            GeometryUtility.CalculateFrustumPlanes(kamera, duzlemler);
            Topla(agaclar, goz);
            Topla(otlar, goz);
            for (int i = 0; i < listeler.Length; i++)
                Gonder(listeler[i], i / 4 == Ot ? otlar : agaclar, goz);
        }

        void Topla(Tabaka t, Vector3 goz)
        {
            // Low graphics ends the shadows at 120 m (ManzaraOrtami); trees beyond need not be sent for them.
            bool sade = ManzaraOrtami.Sade;
            float golgeSonu = sade ? 130f : GolgeMesafesi, ayrintiSonu = sade ? 25f : AyrintiliGolge;
            foreach (Hucre h in t.hucreler.Values)
            {
                if (h.bos)
                    continue;
                float enYakin = Mathf.Sqrt(h.sinir.SqrDistance(goz)), enUzak = enYakin + t.boyut * 1.5f;
                bool golge = enYakin < golgeSonu;
                Bounds b = h.sinir;
                if (golge) b.Expand(new Vector3(30f, 10f, 30f)); // shadows of trees just outside the picture
                if (!GeometryUtility.TestPlanesAABB(duzlemler, b))
                    continue;
                for (int i = 0; i < TurSayisi; i++)
                {
                    int n = h.say[i];
                    if (n == 0)
                        continue;
                    Tur tur = turler[i];
                    if (enYakin > tur.enUzak)
                        continue;
                    int bas = h.yer * t.hucreKapasitesi + h.bas[i];
                    bool uzakVar = tur.uzakMesh != null, golgeli = golge && tur.golge, ayrintili = golgeli && (!uzakVar || enYakin < ayrintiSonu);
                    if (enYakin < tur.yakinMesafe + GecisBandi || !uzakVar)
                        Ekle(listeler[i * 4 + (ayrintili ? YakinGolgeli : Yakin)], bas, n);
                    if (uzakVar && enUzak > tur.yakinMesafe)
                        Ekle(listeler[i * 4 + Uzak], bas, n);
                    if (golgeli && !ayrintili)
                        Ekle(listeler[i * 4 + YalnizGolge], bas, n);
                    CizilenSayi += n;
                }
            }
        }

        static void Ekle(Liste l, int bas, int n)
        {
            if (l.say + n > l.numaralar.Length)
                Array.Resize(ref l.numaralar, Mathf.NextPowerOfTwo(l.say + n));
            uint[] d = l.numaralar;
            for (int i = 0, j = l.say; i < n; i++, j++)
                d[j] = (uint)(bas + i);
            l.say += n;
        }

        void Gonder(Liste l, Tabaka t, Vector3 goz)
        {
            int n = l.say;
            l.say = 0;
            if (n == 0 || l.mesh == null || l.malzeme == null)
                return;
            if (l.tampon == null || l.tampon.count < l.numaralar.Length)
            {
                l.tampon?.Dispose();
                l.tampon = new GraphicsBuffer(GraphicsBuffer.Target.Structured, l.numaralar.Length, sizeof(uint));
                l.blok.SetBuffer(GorunenId, l.tampon);
                l.blok.SetBuffer(BitkilerId, t.veri);
            }
            l.tampon.SetData(l.numaralar, 0, 0, n);
            var rp = new RenderParams(l.malzeme)
            {
                worldBounds = new Bounds(goz, Vector3.one * 9000f),
                shadowCastingMode = l.golge,
                receiveShadows = true,
                lightProbeUsage = LightProbeUsage.Off,
                layer = gameObject.layer,
                matProps = l.blok,
            };
            Graphics.RenderMeshPrimitives(rp, l.mesh, 0, n);
        }
    }
}
