using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NU36.Tests
{
    /// <summary>
    /// Lab 12: around all Play Mode tests. The question about the flight log is answered "no" (so the menu opens as in the
    /// earlier weeks), and progress and logs go to a temporary folder. The editor's own answer is put back afterwards.
    /// </summary>
    [SetUpFixture]
    public class OynanisOrtami
    {
        bool? onceki;
        public static string Klasor => Path.Combine(Application.temporaryCachePath, "nu36_test");

        public static void Temizle()
        {
            OlayKaydi.Kapat();
            if (Directory.Exists(Klasor)) Directory.Delete(Klasor, true);
            Ilerleme.Klasor = Klasor;
            OlayKaydi.Klasor = Path.Combine(Klasor, "Kayitlar");
        }

        [OneTimeSetUp]
        public void Once()
        {
            onceki = OlayKaydi.Izin;
            OlayKaydi.Izin = false;
            Temizle();
        }

        [OneTimeTearDown]
        public void Sonra()
        {
            OlayKaydi.Izin = onceki;
            Temizle();
        }
    }
}
