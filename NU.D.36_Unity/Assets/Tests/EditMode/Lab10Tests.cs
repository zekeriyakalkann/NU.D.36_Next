using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NU36.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using H = NU36.KartalGecidiHaritasi;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 10 (Düşman Hattı) in Edit Mode (Documentation/Lab10_Plan.md): the vision rule (TEST-1004), the layout from the seed
    /// (TEST-1009, TEST-1010), the wiring of the Bölüm 5 scene; Bölüm 4's fighter keeps its old behaviour.
    /// </summary>
    public class Lab10Tests
    {
        Scene scene;

        [TearDown]
        public void Close()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        static T[] Hepsi<T>(GameObject[] r) where T : Component => r.SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void Vision_OnlyAheadOfTheNose_AndInRange()
        {
            Vector3 goz = new Vector3(0f, 5000f, 0f), ileri = Vector3.forward;
            bool G(Vector3 d) => AvciAkli.Gorebilir(goz, ileri, goz + d, 1400f, 45f, 0);
            Assert.IsTrue(G(new Vector3(0f, 0f, 800f)), "ahead");
            Assert.IsTrue(G(Quaternion.Euler(0f, 44f, 0f) * Vector3.forward * 800f), "inside the cone's edge");
            Assert.IsFalse(G(Quaternion.Euler(0f, 46f, 0f) * Vector3.forward * 800f), "outside the cone's edge");
            Assert.IsFalse(G(new Vector3(800f, 0f, 0f)), "beside");
            Assert.IsFalse(G(new Vector3(0f, 0f, -100f)), "close behind");
            Assert.IsFalse(G(new Vector3(0f, 800f, 0f)), "above");
            Assert.IsFalse(G(new Vector3(0f, 0f, 1401f)), "out of range");
        }

        [Test]
        public void Layout_SameSeedSameLayout_OtherSeedsDiffer()
        {
            var a = CikarmaDuzeni.Uret(48213);
            var b = CikarmaDuzeni.Uret(48213);
            CollectionAssert.AreEqual(a.SeritZ, b.SeritZ);
            CollectionAssert.AreEqual(a.IlkUzaklik, b.IlkUzaklik);
            CollectionAssert.AreEqual(a.GelisSirasi, b.GelisSirasi);
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 12; k++)
                {
                    Assert.AreEqual(a.GemiZ(i, k), b.GemiZ(i, k));
                    Assert.AreEqual(a.GecikmeCarpani(i, k), b.GecikmeCarpani(i, k));
                }
            var hepsi = Enumerable.Range(10000, 300).Select(CikarmaDuzeni.Uret).ToArray();
            Assert.AreEqual(24, hepsi.Select(d => d.SiraYazisi()).Distinct().Count(), "every arrival order occurs");
            Assert.AreEqual(300, hepsi.Select(d => string.Join(",", d.SeritZ)).Distinct().Count(), "every seed has its own berths");
            for (int i = 0, t = 0; i < 200; i++)
            {
                int y = CikarmaDuzeni.YeniTohum(t);
                Assert.AreNotEqual(t, y, "a new seed is new");
                Assert.That(y, Is.InRange(10000, 99999));
                t = y;
            }
        }

        [Test]
        public void Layout_EverySeedGivesUsableBerths()
        {
            for (int t = 10000; t < 10200; t++)
            {
                var d = CikarmaDuzeni.Uret(t);
                for (int i = 0; i < 4; i++)
                {
                    if (i > 0)
                        Assert.GreaterOrEqual(Enumerable.Range(0, 3).Min(k => d.GemiZ(i, k)) - Enumerable.Range(0, 3).Max(k => d.GemiZ(i - 1, k)), 250f, $"seed {t}: ships side by side");
                    Assert.AreEqual(d.GelisSirasi[i], System.Array.IndexOf(d.IlkUzaklik, d.IlkUzaklik.OrderBy(u => u).ElementAt(i)), $"seed {t}: arrival order = distance order");
                    if (t >= 10040) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        float z = d.GemiZ(i, k);
                        Vector3 dur = H.YanasmaYeri(z), pruva = dur + H.KiyiyaDogru * H.PruvaUzakligi, kara = H.KaraYeri(z);
                        Assert.Less(H.Yukseklik(dur.x, dur.z), -1.6f, "afloat at the berth");
                        Assert.That(H.Yukseklik(pruva.x, pruva.z), Is.InRange(-1.5f, 0.4f), "bow at the waterline");
                        Assert.Greater(H.Yukseklik(kara.x, kara.z), 0.3f, "dry landing");
                        Vector3 bas = dur - H.KiyiyaDogru * d.IlkUzaklik[i];
                        Assert.Less(H.Yukseklik(bas.x, bas.z), -10f, "starts out at sea");
                    }
                }
            }
            // The way out leads past the headlands into the open sea.
            foreach (float z in new[] { -600f, 0f, 770f })
                for (float x = 1900f; x <= H.KoyAgziX; x += 50f)
                    Assert.Less(H.Yukseklik(x, z), -10f, $"({x}, {z}) is open water");
        }

        [Test]
        public void Scene_EnemiesWired_Bolum4FighterUnchanged()
        {
            scene = EditorSceneManager.OpenScene(Lab9SceneBuilder.ScenePath, OpenSceneMode.Additive);
            GameObject[] roots = scene.GetRootGameObjects();
            int maske = LayerMask.GetMask("Arazi", "Yapi");
            var avcilar = Hepsi<DusmanUcagi>(roots);
            Assert.AreEqual(6, avcilar.Length);
            foreach (DusmanUcagi u in avcilar)
            {
                var a = u.GetComponent<AvciAkli>();
                Assert.IsNotNull(a, u.name);
                Assert.AreEqual(maske, a.Engel.value, "terrain and rocks block the sight");
                Assert.That(a.GorusKonisi, Is.InRange(20f, 60f), "a cone ahead, not all round");
                Assert.AreEqual(Lab10SceneBuilder.AvciCani, u.GetComponent<Saglik>().BaslangicCani);
            }
            var filo = new SerializedObject(Hepsi<CikarmaFilosu>(roots).Single());
            Assert.IsTrue(filo.FindProperty("tohumluDuzen").boolValue);
            Assert.AreEqual(0, filo.FindProperty("sabitTohum").intValue, "a new seed at every start");
            Assert.IsNotNull(filo.FindProperty("kumsalEngelleri").objectReferenceValue);
            Assert.IsNotNull(new SerializedObject(Hepsi<KorumaUcuslari>(roots).Single()).FindProperty("filo").objectReferenceValue);
            Assert.IsNotNull(new SerializedObject(Hepsi<Bolum5Hud>(roots).Single()).FindProperty("dusmanMetni").objectReferenceValue);

            Transform kok = roots.Single(r => r.name == Lab10SceneBuilder.KokAdi).transform;
            var adlar = kok.Cast<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.Count());
            Assert.AreEqual(Lab10SceneBuilder.KayaSayisi, adlar["Sahil Kayasi"]);
            Assert.AreEqual(Lab10SceneBuilder.EnkazSayisi, adlar["Tank Enkazi"]);
            foreach (Transform k in kok.Cast<Transform>().Where(t => t.name == "Kayalik"))
            {
                Bounds b = k.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                Assert.Greater(b.max.y, 120f, "high enough to hide an aircraft");
                Assert.Greater(Mathf.Min(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z)), 850f, "clear of the ships' ways");
                Assert.IsTrue(k.GetComponentsInChildren<Collider>().All(c => c.gameObject.layer == LayerMask.NameToLayer("Arazi")));
            }

            var on = AssetDatabase.LoadAssetAtPath<GameObject>(Lab8Dusmanlar.DusmanUcagiYolu);
            Assert.IsNull(on.GetComponent<AvciAkli>(), "Bölüm 4's fighter prefab has no new mind");
            Assert.AreEqual(80, on.GetComponent<Saglik>().BaslangicCani);
        }
    }
}
