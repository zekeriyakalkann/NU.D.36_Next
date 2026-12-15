using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using H = NU36.KartalGecidiHaritasi;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 10 (Hafta 10, Düşman Hattı) in Play Mode, in the Bölüm 5 scene; one test per worksheet item
    /// (Documentation/Lab10_Plan.md, TEST-1001 … 1010). Measurements → Logs/lab10/oyun_olcumu.txt.
    /// </summary>
    public class Lab10PlayTests
    {
        const string Sahne = "Bolum5_KartalGecidi";
        UcusKontrol ucus;
        CikarmaFilosu filo;
        KorumaUcuslari koruma;
        KartalGecidiGorevi gorev;
        Bolum5Hud hud;
        string yuklenen;
        static readonly StringBuilder Olcum = new StringBuilder();

        IEnumerator Yukle(int? tohum)
        {
            CikarmaFilosu.SonrakiTohum = tohum;
            yield return SceneManager.LoadSceneAsync(Sahne, LoadSceneMode.Single);
            ucus = Object.FindAnyObjectByType<UcusKontrol>();
            filo = Object.FindAnyObjectByType<CikarmaFilosu>();
            koruma = Object.FindAnyObjectByType<KorumaUcuslari>();
            gorev = Object.FindAnyObjectByType<KartalGecidiGorevi>();
            hud = Object.FindAnyObjectByType<Bolum5Hud>();
            yuklenen = null;
            gorev.SahneYukle = ad => yuklenen = ad;
            if (ucus.TryGetComponent(out InisAlgilayici a)) a.enabled = false;
            // The tests move the aircraft by teleport; the sweep between two frames would count that as flying through things.
            foreach (var c in ucus.GetComponentsInChildren<CarpismaAlgilayici>()) c.enabled = false;
            ucus.GetComponent<Bolum4Nisan>().Yardim = false;
            ucus.GetComponent<Saglik>().BaslangicAyarla(100000);
            yield return null;
            yield return null;
        }

        [TearDown]
        public void Bitir()
        {
            Time.timeScale = 1f;
            CikarmaFilosu.SonrakiTohum = null;
        }

        [OneTimeTearDown]
        public void Yaz()
        {
            if (Olcum.Length == 0) return;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Logs/lab10"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "oyun_olcumu.txt"), $"Lab 10 play mode, {System.DateTime.Now:yyyy-MM-dd HH:mm}\n" + Olcum);
        }

        /// <summary>Holds the player at a place (flying, no speed) while <paramref name="kosul"/> is false.</summary>
        IEnumerator Tut(System.Func<Vector3> yer, System.Func<bool> kosul, float sure)
        {
            float bitis = Time.time + sure;
            while (!kosul() && Time.time < bitis)
            {
                ucus.transform.SetPositionAndRotation(yer(), Quaternion.LookRotation(Vector3.right));
                ucus.HizAyarla(0f);
                Physics.SyncTransforms();
                yield return null;
            }
        }

        static readonly Vector3 Uzak = new Vector3(-2600f, 700f, 0f);

        /// <summary>One fighter only, on patrol over the bay.</summary>
        IEnumerator TekAvci(System.Action<DusmanUcagi> al)
        {
            DusmanUcagi u = koruma.Ucaklar[0];
            koruma.Ucaklar[1].gameObject.SetActive(false);
            Time.timeScale = 4f;
            yield return Tut(() => Uzak, () => Mathf.Abs(u.transform.position.x - H.KoyMerkezi.x) < 500f, 60f);
            Time.timeScale = 2f;
            Assert.AreEqual(AvciAkli.Hal.Devriye, u.Akil.Simdiki);
            al(u);
        }

        // ---- 1001, 1002: ship states, leaving the bay ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Ship_AciktaYanasIndirCekil_ShownInTheGame_AndLeavesTheBay()
        {
            yield return Yukle(48213);
            ucus.enabled = false;
            CikarmaGemisi g = filo.SeritGemisi(filo.Duzen.GelisSirasi[0]);
            var haller = new List<CikarmaGemisi.Hal>();
            var yazilar = new HashSet<string>();
            float enYakin = float.MaxValue, sonX = 0f, t0 = Time.time;
            Time.timeScale = 8f;
            while (g.Simdiki != CikarmaGemisi.Durum.Gitti && Time.time - t0 < 700f)
            {
                if (haller.Count == 0 || haller[haller.Count - 1] != g.SimdikiHal) haller.Add(g.SimdikiHal);
                yazilar.Add(hud.SonDusman);
                if (g.Simdiki == CikarmaGemisi.Durum.Ayriliyor)
                {
                    sonX = g.transform.position.x;
                    foreach (CikarmaGemisi d in filo.Gemiler)
                        if (d != g && d.gameObject.activeInHierarchy) enYakin = Mathf.Min(enYakin, Vector3.Distance(d.transform.position, g.transform.position));
                }
                yield return null;
            }
            Time.timeScale = 1f;
            CollectionAssert.AreEqual(new[] { CikarmaGemisi.Hal.Acikta, CikarmaGemisi.Hal.Yanas, CikarmaGemisi.Hal.Indir, CikarmaGemisi.Hal.Cekil }, haller, "worksheet order");
            string no = $"{g.Serit + 1} ";
            foreach (string ad in new[] { "AÇIKTA", "YANAŞ", "İNDİR", "ÇEKİL" })
                Assert.IsTrue(yazilar.Any(y => y.Contains(no + ad)), $"the HUD showed \"{no}{ad}\"");
            Assert.AreEqual(CikarmaGemisi.Durum.Gitti, g.Simdiki, "gone");
            Assert.Greater(sonX, 3850f, "it disappeared only outside the bay, past the headlands");
            Assert.Greater(enYakin, 46f, "no ship in its way");
            Olcum.AppendLine($"TEST-1001/1002 lane {g.Serit + 1}: {string.Join(" → ", haller.Select(CikarmaGemisi.HalAdi))}; gone at x = {sonX:F0} m after {Time.time - t0:F0} s, nearest other ship while leaving {enYakin:F0} m");
        }

        // ---- 1003, 1005, 1007: the five states of the fighter ----------------------------------------------------------

        [UnityTest]
        public IEnumerator Fighter_FiveStates_LosesThePlayerBehindTheMountain_RetreatsWhenWeak()
        {
            yield return Yukle(48213);
            DusmanUcagi u = null;
            yield return TekAvci(x => u = x);
            AvciAkli a = u.Akil;
            var gecmis = new List<AvciAkli.Hal> { a.Simdiki };
            var hud5 = new HashSet<string>();
            a.HalDegisti += (_, yeni) => gecmis.Add(yeni);

            // The player ahead of the nose, 900 m away.
            Vector3 yer = u.transform.position + u.transform.forward * 900f;
            yer.y = Mathf.Max(yer.y, 150f);
            yield return Tut(() => yer, () => { hud5.Add(hud.SonDusman); return a.Simdiki == AvciAkli.Hal.Ates && u.AtisSayisi > 3; }, 30f);
            CollectionAssert.AreEqual(new[] { AvciAkli.Hal.Devriye, AvciAkli.Hal.Tespit, AvciAkli.Hal.Takip, AvciAkli.Hal.Ates }, gecmis.Take(4).ToArray());
            Assert.Greater(u.AtisSayisi, 3, "it fires");

            // Chase, then the player is behind the ridge: same distance, but the mountain is in between.
            yield return Tut(() => u.transform.position + u.transform.forward * 450f, () => a.Goruyor && a.Simdiki != AvciAkli.Hal.Tespit && a.Simdiki != AvciAkli.Hal.Devriye, 20f);
            Assert.IsTrue(a.Simdiki == AvciAkli.Hal.Takip || a.Simdiki == AvciAkli.Hal.Ates);
            int oncekiAtis = 0;
            float kopma = Time.time;
            Vector3 dag = new Vector3(350f, 420f, 900f);   // west of the ridge's east foot, low between the mountains
            dag.y = ZeminOlcer.Yukseklik(dag.x, dag.z) + 40f;
            yield return Tut(() => dag, () => { hud5.Add(hud.SonDusman); return a.Simdiki == AvciAkli.Hal.Tespit; }, 6f);
            Assert.AreEqual(AvciAkli.Hal.Tespit, a.Simdiki, "track lost, it searches");
            float iz = Time.time - kopma;
            oncekiAtis = u.AtisSayisi;
            yield return Tut(() => dag, () => a.Simdiki == AvciAkli.Hal.Devriye, 20f);
            Assert.AreEqual(AvciAkli.Hal.Devriye, a.Simdiki, "back to patrol");
            Assert.AreEqual(oncekiAtis, u.AtisSayisi, "no shots at a player it cannot see");
            Assert.IsTrue(Radar.GorusEngelliMi(u.transform.position, dag, a.Engel), "the mountain is in between");

            // Weak: it leaves the fight and circles over the ships, even with the player in front of it.
            u.Saglik.Vur(Mathf.CeilToInt(u.Saglik.BaslangicCani * (1f - a.CekilmeOrani)), HasarTuru.Mermi, Taraf.Dost);
            yield return Tut(() => u.transform.position + u.transform.forward * 400f, () => a.Simdiki == AvciAkli.Hal.GeriCekil, 2f);
            Assert.AreEqual(AvciAkli.Hal.GeriCekil, a.Simdiki);
            oncekiAtis = u.AtisSayisi;
            Vector3 Gemiler()
            {
                var t = filo.Gemiler.Where(g => g.Tehdit).Select(g => g.transform.position).ToArray();
                return t.Aggregate(Vector3.zero, (x, y) => x + y) / t.Length;
            }
            float Yatay(Vector3 p, Vector3 q) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z));
            Time.timeScale = 4f;
            yield return Tut(() => u.transform.position + u.transform.forward * 400f, () => Yatay(u.transform.position, Gemiler()) < 400f, 60f);
            float enUzak = 0f;
            yield return Tut(() => u.transform.position + u.transform.forward * 400f, () => { hud5.Add(hud.SonDusman); enUzak = Mathf.Max(enUzak, Yatay(u.transform.position, Gemiler())); return false; }, 25f);
            Time.timeScale = 1f;
            Assert.Less(enUzak, 600f, "stays over the ships");
            Assert.AreEqual(oncekiAtis, u.AtisSayisi, "out of the fight");
            Assert.AreEqual(AvciAkli.Hal.GeriCekil, a.Simdiki);
            foreach (string ad in new[] { "TESPİT", "TAKİP", "ATEŞ", "GERİ ÇEKİL" })
                Assert.IsTrue(hud5.Any(y => y.Contains(ad)), $"the HUD showed {ad}");
            StringAssert.Contains("AVCILAR", hud.SonDusman);
            Olcum.AppendLine($"TEST-1003 states: {string.Join(" → ", gecmis.Select(AvciAkli.Ad))}");
            Olcum.AppendLine($"TEST-1005 behind the ridge: track lost after {iz:F1} s, then back to patrol without a shot");
            Olcum.AppendLine($"TEST-1007 at {u.Saglik.Can}/{u.Saglik.BaslangicCani} health: withdrawn, circles at most {enUzak:F0} m from the middle of the ships, no shots");
        }

        // ---- 1004: only ahead of the nose --------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Fighter_DoesNotNoticeThePlayerBehindIt()
        {
            yield return Yukle(48213);
            DusmanUcagi u = null;
            yield return TekAvci(x => u = x);
            float t0 = Time.time;
            bool gordu = false;
            yield return Tut(() => u.transform.position - u.transform.forward * 250f, () => { gordu |= u.Akil.Goruyor || u.Akil.Simdiki != AvciAkli.Hal.Devriye; return gordu; }, 30f);
            Assert.IsFalse(gordu, "250 m behind it for 30 s: unnoticed");
            Assert.IsTrue(ucus.enabled && u.Aktif, "both were flying all the time");
            float sure = Time.time - t0;
            t0 = Time.time;
            yield return Tut(() => u.transform.position + u.transform.forward * 600f, () => u.Akil.Simdiki == AvciAkli.Hal.Tespit, 5f);
            Assert.AreEqual(AvciAkli.Hal.Tespit, u.Akil.Simdiki,
                $"ahead of it: noticed (fighter {u.Simdiki} at {u.transform.position}, nose {u.transform.forward}; player {ucus.transform.position}, flying {ucus.enabled}; sight {Vector3.Angle(u.transform.forward, ucus.transform.position - u.transform.position):F0}°, blocked {Radar.GorusEngelliMi(u.transform.position, ucus.transform.position, u.Akil.Engel)}; mission {gorev.Simdiki})");
            Olcum.AppendLine($"TEST-1004 250 m behind a patrolling fighter for {sure:F0} s: not noticed; 600 m ahead: noticed after {Time.time - t0:F2} s");
        }

        // ---- 1006: turns towards the sound of the guns --------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Fighter_HearsThePlayersGuns_AndTurnsThere()
        {
            yield return Yukle(48213);
            DusmanUcagi u = null;
            yield return TekAvci(x => u = x);
            var mk = ucus.GetComponent<Makineli>();
            AvciAkli a = u.Akil;

            // Out of earshot: nothing happens.
            Vector3 uzakta = u.transform.position - u.transform.forward * (a.IsitmeYaricapi + 500f);
            uzakta.y = 400f;
            yield return Tut(() => uzakta, () => true, 0f);
            ucus.transform.position = uzakta;
            mk.Ates();
            yield return Tut(() => u.transform.position - u.transform.forward * (a.IsitmeYaricapi + 500f), () => a.DuyulanSes > 0, 6f);
            Assert.AreEqual(0, a.DuyulanSes, "too far to hear");

            // 600 m behind: heard after distance / 343 m/s, it turns round.
            Vector3 yer = u.transform.position - u.transform.forward * 600f;
            yer.y = Mathf.Max(u.transform.position.y, 150f);
            ucus.transform.position = yer;
            Physics.SyncTransforms();
            float Aci() => Vector3.Angle(u.transform.forward, yer - u.transform.position);
            float onceAci = Aci(), t0 = Time.time;
            Assert.Greater(onceAci, 120f, "the shooter is behind it");
            mk.Ates();
            yield return Tut(() => yer, () => a.Simdiki == AvciAkli.Hal.Tespit, 6f);
            float gecikme = Time.time - t0;
            Assert.AreEqual(1, a.DuyulanSes);
            Assert.AreEqual(AvciAkli.Hal.Tespit, a.Simdiki, "noticed by sound");
            Assert.That(gecikme, Is.InRange(1.4f, 2.6f), "the sound needs about 600 / 343 s");
            yield return Tut(() => yer, () => Aci() < 25f, 10f);
            Time.timeScale = 1f;
            Assert.Less(Aci(), 25f, "its nose points to where the shots came from");
            Olcum.AppendLine($"TEST-1006 shots 600 m behind: heard after {gecikme:F1} s, nose turned from {onceAci:F0}° to {Aci():F0}° off the sound; shots {a.IsitmeYaricapi + 500f:F0} m away: not heard");
        }

        // ---- 1008: the tanks find their way -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Tanks_DriveRoundRocksAndWrecks_ToTheAssemblyArea()
        {
            yield return Yukle(48213);
            ucus.enabled = false;
            koruma.gameObject.SetActive(false);
            CikarmaGemisi[] gemiler = { filo.SeritGemisi(0), filo.SeritGemisi(3) };
            foreach (var g in gemiler) g.Isinla(25f);
            CikarmaTanki[] tanklar = gemiler.SelectMany(g => g.Tanklar).ToArray();
            var uzunluk = new Dictionary<CikarmaTanki, float>();
            var son = new Dictionary<CikarmaTanki, Vector3>();
            float enYakinEngel = float.MaxValue, enYakinTank = float.MaxValue, duzAltinda = 0f;
            YolEngeli[] engeller = YolEngeli.Hepsi.ToArray();
            Time.timeScale = 5f;
            GameObject yeni = null;
            CikarmaTanki izlenen = tanklar[0];
            int planOnce = 0;
            float bitis = Time.time + 400f;
            while (tanklar.Any(t => t.Simdiki != CikarmaTanki.Durum.Park) && Time.time < bitis)
            {
                foreach (CikarmaTanki t in tanklar.Where(t => t.KaradaMi))
                {
                    Vector3 p = t.transform.position;
                    if (!son.ContainsKey(t)) { son[t] = p; uzunluk[t] = 0f; }
                    uzunluk[t] += Vector3.Distance(p, son[t]);
                    son[t] = p;
                    foreach (YolEngeli e in engeller)
                        if (e != null && e.isActiveAndEnabled) enYakinEngel = Mathf.Min(enYakinEngel, e.Uzaklik(p.x, p.z));
                    if (yeni != null) enYakinEngel = Mathf.Min(enYakinEngel, yeni.GetComponent<YolEngeli>().Uzaklik(p.x, p.z));
                    foreach (CikarmaTanki d in tanklar)
                        if (d != t && d.KaradaMi) enYakinTank = Mathf.Min(enYakinTank, Vector3.Distance(p, d.transform.position));
                }
                // A wreck appears 45 m ahead of the first tank, on its way.
                if (yeni == null && izlenen.KaradaMi && uzunluk.TryGetValue(izlenen, out float u0) && u0 > 60f && izlenen.Hiz > 4f)
                {
                    planOnce = izlenen.PlanSayisi;
                    yeni = new GameObject("Test Enkazi");
                    Vector3 p = izlenen.transform.position + izlenen.transform.forward * 45f;
                    yeni.transform.position = p;
                    YolEngeli.Ekle(yeni, 4f);
                }
                yield return null;
            }
            Time.timeScale = 1f;
            Assert.IsTrue(tanklar.All(t => t.Simdiki == CikarmaTanki.Durum.Park), $"all arrived ({tanklar.Count(t => t.Simdiki == CikarmaTanki.Durum.Park)}/{tanklar.Length})");
            foreach (CikarmaTanki t in tanklar)
                Assert.Less(Vector2.Distance(new Vector2(t.transform.position.x, t.transform.position.z), new Vector2(H.ToplanmaMerkezi.x, H.ToplanmaMerkezi.z)), 80f, "in the assembly area");
            Assert.IsNotNull(yeni);
            Assert.Greater(izlenen.PlanSayisi, planOnce, "a new way round the new wreck");
            Assert.Greater(enYakinEngel, 2f, "the 4 m wide tank touched nothing");
            Assert.Greater(enYakinTank, 5f, "nor another tank");
            // The straight way would have led through obstacles.
            int dolasan = tanklar.Count(t => !KiyiYolu.DuzYolAcik(H.KaraYeri(filo.Duzen.SeritZ[gemiler.First(g => g.Tanklar.Contains(t)).Serit]), t.transform.position + (H.ToplanmaMerkezi - t.transform.position).normalized));
            foreach (CikarmaTanki t in tanklar) duzAltinda = Mathf.Max(duzAltinda, uzunluk[t]);
            Olcum.AppendLine($"TEST-1008 6 tanks from lanes 1 and 4 reached the assembly area, longest drive {duzAltinda:F0} m, {dolasan} with a blocked straight line; nearest obstacle edge to a tank's centre {enYakinEngel:F1} m, nearest two tanks {enYakinTank:F1} m; new wreck 45 m ahead: planned again ({planOnce} → {izlenen.PlanSayisi})");
        }

        [UnityTest]
        public IEnumerator Tanks_EverySeed_HasAWayFromEveryBerth()
        {
            yield return Yukle(48213);
            Transform engeller = GameObject.Find("Kumsal Engelleri").transform;
            int yol = 0, dolambac = 0;
            for (int t = 20000; t < 20025; t++)
            {
                var d = CikarmaDuzeni.Uret(t);
                foreach (Transform e in engeller) e.gameObject.SetActive(!d.SeritZ.Any(z => Mathf.Abs(e.position.z - z) < CikarmaDuzeni.EnCokKayma + 14f));
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = H.KaraYeri(d.GemiZ(i, t % 3));
                    List<Vector3> y = KiyiYolu.Bul(p, H.ToplanmaYeri(t % 36));
                    Assert.IsNotNull(y, $"seed {t}, lane {i + 1}");
                    if (y.Count > 1) dolambac++;
                    yol++;
                    for (int k = 1; k < y.Count; k++)
                        Assert.IsTrue(KiyiYolu.DuzYolAcik(y[k - 1], y[k]), $"seed {t}, lane {i + 1}: leg {k} is clear");
                }
            }
            Assert.Greater(dolambac, yol / 2, "most ways lead round something");
            Olcum.AppendLine($"TEST-1008 25 seeds × 4 berths: {yol} ways found, {dolambac} of them with turns round obstacles");
        }

        // ---- 1009, 1010: the seed --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Seed_OnScreen_SameSeedSameLanding_NewStartNewSeed()
        {
            string Duzen() => string.Join(" | ", filo.Gemiler.Select(g => $"{g.Serit + 1}: z {g.transform.position.z:F2}, {g.KalanMesafe:F0} m"));
            var duzenler = new List<string>();
            var tohumlar = new List<int>();
            foreach (int? t in new int?[] { 77001, 77001, null, null })
            {
                yield return Yukle(t);
                ucus.enabled = false;
                // Stop every first ship: the replacements also belong to the layout.
                string ilk = Duzen();
                foreach (CikarmaGemisi g in filo.Gemiler.ToArray()) g.Saglik.Vur(10000, HasarTuru.Mermi, Taraf.Dost);
                Time.timeScale = 4f;
                float bitis = Time.time + 20f;
                while (filo.Gelen < 8 && Time.time < bitis) yield return null;
                Time.timeScale = 1f;
                Assert.AreEqual(8, filo.Gelen);
                string ikinci = string.Join(" | ", filo.Gemiler.Skip(4).Select(g => $"{g.Serit + 1}: z {g.transform.position.z:F2}"));
                duzenler.Add(ilk + " || " + ikinci);
                tohumlar.Add(filo.Tohum);
                yield return null;
                StringAssert.Contains($"TOHUM  {filo.Tohum}", hud.SonDusman, "worksheet: the seed is on screen");
            }
            Assert.AreEqual(77001, tohumlar[0]);
            Assert.AreEqual(duzenler[0], duzenler[1], "same seed: same ships in the same order at the same berths");
            Assert.AreNotEqual(tohumlar[1], tohumlar[2], "a new start has a new seed");
            Assert.AreNotEqual(tohumlar[2], tohumlar[3]);
            Assert.AreNotEqual(duzenler[2], duzenler[3]);

            // "Same layout again" (Y) hands the seed to the next start; R does not.
            int simdiki = filo.Tohum;
            gorev.AyniDuzenleBaslat();
            Assert.AreEqual(Sahne, yuklenen);
            Assert.AreEqual(simdiki, CikarmaFilosu.SonrakiTohum);
            CikarmaFilosu.SonrakiTohum = null;
            gorev.YenidenBaslat();
            Assert.IsNull(CikarmaFilosu.SonrakiTohum);
            for (int i = 0; i < 4; i++) Olcum.AppendLine($"TEST-1009/1010 seed {tohumlar[i]}: {duzenler[i]}");
        }
    }
}
