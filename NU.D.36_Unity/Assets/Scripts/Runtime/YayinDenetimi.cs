using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace NU36
{
    /// <summary>
    /// Lab 13 (Hafta 13): checks the released player itself, started with -nu36-yayin &lt;report.txt&gt;: the cover comes first
    /// with its version number, the credits open, each of the five chapters opens from the cover, runs and goes back with
    /// Esc → ANA MENÜ, and ÇIKIŞ closes the game. Pictures go next to the report. It writes no flight log and no progress, and
    /// puts the player's own answer about the log back. This is not somebody playing the game.
    /// </summary>
    public class YayinDenetimi : MonoBehaviour
    {
        const float BolumSuresi = 8f;
        string cikti;
        bool? izin;
        int hata;
        readonly StringBuilder b = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Baslat()
        {
            if (Application.isEditor) return;
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-nu36-yayin");
            if (i < 0 || i + 1 >= a.Length) return;
            BolumIzleyici.Kapali = true;
            Application.runInBackground = true;
            var go = new GameObject("Yayin Denetimi");
            DontDestroyOnLoad(go);
            var y = go.AddComponent<YayinDenetimi>();
            y.cikti = a[i + 1];
            y.StartCoroutine(y.Denetle());
        }

        void OnEnable() => Application.logMessageReceived += Kayit;
        void OnDisable() => Application.logMessageReceived -= Kayit;

        void Kayit(string yazi, string iz, LogType tur)
        {
            if (tur != LogType.Error && tur != LogType.Exception && tur != LogType.Assert) return;
            hata++;
            Yaz("HATA " + yazi);
        }

        void Yaz(string s)
        {
            b.AppendLine(s);
            File.WriteAllText(cikti, b.ToString(), new UTF8Encoding(true));
        }

        static IEnumerator Bekle(float s)
        {
            float son = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < son) yield return null;
        }

        IEnumerator Resim(string ad)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(cikti), ad + ".png"));
            yield return null;
            yield return null;
        }

        static IEnumerator Yuklensin(string sahne)
        {
            float son = Time.realtimeSinceStartup + 60f;
            while (SceneManager.GetActiveScene().name != sahne && Time.realtimeSinceStartup < son) yield return null;
            yield return null;
        }

        IEnumerator Denetle()
        {
            izin = OlayKaydi.Izin;
            string ilk = SceneManager.GetActiveScene().name;
            yield return Bekle(2f);
            var menu = FindAnyObjectByType<AnaMenu>();
            Yaz($"NU.D.36 {Application.version}, {DateTime.Now:yyyy-MM-dd HH:mm}, {Screen.width}×{Screen.height}, Unity {Application.unityVersion}");
            Yaz($"ilk sahne: {ilk}; kapak: {(menu != null ? "geldi" : "YOK")}; kapaktaki sürüm: {menu?.SurumYazisi}; kayıt sorusu: {(menu != null && menu.IzinSoruluyor ? "soruldu" : "sorulmadı (daha önce cevaplanmış)")}");
            if (menu == null) { Application.Quit(1); yield break; }
            if (menu.IzinSoruluyor) menu.Dugme("KayitHayir").onClick.Invoke();
            OlayKaydi.Izin = izin;   // the player's own answer (none = asked again next time)
            PlayerPrefs.Save();
            yield return Resim("yayin_kapak");
            menu.Dugme("Kunye").onClick.Invoke();
            yield return Bekle(0.3f);
            yield return Resim("yayin_kunye");
            Yaz($"künye: {(menu.Acik == AnaMenu.Panel.Kunye ? "açıldı" : "AÇILMADI")}, {Kunye.Hazirlar.Length} satır");
            menu.Dugme("Geri_Kunye").onClick.Invoke();

            foreach (Sefer.SeferBolumu bolum in Sefer.Bolumler)
            {
                menu = FindAnyObjectByType<AnaMenu>();
                if (menu.IzinSoruluyor) { menu.Dugme("KayitHayir").onClick.Invoke(); OlayKaydi.Izin = izin; }
                menu.PanelAc(AnaMenu.Panel.Sefer);
                if (!AnaMenu.SerbestUcus) menu.Dugme("SerbestUcus").onClick.Invoke();
                yield return Bekle(0.3f);
                if (bolum.No == 1) yield return Resim("yayin_sefer");
                menu.Dugme("Sefer_" + bolum.No).onClick.Invoke();
                yield return Yuklensin(bolum.Sahne);
                bool acildi = SceneManager.GetActiveScene().name == bolum.Sahne;
                yield return Bekle(1f);
                var ucus = FindAnyObjectByType<UcusKontrol>();
                Vector3 bas = ucus != null ? ucus.transform.position : Vector3.zero;
                float son = Time.realtimeSinceStartup + BolumSuresi, enUzun = 0f, neZaman = 0f;
                int kare = 0;
                while (Time.realtimeSinceStartup < son)
                {
                    yield return null;
                    kare++;
                    if (Time.unscaledDeltaTime > enUzun) { enUzun = Time.unscaledDeltaTime; neZaman = BolumSuresi - (son - Time.realtimeSinceStartup); }
                }
                float yol = ucus != null ? Vector3.Distance(bas, ucus.transform.position) : 0f;
                yield return Resim($"yayin_bolum{bolum.No}");

                // Esc as a key press; without keyboard focus the same call is made directly.
                string esc = "tuşla";
                if (Keyboard.current != null)
                {
                    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Escape));
                    yield return null;
                    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
                    yield return null;
                    yield return null;
                }
                DuraklatmaMenusu menusu = null;
                foreach (DuraklatmaMenusu m in FindObjectsByType<DuraklatmaMenusu>(FindObjectsInactive.Exclude))
                    if (m.Gorevde) menusu = m;
                if (!menusu.Acik) { esc = "koddan (pencere odakta değil)"; menusu.EscBasildi(); }
                bool durdu = Time.timeScale == 0f;
                yield return Bekle(0.3f);
                menusu.AnaMenuDugmesi.onClick.Invoke();
                yield return Yuklensin("AnaMenu");
                bool dondu = FindAnyObjectByType<AnaMenu>() != null;
                Yaz(string.Format(CultureInfo.InvariantCulture,
                    "Bölüm {0} ({1}): {2}; {3} kare / {4:F0} s, en uzun kare {5:F1} ms ({10:F1}. saniyede), uçak {6:F0} m gitti; Esc {7}: {8}; ANA MENÜ: {9}",
                    bolum.No, bolum.Sahne, acildi ? "açıldı" : "AÇILMADI", kare, BolumSuresi, enUzun * 1000f, yol, esc, durdu ? "durdu" : "DURMADI", dondu ? "kapağa döndü" : "DÖNMEDİ", neZaman));
            }
            OlayKaydi.Izin = izin;
            PlayerPrefs.Save();
            Yaz($"hata iletisi: {hata}");
            menu = FindAnyObjectByType<AnaMenu>();
            if (menu.IzinSoruluyor) { menu.Dugme("KayitHayir").onClick.Invoke(); OlayKaydi.Izin = izin; PlayerPrefs.Save(); }
            menu.PanelAc(AnaMenu.Panel.Ana);
            Yaz("ÇIKIŞ düğmesine basıldı");
            menu.Dugme("Cikis").onClick.Invoke();
            yield return Bekle(5f);
            Yaz("OYUN KAPANMADI");
        }
    }
}
