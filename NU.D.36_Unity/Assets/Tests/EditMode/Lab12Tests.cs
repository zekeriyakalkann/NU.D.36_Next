using System;
using System.IO;
using System.Linq;
using NU36.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NU36.Tests
{
    /// <summary>Lab 12 (Hafta 12 "Denge"), the parts without Play Mode: the log line, the reputation rules, the save file and
    /// the analysis of the logs.</summary>
    public class Lab12Tests
    {
        string klasor;

        [SetUp]
        public void Kur()
        {
            klasor = Path.Combine(Path.GetTempPath(), "nu36_lab12_" + Guid.NewGuid().ToString("N"));
            Ilerleme.Klasor = klasor;
        }

        [TearDown]
        public void Bitir()
        {
            Ilerleme.Klasor = null;
            if (Directory.Exists(klasor)) Directory.Delete(klasor, true);
        }

        static BolumSonucu Sonuc(int bolum, bool basari, float can, float oran) =>
            new BolumSonucu { Bolum = bolum, Basari = basari, CanYuzdesi = can, Oran = oran };

        // ---- 1201, 1202, 1203

        [Test]
        public void LogLine_TimeAndPlace_NothingPersonal()
        {
            string s = OlayKaydi.Satir("ab12cd34", 2, 5, 61.257f, OlayKaydi.Vurulma, new Vector3(1200.44f, 250f, -3.5f), 2f, "kaynak=avci;can=88,x");
            Assert.AreEqual("1,ab12cd34,2,5,61.26,vurulma,1200.4,250.0,-3.5,2,kaynak=avci;can=88;x", s);
            Assert.AreEqual(OlayKaydi.Baslik.Split(',').Length, s.Split(',').Length);

            string[] kimlikler = Enumerable.Range(0, 200).Select(_ => OlayKaydi.YeniKimlik()).ToArray();
            Assert.AreEqual(200, kimlikler.Distinct().Count(), "random ids");
            Assert.IsTrue(kimlikler.All(k => k.Length == 8 && k.All(Uri.IsHexDigit)));

            // The only place that writes a line takes nothing from the computer or the player.
            foreach (string dosya in new[] { "OlayKaydi", "BolumIzleyici" })
            {
                string kod = File.ReadAllText($"Assets/Scripts/Runtime/{dosya}.cs");
                foreach (string yasak in new[] { "deviceName", "deviceUniqueIdentifier", "UserName", "MachineName", "SystemInfo", "UnityWebRequest", "HttpClient" })
                    StringAssert.DoesNotContain(yasak, kod, dosya);
            }
        }

        [Test]
        public void PlayerIsTold_WhatIsLogged_AndWhatIsNot()
        {
            foreach (string k in new[] { "kalkış", "vurulma", "bomba", "hedef", "bölüm sonu", "zamanı", "yeri", "adın", "e-postan", "bilgisayarının adı", "rastgele", "kapatabilirsin" })
                StringAssert.Contains(k, OlayKaydi.Bilgi);
            CollectionAssert.Contains(OyunAyarlari.Liste.Select(a => a.Ad).ToArray(), "Kayit", "a switch in the settings of both menus");
        }

        // ---- 1206, 1212

        [Test]
        public void Reputation_RulesAndChapters()
        {
            Assert.AreEqual(150, Sefer.Itibar(Sonuc(1, true, 100f, 1f)));
            Assert.AreEqual(120, Sefer.Itibar(Sonuc(1, true, 40f, 1f)));
            Assert.AreEqual(20, Sefer.Itibar(Sonuc(1, false, 0f, 0.5f)));
            Assert.AreEqual(5, Sefer.Esikler.Length);
            Assert.AreEqual(0, Sefer.Esikler[0], "the first chapter is open from the start");
            for (int i = 1; i < 5; i++)
            {
                Assert.Greater(Sefer.Esikler[i], Sefer.Esikler[i - 1]);
                Assert.LessOrEqual(Sefer.Esikler[i], i * (Sefer.TamamItibari + Sefer.EnCokCanItibari), "can be reached with the chapters before it");
            }
            string[] sahneler = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray();
            foreach (Sefer.SeferBolumu b in Sefer.Bolumler) CollectionAssert.Contains(sahneler, b.Sahne);
            Assert.AreEqual(5, Sefer.BolumNo("Bolum5_KartalGecidi"));
            Assert.AreEqual(0, Sefer.BolumNo("Rota02"));
        }

        [Test]
        public void Progress_SurvivesARestart_BestFlightCounts()
        {
            Assert.IsTrue(Ilerleme.AcikMi(1));
            Assert.IsFalse(Ilerleme.AcikMi(2));
            Assert.AreEqual(40, Ilerleme.Isle(Sonuc(1, false, 0f, 1f), out int acilan));
            Assert.AreEqual(0, acilan, "a failed flight alone does not open the next chapter");
            Assert.AreEqual(90, Ilerleme.Isle(Sonuc(1, true, 60f, 1f), out acilan));
            Assert.AreEqual(2, acilan);
            Assert.AreEqual(0, Ilerleme.Isle(Sonuc(1, true, 10f, 1f), out _), "a worse flight adds nothing");

            string json = File.ReadAllText(Ilerleme.Yol);
            StringAssert.Contains("\"surum\": " + Ilerleme.Surum, json);
            Ilerleme.YenidenOku();   // as after closing and opening the game
            Assert.AreEqual(130, Ilerleme.Itibar);
            Assert.IsTrue(Ilerleme.AcikMi(2));
            Assert.IsTrue(Ilerleme.TamamMi(1));
            Assert.IsFalse(Ilerleme.AcikMi(3));
            Assert.AreEqual(130, Ilerleme.EnIyi(1));

            // An opened chapter stays open, also when the threshold would no longer be met.
            File.WriteAllText(Ilerleme.Yol, json.Replace("130", "10"));
            Ilerleme.YenidenOku();
            Assert.AreEqual(10, Ilerleme.Itibar);
            Assert.IsTrue(Ilerleme.AcikMi(2));

            Ilerleme.Sifirla();
            Assert.AreEqual(0, Ilerleme.Itibar);
            Assert.IsFalse(Ilerleme.AcikMi(2));
        }

        [Test]
        public void Progress_BrokenOrNewerFile_IsMovedAside_NotDeleted()
        {
            Ilerleme.Isle(Sonuc(1, true, 100f, 1f), out _);
            Ilerleme.Isle(Sonuc(2, true, 100f, 1f), out _);   // the first state is now the backup
            File.WriteAllText(Ilerleme.Yol, "{ \"surum\": 1, \"itib");
            Ilerleme.YenidenOku();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("kenara alındı"));
            Assert.AreEqual(150, Ilerleme.Itibar, "the backup is used");
            Assert.AreEqual(1, Directory.GetFiles(klasor, "*.bozuk_*").Length);

            Ilerleme.Isle(Sonuc(2, true, 100f, 1f), out _);
            File.WriteAllText(Ilerleme.Yol, File.ReadAllText(Ilerleme.Yol).Replace("\"surum\": 1", "\"surum\": 99"));
            File.Delete(Ilerleme.Yol + ".yedek");
            Ilerleme.YenidenOku();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("surum99"));
            Assert.AreEqual(0, Ilerleme.Itibar, "a newer game's file is not guessed at");
            string kenarda = Directory.GetFiles(klasor, "*.surum99_*").Single();
            StringAssert.Contains("99", File.ReadAllText(kenarda));
        }

        // ---- 1210: the low graphics level was missing in the Windows player, so GRAFİK did nothing there

        [Test]
        public void BothGraphicsLevels_AreInTheWindowsPlayer()
        {
            Assert.AreEqual(2, QualitySettings.names.Length);
            for (int i = 0; i < 2; i++) Assert.IsTrue(QualitySettings.IsPlatformIncluded("Standalone", i), QualitySettings.names[i]);
        }

        // ---- 1205, 1206, 1207: the analysis counts what is in the file (made-up lines, only for this test)

        [Test]
        public void Analysis_ReadsTheLog_AndCounts()
        {
            string son = "sonuc=basarisiz;neden=Vuruldun;sure=120;can=0;oran=0.25;oyuncu_atis=300;bomba=2;avci_atis=200;avci_isabet=10;dusurulen=1;gemi_durdurulan=3;karada_tank=4";
            string[] satirlar =
            {
                OlayKaydi.Baslik,
                OlayKaydi.Satir("aaaaaaaa", 1, 5, 40f, OlayKaydi.Vurulma, new Vector3(2100f, 300f, 0f), 2f, "kaynak=avci;can=98"),
                OlayKaydi.Satir("aaaaaaaa", 1, 5, 41f, OlayKaydi.Vurulma, new Vector3(0f, 200f, 0f), 40f, "kaynak=diger;can=58"),
                OlayKaydi.Satir("aaaaaaaa", 1, 5, 120f, OlayKaydi.BolumSonu, new Vector3(2100f, 0f, 0f), 10f, son),
                "1,aaaaaaaa,1,5,12",   // cut off
            };
            var o = Lab12Cozumleme.Oku(satirlar);
            Assert.AreEqual(3, o.Count);
            Assert.AreEqual("avci", o[0].Al("kaynak"));
            Assert.AreEqual(0.25f, o[2].Sayi("oran"), 1e-4f);
            Assert.AreEqual("Geçit", Lab12Cozumleme.Bolge(o[1].Konum));
            Assert.AreEqual("Açık koy", Lab12Cozumleme.Bolge(new Vector3(3000f, 0f, 0f)));
            string html = Lab12Cozumleme.Rapor(o, new byte[] { 1 });
            StringAssert.Contains("<td>10 (%5)</td>", html, "fighter hits of its shots");
            StringAssert.Contains("<td>5,0</td>", html, "hits per minute");
            StringAssert.Contains("<td>1 / 1</td>", html, "ended by the fighters");
        }
    }
}
