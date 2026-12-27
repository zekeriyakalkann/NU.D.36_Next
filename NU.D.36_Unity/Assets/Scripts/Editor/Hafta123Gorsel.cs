using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NU36.Editor
{
    /// <summary>
    /// The look of the first three weeks (user request 2026-12-27): Hafta 1 is the aircraft itself (materials, turning
    /// propeller, moving control surfaces), Hafta 2 is Rota02 and Hafta 3 is Rota03. Only what the eye sees changes: the
    /// worksheet objects, their transforms, components and values stay. Safe to run again; opens and saves only these two
    /// scenes. Batch mode: -executeMethod NU36.Editor.Hafta123Gorsel.Uygula
    /// </summary>
    public static class Hafta123Gorsel
    {
        public const string CevreAdi = "Manzara", AraziAdi = "Arazi", BalonDonanimi = "Balon Donanimi", MevziDonanimi = "Mevzi Donanimi";
        const string KurbanDegil = ManzaraVarliklari.Meshler;
        const float KameraFar = 15000f;

        [MenuItem("NU36/Görsel/Hafta 1–3 Görünümünü Uygula")]
        public static void Uygula()
        {
            bool tamam = false;
            try
            {
                Varliklar v = VarliklariHazirla();
                Sahne(Lab2SceneBuilder.ScenePath, v);
                Sahne(Lab3SceneBuilder.ScenePath, v);
                AssetDatabase.SaveAssets();
                tamam = true;
                Debug.Log("[Hafta123] Rota02 ve Rota03 güncellendi.");
            }
            catch (System.Exception e) { Debug.LogException(e); }
            if (Application.isBatchMode) EditorApplication.Exit(tamam ? 0 : 1);
        }

        internal sealed class Varliklar
        {
            public Material arazi, su, gok, radar, disk, gorunmez, balon, halat, hasir, celik, koyuCelik, torba, ahsap;
            public Dictionary<string, Material> ucak;
            public Mesh suMesh, balonDonanim, mevzi, kundak, namlu;
            public Cubemap yansima;
            public VolumeProfile profil;
            public BitkiOrtusu.Tur[] bitkiler;
        }

        internal static Varliklar VarliklariHazirla()
        {
            ManzaraVarliklari.DokulariHazirla();
            var v = new Varliklar { gok = ManzaraVarliklari.Gokyuzu(), arazi = ManzaraVarliklari.Arazi(), su = ManzaraVarliklari.Su() };

            Color C(float r, float g, float b) => ManzaraVarliklari.C(r, g, b);
            v.radar = ManzaraVarliklari.Malzeme("Radar_Alani", "NU36/RadarAlani", _ => { });
            v.disk = ManzaraVarliklari.Malzeme("Pervane_Diski", "NU36/PervaneDiski", m => m.SetColor("_Uc", new Color(0.42f, 0.26f, 0.10f)));
            v.gorunmez = ManzaraVarliklari.Malzeme("Gorunmez", "NU36/Gorunmez", _ => { });
            v.balon = ManzaraVarliklari.Yuzey("Balon", C(0.62f, 0.055f, 0.030f), 0f, 0.22f, "BALON", 0.6f, C(0.80f, 0.70f, 0.50f));
            v.halat = ManzaraVarliklari.Yuzey("Halat", C(0.24f, 0.18f, 0.11f), 0f, 0.15f);
            v.hasir = ManzaraVarliklari.Yuzey("Hasir", C(0.36f, 0.21f, 0.09f), 0f, 0.2f, "HASIR");
            v.celik = ManzaraVarliklari.Yuzey("Mevzi_Yesil", C(0.105f, 0.125f, 0.065f), 0.1f, 0.38f, "DUZ", 0.8f, new Color(0.30f, 0.25f, 0.19f, 0.22f));
            v.koyuCelik = ManzaraVarliklari.Yuzey("Mevzi_Celik", C(0.075f, 0.078f, 0.085f), 0.75f, 0.55f, "DUZ", 0.6f);
            v.torba = ManzaraVarliklari.Yuzey("Kum_Torbasi", C(0.34f, 0.27f, 0.17f), 0f, 0.08f, "DUZ", 0.9f, new Color(0.52f, 0.46f, 0.35f, 0.7f));
            v.ahsap = ManzaraVarliklari.Yuzey("Sandik", C(0.30f, 0.19f, 0.095f), 0f, 0.22f, "AHSAP", 0.8f, null, m => m.SetVector("_Olcu", new Vector4(0f, 0f, 0f, 1f)));

            v.ucak = UcakMalzemeleri();
            v.bitkiler = ManzaraVarliklari.Bitkiler();
            v.suMesh = ManzaraVarliklari.SuMeshi();
            v.balonDonanim = BalonMeshi();
            v.mevzi = MevziMeshi();
            v.kundak = KundakMeshi();
            v.namlu = NamluMeshi();
            v.profil = ManzaraVarliklari.Profil();
            return v;
        }

        // ---- Hafta 1: the aircraft --------------------------------------------------------

        // Same colour, metal and gloss as the Blender materials (Logs/blender_inspect.json); only the kind of surface is new.
        static Dictionary<string, Material> UcakMalzemeleri()
        {
            var fbx = AssetDatabase.LoadAllAssetsAtPath(AircraftModelPostprocessor.AircraftModelPath).OfType<Material>().ToDictionary(m => m.name);
            var turler = new (string ad, string tur, float kir)[]
            {
                ("NU36_MAT_Wing_Fabric", "KUMAS", 0.7f), ("NU36_MAT_Fuselage", "GOVDE", 0.7f), ("NU36_MAT_Engine_Cowling", "METAL", 0.45f),
                ("NU36_MAT_Engine_Crankcase", "DUZ", 0.7f), ("NU36_MAT_Engine_Cylinders", "DUZ", 0.7f), ("NU36_MAT_Metal_Steel", "DUZ", 0.3f),
                ("NU36_MAT_Propeller_Hub_Metal", "DUZ", 0.2f), ("NU36_MAT_Propeller_Wood", "AHSAP", 0.3f), ("NU36_MAT_Struts_Metal", "DUZ", 0.3f),
                ("NU36_MAT_Tire_Rubber", "LASTIK", 0.8f), ("NU36_MAT_Wheel_Hub", "DUZ", 0.5f), ("NU36_MAT_Leather_Padded", "DERI", 0.3f),
                ("NU36_MAT_Cockpit_Interior", "DUZ", 0.4f),
            };
            var s = new Dictionary<string, Material>();
            foreach ((string ad, string tur, float kir) in turler)
            {
                Material k = fbx[ad];
                s[ad] = ManzaraVarliklari.Yuzey("Ucak_" + ad.Substring("NU36_MAT_".Length), k.GetColor("_BaseColor"), k.GetFloat("_Metallic"), k.GetFloat("_Smoothness"), tur, kir, null,
                    m => m.SetVector("_Olcu", new Vector4(0f, 2.2f, -3.6f, 0f)));
            }
            // Tail surfaces share the fuselage material in the model; as fabric on ribs they need their own pattern.
            foreach ((string ad, float yon) in new[] { (KuyrukYatay, 0f), (KuyrukDikey, 1f) })
            {
                Material k = fbx["NU36_MAT_Fuselage"];
                s[ad] = ManzaraVarliklari.Yuzey("Ucak_" + ad, k.GetColor("_BaseColor"), k.GetFloat("_Metallic"), k.GetFloat("_Smoothness"), "KUMAS", 0.7f, null,
                    m => { m.SetVector("_Olcu", new Vector4(0f, 0f, 0f, yon)); m.SetFloat("_Aralik", 0.24f); });
            }
            return s;
        }

        const string KuyrukYatay = "Kuyruk_Yatay", KuyrukDikey = "Kuyruk_Dikey";

        internal static void Ucak(GameObject ucak, Varliklar v)
        {
            Transform model = ucak.transform.GetChild(0);
            foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    string ad = r.name == "NU36_Horizontal_Stabilizer" ? KuyrukYatay : r.name == "NU36_Vertical_Stabilizer" || r.name == "NU36_Control_Rudder" ? KuyrukDikey
                        : m.name.StartsWith("Ucak_") ? "NU36_MAT_" + m.name.Substring(5) : m.name;
                    return v.ucak.TryGetValue(ad, out Material y) ? y : m; // the glass keeps its imported material
                }).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                EditorUtility.SetDirty(r);
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }

            Transform Parca(string ad) => model.GetComponentsInChildren<Transform>().Single(t => t.name == ad);
            Transform pervane = Parca("NU36_Propeller");
            Bounds pb = pervane.GetComponent<MeshFilter>().sharedMesh.bounds;
            var yuzeyler = new List<UcakGorseli.Yuzey>();
            foreach (string ad in new[] { "NU36_Control_Aileron_R", "NU36_Control_Aileron_L", "NU36_Control_Elevator_R", "NU36_Control_Elevator_L", "NU36_Control_Rudder" })
            {
                Transform t = Parca(ad);
                Mentese(t.GetComponent<MeshFilter>().sharedMesh, ad.Contains("Rudder"), out Vector3 nokta, out Vector3 eksen);
                bool sag = t.localPosition.x > 0f; // by real position, not by the name suffix (D-005)
                // Unity's rotation about +X lowers the nose, about +Z lifts the right wing, about +Y turns right.
                yuzeyler.Add(new UcakGorseli.Yuzey
                {
                    parca = t, mentese = nokta, eksen = eksen,
                    gorev = ad.Contains("Aileron") ? UcakGorseli.Is.Kanatcik : ad.Contains("Elevator") ? UcakGorseli.Is.Irtifa : UcakGorseli.Is.Istikamet,
                    azami = ad.Contains("Aileron") ? (sag ? -20f : 20f) : ad.Contains("Elevator") ? -20f : -24f,
                });
            }
            var g = ucak.TryGetComponent(out UcakGorseli var_) ? var_ : ucak.AddComponent<UcakGorseli>();
            g.Kur(model, pervane, pb.center, Mathf.Max(pb.extents.x, pb.extents.y), v.disk, v.gorunmez, yuzeyler.ToArray());
            EditorUtility.SetDirty(g);
            Vector3[] dk = Parca("NU36_Control_Rudder").GetComponent<MeshFilter>().sharedMesh.vertices;
            Debug.Log("[Hafta123] dümen kenarı " + string.Join(" ", Enumerable.Range(0, 8).Select(i =>
            {
                float y0 = dk.Min(p => p.y), y1 = dk.Max(p => p.y), h = (y1 - y0) / 8f;
                Vector3[] d = dk.Where(p => p.y >= y0 + i * h - 0.02f && p.y <= y0 + (i + 1) * h + 0.02f).ToArray();
                return d.Length == 0 ? "-" : $"[{y0 + i * h:F2}: {d.Min(p => p.z):F2}..{d.Max(p => p.z):F2}]";
            })));
            Debug.Log($"[Hafta123] pervane göbeği {pb.center:F3}, yarıçap {Mathf.Max(pb.extents.x, pb.extents.y):F2}; " +
                      string.Join("; ", yuzeyler.Select(y => $"{y.parca.name} {y.mentese:F3} eksen {y.eksen:F2}")));
        }

        /// <summary>Hinge line of a control surface: through the front-most points of its two ends.</summary>
        public static void Mentese(Mesh mesh, bool dikey, out Vector3 nokta, out Vector3 eksen)
        {
            Vector3[] k = mesh.vertices;
            int e = dikey ? 1 : 0;
            float a = k.Min(p => p[e]), b = k.Max(p => p[e]), pay = (b - a) * 0.12f;
            Vector3 On(IEnumerable<Vector3> uc)
            {
                float z = uc.Max(p => p.z);
                Vector3[] on = uc.Where(p => p.z > z - 0.02f).ToArray();
                return on.Aggregate(Vector3.zero, (x, y) => x + y) / on.Length;
            }
            if (dikey) // the rudder's ends are rounded: its post is the front edge of the middle
            {
                eksen = Vector3.up;
                nokta = new Vector3(0f, (a + b) * 0.5f, k.Where(p => p.y > a + (b - a) * 0.3f && p.y < b - (b - a) * 0.3f).Max(p => p.z));
                return;
            }
            Vector3 p0 = On(k.Where(p => p[e] < a + pay)), p1 = On(k.Where(p => p[e] > b - pay));
            nokta = (p0 + p1) * 0.5f;
            eksen = (p1 - p0).normalized; // always towards +X or +Y
        }

        // ---- worksheet objects ------------------------------------------------------------

        // Balloon rigging in metres round the centre of the sphere (radius 3): load ring, ropes, basket, tether, winch.
        static Mesh BalonMeshi()
        {
            var m = new ManzaraMesh();
            var merkez = new Vector3(40f, 30f, 60f);
            float zemin = ManzaraUretici.Yukseklik(merkez.x, merkez.z) - merkez.y;
            const int N = 12;
            const float halka = -5.1f, sepet = -6.7f;
            Vector3 Uc(int i, float r, float y) => new Vector3(Mathf.Cos(i * 2f * Mathf.PI / N) * r, y, Mathf.Sin(i * 2f * Mathf.PI / N) * r);
            m.Slot = 0; // rope
            for (int i = 0; i < N; i++)
            {
                m.Boru(Uc(i, 2.83f, -1.05f), Uc(i, 0.62f, halka), 0.022f, 0.022f, 5, false);
                m.Boru(Uc(i, 0.62f, halka), Uc(i + 1, 0.62f, halka), 0.04f, 0.04f, 6, false);
            }
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24f, b = (i + 1) * Mathf.PI / 24f;
                m.Boru(new Vector3(Mathf.Cos(a) * 2.875f, -1.02f, Mathf.Sin(a) * 2.875f), new Vector3(Mathf.Cos(b) * 2.875f, -1.02f, Mathf.Sin(b) * 2.875f), 0.03f, 0.03f, 5, false);
            }
            foreach (Vector3 k in new[] { new Vector3(0.6f, 0f, 0.6f), new Vector3(-0.6f, 0f, 0.6f), new Vector3(0.6f, 0f, -0.6f), new Vector3(-0.6f, 0f, -0.6f) })
                m.Boru(new Vector3(k.x * 0.72f, halka, k.z * 0.72f), k + Vector3.up * (sepet + 0.5f), 0.018f, 0.018f, 5, false);
            // Tether, hanging in a slight curve.
            Vector3 bas = new Vector3(0f, sepet - 0.5f, 0f), son = new Vector3(3.4f, zemin + 0.75f, 2.2f), once = bas;
            for (int i = 1; i <= 14; i++)
            {
                float t = i / 14f;
                Vector3 p = Vector3.Lerp(bas, son, t) + new Vector3(0.9f, 0f, 0.6f) * (t * (1f - t) * 1.6f);
                m.Boru(once, p, 0.028f, 0.028f, 5, false);
                once = p;
            }
            m.Slot = 1; // wicker basket, open at the top
            foreach (int s in new[] { -1, 1 })
            {
                m.Kutu(new Vector3(0.6f * s, sepet, 0f), new Vector3(0.07f, 1.0f, 1.27f));
                m.Kutu(new Vector3(0f, sepet, 0.6f * s), new Vector3(1.27f, 1.0f, 0.07f));
                m.Boru(new Vector3(0.62f * s, sepet + 0.5f, -0.66f), new Vector3(0.62f * s, sepet + 0.5f, 0.66f), 0.055f, 0.055f, 8);
                m.Boru(new Vector3(-0.66f, sepet + 0.5f, 0.62f * s), new Vector3(0.66f, sepet + 0.5f, 0.62f * s), 0.055f, 0.055f, 8);
            }
            m.Kutu(new Vector3(0f, sepet - 0.48f, 0f), new Vector3(1.2f, 0.06f, 1.2f));
            m.Slot = 2; // winch
            var w = new Vector3(3.4f, zemin, 2.2f);
            m.Boru(w + new Vector3(-0.55f, 0.62f, 0f), w + new Vector3(0.55f, 0.62f, 0f), 0.30f, 0.30f, 14);
            foreach (int s in new[] { -1, 1 })
            {
                m.Boru(w + new Vector3(0.55f * s, 0.62f, 0f), w + new Vector3(0.62f * s, 0.62f, 0f), 0.46f, 0.46f, 16);
                m.Boru(w + new Vector3(0.7f * s, 0f, -0.6f), w + new Vector3(0.7f * s, 0.75f, 0f), 0.05f, 0.05f, 6);
                m.Boru(w + new Vector3(0.7f * s, 0f, 0.6f), w + new Vector3(0.7f * s, 0.75f, 0f), 0.05f, 0.05f, 6);
            }
            m.Kutu(w + new Vector3(0f, 0.02f, 0f), new Vector3(2.1f, 0.16f, 1.6f));
            m.Slot = 3; // ballast
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f + 0.4f;
                m.Yer = Matrix4x4.TRS(w + new Vector3(Mathf.Cos(a) * 1.75f, 0.10f, Mathf.Sin(a) * 1.55f), Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f), Vector3.one);
                m.Torba(new Vector3(0.34f, 0.13f, 0.20f), i);
            }
            m.Yer = Matrix4x4.identity;
            return m.Kaydet(KurbanDegil + "/Balon_Donanimi.asset");
        }

        // Emplacement round the cylinder (whose foot stands at −1): ring of sandbags open to the back, crates, mast.
        static Mesh MevziMeshi()
        {
            var m = new ManzaraMesh();
            var r = new System.Random(1936);
            float D(float a) => ((float)r.NextDouble() * 2f - 1f) * a;
            const float yaricap = 3.3f, zemin = -1f;
            m.Slot = 0; // bags
            for (int kat = 0; kat < 4; kat++)
            {
                float rk = yaricap - kat * 0.05f;
                int n = Mathf.RoundToInt(2f * Mathf.PI * rk / 0.60f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + (kat & 1) * 0.5f) * 360f / n;
                    if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 21f + kat * 2f) continue; // way in
                    m.Yer = Matrix4x4.TRS(Quaternion.Euler(0f, a, 0f) * new Vector3(D(0.03f), zemin + 0.10f + kat * 0.185f, rk + D(0.04f)),
                        Quaternion.Euler(D(3f), a + D(6f), D(3f)), Vector3.one);
                    m.Torba(new Vector3(0.335f, 0.122f, 0.205f), r.Next());
                }
            }
            m.Slot = 1; // crates and duckboard
            foreach ((Vector3 p, float d, Vector3 b) in new[] { (new Vector3(-2.0f, zemin + 0.22f, -0.9f), 24f, new Vector3(1.0f, 0.42f, 0.55f)), (new Vector3(-2.05f, zemin + 0.62f, -0.85f), 31f, new Vector3(0.95f, 0.36f, 0.5f)),
                         (new Vector3(2.0f, zemin + 0.22f, -1.1f), -38f, new Vector3(1.0f, 0.42f, 0.55f)) })
            {
                m.Yer = Matrix4x4.TRS(p, Quaternion.Euler(0f, d, 0f), Vector3.one);
                m.Kutu(Vector3.zero, b);
                foreach (float x in new[] { -0.38f, 0.38f }) m.Kutu(new Vector3(x * b.x, 0f, 0f), new Vector3(0.09f, b.y + 0.05f, b.z + 0.05f));
            }
            m.Yer = Matrix4x4.identity;
            for (int i = 0; i < 9; i++) m.Kutu(new Vector3(0f, zemin + 0.05f, -2.1f - i * 0.34f), new Vector3(1.1f + D(0.05f), 0.05f, 0.22f));
            m.Slot = 2; // radar mast behind the gun
            var dik = new Vector3(2.1f, zemin, 1.0f);
            m.Boru(dik, dik + Vector3.up * 3.3f, 0.07f, 0.05f, 8);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                m.Boru(dik + new Vector3(Mathf.Cos(a) * 0.9f, 0f, Mathf.Sin(a) * 0.9f), dik + Vector3.up * 1.7f, 0.03f, 0.03f, 6);
            }
            m.Kutu(dik + new Vector3(0f, 1.15f, 0f), new Vector3(0.42f, 0.55f, 0.32f));
            return m.Kaydet(KurbanDegil + "/Mevzi.asset");
        }

        static Mesh KundakMeshi()
        {
            var m = new ManzaraMesh();
            m.Boru(Vector3.zero, Vector3.up * 0.14f, 0.62f, 0.58f, 20);
            foreach (int s in new[] { -1, 1 })
            {
                m.Kutu(new Vector3(0.34f * s, 0.46f, 0.02f), new Vector3(0.07f, 0.68f, 0.42f));
                m.Kutu(new Vector3(0.62f * s, 0.62f, 0.38f), new Vector3(0.50f, 0.82f, 0.035f)); // shield halves
            }
            m.Kutu(new Vector3(0f, 0.18f, -0.62f), new Vector3(0.42f, 0.07f, 0.36f)); // seat
            m.Boru(new Vector3(0f, 0.08f, -0.62f), new Vector3(0f, 0.18f, -0.62f), 0.05f, 0.05f, 8);
            return m.Kaydet(KurbanDegil + "/Kundak.asset");
        }

        static Mesh NamluMeshi()
        {
            var m = new ManzaraMesh();
            m.Boru(new Vector3(-0.36f, 0f, 0f), new Vector3(0.36f, 0f, 0f), 0.06f, 0.06f, 10);
            foreach (int s in new[] { -1, 1 })
            {
                var x = new Vector3(0.15f * s, 0f, 0f);
                m.Kutu(x + new Vector3(0f, 0.01f, -0.10f), new Vector3(0.15f, 0.20f, 0.80f));
                m.Boru(x + Vector3.forward * 0.28f, x + Vector3.forward * 1.35f, 0.062f, 0.055f, 12);
                m.Boru(x + Vector3.forward * 1.35f, x + Vector3.forward * 2.25f, 0.032f, 0.028f, 10);
                m.Boru(x + Vector3.forward * 2.25f, x + Vector3.forward * 2.45f, 0.034f, 0.058f, 10);
                m.Boru(x + new Vector3(0.13f * s, 0.08f, -0.02f), x + new Vector3(0.21f * s, 0.08f, -0.02f), 0.17f, 0.17f, 14); // drums
            }
            return m.Kaydet(KurbanDegil + "/Namlu.asset");
        }

        internal static GameObject Cocuk(Transform ust, string ad, Mesh mesh, params Material[] m)
        {
            Transform t = ust.Find(ad);
            GameObject go = t != null ? t.gameObject : new GameObject(ad);
            go.transform.SetParent(ust, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            if (mesh != null)
            {
                (go.TryGetComponent(out MeshFilter f) ? f : go.AddComponent<MeshFilter>()).sharedMesh = mesh;
                (go.TryGetComponent(out MeshRenderer r) ? r : go.AddComponent<MeshRenderer>()).sharedMaterials = m;
            }
            return go;
        }

        // ---- scene ------------------------------------------------------------------------

        static void Sahne(string yol, Varliklar v)
        {
            Scene sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            GameObject[] kokler = sahne.GetRootGameObjects();
            GameObject Kok(string ad) => kokler.Single(g => g.name == ad);
            GameObject ucak = Kok("Uçak"), balon = Kok("Balon"), mevzi = Kok("Uçaksavar");
            Camera kamera = Kok("Main Camera").GetComponent<Camera>();
            Light gunes = kokler.Select(g => g.GetComponent<Light>()).Single(l => l != null && l.type == LightType.Directional);

            GameObject arazi = kokler.FirstOrDefault(g => g.name == AraziAdi) ?? new GameObject(AraziAdi);
            Cevre(sahne, v, ucak.transform, kamera, gunes, arazi, Yollar());

            Ucak(ucak, v);
            BalonVeMevzi(balon, mevzi, v);

            EditorSceneManager.MarkSceneDirty(sahne);
            if (!EditorSceneManager.SaveScene(sahne)) throw new System.InvalidOperationException("Saving failed: " + yol);
        }

        /// <summary>What a week with its own country changes in the common scenery.</summary>
        internal sealed class CevreAyari
        {
            public Material arazi, su;
            public float parca = 256f, uzakParca = 768f, enUzakParca = 3072f;
            public int hucre = 32;
            public bool carpisici = true;            // false: the level has its own ground collider
            public bool isikKoru;                    // light, sky, fog, image settings and camera stay the scene's own (night)
            public float gunesAzimut = float.NaN;
            public System.Action<ManzaraOrtami> ortam;
            public System.Action<ManzaraYeri> yer;
            public VolumeProfile profil;
        }

        /// <summary>
        /// Light, sky, air, land, far rings, plants, water and camera of the daylight scenery. <paramref name="arazi"/> gets
        /// or keeps the <see cref="SonsuzArazi"/>; a week with its own country passes <paramref name="a"/>.
        /// </summary>
        internal static GameObject Cevre(Scene sahne, Varliklar v, Transform hedef, Camera kamera, Light gunes, GameObject arazi, ManzaraOrtami.Yol[] yollar, CevreAyari a = null)
        {
            a ??= new CevreAyari();
            GameObject[] kokler = sahne.GetRootGameObjects();
            float azimut = float.IsNaN(a.gunesAzimut) ? ManzaraVarliklari.GunesAzimut : a.gunesAzimut;

            // Light
            if (!a.isikKoru)
            {
            gunes.transform.rotation = Quaternion.Euler(ManzaraVarliklari.GunesYukseklik, azimut + 180f, 0f);
            gunes.useColorTemperature = false;
            gunes.color = ManzaraVarliklari.GunesRengi;
            gunes.intensity = ManzaraVarliklari.GunesSiddeti;
            gunes.shadows = LightShadows.Soft;
            gunes.shadowStrength = 1f;
            RenderSettings.sun = gunes;
            }
            Material gok = a.isikKoru ? RenderSettings.skybox : azimut == ManzaraVarliklari.GunesAzimut ? v.gok : ManzaraVarliklari.Gokyuzu(azimut);
            RenderSettings.skybox = gok;

            // Scenery root
            GameObject cevre = kokler.FirstOrDefault(g => g.name == CevreAdi) ?? new GameObject(CevreAdi);
            cevre.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (a.yer != null)
            {
                var yer = cevre.TryGetComponent(out ManzaraYeri y0) ? y0 : cevre.AddComponent<ManzaraYeri>();
                a.yer(yer);
                EditorUtility.SetDirty(yer);
            }
            GameObject su = Cocuk(cevre.transform, "Su", v.suMesh, a.su != null ? a.su : v.su);
            su.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var ortam = cevre.TryGetComponent(out ManzaraOrtami o) ? o : cevre.AddComponent<ManzaraOrtami>();
            ortam.Varsayilan();
            ortam.Su = su.transform;
            ortam.Gurultu = ManzaraVarliklari.Doku("Gurultu.png");
            ortam.Yollar = yollar;
            a.ortam?.Invoke(ortam);
            su.transform.localPosition = new Vector3(0f, ortam.SuKotu, 0f);
            ortam.Uygula();
            Cubemap yansima = !a.isikKoru && azimut == ManzaraVarliklari.GunesAzimut ? v.yansima != null ? v.yansima : v.yansima = ManzaraVarliklari.Yansima(v.gok) : ManzaraVarliklari.Yansima(gok);
            ortam.Yansima = yansima;
            ortam.Uygula();
            EditorUtility.SetDirty(ortam);

            Material araziMalzemesi = a.arazi != null ? a.arazi : v.arazi;
            arazi.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var sonsuz = arazi.TryGetComponent(out SonsuzArazi s) ? s : arazi.AddComponent<SonsuzArazi>();
            sonsuz.Hedef = hedef;
            sonsuz.Materyal = araziMalzemesi;
            sonsuz.Manzara = true;
            var so = new SerializedObject(sonsuz);
            so.FindProperty("hucre").intValue = a.hucre;
            so.FindProperty("carpisici").boolValue = a.carpisici;
            so.FindProperty("chunkBoyutu").floatValue = a.parca;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject uzak = Cocuk(cevre.transform, "Uzak Arazi", null);
            var ua = uzak.TryGetComponent(out UzakArazi u) ? u : uzak.AddComponent<UzakArazi>();
            ua.Yakin = sonsuz;
            ua.Materyal = araziMalzemesi;
            var uso = new SerializedObject(ua);
            uso.FindProperty("halkalar").GetArrayElementAtIndex(0).FindPropertyRelative("karo").floatValue = a.uzakParca;
            uso.FindProperty("halkalar").GetArrayElementAtIndex(1).FindPropertyRelative("karo").floatValue = a.enUzakParca;
            uso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ua);
            GameObject bitki = Cocuk(cevre.transform, "Bitki Ortusu", null);
            var bo = bitki.TryGetComponent(out BitkiOrtusu b) ? b : bitki.AddComponent<BitkiOrtusu>();
            bo.Hedef = hedef;
            bo.Turler = v.bitkiler;
            EditorUtility.SetDirty(bo);

            if (a.isikKoru)
                return cevre;
            GameObject hacim = Cocuk(cevre.transform, "Goruntu Ayari", null);
            var vol = hacim.TryGetComponent(out Volume vv) ? vv : hacim.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = a.profil != null ? a.profil : v.profil;

            // Ambient, reflections and the haze of standard materials (the scenery shaders have their own).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ortam.Gok.gamma;
            RenderSettings.ambientEquatorColor = ortam.Yan.gamma;
            RenderSettings.ambientGroundColor = ortam.Zemin.gamma;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = yansima;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 1f / ortam.Gorus;
            RenderSettings.fogColor = ortam.Hava.gamma;

            // Camera: only what it shows, not where it stands.
            kamera.farClipPlane = KameraFar;
            kamera.clearFlags = CameraClearFlags.Skybox;
            kamera.allowHDR = true;
            kamera.allowMSAA = true;
            var ek = kamera.TryGetComponent(out UniversalAdditionalCameraData e) ? e : kamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            ek.renderPostProcessing = true;
            ek.antialiasing = AntialiasingMode.None; // MSAA 4 with alpha-to-coverage (ManzaraOrtami); SMAA on top made saw teeth
            ek.dithering = true;
            return cevre;
        }

        internal static void BalonVeMevzi(GameObject balon, GameObject mevzi, Varliklar v)
        {
            balon.GetComponent<MeshRenderer>().sharedMaterial = v.balon;
            GameObject donanim = Cocuk(balon.transform, BalonDonanimi, v.balonDonanim, v.halat, v.hasir, v.koyuCelik, v.torba);
            donanim.transform.localScale = Vector3.one / balon.transform.localScale.x;

            mevzi.GetComponent<MeshRenderer>().sharedMaterial = v.celik;
            Cocuk(mevzi.transform, MevziDonanimi, v.mevzi, v.torba, v.ahsap, v.celik);
            GameObject kundak = Cocuk(mevzi.transform, "Kundak", v.kundak, v.celik);
            kundak.transform.localPosition = new Vector3(0f, 1f, 0f);
            GameObject namlu = Cocuk(kundak.transform, "Namlu", v.namlu, v.koyuCelik);
            namlu.transform.localPosition = new Vector3(0f, 0.72f, 0.02f);
            namlu.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            var rg = mevzi.TryGetComponent(out RadarGorseli g) ? g : mevzi.AddComponent<RadarGorseli>();
            rg.Kur(v.radar, kundak.transform, namlu.transform);
            EditorUtility.SetDirty(rg);
        }

        // Trodden ground round the gun and the winch, and a cart track that passes both and leaves the clearing.
        internal static ManzaraOrtami.Yol Y(float x0, float z0, float x1, float z1, float g, float k) =>
            new ManzaraOrtami.Yol { bas = new Vector2(x0, z0), son = new Vector2(x1, z1), genislik = g, kenar = k };

        internal static ManzaraOrtami.Yol[] Yollar()
        {
            return new[]
            {
                Y(0f, 0f, 0f, 0f, 4.6f, 1.6f), Y(43.4f, 62.2f, 43.4f, 62.2f, 3.4f, 1.5f), Y(0f, -4f, -1f, -13f, 1.1f, 0.7f),
                Y(-1f, -13f, 16f, -4f, 1.5f, 0.7f), Y(16f, -4f, 28f, 18f, 1.5f, 0.7f), Y(28f, 18f, 37f, 44f, 1.5f, 0.7f), Y(37f, 44f, 41f, 60f, 1.5f, 0.8f),
                Y(-1f, -13f, -34f, -22f, 1.5f, 0.7f), Y(-34f, -22f, -82f, -20f, 1.5f, 0.7f), Y(-82f, -20f, -150f, -52f, 1.5f, 0.8f), Y(41f, 60f, 62f, 96f, 1.5f, 0.8f), Y(62f, 96f, 118f, 150f, 1.5f, 0.8f),
            };
        }
    }
}
