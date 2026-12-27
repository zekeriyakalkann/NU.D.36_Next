using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>Pictures of the new look of Hafta 1–3 (explicit) → Logs/hafta123/.
    /// -runTests -testPlatform PlayMode -testFilter NU36.Tests.Hafta123GorselKayit</summary>
    [Explicit("Writes Logs/hafta123/*.png")]
    public class Hafta123GorselKayit
    {
        static string Klasor => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/hafta123"));

        static IEnumerator Bekle(float s) { float t = 0f; while (t < s) { t += Time.deltaTime; yield return null; } }

        /// <summary>The game camera's own picture, taken at the end of a frame so that the instanced plants are in it.</summary>
        static IEnumerator Cek(string ad, int en = 1600, int boy = 900)
        {
            Camera cam = Camera.main;
            var rt = new RenderTexture(en, boy, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; // URP takes the sample count from the target
            cam.targetTexture = rt;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrameOrNull();
            RenderTexture.active = rt;
            var t = new Texture2D(en, boy, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, en, boy), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory(Klasor);
            File.WriteAllBytes(Path.Combine(Klasor, ad + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
            rt.Release();
            Object.Destroy(rt);
        }

        // WaitForEndOfFrame never returns in batch mode; there one more frame does.
        sealed class WaitForEndOfFrameOrNull : CustomYieldInstruction
        {
            readonly int kare = Time.frameCount;
            public override bool keepWaiting => Time.frameCount <= kare;
        }

        static IEnumerator Bak(string ad, Vector3 konum, Vector3 hedef, float aci = 50f)
        {
            Camera cam = Camera.main;
            if (cam.TryGetComponent(out TakipKamerasi t)) t.enabled = false;
            cam.transform.position = konum;
            cam.transform.LookAt(hedef);
            cam.fieldOfView = aci;
            yield return Bekle(0.7f);
            cam.transform.position = konum;
            cam.transform.LookAt(hedef);
            yield return Cek(ad);
        }

        [UnitySetUp]
        public IEnumerator Hazirla()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics device");
            yield return null;
        }

        [UnityTest, Order(1)]
        public IEnumerator Hafta2()
        {
            yield return SceneManager.LoadSceneAsync("Rota02", LoadSceneMode.Single);
            yield return Bekle(0.5f);
            yield return Cek("h2_01_baslangic");
            yield return Bekle(1.2f);
            yield return Cek("h2_02_yolda");
            yield return Bekle(4f);
            yield return Cek("h2_03_varis");
            yield return Bak("h2_04_mevzi", new Vector3(8f, 3.5f, -9f), new Vector3(0f, 0.3f, 0.5f), 45f);
            yield return Bak("h2_05_balon", new Vector3(54f, 26f, 44f), new Vector3(39f, 28f, 58f), 50f);
        }

        [UnityTest, Order(2)]
        public IEnumerator Hafta1_Ucak()
        {
            yield return SceneManager.LoadSceneAsync("Rota03", LoadSceneMode.Single);
            Transform u = Object.FindAnyObjectByType<UcusKontrol>().transform;
            u.GetComponent<UcusKontrol>().enabled = false;
            u.position = new Vector3(0f, 30f, 0f);
            Vector3 p = u.position;
            yield return Bak("h1_01_on", p + new Vector3(5.5f, 1.4f, 7.5f), p + new Vector3(0f, 0.1f, 0.6f), 42f);
            yield return Bak("h1_02_arka", p + new Vector3(-6f, 3.2f, -7.5f), p, 42f);
            yield return Bak("h1_03_motor", p + new Vector3(2.4f, 0.5f, 5.4f), p + new Vector3(0f, 0f, 3f), 36f);
            yield return Bak("h1_04_yan", p + new Vector3(9.5f, 0.8f, 0.4f), p + new Vector3(0f, 0f, 0f), 45f);
        }

        [UnityTest, Order(3)]
        public IEnumerator Hafta3()
        {
            yield return SceneManager.LoadSceneAsync("Rota03", LoadSceneMode.Single);
            yield return Bekle(1f);
            yield return Cek("h3_01_baslangic");
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            ucus.Yatis = 0.5f;
            yield return Bekle(0.6f);
            ucus.Yatis = 0f;
            yield return Cek("h3_02_yatis");
            Transform u = ucus.transform;
            foreach ((string ad, Vector3 yer, float yon) in new[] { ("h3_03_orman", new Vector3(-420f, 45f, 260f), 300f), ("h3_04_dag", new Vector3(200f, 150f, 900f), 10f),
                         ("h3_05_yuksek", new Vector3(-900f, 420f, -300f), 60f), ("h3_06_uzak", new Vector3(2600f, 330f, 2600f), 45f), ("h3_07_gunes", new Vector3(300f, 60f, -200f), 80f) })
            {
                u.SetPositionAndRotation(yer + Vector3.up * Mathf.Max(0f, ManzaraUretici.Yukseklik(yer.x, yer.z) + 25f - yer.y), Quaternion.Euler(0f, yon, 0f));
                Camera.main.GetComponent<TakipKamerasi>().Yerles();
                yield return Bekle(2.5f);
                yield return Cek(ad);
            }
            int kalite = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(0);
            yield return SceneManager.LoadSceneAsync("Rota03", LoadSceneMode.Single);
            yield return Bekle(1f);
            yield return Cek("h3_08_dusuk_kalite");
            QualitySettings.SetQualityLevel(kalite);
        }

        /// <summary>Frame time of both scenes at 1920×1080 and what each part costs in Rota03.</summary>
        [UnityTest, Order(4)]
        public IEnumerator KareSuresi()
        {
            var satir = new System.Text.StringBuilder(SystemInfo.graphicsDeviceName + ", kalite " + QualitySettings.names[QualitySettings.GetQualityLevel()] + "\n");
            foreach (string s in new[] { "Rota02", "Rota03" })
            {
                yield return SceneManager.LoadSceneAsync(s, LoadSceneMode.Single);
                var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                Camera.main.targetTexture = rt;
                yield return Bekle(1.5f);
                IEnumerator Olc(string ad, float sure = 1.2f)
                {
                    for (int i = 0; i < 10; i++) yield return null;
                    var t = new System.Collections.Generic.List<float>();
                    float t0 = Time.realtimeSinceStartup, once = t0;
                    double gpu = 0, cpu = 0; int say = 0;
                    var ft = new FrameTiming[1];
                    while (once - t0 < sure)
                    {
                        yield return null;
                        float n = Time.realtimeSinceStartup; t.Add((n - once) * 1000f); once = n;
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { gpu += ft[0].gpuFrameTime; cpu += ft[0].cpuMainThreadFrameTime; say++; }
                    }
                    t.Sort();
                    satir.AppendLine($"{s} {ad}: ortanca {t[t.Count / 2]:F1} ms, %99 {t[(int)(t.Count * 0.99f)]:F1} ms, en uzun {t[t.Count - 1]:F1} ms, gpu {gpu / System.Math.Max(1, say):F1}, ana is parcacigi {cpu / System.Math.Max(1, say):F1}, bitki {Object.FindAnyObjectByType<BitkiOrtusu>()?.CizilenSayi}");
                }
                yield return Olc("tam", 4f);
                if (s == "Rota03")
                {
                    var bitki = Object.FindAnyObjectByType<BitkiOrtusu>();
                    var gunes = RenderSettings.sun;
                    var msaa = new RenderTexture(1920, 1080, 24); // one sample
                    bitki.enabled = false; yield return Olc("bitkisiz"); bitki.enabled = true;
                    gunes.shadows = LightShadows.None; yield return Olc("golgesiz"); gunes.shadows = LightShadows.Soft;
                    Camera.main.targetTexture = msaa; yield return Olc("msaa 1"); Camera.main.targetTexture = rt; msaa.Release();
                    var uzak = Object.FindAnyObjectByType<UzakArazi>().gameObject;
                    uzak.SetActive(false); yield return Olc("uzak arazisiz"); uzak.SetActive(true);
                    Camera.main.cullingMask = 0; yield return Olc("bos kamera"); Camera.main.cullingMask = -1;
                }
                Camera.main.targetTexture = null;
                rt.Release();
            }
            File.WriteAllText(Path.Combine(Klasor, "kare_suresi.txt"), satir.ToString());
        }
    }
}
