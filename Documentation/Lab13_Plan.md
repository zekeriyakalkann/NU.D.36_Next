# Lab 13 (Hafta 13): Sortie Tamam — Plan

- **Kaynak:** Föy metni "Laboratuvar Föyü: Sortie Tamam" (11 madde), 17.12.2026'da yapıştırıldı. Teslim tarihi verilmedi.
- **Kullanıcı kararı (17.12.2026):** Plan yazılacak, ardından doğrudan ilgili sahnede (`AnaMenu`) geliştirmeye geçilecek. Yeni sahne yok.
- **Kural:** Oynanış videosu, klavyeyle oynama ve postmortem görüşleri kullanıcınındır; otomatik uçuş "oynadım" diye sunulmaz.

| REQ / TEST | Föy maddesi | Çözüm |
|---|---|---|
| 1301 | Unity dışında açılan derleme, kapak geliyor | `BuildYayin` → `Builds/Yayin/NU.D.36_1.0.0_Windows/`; `YayinDenetimi` derlenmiş oyunda ilk ekranı doğrular |
| 1302 | Beş bölüm kapaktan açılıyor, oynanıyor | SEFER sayfasına SERBEST UÇUŞ: beş bölümü itibar aranmadan açar |
| 1303 | Kapakta sürüm numarası | `bundleVersion` 1.0.0; kapakta `Application.version` |
| 1304 | Sürüm notu | `Documentation/SURUM_NOTU.md`, pakete `SURUM_NOTU.txt` |
| 1305 | Künye ekranı | Ana menüde KÜNYE: ad, yapımcı, lisans; `VARLIKLAR.md` ile aynı olduğu testte |
| 1306 | Esc kapağa, Çıkış kapatır | Hafta 11'in duraklatma menüsü kalır: Esc → ANA MENÜ. Çıkış derlemede denenir |
| 1307 | Bir bölüm baştan sona | Otomatik tam tur testleri + **kullanıcı derlemede oynar** |
| 1308 | Etik sınır denetimi | `EtikDenetimTests` bütün sahneleri tarar; resimlere gözle bakılır |
| 1309 | Etik karar tek cümle | Sürüm notunda taslak; **son söz kullanıcıda** |
| 1310 | 1–2 dakikalık video | Yönerge ve `video_hazirla.ps1`; **oynayan ve kaydeden kullanıcı** |
| 1311 | Postmortem | Proje kayıtlarından taslak; **kullanıcı kendi görüşüyle düzeltir** |

**Kararlar:** Ürün adı `NU.D.36_Unity` değişmez (kayıt klasörü ona bağlı, Hafta 12 testinin verisi bölünmesin).
Hafta 12'nin oyun testi bekliyor; denge değişiklikleri sonraki sürüme (1.0.1) kalır ve 1.0.0'ın sürüm notunda bilinen eksik olarak yazılır.
