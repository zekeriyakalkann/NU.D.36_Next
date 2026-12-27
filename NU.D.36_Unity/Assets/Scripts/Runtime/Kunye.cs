namespace NU36
{
    /// <summary>
    /// Lab 13 (Hafta 13): the ready-made assets in the game, for the credits page of the main menu: name, maker, licence.
    /// The full register with links is Assets/VARLIKLAR.md; a test compares the two.
    /// </summary>
    public static class Kunye
    {
        public readonly struct Varlik
        {
            public readonly string Ne, Ad, Yapimci, Lisans;
            public Varlik(string ne, string ad, string yapimci, string lisans) { Ne = ne; Ad = ad; Yapimci = yapimci; Lisans = lisans; }
            public string Baslik => $"{Ne}: {Ad}";
            public string Alt => $"{Yapimci}  ·  {Lisans}";
        }

        public static readonly Varlik[] Hazirlar =
        {
            new Varlik("Tren ve ray", "Modular Train", "Quaternius", "CC0 1.0"),
            new Varlik("Tank", "Animated Tanks", "Quaternius", "CC0 1.0"),
            new Varlik("Ağaç ve kayalar", "Ultimate Nature Pack", "Quaternius", "CC0 1.0"),
            new Varlik("Düşman uçağı", "Aeroplane", "Gilang Romadhan, poly.pizza/m/9VeIc0cybp4", "CC BY 3.0, değiştirildi"),
            new Varlik("Yamaç dokusu", "Cliff Side", "James Ray Cock, Dario Barresi, Jenelle van Heerden (Poly Haven)", "CC0"),
            new Varlik("Zemin dokuları", "Aerial Rocks 02, Aerial Grass Rock, Coast Sand 01", "Rob Tuytel (Poly Haven)", "CC0"),
            new Varlik("Orman zemini ve kar dokusu", "Forrest Ground 01, Snow 02", "Rob Tuytel (Poly Haven)", "CC0"),
            new Varlik("Ray yatağı ve çayır dokusu", "Gravel Road, Rocky Terrain 02", "Amal Kumar (Poly Haven)", "CC0"),
            new Varlik("Gökyüzü", "Kloofendal 48d Partly Cloudy (Pure Sky)", "Greg Zaal, Jarod Guest (Poly Haven)", "CC0"),
            new Varlik("Müzik", "Determined Pursuit", "Emma_MA (OpenGameArt)", "CC0"),
            new Varlik("Gösterge yazıları", "Inter", "The Inter Project Authors", "SIL OFL 1.1"),
        };

        public const string Kendi =
            "Bu projede yapılanlar\n\nNU.D.36 uçak modeli, araziler, çıkarma gemisi, binalar, göstergeler, menü görselleri ve " +
            "bütün efekt sesleri.\n\nAraçlar: Unity 6, Blender.\n\nBütün bağlantılar oyunun yanındaki KUNYE.txt dosyasında.";
    }
}
