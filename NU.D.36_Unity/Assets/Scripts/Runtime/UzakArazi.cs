using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace NU36
{
    /// <summary>
    /// The land beyond <see cref="SonsuzArazi"/> in Hafta 2 and 3: rings of coarser tiles from the same height function
    /// (<see cref="ManzaraUretici"/>), out to the mountains on the horizon. A ring covers the ground of the finer window as
    /// well but sinks below it there (vertex shader), so no gap opens while the inner window moves. Tiles are computed on
    /// worker threads and uploaded one per frame; the first set is ready before the first frame.
    /// </summary>
    [DefaultExecutionOrder(110)] // after SonsuzArazi has moved its window
    public class UzakArazi : MonoBehaviour
    {
        [Serializable]
        public struct Halka
        {
            [Tooltip("Edge of a tile (m).")] public float karo;
            [Tooltip("Cells per tile edge.")] public int hucre;
            [Tooltip("Tiles from the centre to the edge.")] public int yaricap;
            [Tooltip("Depth (m) by which the ring sinks below the finer window.")] public float gomme;
        }

        [SerializeField] SonsuzArazi yakin;
        [SerializeField] Material materyal;
        [SerializeField] Halka[] halkalar =
        {
            new Halka { karo = 768f, hucre = 32, yaricap = 6, gomme = 45f },
            new Halka { karo = 3072f, hucre = 32, yaricap = 4, gomme = 160f },
        };

        sealed class Karo
        {
            public Vector2Int koord;
            public Mesh mesh;
            public MeshRenderer cizici;
            public bool hazir;
        }

        sealed class Kat
        {
            public Halka ayar;
            public Material materyal;
            public Karo[] havuz;
            public readonly Dictionary<Vector2Int, Karo> etkin = new Dictionary<Vector2Int, Karo>();
            public int[] indeksler;
            public Vector2Int merkez;
            public bool kuruldu;
            public Karo beklenen;
            public Vector2Int uretilen;   // place the running task computes; the tile may move on meanwhile
            public Task uretim;
            public ManzaraUretici.Karo tampon;
        }

        static readonly int GommeId = Shader.PropertyToID("_Gomme"), MerkezId = Shader.PropertyToID("_ManzaraMerkez");
        Kat[] katlar;

        public SonsuzArazi Yakin { get => yakin; set => yakin = value; }
        public Material Materyal { get => materyal; set => materyal = value; }
        /// <summary>Tiles that still wait for their mesh.</summary>
        public int BekleyenKaro { get; private set; }
        public int KaroSayisi { get; private set; }

        void Start()
        {
            katlar = new Kat[halkalar.Length];
            float icYaricap = yakin != null ? (yakin.Yaricap + 0.5f) * yakin.ChunkBoyutu : 0f;
            for (int k = 0; k < katlar.Length; k++)
            {
                Halka h = halkalar[k];
                var kat = katlar[k] = new Kat { ayar = h, indeksler = ManzaraUretici.Indeksler(h.hucre), tampon = new ManzaraUretici.Karo(h.hucre) };
                kat.materyal = new Material(materyal) { name = $"{materyal.name} (halka {k + 1})" };
                // The finer window may lag by one of its own tiles, so the ring is back at full height a little inside it.
                float pay = k == 0 ? (yakin != null ? yakin.ChunkBoyutu * 0.7f : 0f) : halkalar[k - 1].karo * 0.7f;
                kat.materyal.SetVector(GommeId, new Vector4(icYaricap - pay * 0.3f, pay, icYaricap > 0f ? h.gomme : 0f, 0f));
                int n = 2 * h.yaricap + 1;
                kat.havuz = new Karo[n * n];
                KaroSayisi += n * n;
                for (int i = 0; i < kat.havuz.Length; i++)
                {
                    var go = new GameObject($"Karo {k + 1}.{i}");
                    go.layer = gameObject.layer;
                    go.transform.SetParent(transform, false);
                    var mesh = new Mesh { name = "UzakKaroMesh" };
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = kat.materyal;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    r.enabled = false;
                    kat.havuz[i] = new Karo { mesh = mesh, cizici = r };
                }
                icYaricap = (h.yaricap + 0.5f) * h.karo;
            }
            Guncelle(true);
        }

        void LateUpdate() => Guncelle(false);

        void OnDestroy()
        {
            if (katlar == null)
                return;
            foreach (Kat k in katlar)
            {
                Destroy(k.materyal);
                foreach (Karo c in k.havuz)
                    Destroy(c.mesh);
            }
        }

        Vector3 Merkez => yakin != null && yakin.Hedef != null ? yakin.Hedef.position : transform.position;

        void Guncelle(bool hepsi)
        {
            if (katlar == null)
                return;
            Vector3 m = Merkez;
            if (yakin != null)
            {
                float b = yakin.ChunkBoyutu;
                Vector2Int c = yakin.PencereMerkezi; // rises and sinks together with the window that is drawn
                Shader.SetGlobalVector(MerkezId, new Vector4((c.x + 0.5f) * b, (c.y + 0.5f) * b, 0f, 0f));
            }
            BekleyenKaro = 0;
            foreach (Kat kat in katlar)
            {
                Vector2Int yeni = SonsuzArazi.ChunkKoordu(m, kat.ayar.karo);
                if (!kat.kuruldu || yeni != kat.merkez)
                {
                    kat.merkez = yeni;
                    kat.kuruldu = true;
                    Dagit(kat);
                }
                if (hepsi)
                    HepsiniKur(kat);
                else
                    BirAdim(kat);
                foreach (Karo c in kat.havuz)
                    if (!c.hazir) BekleyenKaro++;
            }
        }

        // Gives tiles that left the window a new place in it. They keep their old picture until the new mesh is there.
        static void Dagit(Kat kat)
        {
            int r = kat.ayar.yaricap;
            var bos = new Stack<Karo>();
            foreach (Karo c in kat.havuz)
                if (!kat.etkin.TryGetValue(c.koord, out Karo sahip) || sahip != c)
                    bos.Push(c);
                else if (Mathf.Abs(c.koord.x - kat.merkez.x) > r || Mathf.Abs(c.koord.y - kat.merkez.y) > r)
                {
                    kat.etkin.Remove(c.koord);
                    bos.Push(c);
                }
            for (int z = -r; z <= r; z++)
                for (int x = -r; x <= r; x++)
                {
                    var k = new Vector2Int(kat.merkez.x + x, kat.merkez.y + z);
                    if (kat.etkin.ContainsKey(k))
                        continue;
                    Karo c = bos.Pop();
                    c.koord = k;
                    c.hazir = false;
                    kat.etkin[k] = c;
                }
        }

        static void HepsiniKur(Kat kat)
        {
            var sonuc = new ManzaraUretici.Karo[kat.havuz.Length];
            Halka h = kat.ayar;
            Parallel.For(0, sonuc.Length, i =>
            {
                if (kat.havuz[i].hazir) return;
                sonuc[i] = new ManzaraUretici.Karo(h.hucre);
                sonuc[i].Uret(kat.havuz[i].koord.x, kat.havuz[i].koord.y, h.karo);
            });
            for (int i = 0; i < sonuc.Length; i++)
                if (sonuc[i] != null)
                    Yerlestir(kat, kat.havuz[i], sonuc[i]);
        }

        static void BirAdim(Kat kat)
        {
            if (kat.uretim != null)
            {
                if (!kat.uretim.IsCompleted)
                    return;
                kat.uretim.GetAwaiter().GetResult(); // rethrows an error of the worker
                kat.uretim = null;
                if (kat.beklenen.koord == kat.uretilen && !kat.beklenen.hazir)
                    Yerlestir(kat, kat.beklenen, kat.tampon);
            }
            Karo sec = null;
            int en = int.MaxValue;
            foreach (Karo c in kat.havuz)
            {
                if (c.hazir) continue;
                int d = (c.koord - kat.merkez).sqrMagnitude;
                if (d < en) { en = d; sec = c; }
            }
            if (sec == null)
                return;
            kat.beklenen = sec;
            Vector2Int k = kat.uretilen = sec.koord;
            float boyut = kat.ayar.karo;
            ManzaraUretici.Karo t = kat.tampon;
            kat.uretim = Task.Run(() => t.Uret(k.x, k.y, boyut));
        }

        static void Yerlestir(Kat kat, Karo c, ManzaraUretici.Karo veri)
        {
            veri.MesheYaz(c.mesh, kat.indeksler, kat.ayar.karo);
            // Room for the sinking in the vertex shader.
            Bounds b = c.mesh.bounds;
            b.min -= Vector3.up * kat.ayar.gomme;
            c.mesh.bounds = b;
            c.cizici.transform.position = new Vector3(c.koord.x * kat.ayar.karo, 0f, c.koord.y * kat.ayar.karo);
            c.cizici.enabled = true;
            c.hazir = true;
        }
    }
}
