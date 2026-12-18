using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>
    /// TÜM HAFTALAR round trip (D-139), with real scene loads: from the main menu every week is opened through its button,
    /// runs 2 s unpaused, then is paused with whichever pause menu acts there (the scene's own in Bölüm 3–5, the persistent
    /// one in the older labs) and left with ANA MENÜ; the menu comes back on the TÜM HAFTALAR list with that week selected.
    /// Any error logged on the way fails the test (Unity Test Framework). Sunum menüsü (2026-12-18): Hafta 2–13, coming back
    /// selects the next week; a week's steps are shown with F1 in its scene; Hafta 12 and 13 open pages and GERİ goes back to
    /// the list.
    /// </summary>
    public class HaftalarTurTests
    {
        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AnaMenu.DonusuUnut();
            if (DuraklatmaMenusu.Kalici != null)
                Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }

        static IEnumerator Bekle(float saniye)
        {
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < saniye)
                yield return null;
        }

        static IEnumerator Yuklenmesini(string ad)
        {
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != ad; i++)
                yield return null;
            Assert.AreEqual(ad, SceneManager.GetActiveScene().name, ad + " loaded");
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryWeek_OpensFromTheMenu_AndReturnsToItsListEntry()
        {
            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single);
            yield return null;
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            Assert.AreEqual(AnaMenu.Panel.Ana, menu.Acik, "a fresh start opens the main panel");
            int n = menu.Bolumler.Count;
            Assert.AreEqual(AnaMenu.TumHaftalar().Length, n);

            for (int i = 0; i < n; i++)
            {
                AnaMenu.Bolum b = menu.Bolumler[i];
                int sonraki = Mathf.Min(i + 1, n - 1);
                if (i > 0) Assert.AreEqual(i, menu.SeciliHafta, b.ad + " is selected when its turn comes");
                MenuDugmesi d = menu.Dugme(b.DugmeAdi);
                Assert.IsTrue(d.interactable, b.ad + " can be opened");
                if (b.SayfaMi)
                {
                    d.onClick.Invoke();
                    Assert.AreEqual(b.sayfa == "Sefer" ? AnaMenu.Panel.Sefer : AnaMenu.Panel.Kunye, menu.Acik, b.ad + " opens its page");
                    Assert.AreEqual(b.adimlar, SunumNotu.Adimlar);
                    yield return null;
                    menu.Dugme(b.sayfa == "Sefer" ? "Geri_Sefer" : "Geri_Kunye").onClick.Invoke();
                    Assert.AreEqual(AnaMenu.Panel.Bolumler, menu.Acik, b.ad + ": GERİ goes back to the list");
                    Assert.AreEqual(sonraki, menu.SeciliHafta, b.ad + ": the next week is selected");
                    continue;
                }

                d.onClick.Invoke();
                yield return Yuklenmesini(b.sahne);
                yield return Bekle(2f);
                Assert.AreEqual(1f, Time.timeScale, b.sahne + " runs");
                Assert.IsTrue(SunumNotu.Kalici.IpucuGorunur, b.ad + ": hint F1");
                SunumNotu.Kalici.Degistir();
                Assert.IsTrue(SunumNotu.Kalici.Acik, b.ad + ": F1 shows the steps");
                Assert.AreEqual(SunumNotu.Numarali(b.adimlar), SunumNotu.Kalici.PanelYazisi);
                StringAssert.StartsWith("1. ", SunumNotu.Kalici.PanelYazisi);
                SunumNotu.Kalici.Degistir();
                Assert.IsFalse(SunumNotu.Kalici.Acik, b.ad + ": F1 hides them");

                DuraklatmaMenusu[] menuler = Object.FindObjectsByType<DuraklatmaMenusu>(FindObjectsSortMode.None);
                DuraklatmaMenusu duraklat = menuler.Single(m => m.Gorevde);
                string sahne = b.sahne;
                Assert.AreEqual(sahne == "Rota07" || sahne.StartsWith("Bolum4") || sahne.StartsWith("Bolum5"), !duraklat.KaliciMi,
                    sahne + ": the scene's own pause menu where there is one, else the persistent one");
                duraklat.Ac();
                Assert.AreEqual(0f, Time.timeScale, sahne + " paused");
                Assert.IsTrue(duraklat.AnaMenuDugmesi.interactable, sahne + ": ANA MENÜ");
                duraklat.AnaMenuDugmesi.onClick.Invoke();
                yield return Yuklenmesini("AnaMenu");
                Assert.AreEqual(1f, Time.timeScale);
                Assert.IsFalse(SunumNotu.Kalici.Acik, "no note in the menu");

                menu = Object.FindAnyObjectByType<AnaMenu>();
                Assert.AreEqual(AnaMenu.Panel.Bolumler, menu.Acik, "back on the week list");
                Assert.AreEqual(sonraki, menu.SeciliHafta, "with the next week selected");
                Assert.AreEqual(MenuDugmesi.Uzerinde, menu.Dugme(menu.Bolumler[sonraki].DugmeAdi).GorselSatir, "its button selected");
            }

            // GÖREVE BAŞLA forgets the list: after the latest mission the menu opens on the main panel.
            menu.PanelAc(AnaMenu.Panel.Ana);
            menu.Dugme("Basla").onClick.Invoke();
            yield return Yuklenmesini(menu.GorevSahnesi);
            yield return null;
            DuraklatmaMenusu son = Object.FindObjectsByType<DuraklatmaMenusu>(FindObjectsSortMode.None).Single(m => m.Gorevde);
            Assert.IsFalse(SunumNotu.Var, "GÖREVE BAŞLA carries no presentation note");
            Assert.IsFalse(SunumNotu.Kalici.IpucuGorunur);
            son.Ac();
            son.AnaMenuyeDon();
            yield return Yuklenmesini("AnaMenu");
            Assert.AreEqual(AnaMenu.Panel.Ana, Object.FindAnyObjectByType<AnaMenu>().Acik);
        }
    }
}
