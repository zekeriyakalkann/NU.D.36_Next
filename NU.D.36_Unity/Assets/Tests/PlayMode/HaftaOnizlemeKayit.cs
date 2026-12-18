using System.Collections;
using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>
    /// Week previews for the TÜM HAFTALAR card (D-139, explicit, run on demand): loads every week's scene, lets it run
    /// 3 s and writes the game camera's picture (world only, with post-processing, no HUD) to
    /// Assets/UI/Haftalar/&lt;scene&gt;.png at 960x540. Afterwards NU36.Editor.HaftalarMenu.Guncelle assigns them.
    /// </summary>
    [Explicit("Writes Assets/UI/Haftalar/*.png; run with -testFilter NU36.Tests.HaftaOnizlemeKayit")]
    public class HaftaOnizlemeKayit
    {
        const int En = 960, Boy = 540;
        static string Dir => Path.Combine(Application.dataPath, "UI/Haftalar");

        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        static void Kaydet(Camera cam, string dosya)
        {
            var hdr = new RenderTexture(En, Boy, 24, RenderTextureFormat.DefaultHDR);
            RenderTexture eski = cam.targetTexture;
            cam.targetTexture = hdr;
            cam.Render();
            cam.targetTexture = eski;
            var ldr = new RenderTexture(En, Boy, 0);
            Graphics.Blit(hdr, ldr);
            RenderTexture.active = ldr;
            var tex = new Texture2D(En, Boy, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, En, Boy), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, dosya), tex.EncodeToPNG());
            Object.Destroy(tex);
            foreach (RenderTexture r in new[] { hdr, ldr }) { r.Release(); Object.Destroy(r); }
        }

        [UnityTest]
        public IEnumerator EveryWeek_Preview()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("no graphics device (-nographics)");
            foreach (AnaMenu.Bolum b in AnaMenu.TumHaftalar().Where(b => b.hafta <= 9))
            {
                yield return SceneManager.LoadSceneAsync(b.sahne, LoadSceneMode.Single);
                float t = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t < 3f)
                    yield return null;
                Camera cam = Camera.main;
                Assert.IsNotNull(cam, b.sahne + ": main camera");
                Kaydet(cam, b.sahne + ".png");
                Debug.Log($"[Haftalar] preview {b.sahne}.png");
            }
        }

        /// <summary>Previews of Hafta 10–13 (2026-12-18): 10 looks at the landing ships, 11 is the flight with the cockpit HUD,
        /// 12 the SEFER page, 13 the cover with its version → Assets/UI/Haftalar/Hafta1x.png.</summary>
        [UnityTest]
        public IEnumerator LaterWeeks_Preview()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("no graphics device (-nographics)");
            string gecici = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/haftalar/onizleme_gecici"));
            void Tasi(string ad)
            {
                File.Copy(Path.Combine(gecici, $"{ad}_{En}x{Boy}.png"), Path.Combine(Dir, ad + ".png"), true);
                Debug.Log($"[Haftalar] preview {ad}.png");
            }

            yield return SceneManager.LoadSceneAsync("Bolum5_KartalGecidi", LoadSceneMode.Single);
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 4f)
                yield return null;
            MenuGorselKayit.Kaydet(Camera.main, "Hafta11", En, Boy, gecici);
            Tasi("Hafta11");

            CikarmaGemisi gemi = Object.FindObjectsByType<CikarmaGemisi>(FindObjectsSortMode.InstanceID).First();
            var bakis = new GameObject("Onizleme Kamerasi").AddComponent<Camera>();
            bakis.fieldOfView = 40f;
            bakis.farClipPlane = 6000f;
            Vector3 g = gemi.transform.position;
            bakis.transform.position = g - gemi.transform.forward * 62f + Vector3.up * 26f + gemi.transform.right * 34f;
            bakis.transform.LookAt(g + Vector3.up * 4f);
            Camera.main.enabled = false;
            Kaydet(bakis, "Hafta10.png");
            Debug.Log("[Haftalar] preview Hafta10.png");

            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single);
            yield return null;
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            menu.SahneYukle = _ => { };
            menu.PanelAc(AnaMenu.Panel.Sefer);
            yield return null;
            MenuGorselKayit.Kaydet(Camera.main, "Hafta12", En, Boy, gecici);
            Tasi("Hafta12");
            menu.PanelAc(AnaMenu.Panel.Ana);
            yield return null;
            MenuGorselKayit.Kaydet(Camera.main, "Hafta13", En, Boy, gecici);
            Tasi("Hafta13");
            AnaMenu.DonusuUnut();
            if (DuraklatmaMenusu.Kalici != null)
                Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }

        /// <summary>The F1 presentation note over the HUD of the busiest scenes → Logs/haftalar/gorsel/not_*.png (16:9, 4:3).</summary>
        [UnityTest]
        public IEnumerator PresentationNote_Images()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("no graphics device (-nographics)");
            string klasor = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/haftalar/gorsel"));
            SunumNotu not = SunumNotu.KaliciOlustur("AnaMenu");
            AnaMenu.Bolum[] haftalar = AnaMenu.TumHaftalar();
            foreach (int h in new[] { 5, 7, 11 })
            {
                AnaMenu.Bolum b = haftalar.First(x => x.hafta == h);
                SunumNotu.Ayarla(b.ad, b.adimlar);
                yield return SceneManager.LoadSceneAsync(b.sahne, LoadSceneMode.Single);
                float t = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t < 3f)
                    yield return null;
                not.Degistir();
                yield return null;
                foreach (Vector2Int boy in new[] { new Vector2Int(1920, 1080), new Vector2Int(1440, 1080) })
                    MenuGorselKayit.Kaydet(Camera.main, "not_hafta" + h, boy.x, boy.y, klasor);
                not.Degistir();
            }
            SunumNotu.Temizle();
            Object.Destroy(not.gameObject);
        }

        /// <summary>The TÜM HAFTALAR panel with the card on Hafta 10 → Logs/haftalar/gorsel/ (16:9, 720p, 4:3).</summary>
        [UnityTest]
        public IEnumerator WeekPanel_Images()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("no graphics device (-nographics)");
            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single);
            yield return null;
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            menu.SahneYukle = _ => { };
            menu.PanelAc(AnaMenu.Panel.Bolumler);
            MenuArayuzu.Sec(menu.Dugme("Hafta_10"));
            yield return null;
            yield return null;
            string klasor = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/haftalar/gorsel"));
            foreach (Vector2Int b in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
                MenuGorselKayit.Kaydet(Camera.main, "tum_haftalar", b.x, b.y, klasor);
            AnaMenu.DonusuUnut();
            if (DuraklatmaMenusu.Kalici != null)
                Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }
    }
}
