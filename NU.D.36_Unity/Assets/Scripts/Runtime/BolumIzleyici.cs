using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NU36
{
    /// <summary>
    /// Lab 12 (Hafta 12): watches the five chapters from outside. One persistent object, made when the game starts; in every
    /// chapter scene it subscribes to the aircraft and the mission that are there, so no scene had to be changed.
    /// <list type="bullet">
    /// <item>writes the flight log (<see cref="OlayKaydi"/>): take-off, hits, bombs, targets, end of the chapter;</item>
    /// <item>hands the result to the campaign (<see cref="Ilerleme"/>) and shows the reputation gained for a few seconds.</item>
    /// </list>
    /// A flight left before its end (pause menu, restart, quit) is logged as "yarida" and brings no reputation.
    /// </summary>
    public class BolumIzleyici : MonoBehaviour
    {
        const float KalkisBekleme = 1f;   // s in the air before it counts as a take-off (not a bump on the runway)
        const float BildirimSuresi = 6f;

        public static BolumIzleyici Tek { get; private set; }
        /// <summary>Nothing is logged or stored (frame-time measurement).</summary>
        public static bool Kapali { get; set; }

        /// <summary>Raised with the result and the reputation gained after a chapter has ended and was stored.</summary>
        public static event Action<BolumSonucu, int> BolumBitti;

        readonly List<Action> birak = new List<Action>();   // unsubscribes from the current scene
        int bolum;
        bool bitti, yerdeydi, kalkisYazildi;
        float baslangic, havaZamani = -1f;
        Vector3 sonKonum, havaKonumu;
        int sonCan, avciIsabeti;
        Transform ucak;
        Saglik can;
        InisAlgilayici algilayici;
        Makineli makineli;
        BombaYuku yuk;
        Func<float> oran;        // share of the targets done
        Func<string> ekBilgi;    // chapter-specific numbers for the last line
        Text bildirim;
        float bildirimSonu;

        /// <summary>Chapter being watched (0 = none).</summary>
        public int Bolum => bolum;
        public bool Bitti => bitti;
        public string Bildirim => bildirim != null && bildirim.enabled ? bildirim.text : "";
        float Zaman => Time.time - baslangic;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Sifirla() { Tek = null; Kapali = false; BolumBitti = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Olustur()
        {
            if (Tek != null) return;
            var go = new GameObject("Bolum Izleyici (kalici)");
            DontDestroyOnLoad(go);
            Tek = go.AddComponent<BolumIzleyici>();
            Tek.Izle(SceneManager.GetActiveScene());
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += Yuklendi;
            SceneManager.sceneUnloaded += Bosaldi;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= Yuklendi;
            SceneManager.sceneUnloaded -= Bosaldi;
        }

        void OnApplicationQuit() => Birak();

        void Yuklendi(Scene s, LoadSceneMode mod)
        {
            if (mod == LoadSceneMode.Single) Izle(s);
        }

        void Bosaldi(Scene s) => Birak();

        /// <summary>Ends the watch of the current flight; one that was not over is logged as left.</summary>
        void Birak()
        {
            if (bolum > 0 && !bitti) SonuYaz("yarida", "", 0);
            foreach (Action a in birak) a();
            birak.Clear();
            bolum = 0;
            ucak = null;
            can = null;
            algilayici = null;
            makineli = null;
            yuk = null;
            oran = null;
            ekBilgi = null;
        }

        void Izle(Scene s)
        {
            Birak();
            if (bildirim != null) bildirim.enabled = false;   // belongs to the flight before
            int no = Sefer.BolumNo(s.name);
            var ucus = no > 0 && !Kapali ? FindAnyObjectByType<UcusKontrol>() : null;
            if (ucus == null) return;

            bolum = no;
            bitti = kalkisYazildi = false;
            baslangic = Time.time;
            avciIsabeti = 0;
            ucak = ucus.transform;
            sonKonum = ucak.position;
            OlayKaydi.UcusBasladi();

            if (ucus.TryGetComponent(out algilayici)) yerdeydi = algilayici.Yerde;
            else yerdeydi = false;
            havaZamani = yerdeydi ? -1f : 0f;
            havaKonumu = sonKonum;

            if (ucus.TryGetComponent(out can))
            {
                Saglik c = can;
                sonCan = c.Can;
                c.CanDegisti += CanDegisti;
                birak.Add(() => c.CanDegisti -= CanDegisti);
            }
            ucus.TryGetComponent(out makineli);
            if (ucus.TryGetComponent(out yuk))
            {
                BombaYuku y = yuk;
                y.BombaBirakildi += BombaBirakildi;
                birak.Add(() => y.BombaBirakildi -= BombaBirakildi);
            }
            switch (no)
            {
                case 1: Kesif(FindAnyObjectByType<GorevYoneticisi>()); break;
                case 2: SinirHatti(FindAnyObjectByType<SeviyeYoneticisi>()); break;
                case 3: Gece(FindAnyObjectByType<GeceGorevi>()); break;
                case 4: KursunDaglari(FindAnyObjectByType<KursunDaglariGorevi>()); break;
                case 5: KartalGecidi(FindAnyObjectByType<KartalGecidiGorevi>()); break;
            }
        }

        // ------------------------------------------------------------------ the five missions

        void Kesif(GorevYoneticisi g)
        {
            if (g == null) return;
            void Toplandi(KesifHedefi h) => Yaz(OlayKaydi.Hedef, h.transform.position, 1f, "tur=kesif");
            void Tamam() => Bitir(true, "üsse dönüldü");
            void Basarisiz(string neden) => Bitir(false, neden);
            foreach (KesifHedefi h in g.Hedefler)
            {
                if (h == null) continue;
                KesifHedefi k = h;
                k.Toplandi += Toplandi;
                birak.Add(() => k.Toplandi -= Toplandi);
            }
            g.GorevTamamlandi += Tamam;
            g.GorevBasarisiz += Basarisiz;
            birak.Add(() => { g.GorevTamamlandi -= Tamam; g.GorevBasarisiz -= Basarisiz; });
            oran = () => Bol(g.ZorunluSayisi - g.Kalan, g.ZorunluSayisi);
        }

        void SinirHatti(SeviyeYoneticisi s)
        {
            if (s == null) return;
            void Imha(MuhimmatMevzii m) => Yaz(OlayKaydi.Hedef, m.transform.position, 1f, "tur=mevzi");
            foreach (MuhimmatMevzii m in FindObjectsByType<MuhimmatMevzii>(FindObjectsInactive.Include))
            {
                MuhimmatMevzii k = m;
                k.ImhaEdildi += Imha;
                birak.Add(() => k.ImhaEdildi -= Imha);
            }
            s.SeviyeBitti += Bitir;
            birak.Add(() => s.SeviyeBitti -= Bitir);
            oran = () => Bol(s.ImhaSayisi, s.MevziSayisi);
        }

        void Gece(GeceGorevi g)
        {
            if (g == null) return;
            void Yikildi(Yikilabilir y) => Yaz(OlayKaydi.Hedef, y.transform.position, 1f, "tur=" + y.GorunenAd);
            g.HedefYikildi += Yikildi;
            g.GorevBitti += Bitir;
            birak.Add(() => { g.HedefYikildi -= Yikildi; g.GorevBitti -= Bitir; });
            oran = () => g.HedefTamam ? 1f : 0.5f * Bol(g.YikilanHedef, g.ToplamHedef);   // the bridge is the mission
        }

        void KursunDaglari(KursunDaglariGorevi g)
        {
            if (g == null) return;
            void Sustu(Susturulabilir s) => Yaz(OlayKaydi.Hedef, s.transform.position, 1f, "tur=" + s.Tur);
            void Asama(KursunDaglariGorevi.Asama a)
            {
                if (g.Bitti) Bitir(!g.Basarisiz, a.ToString());
            }
            Susturulabilir.HerhangiSusturuldu += Sustu;
            g.AsamaDegisti += Asama;
            birak.Add(() => { Susturulabilir.HerhangiSusturuldu -= Sustu; g.AsamaDegisti -= Asama; });
            oran = () => Bol(g.Susturulan, g.ToplamKaynak);
        }

        void KartalGecidi(KartalGecidiGorevi g)
        {
            if (g == null) return;
            CikarmaFilosu f = g.Filo;
            KorumaUcuslari k = g.Koruma;
            void Asama(KartalGecidiGorevi.Asama a)
            {
                if (g.Bitti) Bitir(!g.Basarisiz, a.ToString());
            }
            g.AsamaDegisti += Asama;
            birak.Add(() => g.AsamaDegisti -= Asama);
            if (f != null)
            {
                void Durdu(CikarmaGemisi s) => Yaz(OlayKaydi.Hedef, s.transform.position, 1f, "tur=gemi");
                void Karada(CikarmaTanki t, int toplam) => Yaz(OlayKaydi.TankKarada, t.transform.position, toplam);
                f.GemiDurdu += Durdu;
                f.TankKarada += Karada;
                birak.Add(() => { f.GemiDurdu -= Durdu; f.TankKarada -= Karada; });
                oran = () => Bol(f.Durdurulan, f.ToplamGemi);
            }
            if (k != null)
            {
                void Dustu(DusmanUcagi u) => Yaz(OlayKaydi.Hedef, u.transform.position, 1f, "tur=avci");
                k.Dusuruldu += Dustu;
                birak.Add(() => k.Dusuruldu -= Dustu);
            }
            ekBilgi = () =>
            {
                int atis = 0;
                if (k != null)
                    foreach (DusmanUcagi u in k.Ucaklar)
                        if (u != null) atis += u.AtisSayisi;
                return $";avci_atis={atis};avci_isabet={avciIsabeti};dusurulen={(k != null ? k.Dusurulen : 0)}" +
                       $";gemi_durdurulan={(f != null ? f.Durdurulan : 0)};karada_tank={g.KaradakiTank}";
            };
        }

        static float Bol(int a, int b) => b > 0 ? (float)a / b : 0f;

        // ------------------------------------------------------------------ events

        void Yaz(string olay, Vector3 konum, float deger = 0f, string ayrinti = "")
        {
            if (bolum > 0 && !bitti) OlayKaydi.Yaz(bolum, Zaman, olay, konum, deger, ayrinti);
        }

        void CanDegisti(int yeni)
        {
            int hasar = sonCan - yeni;
            sonCan = yeni;
            if (hasar <= 0 || ucak == null) return;
            string kaynak = string.IsNullOrEmpty(can.SonVuran) ? "diger" : can.SonVuran;
            if (kaynak == Mermi.KaynakAvci) avciIsabeti++;
            KalkisiYaz();
            Yaz(OlayKaydi.Vurulma, ucak.position, hasar, $"kaynak={kaynak};can={yeni}");
        }

        void BombaBirakildi(Bomba b)
        {
            Yaz(OlayKaydi.Bomba, b.transform.position, yuk != null ? yuk.Kalan : 0, b.Gudumlu ? "gudumlu=1" : "gudumlu=0");
            b.Patlayinca += (_, nokta) => Yaz(OlayKaydi.BombaPatladi, nokta, Patlama.SonHasar);
        }

        void Update()
        {
            if (bildirim != null && bildirim.enabled && Time.unscaledTime > bildirimSonu) bildirim.enabled = false;
            if (bolum == 0 || ucak == null) return;
            sonKonum = ucak.position;
            if (algilayici != null && algilayici.Yerde != yerdeydi)
            {
                yerdeydi = algilayici.Yerde;
                kalkisYazildi = false;
                havaZamani = yerdeydi ? -1f : Zaman;
                havaKonumu = sonKonum;
            }
            if (havaZamani >= 0f && Zaman - havaZamani >= KalkisBekleme) KalkisiYaz();
        }

        /// <summary>The take-off line, with the time and place the wheels left the ground (air start: the start point).</summary>
        void KalkisiYaz()
        {
            if (kalkisYazildi || havaZamani < 0f) return;
            kalkisYazildi = true;
            if (bolum > 0 && !bitti)
                OlayKaydi.Yaz(bolum, havaZamani, OlayKaydi.Kalkis, havaKonumu, 0f, havaZamani <= 0f ? "havada" : "pistten");
        }

        // ------------------------------------------------------------------ the end

        void Bitir(bool basari, string neden)
        {
            if (bolum == 0 || bitti) return;
            var s = new BolumSonucu
            {
                Bolum = bolum, Basari = basari, Neden = neden, Sure = Zaman,
                Oran = oran != null ? Mathf.Clamp01(oran()) : 0f,
                CanYuzdesi = can != null ? 100f * can.Can / Mathf.Max(1, can.BaslangicCani) : 100f,
            };
            SonuYaz(basari ? "tamam" : "basarisiz", neden, Sefer.Itibar(s));
            int kazanc = Ilerleme.Isle(s, out int acilan);
            BildirimGoster(BildirimYazisi(s, kazanc, acilan));
            BolumBitti?.Invoke(s, kazanc);
        }

        void SonuYaz(string sonuc, string neden, int itibar)
        {
            KalkisiYaz();
            string ayrinti = string.Format(CultureInfo.InvariantCulture,
                "sonuc={0};neden={1};sure={2:F0};can={3};oran={4:F2};oyuncu_atis={5};bomba={6}",
                sonuc, neden, Zaman, can != null ? can.Can : sonCan, oran != null ? Mathf.Clamp01(oran()) : 0f,
                makineli != null ? makineli.AtisSayisi : 0, yuk != null ? yuk.BirakilanSayisi : 0);
            Yaz(OlayKaydi.BolumSonu, ucak != null ? ucak.position : sonKonum, itibar, ayrinti + ekBilgi?.Invoke());
            bitti = true;
        }

        public static string BildirimYazisi(BolumSonucu s, int kazanc, int acilan)
        {
            string yazi = kazanc > 0
                ? $"+{kazanc} İTİBAR  ·  TOPLAM {Ilerleme.Itibar}"
                : $"BU UÇUŞ {Sefer.Itibar(s)} İTİBAR  ·  EN İYİN {Ilerleme.EnIyi(s.Bolum)}";
            return acilan > 0 ? $"{yazi}\nBÖLÜM {acilan} AÇILDI — {MenuArayuzu.Buyuk(Sefer.Bolumler[acilan - 1].Ad)}" : yazi;
        }

        void BildirimGoster(string yazi)
        {
            if (bildirim == null)
            {
                Canvas tuval = MenuArayuzu.Tuval(transform, "Itibar Tuvali", 60);
                bildirim = MenuArayuzu.Metin(MenuArayuzu.Yerlestir(MenuArayuzu.Rt("Itibar", tuval.transform), 0.5f, 0f, 250f, new Vector2(1000f, 80f)),
                    "", 32, TextAnchor.UpperCenter, MenuArayuzu.Krem);
            }
            bildirim.text = yazi;
            bildirim.enabled = true;
            bildirimSonu = Time.unscaledTime + BildirimSuresi;
        }
    }
}
