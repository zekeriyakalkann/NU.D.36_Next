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
    /// The look of Hafta 4 (Rota04, Rota04Hud), Hafta 5 (Rota05) and Hafta 6 (Bolum3_GriKutu), user request 2026-12-27:
    /// the scenery of Hafta 2–3 with each level's own land, and real things in place of the primitives. Positions,
    /// colliders, triggers, scripts and worksheet values stay. Safe to run again.
    /// Batch mode: -executeMethod NU36.Editor.Hafta456Gorsel.Uygula
    /// </summary>
    public static class Hafta456Gorsel
    {
        const string HedefPrefab = Lab4SceneBuilder.PrefabPath, Lab5Patlama = "Assets/Lab5/Prefabs/Patlama.prefab";

        static Hafta123Gorsel.Varliklar v;
        static Material cadirBezi, yesilBoya, ahsap, beyaz, kirmizi, yanik, yanikCelik, hedefSutunu, hedefFeneri, hedefHalkasi, usHalkasi, usSutunu;

        [MenuItem("NU36/Görsel/Hafta 4–6 Görünümünü Uygula")]
        public static void Uygula()
        {
            bool tamam = false;
            try
            {
                v = Hafta123Gorsel.VarliklariHazirla();
                MalzemeleriHazirla();
                Hafta4("Assets/Scenes/Rota04.unity");
                Hafta4("Assets/Scenes/Rota04Hud.unity");
                Hafta5("Assets/Scenes/Rota05.unity");
                Hafta6("Assets/Scenes/Bolum3_GriKutu.unity");
                AssetDatabase.SaveAssets();
                tamam = true;
                Debug.Log("[Gorsel] Hafta 4–6 güncellendi.");
            }
            catch (System.Exception e) { Debug.LogException(e); }
            finally { ManzaraUretici.Harita = null; }
            if (Application.isBatchMode) EditorApplication.Exit(tamam ? 0 : 1);
        }

        static void MalzemeleriHazirla()
        {
            Color C(float r, float g, float b) => ManzaraVarliklari.C(r, g, b);
            cadirBezi = ManzaraVarliklari.Yuzey("Cadir_Bezi", C(0.235f, 0.215f, 0.135f), 0f, 0.1f, "DUZ", 0.7f, new Color(0.46f, 0.42f, 0.30f, 0.5f));
            yesilBoya = v.celik;
            ahsap = ManzaraVarliklari.Yuzey("Sandik_Koyu", C(0.215f, 0.150f, 0.088f), 0f, 0.18f, "AHSAP", 0.9f, null, m => m.SetVector("_Olcu", new Vector4(0f, 0f, 0f, 1f)));
            beyaz = ManzaraVarliklari.Yuzey("Beyaz_Tahta", C(0.72f, 0.70f, 0.64f), 0f, 0.25f, "DUZ", 0.6f);
            kirmizi = ManzaraVarliklari.Yuzey("Kirmizi_Bez", C(0.62f, 0.075f, 0.03f), 0f, 0.12f, "DUZ", 0.3f);
            yanik = ManzaraVarliklari.Yuzey("Yanik", C(0.018f, 0.016f, 0.014f), 0f, 0.12f, "DUZ", 0.8f, new Color(0.17f, 0.15f, 0.13f, 0.4f));
            yanikCelik = ManzaraVarliklari.Yuzey("Yanik_Celik", C(0.075f, 0.045f, 0.028f), 0.4f, 0.25f, "DUZ", 1f);

            Material Isik(string ad, Color renk, float guc, float kenar, Vector4 boy, Vector4 halka, float akis) =>
                ManzaraVarliklari.Malzeme(ad, "NU36/IsaretIsigi", m =>
                {
                    m.SetColor("_Renk", renk);
                    m.SetFloat("_Guc", guc);
                    m.SetFloat("_Kenar", kenar);
                    m.SetVector("_Boy", boy);
                    m.SetVector("_Halka", halka);
                    m.SetFloat("_Akis", akis);
                    m.renderQueue = 3010;
                });
            var turuncu = new Color(1.55f, 0.46f, 0.05f, 1f);
            var mavi = new Color(0.16f, 0.78f, 1.9f, 1f);
            var sutunBoyu = new Vector4(-1.02f, -0.98f, -0.1f, 1f); // unit cylinder: strong below, gone at the top
            hedefSutunu = Isik("Hedef_Sutunu", turuncu, 0.5f, 1.3f, sutunBoyu, Vector4.zero, 0.35f);
            hedefFeneri = Isik("Hedef_Feneri", turuncu * 1.3f, 0.85f, 2.2f, new Vector4(-2f, -1.9f, 1.9f, 2f), Vector4.zero, 0f);
            hedefHalkasi = Isik("Hedef_Halkasi", turuncu, 0.8f, 1f, Vector4.one, new Vector4(13.6f, 15f, 0f, 0f), 0f);
            usHalkasi = Isik("Us_Halkasi", mavi, 0.8f, 1f, Vector4.one, new Vector4(28.6f, 30f, 0f, 0f), 0f);
            usSutunu = Isik("Us_Sutunu", mavi, 0.5f, 1.3f, sutunBoyu, Vector4.zero, 0.35f);
        }

        // ---- helpers ------------------------------------------------------------------------

        static GameObject[] kokler;
        static GameObject Kok(string ad) => kokler.Single(g => g.name == ad);

        static Scene Ac(string yol)
        {
            Scene s = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            kokler = s.GetRootGameObjects();
            return s;
        }

        static void Kaydet(Scene s, string yol)
        {
            EditorSceneManager.MarkSceneDirty(s);
            if (!EditorSceneManager.SaveScene(s)) throw new System.InvalidOperationException("Saving failed: " + yol);
        }

        static Light Gunes() => kokler.Select(g => g.GetComponent<Light>()).Single(l => l != null && l.type == LightType.Directional);

        static float Yer(float x, float z) => ManzaraUretici.YuzeyYuksekligi(x, z);

        static void Gizle(Transform t)
        {
            if (t != null && t.TryGetComponent(out Renderer r)) r.enabled = false;
        }

        static GameObject Isaret(Transform ust, string ad, Mesh mesh, Material m, Vector3 yer, Vector3 olcek)
        {
            GameObject g = Hafta123Gorsel.Cocuk(ust, ad, mesh, m);
            g.layer = ust.gameObject.layer;
            g.transform.localPosition = yer;
            g.transform.localScale = olcek;
            var r = g.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        static Mesh Silindir() => Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");

        /// <summary>The base mark: the old blue disc becomes a ring of light on the ground and a column over it.</summary>
        static void UsIsareti(Transform us, string mesh, float yukseklik)
        {
            Transform t = us.Find("UsIsareti");
            t.localPosition = Vector3.zero;
            t.localScale = Vector3.one;
            t.GetComponent<MeshFilter>().sharedMesh = HaftaYapilari.ZeminHalkasi(mesh, 30f, us.position, Yer);
            var r = t.GetComponent<MeshRenderer>();
            r.sharedMaterial = usHalkasi;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Isaret(us, "Us Sutunu", Silindir(), usSutunu, new Vector3(0f, yukseklik * 0.5f - 2f, 0f), new Vector3(5f, yukseklik * 0.5f, 5f));
        }

        // ---- Hafta 4 --------------------------------------------------------------------------

        static readonly Vector2 PistBasi = new Vector2(-30f, -125f), PistSonu = new Vector2(-30f, 135f);

        static ManzaraOrtami.Yol[] MeydanYollari() => new[]
        {
            Hafta123Gorsel.Y(-30f, -125f, -30f, 135f, 5.5f, 7f), Hafta123Gorsel.Y(-60f, 34f, -34f, 30f, 3.4f, 3f), Hafta123Gorsel.Y(-60f, 66f, -34f, 58f, 3.4f, 3f),
        };

        static GameObject Meydan(Transform cevre, string ad, Vector2 bas, Vector2 son)
        {
            Mesh m = HaftaYapilari.Meydan(ad, Yer, bas, son, 13f, new[] { (new Vector2(-66f, 34f), 90f), (new Vector2(-66f, 66f), 90f) }, new Vector2(-50f, 92f));
            return Hafta123Gorsel.Cocuk(cevre, "Meydan", m, cadirBezi, ahsap, yesilBoya, beyaz, kirmizi);
        }

        static void Hafta4(string yol)
        {
            HedefPrefabi();
            Scene s = Ac(yol);
            GameObject ucak = Kok("Uçak"), us = Kok("Us");
            Transform hedefler = Kok("Hedefler").transform;
            Vector3[] h = hedefler.Cast<Transform>().Select(t => t.position).ToArray();

            var yollar = new List<ManzaraOrtami.Yol>(Hafta123Gorsel.Yollar());
            yollar.AddRange(MeydanYollari());
            foreach (Vector3 p in h)
            {
                yollar.Add(Hafta123Gorsel.Y(p.x, p.z, p.x, p.z, 7f, 6f));
                Vector3 disa = new Vector3(p.z, 0f, -p.x).normalized; // the way in, across the line to the base
                Vector3 a = p + disa * 60f, b = p + disa * 190f + p.normalized * 60f;
                yollar.Add(Hafta123Gorsel.Y(p.x, p.z, a.x, a.z, 1.6f, 0.8f));
                yollar.Add(Hafta123Gorsel.Y(a.x, a.z, b.x, b.z, 1.6f, 0.8f));
            }

            var acik = new List<Vector3> { new Vector3(0f, 0f, 90f), new Vector3(-34f, -110f, 45f), new Vector3(-34f, 120f, 45f), new Vector3(-72f, 50f, 50f) };
            acik.AddRange(h.Select(p => new Vector3(p.x, p.z, 38f)));
            var sakin = new List<Vector3> { new Vector3(0f, 0f, 150f) };
            sakin.AddRange(h.Select(p => new Vector3(p.x, p.z, 60f)));

            GameObject cevre = Hafta123Gorsel.Cevre(s, v, ucak.transform, Kok("Main Camera").GetComponent<Camera>(), Gunes(), Kok("Arazi"), yollar.ToArray(), new Hafta123Gorsel.CevreAyari
            {
                yer = y => { y.Turu = ManzaraYeri.Tur.Kir; y.Sakin = sakin.ToArray(); y.Acik = acik.ToArray(); ManzaraUretici.Harita = y.Kur(); }
            });

            Hafta123Gorsel.Ucak(ucak, v);
            Hafta123Gorsel.BalonVeMevzi(Kok("Balon"), Kok("Uçaksavar"), v);
            UsIsareti(us.transform, "Us_Halka_4", 180f);
            Meydan(cevre.transform, "Meydan_4", PistBasi, PistSonu);
            for (int i = 0; i < h.Length; i++)
            {
                Vector3 p = h[i];
                GameObject kamp = Hafta123Gorsel.Cocuk(cevre.transform, $"Kamp {i + 1}", HaftaYapilari.Kamp($"Kamp_{i + 1}", (x, z) => Yer(p.x + x, p.z + z), i + 1), cadirBezi, ahsap, yesilBoya, v.koyuCelik);
                kamp.transform.position = new Vector3(p.x, 0f, p.z);
                GameObject halka = Isaret(hedefler.GetChild(i).Find("Gorsel"), "Halka", HaftaYapilari.ZeminHalkasi($"Hedef_Halka_{i + 1}", 15f, p, Yer), hedefHalkasi, Vector3.zero, Vector3.one);
                _ = halka;
            }
            Kaydet(s, yol);
        }

        /// <summary>The target's look in the shared prefab: a beam of light and a lantern in place of the orange pole and ball.</summary>
        static void HedefPrefabi()
        {
            GameObject g = PrefabUtility.LoadPrefabContents(HedefPrefab);
            Transform gorsel = g.GetComponent<KesifHedefi>().Gorsel.transform, direk = gorsel.Find("Direk"), top = gorsel.Find("Isaret");
            direk.localScale = new Vector3(8f, 90f, 8f);
            direk.GetComponent<MeshRenderer>().sharedMaterial = hedefSutunu;
            top.GetComponent<MeshRenderer>().sharedMaterial = hedefFeneri;
            foreach (Transform t in new[] { direk, top }) t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(g, HedefPrefab);
            PrefabUtility.UnloadPrefabContents(g);
        }

        // ---- Hafta 5 --------------------------------------------------------------------------

        static void Hafta5(string yol)
        {
            Scene s = Ac(yol);
            GameObject ucak = Kok("Uçak"), us = Kok("Us");
            Transform bolum = Kok("Bolum2").transform, tepeler = Kok("Tepeler").transform;
            Transform[] nesneler = bolum.Cast<Transform>().ToArray();

            var yollar = new List<ManzaraOrtami.Yol>(MeydanYollari());
            foreach (Transform t in nesneler) yollar.Add(Hafta123Gorsel.Y(t.position.x, t.position.z, t.position.x, t.position.z, t.name.StartsWith("Muhimmat") ? 9f : 5f, 4f));
            Vector2[][] izler =
            {
                new[] { new Vector2(-30f, 20f), new Vector2(420f, 180f), new Vector2(820f, 520f), new Vector2(1000f, 650f), new Vector2(1150f, 800f), new Vector2(1420f, 1040f), new Vector2(1650f, 1150f), new Vector2(1800f, 1000f), new Vector2(2120f, 500f), new Vector2(2050f, 50f), new Vector2(2200f, -100f) },
                new[] { new Vector2(2050f, 50f), new Vector2(1700f, -150f), new Vector2(1400f, -600f) },
            };
            foreach (Vector2[] iz in izler)
                for (int i = 0; i + 1 < iz.Length; i++) yollar.Add(Hafta123Gorsel.Y(iz[i].x, iz[i].y, iz[i + 1].x, iz[i + 1].y, 1.7f, 0.9f));
            if (yollar.Count > 24) throw new System.InvalidOperationException("Too many tracks: " + yollar.Count);

            var acik = new List<Vector3> { new Vector3(0f, 0f, 90f), new Vector3(-34f, -110f, 45f), new Vector3(-34f, 120f, 45f), new Vector3(-72f, 50f, 50f) };
            acik.AddRange(nesneler.Select(t => new Vector3(t.position.x, t.position.z, 42f)));
            var sakin = new List<Vector3> { new Vector3(0f, 0f, 150f) };
            sakin.AddRange(nesneler.Select(t => new Vector3(t.position.x, t.position.z, 70f)));

            GameObject cevre = Hafta123Gorsel.Cevre(s, v, ucak.transform, Kok("Main Camera").GetComponent<Camera>(), Gunes(), Kok("Çakıl Burnu Arazisi"), yollar.ToArray(), new Hafta123Gorsel.CevreAyari
            {
                yer = y =>
                {
                    y.Turu = ManzaraYeri.Tur.Kir;
                    y.NehirYeri = new Vector2(7088f, -4023f);
                    y.Sakin = sakin.ToArray();
                    y.Acik = acik.ToArray();
                    y.Tepeler = tepeler.GetComponentsInChildren<Tepe>();
                    ManzaraUretici.Harita = y.Kur();
                }
            });
            foreach (Tepe t in tepeler.GetComponentsInChildren<Tepe>()) Gizle(t.transform); // the land itself shows the hill; its collider stays

            Hafta123Gorsel.Ucak(ucak, v);
            UsIsareti(us.transform, "Us_Halka_5", 110f);
            Meydan(cevre.transform, "Meydan_5", PistBasi, PistSonu);

            Mesh depo = HaftaYapilari.Cephanelik(), enkaz = HaftaYapilari.Enkaz(), kulak = HaftaYapilari.Dinleyici();
            foreach (Transform t in nesneler)
            {
                // The foot of Tepe 3 reaches the listening post: it stood 4–5 m inside the hill. Everything stands on what is drawn.
                float fark = Yer(t.position.x, t.position.z) - t.position.y;
                if (Mathf.Abs(fark) > 0.4f)
                {
                    Debug.Log($"[Gorsel] {t.name}: {fark:F1} m to the ground");
                    t.position += Vector3.up * fark;
                }
                if (t.name.StartsWith("Ucaksavar")) Top(t);
                else if (t.name.StartsWith("Muhimmat")) Cephanelik(t, depo, enkaz);
                else
                {
                    foreach (Transform c in t) if (c.name != "Donanim") Gizle(c);
                    Yerlestir(t, "Donanim", kulak, yesilBoya, v.koyuCelik, ahsap);
                }
            }
            PatlamaPrefabi();
            Kaydet(s, yol);
        }

        static GameObject Yerlestir(Transform ust, string ad, Mesh mesh, params Material[] m)
        {
            GameObject g = Hafta123Gorsel.Cocuk(ust, ad, mesh, m);
            g.layer = ust.gameObject.layer;
            return g;
        }

        static void Top(Transform t)
        {
            Gizle(t.Find("Siper"));
            Gizle(t.Find("Kaide"));
            Transform namlu = t.Find("Namlu");
            Gizle(namlu.Find("Boru"));
            Yerlestir(t, "Donanim", v.mevzi, v.torba, v.ahsap, v.celik).transform.localPosition = Vector3.up; // its foot is at −1
            GameObject ayak = Yerlestir(t, "Ayak", Silindir(), v.celik);
            ayak.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            ayak.transform.localScale = new Vector3(0.85f, 0.7f, 0.85f);
            GameObject kundak = Yerlestir(t, "Kundak", v.kundak, v.celik);
            kundak.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            var d = kundak.TryGetComponent(out KundakDonusu k) ? k : kundak.AddComponent<KundakDonusu>();
            d.Namlu = namlu;
            EditorUtility.SetDirty(d);
            Yerlestir(namlu, "Namlular", v.namlu, v.koyuCelik);
        }

        static void Cephanelik(Transform t, Mesh depo, Mesh enkaz)
        {
            Transform saglam = t.Find("Saglam"), kalan = t.Find("Enkaz");
            foreach (Transform c in saglam) if (c.name.StartsWith("Sandik") || c.name == "Bayrak") Gizle(c);
            Yerlestir(saglam, "Yigin", depo, cadirBezi, ahsap, yesilBoya, v.torba);
            Transform direk = saglam.Find("Direk"); // the marker post becomes a beam
            direk.localPosition = new Vector3(0f, 44f, 0f);
            direk.localScale = new Vector3(5f, 45f, 5f);
            var r = direk.GetComponent<MeshRenderer>();
            r.sharedMaterial = hedefSutunu;
            r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (Transform c in kalan) if (c.name.StartsWith("Kalinti")) Gizle(c);
            Yerlestir(kalan, "Yikinti", enkaz, yanik, yanikCelik);
        }

        /// <summary>The Hafta 5 explosion: the growing sphere (it shows the damage radius) becomes a thin shock front, with the
        /// fire, earth and smoke of the later weeks inside it. Times, radius and damage stay.</summary>
        static void PatlamaPrefabi()
        {
            Material dalga = ManzaraVarliklari.Malzeme("Sok_Dalgasi", "NU36/IsaretIsigi", m =>
            {
                m.SetColor("_Renk", new Color(2.2f, 1.35f, 0.6f, 1f));
                m.SetFloat("_Guc", 0.11f);
                m.SetFloat("_Kenar", 0.35f);
                m.SetFloat("_Akis", 0f);
            });
            GameObject g = PrefabUtility.LoadPrefabContents(Lab5Patlama);
            foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = dalga;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            g.GetComponent<Patlama>().KaliciEfekt = Lab7Varliklar.PatlamaEfektiPrefab();
            PrefabUtility.SaveAsPrefabAsset(g, Lab5Patlama);
            PrefabUtility.UnloadPrefabContents(g);
        }

        // ---- Hafta 6 --------------------------------------------------------------------------

        /// <summary>
        /// The grey box stays a grey box (the worksheet's stage before any art), but as an architect's model on a table:
        /// matt card with the map's 200 m grid, clean colours, soft light, translucent zones.
        /// </summary>
        static void Hafta6(string yol)
        {
            Scene s = Ac(yol);
            GameObject ucak = Kok("Uçak"), kutu = Kok("GriKutu");
            ManzaraUretici.Harita = null;
            Hafta123Gorsel.Ucak(ucak, v);

            Light gunes = Gunes();
            gunes.transform.rotation = Quaternion.Euler(ManzaraVarliklari.GunesYukseklik, ManzaraVarliklari.GunesAzimut + 180f, 0f);
            gunes.useColorTemperature = false;
            gunes.color = ManzaraVarliklari.GunesRengi;
            gunes.intensity = 1.45f;
            gunes.shadows = LightShadows.Soft;
            RenderSettings.sun = gunes;

            Material Karton(string ad, Color renk, float izgara, float parlak = 0.12f) => ManzaraVarliklari.Malzeme(ad, "NU36/Maket", m =>
            {
                m.SetColor("_BaseColor", renk);
                m.SetFloat("_Izgara", izgara);
                m.SetFloat("_Smoothness", parlak);
                m.SetVector("_Kose", new Vector4(1800f, -900f, 200f, 0f));
                m.SetTexture("_Gurultu", ManzaraVarliklari.Doku("Gurultu.png"));
            });
            Color C(float r, float g, float b) => ManzaraVarliklari.C(r, g, b);
            Material kagit = Karton("Maket_Zemin", C(0.56f, 0.55f, 0.51f), 1f), nehir = Karton("Maket_Nehir", C(0.10f, 0.33f, 0.62f), 0f, 0.72f), kopru = Karton("Maket_Kopru", C(0.90f, 0.60f, 0.055f), 0f),
                tepe = Karton("Maket_Tepe", C(0.40f, 0.40f, 0.38f), 0f), pist = Karton("Maket_Pist", C(0.16f, 0.24f, 0.36f), 0f), isildak = Karton("Maket_Isildak", C(0.86f, 0.85f, 0.80f), 0f, 0.4f),
                top = Karton("Maket_Ucaksavar", C(0.70f, 0.085f, 0.05f), 0f, 0.3f), kulak = Karton("Maket_Dinleyici", C(0.36f, 0.12f, 0.50f), 0f, 0.3f), masa = Karton("Maket_Masa", C(0.215f, 0.235f, 0.25f), 0f);
            var es = new Dictionary<string, Material> { ["Zemin"] = kagit, ["Nehir"] = nehir, ["Kopru"] = kopru, ["Tepe"] = tepe, ["Pist"] = pist, ["Isildak"] = isildak, ["Ucaksavar"] = top, ["SesDinleyici"] = kulak };
            foreach (MeshRenderer r in kutu.GetComponentsInChildren<MeshRenderer>(true))
            {
                string ad = r.sharedMaterial.name;
                if (ad.StartsWith("Maket_")) continue;
                if (es.TryGetValue(ad, out Material m)) r.sharedMaterial = m;
            }

            // Round zones: the built-in cylinder has 20 corners, which shows at 1600 m.
            var yuvarlak = new ManzaraMesh();
            yuvarlak.Boru(Vector3.down, Vector3.up, 0.5f, 0.5f, 96);
            Mesh daire = yuvarlak.Kaydet(ManzaraVarliklari.Meshler + "/Maket_Daire.asset");
            foreach (MeshFilter f in kutu.GetComponentsInChildren<MeshFilter>(true))
                if (f.name == "Menzil" && f.transform.parent.name.StartsWith("Ucaksavar") || f.name == "Govde") f.sharedMesh = daire;

            // The table under the card, so the model does not end in the sky.
            GameObject alt = Hafta123Gorsel.Cocuk(kutu.transform, "Masa", Resources.GetBuiltinResource<Mesh>("Plane.fbx"), masa);
            alt.transform.localPosition = new Vector3(0f, -26f, 0f);
            alt.transform.localScale = new Vector3(3200f, 1f, 3200f);
            GameObject kenar = Hafta123Gorsel.Cocuk(kutu.transform, "Levha", Resources.GetBuiltinResource<Mesh>("Cube.fbx"), isildak);
            kenar.transform.localPosition = new Vector3(0f, -13.2f, 0f);
            kenar.transform.localScale = new Vector3(2440f, 25f, 1840f);

            Material gok = ManzaraVarliklari.Malzeme("Maket_Gok", "NU36/MaketGok", m => { m.SetColor("_Ust", new Color(0.20f, 0.36f, 0.56f)); m.SetColor("_Ufuk", new Color(0.74f, 0.82f, 0.90f)); });
            RenderSettings.skybox = gok;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C(0.52f, 0.56f, 0.62f);
            RenderSettings.ambientEquatorColor = C(0.36f, 0.37f, 0.38f);
            RenderSettings.ambientGroundColor = C(0.20f, 0.19f, 0.18f);
            RenderSettings.fogColor = C(0.60f, 0.64f, 0.68f);
            RenderSettings.fogStartDistance = Mathf.Max(RenderSettings.fogStartDistance, 900f);

            Camera kamera = Kok("Main Camera").GetComponent<Camera>();
            kamera.clearFlags = CameraClearFlags.Skybox;
            kamera.allowMSAA = true;
            GameObject hacim = Hafta123Gorsel.Cocuk(kutu.transform, "Goruntu Ayari", null);
            var vol = hacim.TryGetComponent(out Volume vv) ? vv : hacim.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = v.profil;
            var ek = kamera.TryGetComponent(out UnityEngine.Rendering.Universal.UniversalAdditionalCameraData e) ? e : kamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            ek.renderPostProcessing = true;
            ek.dithering = true;
            var golge = kutu.TryGetComponent(out MaketGolgesi mg) ? mg : kutu.AddComponent<MaketGolgesi>();
            EditorUtility.SetDirty(golge);
            Kaydet(s, yol);
        }
    }
}
