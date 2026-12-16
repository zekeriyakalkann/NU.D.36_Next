using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Lab 9 (Bölüm 5 · Kartal Geçidi): the HUD. Worksheet: "Karaya çıkan tank sayısı ekranda yazıyor" — the line
    /// "KARADA TANK x / 12" is always on screen. Also (as in Bölüm 4): the aircraft's health, the ships (come / 12, stopped),
    /// rounds and bombs, the task; the airspeed dial and throttle lever; warnings (a ship on the beach unloading, too high to
    /// bomb, no rounds); markers over the ships and the guard fighters with their distance, the selected target, the lead
    /// ring of the machine-gun assist, an edge arrow to the nearest ship; the end panel ("BÖLÜM TAMAM" / "KIYI DÜŞTÜ").
    /// Lab 10 (Düşman Hattı): every ship's and fighter's state on its marker and in the enemy lines (<see cref="DusmanYazisi"/>),
    /// with the seed of the landing.
    /// Lab 11 (Kokpit): everything sits at the corners and edges, only the gun sight (<see cref="nisangah"/>: where the rounds
    /// go) is in the middle of the view; enemy markers are grey hexagons (<see cref="HudSekil"/>), their text tells the state.
    /// Runs after the camera's follow and shake.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public class Bolum5Hud : MonoBehaviour
    {
        [SerializeField] UcusKontrol ucus;
        [SerializeField] Saglik ucakSagligi;
        [SerializeField] BombaYuku yuk;
        [SerializeField] Makineli makineli;
        [SerializeField] CikarmaFilosu filo;
        [SerializeField] KorumaUcuslari koruma;
        [SerializeField] KartalGecidiGorevi gorevAkisi;
        [SerializeField] Bolum4Nisan nisan;
        [Header("Metinler")]
        [SerializeField] Text durumMetni;
        [SerializeField] Text gorevMetni;
        [SerializeField] Text bildirimMetni;
        [SerializeField] Text ucusMetni;
        [SerializeField] Text hizMetni;
        [SerializeField] Text gazMetni;
        [SerializeField] Text uyariMetni;
        [Tooltip("Lab 10: states of the ships and fighters, seed.")]
        [SerializeField] Text dusmanMetni;
        [SerializeField] RectTransform isaretKoku;
        [SerializeField] Text oncuHalka;
        [Tooltip("Lab 11: gun sight, kept on the point the guns aim at.")]
        [SerializeField] Image nisangah;
        [SerializeField, Min(50f)] float nisangahMesafesi = 600f;
        [SerializeField] GameObject sonPaneli;
        [SerializeField] Text sonMetni;
        [SerializeField] Font font;

        string gorev, bildirim;
        float bildirimBitis, cokYuksekZamani = -100f;
        /// <summary>A marker: hexagon, the ring round it when selected, text below (children of the moving root).</summary>
        sealed class Isaretci
        {
            public RectTransform Kok;
            public Image Sekil, Secim;
            public Text Yazi;
        }

        readonly List<Isaretci> isaretler = new List<Isaretci>();
        Isaretci gemiOku, hedefOku;

        public string Gorev { get => gorev ?? GorevKaynagi?.Invoke() ?? ""; set => gorev = value; }
        public System.Func<string> GorevKaynagi { get; set; }
        public string SonBildirim => bildirim;
        public string SonUyari { get; private set; } = "";
        public string SonDurum { get; private set; } = "";
        public string SonDusman { get; private set; } = "";
        public int GorunenIsaret { get; private set; }
        public bool SonPaneliGorunuyor => sonPaneli != null && sonPaneli.activeSelf;
        public string SonPaneliYazisi { get; private set; } = "";
        public bool GemiOkuGorunuyor => gemiOku != null && gemiOku.Kok.gameObject.activeSelf;
        public bool NisangahGorunuyor => nisangah != null && nisangah.gameObject.activeSelf;
        public Image Nisangah => nisangah;

        void Awake()
        {
            if (sonPaneli != null) sonPaneli.SetActive(false);
            if (nisangah != null) nisangah.sprite = HudSekil.Nisangah;
        }

        void OnEnable() { if (yuk != null) yuk.CokYuksekteReddedildi += CokYuksek; }
        void OnDisable() { if (yuk != null) yuk.CokYuksekteReddedildi -= CokYuksek; }
        void CokYuksek() => cokYuksekZamani = Time.time;

        public void Bildir(string metin, float sure = 4f)
        {
            bildirim = metin;
            bildirimBitis = Time.time + sure;
        }

        /// <summary>The tank count line (worksheet: always on screen).</summary>
        public string TankSatiri() =>
            $"KARADA TANK  {KaradakiTank} / {(gorevAkisi != null ? gorevAkisi.KiyiDusmeSiniri : KartalGecidiHaritasi.KiyiDusmeSiniri)}";

        int KaradakiTank => gorevAkisi != null ? gorevAkisi.KaradakiTank : filo != null ? filo.KaradakiTank : 0;

        public string DurumYazisi()
        {
            int kalan = makineli != null ? makineli.Kalan : 0;
            string mermi = makineli == null ? "—" : kalan > 0 ? kalan.ToString() : "YOK";
            string bomba = yuk != null ? yuk.Kalan.ToString() : "—";
            string gemi = filo == null ? "—" : $"{filo.Gelen} / {filo.ToplamGemi} geldi  ·  {filo.Durdurulan} durduruldu";
            return $"CAN  {Bolum4Hud.Yuzde(ucakSagligi)}\n" +
                   $"{TankSatiri()}\n" +
                   $"GEMİ  {gemi}\n" +
                   $"MERMİ {mermi}  ·  BOMBA {bomba}\n" +
                   $"GÖREV  {Gorev}";
        }

        /// <summary>Lab 10: "GEMİLER 1 AÇIKTA · 2 İNDİR …", "AVCILAR DEVRİYE · TAKİP", "TOHUM 48213 …".</summary>
        public string DusmanYazisi()
        {
            var b = new System.Text.StringBuilder();
            if (filo != null)
            {
                b.Append("GEMİLER ");
                int cekilen = 0;
                for (int i = 0; i < filo.SeritSayisi; i++)
                {
                    CikarmaGemisi g = filo.SeritGemisi(i);
                    if (g == null) continue;
                    b.Append(i > 0 ? "  ·  " : " ").Append(i + 1).Append(' ').Append(CikarmaGemisi.HalAdi(g.SimdikiHal));
                }
                foreach (CikarmaGemisi g in filo.Gemiler)
                    if (g != null && g.Simdiki == CikarmaGemisi.Durum.Ayriliyor && filo.SeritGemisi(g.Serit) != g) cekilen++;
                if (cekilen > 0) b.Append("  ·  +").Append(cekilen).Append(" ÇEKİL");
            }
            if (koruma != null)
            {
                b.Append("\nAVCILAR ");
                int n = 0;
                foreach (DusmanUcagi u in koruma.Ucaklar)
                    if (u != null && u.gameObject.activeInHierarchy && u.Aktif && u.Akil != null)
                        b.Append(n++ > 0 ? "  ·  " : " ").Append(AvciAkli.Ad(u.Akil.Simdiki));
                if (n == 0) b.Append(" —");
            }
            if (filo != null && filo.Duzen != null)
                b.Append("\nTOHUM  ").Append(filo.Tohum).Append("  ·  geliş sırası ").Append(filo.Duzen.SiraYazisi());
            return b.ToString();
        }

        public string UyariYazisi()
        {
            if (gorevAkisi != null && gorevAkisi.Bitti) return "";
            var u = new List<string>();
            if (filo != null)
            {
                int y = filo.YanasikSayisi;
                if (y > 0) u.Add(y == 1 ? "GEMİ KIYIDA — TANK İNİYOR" : $"{y} GEMİ KIYIDA — TANK İNİYOR");
            }
            if (yuk != null && yuk.Kalan > 0 && (Time.time - cokYuksekZamani < 2.5f || (nisan != null && nisan.Secili != null && nisan.Secili.Bomba && nisan.Kilitli && yuk.CokYuksek)))
                u.Add($"ÇOK YÜKSEK — {KartalGecidiHaritasi.BombaTavani:F0} m altında bomba bırakılır");
            if (makineli != null && makineli.Bos) u.Add("MERMİ YOK");
            return string.Join("\n", u);   // one below the other: the bottom edge is free only between the gauges and the GPS
        }

        public string SonYazisi()
        {
            var g = gorevAkisi;
            bool tamam = g != null && g.Simdiki == KartalGecidiGorevi.Asama.Tamam;
            string baslik = tamam ? KartalGecidiGorevi.YaziTamam : KartalGecidiGorevi.YaziKiyiDustu;
            int dusen = koruma != null ? koruma.Dusurulen : 0;
            return $"{baslik}\n\n" +
                   $"Karaya çıkan tank:  {KaradakiTank} / {(g != null ? g.KiyiDusmeSiniri : 12)}\n" +
                   $"Durdurulan gemi:  {(filo != null ? filo.Durdurulan : 0)} / {(filo != null ? filo.ToplamGemi : 12)}\n" +
                   $"Düşürülen düşman uçağı:  {dusen}\n" +
                   $"Kalan cephane:  {(makineli != null ? makineli.Kalan.ToString() : "—")} mermi · {(yuk != null ? yuk.Kalan.ToString() : "—")} bomba\n" +
                   $"Süre:  {(g != null ? Bolum4Hud.SureYazisi(g.Sure) : "—")}{(filo != null && filo.Duzen != null ? $"   ·   Tohum:  {filo.Tohum}" : "")}\n\n" +
                   (tamam ? "R  yeni düzen   ·   Y  aynı düzen   ·   Esc  menü" : "Bölüm yeniden başlıyor   ·   R  hemen   ·   Y  aynı düzen");
        }

        void LateUpdate()
        {
            SonDurum = DurumYazisi();
            if (durumMetni != null) durumMetni.text = SonDurum;
            SonDusman = DusmanYazisi();
            if (dusmanMetni != null) dusmanMetni.text = SonDusman;
            if (gorevMetni != null) gorevMetni.text = Gorev;
            if (bildirimMetni != null) bildirimMetni.text = Time.time < bildirimBitis ? bildirim : "";
            if (ucus != null)
            {
                if (hizMetni != null) hizMetni.text = GeceHud.HizYazisi(ucus.Hiz);
                if (gazMetni != null) gazMetni.text = GeceHud.GazYazisi(ucus.GazOrani);
                if (ucusMetni != null)
                    ucusMetni.text = $"YER {ZeminOlcer.Irtifa(ucus.transform.position):F0} m   İRTİFA {ucus.transform.position.y:F0} m   ·   {ucus.ModAdi} (K)";
            }
            SonUyari = UyariYazisi();
            if (uyariMetni != null) uyariMetni.text = SonUyari;

            bool son = gorevAkisi != null && (gorevAkisi.Simdiki == KartalGecidiGorevi.Asama.Tamam || gorevAkisi.Simdiki == KartalGecidiGorevi.Asama.KiyiDustu);
            if (sonPaneli != null && sonPaneli.activeSelf != son) sonPaneli.SetActive(son);
            if (son)
            {
                SonPaneliYazisi = SonYazisi();
                if (sonMetni != null) sonMetni.text = SonPaneliYazisi;
            }
            IsaretleriGuncelle(gorevAkisi != null && gorevAkisi.Bitti);
        }

        Isaretci Isaret()
        {
            var m = new Isaretci { Kok = new GameObject("Isaret", typeof(RectTransform)).GetComponent<RectTransform>() };
            m.Kok.SetParent(isaretKoku, false);
            m.Secim = Sekil(m.Kok, "Secim", HudSekil.AltigenCizgi, HudSekil.SecimRengi, 44f);
            m.Sekil = Sekil(m.Kok, "Dusman", HudSekil.Altigen, HudSekil.DusmanRengi, 26f);
            m.Yazi = IsaretYazisi(m.Kok);
            return m;
        }

        static Image Sekil(RectTransform ust, string ad, Sprite s, Color renk, float boy)
        {
            var im = new GameObject(ad, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            im.transform.SetParent(ust, false);
            im.rectTransform.sizeDelta = new Vector2(boy, boy);
            im.sprite = s;
            im.color = renk;
            im.raycastTarget = false;
            return im;
        }

        Text IsaretYazisi(RectTransform ust)
        {
            var go = new GameObject("Yazi", typeof(RectTransform), typeof(Text), typeof(Outline));
            var rt = (RectTransform)go.transform;
            rt.SetParent(ust, false);
            rt.sizeDelta = new Vector2(260f, 60f);
            var t = go.GetComponent<Text>();
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 18;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return t;
        }

        bool Ekranda(Camera cam, Vector3 dunya, out Vector2 yerel)
        {
            yerel = Vector2.zero;
            Vector3 s = cam.WorldToScreenPoint(dunya);
            if (s.z <= 0f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(isaretKoku, s, null, out yerel);
        }

        /// <summary>Marker over a world point, or at the screen edge with an arrow when it is off screen. True when on screen.</summary>
        bool KenarIsaret(Camera cam, Isaretci m, Vector3 dunya, string metin, Color renk, bool secili)
        {
            Vector3 v = cam.WorldToViewportPoint(dunya);
            bool arkada = v.z < 0f;
            Vector2 p = new Vector2(v.x - 0.5f, v.y - 0.5f);
            if (arkada) p = -p;
            bool ekranda = !arkada && Mathf.Abs(p.x) < 0.46f && Mathf.Abs(p.y) < 0.44f;
            if (ekranda) return true;
            float olcek = Mathf.Max(Mathf.Abs(p.x) / 0.44f, Mathf.Abs(p.y) / 0.40f, 1e-3f);
            p /= olcek;
            bool yatay = Mathf.Abs(p.x) / 0.44f > Mathf.Abs(p.y) / 0.40f;
            Text t = m.Yazi;
            t.text = yatay ? (p.x > 0f ? metin + "  >>" : "<<  " + metin) : (p.y > 0f ? "^^\n" + metin : metin + "\nvv");
            Vector2 boy = isaretKoku.rect.size;
            m.Kok.anchoredPosition = new Vector2(p.x * boy.x, p.y * boy.y);
            t.color = renk;
            t.rectTransform.anchoredPosition = Vector2.zero;
            m.Sekil.rectTransform.anchoredPosition = m.Secim.rectTransform.anchoredPosition = new Vector2(0f, yatay ? 28f : p.y > 0f ? -40f : 40f);   // on the side of the screen's middle
            m.Secim.enabled = secili;
            return false;
        }

        static readonly Color GemiRengi = new Color(1f, 0.5f, 0.3f), KiyidaRengi = new Color(1f, 0.15f, 0.15f), CekilenRengi = new Color(0.75f, 0.8f, 0.85f);

        static Color AvciRengi(AvciAkli a) => a == null ? new Color(1f, 0.35f, 0.9f) : a.Simdiki switch
        {
            AvciAkli.Hal.Tespit => new Color(1f, 0.85f, 0.2f),
            AvciAkli.Hal.Takip => new Color(1f, 0.55f, 0.15f),
            AvciAkli.Hal.Ates => new Color(1f, 0.15f, 0.15f),
            AvciAkli.Hal.GeriCekil => CekilenRengi,
            _ => new Color(1f, 0.35f, 0.9f),
        };

        /// <summary>The next free marker at a place on the screen.</summary>
        void YeniIsaret(ref int k, Vector2 p, string metin, Color renk, bool secili, float gorunurluk = 1f)
        {
            if (k == isaretler.Count) isaretler.Add(Isaret());
            Isaretci m = isaretler[k++];
            m.Kok.gameObject.SetActive(true);
            m.Kok.anchoredPosition = p;
            m.Secim.enabled = secili;
            Color c = HudSekil.DusmanRengi;
            c.a = gorunurluk;
            m.Sekil.color = c;
            m.Yazi.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            m.Yazi.text = metin;
            m.Yazi.color = renk;
        }

        void IsaretleriGuncelle(bool gizle)
        {
            Camera cam = Camera.main;
            int k = 0;
            CikarmaGemisi enYakin = null;
            float enYakinD = float.MaxValue;
            if (!gizle && isaretKoku != null && cam != null)
            {
                Vector3 benim = ucus != null ? ucus.transform.position : cam.transform.position;
                var secili = nisan != null ? nisan.Secili : null;
                foreach (Susturulabilir s in Susturulabilir.Serbestler)
                {
                    if (s == null || s.Sustu || !s.gameObject.activeInHierarchy) continue;
                    bool gemiMi = s.Tur == DusmanTuru.Gemi;
                    CikarmaGemisi g = gemiMi ? s.GetComponent<CikarmaGemisi>() : null;
                    if (gemiMi && (g == null || !g.Tehdit)) continue;
                    float d = Vector3.Distance(benim, s.transform.position);
                    if (gemiMi && d < enYakinD) { enYakinD = d; enYakin = g; }
                    if (!Ekranda(cam, s.transform.position + Vector3.up * (gemiMi ? 12f : 4f), out Vector2 p)) continue;
                    bool sec = secili != null && secili.Kaynak == s;
                    AvciAkli akil = !gemiMi && s.TryGetComponent(out DusmanUcagi avci) ? avci.Akil : null;
                    string durum = gemiMi ? CikarmaGemisi.HalAdi(g.SimdikiHal) : akil != null ? AvciAkli.Ad(akil.Simdiki) : "";
                    string satir = $"{(gemiMi ? "GEMİ" : "AVCI")} {d / 1000f:F1} km{(durum.Length > 0 ? " · " + durum : "")}";
                    YeniIsaret(ref k, p, satir,
                        sec ? HudSekil.SecimRengi : gemiMi ? (g.KiyidaMi ? KiyidaRengi : GemiRengi) : AvciRengi(akil), sec);
                }
                // Unloaded ships on their way out: no target any more, only their state.
                if (filo != null)
                    foreach (CikarmaGemisi g in filo.Gemiler)
                        if (g != null && g.Simdiki == CikarmaGemisi.Durum.Ayriliyor && Ekranda(cam, g.transform.position + Vector3.up * 12f, out Vector2 q))
                            YeniIsaret(ref k, q, $"GEMİ {Vector3.Distance(benim, g.transform.position) / 1000f:F1} km · {CikarmaGemisi.HalAdi(g.SimdikiHal)}", CekilenRengi, false, 0.55f);
            }
            GorunenIsaret = k;
            for (int i = k; i < isaretler.Count; i++) isaretler[i].Kok.gameObject.SetActive(false);

            if (isaretKoku != null && cam != null)
            {
                if (gemiOku == null) gemiOku = Isaret();
                if (hedefOku == null) hedefOku = Isaret();
                // The nearest ship heading for the beach: an arrow at the screen edge when it is off screen.
                bool gemiGoster = !gizle && enYakin != null &&
                                  !KenarIsaret(cam, gemiOku, enYakin.transform.position + Vector3.up * 12f, $"GEMİ {enYakinD / 1000f:F1} km", GemiRengi,
                                      nisan != null && nisan.Secili != null && nisan.Secili.Kaynak == enYakin.GetComponent<Susturulabilir>());
                gemiOku.Kok.gameObject.SetActive(gemiGoster);
                var sec = nisan != null ? nisan.Secili : null;
                bool okGoster = !gizle && sec != null && sec.Canli && sec.Kaynak != (enYakin != null ? enYakin.GetComponent<Susturulabilir>() : null) &&
                                !KenarIsaret(cam, hedefOku, sec.Nokta + Vector3.up * 4f, $"HEDEF: {sec.Ad}", HudSekil.SecimRengi, true);
                hedefOku.Kok.gameObject.SetActive(okGoster);
            }

            if (nisangah != null)
            {
                Vector2 p = Vector2.zero;
                bool goster = !gizle && cam != null && ucus != null && ucus.enabled &&
                              Ekranda(cam, ucus.transform.position + ucus.transform.forward * nisangahMesafesi, out p);
                if (nisangah.gameObject.activeSelf != goster) nisangah.gameObject.SetActive(goster);
                if (goster)
                {
                    nisangah.rectTransform.anchoredPosition = p;
                    nisangah.color = nisan != null && nisan.KonideHedef ? new Color(0.35f, 1f, 0.4f) : Color.white;
                }
            }

            if (oncuHalka != null)
            {
                bool goster = !gizle && cam != null && nisan != null && nisan.OncuNokta.HasValue && nisan.Yardim;
                Vector2 p = Vector2.zero;
                goster = goster && Ekranda(cam, nisan.OncuNokta.Value, out p);
                oncuHalka.gameObject.SetActive(goster);
                if (goster)
                {
                    oncuHalka.rectTransform.anchoredPosition = p;
                    oncuHalka.color = nisan.KonideHedef ? new Color(0.35f, 1f, 0.4f) : new Color(1f, 1f, 1f, 0.7f);
                }
            }
        }
    }
}
