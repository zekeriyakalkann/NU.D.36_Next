using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Pause menu: Esc stops the game (Time.timeScale 0, audio paused) and shows DEVAM, YENİDEN BAŞLA, ANA MENÜ and ÇIKIŞ;
    /// Esc again or DEVAM resumes. Lab 11: AYARLAR opens the settings page (<see cref="OyunAyarlari.Liste"/>); GERİ or Esc
    /// goes back to the pause menu. The UI is built in code on first use from the Lab 4 button sheet.
    /// Two ways to exist:
    ///   in a scene (Rota07)  — the scene's own pause menu;
    ///   persistent           — created once by the main menu (DontDestroyOnLoad), so the older lab scenes, which have
    ///                          no pause menu of their own, can be paused and left too. It stays idle in the menu scene
    ///                          and while a scene's own pause menu exists.
    /// Loading any scene resumes the game, so a restart never starts frozen.
    /// </summary>
    public class DuraklatmaMenusu : MonoBehaviour
    {
        [SerializeField] Texture dugmeSeti;
        [SerializeField] string anaMenuSahnesi = "AnaMenu";
        [SerializeField] InputAction tus = new InputAction("Duraklat", InputActionType.Button, "<Keyboard>/escape");

        /// <summary>The persistent instance made by the main menu (null until the menu ran).</summary>
        public static DuraklatmaMenusu Kalici { get; private set; }
        /// <summary>True while any pause menu is open.</summary>
        public static bool Duraklatildi { get; private set; }

        static int sahneMenusuSayisi;

        /// <summary>Loads a scene by name; replaceable by tests.</summary>
        public Action<string> SahneYukle = ad => SceneManager.LoadScene(ad);
        /// <summary>Quits; replaceable by tests.</summary>
        public Action Cikis = MenuArayuzu.UygulamadanCik;

        bool kalici;
        float oncekiOlcek = 1f;
        Canvas tuval;
        MenuDugmesi devam, yeniden, ayarlar, anaMenu, cikis, geri;
        GameObject anaSayfa, ayarSayfasi;
        Text baslik, ipucu;
        readonly System.Collections.Generic.Dictionary<string, MenuDugmesi> ayarDugmeleri = new System.Collections.Generic.Dictionary<string, MenuDugmesi>();

        public bool Acik { get; private set; }
        public bool KaliciMi => kalici;
        public string AnaMenuSahnesi => anaMenuSahnesi;
        public Texture DugmeSeti => dugmeSeti;
        public MenuDugmesi DevamDugmesi => devam;
        public MenuDugmesi YenidenDugmesi => yeniden;
        public MenuDugmesi AyarlarDugmesi => ayarlar;
        public MenuDugmesi GeriDugmesi => geri;
        /// <summary>True while the settings page of the open pause menu is shown.</summary>
        public bool AyarlarAcik => Acik && ayarSayfasi != null && ayarSayfasi.activeSelf;
        /// <summary>Settings button by its name in <see cref="OyunAyarlari.Liste"/>; for tests.</summary>
        public MenuDugmesi AyarDugmesi(string ad) => ayarDugmeleri.TryGetValue(ad, out MenuDugmesi d) ? d : null;
        public MenuDugmesi AnaMenuDugmesi => anaMenu;
        public MenuDugmesi CikisDugmesi => cikis;

        /// <summary>True when Esc should act here: a scene menu always, the persistent one only outside the menu scene
        /// and when the active scene has no pause menu of its own.</summary>
        public bool Gorevde => !kalici || (sahneMenusuSayisi == 0 && SceneManager.GetActiveScene().name != anaMenuSahnesi);

        public static DuraklatmaMenusu KaliciOlustur(Texture dugmeSeti, string anaMenuSahnesi)
        {
            if (Kalici != null)
                return Kalici;
            var go = new GameObject("Duraklatma Menusu (kalici)");
            go.SetActive(false);   // so OnEnable sees kalici = true
            var m = go.AddComponent<DuraklatmaMenusu>();
            m.kalici = true;
            m.dugmeSeti = dugmeSeti;
            m.anaMenuSahnesi = anaMenuSahnesi;
            DontDestroyOnLoad(go);
            Kalici = m;
            go.SetActive(true);
            return m;
        }

        void OnEnable()
        {
            tus.Enable();
            if (!kalici) sahneMenusuSayisi++;
            SceneManager.sceneLoaded += Yuklendi;
        }

        void OnDisable()
        {
            tus.Disable();
            if (!kalici) sahneMenusuSayisi--;
            SceneManager.sceneLoaded -= Yuklendi;
            if (Acik) Devam();
        }

        void OnDestroy()
        {
            if (Kalici == this) Kalici = null;
        }

        void Yuklendi(Scene s, LoadSceneMode mod)
        {
            if (Acik) Devam();
        }

        void Update()
        {
            if (tus.WasPressedThisFrame() && Gorevde)
                EscBasildi();
        }

        /// <summary>Esc: settings page → pause menu → game; from the game it pauses.</summary>
        public void EscBasildi()
        {
            if (AyarlarAcik) SayfaAc(false);
            else if (Acik) Devam();
            else Ac();
        }

        /// <summary>Shows the settings page or the pause menu's own buttons.</summary>
        void SayfaAc(bool ayarSayfa)
        {
            bool geriDonus = !ayarSayfa && ayarSayfasi.activeSelf;
            anaSayfa.SetActive(!ayarSayfa);
            ayarSayfasi.SetActive(ayarSayfa);
            baslik.text = ayarSayfa ? "AYARLAR" : "DURAKLATILDI";
            ipucu.text = ayarSayfa ? "Esc: geri" : "Esc: devam";
            AyarYazilariniYenile();
            MenuArayuzu.Sec(ayarSayfa ? ayarDugmeleri[OyunAyarlari.Liste[0].Ad] : geriDonus ? ayarlar : devam);
        }

        void AyarYazilariniYenile()
        {
            foreach (OyunAyarlari.Ayar a in OyunAyarlari.Liste)
                ayarDugmeleri[a.Ad].Yazi = a.Yazi();
        }

        public void Ac()
        {
            if (Acik) return;
            Kur();
            oncekiOlcek = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Acik = Duraklatildi = true;
            tuval.gameObject.SetActive(true);
            anaMenu.interactable = MenuArayuzu.SahneVar(anaMenuSahnesi) && SceneManager.GetActiveScene().name != anaMenuSahnesi;
            SayfaAc(false);
            MenuArayuzu.Sec(devam);   // also when it was left from the settings page
        }

        public void Devam()
        {
            if (!Acik) return;
            Time.timeScale = oncekiOlcek;
            AudioListener.pause = false;
            Acik = Duraklatildi = false;
            if (tuval != null) tuval.gameObject.SetActive(false);
        }

        public void YenidenBaslat()
        {
            Devam();
            SahneYukle(SceneManager.GetActiveScene().name);
        }

        public void AnaMenuyeDon()
        {
            Devam();
            SahneYukle(anaMenuSahnesi);
        }

        void Kur()
        {
            if (tuval != null) return;
            MenuArayuzu.OlaySisteminiHazirla(transform);
            tuval = MenuArayuzu.Tuval(transform, "Duraklatma Tuvali", 100);
            var kok = (RectTransform)tuval.transform;
            RectTransform perde = MenuArayuzu.Rt("Perde", kok);
            MenuArayuzu.Doldur(perde);
            MenuArayuzu.Renk(perde, new Color(0.01f, 0.012f, 0.02f, 0.72f)).raycastTarget = true;   // blocks clicks to the game UI

            RectTransform levha = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Levha", kok), 0.5f, 0f, 540f, new Vector2(560f, 760f));
            MenuArayuzu.Renk(levha, new Color(0.07f, 0.06f, 0.05f, 0.92f));
            var cizgi = levha.gameObject.AddComponent<Outline>();
            cizgi.effectColor = new Color(0.74f, 0.55f, 0.25f, 0.9f);
            cizgi.effectDistance = new Vector2(3f, -3f);

            baslik = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Baslik", kok), 0.5f, 0f, 240f, new Vector2(540f, 90f)),
                "DURAKLATILDI", 60, TextAnchor.MiddleCenter, MenuArayuzu.Krem);
            baslik.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
            RectTransform ana = MenuArayuzu.Rt("Ana Sayfa", kok), ayar = MenuArayuzu.Rt("Ayarlar Sayfasi", kok);
            MenuArayuzu.Doldur(ana);
            MenuArayuzu.Doldur(ayar);
            anaSayfa = ana.gameObject;
            ayarSayfasi = ayar.gameObject;
            var boyut = new Vector2(372f, 104f);
            devam = MenuArayuzu.Dugme(ana, "Devam", "DEVAM", dugmeSeti, 0.5f, 0f, 350f, boyut, Devam);
            yeniden = MenuArayuzu.Dugme(ana, "Yeniden", "YENİDEN BAŞLA", dugmeSeti, 0.5f, 0f, 460f, boyut, YenidenBaslat);
            ayarlar = MenuArayuzu.Dugme(ana, "Ayarlar", "AYARLAR", dugmeSeti, 0.5f, 0f, 570f, boyut, () => SayfaAc(true));
            anaMenu = MenuArayuzu.Dugme(ana, "AnaMenu", "ANA MENÜ", dugmeSeti, 0.5f, 0f, 680f, boyut, AnaMenuyeDon);
            cikis = MenuArayuzu.Dugme(ana, "Cikis", "ÇIKIŞ", dugmeSeti, 0.5f, 0f, 790f, boyut, () => Cikis());
            for (int i = 0; i < OyunAyarlari.Liste.Length; i++)
            {
                OyunAyarlari.Ayar a = OyunAyarlari.Liste[i];
                ayarDugmeleri[a.Ad] = MenuArayuzu.Dugme(ayar, a.Ad, a.Yazi(), dugmeSeti, 0.5f, 0f, 325f + i * 83f, new Vector2(440f, 80f),
                    () => { a.Degistir(); AyarYazilariniYenile(); }, 28);
            }
            geri = MenuArayuzu.Dugme(ayar, "Geri", "GERİ", dugmeSeti, 0.5f, 0f, 830f, new Vector2(300f, 84f), () => SayfaAc(false), 30);
            ayarSayfasi.SetActive(false);
            ipucu = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Ipucu", kok), 0.5f, 0f, 896f, new Vector2(540f, 40f)),
                "Esc: devam", 24, TextAnchor.MiddleCenter, MenuArayuzu.Soluk, false);
            tuval.gameObject.SetActive(false);
        }
    }
}
