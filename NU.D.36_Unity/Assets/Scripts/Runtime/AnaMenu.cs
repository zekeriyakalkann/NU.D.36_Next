using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Main menu (scene AnaMenu). Built in code at start from the Lab 4 Blender art (menu-arkaplan.png background,
    /// dugme-seti.png buttons) in the background's dark left third. Panels:
    ///   Ana        — GÖREVE BAŞLA (the latest mission), TÜM HAFTALAR, SEÇENEKLER, KONTROLLER, ÇIKIŞ;
    ///   Bolumler   — TÜM HAFTALAR: every week's scene in a list with a detail card (preview, description) that follows the
    ///                highlighted week (a scene that is not in the build is shown disabled); coming back to the menu from a
    ///                week reopens this list on that week;
    ///   Secenekler — graphics quality, full screen, volume (<see cref="OyunAyarlari"/>);
    ///   Kontroller — the key table.
    /// Esc (or gamepad B / east) goes back from a sub-panel. The menu also creates the persistent pause menu, so the older
    /// lab scenes started from here can be paused and left with Esc as well.
    /// </summary>
    public class AnaMenu : MonoBehaviour
    {
        [Serializable]
        public struct Bolum
        {
            public string ad;
            public string sahne;
            [TextArea(2, 5)] public string aciklama;
            public Texture onizleme;
            public Bolum(string ad, string sahne, string aciklama = "")
            {
                this.ad = ad; this.sahne = sahne; this.aciklama = aciklama; onizleme = null;
            }
        }

        /// <summary>Every week of the course that has a playable scene, in order (the TÜM HAFTALAR list; D-139).
        /// Previews are assigned in the scene by NU36.Editor.HaftalarMenu.</summary>
        public static Bolum[] TumHaftalar() => new[]
        {
            new Bolum("Hafta 2 · Rota 02", "Rota02",
                "Vektörler ve yönelim. Uçak balona kendi kendine uçar, dönüşte kanat yatırır; uçaksavarın radarı uçağı görüş " +
                "konisinde arar (sonuç Console'da).\nKontrol yok: izleme sahnesi."),
            new Bolum("Hafta 3 · Rota 03", "Rota03",
                "Pilot koltuğu. Uçağı klavyeyle uç: W / S burun, A / D yatış, Q / E dümen, ↑ / ↓ gaz. Takip kamerası gaza göre " +
                "açılır; sağlık ve can yazısı.\nSerbest uçuş, görev yok."),
            new Bolum("Hafta 4 · Keşif (HUD)", "Rota04Hud",
                "Keşif turu. Süre bitmeden üç keşif hedefinin üstünden geç, puanı topla, üsse dön ve in. Çakılırsan ya da " +
                "süre dolarsa görev başarısız. Göstergeler HUD'da."),
            new Bolum("Hafta 5 · Sınır Hattı", "Rota05",
                "Bölüm 2. Uçaksavarlar ve ses dedektörü sınırı koruyor: tepelerin arkasına saklan. Dört mühimmat mevziini " +
                "bırakma penceresinde (45–70° dalış, 120–260 m) bombayla vur; üste ikmal al."),
            new Bolum("Hafta 6 · Gri Kutu", "Bolum3_GriKutu",
                "Bölüm 3'ün kâğıt haritası (1 kare = 200 m) gri kutu olarak: pist, nehir, köprü, ışıldak ve top yerleri. " +
                "Kronometre köprüye varışı ve piste dönüşü ölçer; R yeniden başlatır."),
            new Bolum("Hafta 7 · Gece Görevi", "Rota07",
                "Bölüm 3 gece. Işıldaklardan ve iz mermilerinden kaçarak nehirdeki köprüyü bombala, şafaktan önce üsse dön " +
                "ve in. Yardımlar: K kolay uçuş, T / O hedefleme, M GPS."),
            new Bolum("Hafta 8 · Kurşun Dağları", "Bolum4_KursunDaglari",
                "Bölüm 4. Dağlardaki treni koru: tankları, uçaksavarları ve düşman uçaklarını makineli (Ctrl / sol tık) ve " +
                "bombayla sustur. Tren güvenli bölgeye varınca üsse dön."),
            new Bolum("Hafta 9 · Kartal Geçidi", "Bolum5_KartalGecidi",
                "Bölüm 5. Geçitten koya uç ve tank çıkaran 12 çıkarma gemisini durdur; koruma uçakları sana saldırır. " +
                "Karaya 12 tank çıkarsa kıyı düşer."),
        };

        public enum Panel { Ana, Bolumler, Secenekler, Kontroller }

        public static readonly string[] KontrolSatirlari =
        {
            "W / S\tBurun aşağı / yukarı",
            "A / D\tYatış (sola / sağa)",
            "Q / E\tDümen (yerde teker yönü)",
            "↑ / ↓\tGaz aç / kıs (rölantide yerde fren)",
            "F (B)\tFren: havada hava freni, yerde teker",
            "K\tKolay uçuş aç / kapa",
            "Ctrl / Sol tık\tMakineli (Bölüm 4)",
            "Space\tBomba (kilitliyken güdümlü)",
            "T / O\tHedef değiştir / atış yardımı",
            "M\tGPS haritası",
            "L\tİniş feneri aç / kapa",
            "Esc\tDuraklat / menü",
            "R\tGörev bitince yeniden başla",
        };

        [SerializeField] Texture arkaplan;
        [SerializeField] Texture dugmeSeti;
        [SerializeField] string baslik = "NU.D.36";
        [SerializeField] string altBaslik = "Bölüm 5 · Kartal Geçidi";
        [SerializeField] string gorevSahnesi = "Bolum5_KartalGecidi";
        [SerializeField] Bolum[] bolumler = TumHaftalar();
        [SerializeField] InputAction geriTusu = new InputAction("Geri", InputActionType.Button, "<Keyboard>/escape");

        /// <summary>Loads a scene by name; replaceable by tests.</summary>
        public Action<string> SahneYukle = ad => SceneManager.LoadScene(ad);
        /// <summary>Quits; replaceable by tests.</summary>
        public Action Cikis = MenuArayuzu.UygulamadanCik;

        readonly Dictionary<Panel, RectTransform> paneller = new Dictionary<Panel, RectTransform>();
        readonly Dictionary<Panel, Selectable> ilkSecim = new Dictionary<Panel, Selectable>();
        readonly Dictionary<string, MenuDugmesi> dugmeler = new Dictionary<string, MenuDugmesi>();
        MenuDugmesi kaliteDugmesi, ekranDugmesi, sesDugmesi;
        Text kartBaslik, kartSahne, kartAciklama, kartResimYok;
        RawImage kartResim;

        /// <summary>Scene of the week last opened from TÜM HAFTALAR: coming back to the menu reopens that list with the
        /// week selected (cleared once used, and by GÖREVE BAŞLA).</summary>
        static string donusSahnesi;

        public Panel Acik { get; private set; }
        /// <summary>Index of the week shown on the detail card (-1 before the list was opened).</summary>
        public int SeciliHafta { get; private set; } = -1;
        public string KartBasligi => kartBaslik != null ? kartBaslik.text : "";
        public string KartAciklamasi => kartAciklama != null ? kartAciklama.text : "";
        public Texture KartResmi => kartResim != null && kartResim.enabled ? kartResim.texture : null;

        /// <summary>Forgets the week to return to; for tests.</summary>
        public static void DonusuUnut() => donusSahnesi = null;
        public string GorevSahnesi => gorevSahnesi;
        public IReadOnlyList<Bolum> Bolumler => bolumler;
        public Texture DugmeSeti => dugmeSeti;
        public Texture Arkaplan => arkaplan;

        /// <summary>Button by its object name (e.g. "Basla", "Bolum_Rota07", "Geri_Secenekler"); for tests.</summary>
        public MenuDugmesi Dugme(string ad) => dugmeler.TryGetValue(ad, out MenuDugmesi d) ? d : null;

        void Awake()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            OyunAyarlari.Uygula();
            Kur();
            int donus = HaftaSirasi(donusSahnesi);
            donusSahnesi = null;
            PanelAc(donus >= 0 ? Panel.Bolumler : Panel.Ana);
            if (donus >= 0)
            {
                MenuArayuzu.Sec(Dugme("Bolum_" + bolumler[donus].sahne));
                HaftaGoster(donus);
            }
        }

        int HaftaSirasi(string sahne)
        {
            for (int i = 0; sahne != null && i < bolumler.Length; i++)
                if (bolumler[i].sahne == sahne) return i;
            return -1;
        }

        void Start()
        {
            if (DuraklatmaMenusu.Kalici == null)
                DuraklatmaMenusu.KaliciOlustur(dugmeSeti, SceneManager.GetActiveScene().name);
        }

        void OnEnable() => geriTusu.Enable();
        void OnDisable() => geriTusu.Disable();

        void Update()
        {
            if (geriTusu.WasPressedThisFrame() && Acik != Panel.Ana)
                PanelAc(Panel.Ana);
        }

        // ------------------------------------------------------------------ actions

        public void GoreveBasla()
        {
            donusSahnesi = null;
            SahneYukle(gorevSahnesi);
        }

        public void BolumAc(string sahne)
        {
            if (!MenuArayuzu.SahneVar(sahne))
                return;
            donusSahnesi = sahne;
            SahneYukle(sahne);
        }

        public void PanelAc(Panel p)
        {
            Acik = p;
            foreach (KeyValuePair<Panel, RectTransform> kv in paneller)
                kv.Value.gameObject.SetActive(kv.Key == p);
            if (p == Panel.Secenekler)
                SecenekYazilariniYenile();
            if (p == Panel.Bolumler && bolumler.Length > 0)
                HaftaGoster(0);
            if (ilkSecim.TryGetValue(p, out Selectable s))
                MenuArayuzu.Sec(s);
        }

        /// <summary>Shows week <paramref name="i"/> on the detail card (title, scene, description, preview).</summary>
        public void HaftaGoster(int i)
        {
            if (i < 0 || i >= bolumler.Length || kartBaslik == null)
                return;
            SeciliHafta = i;
            Bolum b = bolumler[i];
            bool var = MenuArayuzu.SahneVar(b.sahne);
            kartBaslik.text = MenuArayuzu.Buyuk(b.ad);
            kartSahne.text = var ? $"Sahne: {b.sahne}   ·   {i + 1} / {bolumler.Length}" : $"Sahne: {b.sahne}   ·   build'de yok";
            kartAciklama.text = string.IsNullOrEmpty(b.aciklama) ? "" : b.aciklama;
            kartResim.texture = b.onizleme;
            kartResim.enabled = b.onizleme != null;
            kartResimYok.enabled = b.onizleme == null;
        }

        public void KaliteDegistir()
        {
            OyunAyarlari.Kalite = OyunAyarlari.SonrakiKalite(OyunAyarlari.Kalite, QualitySettings.names.Length);
            OyunAyarlari.Kaydet();
            SecenekYazilariniYenile();
        }

        public void EkranDegistir()
        {
            OyunAyarlari.TamEkran = !OyunAyarlari.TamEkran;
            OyunAyarlari.Kaydet();
            SecenekYazilariniYenile();
        }

        public void SesDegistir()
        {
            OyunAyarlari.Ses = OyunAyarlari.SonrakiSes(OyunAyarlari.Ses);
            OyunAyarlari.Kaydet();
            SecenekYazilariniYenile();
        }

        void SecenekYazilariniYenile()
        {
            if (kaliteDugmesi != null) kaliteDugmesi.Yazi = OyunAyarlari.KaliteYazisi;
            if (ekranDugmesi != null) ekranDugmesi.Yazi = OyunAyarlari.EkranYazisi;
            if (sesDugmesi != null) sesDugmesi.Yazi = OyunAyarlari.SesYazisi;
        }

        // ------------------------------------------------------------------ layout

        const float SutunX = 330f;   // centre of the button column, from the left edge (the dark third of the background)

        void Kur()
        {
            MenuArayuzu.OlaySisteminiHazirla(transform);
            Canvas tuval = MenuArayuzu.Tuval(transform, "Menu Tuvali", 50);
            var kok = (RectTransform)tuval.transform;

            // Background: covers the screen at any aspect (16:9 image, envelope).
            RectTransform zemin = MenuArayuzu.Rt("Arkaplan", kok);
            MenuArayuzu.Doldur(zemin);
            MenuArayuzu.Renk(zemin, new Color(0.05f, 0.045f, 0.04f, 1f));
            RectTransform resim = MenuArayuzu.Rt("Resim", zemin);
            var ri = resim.gameObject.AddComponent<RawImage>();
            ri.texture = arkaplan;
            ri.raycastTarget = false;
            ri.enabled = arkaplan != null;
            var oran = resim.gameObject.AddComponent<AspectRatioFitter>();
            oran.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            oran.aspectRatio = 16f / 9f;

            RectTransform ana = YeniPanel(kok, Panel.Ana, baslik, 150f, 96);
            Text alt = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("AltBaslik", ana), 0f, SutunX, 236f, new Vector2(620f, 50f)),
                altBaslik, 34, TextAnchor.MiddleCenter, MenuArayuzu.Krem, false);
            alt.fontStyle = FontStyle.Italic;
            var boyut = new Vector2(372f, 116f);
            Ekle(ana, Panel.Ana, "Basla", "GÖREVE BAŞLA", 350f, boyut, GoreveBasla);
            Ekle(ana, Panel.Ana, "Bolumler", "TÜM HAFTALAR", 476f, boyut, () => PanelAc(Panel.Bolumler));
            Ekle(ana, Panel.Ana, "Secenekler", "SEÇENEKLER", 602f, boyut, () => PanelAc(Panel.Secenekler));
            Ekle(ana, Panel.Ana, "Kontroller", "KONTROLLER", 728f, boyut, () => PanelAc(Panel.Kontroller));
            Ekle(ana, Panel.Ana, "Cikis", "ÇIKIŞ", 854f, boyut, () => Cikis());
            MenuDugmesi basla = Dugme("Basla");
            if (basla != null) basla.interactable = MenuArayuzu.SahneVar(gorevSahnesi);
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Ipucu", ana), 0f, SutunX, 1030f, new Vector2(620f, 30f)),
                "Fare ya da ↑ / ↓ + Enter", 22, TextAnchor.MiddleCenter, MenuArayuzu.Soluk, false);

            // All weeks (D-139): the list in the column (step shrinks with the count so GERİ stays on screen), a detail card
            // on the right that follows the highlighted / selected week. Click or Enter plays the week.
            RectTransform bp = YeniPanel(kok, Panel.Bolumler, "TÜM HAFTALAR", 105f, 60);
            float haftaAdimi = Mathf.Min(96f, 740f / Mathf.Max(1, bolumler.Length));
            var bb = new Vector2(400f, Mathf.Min(90f, haftaAdimi - 6f));
            for (int i = 0; i < bolumler.Length; i++)
            {
                string sahne = bolumler[i].sahne;
                int sira = i;
                MenuDugmesi d = Ekle(bp, Panel.Bolumler, "Bolum_" + sahne, MenuArayuzu.Buyuk(bolumler[i].ad), 200f + i * haftaAdimi, bb,
                    () => BolumAc(sahne), 28);
                d.interactable = MenuArayuzu.SahneVar(sahne);
                d.Secildi += () => HaftaGoster(sira);
            }
            Ekle(bp, Panel.Bolumler, "Geri_Bolumler", "GERİ", 200f + bolumler.Length * haftaAdimi + 30f, new Vector2(330f, 100f),
                () => PanelAc(Panel.Ana), 34);
            KartKur(bp);

            // Options.
            RectTransform sp = YeniPanel(kok, Panel.Secenekler, "SEÇENEKLER", 150f, 64);
            var sb = new Vector2(440f, 116f);
            kaliteDugmesi = Ekle(sp, Panel.Secenekler, "Kalite", OyunAyarlari.KaliteYazisi, 330f, sb, KaliteDegistir, 32);
            ekranDugmesi = Ekle(sp, Panel.Secenekler, "Ekran", OyunAyarlari.EkranYazisi, 456f, sb, EkranDegistir, 32);
            sesDugmesi = Ekle(sp, Panel.Secenekler, "Ses", OyunAyarlari.SesYazisi, 582f, sb, SesDegistir, 32);
            Ekle(sp, Panel.Secenekler, "Geri_Secenekler", "GERİ", 760f, boyut, () => PanelAc(Panel.Ana));
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Not", sp), 0f, SutunX, 870f, new Vector2(620f, 60f)),
                "Ayarlar kaydedilir ve oyun açılınca uygulanır.", 22, TextAnchor.MiddleCenter, MenuArayuzu.Soluk, false);

            // Controls: key table on a dark plate.
            RectTransform kp = YeniPanel(kok, Panel.Kontroller, "KONTROLLER", 150f, 64);
            RectTransform tablo = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Tablo", kp), 0f, 470f, 520f, new Vector2(780f, 520f));
            MenuArayuzu.Renk(tablo, new Color(0.03f, 0.025f, 0.02f, 0.72f));
            for (int i = 0; i < KontrolSatirlari.Length; i++)
            {
                string[] p = KontrolSatirlari[i].Split('\t');
                float adim = Mathf.Min(58f, 470f / KontrolSatirlari.Length);   // 12 rows fit the plate
                float y = 34f + i * adim;
                RectTransform tus = MenuArayuzu.Rt("Tus" + i, tablo);
                tus.anchorMin = tus.anchorMax = tus.pivot = new Vector2(0f, 1f);
                tus.sizeDelta = new Vector2(190f, 50f);
                tus.anchoredPosition = new Vector2(36f, -y + 22f);
                MenuArayuzu.Metin(tus, p[0], adim < 50f ? 27 : 32, TextAnchor.MiddleLeft, new Color(1f, 0.8f, 0.42f, 1f));
                RectTransform ne = MenuArayuzu.Rt("Is" + i, tablo);
                ne.anchorMin = ne.anchorMax = ne.pivot = new Vector2(0f, 1f);
                ne.sizeDelta = new Vector2(540f, 50f);
                ne.anchoredPosition = new Vector2(230f, -y + 22f);
                MenuArayuzu.Metin(ne, p[1], adim < 50f ? 25 : 30, TextAnchor.MiddleLeft, MenuArayuzu.Krem, false);
            }
            Ekle(kp, Panel.Kontroller, "Geri_Kontroller", "GERİ", 870f, boyut, () => PanelAc(Panel.Ana));
        }

        /// <summary>Detail card of the TÜM HAFTALAR panel, right of the column (x 655–1435 of the 1080 px tall layout, so it
        /// fits 4:3 and wider): preview picture, title, scene, description, hint.</summary>
        void KartKur(RectTransform panel)
        {
            RectTransform kart = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Kart", panel), 0f, 1045f, 540f, new Vector2(780f, 900f));
            MenuArayuzu.Renk(kart, new Color(0.03f, 0.025f, 0.02f, 0.80f));
            var kenar = kart.gameObject.AddComponent<Outline>();
            kenar.effectColor = new Color(0.74f, 0.55f, 0.25f, 0.85f);
            kenar.effectDistance = new Vector2(3f, -3f);

            RectTransform cerceve = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Cerceve", kart), 0.5f, 0f, 245f, new Vector2(720f, 406f));
            MenuArayuzu.Renk(cerceve, new Color(0.45f, 0.34f, 0.17f, 1f));
            RectTransform resim = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Onizleme", cerceve), 0.5f, 0f, 203f, new Vector2(712f, 400f));
            MenuArayuzu.Renk(resim, new Color(0.08f, 0.07f, 0.06f, 1f));
            RectTransform foto = MenuArayuzu.Rt("Resim", resim);
            MenuArayuzu.Doldur(foto);
            kartResim = foto.gameObject.AddComponent<RawImage>();
            kartResim.raycastTarget = false;
            kartResim.enabled = false;
            kartResimYok = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("ResimYok", resim), 0.5f, 0f, 200f, new Vector2(680f, 40f)),
                "Önizleme yok", 26, TextAnchor.MiddleCenter, MenuArayuzu.Soluk, false);

            kartBaslik = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("KartBaslik", kart), 0.5f, 0f, 490f, new Vector2(720f, 60f)),
                "", 40, TextAnchor.MiddleLeft, MenuArayuzu.Krem);
            kartSahne = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("KartSahne", kart), 0.5f, 0f, 537f, new Vector2(720f, 34f)),
                "", 22, TextAnchor.MiddleLeft, MenuArayuzu.Soluk, false);
            RectTransform cizgi = MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Cizgi", kart), 0.5f, 0f, 564f, new Vector2(720f, 2f));
            MenuArayuzu.Renk(cizgi, new Color(0.74f, 0.55f, 0.25f, 0.7f));
            kartAciklama = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("KartAciklama", kart), 0.5f, 0f, 700f, new Vector2(720f, 240f)),
                "", 27, TextAnchor.UpperLeft, MenuArayuzu.Krem, false);
            kartAciklama.horizontalOverflow = HorizontalWrapMode.Wrap;
            kartAciklama.lineSpacing = 1.1f;
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("KartIpucu", kart), 0.5f, 0f, 862f, new Vector2(720f, 34f)),
                "Tık ya da Enter: oyna   ·   Oyunda Esc → ANA MENÜ: buraya dön", 22, TextAnchor.MiddleCenter, MenuArayuzu.Soluk, false);
        }

        RectTransform YeniPanel(RectTransform kok, Panel p, string ust, float baslikY, int baslikBoyutu)
        {
            RectTransform r = MenuArayuzu.Rt("Panel_" + p, kok);
            MenuArayuzu.Doldur(r);
            Text t = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Baslik", r), 0f, SutunX, baslikY, new Vector2(620f, 120f)),
                ust, baslikBoyutu, TextAnchor.MiddleCenter, MenuArayuzu.Krem);
            t.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
            paneller[p] = r;
            return r;
        }

        MenuDugmesi Ekle(RectTransform panel, Panel p, string ad, string yazi, float yUst, Vector2 boyut, UnityEngine.Events.UnityAction tik, int yaziBoyutu = 36)
        {
            MenuDugmesi d = MenuArayuzu.Dugme(panel, ad, yazi, dugmeSeti, 0f, SutunX, yUst, boyut, tik, yaziBoyutu);
            dugmeler[ad] = d;
            if (!ilkSecim.ContainsKey(p))
                ilkSecim[p] = d;
            return d;
        }
    }
}
