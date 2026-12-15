using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NU36.Tests
{
    /// <summary>Hafta 4 worksheet items added to Rota04Hud: marker layout, score text, speed strip, take-off speed, scene wiring.</summary>
    public class Lab4TamamlamaTests
    {
        static readonly Vector2 Hd = new Vector2(1920f, 1080f);
        GameObject go;
        Scene scene;

        [TearDown]
        public void Temizle()
        {
            if (go != null) Object.DestroyImmediate(go);
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        // ---------------------------------------------------------------- markers
        [Test]
        public void Marker_OnScreen_IsDrawnAtTheTarget()
        {
            Assert.IsTrue(HudHedefIsaretleri.Yerlestir(new Vector3(0.6f, 0.65f, 300f), Hd, out Vector2 yer, out _));
            Assert.That(yer.x, Is.EqualTo(192f).Within(0.01f));
            Assert.That(yer.y, Is.EqualTo(162f).Within(0.01f));
        }

        [TestCase(3f, 0.6f, 100f, 1f)]      // in front, far to the right
        [TestCase(-2f, 0.6f, 100f, -1f)]    // in front, far to the left
        [TestCase(0.2f, 0.5f, -100f, 1f)]   // behind: the projection is mirrored, the target is on the right
        [TestCase(0.8f, 0.5f, -100f, -1f)]  // behind, on the left
        public void Marker_OffScreen_IsAnArrowOnTheCorrectSide(float x, float y, float z, float taraf)
        {
            Assert.IsFalse(HudHedefIsaretleri.Yerlestir(new Vector3(x, y, z), Hd, out Vector2 yer, out Vector2 yon));
            Assert.AreEqual(taraf, Mathf.Sign(yon.x));
            Assert.That(Mathf.Abs(yer.x), Is.GreaterThan(500f), "at the side of the screen");
        }

        [Test]
        public void Marker_BehindTheInstrumentPods_IsMovedIntoTheFreeArea()
        {
            foreach (Vector2 boy in new[] { Hd, new Vector2(2580f, 1080f), new Vector2(1920f, 1440f) })
                for (float x = -3f; x <= 4f; x += 0.13f)
                    for (float y = -3f; y <= 4f; y += 0.17f)
                        foreach (float z in new[] { 50f, -50f })
                        {
                            HudHedefIsaretleri.Yerlestir(new Vector3(x, y, z), boy, out Vector2 yer, out _);
                            Assert.IsTrue(HudHedefIsaretleri.BosAlandaMi(yer, boy), $"{boy} viewport ({x:F2}, {y:F2}, {z}) -> {yer}");
                        }
            Assert.IsFalse(HudHedefIsaretleri.BosAlandaMi(new Vector2(-760f, -290f), Hd), "the speed dial is not free");
        }

        // ---------------------------------------------------------------- score text and strip
        [Test]
        public void ScoreText_RisesFastThenSlow_AndFadesAtTheEnd()
        {
            Assert.AreEqual(0f, HudPuanYazisi.Yukselis(0f), 1e-5f);
            Assert.AreEqual(1f, HudPuanYazisi.Yukselis(1f), 1e-5f);
            Assert.Greater(HudPuanYazisi.Yukselis(0.25f), 0.5f, "more than half of the way in the first quarter");
            Assert.AreEqual(1f, HudPuanYazisi.Saydamlik(0.5f), 1e-5f);
            Assert.AreEqual(0f, HudPuanYazisi.Saydamlik(1f), 1e-5f);
        }

        [Test]
        public void SpeedStrip_ReachesTheLineExactlyAtTheTakeOffSpeed()
        {
            Assert.AreEqual(0, HudHizSeridi.DoluSayisi(0f, 50f, 25));
            Assert.AreEqual(12, HudHizSeridi.DoluSayisi(25.9f, 50f, 25));
            Assert.AreEqual(13, HudHizSeridi.DoluSayisi(26f, 50f, 25), "13 segments of 2 m/s = 26 m/s");
            Assert.AreEqual(25, HudHizSeridi.DoluSayisi(80f, 50f, 25));
            StringAssert.Contains("25 / 26", HudHizSeridi.KalkisYazisi(25.9f, 26f));
            StringAssert.Contains("BURNU KALDIR", HudHizSeridi.KalkisYazisi(26f, 26f));
        }

        // ---------------------------------------------------------------- score
        [Test]
        public void Wallet_ReportsEachGainItself()
        {
            go = new GameObject("Cuzdan");
            var c = go.AddComponent<PuanCuzdani>();
            var kazanc = new List<int>();
            c.PuanEklendi += kazanc.Add;
            c.Ekle(100);
            c.Ekle(0);
            c.Ekle(70);
            CollectionAssert.AreEqual(new[] { 100, 70 }, kazanc);
        }

        // ---------------------------------------------------------------- take-off speed
        InisAlgilayici Yerde(float kalkisHizi, out UcusKontrol ucus)
        {
            go = new GameObject("Ucak");
            ucus = go.AddComponent<UcusKontrol>();
            var a = go.AddComponent<InisAlgilayici>();
            a.Ucus = ucus;
            a.ZeminYuksekligi = (x, z) => 0f;
            a.KalkisHizi = kalkisHizi;
            ucus.GazAyarla(0f);   // 8 m/s
            go.transform.position = new Vector3(0f, a.TekerOfseti, 0f);
            a.Adim();
            Assert.IsTrue(a.Yerde && !a.Cakti, "controlled landing");
            return a;
        }

        static void BurnuKaldir(GameObject g, float y) =>
            g.transform.SetPositionAndRotation(new Vector3(0f, y, 0f), Quaternion.Euler(-10f, 30f, 0f));

        [Test]
        public void TakeOff_BelowTheLimit_StaysOnTheGround_AndAboveItLiftsOff()
        {
            InisAlgilayici a = Yerde(26f, out UcusKontrol ucus);
            float yerY = a.TekerOfseti;

            ucus.GazAyarla(0.5f);   // 25 m/s
            BurnuKaldir(go, yerY + 0.5f);
            a.Adim();
            Assert.AreEqual(yerY, go.transform.position.y, 1e-4f, "held on the ground at 25 m/s");
            Assert.AreEqual(0f, go.transform.forward.y, 1e-4f, "the nose cannot be raised");
            Assert.AreEqual(30f, go.transform.eulerAngles.y, 1e-2f, "the heading is kept");

            ucus.GazAyarla(0.6f);   // 28.4 m/s
            BurnuKaldir(go, yerY + 0.5f);
            a.Adim();
            Assert.AreEqual(yerY + 0.5f, go.transform.position.y, 1e-4f);
            Assert.Greater(go.transform.forward.y, 0.1f);

            ucus.GazAyarla(0.4f);   // slower again, already off the ground: must not snap back
            go.transform.position = new Vector3(0f, yerY + 1.5f, 0f);
            a.Adim();
            Assert.AreEqual(yerY + 1.5f, go.transform.position.y, 1e-4f);
            go.transform.position = new Vector3(0f, yerY + 3.5f, 0f);
            a.Adim();
            Assert.IsFalse(a.Yerde, "airborne");
        }

        [Test]
        public void TakeOff_WithoutALimit_BehavesAsInTheOtherLabs()
        {
            InisAlgilayici a = Yerde(0f, out _);
            BurnuKaldir(go, a.TekerOfseti + 0.5f);
            a.Adim();
            Assert.AreEqual(a.TekerOfseti + 0.5f, go.transform.position.y, 1e-4f);
            Assert.Greater(go.transform.forward.y, 0.1f);
        }

        // ---------------------------------------------------------------- scene
        [Test]
        public void Rota04Hud_IsWired_AndTheOtherScenesPayNoLandingPoints()
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Rota04Hud.unity", OpenSceneMode.Additive);
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject oyun = roots.Single(g => g.name == "Oyun"), hud = roots.Single(g => g.name == "HUD");
            var cuzdan = oyun.GetComponent<PuanCuzdani>();
            var yonetici = oyun.GetComponent<GorevYoneticisi>();
            var ucus = roots.Select(g => g.GetComponent<UcusKontrol>()).Single(u => u != null);
            Assert.AreSame(cuzdan, yonetici.Cuzdan);
            Assert.AreEqual(30, cuzdan.InisPuani);
            Assert.AreEqual(40, cuzdan.TemizInisPuani);
            Assert.AreEqual(26f, ucus.GetComponent<InisAlgilayici>().KalkisHizi);

            var isaret = hud.GetComponentsInChildren<HudHedefIsaretleri>(true).Single();
            Assert.AreSame(yonetici, isaret.Yonetici);
            Assert.AreSame(ucus.transform, isaret.Ucak);
            Assert.IsNotNull(isaret.Kamera);
            Assert.IsNotNull(isaret.Sayfa);
            Assert.AreEqual(0, isaret.transform.GetSiblingIndex(), "drawn under the frame");
            Assert.AreSame(cuzdan, hud.GetComponentsInChildren<HudPuanYazisi>(true).Single().Cuzdan);
            var serit = hud.GetComponentsInChildren<HudHizSeridi>(true).Single();
            Assert.AreEqual(25, serit.Bolmeler.Length);
            Assert.IsTrue(serit.Bolmeler.All(b => b != null) && serit.KalkisMetni != null);

            Scene rota04 = EditorSceneManager.OpenScene("Assets/Scenes/Rota04.unity", OpenSceneMode.Additive);
            GameObject[] eski = rota04.GetRootGameObjects();
            PuanCuzdani eskiCuzdan = eski.Single(g => g.name == "Oyun").GetComponent<GorevYoneticisi>().Cuzdan;
            float eskiKalkis = eski.Select(g => g.GetComponent<InisAlgilayici>()).Single(x => x != null).KalkisHizi;
            EditorSceneManager.CloseScene(rota04, true);
            Assert.IsNull(eskiCuzdan);
            Assert.AreEqual(0f, eskiKalkis);
        }
    }
}
