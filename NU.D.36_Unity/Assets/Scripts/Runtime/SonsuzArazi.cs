using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace NU36
{
    /// <summary>
    /// Effectively endless low-poly terrain (Lab 3 environment). A fixed pool of
    /// (2·yaricap+1)² chunk objects is kept in a square window centred on the target chunk. When
    /// the target enters another chunk, the chunks that left the window are re-assigned to the
    /// newly visible coordinates and rebuilt (a few per frame, nearest first). Terrain shape is a
    /// pure function of world position (<see cref="AraziUretici"/>), so it never changes and never
    /// depends on the flight path. No colliders by default (Lab 3/4: visual only); Lab 5 switches on
    /// <c>carpisici</c>, which gives every chunk a Mesh Collider on this object's layer (rays need something to hit).
    /// Hafta 2 and 3 switch on <c>manzara</c>: smooth, textured scenery from <see cref="ManzaraUretici"/> instead; there the
    /// next window is computed on worker threads and swapped in as a whole, so flying on never holds up a frame.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the flight controller has moved the aircraft this frame
    public class SonsuzArazi : MonoBehaviour
    {
        [Tooltip("Followed transform (the aircraft). If empty, the Main Camera is used.")]
        [SerializeField] Transform hedef;
        [SerializeField] Material materyal;
        [Tooltip("Edge length of one chunk in metres.")]
        [SerializeField, Min(16f)] float chunkBoyutu = 256f;
        [Tooltip("Quads per chunk edge. Cell size = chunk size / this.")]
        [SerializeField, Range(4, 64)] int hucre = 16;
        [Tooltip("Window radius in chunks: (2r+1)² chunks are kept alive.")]
        [SerializeField, Range(1, 12)] int yaricap = 6;
        [Tooltip("Chunks rebuilt per frame while the window moves (the initial window is built at once).")]
        [SerializeField, Range(1, 16)] int kareBasinaInsa = 3;
        [Tooltip("Lab 5: add a Mesh Collider to every chunk (layer = this object's layer). Off in Lab 3/4.")]
        [SerializeField] bool carpisici;
        [Tooltip("Hafta 2/3 scenery: smooth indexed chunks of ManzaraUretici (needs the NU36/ManzaraArazi material).")]
        [SerializeField] bool manzara;

        sealed class Chunk
        {
            public GameObject nesne;
            public MeshRenderer renderer;
            public MeshCollider carpisici;
            public Mesh mesh;
            public Vector2Int koord;
            public bool hazir;
        }

        Chunk[] havuz;
        readonly Dictionary<Vector2Int, Chunk> aktif = new Dictionary<Vector2Int, Chunk>();
        readonly List<Chunk> bosta = new List<Chunk>();
        readonly List<Vector2Int> eksik = new List<Vector2Int>();
        readonly List<Chunk> bekleyen = new List<Chunk>();
        Vector3[] koseler, normaller;
        Color32[] renkler;
        float[] ornek;
        int[] indeksler;
        ManzaraUretici.Karo[] karolar; // scenery mode: one buffer per chunk of the next window
        Task hazirlik;                 // scenery mode: the chunks that the window round hazirlananMerkez lacks
        Vector2Int hazirlananMerkez, pencere;
        readonly List<Vector2Int> hazirlanan = new List<Vector2Int>();
        readonly List<Chunk> pisecek = new List<Chunk>();   // scenery mode: chunks that still need their collider
        Vector2Int merkez;
        bool merkezBelirli;
        bool uyariVerildi;

        public Transform Hedef { get => hedef; set => hedef = value; }
        public Material Materyal { get => materyal; set => materyal = value; }
        public float ChunkBoyutu => chunkBoyutu;
        public int Hucre => hucre;
        public int Yaricap => yaricap;
        public bool Carpisici => carpisici;
        public bool Manzara { get => manzara; set => manzara = value; }
        /// <summary>Vertices of one chunk mesh in the current mode.</summary>
        public int ChunkKoseSayisi => manzara ? ManzaraUretici.KoseSayisi(hucre) : AraziUretici.KoseSayisi(hucre);
        public int HavuzBoyutu => havuz == null ? 0 : havuz.Length;
        public int HazirChunkSayisi { get; private set; }
        public int BekleyenChunkSayisi => bekleyen.Count;
        public Vector2Int MerkezChunk => merkez;
        /// <summary>Middle of the window that is drawn; in scenery mode it follows the target's chunk a moment later.</summary>
        public Vector2Int PencereMerkezi => manzara ? pencere : merkez;

        /// <summary>Chunk index containing a world position.</summary>
        public static Vector2Int ChunkKoordu(Vector3 konum, float chunkBoyutu) =>
            new Vector2Int(Mathf.FloorToInt(konum.x / chunkBoyutu), Mathf.FloorToInt(konum.z / chunkBoyutu));

        /// <summary>True if a built chunk covers the world x/z position.</summary>
        public bool KapsiyorMu(float x, float z)
        {
            return aktif.TryGetValue(ChunkKoordu(new Vector3(x, 0f, z), chunkBoyutu), out Chunk c) && c.hazir;
        }

        void Awake()
        {
            int n = 2 * yaricap + 1;
            if (manzara)
            {
                indeksler = ManzaraUretici.Indeksler(hucre, ManzaraUretici.Harita?.Bolme == ManzaraHaritasi.Kosegen.Tek);
                karolar = new ManzaraUretici.Karo[n * n];
            }
            else
            {
                int kose = AraziUretici.KoseSayisi(hucre);
                koseler = new Vector3[kose];
                normaller = new Vector3[kose];
                renkler = new Color32[kose];
                ornek = new float[(hucre + 1) * (hucre + 1)];
                indeksler = new int[kose];
                for (int i = 0; i < kose; i++)
                    indeksler[i] = i;
            }

            havuz = new Chunk[n * n];
            for (int i = 0; i < havuz.Length; i++)
            {
                var go = new GameObject("Chunk");
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                go.isStatic = false;
                var mesh = new Mesh { name = "ChunkMesh", indexFormat = IndexFormat.UInt32 };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = materyal;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = manzara;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                r.enabled = false;
                MeshCollider mc = null;
                if (carpisici)
                {
                    mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = null; // AddComponent picked up the (still empty) render mesh; see Insa
                    mc.enabled = false;
                }
                havuz[i] = new Chunk { nesne = go, renderer = r, mesh = mesh, carpisici = mc };
                bosta.Add(havuz[i]);
            }
        }

        void Start() => Guncelle(true);

        void LateUpdate() => Guncelle(false);

        void OnDestroy()
        {
            if (havuz == null)
                return;
            hazirlik?.Wait(); // the workers write into this object's buffers
            foreach (Chunk c in havuz)
                if (c != null && c.mesh != null)
                    Destroy(c.mesh);
        }

        Vector3 HedefKonumu()
        {
            if (hedef == null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                    return cam.transform.position;
                if (!uyariVerildi)
                {
                    uyariVerildi = true;
                    Debug.LogWarning("[SonsuzArazi] Hedef atanmamış ve Main Camera yok; arazi kendi konumunda kalıyor.", this);
                }
                return transform.position;
            }
            return hedef.position;
        }

        /// <summary>Re-centres the window on the target. <paramref name="hepsiniInsaEt"/> builds every missing chunk now.</summary>
        public void Guncelle(bool hepsiniInsaEt)
        {
            if (havuz == null)
                return;

            Vector2Int yeni = ChunkKoordu(HedefKonumu(), chunkBoyutu);
            if (manzara)
            {
                merkez = yeni;
                ManzaraGuncelle(hepsiniInsaEt);
                CarpisiciPisir(hepsiniInsaEt);
                return;
            }
            if (!merkezBelirli || yeni != merkez)
            {
                merkez = yeni;
                merkezBelirli = true;
                Yeniden(merkez);
            }

            int butce = hepsiniInsaEt ? int.MaxValue : kareBasinaInsa;
            while (bekleyen.Count > 0 && butce-- > 0)
            {
                Chunk c = bekleyen[bekleyen.Count - 1]; // list is sorted far→near, so the end is nearest
                bekleyen.RemoveAt(bekleyen.Count - 1);
                Insa(c);
            }
        }

        void Yeniden(Vector2Int merkez)
        {
            // Release chunks outside the new window.
            foreach (Chunk c in havuz)
            {
                if (!aktif.TryGetValue(c.koord, out Chunk sahibi) || sahibi != c)
                    continue; // free chunk: its stale coordinate belongs to another chunk or to nobody
                if (Mathf.Abs(c.koord.x - merkez.x) > yaricap || Mathf.Abs(c.koord.y - merkez.y) > yaricap)
                {
                    aktif.Remove(c.koord);
                    if (c.hazir)
                        HazirChunkSayisi--;
                    c.hazir = false;
                    c.renderer.enabled = false;
                    if (c.carpisici != null)
                        c.carpisici.enabled = false;
                    bosta.Add(c);
                    bekleyen.Remove(c);
                }
            }

            Eksikler(merkez, eksik);
            foreach (Vector2Int k in eksik)
            {
                Chunk c = bosta[bosta.Count - 1];
                bosta.RemoveAt(bosta.Count - 1);
                c.koord = k;
                c.hazir = false;
                aktif[k] = c;
                bekleyen.Add(c);
            }

            // Farthest first, so that the nearest chunk is at the end and is built first.
            Vector2Int m = merkez;
            bekleyen.Sort((a, b) => Uzaklik(b.koord, m).CompareTo(Uzaklik(a.koord, m)));
        }

        // Coordinates in the window round m without a chunk.
        void Eksikler(Vector2Int m, List<Vector2Int> liste)
        {
            liste.Clear();
            for (int dz = -yaricap; dz <= yaricap; dz++)
                for (int dx = -yaricap; dx <= yaricap; dx++)
                {
                    var k = new Vector2Int(m.x + dx, m.y + dz);
                    if (!aktif.ContainsKey(k))
                        liste.Add(k);
                }
        }

        static int Uzaklik(Vector2Int a, Vector2Int m)
        {
            int dx = a.x - m.x, dz = a.y - m.y;
            return dx * dx + dz * dz;
        }

        // Scenery mode. The old window stays complete until every chunk of the next one is ready.
        void ManzaraGuncelle(bool hepsi)
        {
            if (hazirlik != null)
            {
                if (!hazirlik.IsCompleted && !hepsi)
                    return;
                hazirlik.GetAwaiter().GetResult(); // rethrows an error of the workers
                hazirlik = null;
                PencereyiKur(hazirlananMerkez);
            }
            Vector2Int f = merkez - pencere;
            if (merkezBelirli && f == Vector2Int.zero)
                return;
            bool simdi = hepsi || !merkezBelirli || Mathf.Abs(f.x) > 2 || Mathf.Abs(f.y) > 2; // start of the scene or a jump
            merkezBelirli = true;
            hazirlananMerkez = merkez;
            Eksikler(merkez, hazirlanan);
            if (simdi)
            {
                Hesapla(-1);
                PencereyiKur(merkez);
            }
            else
                hazirlik = Task.Run(() => Hesapla(Mathf.Max(1, System.Environment.ProcessorCount / 3)));
        }

        void Hesapla(int enCokIs)
        {
            Parallel.For(0, hazirlanan.Count, new ParallelOptions { MaxDegreeOfParallelism = enCokIs }, i =>
            {
                karolar[i] ??= new ManzaraUretici.Karo(hucre);
                karolar[i].Uret(hazirlanan[i].x, hazirlanan[i].y, chunkBoyutu);
            });
        }

        void PencereyiKur(Vector2Int m)
        {
            pencere = m;
            Yeniden(m); // gives a free chunk to every coordinate in hazirlanan
            for (int i = 0; i < hazirlanan.Count; i++)
            {
                Chunk c = aktif[hazirlanan[i]];
                if (c.carpisici != null)
                    c.carpisici.sharedMesh = null;
                bool kisa = ManzaraUretici.Harita?.Bolme == ManzaraHaritasi.Kosegen.Kisa;
                karolar[i].MesheYaz(c.mesh, kisa ? karolar[i].KisaIndeksler(hucre) : indeksler, chunkBoyutu, kisa);
                Yerlestir(c);
                if (c.carpisici != null)
                {
                    c.carpisici.enabled = false;
                    pisecek.Add(c);
                }
            }
            bekleyen.Clear();
            pisecek.Sort((a, b) => Uzaklik(b.koord, m).CompareTo(Uzaklik(a.koord, m))); // nearest last
            if (hazirlanan.Count == karolar.Length) // after the first window a few buffers are enough
                System.Array.Clear(karolar, 4 * yaricap, karolar.Length - 4 * yaricap);
        }

        // Scenery with colliders (Hafta 5): cooking one takes about a millisecond, so a new row of far chunks gets them
        // one per frame; until then ZeminOlcer reads the same heights from the function.
        void CarpisiciPisir(bool hepsi)
        {
            for (int adet = hepsi || pisecek.Count > 40 ? int.MaxValue : 1; pisecek.Count > 0 && adet > 0; adet--)
            {
                Chunk c = pisecek[pisecek.Count - 1];
                pisecek.RemoveAt(pisecek.Count - 1);
                if (!c.hazir) continue;
                c.carpisici.sharedMesh = c.mesh;
                c.carpisici.enabled = true;
            }
        }

        void Insa(Chunk c)
        {
            AraziUretici.ChunkUret(c.koord.x, c.koord.y, chunkBoyutu, hucre, koseler, normaller, renkler, ornek,
                out float alcak, out float yuksek);
            Mesh mesh = c.mesh;
            // Detach the collider BEFORE the mesh is cleared and refilled: a collider that still references a mesh
            // being rebuilt re-cooks it later from its change callback and ends with no mesh (measured in Lab 5).
            if (c.carpisici != null)
                c.carpisici.sharedMesh = null;
            mesh.Clear();
            mesh.SetVertices(koseler);
            mesh.SetNormals(normaller);
            mesh.SetColors(renkler);
            mesh.SetIndices(indeksler, MeshTopology.Triangles, 0, false);
            var merkezLokal = new Vector3(chunkBoyutu * 0.5f, (alcak + yuksek) * 0.5f, chunkBoyutu * 0.5f);
            mesh.bounds = new Bounds(merkezLokal, new Vector3(chunkBoyutu, yuksek - alcak + 0.1f, chunkBoyutu));
            Yerlestir(c);
        }

        void Yerlestir(Chunk c)
        {
            c.nesne.transform.position = new Vector3(c.koord.x * chunkBoyutu, 0f, c.koord.y * chunkBoyutu);
            c.nesne.name = $"Chunk {c.koord.x},{c.koord.y}";
            c.renderer.enabled = true;
            if (c.carpisici != null && !manzara)
            {
                c.carpisici.sharedMesh = c.mesh; // cooks the finished mesh
                c.carpisici.enabled = true;
            }
            c.hazir = true;
            HazirChunkSayisi++;
        }
    }
}
