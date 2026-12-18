using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Presentation note (user request 2026-12-18): a week opened from TÜM HAFTALAR carries its "Sunumda göster" steps into
    /// the scene; F1 shows or hides them in a small plate on the right. A hint "F1 · sunum notu" stays for a few seconds
    /// after the scene loads. Nothing is shown in the menu, or when the scene was opened another way (GÖREVE BAŞLA, SEFER).
    /// Created once by the main menu and kept across scenes, like the persistent pause menu.
    /// </summary>
    public class SunumNotu : MonoBehaviour
    {
        const float IpucuSuresi = 6f;

        public static SunumNotu Kalici { get; private set; }
        public static string Baslik { get; private set; }
        public static string Adimlar { get; private set; }
        public static bool Var => !string.IsNullOrEmpty(Adimlar);

        [SerializeField] InputAction tus = new InputAction("SunumNotu", InputActionType.Button, "<Keyboard>/f1");
        string menuSahnesi = "AnaMenu";
        GameObject panel, ipucu;
        Text baslikYazi, adimYazi;
        float ipucuKalan;   // seconds of the hint left, counted in steady frames (a scene that builds itself on its first frames does not use it up)

        public bool Acik => panel != null && panel.activeSelf;
        public bool IpucuGorunur => ipucu != null && ipucu.activeSelf;
        public string PanelYazisi => adimYazi != null ? adimYazi.text : "";

        public static void Ayarla(string baslik, string adimlar)
        {
            Baslik = baslik;
            Adimlar = adimlar;
        }

        public static void Temizle()
        {
            Baslik = Adimlar = null;
            if (Kalici != null && Kalici.panel != null) Kalici.panel.SetActive(false);
        }

        /// <summary>"a\nb" → "1. a\n2. b".</summary>
        public static string Numarali(string adimlar) =>
            string.IsNullOrEmpty(adimlar) ? "" : string.Join("\n", adimlar.Split('\n').Select((s, i) => $"{i + 1}. {s}"));

        public static SunumNotu KaliciOlustur(string menuSahnesi)
        {
            if (Kalici != null) return Kalici;
            var go = new GameObject("Sunum Notu (kalici)");
            var n = go.AddComponent<SunumNotu>();
            n.menuSahnesi = menuSahnesi;
            DontDestroyOnLoad(go);
            Kalici = n;
            return n;
        }

        void Awake() => Kur();

        void OnEnable()
        {
            tus.Enable();
            SceneManager.sceneLoaded += Yuklendi;
        }

        void OnDisable()
        {
            tus.Disable();
            SceneManager.sceneLoaded -= Yuklendi;
        }

        void OnDestroy()
        {
            if (Kalici == this) Kalici = null;
        }

        bool Sahnede => Var && SceneManager.GetActiveScene().name != menuSahnesi;

        void Yuklendi(Scene s, LoadSceneMode mod)
        {
            panel.SetActive(false);
            ipucuKalan = s.name != menuSahnesi && Var ? IpucuSuresi : 0f;
        }

        void Update()
        {
            if (tus.WasPressedThisFrame() && Sahnede) Degistir();
            if (!Sahnede && panel.activeSelf) panel.SetActive(false);
            ipucuKalan -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            ipucu.SetActive(Sahnede && !panel.activeSelf && ipucuKalan > 0f);
        }

        /// <summary>F1: shows or hides the steps of the week.</summary>
        public void Degistir()
        {
            baslikYazi.text = MenuArayuzu.Buyuk(Baslik);
            adimYazi.text = Numarali(Adimlar);
            panel.SetActive(!panel.activeSelf);
        }

        void Kur()
        {
            Canvas tuval = MenuArayuzu.Tuval(transform, "Sunum Tuvali", 90);   // above the HUD, under the pause menu (100)
            Destroy(tuval.GetComponent<GraphicRaycaster>());                    // shows only, never takes a click
            var kok = (RectTransform)tuval.transform;

            RectTransform p = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Not", kok), 1f, -450f, 340f, new Vector2(560f, 330f));
            MenuArayuzu.Renk(p, new Color(0.03f, 0.025f, 0.02f, 0.82f));
            var kenar = p.gameObject.AddComponent<Outline>();
            kenar.effectColor = new Color(0.74f, 0.55f, 0.25f, 0.85f);
            kenar.effectDistance = new Vector2(3f, -3f);
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Ust", p), 0.5f, 0f, 24f, new Vector2(510f, 26f)),
                "SUNUMDA GÖSTER  ·  F1 kapatır", 19, TextAnchor.MiddleLeft, MenuArayuzu.Soluk, false);
            baslikYazi = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Baslik", p), 0.5f, 0f, 58f, new Vector2(510f, 36f)),
                "", 26, TextAnchor.MiddleLeft, MenuArayuzu.Krem);
            adimYazi = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Adimlar", p), 0.5f, 0f, 196f, new Vector2(510f, 230f)),
                "", 23, TextAnchor.UpperLeft, MenuArayuzu.Krem, false);
            adimYazi.horizontalOverflow = HorizontalWrapMode.Wrap;
            adimYazi.verticalOverflow = VerticalWrapMode.Truncate;
            adimYazi.resizeTextForBestFit = true;
            adimYazi.resizeTextMinSize = 16;
            adimYazi.resizeTextMaxSize = 23;
            adimYazi.lineSpacing = 1.15f;
            panel = p.gameObject;
            panel.SetActive(false);

            RectTransform i = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Ipucu", kok), 1f, -300f, 340f, new Vector2(220f, 44f));
            MenuArayuzu.Renk(i, new Color(0.03f, 0.025f, 0.02f, 0.75f));
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Yazi", i), 0.5f, 0f, 22f, new Vector2(210f, 40f)),
                "F1 · sunum notu", 22, TextAnchor.MiddleCenter, MenuArayuzu.Krem);
            ipucu = i.gameObject;
            ipucu.SetActive(false);
        }
    }
}
