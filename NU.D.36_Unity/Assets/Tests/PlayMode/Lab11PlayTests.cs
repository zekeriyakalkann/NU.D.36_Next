using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 11 (Hafta 11, Kokpit) in Play Mode, in the Bölüm 5 scene; the worksheet items of Documentation/Lab11_Plan.md
    /// (TEST-1101 … 1110). Measurements → Logs/lab11/oyun_olcumu.txt. The player's stored settings are put back afterwards.
    /// </summary>
    public class Lab11PlayTests
    {
        const string Sahne = "Bolum5_KartalGecidi";
        static readonly string[] Anahtarlar = { OyunAyarlari.MuzikAnahtari, OyunAyarlari.EfektAnahtari, OyunAyarlari.SarsintiAnahtari, OyunAyarlari.SesAnahtari };
        readonly Dictionary<string, float> eski = new Dictionary<string, float>();
        static readonly StringBuilder Olcum = new StringBuilder();

        UcusKontrol ucus;
        KorumaUcuslari koruma;
        CikarmaFilosu filo;
        KartalGecidiGorevi gorev;
        Bolum5Hud hud;
        ArkaUyarisi uyari;
        EkranSarsintisi sarsinti;
        Muzik muzik;
        DuraklatmaMenusu menu;

        [SetUp]
        public void AyarlariSakla()
        {
            eski.Clear();
            foreach (string a in Anahtarlar)
                if (PlayerPrefs.HasKey(a)) eski[a] = PlayerPrefs.GetFloat(a);
            foreach (string a in Anahtarlar) PlayerPrefs.DeleteKey(a);
        }

        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            foreach (string a in Anahtarlar)
                if (eski.TryGetValue(a, out float v)) PlayerPrefs.SetFloat(a, v);
                else PlayerPrefs.DeleteKey(a);
            PlayerPrefs.Save();
            AudioListener.volume = 1f;
            CikarmaFilosu.SonrakiTohum = null;
        }

        [OneTimeTearDown]
        public void Yaz()
        {
            if (Olcum.Length == 0) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab11"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "oyun_olcumu.txt"), $"Lab 11 play mode, {System.DateTime.Now:yyyy-MM-dd HH:mm}\n" + Olcum);
        }

        IEnumerator Yukle()
        {
            CikarmaFilosu.SonrakiTohum = 48213;
            yield return SceneManager.LoadSceneAsync(Sahne, LoadSceneMode.Single);
            ucus = Object.FindAnyObjectByType<UcusKontrol>();
            koruma = Object.FindAnyObjectByType<KorumaUcuslari>();
            filo = Object.FindAnyObjectByType<CikarmaFilosu>();
            gorev = Object.FindAnyObjectByType<KartalGecidiGorevi>();
            hud = Object.FindAnyObjectByType<Bolum5Hud>();
            uyari = Object.FindAnyObjectByType<ArkaUyarisi>();
            sarsinti = Object.FindAnyObjectByType<EkranSarsintisi>();
            muzik = Object.FindAnyObjectByType<Muzik>();
            menu = Object.FindObjectsByType<DuraklatmaMenusu>(FindObjectsSortMode.None).Single(m => !m.KaliciMi);
            gorev.SahneYukle = _ => { };
            if (ucus.TryGetComponent(out InisAlgilayici a)) a.enabled = false;
            foreach (var c in ucus.GetComponentsInChildren<CarpismaAlgilayici>()) c.enabled = false;
            ucus.GetComponent<Bolum4Nisan>().Yardim = false;
            ucus.GetComponent<Saglik>().BaslangicAyarla(100000);
            yield return null;
            yield return null;
        }

        /// <summary>Holds the player at a place with the nose in a direction while <paramref name="dur"/> is false.</summary>
        IEnumerator Tut(System.Func<(Vector3 yer, Vector3 bak)> poz, System.Func<bool> dur, float sure)
        {
            float bitis = Time.time + sure;
            while (!dur() && Time.time < bitis)
            {
                var (yer, bak) = poz();
                ucus.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(bak));
                ucus.HizAyarla(0f);
                Physics.SyncTransforms();
                yield return null;
            }
        }

        static readonly (Vector3, Vector3) Uzak = (new Vector3(-2600f, 700f, 0f), Vector3.right);

        // ---- 1103, 1104: "arkanda avcı", text and sound ---------------------------------------------------------------

        [UnityTest]
        public IEnumerator FighterBehind_TextAndTone_TextStaysWithTheSoundOff()
        {
            yield return Yukle();
            DusmanUcagi u = koruma.Ucaklar[0];
            koruma.Ucaklar[1].gameObject.SetActive(false);
            yield return Tut(() => Uzak, () => false, 0.5f);
            Assert.IsFalse(uyari.Gorunuyor, "no fighter near");
            Assert.AreEqual(0, uyari.CalinanSes);

            // Ahead of the player, then beside it: no warning. (The player flies behind the fighter.)
            (Vector3, Vector3) Pesinde() => (u.transform.position - u.transform.forward * 400f, u.transform.forward);
            yield return Tut(Pesinde, () => uyari.Gorunuyor, 2f);
            Assert.IsFalse(uyari.Gorunuyor, "a fighter ahead is not behind");
            yield return Tut(() => (u.transform.position + u.transform.right * 400f, u.transform.forward), () => uyari.Gorunuyor, 1f);
            Assert.IsFalse(uyari.Gorunuyor, "beside");

            // Behind the player: text at once, tones.
            (Vector3, Vector3) Onunde() => (u.transform.position + u.transform.forward * 400f, u.transform.forward);
            float t0 = Time.time;
            yield return Tut(Onunde, () => uyari.Gorunuyor, 2f);
            float gecikme = Time.time - t0;
            Assert.IsTrue(uyari.Gorunuyor);
            StringAssert.Contains("ARKANDA AVCI", uyari.SonYazi);
            Assert.AreEqual(1f, uyari.GetComponent<AudioSource>().volume);
            t0 = Time.time;
            yield return Tut(Onunde, () => uyari.CalinanSes >= 3, 5f);
            Assert.GreaterOrEqual(uyari.CalinanSes, 3, "the tone repeats");
            float aralik = (Time.time - t0) / 2f;
            Assert.IsTrue(uyari.GetComponent<AudioSource>().isPlaying, "sounding");

            // Behind and to the left / right: arrow on that side.
            yield return Tut(() => (u.transform.position + Quaternion.Euler(0f, 35f, 0f) * u.transform.forward * 400f, u.transform.forward), () => false, 0.2f);
            StringAssert.StartsWith("<<", uyari.SonYazi, "it is behind on the left");
            yield return Tut(() => (u.transform.position + Quaternion.Euler(0f, -35f, 0f) * u.transform.forward * 400f, u.transform.forward), () => false, 0.2f);
            StringAssert.EndsWith(">>", uyari.SonYazi, "it is behind on the right");

            // Effects off: no tone any more, the text stays. The same with the master volume at zero.
            OyunAyarlari.EfektSesi = 0f;
            int once = uyari.CalinanSes;
            yield return Tut(Onunde, () => !uyari.Gorunuyor, 2.5f);
            Assert.IsTrue(uyari.Gorunuyor, "worksheet: the text also with the sound off");
            Assert.AreEqual(once, uyari.CalinanSes, "silent");
            OyunAyarlari.EfektSesi = 1f;
            OyunAyarlari.Ses = 0f;
            Assert.AreEqual(0f, AudioListener.volume);
            yield return Tut(Onunde, () => !uyari.Gorunuyor, 1f);
            Assert.IsTrue(uyari.Gorunuyor, "also with the master volume at zero");

            // It is gone when the fighter is far away, and a withdrawing fighter does not warn.
            yield return Tut(() => Uzak, () => !uyari.Gorunuyor, 1f);
            Assert.IsFalse(uyari.Gorunuyor);
            u.Saglik.Vur(70, HasarTuru.Mermi, Taraf.Dost);
            yield return Tut(Onunde, () => false, 0.3f);
            Assert.AreEqual(AvciAkli.Hal.GeriCekil, u.Akil.Simdiki);
            Assert.IsFalse(uyari.Gorunuyor, "a withdrawing fighter is no threat");
            Olcum.AppendLine($"TEST-1103 warning {gecikme:F2} s after the fighter was 400 m behind; ahead, beside and withdrawing: none");
            Olcum.AppendLine($"TEST-1104 tone every {aralik:F2} s at 400 m; effects at 0 or master at 0: text stays");
        }

        // ---- 1105, 1109: shake ----------------------------------------------------------------------------------------------

        IEnumerator SarsintiOlc(System.Action<float, float> sonuc, System.Func<(Vector3, Vector3)> poz)
        {
            float enCok = 0f, son = Time.time, bas = Time.time;
            yield return Tut(poz, () =>
            {
                if (sarsinti.SonAci > 0f) { enCok = Mathf.Max(enCok, sarsinti.SonAci); son = Time.time; }
                return false;
            }, 1.5f);
            sonuc(enCok, son - bas);
        }

        [UnityTest]
        public IEnumerator Shake_OnBombHitAndOnBeingHit_NotOnAMiss_ReducedOrOffBySetting()
        {
            yield return Yukle();
            foreach (DusmanUcagi u in koruma.Ucaklar) u.gameObject.SetActive(false);
            CikarmaGemisi g = filo.SeritGemisi(0);
            (Vector3, Vector3) Ustunde() => (g.transform.position + new Vector3(0f, 250f, 60f), Vector3.right);
            yield return Tut(Ustunde, () => false, 0.5f);
            var yuk = ucus.GetComponent<BombaYuku>();
            yuk.BirakmaTavani = 0f;

            IEnumerator Birak(System.Func<Vector3> nereye)
            {
                Bomba b = yuk.Birak();
                Assert.IsNotNull(b);
                b.Gudumle(nereye);
                yield return Tut(Ustunde, () => b == null || b.Patladi, 8f);
                Assert.IsTrue(b == null || b.Patladi, "it arrived");
            }

            // A miss, far out at sea.
            Vector3 bos = g.transform.position + new Vector3(260f, 0f, 260f);
            bos.y = 0f;
            yield return Birak(() => bos);
            Assert.AreEqual(0, Patlama.SonHasar);
            float aci = 0f, sure = 0f;
            yield return SarsintiOlc((a, s) => { aci = a; sure = s; }, Ustunde);
            Assert.AreEqual(0f, aci, "a miss does not shake");

            // A hit on the ship.
            int can = g.GetComponent<Saglik>().Can;
            yield return Birak(() => g.transform.position + Vector3.up * 2f);
            Assert.Greater(Patlama.SonHasar, 0);
            Assert.Less(g.GetComponent<Saglik>().Can, can);
            yield return SarsintiOlc((a, s) => { aci = a; sure = s; }, Ustunde);
            Assert.Greater(aci, 0.4f, "bomb hit: the view trembles");
            Assert.Less(sure, 1f, "for a short moment");
            float bombaAci = aci, bombaSure = sure;

            // The aircraft is hit; the trembling view still looks at the aircraft (the follow camera is not disturbed).
            var saglik = ucus.GetComponent<Saglik>();
            saglik.Vur(2);
            yield return SarsintiOlc((a, s) => { aci = a; sure = s; }, Ustunde);
            Assert.Greater(aci, 0.15f, "hit: the view trembles");
            Assert.Less(sure, 1f);
            float vurAci = aci;
            Transform cam = sarsinti.transform;
            Assert.Less(Vector3.Angle(cam.forward, ucus.transform.position - cam.position), 1f, "back on the aircraft");

            // Reduced: half the strength (the tremble itself is noise, so the strength is compared); off: nothing.
            float yarim = 0f, tam = 0f;
            foreach (float ayar in new[] { 1f, 0.5f })
            {
                OyunAyarlari.Sarsinti = ayar;
                sarsinti.Sars(1f);
                float guc = 0f;
                yield return Tut(Ustunde, () => { guc = Mathf.Max(guc, sarsinti.SonGuc); return false; }, 1.5f);
                if (ayar == 1f) tam = guc; else yarim = guc;
            }
            Assert.AreEqual(1f, tam, 1e-3f);
            Assert.AreEqual(0.5f, yarim, 1e-3f, "half");
            OyunAyarlari.Sarsinti = 0f;
            saglik.Vur(2);
            sarsinti.Sars(1f);
            yield return SarsintiOlc((a, s) => aci = a, Ustunde);
            Assert.AreEqual(0f, aci, "off: the view stays still");
            Olcum.AppendLine($"TEST-1105 bomb hit: at most {bombaAci:F2}°, over after {bombaSure:F2} s; aircraft hit: {vurAci:F2}°; miss: 0°");
            Olcum.AppendLine($"TEST-1109 at 50 %: {yarim / tam * 100f:F0} % of the full strength; off: 0°");
        }

        // ---- 1101, 1102, 1106: numbers on the HUD, gun sight, sounds ------------------------------------------------------

        [UnityTest]
        public IEnumerator Hud_HealthRoundsBombs_SightOnTheGunLine_SoundsAndEnginePitch()
        {
            yield return Yukle();
            foreach (DusmanUcagi u in koruma.Ucaklar) u.gameObject.SetActive(false);
            (Vector3, Vector3) Poz() => (new Vector3(1700f, 400f, 0f), Vector3.right);
            var mk = ucus.GetComponent<Makineli>();
            var yuk = ucus.GetComponent<BombaYuku>();
            yuk.BirakmaTavani = 0f;
            yield return Tut(Poz, () => false, 0.5f);
            StringAssert.Contains("CAN  %100", hud.SonDurum);
            StringAssert.Contains($"MERMİ {mk.Kapasite}", hud.SonDurum);
            StringAssert.Contains($"BOMBA {yuk.Kapasite}", hud.SonDurum);
            var savas = Object.FindAnyObjectByType<SavasSesleri>();
            int sesOnce = savas.CalinanSes;
            mk.Ates();
            yield return Tut(Poz, () => false, 0.1f);
            Assert.Greater(savas.CalinanSes, sesOnce, "gun sound");
            sesOnce = savas.CalinanSes;
            Bomba b = yuk.Birak();
            yield return Tut(Poz, () => b == null || b.Patladi, 20f);
            yield return Tut(Poz, () => false, 0.1f);
            Assert.Greater(savas.CalinanSes, sesOnce, "explosion sound");
            ucus.GetComponent<Saglik>().Vur(50000);
            yield return Tut(Poz, () => false, 0.1f);
            StringAssert.Contains("CAN  %50", hud.SonDurum);
            StringAssert.Contains($"MERMİ {mk.Kapasite - 1}", hud.SonDurum);
            StringAssert.Contains($"BOMBA {yuk.Kapasite - 1}", hud.SonDurum);

            // The sight lies on the line of the guns, in the middle part of the view.
            OyunAyarlari.Sarsinti = 0f;
            yield return Tut(Poz, () => false, 1f);
            Assert.IsTrue(hud.NisangahGorunuyor);
            Vector3 s = Camera.main.WorldToScreenPoint(ucus.transform.position + ucus.transform.forward * 600f);
            Vector3 n = hud.Nisangah.rectTransform.position;   // overlay canvas: pixels
            Assert.Less(Vector2.Distance(s, n), 3f, "on the gun line");
            Assert.That(n.x / Screen.width, Is.InRange(0.4f, 0.6f));
            Assert.That(n.y / Screen.height, Is.InRange(0.3f, 0.8f));

            // Engine: higher pitch with more throttle.
            var motor = ucus.GetComponent<MotorSesi>();
            ucus.GazAyarla(0.1f);
            yield return Tut(Poz, () => false, 0.2f);
            float az = motor.Frekans;
            ucus.GazAyarla(1f);
            yield return Tut(Poz, () => false, 0.2f);
            float cok = motor.Frekans;
            Assert.Greater(cok, az * 1.2f, "the pitch follows the throttle");
            Assert.Greater(motor.Ses, 0f);
            float tamSes = motor.Ses;
            OyunAyarlari.EfektSesi = 0.5f;
            yield return Tut(Poz, () => false, 0.1f);
            Assert.AreEqual(tamSes * 0.5f, motor.Ses, 1e-3f, "effects volume reaches the engine");
            AudioSource kaynak = SesBankasi.Cal(SesBankasi.Patlama, Vector3.zero, 0.8f);
            Assert.AreEqual(0.4f, kaynak.volume, 1e-3f, "and the guns and explosions");
            foreach (AudioClip c in new[] { SesBankasi.Uyari, SesBankasi.Mermi, SesBankasi.Patlama })
            {
                var v = new float[c.samples];
                c.GetData(v, 0);
                Assert.Greater(v.Max(x => Mathf.Abs(x)), 0.5f, c.name + " is not silent");
            }
            Olcum.AppendLine($"TEST-1102 gun sight {Vector2.Distance(s, n):F1} px off the gun line, at ({n.x / Screen.width:F2}, {n.y / Screen.height:F2}) of a {Screen.width}×{Screen.height} view");
            Olcum.AppendLine($"TEST-1106 engine {az:F0} Hz at 10 % throttle, {cok:F0} Hz at 100 %");
        }

        // ---- 1107, 1108: pause → settings → back ------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Pause_SettingsAndBack_MusicAndEffectsApart()
        {
            yield return Yukle();
            Assert.IsTrue(muzik.Kaynak.isPlaying, "music");
            float bit = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < bit) yield return null;
            Assert.AreEqual(muzik.Taban, muzik.Kaynak.volume, 1e-3f);

            menu.EscBasildi();
            Assert.IsTrue(menu.Acik);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(menu.AyarlarDugmesi.gameObject.activeInHierarchy);
            menu.AyarlarDugmesi.onClick.Invoke();
            Assert.IsTrue(menu.AyarlarAcik);
            Assert.IsFalse(menu.DevamDugmesi.gameObject.activeInHierarchy);
            yield return null;
            Assert.IsTrue(muzik.Kaynak.isPlaying, "the music can be heard while it is set");

            // Every button of both pages inside the plate.
            foreach (OyunAyarlari.Ayar a in OyunAyarlari.Liste)
            {
                Assert.IsTrue(menu.AyarDugmesi(a.Ad).gameObject.activeInHierarchy, a.Ad);
                Assert.AreEqual(a.Yazi(), menu.AyarDugmesi(a.Ad).Yazi);
            }

            // Music down: only the music.
            menu.AyarDugmesi("Muzik").onClick.Invoke();
            menu.AyarDugmesi("Muzik").onClick.Invoke();
            yield return null;
            Assert.AreEqual("MÜZİK: %50", menu.AyarDugmesi("Muzik").Yazi);
            Assert.AreEqual(1f, OyunAyarlari.EfektSesi);
            Assert.AreEqual(muzik.Taban * 0.5f, muzik.Kaynak.volume, 1e-3f);
            // Effects down: only the effects.
            menu.AyarDugmesi("Efekt").onClick.Invoke();
            yield return null;
            Assert.AreEqual("EFEKT SESİ: %75", menu.AyarDugmesi("Efekt").Yazi);
            Assert.AreEqual(0.5f, OyunAyarlari.MuzikSesi);
            Assert.AreEqual(muzik.Taban * 0.5f, muzik.Kaynak.volume, 1e-3f);
            // Shake: reduced, off, full.
            foreach (string y in new[] { "SARSINTI: %50", "SARSINTI: KAPALI", "SARSINTI: %100", "SARSINTI: %50" })
            {
                menu.AyarDugmesi("Sarsinti").onClick.Invoke();
                Assert.AreEqual(y, menu.AyarDugmesi("Sarsinti").Yazi);
            }
            Assert.IsTrue(PlayerPrefs.HasKey(OyunAyarlari.SarsintiAnahtari), "stored");

            // GERİ, and Esc, go back to the pause menu, still paused; Esc there resumes.
            menu.GeriDugmesi.onClick.Invoke();
            Assert.IsTrue(menu.Acik && !menu.AyarlarAcik);
            Assert.IsTrue(menu.DevamDugmesi.gameObject.activeInHierarchy);
            menu.AyarlarDugmesi.onClick.Invoke();
            menu.EscBasildi();
            Assert.IsTrue(menu.Acik && !menu.AyarlarAcik, "Esc: back to the pause menu");
            Assert.AreEqual(0f, Time.timeScale, "still paused");
            menu.EscBasildi();
            Assert.IsFalse(menu.Acik);
            Assert.AreEqual(1f, Time.timeScale);
            // Left from the settings page and opened again: the pause menu first.
            menu.Ac();
            menu.AyarlarDugmesi.onClick.Invoke();
            menu.Devam();
            menu.Ac();
            Assert.IsFalse(menu.AyarlarAcik);
            menu.Devam();

            // The main menu has the same settings.
            yield return SceneManager.LoadSceneAsync("AnaMenu", LoadSceneMode.Single);
            var ana = Object.FindAnyObjectByType<AnaMenu>();
            ana.Dugme("Secenekler").onClick.Invoke();
            Assert.AreEqual("MÜZİK: %50", ana.Dugme("Muzik").Yazi);
            Assert.AreEqual("EFEKT SESİ: %75", ana.Dugme("Efekt").Yazi);
            Assert.AreEqual("SARSINTI: %50", ana.Dugme("Sarsinti").Yazi);
            if (DuraklatmaMenusu.Kalici != null) Object.Destroy(DuraklatmaMenusu.Kalici.gameObject);
            Olcum.AppendLine("TEST-1107 Esc → AYARLAR → GERİ / Esc → pause menu → Esc → game");
            Olcum.AppendLine("TEST-1108 music 50 %, effects 75 %: each changed only its own sources; both menus show the same values");
        }

        // ---- 1110: shapes ------------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator FriendTriangle_EnemyHexagon_OnHudAndMap()
        {
            yield return Yukle();
            (Vector3, Vector3) Poz() => (new Vector3(1250f, 300f, 0f), Vector3.right);
            yield return Tut(Poz, () => hud.GorunenIsaret >= 2, 5f);
            Assert.GreaterOrEqual(hud.GorunenIsaret, 2, "ships ahead");
            Image[] hudSekil = hud.GetComponentsInChildren<Image>().Where(i => i.name == "Dusman").ToArray();
            Assert.GreaterOrEqual(hudSekil.Length, 2);
            foreach (Image i in hudSekil) Assert.AreSame(HudSekil.Altigen, i.sprite, "enemy on the HUD: hexagon");
            foreach (Text t in hud.GetComponentsInChildren<Text>()) StringAssert.DoesNotContain("[ ]", t.text);

            var gps = Object.FindAnyObjectByType<Bolum5Gps>();
            Image[] harita = gps.GetComponentsInChildren<Image>();
            Image ucak = harita.Single(i => i.name == "Ucak");
            Assert.AreSame(HudSekil.Ucgen, ucak.sprite, "friend: triangle");
            Assert.AreEqual(HudSekil.DostRengi, ucak.color);
            Image[] dusman = harita.Where(i => i.name == "Isaret").ToArray();
            Assert.GreaterOrEqual(dusman.Length, 5, "four ships and the fighters");
            Assert.AreEqual(gps.GorunenIsaret, dusman.Length);
            foreach (Image i in dusman)
            {
                Assert.AreSame(HudSekil.Altigen, i.sprite, "enemy on the map: hexagon");
                Assert.That(i.color.r, Is.EqualTo(HudSekil.DusmanRengi.r).Within(0.01f), "grey");
            }
            CollectionAssert.IsSubsetOf(new[] { "DOST", "DÜŞMAN" }, gps.GetComponentsInChildren<Text>().Select(t => t.text).ToArray(), "legend");
            Olcum.AppendLine($"TEST-1110 map: 1 triangle (friend), {dusman.Length} hexagons (enemies); HUD: {hudSekil.Length} hexagons");
        }
    }
}
