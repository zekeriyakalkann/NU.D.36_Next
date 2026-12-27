using System.Collections.Generic;
using System.Linq;
using NU36.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NU36.Tests
{
    /// <summary>Fingerprints of the scenes that later work must not change. Rota02 and Rota03 got their new look on
    /// 2026-12-27 (Documentation/Hafta1-3_Gorsel.md); before that they were fee59685… and 8d210ec5….</summary>
    static class SahneOzeti
    {
        public const string Rota02 = "6dfefe50102120ffd069f0403118f045";
        public const string Rota03 = "35fd6484a1a6bcd9c6e14b72ea64e066";
        public const string Rota04 = "2c6431753df3ce9edc7c359b4052297b";
        public const string Rota04Hud = "8b2f792c548f3143fe500eb043aecdfa";
        public const string Rota05 = "b275ca09a9a82071e7c47c85dcae8c1b";
        public const string Bolum3_GriKutu = "12f0fdd24b97796a4757457687d52fee";
        public const string Rota07 = "cecfb3383abae0fb8d3b4a2fcd52ce01";
        public const string Bolum4_KursunDaglari = "13a1dca98048f5ceb3d7b8e1f2ba8f69";
    }

    /// <summary>The look of Hafta 1–3: scenery functions, the two scenes and the aircraft in them.</summary>
    public class Hafta123Tests
    {
        Scene sahne;

        [TearDown]
        public void Kapat()
        {
            if (sahne.IsValid() && sahne.isLoaded && SceneManager.sceneCount > 1)
                EditorSceneManager.CloseScene(sahne, true);
        }

        GameObject Kok(string ad) => sahne.GetRootGameObjects().Single(g => g.name == ad);

        // ---- land -------------------------------------------------------------------------

        [Test]
        public void StartPlain_StaysLevelAndDry()
        {
            Assert.AreEqual(AraziUretici.BaslangicYuksekligi, ManzaraUretici.Yukseklik(0f, 0f), 0.05f, "The emplacement stands on the ground of Lab 3");
            for (int r = 0; r <= 120; r += 4)
                for (int a = 0; a < 360; a += 10)
                {
                    float x = Mathf.Cos(a * Mathf.Deg2Rad) * r, z = Mathf.Sin(a * Mathf.Deg2Rad) * r, y = ManzaraUretici.Yukseklik(x, z, out float nehir, out _);
                    Assert.That(y, Is.InRange(-2.6f, 12f), $"r={r} a={a}");
                    if (r <= 24) Assert.AreEqual(-1f, y, 0.35f, $"r={r} a={a}");
                    Assert.Greater(nehir, 45f, "river");
                }
        }

        [Test]
        public void Land_IsBounded_AndHasRiverForestAndMountains()
        {
            int nehirli = 0, orman = 0, dagli = 0, n = 0;
            float en = float.MinValue;
            for (int z = -8000; z <= 8000; z += 160)
                for (int x = -8000; x <= 8000; x += 160)
                {
                    float y = ManzaraUretici.Yukseklik(x, z, out float nehir, out _);
                    Assert.IsFalse(float.IsNaN(y) || float.IsInfinity(y));
                    Assert.That(y, Is.InRange(-9.5f, 1500f), $"({x},{z})");
                    Assert.AreEqual(y, ManzaraUretici.Yukseklik(x, z), "same place, same height");
                    if (y < ManzaraUretici.SuSeviyesi) nehirli++;
                    if (y > 200f) dagli++;
                    if (ManzaraUretici.Orman(x, z, y, 1f, nehir) > 0.5f) orman++;
                    en = Mathf.Max(en, y);
                    n++;
                }
            Debug.Log($"[Hafta123] water {100f * nehirli / n:F1} %, forest {100f * orman / n:F1} %, above 200 m {100f * dagli / n:F1} %, highest {en:F0} m");
            Assert.That(nehirli / (float)n, Is.InRange(0.004f, 0.12f), "a river, not a sea");
            Assert.That(orman / (float)n, Is.InRange(0.10f, 0.65f));
            Assert.That(dagli / (float)n, Is.InRange(0.05f, 0.6f));
        }

        [TestCase(256f, 32)]
        [TestCase(768f, 32)]
        public void NeighbouringTiles_MeetWithoutASeam(float boyut, int hucre)
        {
            var a = new ManzaraUretici.Karo(hucre);
            var b = new ManzaraUretici.Karo(hucre);
            foreach (var k in new[] { new Vector2Int(-3, 5), new Vector2Int(9, -14) })
            {
                a.Uret(k.x, k.y, boyut);
                b.Uret(k.x + 1, k.y, boyut);
                for (int j = 0; j <= hucre; j++)
                {
                    int sag = j * (hucre + 1) + hucre, sol = j * (hucre + 1);
                    Assert.AreEqual(a.Koseler[sag].y, b.Koseler[sol].y, 1e-3f);
                    Assert.Less(Vector3.Angle(a.Normaller[sag], b.Normaller[sol]), 0.1f);
                    Assert.AreEqual(a.Renkler[sag], b.Renkler[sol]);
                }
                Assert.IsTrue(a.Normaller.All(n => n.y > 0f));
            }
        }

        // ---- scenes -----------------------------------------------------------------------

        [TestCase("Rota02")]
        [TestCase("Rota03")]
        public void Scene_HasTheSceneryWired(string ad)
        {
            sahne = EditorSceneManager.OpenScene($"Assets/Scenes/{ad}.unity", OpenSceneMode.Additive);
            var arazi = Kok("Arazi").GetComponent<SonsuzArazi>();
            Assert.IsTrue(arazi.Manzara);
            Assert.AreEqual("NU36/ManzaraArazi", arazi.Materyal.shader.name);
            Assert.AreSame(Kok("Uçak").transform, arazi.Hedef);
            GameObject cevre = Kok("Manzara");
            var ortam = cevre.GetComponent<ManzaraOrtami>();
            Assert.IsNotNull(ortam.Su);
            Assert.IsNotNull(ortam.Gurultu);
            Assert.IsNotNull(ortam.Yansima);
            Assert.AreEqual(ManzaraUretici.SuSeviyesi, ortam.Su.position.y, 1e-3f);
            Assert.AreSame(arazi, cevre.GetComponentInChildren<UzakArazi>().Yakin);
            BitkiOrtusu.Tur[] t = cevre.GetComponentInChildren<BitkiOrtusu>().Turler;
            Assert.AreEqual(BitkiOrtusu.TurSayisi, t.Length);
            foreach (BitkiOrtusu.Tur x in t)
            {
                Assert.IsNotNull(x.yakinMesh, x.ad);
                Assert.IsNotNull(x.yakinMalzeme, x.ad);
                Assert.AreEqual(x.uzakMesh == null, x.uzakMalzeme == null, x.ad);
            }
            Assert.AreEqual(0, cevre.GetComponentsInChildren<Collider>().Length, "Scenery must not collide");
            foreach (Renderer r in sahne.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, r.name);
                    Assert.IsFalse(ShaderUtil.ShaderHasError(m.shader), m.shader.name);
                }
            Assert.IsTrue(Kok("Main Camera").GetComponent<Camera>().allowMSAA);
        }

        // ---- aircraft ---------------------------------------------------------------------

        [TestCase("Rota02")]
        [TestCase("Rota03")]
        public void Aircraft_KeepsItsGeometryAndColours(string ad)
        {
            sahne = EditorSceneManager.OpenScene($"Assets/Scenes/{ad}.unity", OpenSceneMode.Additive);
            Transform model = Kok("Uçak").transform.GetChild(0);
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(AircraftModelPostprocessor.AircraftModelPath);
            Dictionary<string, MeshRenderer> asil = fbx.GetComponentsInChildren<MeshRenderer>().ToDictionary(r => r.name);
            MeshRenderer[] parcalar = model.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(asil.Count, parcalar.Length);
            foreach (MeshRenderer r in parcalar)
            {
                MeshRenderer a = asil[r.name];
                Assert.AreSame(a.GetComponent<MeshFilter>().sharedMesh, r.GetComponent<MeshFilter>().sharedMesh, r.name);
                Assert.AreEqual(a.transform.localPosition, r.transform.localPosition, r.name);
                Assert.AreEqual(a.sharedMaterials.Length, r.sharedMaterials.Length, r.name);
                for (int i = 0; i < a.sharedMaterials.Length; i++)
                {
                    Material x = a.sharedMaterials[i], y = r.sharedMaterials[i];
                    Color f = x.GetColor("_BaseColor") - y.GetColor("_BaseColor");
                    Assert.Less(Mathf.Abs(f.r) + Mathf.Abs(f.g) + Mathf.Abs(f.b), 0.01f, $"{r.name}: colour of the model");
                    Assert.AreEqual(x.GetFloat("_Metallic"), y.GetFloat("_Metallic"), 0.01f, r.name);
                }
            }
        }

        [Test]
        public void Hinges_LieInsideTheirSurfaces()
        {
            sahne = EditorSceneManager.OpenScene("Assets/Scenes/Rota03.unity", OpenSceneMode.Additive);
            UcakGorseli.Yuzey[] y = Kok("Uçak").GetComponent<UcakGorseli>().Yuzeyler;
            Assert.AreEqual(5, y.Length);
            foreach (UcakGorseli.Yuzey s in y)
            {
                Bounds b = s.parca.GetComponent<MeshFilter>().sharedMesh.bounds;
                b.Expand(0.02f);
                Assert.IsTrue(b.Contains(s.mentese), s.parca.name);
                Assert.Greater(s.mentese.z, b.center.z, s.parca.name + " turns about its front edge");
                Assert.AreEqual(1f, s.eksen.magnitude, 1e-3f);
            }
            UcakGorseli.Yuzey[] k = y.Where(s => s.gorev == UcakGorseli.Is.Kanatcik).ToArray();
            Assert.AreEqual(2, k.Length);
            Assert.Less(k[0].azami * k[1].azami, 0f, "Ailerons move against each other");
        }
    }
}
