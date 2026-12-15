using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NU36.Tests
{
    /// <summary>Hafta 4 worksheet items in the real Rota04Hud: a whole sortie with markers, "+100" and landing points; take-off speed. Writes images to Logs/lab4_tamamlama.</summary>
    public class Lab4TamamlamaPlayTests
    {
        UcusKontrol ucus;
        InisAlgilayici algilayici;
        GorevYoneticisi yonetici;
        PuanCuzdani cuzdan;
        HudHedefIsaretleri isaret;
        HudPuanYazisi puanYazisi;
        HudHizSeridi serit;

        IEnumerator Yukle()
        {
            yield return SceneManager.LoadSceneAsync("Rota04Hud", LoadSceneMode.Single);
            yield return null;
            ucus = Object.FindAnyObjectByType<UcusKontrol>();
            algilayici = ucus.GetComponent<InisAlgilayici>();
            yonetici = Object.FindAnyObjectByType<GorevYoneticisi>();
            cuzdan = Object.FindAnyObjectByType<PuanCuzdani>();
            isaret = Object.FindAnyObjectByType<HudHedefIsaretleri>();
            puanYazisi = Object.FindAnyObjectByType<HudPuanYazisi>();
            serit = Object.FindAnyObjectByType<HudHizSeridi>();
            Object.FindAnyObjectByType<YenidenBasla>().SahneYukle = _ => { };
        }

        /// <summary>Saves the game view with the HUD at 1920x1080 (the canvas is drawn by the game camera for two frames).</summary>
        static IEnumerator Resim(string ad)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                yield break;
            Camera cam = Camera.main;
            var canvas = Object.FindAnyObjectByType<HudMetin>().GetComponent<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            yield return null;
            yield return null;
            yield return null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab4_tamamlama"));
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, ad + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(tex);
            yield return null;
        }

        IEnumerator Git(Vector3 konum)
        {
            ucus.transform.position = konum;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sortie_MarkersGainsAndLandingPoints()
        {
            yield return Yukle();
            yield return null;
            Assert.AreEqual(3, isaret.Isaretler.Count(i => i.Gorunur), "one marker per target");
            Assert.IsFalse(isaret.UsIsareti.Gorunur, "no base marker before the return phase");
            Assert.IsTrue(isaret.Isaretler.Any(i => i.Kenarda), "targets lie in three directions, so one is off screen");
            Assert.IsTrue(isaret.Isaretler.Any(i => !i.Kenarda), "Hedef_1 is ahead at the start");
            yield return Resim("01_baslangic");

            ucus.enabled = false;   // the test moves the aircraft
            int n = 0;
            foreach (KesifHedefi h in yonetici.Hedefler)
            {
                yield return Git(h.transform.position + Vector3.up * 60f);
                n++;
                Assert.AreEqual(100 * n, cuzdan.Puan);
                Assert.AreEqual("+100", puanYazisi.SonYazi.text);
                Assert.AreEqual(3 - n, isaret.Isaretler.Count(i => i.Gorunur), "the marker goes with its target");
                if (n == 1)
                {
                    yield return new WaitForSeconds(0.4f);
                    yield return Resim("02_arti_100");
                }
            }
            Assert.IsTrue(isaret.UsIsareti.Gorunur, "return phase: the base is marked");
            yield return Resim("03_donus");
            yield return new WaitForSeconds(puanYazisi.Sure + 0.2f);
            Assert.AreEqual(0, puanYazisi.Sayi, "the texts are gone after their time");

            yield return Git(yonetici.Ussu.transform.position + Vector3.up * 40f);
            Assert.IsTrue(yonetici.Tamamlandi);
            Assert.AreEqual(370, cuzdan.Puan, "3 x 100 + landing 30 + undamaged 40");
            Assert.AreEqual(370, Object.FindAnyObjectByType<GorevSonuEkrani>().SonPuan, "the end screen shows the final total");
            Assert.AreEqual("+70", puanYazisi.SonYazi.text);
            Assert.IsFalse(isaret.UsIsareti.Gorunur);

            yonetici.UsseVarildi();
            Assert.AreEqual(370, cuzdan.Puan, "paid once");
        }

        [UnityTest]
        public IEnumerator DamagedAircraft_GetsOnlyTheLandingPoints()
        {
            yield return Yukle();
            ucus.enabled = false;
            foreach (KesifHedefi h in yonetici.Hedefler)
                yield return Git(h.transform.position + Vector3.up * 60f);
            ucus.GetComponent<Saglik>().Vur(10);
            yield return Git(yonetici.Ussu.transform.position + Vector3.up * 40f);
            Assert.AreEqual(330, cuzdan.Puan);
        }

        [UnityTest]
        public IEnumerator TakeOff_FromTheGround_WorksOnlyAfterTheLine()
        {
            yield return Yukle();
            Assert.IsFalse(serit.KalkisMetni.enabled, "in the air: no take-off message");
            float Zemin() => algilayici.ZeminYuksekligi(ucus.transform.position.x, ucus.transform.position.z) + algilayici.TekerOfseti;
            ucus.GazAyarla(0f);
            ucus.transform.SetPositionAndRotation(new Vector3(ucus.transform.position.x, Zemin() - 0.05f, ucus.transform.position.z), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsTrue(algilayici.Yerde && !algilayici.Cakti, $"landed ({algilayici.CakmaNedeni})");
            StringAssert.StartsWith("KALKIŞ İÇİN HIZLAN", serit.KalkisMetni.text);
            Assert.IsTrue(serit.KalkisMetni.enabled);

            ucus.Yunuslama = -1f;   // S held: nose up
            float bitis = Time.time + 1.5f;
            while (Time.time < bitis)
            {
                yield return null;
                Assert.IsTrue(algilayici.Yerde, $"still on the ground at {ucus.Hiz:F1} m/s");
                Assert.That(ucus.transform.position.y, Is.EqualTo(Zemin()).Within(0.05f));
            }
            yield return Resim("04_yerde");

            ucus.GazGirdisi = 1f;
            float kalkis = 0f;
            bitis = Time.time + 12f;
            while (algilayici.Yerde && Time.time < bitis)
            {
                if (ucus.transform.position.y > Zemin() + 0.1f && kalkis == 0f)
                    kalkis = ucus.Hiz;
                yield return null;
            }
            Assert.IsFalse(algilayici.Yerde, "took off");
            Assert.IsFalse(algilayici.Cakti);
            Assert.That(kalkis, Is.GreaterThanOrEqualTo(25.9f), "lift-off speed");
            yield return null;
            Assert.IsFalse(serit.KalkisMetni.enabled);
            Assert.AreEqual(HudHizSeridi.DoluSayisi(ucus.Hiz, 50f, 25), serit.Bolmeler.Count(b => b.color != HudHizSeridi.SonukRenk));
        }
    }
}
