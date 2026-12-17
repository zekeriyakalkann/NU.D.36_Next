using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>Lab 12: images of the new menu pages and the reputation message → Logs/lab12/gorsel/. Not a pass/fail test.</summary>
    [Explicit("Writes images; run with -testFilter Lab12GorselKayit")]
    public class Lab12GorselKayit
    {
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab12/gorsel"));

        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            OlayKaydi.Izin = false;
            AnaMenu.DonusuUnut();
            if (DuraklatmaMenusu.Kalici != null) Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }

        static void Kaydet(string ad)
        {
            MenuGorselKayit.Kaydet(Camera.main, ad, 1920, 1080, Dir);
            MenuGorselKayit.Kaydet(Camera.main, ad, 1440, 1080, Dir);
        }

        static IEnumerator Bekle(float s)
        {
            float son = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < son) yield return null;
        }

        [UnityTest]
        public IEnumerator Goruntuler()
        {
            OynanisOrtami.Temizle();
            OlayKaydi.Izin = null;
            yield return SceneManager.LoadSceneAsync("AnaMenu");
            yield return Bekle(1.5f);
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            Kaydet("01_izin_sorusu");
            menu.Dugme("KayitEvet").onClick.Invoke();
            yield return Bekle(0.5f);
            Kaydet("02_ana_menu");
            Ilerleme.Isle(new BolumSonucu { Bolum = 1, Basari = true, CanYuzdesi = 80f, Oran = 1f }, out _);
            Ilerleme.Isle(new BolumSonucu { Bolum = 2, Basari = false, CanYuzdesi = 0f, Oran = 0.5f }, out _);
            menu.PanelAc(AnaMenu.Panel.Sefer);
            yield return Bekle(0.5f);
            Kaydet("03_sefer");
            menu.PanelAc(AnaMenu.Panel.Secenekler);
            yield return Bekle(0.5f);
            Kaydet("04_secenekler");

            yield return SceneManager.LoadSceneAsync("Bolum5_KartalGecidi");
            yield return null;
            var gorev = Object.FindAnyObjectByType<KartalGecidiGorevi>();
            gorev.SahneYukle = _ => { };
            yield return Bekle(1.5f);
            Object.FindAnyObjectByType<UcusKontrol>().GetComponent<Saglik>().Vur(1000);
            yield return Bekle(1f);
            Kaydet("05_itibar_bildirimi");
            yield return SceneManager.LoadSceneAsync("Bolum5_KartalGecidi");
            yield return Bekle(1f);
            var d = Object.FindObjectsByType<DuraklatmaMenusu>(FindObjectsInactive.Exclude).First();
            d.Ac();
            yield return null;
            d.AyarlarDugmesi.onClick.Invoke();
            yield return null;
            Kaydet("06_duraklatma_ayarlar");
            d.Devam();

            // The longest message over every chapter's HUD and end panel.
            const System.Reflection.BindingFlags Gizli = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (Sefer.SeferBolumu b in Sefer.Bolumler)
            {
                yield return SceneManager.LoadSceneAsync(b.Sahne);
                yield return Bekle(0.6f);
                foreach (MonoBehaviour h in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    foreach (string alan in new[] { "sonPaneli", "tamamPaneli" })
                        if (h.GetType().GetField(alan, Gizli)?.GetValue(h) is GameObject p) p.SetActive(true);
                typeof(BolumIzleyici).GetMethod("BildirimGoster", Gizli).Invoke(BolumIzleyici.Tek, new object[]
                    { BolumIzleyici.BildirimYazisi(new BolumSonucu { Bolum = b.No, Basari = true, CanYuzdesi = 100f, Oran = 1f }, 150, Mathf.Min(5, b.No + 1)) });
                Kaydet($"07_bildirim_bolum{b.No}");
            }

            // The low graphics level next to the high one.
            int once = QualitySettings.GetQualityLevel();
            foreach (Sefer.SeferBolumu b in Sefer.Bolumler)
            {
                yield return SceneManager.LoadSceneAsync(b.Sahne);
                QualitySettings.SetQualityLevel(0, true);
                yield return Bekle(0.6f);
                MenuGorselKayit.Kaydet(Camera.main, $"08_dusuk_grafik_bolum{b.No}", 1920, 1080, Dir);
                QualitySettings.SetQualityLevel(1, true);
                yield return null;
                MenuGorselKayit.Kaydet(Camera.main, $"08_yuksek_grafik_bolum{b.No}", 1920, 1080, Dir);
            }
            QualitySettings.SetQualityLevel(once, true);
            Assert.Pass(Dir);
        }
    }
}
