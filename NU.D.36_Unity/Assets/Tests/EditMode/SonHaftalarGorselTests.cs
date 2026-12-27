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
    /// <summary>The look of Hafta 4–12 (user request 2026-12-27): the scenery draws the land on which each level already plays;
    /// colliders, worksheet objects and shaders are intact.</summary>
    public class SonHaftalarGorselTests
    {
        Scene sahne;

        [TearDown]
        public void Kapat()
        {
            ManzaraUretici.Harita = null;
            if (sahne.IsValid() && sahne.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(sahne, true);
        }

        T[] Hepsi<T>() where T : Component => sahne.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
        T Tek<T>() where T : Component => Hepsi<T>().Single();
        void Ac(string ad) => sahne = EditorSceneManager.OpenScene($"Assets/Scenes/{ad}.unity", OpenSceneMode.Additive);

        [TestCase("Rota04", false)]     // Lab 4: the land is a picture, the flight model watches the height itself
        [TestCase("Rota04Hud", false)]
        [TestCase("Rota05", true)]
        [TestCase("Rota07", false)]
        [TestCase("Bolum4_KursunDaglari", false)]
        [TestCase("Bolum5_KartalGecidi", false)]
        public void Scenery_IsWired(string ad, bool carpisma)
        {
            Ac(ad);
            var arazi = Tek<SonsuzArazi>();
            Assert.IsTrue(arazi.Manzara);
            Assert.IsNotNull(arazi.Materyal);
            Assert.AreEqual(Tek<UcusKontrol>().transform, arazi.Hedef, "the land follows the aircraft");
            Assert.AreEqual(carpisma, new SerializedObject(arazi).FindProperty("carpisici").boolValue, "ground colliders as before: one kind per level");
            Assert.AreEqual(5, Tek<BitkiOrtusu>().Turler.Length);
            Assert.AreEqual(arazi, Tek<UzakArazi>().Yakin);
            Assert.IsNotNull(Tek<ManzaraOrtami>().Yansima);
            Assert.IsNotNull(Tek<ManzaraYeri>());
        }

        [TestCase("Rota04Hud")]
        [TestCase("Rota05")]
        [TestCase("Bolum3_GriKutu")]
        [TestCase("Rota07")]
        [TestCase("Bolum4_KursunDaglari")]
        [TestCase("Bolum5_KartalGecidi")]
        public void Materials_AreCompleteAndShadersCompile(string ad)
        {
            Ac(ad);
            var golge = new HashSet<Shader>();
            foreach (Renderer r in Hepsi<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{ad}: {r.name} has an empty material");
                    golge.Add(m.shader);
                }
            }
            foreach (Shader s in golge) Assert.IsFalse(ShaderUtil.ShaderHasError(s), s.name);
        }

        [TestCase("Bolum4_KursunDaglari")]
        [TestCase("Bolum5_KartalGecidi")]
        public void Terrain_KeepsItsCollider_AndTheDrawnLandLiesOnIt(string ad)
        {
            Ac(ad);
            var t = Tek<Terrain>();
            Assert.IsTrue(t.enabled && t.gameObject.activeSelf, "active terrain (GPS)");
            Assert.IsFalse(t.drawHeightmap, "drawn by the scenery");
            Assert.IsTrue(t.GetComponent<TerrainCollider>().enabled);
            ManzaraHaritasi h = Tek<ManzaraYeri>().Kur();
            var r = new System.Random(5);
            float enCok = 0f;
            var kol = t.GetComponent<TerrainCollider>();
            Physics.SyncTransforms();
            for (int i = 0; i < 3000; i++)
            {
                float x = (float)r.NextDouble() * 7000f - 3500f, z = (float)r.NextDouble() * 7000f - 3500f;
                Assert.IsTrue(kol.Raycast(new Ray(new Vector3(x, 3000f, z), Vector3.down), out RaycastHit v, 5000f));
                enCok = Mathf.Max(enCok, Mathf.Abs(v.point.y - h.Yukseklik(x, z, out _, out _)));
            }
            Assert.Less(enCok, 0.15f, "bombs, wheels and rays meet what is seen");
        }

        [Test]
        public void Night_DrawnLandLiesOnTheColliders()
        {
            Ac("Rota07");
            var g = Tek<GeceArazisi>();
            Assert.IsFalse(g.Cizim);
            Assert.IsTrue(g.Hazir, "the chunks (colliders in play) are still built");
            Assert.IsTrue(g.GetComponentsInChildren<MeshRenderer>(true).All(r => !r.enabled));
            ManzaraHaritasi h = Tek<ManzaraYeri>().Kur();
            var r2 = new System.Random(7);
            for (int i = 0; i < 300; i++)
            {
                float x = Mathf.Round((float)r2.NextDouble() * 400f - 200f) * 16f, z = Mathf.Round((float)r2.NextDouble() * 400f - 200f) * 16f;
                Assert.AreEqual(GeceHaritasi.Yukseklik(x, z), h.Yukseklik(x, z, out _, out _), 0.05f);
            }
        }

        [Test]
        public void Plants_StayOffRunwaysRailsAndBeach()
        {
            Ac("Bolum4_KursunDaglari");
            ManzaraHaritasi h = Tek<ManzaraYeri>().Kur();
            RayEgrisi e = KursunDaglariHaritasi.Egri;
            for (float s = 0f; s < e.Uzunluk; s += 25f)
            {
                Vector3 p = e.Nokta(s);
                Assert.Less(h.Aciklik(p.x, p.z), 40f, $"rail bed at {s:F0} m");
            }
            Assert.Less(h.Aciklik(KursunDaglariHaritasi.UsMerkezi.x, KursunDaglariHaritasi.UsMerkezi.z), 40f, "runway");
            Kapat();

            Ac("Bolum5_KartalGecidi");
            h = Tek<ManzaraYeri>().Kur();
            foreach (float z in KartalGecidiHaritasi.SeritZ)
                Assert.Less(h.Aciklik(KartalGecidiHaritasi.KiyiX(z) - 20f, z), 40f, "landing beach");
            Kapat();

            Ac("Rota07");
            h = Tek<ManzaraYeri>().Kur();
            Assert.Less(h.Aciklik(GeceHaritasi.PistMerkezi.x, GeceHaritasi.PistMerkezi.y), 40f, "night runway");
        }

        /// <summary>Highest rise of the ground over the foot of a gun within <paramref name="r"/> metres.</summary>
        static float Gomulme(Terrain t, Vector3 p, float r)
        {
            float y0 = t.SampleHeight(p), en = 0f;
            for (int i = 0; i < 24; i++)
                for (int k = 1; k <= 3; k++)
                {
                    Vector3 q = p + Quaternion.Euler(0f, i * 15f, 0f) * new Vector3(0f, 0f, r * k / 3f);
                    en = Mathf.Max(en, Mathf.Abs(t.SampleHeight(q) - y0));
                }
            return en;
        }

        [Test]
        public void MountainGuns_StandOnLevelGround()
        {
            Ac("Bolum4_KursunDaglari");
            var t = Tek<Terrain>();
            foreach (UcaksavarMevzii u in Hepsi<UcaksavarMevzii>())
            {
                Vector3 p = u.transform.position;
                Assert.AreEqual(t.SampleHeight(p) + t.transform.position.y, p.y, 0.1f, u.name);
                Assert.LessOrEqual(Gomulme(t, p, 5f), 1.3f, $"{u.name} is not in the hillside");
            }
        }

        [Test]
        public void Guns_KeepTheirBarrelsAndLoseOnlyTheCubes()
        {
            foreach (string ad in new[] { "Rota07", "Bolum4_KursunDaglari" })
            {
                Ac(ad);
                UcaksavarMevzii[] toplar = Hepsi<UcaksavarMevzii>();
                Assert.Greater(toplar.Length, 2);
                foreach (UcaksavarMevzii u in toplar)
                {
                    Transform namlu = u.transform.Find("Namlu");
                    Assert.IsNotNull(namlu.Find("Namlular"), ad);
                    Assert.AreEqual(namlu, u.transform.Find("Kundak").GetComponent<KundakDonusu>().Namlu);
                    Assert.IsTrue(u.GetComponent<BoxCollider>().enabled);
                    foreach (Transform c in u.transform) if (c.name == "Kum Torbasi") Assert.IsFalse(c.GetComponent<Renderer>().enabled);
                }
                Kapat();
            }
        }
    }
}
