using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NU36.Editor
{
    /// <summary>
    /// The look of Hafta 7 (Rota07, night), Hafta 8 (Bolum4_KursunDaglari) and Hafta 9–12 (Bolum5_KartalGecidi), user request
    /// 2026-12-27: the same land, but drawn by the scenery system (rock, forest, water, haze), with real surfaces on the
    /// buildings and guns. Terrain colliders, positions, scripts and worksheet values stay. Safe to run again; after a rebuild
    /// of Lab 7–11 run it last.
    /// Batch mode: -executeMethod NU36.Editor.Hafta789Gorsel.Uygula (or Gece / Daglar / Gecit for one scene)
    /// </summary>
    public static class Hafta789Gorsel
    {
        static Hafta123Gorsel.Varliklar v;
        static GameObject[] kokler;
        static GameObject Kok(string ad) => kokler.Single(g => g.name == ad);

        [MenuItem("NU36/Görsel/Hafta 7–12 Görünümünü Uygula")]
        public static void Uygula() => Calistir(Hafta7, Hafta8, Hafta9);
        public static void Gece() => Calistir(Hafta7);
        public static void Daglar() => Calistir(Hafta8);
        public static void Gecit() => Calistir(Hafta9);

        static void Calistir(params System.Action[] isler)
        {
            bool tamam = false;
            try
            {
                v = Hafta123Gorsel.VarliklariHazirla();
                YapiMalzemeleri.Uygula();
                ZirhMalzemeleri();
                foreach (System.Action i in isler) i();
                AssetDatabase.SaveAssets();
                tamam = true;
                Debug.Log("[Gorsel] Hafta 7–12 güncellendi.");
            }
            catch (System.Exception e) { Debug.LogException(e); }
            finally { ManzaraUretici.Harita = null; }
            if (Application.isBatchMode) EditorApplication.Exit(tamam ? 0 : 1);
        }

        // ---- shared -------------------------------------------------------------------------

        static Scene Ac(string yol)
        {
            Scene s = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            kokler = s.GetRootGameObjects();
            return s;
        }

        static void Kaydet(Scene s)
        {
            EditorSceneManager.MarkSceneDirty(s);
            if (!EditorSceneManager.SaveScene(s)) throw new System.InvalidOperationException("Saving failed: " + s.path);
        }

        static Light Gunes() => kokler.Select(g => g.GetComponent<Light>()).Single(l => l != null && l.type == LightType.Directional);

        /// <summary>The object that carries the drawn land (its colliders come from the level's own terrain).</summary>
        static GameObject AraziNesnesi()
        {
            GameObject cevre = kokler.FirstOrDefault(g => g.name == Hafta123Gorsel.CevreAdi);
            if (cevre == null)
            {
                cevre = new GameObject(Hafta123Gorsel.CevreAdi);
                kokler = kokler.Append(cevre).ToArray();
            }
            return Hafta123Gorsel.Cocuk(cevre.transform, "Yakin Arazi", null);
        }

        static void Gizle(Transform t)
        {
            if (t != null && t.TryGetComponent(out Renderer r)) r.enabled = false;
        }

        static GameObject Yerlestir(Transform ust, string ad, Mesh mesh, params Material[] m)
        {
            GameObject g = Hafta123Gorsel.Cocuk(ust, ad, mesh, m);
            g.layer = ust.gameObject.layer;
            return g;
        }

        /// <summary>Sandbag ring, carriage and twin barrels in place of the cubes; what turns and fires stays the same object.</summary>
        static void Top(Transform t)
        {
            foreach (Transform c in t) if (c.name == "Kum Torbasi" || c.name == "Kaide") Gizle(c);
            Transform namlu = t.Find("Namlu");
            foreach (Transform c in namlu) if (c.name == "Boru" || c.name == "Kalkan") Gizle(c);
            Yerlestir(t, "Donanim", v.mevzi, v.torba, v.ahsap, v.celik).transform.localPosition = Vector3.up;   // its foot is at −1
            float y = namlu.localPosition.y - 0.72f;
            GameObject ayak = Yerlestir(t, "Ayak", Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"), v.celik);
            ayak.transform.localPosition = new Vector3(0f, y * 0.5f, 0f);
            ayak.transform.localScale = new Vector3(0.85f, y * 0.5f, 0.85f);
            GameObject kundak = Yerlestir(t, "Kundak", v.kundak, v.celik);
            kundak.transform.localPosition = new Vector3(0f, y, 0f);
            var d = kundak.TryGetComponent(out KundakDonusu k) ? k : kundak.AddComponent<KundakDonusu>();
            d.Namlu = namlu;
            EditorUtility.SetDirty(d);
            Yerlestir(namlu, "Namlular", v.namlu, v.koyuCelik);
        }

        static IEnumerable<Transform> Toplar() => kokler.SelectMany(g => g.GetComponentsInChildren<UcaksavarMevzii>(true)).Select(u => u.transform);

        // The tank model's own materials sit inside the FBX and cannot be edited: the same five colours with a surface.
        static readonly Dictionary<string, Material> zirh = new Dictionary<string, Material>();
        static void ZirhMalzemeleri()
        {
            zirh.Clear();
            Material Z(string ad, Color renk, float metal, float parlak, float pas) => ManzaraVarliklari.Malzeme("Zirh_" + ad, "NU36/YapiYuzeyi", m =>
            {
                m.SetColor("_BaseColor", renk);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", parlak);
                m.SetTexture("_Gurultu", ManzaraVarliklari.Doku("Gurultu.png"));
                m.EnableKeyword("_YAPI_BOYA");
                m.SetFloat("_Kir", 0.75f);
                m.SetFloat("_Pas", pas);
                m.SetFloat("_Boyut", 0.45f);
            });
            Color C(float r, float g, float b) => ManzaraVarliklari.C(r, g, b);
            zirh["Main"] = Z("Main", C(0.064f, 0.068f, 0.035f), 0.05f, 0.30f, 0.15f);
            zirh["Main_Light"] = Z("Main_Light", C(0.088f, 0.088f, 0.050f), 0.05f, 0.28f, 0.15f);
            zirh["Main_Dark"] = Z("Main_Dark", C(0.038f, 0.042f, 0.025f), 0.05f, 0.30f, 0.2f);
            zirh["Main_Details"] = Z("Main_Details", C(0.055f, 0.054f, 0.050f), 0.6f, 0.45f, 0.3f);
            zirh["Wheels"] = Z("Wheels", C(0.040f, 0.038f, 0.035f), 0.3f, 0.35f, 0.4f);
        }

        static int Zirhla(GameObject kok)
        {
            int n = 0;
            foreach (MeshRenderer r in kok.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith("Tank_")) continue;
                Material[] m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && zirh.TryGetValue(m[i].name.Replace("Zirh_", ""), out Material z)) { m[i] = z; n++; }
                r.sharedMaterials = m;
                EditorUtility.SetDirty(r);
            }
            return n;
        }

        static void PrefabiZirhla(string yol)
        {
            GameObject g = PrefabUtility.LoadPrefabContents(yol);
            int n = Zirhla(g);
            if (n > 0) PrefabUtility.SaveAsPrefabAsset(g, yol);
            PrefabUtility.UnloadPrefabContents(g);
            Debug.Log($"[Gorsel] {yol}: {n} tank surfaces");
        }

        static Vector3 Daire(Vector3 p, float r) => new Vector3(p.x, p.z, r);

        // ---- Hafta 7: night -------------------------------------------------------------------

        static void Hafta7()
        {
            Scene s = Ac("Assets/Scenes/Rota07.unity");
            GameObject ucak = Kok("Uçak");
            var gece = Kok("Gece Arazisi").GetComponent<GeceArazisi>();
            gece.Cizim = false;
            EditorUtility.SetDirty(gece);
            Gizle(Kok("Nehir Suyu").transform);

            // A clear moon over the mist: dark, but the land can be read. Safak starts from these values.
            Light ay = Gunes();
            ay.intensity = 0.95f;
            ay.color = new Color(0.60f, 0.72f, 1f);
            ay.shadowStrength = 0.85f;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.55f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.33f, 0.39f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.145f, 0.16f, 0.19f);
            RenderSettings.fogColor = new Color(0.105f, 0.135f, 0.19f);
            Material gok = RenderSettings.skybox;
            gok.SetColor("_Ufuk", RenderSettings.fogColor);
            gok.SetColor("_Tepe", new Color(0.055f, 0.085f, 0.17f));
            gok.SetFloat("_YildizParlakligi", 3.4f);
            gok.SetFloat("_YildizYogunlugu", 0.07f);
            gok.SetFloat("_Hale", 1f);
            EditorUtility.SetDirty(gok);

            var kose = new Vector2(-GeceHaritasi.YarimBoyut, -GeceHaritasi.YarimBoyut);
            GeceHaritasi.YolUzakligi(0f, 0f);
            Vector2[] tesis = { new Vector2(-1190f, -465f), new Vector2(-1235f, -440f), new Vector2(-1035f, -480f) };
            Texture2D ortu = OrtuHaritasi.Yaz("Ortu_Gece", kose, GeceHaritasi.Boyut, (x, z, _) =>
            {
                float yol = OrtuHaritasi.Ic(GeceHaritasi.YolUzakligi(x, z), 2.6f, 2.4f);
                float avlu = 0.75f * OrtuHaritasi.Ic(GeceHaritasi.KoyUzakligi(x, z), 38f, 45f);
                avlu = Mathf.Max(avlu, OrtuHaritasi.Ic(GeceHaritasi.MevziUzakligi(x, z), 6f, 5f));
                foreach (Vector2 t in tesis) avlu = Mathf.Max(avlu, 0.7f * OrtuHaritasi.Ic(Vector2.Distance(t, new Vector2(x, z)), 55f, 30f));
                float kum = OrtuHaritasi.Ic(GeceHaritasi.NehirUzakligi(x, z), 47f, 9f);
                return new Color(yol, kum, avlu * (1f - yol), GeceHaritasi.Tarla(x, z));
            });
            Material arazi = ManzaraVarliklari.Arazi("Arazi_Gece", m => Ortule(m, ortu, kose, GeceHaritasi.Boyut, new Vector4(110f, 270f, 0f, 0f), 560f));
            Material su = ManzaraVarliklari.Su("Su_Gece", m => { m.SetFloat("_Kirilma", 0f); m.SetFloat("_Kopukler", 0f); });

            GameObject cevre = Hafta123Gorsel.Cevre(s, v, ucak.transform, Kok("Main Camera").GetComponent<Camera>(), Gunes(), AraziNesnesi(), new ManzaraOrtami.Yol[0], new Hafta123Gorsel.CevreAyari
            {
                arazi = arazi, su = su, parca = 256f, uzakParca = 768f, enUzakParca = 3072f, hucre = 16, carpisici = false, isikKoru = true,
                yer = y => { y.Turu = ManzaraYeri.Tur.GeceGorevi; y.Gece = gece; ManzaraUretici.Harita = y.Kur(); },
                ortam = o => { o.SahneyiIzle = true; o.SuKotu = GeceHaritasi.SuSeviyesi; o.BulutGolgesi = 0f; o.GolgeMesafesi = 320f; }
            });
            _ = cevre;
            Hafta123Gorsel.Ucak(ucak, v);
            foreach (Transform t in Toplar()) Top(t);

            Transform kulak = kokler.SelectMany(g => g.GetComponentsInChildren<SesDinleyici>(true)).Single().transform;
            foreach (Transform c in kulak) if (c.name == "Kum Torbasi" || c.name == "Koltuk" || c.name == "Mil") Gizle(c);
            foreach (Renderer r in kulak.Find("Cerceve").GetComponentsInChildren<Renderer>()) r.enabled = false;
            GameObject dinleyici = Yerlestir(kulak, "Donanim", HaftaYapilari.Dinleyici(), v.celik, v.koyuCelik, v.ahsap);
            dinleyici.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            GameObject siper = Yerlestir(kulak, "Siper", v.mevzi, v.torba, v.ahsap, v.celik);
            siper.transform.localPosition = Vector3.up * 1.3f;
            siper.transform.localScale = Vector3.one * 1.3f;
            Kaydet(s);
        }

        static void Ortule(Material m, Texture2D ortu, Vector2 kose, float boyut, Vector4 kaya, float kar, float tas = 1f)
        {
            foreach (string r in new[] { "_TasRenk", "_TasRenk2" }) m.SetColor(r, (m.GetColor(r).linear * tas).gamma);
            m.SetTexture("_Ortu", ortu);
            m.SetFloat("_OrtuVar", 1f);
            m.EnableKeyword("_ORTU");
            m.SetVector("_OrtuAlan", new Vector4(kose.x, kose.y, 1f / boyut, 0f));
            m.SetVector("_DagKaya", kaya);
            m.SetFloat("_KarSiniri", kar);
        }

        // ---- Hafta 8: mountains -----------------------------------------------------------------

        /// <summary>The Unity Terrain keeps its collider, its data and its place as the active terrain (GPS); it is no longer drawn.</summary>
        static Terrain AraziyiSakla(string ad)
        {
            var t = Kok(ad).GetComponent<Terrain>();
            t.drawHeightmap = false;
            t.drawTreesAndFoliage = false;
            EditorUtility.SetDirty(t);
            return t;
        }

        static void VolumuKapat()
        {
            foreach (Volume h in kokler.Where(g => g.name == "Gunduz Volume").Select(g => g.GetComponent<Volume>())) h.enabled = false;
        }

        static void Hafta8()
        {
            Scene s = Ac("Assets/Scenes/Bolum4_KursunDaglari.unity");
            GameObject ucak = Kok("Uçak");
            Terrain t = AraziyiSakla("Kursun Daglari Arazisi");
            Gizle(Kok("Nehir Suyu").transform);
            VolumuKapat();
            var sutun = AssetDatabase.LoadAssetAtPath<Material>("Assets/Bolum4/Malzemeler/TrenIsikSutunu.mat");
            sutun.shader = Shader.Find("NU36/IsaretIsigi");
            sutun.SetColor("_Renk", new Color(0.45f, 1.7f, 0.6f, 1f));
            sutun.SetFloat("_Guc", 0.5f);
            sutun.SetFloat("_Kenar", 1.2f);
            sutun.SetFloat("_Akis", 0.35f);
            sutun.SetVector("_Boy", new Vector4(-1.02f, -0.96f, 0.1f, 1f));
            sutun.renderQueue = 3010;
            EditorUtility.SetDirty(sutun);

            var kose = new Vector2(KursunDaglariHaritasi.AraziKosesi.x, KursunDaglariHaritasi.AraziKosesi.z);
            float boyut = KursunDaglariHaritasi.AraziBoyutu;
            RayEgrisi e = KursunDaglariHaritasi.Egri;
            Vector2 E(float u) { Vector3 p = e.Nokta(u); return new Vector2(p.x, p.z); }
            float[] ray = OrtuHaritasi.Uzaklik(kose, boyut, E, e.Uzunluk, 34f);
            float[] kalkis = OrtuHaritasi.Uzaklik(kose, boyut, E, 250f, 34f);
            float[] varis = OrtuHaritasi.Uzaklik(kose, boyut, u => E(e.Uzunluk - 320f + u), 320f, 44f);
            Vector3[] mevzi = kokler.SelectMany(g => g.GetComponentsInChildren<Susturulabilir>(true)).Where(q => q.Tur != DusmanTuru.Ucak).Select(q => q.transform.position).ToArray();
            Texture2D ortu = OrtuHaritasi.Yaz("Ortu_Kursun", kose, boyut, (x, z, k) =>
            {
                float toprak = Mathf.Max(0.8f * OrtuHaritasi.Ic(kalkis[k], 16f, 14f), 0.8f * OrtuHaritasi.Ic(varis[k], 26f, 16f));
                foreach (Vector3 m in mevzi)
                {
                    float dx = x - m.x, dz = z - m.z;
                    if (dx * dx + dz * dz < 200f) toprak = Mathf.Max(toprak, OrtuHaritasi.Ic(Mathf.Sqrt(dx * dx + dz * dz), 6f, 5f));
                }
                return new Color(OrtuHaritasi.Ic(ray[k], 2.7f, 2.2f), 0f, toprak, 0f);
            });
            Material arazi = ManzaraVarliklari.Arazi("Arazi_Kursun", m => Ortule(m, ortu, kose, boyut, new Vector4(60f, 330f, 0f, 0f), 880f, 0.88f));
            Material su = ManzaraVarliklari.Su("Su_Kursun", m => { m.SetFloat("_Kirilma", 0f); m.SetFloat("_Kopukler", 0f); });
            ManzaraOrtami.Yol[] yollar =
            {
                Hafta123Gorsel.Y(-1650f, -1135f, -1420f, -1080f, 2.4f, 1f), Hafta123Gorsel.Y(-1420f, -1080f, -1180f, -1000f, 2.4f, 1f), Hafta123Gorsel.Y(-1180f, -1000f, -1014f, -965f, 2.4f, 1f),
            };
            Hafta123Gorsel.Cevre(s, v, ucak.transform, Kok("Main Camera").GetComponent<Camera>(), Gunes(), AraziNesnesi(), yollar, new Hafta123Gorsel.CevreAyari
            {
                arazi = arazi, su = su, parca = 250f, uzakParca = 750f, enUzakParca = 3000f, hucre = 32, carpisici = false, gunesAzimut = 190f,
                yer = y =>
                {
                    y.Turu = ManzaraYeri.Tur.KursunDaglari;
                    y.Arazi = t;
                    var acik = mevzi.Select(m => Daire(m, 16f)).ToList();
                    foreach (string ad in new[] { "Kalkis Istasyonu", "Guvenli Bolge", "Us" })
                        foreach (Renderer r in Kok(ad).GetComponentsInChildren<Renderer>())
                            if (!r.name.Contains("Cizgi") && r.name != "Esik" && r.name != "Pist") acik.Add(Daire(r.bounds.center, Mathf.Min(r.bounds.extents.magnitude, 60f) + 8f));
                    y.Acik = acik.ToArray();
                    ManzaraUretici.Harita = y.Kur();
                },
                ortam = o => { o.SuKotu = KursunDaglariHaritasi.SuSeviyesi; o.HavaYuksekligi = 1500f; }
            });
            Hafta123Gorsel.Ucak(ucak, v);
            foreach (Transform m in Toplar()) Top(m);
            foreach (GameObject g in kokler) Zirhla(g);
            Kaydet(s);
        }

        // ---- Hafta 9–12: the pass and the bay --------------------------------------------------------

        static void Hafta9()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Bolum4/Prefablar", "Assets/Bolum5/Prefablar" }))
            {
                string yol = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(yol).GetComponentsInChildren<MeshRenderer>(true).Any(r => r.name.StartsWith("Tank_"))) PrefabiZirhla(yol);
            }
            Scene s = Ac("Assets/Scenes/Bolum5_KartalGecidi.unity");
            GameObject ucak = Kok("Uçak");
            Terrain t = AraziyiSakla("Kartal Gecidi Arazisi");
            Gizle(Kok("Deniz").transform);
            VolumuKapat();

            var kose = new Vector2(KartalGecidiHaritasi.AraziKosesi.x, KartalGecidiHaritasi.AraziKosesi.z);
            float boyut = KartalGecidiHaritasi.AraziBoyutu;
            Vector3 top = KartalGecidiHaritasi.ToplanmaMerkezi;
            _ = KartalGecidiHaritasi.Gecit.Uzunluk;   // cached before the parallel rows
            Texture2D ortu = OrtuHaritasi.Yaz("Ortu_Kartal", kose, boyut, (x, z, _) =>
            {
                float ds = KartalGecidiHaritasi.DenizUzakligi(x, z), kum = 0f;
                if (ds > -170f && ds < 260f)
                {
                    float kenar = KartalGecidiHaritasi.KumsalGenisligi - 14f + 26f * AraziUretici.Fbm(x / 47f, z / 47f, 3, 811u);
                    float y = KartalGecidiHaritasi.Yukseklik(x, z);
                    kum = OrtuHaritasi.Ic(-ds, kenar, 22f) * OrtuHaritasi.Ic(y, 7f, 6f);
                }
                float toprak = 0.7f * OrtuHaritasi.Ic(Vector2.Distance(new Vector2(x, z), new Vector2(top.x, top.z)), 34f, 30f);
                return new Color(0f, kum, toprak, 0f);
            });
            Material arazi = ManzaraVarliklari.Arazi("Arazi_Kartal", m => Ortule(m, ortu, kose, boyut, new Vector4(60f, 360f, 0f, 0f), 930f, 0.74f));
            Material su = ManzaraVarliklari.Su("Su_Kartal", m => { m.SetFloat("_Kirilma", 0.9f); m.SetFloat("_Kopukler", 0.45f); });
            Hafta123Gorsel.Cevre(s, v, ucak.transform, Kok("Main Camera").GetComponent<Camera>(), Gunes(), AraziNesnesi(), new ManzaraOrtami.Yol[0], new Hafta123Gorsel.CevreAyari
            {
                arazi = arazi, su = su, parca = 250f, uzakParca = 750f, enUzakParca = 3000f, hucre = 32, carpisici = false, gunesAzimut = 265f,
                yer = y =>
                {
                    y.Turu = ManzaraYeri.Tur.KartalGecidi;
                    y.Arazi = t;
                    y.Acik = new[] { Daire(top, 70f) };
                    ManzaraUretici.Harita = y.Kur();
                },
                ortam = o => { o.SuKotu = KartalGecidiHaritasi.DenizSeviyesi; o.HavaYuksekligi = 1500f; }
            });
            Hafta123Gorsel.Ucak(ucak, v);
            foreach (GameObject g in kokler) Zirhla(g);
            int sira = 0;
            foreach (Transform k in Kok(Lab10SceneBuilder.KokAdi).transform.Cast<Transform>().Where(q => q.name == "Kayalik").ToArray()) Kayalik(k, ++sira, arazi);
            Kaydet(s);
        }

        /// <summary>One weathered mass of cliff rock over the five simple rocks of a stack. Its outline is measured from their
        /// colliders, which stay, so what stops an aircraft is what is seen (within a few metres).</summary>
        static void Kayalik(Transform k, int no, Material kaya)
        {
            const int Kat = 56, Dilim = 96;
            Physics.SyncTransforms();
            MeshCollider[] parca = k.GetComponentsInChildren<MeshCollider>().Where(c => c.name == "Kaya").ToArray();
            Bounds b = parca[0].bounds;
            foreach (MeshCollider c in parca) b.Encapsulate(c.bounds);
            var eksen = new Vector2(parca[0].bounds.center.x, parca[0].bounds.center.z);
            float dip = KartalGecidiHaritasi.DenizSeviyesi - 12f, tepe = b.max.y - 0.5f;
            var yari = new float[Kat, Dilim];
            for (int i = 0; i < Kat; i++)
                for (int j = 0; j < Dilim; j++)
                {
                    float a = j * 2f * Mathf.PI / Dilim, y = Mathf.Lerp(Mathf.Max(dip, b.min.y + 0.5f), tepe, i / (Kat - 1f));
                    var yon = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    var isin = new Ray(new Vector3(eksen.x, y, eksen.y) + yon * 300f, -yon);
                    foreach (MeshCollider c in parca)
                        if (c.Raycast(isin, out RaycastHit v2, 300f)) yari[i, j] = Mathf.Max(yari[i, j], 300f - v2.distance);
                }
            for (int tur = 0; tur < 3; tur++)
            {
                var y2 = new float[Kat, Dilim];
                for (int i = 0; i < Kat; i++)
                    for (int j = 0; j < Dilim; j++)
                        y2[i, j] = 0.4f * yari[i, j] + 0.2f * (yari[i, (j + 1) % Dilim] + yari[i, (j + Dilim - 1) % Dilim]) + 0.1f * (yari[Mathf.Min(i + 1, Kat - 1), j] + yari[Mathf.Max(i - 1, 0), j]);
                yari = y2;
            }
            var yer = new List<Vector3>();
            var uc = new List<int>();
            for (int i = 0; i < Kat; i++)
                for (int j = 0; j < Dilim; j++)
                {
                    float a = j * 2f * Mathf.PI / Dilim, t = i / (Kat - 1f), y = Mathf.Lerp(dip, tepe, t), r = yari[i, j], sx = Mathf.Sin(a), sz = Mathf.Cos(a);
                    // Upright ribs and gullies, level beds of harder rock.
                    float oluk = AraziUretici.Fbm(sx * 3.1f + 40f * no, sz * 3.1f + y / 90f, 4, 911u) - 0.5f;
                    float tabaka = AraziUretici.Fbm(y / 11f + 7f * no, a < Mathf.PI ? a * 0.6f : (2f * Mathf.PI - a) * 0.6f, 3, 317u) - 0.5f;
                    r = Mathf.Max(0f, r + Mathf.Min(1f, r / 20f) * (13f * oluk + 7f * tabaka));
                    yer.Add(new Vector3(sx * r, y, sz * r));
                    if (i == 0) continue;
                    int p = i * Dilim + j, q = i * Dilim + (j + 1) % Dilim;
                    uc.AddRange(new[] { p - Dilim, q - Dilim, q, p - Dilim, q, p });
                }
            yer.Add(new Vector3(0f, tepe + 1.5f, 0f));
            for (int j = 0; j < Dilim; j++) uc.AddRange(new[] { (Kat - 1) * Dilim + j, (Kat - 1) * Dilim + (j + 1) % Dilim, yer.Count - 1 });

            string yol = $"Assets/Manzara/Meshler/Kayalik_{no}.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
            bool yeni = m == null;
            if (yeni) m = new Mesh();
            m.Clear();
            m.name = "Kayalik_" + no;
            m.SetVertices(yer);
            m.SetTriangles(uc, 0);
            m.SetColors(Enumerable.Repeat(new Color32(0, 255, 128, 255), yer.Count).ToArray());
            m.RecalculateNormals();
            m.RecalculateBounds();
            if (yeni) AssetDatabase.CreateAsset(m, yol);
            else EditorUtility.SetDirty(m);

            GameObject g = Yerlestir(k, "Kaya Kutlesi", m, kaya);
            g.transform.SetPositionAndRotation(new Vector3(eksen.x, 0f, eksen.y), Quaternion.identity);
            foreach (MeshCollider c in parca) Gizle(c.transform);
        }
    }
}
