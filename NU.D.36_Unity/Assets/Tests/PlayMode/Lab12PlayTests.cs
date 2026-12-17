using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using H = NU36.KartalGecidiHaritasi;

namespace NU36.Tests
{
    /// <summary>Lab 12 (Hafta 12 "Denge") in Play Mode: the flight log of real flights, the question before it, the campaign
    /// page and the object pool. Measurements → Logs/lab12/oyun_olcumu.txt.</summary>
    public class Lab12PlayTests
    {
        static readonly StringBuilder Olcum = new StringBuilder();

        [SetUp]
        public void Kur()
        {
            OynanisOrtami.Temizle();
            OlayKaydi.YeniOyuncu();
            OlayKaydi.Izin = true;
        }

        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            OlayKaydi.Izin = false;
            AnaMenu.DonusuUnut();
            if (DuraklatmaMenusu.Kalici != null) Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
        }

        [OneTimeTearDown]
        public void Yaz()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab12"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "oyun_olcumu.txt"), $"Lab 12 play mode, {System.DateTime.Now:yyyy-MM-dd HH:mm}\n{Olcum}");
        }

        static IEnumerator Yukle(string ad)
        {
            yield return SceneManager.LoadSceneAsync(ad, LoadSceneMode.Single);
            yield return null;
        }

        static List<string[]> Satirlar()
        {
            var l = new List<string[]>();
            if (!Directory.Exists(OlayKaydi.Klasor)) return l;
            foreach (string d in Directory.GetFiles(OlayKaydi.Klasor, "*.csv"))
                using (var f = new StreamReader(new FileStream(d, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))
                    l.AddRange(f.ReadToEnd().Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0 && s != OlayKaydi.Baslik).Select(s => s.Split(',')));
            return l;
        }

        static float Sayi(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static Mermi Vur(Saglik can)
        {
            var d = Object.FindObjectsByType<DusmanUcagi>(FindObjectsInactive.Include).First();
            Mermi on = (Mermi)typeof(DusmanUcagi).GetField("mermiOn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(d);
            Vector3 p = can.transform.position - can.transform.forward * 12f;
            Mermi m = NesneHavuzu.Al(on, p, Quaternion.identity);
            m.Ates(can.transform.forward, 600f, 2, 1 << can.gameObject.layer, true, Taraf.Dusman);
            m.Kaynak = Mermi.KaynakAvci;
            Physics.SyncTransforms();
            Assert.IsTrue(m.Adim(0.04f), "the round reaches the aircraft");
            return m;
        }

        // ---- 1201, 1202 ----------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Flight_InBolum5_IsLogged_WithTimeAndPlace()
        {
            yield return Yukle("Bolum5_KartalGecidi");
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            var gorev = Object.FindAnyObjectByType<KartalGecidiGorevi>();
            var can = ucus.GetComponent<Saglik>();
            var yuk = ucus.GetComponent<BombaYuku>();
            gorev.SahneYukle = _ => { };
            if (ucus.TryGetComponent(out InisAlgilayici a)) a.enabled = false;
            Assert.AreEqual(5, BolumIzleyici.Tek.Bolum);

            // Hit first, at a known place.
            Vector3 yer = H.KoyMerkezi + new Vector3(0f, 250f, 0f);
            ucus.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(Vector3.left));
            ucus.HizAyarla(0f);
            Vur(can);
            Assert.AreEqual(Mermi.KaynakAvci, can.SonVuran);

            // A ship stopped, then a bomb, then shot down.
            float son = Time.time + 20f;
            while (gorev.Filo.Gemiler.Count == 0 && Time.time < son) yield return null;
            CikarmaGemisi gemi = gorev.Filo.Gemiler[0];
            gemi.GetComponent<Saglik>().Vur(1000000);
            Bomba b = yuk.Birak();
            Assert.IsNotNull(b);
            son = Time.time + 25f;
            while (!b.Patladi && Time.time < son)
            {
                ucus.transform.position = yer + Vector3.up * 300f;
                yield return null;
            }
            Assert.IsTrue(b.Patladi);
            can.Vur(1000);
            yield return null;
            Assert.AreEqual(KartalGecidiGorevi.Asama.Vuruldun, gorev.Simdiki);

            List<string[]> l = Satirlar();
            string[] olaylar = l.Select(x => x[5]).ToArray();
            foreach (string o in new[] { OlayKaydi.Kalkis, OlayKaydi.Vurulma, OlayKaydi.Bomba, OlayKaydi.BombaPatladi, OlayKaydi.Hedef, OlayKaydi.BolumSonu })
                CollectionAssert.Contains(olaylar, o);
            foreach (string[] x in l)
            {
                Assert.AreEqual(11, x.Length);
                Assert.AreEqual(OlayKaydi.Oturum, x[1]);
                Assert.AreEqual("5", x[3]);
                Assert.GreaterOrEqual(Sayi(x[4]), 0f);
            }
            string[] v = l.First(x => x[5] == OlayKaydi.Vurulma);
            Assert.AreEqual(yer.x, Sayi(v[6]), 5f);
            Assert.AreEqual(yer.y, Sayi(v[7]), 5f);
            Assert.AreEqual(yer.z, Sayi(v[8]), 5f);
            Assert.AreEqual(2f, Sayi(v[9]));
            StringAssert.Contains("kaynak=avci", v[10]);
            string[] bitis = l.Last();
            Assert.AreEqual(OlayKaydi.BolumSonu, bitis[5]);
            StringAssert.Contains("sonuc=basarisiz;neden=Vuruldun", bitis[10]);
            StringAssert.Contains("avci_isabet=", bitis[10]);
            Assert.AreEqual(1, olaylar.Count(o => o == OlayKaydi.BolumSonu));

            string metin = string.Join("\n", l.Select(x => string.Join(",", x))) + Path.GetFileName(OlayKaydi.Dosya);
            foreach (string ozel in new[] { System.Environment.UserName, System.Environment.MachineName, SystemInfo.deviceName })
                StringAssert.DoesNotContain(ozel, metin);
            Assert.AreEqual(3, Ilerleme.EnIyi(5), "1 of 12 ships: 40 × 1/12");
            StringAssert.Contains("+3 İTİBAR", BolumIzleyici.Tek.Bildirim);
            Olcum.AppendLine($"TEST-1201 one flight: {l.Count} lines ({string.Join(", ", olaylar.Distinct())})");
        }

        [UnityTest]
        public IEnumerator EveryChapter_LogsTakeOff_AndAFlightLeftEarly()
        {
            foreach (Sefer.SeferBolumu b in Sefer.Bolumler)
            {
                yield return Yukle(b.Sahne);
                Assert.AreEqual(b.No, BolumIzleyici.Tek.Bolum);
                float son = Time.time + 1.4f;
                while (Time.time < son) yield return null;
                yield return Yukle("AnaMenu");
                Assert.AreEqual(0, BolumIzleyici.Tek.Bolum);
                List<string[]> l = Satirlar().Where(x => x[3] == b.No.ToString()).ToList();
                var algilayici = l.Any(x => x[5] == OlayKaydi.Kalkis);
                Assert.IsTrue(algilayici || b.Sahne == "Rota07", b.Sahne + ": take-off (Rota07 stands on the runway)");
                StringAssert.Contains("sonuc=yarida", l.Single(x => x[5] == OlayKaydi.BolumSonu)[10], b.Sahne);
            }
            Assert.AreEqual(0, Ilerleme.Itibar, "a flight left early brings nothing");
            Assert.AreEqual(5, Satirlar().Select(x => x[2]).Distinct().Count(), "five flights");
        }

        // ---- 1203 ----------------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator NothingIsLogged_BeforeTheAnswer_AndAfterSwitchingOff()
        {
            OlayKaydi.Izin = null;
            yield return Yukle("AnaMenu");
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            Assert.IsTrue(menu.IzinSoruluyor, "asked before the first flight");
            Assert.IsFalse(menu.Dugme("Basla").IsInteractable(), "the menu waits for the answer");
            OlayKaydi.Yaz(5, 1f, OlayKaydi.Kalkis, Vector3.zero);
            Assert.AreEqual(0, Satirlar().Count);

            menu.Dugme("KayitEvet").onClick.Invoke();
            Assert.IsFalse(menu.IzinSoruluyor);
            Assert.IsTrue(menu.Dugme("Basla").IsInteractable());
            OlayKaydi.Yaz(5, 1f, OlayKaydi.Kalkis, Vector3.zero);
            Assert.AreEqual(1, Satirlar().Count);

            menu.PanelAc(AnaMenu.Panel.Secenekler);
            Assert.AreEqual("OYUN KAYDI: AÇIK", menu.Dugme("Kayit").Yazi);
            menu.Dugme("Kayit").onClick.Invoke();
            Assert.AreEqual("OYUN KAYDI: KAPALI", menu.Dugme("Kayit").Yazi);
            OlayKaydi.Yaz(5, 2f, OlayKaydi.Kalkis, Vector3.zero);
            Assert.AreEqual(1, Satirlar().Count, "off = no line");
            menu.Dugme("Kayit").onClick.Invoke();
            OlayKaydi.Yaz(5, 3f, OlayKaydi.Kalkis, Vector3.zero);
            Assert.AreEqual(2, Satirlar().Count);
            Assert.AreEqual(1, Directory.GetFiles(OlayKaydi.Klasor).Length, "the same file goes on");

            yield return Yukle("AnaMenu");
            Assert.IsFalse(Object.FindAnyObjectByType<AnaMenu>().IzinSoruluyor, "asked once");
        }

        // ---- 1212 ----------------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Campaign_ChapterTwoOpens_AndIsStillOpenAfterARestart()
        {
            yield return Yukle("AnaMenu");
            var menu = Object.FindAnyObjectByType<AnaMenu>();
            var yuklenen = new List<string>();
            menu.SahneYukle = yuklenen.Add;
            menu.Dugme("Sefer").onClick.Invoke();
            Assert.AreEqual(AnaMenu.Panel.Sefer, menu.Acik);
            Assert.IsFalse(menu.Dugme("Sefer_2").interactable);
            StringAssert.Contains("80", menu.SeferDurumYazisi(2));
            menu.SeferAc(2);
            Assert.AreEqual(0, yuklenen.Count, "locked");
            menu.Dugme("Sefer_1").onClick.Invoke();
            Assert.AreEqual("Rota04Hud", yuklenen.Last());

            // The mission of Bölüm 1 done in its own scene.
            yield return Yukle("Rota04Hud");
            var g = Object.FindAnyObjectByType<GorevYoneticisi>();
            Collider ucak = Object.FindAnyObjectByType<UcusKontrol>().GetComponentInChildren<Collider>();
            foreach (KesifHedefi h in g.Hedefler) h.Dene(ucak);
            g.UsseVarildi();
            Assert.IsTrue(g.Tamamlandi);
            Assert.AreEqual(150, Ilerleme.Itibar);
            StringAssert.Contains("BÖLÜM 2 AÇILDI", BolumIzleyici.Tek.Bildirim);
            Assert.AreEqual(g.ZorunluSayisi, Satirlar().Count(x => x[5] == OlayKaydi.Hedef));

            Ilerleme.YenidenOku();   // reads the file again, as after closing and opening the game
            yield return Yukle("AnaMenu");
            menu = Object.FindAnyObjectByType<AnaMenu>();
            Assert.AreEqual(AnaMenu.Panel.Sefer, menu.Acik, "back on the campaign page");
            Assert.AreEqual("İTİBAR  150", menu.SeferItibarYazisi);
            Assert.IsTrue(menu.Dugme("Sefer_2").interactable);
            Assert.IsFalse(menu.Dugme("Sefer_3").interactable);

            // The next tester: two clicks, everything back to the start, asked again, another id.
            string eski = OlayKaydi.Oturum;
            menu.Dugme("YeniOyuncu").onClick.Invoke();
            Assert.AreEqual(150, Ilerleme.Itibar, "the first click only asks");
            menu.Dugme("YeniOyuncu").onClick.Invoke();
            Assert.AreEqual(0, Ilerleme.Itibar);
            Assert.IsTrue(menu.IzinSoruluyor);
            Assert.AreNotEqual(eski, OlayKaydi.Oturum);
        }

        // ---- 1209 ----------------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Rounds_And_Explosions_ComeFromThePool()
        {
            yield return Yukle("Bolum5_KartalGecidi");
            var ucus = Object.FindAnyObjectByType<UcusKontrol>();
            var gorev = Object.FindAnyObjectByType<KartalGecidiGorevi>();
            var mk = ucus.GetComponent<Makineli>();
            var can = ucus.GetComponent<Saglik>();
            gorev.SahneYukle = _ => { };
            if (ucus.TryGetComponent(out InisAlgilayici a)) a.enabled = false;
            can.BaslangicAyarla(100000);
            Vector3 yer = H.KoyMerkezi + new Vector3(0f, 600f, 0f);
            void Poz()
            {
                ucus.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(Vector3.right));
                ucus.HizAyarla(0f);
            }

            // Ten seconds of fire.
            NesneHavuzu.SayaclariSifirla();
            int once = mk.AtisSayisi;
            mk.Tetik = true;
            float son = Time.time + 10f;
            while (Time.time < son) { Poz(); yield return null; }
            mk.Tetik = false;
            int atis = mk.AtisSayisi - once;
            Assert.Greater(atis, 140);
            Assert.Greater(NesneHavuzu.Alinan, 2 * atis - 5, "round and muzzle flash of every shot");
            Assert.Less(NesneHavuzu.Yaratilan, atis / 2, "most are used again");
            Olcum.AppendLine($"TEST-1209 {atis} shots in 10 s: {NesneHavuzu.Alinan} objects taken, {NesneHavuzu.Yaratilan} made");
            son = Time.time + 3f;
            while (Time.time < son) { Poz(); yield return null; }
            int yaratilan = NesneHavuzu.Yaratilan;
            mk.Tetik = true;
            son = Time.time + 2f;
            while (Time.time < son) { Poz(); yield return null; }
            mk.Tetik = false;
            Assert.LessOrEqual(NesneHavuzu.Yaratilan - yaratilan, 6, "a second burst makes (almost) nothing new");

            // The same round again: as new, and it hurts again.
            int c0 = can.Can;
            Mermi m1 = Vur(can);
            Assert.IsFalse(m1.gameObject.activeSelf, "resting, not destroyed");
            Mermi m2 = Vur(can);
            Assert.AreSame(m1, m2);
            Assert.AreEqual(c0 - 4, can.Can);
            NesneHavuzu.Ver(m2.gameObject);
            NesneHavuzu.Ver(m2.gameObject);   // twice back = once
            var on = m1.GetComponent<HavuzUyesi>().On;
            GameObject x = NesneHavuzu.Al(on, yer, Quaternion.identity), y = NesneHavuzu.Al(on, yer, Quaternion.identity);
            Assert.AreNotSame(x, y);
            Assert.AreEqual(0, x.GetComponentInChildren<TrailRenderer>().positionCount, "no trail from the last flight");
            Assert.IsNull(x.GetComponent<Mermi>().Vurdugu);
            NesneHavuzu.Ver(x);
            NesneHavuzu.Ver(y);

            // Explosions: the visual and its smoke.
            var patlamaOn = (Patlama)typeof(Bomba).GetField("patlamaOn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(ucus.GetComponent<BombaYuku>().BombaOn);
            NesneHavuzu.SayaclariSifirla();
            for (int i = 0; i < 4; i++)
            {
                Patlama.Yarat(yer + Vector3.right * 500f, 25f, 0, 0, patlamaOn);
                son = Time.time + 1.2f;
                while (Time.time < son) { Poz(); yield return null; }
                Assert.AreEqual(0, Object.FindObjectsByType<Patlama>(FindObjectsInactive.Exclude).Length, "gone after its time");
            }
            Assert.AreEqual(1, Object.FindObjectsByType<Patlama>(FindObjectsInactive.Include).Length, "one object for four explosions");
            Olcum.AppendLine($"TEST-1209 four explosions: {NesneHavuzu.Alinan} objects taken, {NesneHavuzu.Yaratilan} made (the smoke lasts 40 s)");
        }

        // ---- 1210: the hitch found in the profile (170 ms when a tank came ashore) --------------------------------------------

        [UnityTest]
        public IEnumerator TankPath_IsFoundWithoutAHitch()
        {
            yield return Yukle("Bolum5_KartalGecidi");
            int engel = YolEngeli.Hepsi.Count;
            Assert.Greater(engel, 5);
            Vector3 son = H.ToplanmaYeri(0);
            KiyiYolu.Bul(H.KaraYeri(0f), son);   // grid and first compile
            var sayac = new System.Diagnostics.Stopwatch();
            double enCok = 0;
            foreach (float z in H.SeritZ)
            {
                Vector3 bas = H.KaraYeri(z);
                sayac.Restart();
                List<Vector3> yol = KiyiYolu.Bul(bas, son);
                sayac.Stop();
                enCok = System.Math.Max(enCok, sayac.Elapsed.TotalMilliseconds);
                Assert.IsNotNull(yol);
                // The same rule as before, checked against every obstacle: the way keeps its distance.
                Vector3 p = bas;
                for (int i = 0; i < yol.Count - 1; i++)
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p, yol[i]) / 1.5f));
                    for (int k = i == 0 ? n : 0; k <= n; k++)   // the first stretch may start beside an obstacle
                    {
                        Vector3 q = Vector3.Lerp(p, yol[i], (float)k / n);
                        Assert.GreaterOrEqual(KiyiYolu.EngelUzakligi(q.x, q.z), KiyiYolu.Pay - 0.2f);
                    }
                    p = yol[i];
                }
            }
            Olcum.AppendLine($"TEST-1210 tank path among {engel} obstacles: at most {enCok:F1} ms (editor)");
            Assert.Less(enCok, 40.0, "editor; the player is faster");
        }

        [UnityTest]
        public IEnumerator PooledEffect_PlaysAgain_AndSoundsAreReused()
        {
            yield return Yukle("Bolum5_KartalGecidi");
            var mk = Object.FindAnyObjectByType<Makineli>();
            var alev = (GameObject)typeof(Makineli).GetField("namluAlevi", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(mk);
            Vector3 p = Camera.main.transform.position + Camera.main.transform.forward * 20f;
            GameObject ilk = NesneHavuzu.Al(alev, p, Quaternion.identity);
            for (int tur = 0; tur < 3; tur++)
            {
                var ps = ilk.GetComponent<ParticleSystem>();
                int enCok = 0;
                float son = Time.time + 5f;
                while (ilk.activeSelf && Time.time < son)
                {
                    enCok = Mathf.Max(enCok, ps.particleCount);
                    yield return null;
                }
                Assert.IsFalse(ilk.activeSelf, "back by itself when it has burnt out");
                Assert.Greater(enCok, 0, $"visible in round {tur + 1}");
                Assert.AreSame(ilk, NesneHavuzu.Al(alev, p, Quaternion.identity));
            }

            AudioSource s1 = SesBankasi.Cal(SesBankasi.Uyari, p), s2 = SesBankasi.Cal(SesBankasi.Uyari, p);
            Assert.AreNotSame(s1, s2, "two at once need two sources");
            float bit = Time.time + 0.7f;
            while (Time.time < bit) yield return null;
            AudioSource s3 = SesBankasi.Cal(SesBankasi.Uyari, p, 0.5f);
            Assert.IsTrue(s3 == s1 || s3 == s2, "a finished source is used again");
        }
    }
}
