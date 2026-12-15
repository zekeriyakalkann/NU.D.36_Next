using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using H = NU36.KartalGecidiHaritasi;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 10: images of the enemies' behaviour for checking the look → Logs/lab10/gorsel/. Not a pass/fail test.
    /// Run with -testFilter Lab10GorselKayit.
    /// </summary>
    [Explicit("Writes images; run with -testFilter Lab10GorselKayit")]
    public class Lab10GorselKayit
    {
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab10/gorsel"));

        [TearDown]
        public void Bitir() => Time.timeScale = 1f;

        static void Kaydet(Camera cam, string ad, bool hud, int w = 1920, int h = 1080)
        {
            var tuvaller = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            foreach (Canvas c in tuvaller)
            {
                if (hud) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.05f; }
                else c.enabled = false;
            }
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
            foreach (Canvas c in tuvaller) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.enabled = true; }
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, ad + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            ldr.Release();
        }

        [UnityTest]
        public IEnumerator Goruntuler()
        {
            CikarmaFilosu.SonrakiTohum = 48213;
            yield return SceneManager.LoadSceneAsync("Bolum5_KartalGecidi", LoadSceneMode.Single);
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            var filo = Object.FindAnyObjectByType<CikarmaFilosu>();
            var koruma = Object.FindAnyObjectByType<KorumaUcuslari>();
            Object.FindAnyObjectByType<KartalGecidiGorevi>().SahneYukle = _ => { };
            if (ucus.TryGetComponent(out InisAlgilayici ia)) ia.enabled = false;
            foreach (var c in ucus.GetComponentsInChildren<CarpismaAlgilayici>()) c.enabled = false;
            ucus.GetComponent<Saglik>().BaslangicAyarla(100000);
            ucus.GetComponent<Bolum4Nisan>().Yardim = false;
            Camera cam = Camera.main;

            IEnumerator Tut(Vector3 yer, Vector3 bak, System.Func<bool> dur, float sure)
            {
                float bitis = Time.time + sure;
                while (!dur() && Time.time < bitis)
                {
                    ucus.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(bak));
                    ucus.HizAyarla(0f);
                    yield return null;
                }
            }

            yield return null;   // the fleet starts in its first frame
            yield return null;

            // Ships in four states: one unloading, one coming in, the others out at sea; the HUD lines and the GPS cones.
            CikarmaGemisi g = filo.SeritGemisi(1);
            g.Isinla(20f);
            filo.SeritGemisi(2).Isinla(300f);
            Time.timeScale = 4f;
            Vector3 izle = new Vector3(950f, 230f, 260f), bakis = new Vector3(1f, -0.16f, -0.25f);
            yield return Tut(izle, bakis, () => g.KarayaCikan >= 2, 60f);
            Time.timeScale = 1f;
            yield return Tut(izle, bakis, () => false, 1f);
            Kaydet(cam, "01_gemi_ve_avci_durumlari", true);

            // A fighter that has found the player.
            Time.timeScale = 2f;
            yield return Tut(new Vector3(1900f, 300f, 0f), Vector3.right, () => koruma.Ucaklar.Any(u => u.gameObject.activeInHierarchy && u.Akil.Simdiki == AvciAkli.Hal.Ates), 90f);
            DusmanUcagi avci = koruma.Ucaklar.First(u => u.gameObject.activeInHierarchy);
            avci = koruma.Ucaklar.FirstOrDefault(u => u.gameObject.activeInHierarchy && u.Akil.Simdiki == AvciAkli.Hal.Ates) ?? avci;
            Time.timeScale = 1f;
            yield return Tut(new Vector3(1900f, 300f, 0f), avci.transform.position - new Vector3(1900f, 300f, 0f), () => false, 0.6f);
            Kaydet(cam, "02_avci_ates", true);

            // The tanks among rocks and wrecks; the assembly area. Free camera.
            if (cam.TryGetComponent(out TakipKamerasi takip)) takip.enabled = false;
            ucus.enabled = false;
            ucus.transform.position = new Vector3(-2500f, 800f, 0f);
            Time.timeScale = 4f;
            float bit = Time.time + 120f;
            CikarmaTanki t = g.Tanklar[0];
            while (Vector3.Distance(t.transform.position, H.KaraYeri(filo.Duzen.SeritZ[1])) < 70f && Time.time < bit) yield return null;
            Time.timeScale = 1f;
            void Bak(Vector3 konum, Vector3 hedef) => cam.transform.SetPositionAndRotation(konum, Quaternion.LookRotation(hedef - konum));
            Vector3 p = t.transform.position;
            Bak(p + new Vector3(55f, 38f, -55f), p + new Vector3(-25f, 0f, 15f));
            Kaydet(cam, "03_tank_kayalar_arasinda", false);
            Vector3 kiyi = new Vector3(1290f, 8f, 0f);
            Bak(kiyi + new Vector3(330f, 260f, 0f), kiyi + new Vector3(-40f, 0f, 0f));
            Kaydet(cam, "04_kumsal_ustten", false);
            Transform enkaz = GameObject.Find("Dusman Hatti").transform.Find("Tank Enkazi");
            Bak(enkaz.position + new Vector3(20f, 9f, -16f), enkaz.position + Vector3.up);
            Kaydet(cam, "05_enkaz", false);
            Time.timeScale = 5f;
            bit = Time.time + 250f;
            while (g.Tanklar.Any(x => x.Simdiki != CikarmaTanki.Durum.Park) && Time.time < bit) yield return null;
            Time.timeScale = 1f;
            Vector3 top = H.ToplanmaMerkezi + Vector3.up * 7f;
            Bak(top + new Vector3(70f, 35f, -60f), top + new Vector3(-20f, 0f, 0f));
            Kaydet(cam, "06_toplanma_noktasi", false);

            // The leaving ship and a rock stack.
            Vector3 gp = g.transform.position;
            Bak(gp + new Vector3(-90f, 35f, -80f), gp);
            Kaydet(cam, "07_cekilen_gemi", false);
            Transform kaya = GameObject.Find("Dusman Hatti").transform.Find("Kayalik");
            Vector3 k = kaya.GetChild(0).position;
            Bak(new Vector3(k.x + 350f, 130f, k.z + 420f), new Vector3(k.x, 70f, k.z));
            Kaydet(cam, "08_kayalik", false);
            Assert.Pass(Dir);
        }
    }
}
