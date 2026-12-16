using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 11: images of the cockpit for checking the look → Logs/lab11/gorsel/. Not a pass/fail test.
    /// The game view is set to the picture size first, so that markers and gun sight are where they are in the game.
    /// Run with -testFilter Lab11GorselKayit.
    /// </summary>
    [Explicit("Writes images; run with -testFilter Lab11GorselKayit")]
    public class Lab11GorselKayit
    {
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab11/gorsel"));

        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            CikarmaFilosu.SonrakiTohum = null;
        }

        static void Kaydet(Camera cam, string ad, int w, int h)
        {
            var tuvaller = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            foreach (Canvas c in tuvaller) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.05f; }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var ldr = new RenderTexture(w, h, 0);
            Graphics.Blit(rt, ldr);
            RenderTexture.active = ldr;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            foreach (Canvas c in tuvaller) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, ad + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            ldr.Release();
        }

        static IEnumerator Boyut(int w, int h)
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, $"Lab11 {w}x{h}");
#endif
            yield return null;
            yield return null;
            Debug.Log($"[Lab11GorselKayit] game view {Screen.width}x{Screen.height}");
        }

        [UnityTest]
        public IEnumerator Goruntuler()
        {
            CikarmaFilosu.SonrakiTohum = 48213;
            yield return SceneManager.LoadSceneAsync("Bolum5_KartalGecidi", LoadSceneMode.Single);
            yield return Boyut(1920, 1080);
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            var filo = Object.FindAnyObjectByType<CikarmaFilosu>();
            var koruma = Object.FindAnyObjectByType<KorumaUcuslari>();
            Object.FindAnyObjectByType<KartalGecidiGorevi>().SahneYukle = _ => { };
            if (ucus.TryGetComponent(out InisAlgilayici ia)) ia.enabled = false;
            foreach (var c in ucus.GetComponentsInChildren<CarpismaAlgilayici>()) c.enabled = false;
            ucus.GetComponent<Saglik>().BaslangicAyarla(100000);
            ucus.GetComponent<Bolum4Nisan>().Yardim = false;
            Camera cam = Camera.main;

            IEnumerator Tut(System.Func<(Vector3 yer, Vector3 bak)> poz, System.Func<bool> dur, float sure)
            {
                float bitis = Time.time + sure;
                while (!dur() && Time.time < bitis)
                {
                    var (yer, bak) = poz();
                    ucus.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(bak));
                    ucus.HizAyarla(0f);
                    yield return null;
                }
            }

            // Over the beach, the ships ahead, one of them unloading.
            CikarmaGemisi g = filo.SeritGemisi(1);
            g.Isinla(20f);
            filo.SeritGemisi(2).Isinla(300f);
            Time.timeScale = 4f;
            System.Func<(Vector3, Vector3)> izle = () => (new Vector3(950f, 230f, 260f), new Vector3(1f, -0.16f, -0.25f));
            yield return Tut(izle, () => g.KarayaCikan >= 2, 60f);
            Time.timeScale = 1f;
            yield return Tut(izle, () => false, 1f);
            Kaydet(cam, "01_kokpit", 1920, 1080);

            // A fighter behind, to the left; the same in a 4:3 window.
            DusmanUcagi u = koruma.Ucaklar.First(x => x.gameObject.activeInHierarchy);
            System.Func<(Vector3, Vector3)> arkada = () => (u.transform.position + Quaternion.Euler(0f, 25f, 0f) * u.transform.forward * 380f, u.transform.forward);
            yield return Tut(arkada, () => false, 1.5f);
            Kaydet(cam, "02_arkanda_avci", 1920, 1080);
            yield return Boyut(1440, 1080);
            yield return Tut(arkada, () => false, 0.3f);
            Kaydet(cam, "03_arkanda_avci_4x3", 1440, 1080);
            yield return Boyut(1920, 1080);

            // A fighter in the sights, the aim ring and the gun sight.
            yield return Tut(() => (u.transform.position - u.transform.forward * 260f - u.transform.right * 25f, u.transform.forward), () => false, 1f);
            Kaydet(cam, "04_nisangah", 1920, 1080);

            var menu = Object.FindAnyObjectByType<DuraklatmaMenusu>();
            menu.Ac();
            yield return null;
            Kaydet(cam, "05_duraklatma", 1920, 1080);
            menu.AyarlarDugmesi.onClick.Invoke();
            yield return null;
            Kaydet(cam, "06_ayarlar", 1920, 1080);
            menu.Devam();
            Assert.Pass(Dir);
        }
    }
}
