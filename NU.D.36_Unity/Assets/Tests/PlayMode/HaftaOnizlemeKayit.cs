using System.Collections;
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
            foreach (AnaMenu.Bolum b in AnaMenu.TumHaftalar())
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

        /// <summary>The TÜM HAFTALAR panel with the card on Hafta 7 → Logs/haftalar/gorsel/ (16:9, 720p, 4:3).</summary>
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
            MenuArayuzu.Sec(menu.Dugme("Bolum_Rota07"));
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
