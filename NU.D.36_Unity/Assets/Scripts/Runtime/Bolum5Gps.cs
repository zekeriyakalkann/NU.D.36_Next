using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using H = NU36.KartalGecidiHaritasi;

namespace NU36
{
    /// <summary>
    /// Lab 9 (Bölüm 5): a north-up map in the bottom-right corner (M shows/hides it), as in Bölüm 4. Drawn once at the start
    /// from the terrain: sea in blue, beach in sand colour, land in height colours with hill shading. Markers: the aircraft
    /// (arrow), the ships, the guard fighters, the tanks ashore, the selected target (yellow) with a line to it. Lab 10: each fighter's vision cone and the assembly area of
    /// the tanks. No image assets.
    /// Lab 11 (Kokpit): friend and enemy differ in shape, not only in colour — the aircraft is a copper triangle, every enemy a
    /// grey hexagon (<see cref="HudSekil"/>; ship, fighter and tank in falling size, a landing ship pulses, a stopped or
    /// leaving one is faded) — with a legend under the map.
    /// </summary>
    public class Bolum5Gps : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] RawImage harita;
        [SerializeField] RectTransform isaretKoku;
        [SerializeField] Text bilgi;
        [SerializeField] UcusKontrol ucus;
        [SerializeField] CikarmaFilosu filo;
        [SerializeField] KorumaUcuslari koruma;
        [SerializeField] Bolum4Nisan nisan;
        [SerializeField] KartalGecidiGorevi gorev;
        [Tooltip("Centre and half size of the shown square (m).")]
        [SerializeField] Vector3 merkez = new Vector3(300f, 0f, 0f);
        [SerializeField, Min(100f)] float yariBoy = 3300f;
        [SerializeField, Range(64, 512)] int cozunurluk = 256;
        [SerializeField] bool acik = true;
        [SerializeField] InputAction tus = new InputAction("Gps", InputActionType.Button, "<Keyboard>/m");

        Texture2D doku;
        Image ucakIsareti, hedefIsareti, rota;
        readonly List<Image> isaretler = new List<Image>();
        readonly List<Image> koniler = new List<Image>();
        Sprite koniSekli;

        public bool Acik
        {
            get => acik;
            set
            {
                acik = value;
                if (panel == null) return;
                if (panel.TryGetComponent(out Image arka)) arka.enabled = value;
                foreach (Transform c in panel) c.gameObject.SetActive(value);
            }
        }
        public Texture2D Doku => doku;
        public int GorunenIsaret { get; private set; }

        void OnEnable() => tus.Enable();
        void OnDisable() => tus.Disable();

        void Start()
        {
            doku = HaritaCiz(merkez, yariBoy, cozunurluk);
            if (harita != null) harita.texture = doku;
            Image toplanma = Isaret("Toplanma Noktasi", null, new Color(0.75f, 0.1f, 0.1f, 0.55f), 9f);
            toplanma.rectTransform.anchoredPosition = Harita(H.ToplanmaMerkezi);
            rota = Isaret("Rota", null, new Color(1f, 0.92f, 0.3f, 0.8f), 2f);
            hedefIsareti = Isaret("Hedef", HudSekil.AltigenCizgi, HudSekil.SecimRengi, 26f);
            ucakIsareti = Isaret("Ucak", HudSekil.Ucgen, HudSekil.DostRengi, 20f);
            if (bilgi != null)
            {
                bilgi.horizontalOverflow = HorizontalWrapMode.Wrap;
                bilgi.verticalOverflow = VerticalWrapMode.Truncate;
                bilgi.fontSize = 15;
                bilgi.rectTransform.sizeDelta = new Vector2(336f, 44f);
                bilgi.rectTransform.anchoredPosition = new Vector2(0f, -7f);   // both lines above the map
            }
            AciklamaKur();
            Acik = acik;
        }

        /// <summary>The legend under the map: copper triangle = friend, grey hexagon = enemy. The panel grows by one line.</summary>
        void AciklamaKur()
        {
            if (panel == null || harita == null || bilgi == null) return;
            const float satir = 28f;
            panel.sizeDelta += new Vector2(0f, satir);
            harita.rectTransform.anchoredPosition += new Vector2(0f, satir);
            void Ekle(string ad, Sprite s, Color renk, float x)
            {
                Image im = Isaret("Aciklama " + ad, s, renk, 20f);
                im.rectTransform.SetParent(panel, false);
                im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                im.rectTransform.anchoredPosition = new Vector2(x, 22f);
                Text t = Instantiate(bilgi, panel);
                t.name = "Aciklama Yazisi " + ad;
                t.text = ad;
                t.alignment = TextAnchor.MiddleLeft;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                t.rectTransform.pivot = new Vector2(0f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(90f, 24f);
                t.rectTransform.anchoredPosition = new Vector2(x + 16f, 22f);
            }
            Ekle("DOST", HudSekil.Ucgen, HudSekil.DostRengi, -110f);
            Ekle("DÜŞMAN", HudSekil.Altigen, HudSekil.DusmanRengi, 30f);
        }

        static Texture2D Sekil(int n, System.Func<float, float, bool> icinde)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    t.SetPixel(i, j, icinde((i + 0.5f) / n * 2f - 1f, (j + 0.5f) / n * 2f - 1f) ? Color.white : Color.clear);
            t.Apply();
            return t;
        }

        Image Isaret(string ad, Sprite s, Color renk, float boy)
        {
            var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(isaretKoku != null ? isaretKoku : (RectTransform)transform, false);
            rt.sizeDelta = new Vector2(boy, boy);
            var im = go.GetComponent<Image>();
            im.sprite = s;
            im.color = renk;
            im.raycastTarget = false;
            return im;
        }

        /// <summary>World (x, z) → position on the map rectangle (local, centred).</summary>
        public Vector2 Harita(Vector3 dunya)
        {
            Vector2 boy = isaretKoku != null ? isaretKoku.rect.size : new Vector2(300f, 300f);
            return new Vector2((dunya.x - merkez.x) / (2f * yariBoy) * boy.x, (dunya.z - merkez.z) / (2f * yariBoy) * boy.y);
        }

        /// <summary>Relief map of the square (also the ground of the Lab 12 hit map).</summary>
        public static Texture2D HaritaCiz(Vector3 merkez, float yariBoy, int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Terrain arazi = Terrain.activeTerrain;
            float hucre = 2f * yariBoy / n;
            var h = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = new Vector3(merkez.x - yariBoy + (i + 0.5f) * hucre, 0f, merkez.z - yariBoy + (j + 0.5f) * hucre);
                    h[i, j] = arazi != null ? arazi.SampleHeight(p) + arazi.transform.position.y : H.Yukseklik(p.x, p.z);
                }
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float y = h[i, j];
                    Color c;
                    if (y < H.DenizSeviyesi)
                        c = Color.Lerp(new Color(0.22f, 0.42f, 0.55f), new Color(0.08f, 0.2f, 0.36f), Mathf.Clamp01(-y / 30f));
                    else
                    {
                        float dx = h[Mathf.Min(i + 1, n - 1), j] - h[Mathf.Max(i - 1, 0), j];
                        float dz = h[i, Mathf.Min(j + 1, n - 1)] - h[i, Mathf.Max(j - 1, 0)];
                        float golge = Mathf.Clamp(0.75f + (-dx + dz) / (4f * hucre) * 0.9f, 0.35f, 1.15f);
                        c = y < 4f ? new Color(0.78f, 0.72f, 0.55f)
                            : y < 160f ? new Color(0.38f, 0.47f, 0.28f)
                            : y < 600f ? Color.Lerp(new Color(0.42f, 0.44f, 0.28f), new Color(0.47f, 0.40f, 0.30f), (y - 160f) / 440f)
                            : y < 1100f ? Color.Lerp(new Color(0.47f, 0.40f, 0.30f), new Color(0.58f, 0.56f, 0.53f), (y - 600f) / 500f)
                            : Color.Lerp(new Color(0.58f, 0.56f, 0.53f), new Color(0.88f, 0.88f, 0.9f), (y - 1100f) / 400f);
                        c *= golge;
                    }
                    px[j * n + i] = c;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        Image Sonraki(ref int k)
        {
            if (k == isaretler.Count) isaretler.Add(Isaret("Isaret", HudSekil.Altigen, HudSekil.DusmanRengi, 8f));
            Image im = isaretler[k++];
            im.gameObject.SetActive(true);
            return im;
        }

        /// <summary>A wedge with the fighter at its point, as wide and as long as its vision cone; red while it sees the player.</summary>
        void KoniCiz(int i, DusmanUcagi u)
        {
            AvciAkli a = u.Akil;
            if (koniSekli == null)
            {
                float yarim = a.GorusKonisi * Mathf.Deg2Rad;
                koniSekli = Sprite.Create(Sekil(96, (x, y) => x * x + y * y <= 1f && Mathf.Abs(Mathf.Atan2(x, y)) <= yarim), new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f));
            }
            if (i == koniler.Count)
            {
                koniler.Add(Isaret("Gorus Konisi", koniSekli, Color.white, 10f));
                koniler[i].transform.SetAsFirstSibling();
            }
            Image im = koniler[i];
            im.gameObject.SetActive(a.Simdiki != AvciAkli.Hal.GeriCekil);
            float boy = a.GorusMenzili / yariBoy * (isaretKoku != null ? isaretKoku.rect.width : 300f);
            im.rectTransform.sizeDelta = new Vector2(boy, boy);
            im.rectTransform.anchoredPosition = Harita(u.transform.position);
            Vector3 f = u.transform.forward;
            im.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
            im.color = a.Goruyor ? new Color(1f, 0.25f, 0.2f, 0.38f) : new Color(1f, 0.95f, 0.5f, 0.25f);
        }

        void Update()
        {
            if (Time.timeScale > 0f && tus.WasPressedThisFrame())
                Acik = !acik;
            if (!acik || ucakIsareti == null)
                return;

            Vector3 up = ucus != null ? ucus.transform.position : Vector3.zero;
            ucakIsareti.rectTransform.anchoredPosition = Harita(up);
            float yon = ucus != null ? Mathf.Atan2(ucus.transform.forward.x, ucus.transform.forward.z) * Mathf.Rad2Deg : 0f;
            ucakIsareti.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -yon);
            ucakIsareti.transform.SetAsLastSibling();

            int k = 0, koni = 0;
            if (filo != null)
            {
                foreach (CikarmaGemisi g in filo.Gemiler)
                {
                    if (g == null || !g.gameObject.activeInHierarchy) continue;
                    Image im = Sonraki(ref k);
                    float boy = g.KiyidaMi ? 17f + 4f * Mathf.Sin(Time.time * 6f) : 17f;
                    im.rectTransform.sizeDelta = new Vector2(boy, boy);
                    Color c = HudSekil.DusmanRengi;
                    c.a = g.Tehdit ? 1f : 0.45f;
                    im.color = c;
                    im.rectTransform.anchoredPosition = Harita(g.transform.position);
                }
                foreach (CikarmaTanki t in filo.Karadakiler)
                {
                    if (t == null) continue;
                    Image im = Sonraki(ref k);
                    im.rectTransform.sizeDelta = new Vector2(8f, 8f);
                    im.color = HudSekil.DusmanRengi;
                    im.rectTransform.anchoredPosition = Harita(t.transform.position);
                }
            }
            if (koruma != null)
                foreach (DusmanUcagi u in koruma.Ucaklar)
                {
                    if (u == null || !u.gameObject.activeInHierarchy || !u.Aktif) continue;
                    Image im = Sonraki(ref k);
                    im.rectTransform.sizeDelta = new Vector2(13f, 13f);
                    im.color = HudSekil.DusmanRengi;
                    im.rectTransform.anchoredPosition = Harita(u.transform.position);
                    if (u.Akil != null) KoniCiz(koni++, u);
                }
            for (int i = koni; i < koniler.Count; i++) koniler[i].gameObject.SetActive(false);
            GorunenIsaret = k;
            for (int i = k; i < isaretler.Count; i++) isaretler[i].gameObject.SetActive(false);

            var secili = nisan != null ? nisan.Secili : null;
            bool hedefVar = secili != null && secili.Canli;
            hedefIsareti.gameObject.SetActive(hedefVar);
            rota.gameObject.SetActive(hedefVar);
            string satir;
            if (hedefVar)
            {
                Vector2 a = Harita(up), hh = Harita(secili.Nokta);
                hedefIsareti.rectTransform.anchoredPosition = hh;
                Vector2 d = hh - a;
                rota.rectTransform.anchoredPosition = (a + hh) * 0.5f;
                rota.rectTransform.sizeDelta = new Vector2(2f, d.magnitude);
                rota.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
                satir = $"HEDEF {secili.Ad}  {nisan.Mesafe / 1000f:F1} km\n{nisan.Durum}";
            }
            else if (gorev != null && gorev.Simdiki == KartalGecidiGorevi.Asama.Yaklasma)
                satir = $"KARTAL KOYU  {gorev.KoyUzakligi / 1000f:F1} km — geçidi izle";
            else
                satir = "Hedef yok — koyu izle";
            if (bilgi != null) bilgi.text = satir;
        }
    }
}
