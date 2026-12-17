using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NU36.Tests
{
    /// <summary>Lab 13 in Play Mode: version on the cover, credits page, free flight; and (explicit) pictures of the pages.</summary>
    public class Lab13PlayTests
    {
        [SetUp]
        public void Kur() => OynanisOrtami.Temizle();

        [TearDown]
        public void Bitir()
        {
            AnaMenu.SerbestUcus = false;
            AnaMenu.DonusuUnut();
            if (DuraklatmaMenusu.Kalici != null) Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }

        static IEnumerator Ac()
        {
            yield return SceneManager.LoadSceneAsync("AnaMenu");
            yield return null;
        }

        static Rect Alan(Component c)
        {
            var k = new Vector3[4];
            ((RectTransform)c.transform).GetWorldCorners(k);
            return Rect.MinMaxRect(k[0].x, k[0].y, k[2].x, k[2].y);
        }

        [UnityTest]
        public IEnumerator Cover_ShowsTheVersion_AndTheCredits()
        {
            yield return Ac();
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            Assert.AreEqual("Sürüm " + Application.version, menu.SurumYazisi);
            Text surum = menu.GetComponentsInChildren<Text>().Single(t => t.text == menu.SurumYazisi);
            Canvas.ForceUpdateCanvases();
            Rect ekran = new Rect(-0.5f, -0.5f, Screen.width + 1f, Screen.height + 1f);
            string[] dugmeler = { "Basla", "Sefer", "Bolumler", "Secenekler", "Kontroller", "Kunye", "Cikis" };
            for (int i = 0; i < dugmeler.Length; i++)
            {
                Rect a = Alan(menu.Dugme(dugmeler[i]));
                Assert.IsTrue(ekran.Contains(a.min) && ekran.Contains(a.max), dugmeler[i] + " on screen");
                if (i > 0) Assert.IsFalse(a.Overlaps(Alan(menu.Dugme(dugmeler[i - 1]))), dugmeler[i] + " overlaps");
                Assert.IsFalse(a.Overlaps(Alan(surum)), "version under " + dugmeler[i]);
            }

            menu.Dugme("Kunye").onClick.Invoke();
            Assert.AreEqual(AnaMenu.Panel.Kunye, menu.Acik);
            yield return null;
            Text[] yazilar = menu.GetComponentsInChildren<Text>();
            foreach (Kunye.Varlik v in Kunye.Hazirlar)
            {
                Assert.IsTrue(yazilar.Any(t => t.text == v.Baslik), v.Ad);
                Text alt = yazilar.First(t => t.text == v.Alt);
                Assert.AreEqual(v.Alt.Length, alt.cachedTextGenerator.characterCountVisible, "whole line fits: " + v.Alt);
            }
            menu.Dugme("Geri_Kunye").onClick.Invoke();
            Assert.AreEqual(AnaMenu.Panel.Ana, menu.Acik);
        }

        [UnityTest]
        public IEnumerator FreeFlight_OpensAllFiveChapters_AndTheLocksComeBack()
        {
            yield return Ac();
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            var yuklenen = new List<string>();
            menu.SahneYukle = yuklenen.Add;
            menu.Dugme("Sefer").onClick.Invoke();
            Assert.IsFalse(menu.Dugme("Sefer_5").interactable, "locked for a new player");
            menu.Dugme("SerbestUcus").onClick.Invoke();
            foreach (Sefer.SeferBolumu b in Sefer.Bolumler)
            {
                Assert.IsTrue(menu.Dugme("Sefer_" + b.No).interactable);
                menu.Dugme("Sefer_" + b.No).onClick.Invoke();
            }
            CollectionAssert.AreEqual(Sefer.Bolumler.Select(b => b.Sahne).ToArray(), yuklenen);
            Assert.IsFalse(Ilerleme.AcikMi(2), "free flight alone opens nothing in the campaign");
            menu.Dugme("SerbestUcus").onClick.Invoke();
            Assert.IsFalse(menu.Dugme("Sefer_5").interactable);
            menu.SeferAc(5);
            Assert.AreEqual(5, yuklenen.Count, "locked again");
        }

        [UnityTest, Explicit("Writes images; run with -testFilter Lab13PlayTests.Goruntuler")]
        public IEnumerator Goruntuler()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab13/gorsel"));
            yield return Ac();
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            foreach (AnaMenu.Panel p in new[] { AnaMenu.Panel.Ana, AnaMenu.Panel.Kunye, AnaMenu.Panel.Sefer })
            {
                AnaMenu.SerbestUcus = p == AnaMenu.Panel.Sefer;
                menu.PanelAc(p);
                yield return null;
                MenuGorselKayit.Kaydet(Camera.main, "kapak_" + p, 1920, 1080, dir);
                MenuGorselKayit.Kaydet(Camera.main, "kapak_" + p, 1440, 1080, dir);
            }
        }
    }
}
