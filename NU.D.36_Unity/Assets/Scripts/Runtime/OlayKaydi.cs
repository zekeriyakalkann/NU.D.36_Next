using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NU36
{
    /// <summary>
    /// Lab 12 (Hafta 12): the flight log. One CSV file per player session in <see cref="Klasor"/>, one line per event with
    /// time and position. Nothing is written before the player has been told what is logged and has agreed
    /// (<see cref="Izin"/>), and it can be switched off at any time. The session id is random and not derived from the
    /// computer; no name, e-mail or device name is written, and nothing is sent anywhere.
    /// </summary>
    public static class OlayKaydi
    {
        public const string IzinAnahtari = "NU36.OyunKaydi";
        public const string Baslik = "surum,oturum,ucus,bolum,zaman,olay,x,y,z,deger,ayrinti";
        public const int Surum = 1;

        public const string Kalkis = "kalkis", Vurulma = "vurulma", Bomba = "bomba", BombaPatladi = "bomba_patladi",
            Hedef = "hedef", TankKarada = "tank_karada", BolumSonu = "bolum_sonu";

        /// <summary>What the player is told before anything is logged.</summary>
        public const string Bilgi =
            "Oyunu dengelemek için uçuşların kaydedilebilir.\n\n" +
            "Yazılanlar: kalkış, vurulma, bomba, hedef ve bölüm sonu; her olayın zamanı ve oyundaki yeri.\n\n" +
            "Yazılmayanlar: adın, e-postan, bilgisayarının adı. Kayıt rastgele bir numara taşır.\n\n" +
            "Dosya yalnız bu bilgisayarda durur, internete gönderilmez. Kaydı istediğin zaman SEÇENEKLER'den kapatabilirsin.";

        static StreamWriter yazici;
        static string oturum, klasor, dosyaOturumu;

        /// <summary>true = agreed, false = refused or switched off, null = not asked yet. Only true logs.</summary>
        public static bool? Izin
        {
            get => PlayerPrefs.HasKey(IzinAnahtari) ? PlayerPrefs.GetInt(IzinAnahtari) == 1 : (bool?)null;
            set
            {
                if (value == null) PlayerPrefs.DeleteKey(IzinAnahtari);
                else PlayerPrefs.SetInt(IzinAnahtari, value.Value ? 1 : 0);
                if (value != true) Kapat();
                PlayerPrefs.Save();
            }
        }
        public static bool Aciksa => Izin == true;

        /// <summary>Random id of this player's session (8 hex digits).</summary>
        public static string Oturum => oturum ??= YeniKimlik();
        /// <summary>File being written (null before the first event).</summary>
        public static string Dosya { get; private set; }
        public static int SatirSayisi { get; private set; }
        public static int Ucus { get; private set; }

        public static string Klasor
        {
            get => klasor ?? Path.Combine(Ilerleme.VarsayilanKlasor, "Kayitlar");
            set { Kapat(); klasor = value; Dosya = null; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Baslat()
        {
            Kapat();
            oturum = klasor = Dosya = null;
            Ucus = 0;
            Application.quitting -= Kapat;
            Application.quitting += Kapat;
        }

        public static string YeniKimlik() => Guid.NewGuid().ToString("N").Substring(0, 8);

        /// <summary>The next player at this computer: a new id, a new file, and the question is asked again.</summary>
        public static void YeniOyuncu()
        {
            Izin = null;   // also closes the file
            oturum = YeniKimlik();
            Ucus = 0;
        }

        /// <summary>Starts a flight: the lines that follow carry the next flight number.</summary>
        public static void UcusBasladi() => Ucus++;

        /// <summary>Writes one event. Does nothing without the player's agreement.</summary>
        public static void Yaz(int bolum, float zaman, string olay, Vector3 konum, float deger = 0f, string ayrinti = "")
        {
            if (!Aciksa) return;
            try
            {
                if (yazici == null) Ac();
                yazici.WriteLine(Satir(Oturum, Ucus, bolum, zaman, olay, konum, deger, ayrinti));
                SatirSayisi++;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[OlayKaydi] Yazılamadı: " + e.Message);   // the game goes on without a log
            }
        }

        public static string Satir(string oturum, int ucus, int bolum, float zaman, string olay, Vector3 p, float deger, string ayrinti) =>
            string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:F2},{5},{6:F1},{7:F1},{8:F1},{9:0.##},{10}",
                Surum, oturum, ucus, bolum, zaman, olay, p.x, p.y, p.z, deger, (ayrinti ?? "").Replace(',', ';').Replace('\n', ' '));

        static void Ac()
        {
            Directory.CreateDirectory(Klasor);
            bool yeni = Dosya == null || dosyaOturumu != Oturum;   // switched off and on again: the same file goes on
            if (yeni)
            {
                Dosya = Path.Combine(Klasor, $"ucus_{DateTime.Now:yyyyMMdd_HHmmss}_{Oturum}.csv");
                dosyaOturumu = Oturum;
                SatirSayisi = 0;
            }
            yazici = new StreamWriter(Dosya, true, new UTF8Encoding(false)) { AutoFlush = true };   // a crash loses nothing
            if (yeni) yazici.WriteLine(Baslik);
        }

        /// <summary>Closes the file; the next event opens it again (a new player: a new one).</summary>
        public static void Kapat()
        {
            yazici?.Dispose();
            yazici = null;
        }
    }
}
