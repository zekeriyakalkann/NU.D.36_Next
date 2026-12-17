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
    ///   Ana        — GÖREVE BAŞLA (the latest mission), SEFER, TÜM HAFTALAR, SEÇENEKLER, KONTROLLER,
    ///                KÜNYE, ÇIKIŞ;
    ///   Sefer      — Lab 12: the five chapters, opened by reputation (<see cref="Sefer"/>, <see cref="Ilerleme"/>);
    ///   Bolumler   — TÜM HAFTALAR: every week's scene in a list with a detail card (preview, description) that follows the
    ///                highlighted week (a scene that is not in the build is shown disabled); coming back to the menu from a
    ///                week reopens this list on that week;
    ///   Secenekler — music, effects, master volume, screen shake, graphics, full screen (<see cref="OyunAyarlari.Liste"/>);
    ///   Kontroller — the key table;
    ///   Kunye      — Lab 13: the ready-made assets with maker and licence (<see cref="NU36.Kunye"/>).
    /// Lab 13: the version number stands under the title; SERBEST UÇUŞ on the SEFER page opens all five chapters.
    /// Lab 12: before the first flight a plate says what the flight log contains and asks (<see cref="OlayKaydi.Izin"/>).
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

        public enum Panel { Ana, Bolumler, Secenekler, Kontroller, Sefer, Kunye }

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
        Text kartBaslik, kartSahne, kartAciklama, kartResimYok;
        RawImage kartResim;

        /// <summary>Scene of the week last opened from TÜM HAFTALAR: coming back to the menu reopens that list with the
        /// week selected (cleared once used, and by GÖREVE BAŞLA).</summary>
        static string donusSahnesi;
        /// <summary>Lab 12: the last chapter was opened from SEFER: coming back reopens that page.</summary>
        static bool donusSefer;

        CanvasGroup icerik;      // everything but the question about the flight log
        GameObject izinSayfasi;
        Text seferItibar, seferOturum;
        readonly Text[] seferDurum = new Text[NU36.Sefer.Bolumler.Length];
        bool silmeOnayi;

        /// <summary>Lab 13: all five chapters can be opened without the reputation. Until the game is closed, or a new player.</summary>
        public static bool SerbestUcus { get; set; }
        public string SurumYazisi { get; private set; } = "";

        /// <summary>True while the question about the flight log is open.</summary>
        public bool IzinSoruluyor => izinSayfasi != null && izinSayfasi.activeSelf;
        public string SeferItibarYazisi => seferItibar != null ? seferItibar.text : "";
        public string SeferDurumYazisi(int bolum) => seferDurum[bolum - 1] != null ? seferDurum[bolum - 1].text : "";

        public Panel Acik { get; private set; }
        /// <summary>Index of the week shown on the detail card (-1 before the list was opened).</summary>
        public int SeciliHafta { get; private set; } = -1;
        public string KartBasligi => kartBaslik != null ? kartBaslik.text : "";
        public string KartAciklamasi => kartAciklama != null ? kartAciklama.text : "";
        public Texture KartResmi => kartResim != null && kartResim.enabled ? kartResim.texture : null;

        /// <summary>Forgets the week to return to; for tests.</summary>
        public static void DonusuUnut() { donusSahnesi = null; donusSefer = false; }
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
            bool sefer = donusSefer;
            DonusuUnut();
            PanelAc(donus >= 0 ? Panel.Bolumler : sefer ? Panel.Sefer : Panel.Ana);
            if (donus >= 0)
            {
                MenuArayuzu.Sec(Dugme("Bolum_" + bolumler[donus].sahne));
                HaftaGoster(donus);
            }
            if (OlayKaydi.Izin == null) IzinSor();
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
            if (geriTusu.WasPressedThisFrame() && Acik != Panel.Ana && !IzinSoruluyor)
                PanelAc(Panel.Ana);
        }

        // ------------------------------------------------------------------ actions

        public void GoreveBasla()
        {
            DonusuUnut();
            SahneYukle(gorevSahnesi);
        }

        /// <summary>Lab 12: plays chapter <paramref name="no"/> of the campaign when its reputation threshold is reached.</summary>
        public void SeferAc(int no)
        {
            string sahne = NU36.Sefer.Bolumler[no - 1].Sahne;
            if (!(SerbestUcus || Ilerleme.AcikMi(no)) || !MenuArayuzu.SahneVar(sahne)) return;
            DonusuUnut();
            donusSefer = true;
            SahneYukle(sahne);
        }

        /// <summary>First click asks, the second starts a new player: progress back to the start, a new random session id, and
        /// the question about the flight log again (one computer, several testers).</summary>
        public void YeniOyuncu()
        {
            if (!silmeOnayi)
            {
                silmeOnayi = true;
                dugmeler["YeniOyuncu"].Yazi = "EMİN MİSİN? (SIFIRLAR)";
                return;
            }
            SerbestUcus = false;
            Ilerleme.Sifirla();
            OlayKaydi.YeniOyuncu();
            SeferiYenile();
            IzinSor();
        }

        public void IzinSor()
        {
            izinSayfasi.SetActive(true);
            icerik.interactable = false;
            MenuArayuzu.Sec(dugmeler["KayitEvet"]);
        }

        void IzinVer(bool evet)
        {
            OlayKaydi.Izin = evet;
            izinSayfasi.SetActive(false);
            icerik.interactable = true;
            SecenekYazilariniYenile();
            if (ilkSecim.TryGetValue(Acik, out Selectable s)) MenuArayuzu.Sec(s);
        }

        void SeferiYenile()
        {
            silmeOnayi = false;
            dugmeler["YeniOyuncu"].Yazi = "YENİ OYUNCU";
            dugmeler["SerbestUcus"].Yazi = SerbestUcus ? "SERBEST UÇUŞ: AÇIK" : "SERBEST UÇUŞ: KAPALI";
            seferItibar.text = $"İTİBAR  {Ilerleme.Itibar}";
            seferOturum.text = OlayKaydi.Aciksa ? $"Oyun kaydı açık · oturum no: {OlayKaydi.Oturum}" : "Oyun kaydı kapalı";
            foreach (NU36.Sefer.SeferBolumu b in NU36.Sefer.Bolumler)
            {
                bool acik = Ilerleme.AcikMi(b.No);
                MenuDugmesi d = dugmeler["Sefer_" + b.No];
                d.interactable = (acik || SerbestUcus) && MenuArayuzu.SahneVar(b.Sahne);
                d.Yazi = acik || SerbestUcus ? $"{b.No} · {MenuArayuzu.Buyuk(b.Ad)}" : $"{b.No} · KİLİTLİ";
                int enCok = NU36.Sefer.TamamItibari + NU36.Sefer.EnCokCanItibari;
                seferDurum[b.No - 1].text = !acik ? SerbestUcus ? "Serbest uçuşla açık" : $"Kilitli: {NU36.Sefer.Esik(b.No)} itibar gerekir"
                    : Ilerleme.TamamMi(b.No) ? $"Tamamlandı · en iyi {Ilerleme.EnIyi(b.No)} / {enCok} itibar"
                    : Ilerleme.EnIyi(b.No) > 0 ? $"Tamamlanmadı · en iyi {Ilerleme.EnIyi(b.No)} itibar" : "Açık · henüz oynanmadı";
            }
        }

        public void BolumAc(string sahne)
        {
            if (!MenuArayuzu.SahneVar(sahne))
                return;
            DonusuUnut();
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
            if (p == Panel.Sefer)
                SeferiYenile();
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

        void SecenekYazilariniYenile()
        {
            foreach (OyunAyarlari.Ayar a in OyunAyarlari.Liste)
                if (dugmeler.TryGetValue(a.Ad, out MenuDugmesi d)) d.Yazi = a.Yazi();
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

            RectTransform tum = kok;
            kok = MenuArayuzu.Rt("Icerik", tum);
            MenuArayuzu.Doldur(kok);
            icerik = kok.gameObject.AddComponent<CanvasGroup>();
            RectTransform ana = YeniPanel(kok, Panel.Ana, baslik, 150f, 96);
            Text alt = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("AltBaslik", ana), 0f, SutunX, 236f, new Vector2(620f, 50f)),
                altBaslik, 34, TextAnchor.MiddleCenter, MenuArayuzu.Krem, false);
            alt.fontStyle = FontStyle.Italic;
            SurumYazisi = "Sürüm " + Application.version;
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Surum", ana), 0f, SutunX, 982f, new Vector2(620f, 34f)),
                SurumYazisi, 26, TextAnchor.MiddleCenter, MenuArayuzu.Krem);
            var boyut = new Vector2(372f, 104f);
            var sira7 = new Vector2(360f, 90f);   // seven buttons
            Ekle(ana, Panel.Ana, "Basla", "GÖREVE BAŞLA", 325f, sira7, GoreveBasla);
            Ekle(ana, Panel.Ana, "Sefer", "SEFER", 421f, sira7, () => PanelAc(Panel.Sefer));
            Ekle(ana, Panel.Ana, "Bolumler", "TÜM HAFTALAR", 517f, sira7, () => PanelAc(Panel.Bolumler));
            Ekle(ana, Panel.Ana, "Secenekler", "SEÇENEKLER", 613f, sira7, () => PanelAc(Panel.Secenekler));
            Ekle(ana, Panel.Ana, "Kontroller", "KONTROLLER", 709f, sira7, () => PanelAc(Panel.Kontroller));
            Ekle(ana, Panel.Ana, "Kunye", "KÜNYE", 805f, sira7, () => PanelAc(Panel.Kunye));
            Ekle(ana, Panel.Ana, "Cikis", "ÇIKIŞ", 901f, sira7, () => Cikis());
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
            for (int i = 0; i < OyunAyarlari.Liste.Length; i++)
            {
                OyunAyarlari.Ayar a = OyunAyarlari.Liste[i];
                Ekle(sp, Panel.Secenekler, a.Ad, a.Yazi(), 272f + i * 85f, new Vector2(440f, 80f), () => { a.Degistir(); SecenekYazilariniYenile(); }, 28);
            }
            Ekle(sp, Panel.Secenekler, "Geri_Secenekler", "GERİ", 896f, new Vector2(330f, 100f), () => PanelAc(Panel.Ana), 34);
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Not", sp), 0f, SutunX, 985f, new Vector2(620f, 60f)),
                "Ayarlar kaydedilir; oyunda Esc → AYARLAR ile de açılır.", 22, TextAnchor.MiddleCenter, MenuArayuzu.Soluk, false);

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

            SeferKur(kok);
            KunyeKur(kok);
            IzinKur(tum);
        }

        /// <summary>Lab 12: the campaign page: chapters in the column, reputation and state of each on the plate beside it.</summary>
        void SeferKur(RectTransform kok)
        {
            RectTransform p = YeniPanel(kok, Panel.Sefer, "SEFER", 105f, 60);
            RectTransform levha = Levha("Levha", p, 0f, 1045f, 470f, new Vector2(780f, 720f));
            seferItibar = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Itibar", levha), 0.5f, 0f, 60f, new Vector2(700f, 60f)),
                "", 46, TextAnchor.MiddleLeft, MenuArayuzu.Krem);
            foreach (NU36.Sefer.SeferBolumu b in NU36.Sefer.Bolumler)
            {
                int no = b.No;
                Ekle(p, Panel.Sefer, "Sefer_" + no, "", 205f + (no - 1) * 92f, new Vector2(400f, 86f), () => SeferAc(no), 28);
                float y = 150f + (no - 1) * 88f;
                MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Ad" + no, levha), 0.5f, 0f, y, new Vector2(700f, 36f)),
                    $"Bölüm {no} · {b.Ad}", 28, TextAnchor.MiddleLeft, MenuArayuzu.Krem);
                seferDurum[no - 1] = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Durum" + no, levha), 0.5f, 0f, y + 33f, new Vector2(700f, 32f)),
                    "", 24, TextAnchor.MiddleLeft, MenuArayuzu.Soluk, false);
            }
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Kural", levha), 0.5f, 0f, 620f, new Vector2(700f, 70f)),
                "Bölüm bitince itibar kazanırsın: az hasar, çok itibar.\nSerbest uçuş beş bölümü de kilitsiz açar.", 24, TextAnchor.MiddleLeft, MenuArayuzu.Krem, false);
            seferOturum = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Oturum", levha), 0.5f, 0f, 684f, new Vector2(700f, 32f)),
                "", 22, TextAnchor.MiddleLeft, MenuArayuzu.Soluk, false);
            Ekle(p, Panel.Sefer, "SerbestUcus", "", 690f, new Vector2(400f, 84f), () => { SerbestUcus = !SerbestUcus; SeferiYenile(); }, 28);
            Ekle(p, Panel.Sefer, "YeniOyuncu", "YENİ OYUNCU", 782f, new Vector2(400f, 84f), YeniOyuncu, 28);
            Ekle(p, Panel.Sefer, "Geri_Sefer", "GERİ", 900f, new Vector2(330f, 100f), () => PanelAc(Panel.Ana), 34);
        }

        /// <summary>Lab 13: the credits: ready-made assets on the plate, our own work in the column.</summary>
        void KunyeKur(RectTransform kok)
        {
            RectTransform p = YeniPanel(kok, Panel.Kunye, "KÜNYE", 105f, 60);
            RectTransform sol = Levha("Levha Kendi", p, 0f, SutunX, 385f, new Vector2(570f, 390f));
            Text kendi = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Kendi", sol), 0.5f, 0f, 198f, new Vector2(500f, 330f)),
                NU36.Kunye.Kendi, 26, TextAnchor.UpperLeft, MenuArayuzu.Krem, false);
            kendi.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform levha = Levha("Levha", p, 0f, 1045f, 540f, new Vector2(780f, 920f));
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Baslik2", levha), 0.5f, 0f, 55f, new Vector2(710f, 50f)),
                "Hazır asset'ler", 38, TextAnchor.MiddleLeft, MenuArayuzu.Krem);
            for (int i = 0; i < NU36.Kunye.Hazirlar.Length; i++)
            {
                NU36.Kunye.Varlik v = NU36.Kunye.Hazirlar[i];
                float y = 125f + i * 88f;
                SigdirMetin(MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Varlik" + i, levha), 0.5f, 0f, y, new Vector2(710f, 36f)),
                    v.Baslik, 25, TextAnchor.MiddleLeft, MenuArayuzu.Krem));
                SigdirMetin(MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Yapimci" + i, levha), 0.5f, 0f, y + 33f, new Vector2(710f, 34f)),
                    v.Alt, 23, TextAnchor.MiddleLeft, MenuArayuzu.Soluk, false));
            }
            Ekle(p, Panel.Kunye, "Geri_Kunye", "GERİ", 900f, new Vector2(330f, 100f), () => PanelAc(Panel.Ana), 34);
        }

        /// <summary>One line that shrinks instead of running over the plate.</summary>
        static void SigdirMetin(Text t)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = t.fontSize;
        }

        static RectTransform Levha(string ad, RectTransform ust, float capaX, float x, float y, Vector2 boyut)
        {
            RectTransform r = MenuArayuzu.Yerlestir(MenuArayuzu.Rt(ad, ust), capaX, x, y, boyut);
            MenuArayuzu.Renk(r, new Color(0.03f, 0.025f, 0.02f, 0.85f));
            var kenar = r.gameObject.AddComponent<Outline>();
            kenar.effectColor = new Color(0.74f, 0.55f, 0.25f, 0.85f);
            kenar.effectDistance = new Vector2(3f, -3f);
            return r;
        }

        /// <summary>Lab 12: what the flight log contains, and the player's choice; over everything until it is answered.</summary>
        void IzinKur(RectTransform tum)
        {
            RectTransform perde = MenuArayuzu.Rt("Izin", tum);
            MenuArayuzu.Doldur(perde);
            MenuArayuzu.Renk(perde, new Color(0.01f, 0.01f, 0.01f, 0.8f)).raycastTarget = true;
            izinSayfasi = perde.gameObject;
            RectTransform levha = Levha("Levha", perde, 0.5f, 0f, 540f, new Vector2(1000f, 760f));
            MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Baslik", levha), 0.5f, 0f, 75f, new Vector2(900f, 70f)),
                "OYUN KAYDI", 52, TextAnchor.MiddleCenter, MenuArayuzu.Krem);
            Text t = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Bilgi", levha), 0.5f, 0f, 365f, new Vector2(880f, 470f)),
                OlayKaydi.Bilgi, 28, TextAnchor.UpperLeft, MenuArayuzu.Krem, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            dugmeler["KayitEvet"] = MenuArayuzu.Dugme(levha, "KayitEvet", "KAYDET", dugmeSeti, 0.5f, -220f, 675f, new Vector2(380f, 104f), () => IzinVer(true), 34);
            dugmeler["KayitHayir"] = MenuArayuzu.Dugme(levha, "KayitHayir", "KAYDETME", dugmeSeti, 0.5f, 220f, 675f, new Vector2(380f, 104f), () => IzinVer(false), 34);
            izinSayfasi.SetActive(false);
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
