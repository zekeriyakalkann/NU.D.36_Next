using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NU36
{
    /// <summary>
    /// Lab 12 (Hafta 12): frame time of the most crowded moment of Bölüm 5, measured in the built game. Only runs when the
    /// player is started with <c>-nu36-olcum &lt;file&gt;</c>; a normal start never creates it. It loads Bölüm 5, waits until four
    /// ships are coming in and eight tanks are ashore (twelve end the level), then for <c>-nu36-sure</c> seconds the aircraft hangs behind the landing with the
    /// guns firing without a pause and a guided bomb every 1.5 s, while the guard fighters attack. Ships, fighters and the
    /// aircraft get so much health that the crowd stays. Options: <c>-nu36-havuzsuz</c> (no object pool, for comparison),
    /// <c>-nu36-profil &lt;file.raw&gt;</c> (Profiler recording, development build only: keep -nu36-sure short). Then it quits.
    /// <c>-nu36-sahne Rota03</c> (2026-12-27) measures another scene as it is, with a picture beside the file.
    /// <c>-nu36-kapat arazi,bitki</c> leaves parts of the picture out, to find what costs the time (see <see cref="Kapat"/>).
    /// </summary>
    public class KareOlcumu : MonoBehaviour
    {
        const string Sahne = "Bolum5_KartalGecidi";
        const float BombaAraligi = 1.5f;

        string cikti, profil;
        float sure = 30f;

        static string Arg(string ad)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, ad);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Baslat()
        {
            if (Application.isEditor) return;
            string dosya = Arg("-nu36-olcum");
            if (string.IsNullOrEmpty(dosya)) return;
            BolumIzleyici.Kapali = true;   // not a player's flight: no log, no progress
            Application.runInBackground = true;
            var go = new GameObject("Kare Olcumu");
            DontDestroyOnLoad(go);
            var k = go.AddComponent<KareOlcumu>();
            k.cikti = dosya;
            k.profil = Arg("-nu36-profil");
            if (float.TryParse(Arg("-nu36-sure"), NumberStyles.Float, CultureInfo.InvariantCulture, out float s)) k.sure = Mathf.Max(5f, s);
            string sahne = Arg("-nu36-sahne");
            if (!string.IsNullOrEmpty(sahne)) { k.StartCoroutine(k.OlcSahne(sahne)); return; }
            k.StartCoroutine(k.Olc(Array.IndexOf(Environment.GetCommandLineArgs(), "-nu36-havuzsuz") < 0));
        }

        /// <summary>Frame times of a scene that runs by itself (Hafta 2 and 3), low and high graphics.</summary>
        IEnumerator OlcSahne(string sahne)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, false);
            var s = new StringBuilder($"{sahne}, {SystemInfo.graphicsDeviceName}\n");
            bool tek = int.TryParse(Arg("-nu36-kalite"), out int secilen);
            for (int kalite = 0; kalite < 2; kalite++)
            {
                if (tek && kalite != secilen) continue;
                QualitySettings.SetQualityLevel(kalite, true);
                QualitySettings.vSyncCount = 0;
                yield return SceneManager.LoadSceneAsync(sahne);
                for (int k = 0; k < 3; k++) yield return null;   // the land is built in Start
                Kapat();
                float acilis = Time.realtimeSinceStartup;   // by the clock: the delta of the first frames still holds the loading
                for (int k = 0; k < 30 || Time.realtimeSinceStartup - acilis < 2f; k++) yield return null;
                var uzunlar = new StringBuilder();
                var ms = new System.Collections.Generic.List<float>();
                for (float t = 0f; t < sure; t += Time.unscaledDeltaTime) 
                {
                    yield return null;
                    ms.Add(Time.unscaledDeltaTime * 1000f);
                    if (Time.unscaledDeltaTime > 0.05f) uzunlar.Append(string.Format(CultureInfo.InvariantCulture, " {0:F0} ms at {1:F1} s;", Time.unscaledDeltaTime * 1000f, Time.realtimeSinceStartup - acilis));
                }
                ms.Sort();
                s.AppendLine(string.Format(CultureInfo.InvariantCulture, "quality {0} ({1}), {2}x{3}: median {4:F1} ms, 99% {5:F1} ms, longest {6:F1} ms, {7} frames",
                    kalite, QualitySettings.names[kalite], Screen.width, Screen.height, ms[ms.Count / 2], ms[(int)(ms.Count * 0.99f)], ms[ms.Count - 1], ms.Count));
                if (uzunlar.Length > 0) s.AppendLine("  over 50 ms (time since the scene opened):" + uzunlar);
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(cikti, null) + $"_{kalite}.png");
                yield return new WaitForSecondsRealtime(0.5f);
            }
            File.WriteAllText(cikti, s.ToString());
            Application.Quit();
        }

        /// <summary>Switches off what -nu36-kapat names: arazi, su, yapi (by shader), bitki, gok, golge, post, hud, kamera (all but the main one).</summary>
        static void Kapat()
        {
            string liste = Arg("-nu36-kapat");
            if (string.IsNullOrEmpty(liste)) return;
            Camera ana = Camera.main;
            foreach (string p in liste.Split(','))
                switch (p)
                {
                    case "bitki": foreach (BitkiOrtusu b in FindObjectsByType<BitkiOrtusu>(FindObjectsInactive.Exclude)) b.enabled = false; break;
                    case "gok": ana.clearFlags = CameraClearFlags.SolidColor; break;
                    case "golge": foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) l.shadows = LightShadows.None; break;
                    case "post": ana.GetUniversalAdditionalCameraData().renderPostProcessing = false; break;
                    case "hud": foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false; break;
                    case "kamera": foreach (Camera c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) if (c != ana) c.enabled = false; break;
                    default:
                        string ad = p == "arazi" ? "NU36/ManzaraArazi" : p == "su" ? "NU36/ManzaraSu" : "NU36/YapiYuzeyi";
                        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                            if (r.sharedMaterial != null && r.sharedMaterial.shader.name == ad) r.forceRenderingOff = true;
                        break;
                }
        }

        IEnumerator Olc(bool havuz)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, false);
            NesneHavuzu.Etkin = havuz;
            CikarmaFilosu.SonrakiTohum = 48213;   // the same landing every time, so runs can be compared
            yield return SceneManager.LoadSceneAsync(Sahne);
            yield return null;
            if (int.TryParse(Arg("-nu36-kalite"), out int kalite)) QualitySettings.SetQualityLevel(kalite, true);   // 0 = GRAFİK: DÜŞÜK

            for (int k = 0; k < 3; k++) yield return null;
            Kapat();

            var ucus = FindAnyObjectByType<UcusKontrol>();
            var gorev = FindAnyObjectByType<KartalGecidiGorevi>();
            CikarmaFilosu filo = gorev.Filo;
            var mk = ucus.GetComponent<Makineli>();
            var yuk = ucus.GetComponent<BombaYuku>();
            gorev.SahneYukle = _ => { };
            if (ucus.TryGetComponent(out InisAlgilayici a)) a.enabled = false;
            foreach (CarpismaAlgilayici c0 in ucus.GetComponentsInChildren<CarpismaAlgilayici>()) c0.enabled = false;   // may hang inside a rock
            ucus.GetComponent<Saglik>().BaslangicAyarla(1000000);
            foreach (DusmanUcagi u in gorev.Koruma.Ucaklar)
                if (u != null && u.TryGetComponent(out Saglik s)) s.BaslangicAyarla(1000000);

            // Until the beach is busy, three times as fast.
            Time.timeScale = 3f;
            float enGec = Time.realtimeSinceStartup + 200f;
            while (!(filo.TehditSayisi >= 4 && filo.KaradakiTank >= 8) && !gorev.Bitti && Time.realtimeSinceStartup < enGec)
            {
                Yerlestir(ucus, filo);
                yield return null;
            }
            Time.timeScale = 1f;
            mk.Tetik = true;
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)   // settles: first shots, time scale
            {
                Yerlestir(ucus, filo);
                yield return null;
            }

            var kareler = new float[60000];
            int n = 0, enCokNesne = 0, enCokTehdit = 0, gpuSayi = 0;
            double gpuToplam = 0, cop = 0, anaToplam = 0;
            NesneHavuzu.SayaclariSifirla();
            int gcOnce = GC.CollectionCount(0);
            var zaman = new FrameTiming[1];
            var uzunlar = new StringBuilder();
            float bomba = 0f, gecen = 0f;
            bool profilAcik = !string.IsNullOrEmpty(profil);
            if (profilAcik)
            {
                Profiler.logFile = profil;
                Profiler.enableBinaryLog = true;
                Profiler.enabled = true;
            }
            using (ProfilerRecorder copKaydi = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            using (ProfilerRecorder anaKayit = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread"))
            {
                while (gecen < sure && n < kareler.Length && !gorev.Bitti)
                {
                    Yerlestir(ucus, filo);
                    if (mk.Kalan < 50) mk.KalanAyarla(mk.Kapasite);
                    bomba -= Time.deltaTime;
                    if (bomba <= 0f)
                    {
                        bomba = BombaAraligi;
                        if (yuk.Kalan == 0) yuk.Ikmal();
                        yuk.Birak();
                    }
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    float dt = Time.unscaledDeltaTime;
                    kareler[n++] = dt * 1000f;
                    gecen += dt;
                    if (dt > 0.0166f && uzunlar.Length < 2000)
                        uzunlar.Append(string.Format(CultureInfo.InvariantCulture, " {0:F1} ms ({1:F2}. s, çöp toplama {2}, gelen gemi {3}, karada {4}, avcı {5})", dt * 1000f, gecen,
                            GC.CollectionCount(0) - gcOnce, filo.Gelen, filo.KaradakiTank, gorev.Koruma.Aktif));
                    if (copKaydi.Valid) cop += copKaydi.LastValue;
                    if (anaKayit.Valid) anaToplam += anaKayit.LastValue * 1e-6;
                    if (FrameTimingManager.GetLatestTimings(1, zaman) > 0 && zaman[0].gpuFrameTime > 0) { gpuToplam += zaman[0].gpuFrameTime; gpuSayi++; }
                    enCokNesne = Mathf.Max(enCokNesne, NesneHavuzu.Alinan - NesneHavuzu.Donen);
                    enCokTehdit = Mathf.Max(enCokTehdit, filo.TehditSayisi);
                }
            }
            if (profilAcik)
            {
                Profiler.enabled = false;
                Profiler.enableBinaryLog = false;
                Profiler.logFile = "";
            }
            int gc = GC.CollectionCount(0) - gcOnce;

            float toplam = 0f;
            for (int i = 0; i < n; i++) toplam += kareler[i];
            Array.Sort(kareler, 0, n);
            int ustunde = 0, otuz = 0;
            for (int i = 0; i < n; i++)
            {
                if (kareler[i] > 16.6f) ustunde++;
                if (kareler[i] > 33.3f) otuz++;
            }
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder();
            b.AppendLine(string.Format(c, "Bölüm 5, en kalabalık an ({0}, {1}, {2}×{3}, kalite {4}, {5})", Debug.isDebugBuild ? "geliştirici derlemesi" : "normal derleme",
                havuz ? "havuz AÇIK" : "havuz KAPALI", Screen.width, Screen.height, QualitySettings.names[QualitySettings.GetQualityLevel()], SystemInfo.graphicsDeviceType));
            b.AppendLine($"işlemci: {SystemInfo.processorType}; ekran kartı: {SystemInfo.graphicsDeviceName}");
            b.AppendLine(string.Format(c, "süre {0:F1} s, kare {1}, ortalama {2:F2} ms, %50 {3:F2}, %95 {4:F2}, %99 {5:F2}, en uzun {6:F2} ms", gecen, n, toplam / Mathf.Max(1, n),
                Yuzdelik(kareler, n, 0.5f), Yuzdelik(kareler, n, 0.95f), Yuzdelik(kareler, n, 0.99f), n > 0 ? kareler[n - 1] : 0f));
            b.AppendLine(string.Format(c, "16,6 ms üstündeki kareler: {0} (%{1:F2}); 33,3 ms üstünde: {2}", ustunde, 100f * ustunde / Mathf.Max(1, n), otuz));
            if (uzunlar.Length > 0) b.AppendLine("uzun kareler:" + uzunlar);
            b.AppendLine(string.Format(c, "ana iş parçacığı ort. {0:F2} ms; ekran kartı ort. {1}", anaToplam / Math.Max(1, n), gpuSayi > 0 ? (gpuToplam / gpuSayi).ToString("F2", c) + " ms" : "ölçülemedi"));
            b.AppendLine(string.Format(c, "çöp {0:F0} bayt/kare, çöp toplama {1} kez", cop / Math.Max(1, n), gc));
            b.AppendLine($"havuz: {NesneHavuzu.Alinan} kez alındı, {NesneHavuzu.Yaratilan} yeni yaratıldı; aynı anda en çok {enCokNesne} nesne");
            b.AppendLine($"sahne: gelen gemi {filo.Gelen}, aynı anda kıyıya gelen {enCokTehdit}, karada tank {filo.KaradakiTank}, avcı {gorev.Koruma.Aktif}, durum {gorev.Simdiki}");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(cikti)));
            File.WriteAllText(cikti, b.ToString());
            Debug.Log("[KareOlcumu]\n" + b);
            Application.Quit();
        }

        static float Yuzdelik(float[] sirali, int n, float p) => n == 0 ? 0f : sirali[Mathf.Clamp(Mathf.CeilToInt(p * n) - 1, 0, n - 1)];

        /// <summary>450 m behind the ship nearest to the beach, 120 m over the sea, nose on it; ships do not sink.</summary>
        static void Yerlestir(UcusKontrol ucus, CikarmaFilosu filo)
        {
            CikarmaGemisi hedef = null;
            foreach (CikarmaGemisi g in filo.Gemiler)
            {
                if (g == null) continue;
                if (g.TryGetComponent(out Saglik s) && s.BaslangicCani < 1000000) s.BaslangicAyarla(1000000);
                if (g.Tehdit && (hedef == null || g.KalanMesafe < hedef.KalanMesafe)) hedef = g;
            }
            Vector3 bak = hedef != null ? hedef.transform.position + Vector3.up * 2.5f : KartalGecidiHaritasi.KoyMerkezi;
            Vector3 konum = bak - KartalGecidiHaritasi.KiyiyaDogru * 450f + Vector3.up * 120f;
            ucus.transform.SetPositionAndRotation(konum, Quaternion.LookRotation(bak - konum));
            ucus.HizAyarla(0f);
            ucus.Yunuslama = ucus.Yatis = ucus.Sapma = 0f;
        }
    }
}
