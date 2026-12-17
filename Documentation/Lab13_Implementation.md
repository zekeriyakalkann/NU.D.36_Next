# Lab 13 (Hafta 13): Sortie Tamam — Durum

Plan: `Lab13_Plan.md`. Geliştirme `AnaMenu` kapağında yapıldı; hiçbir sahne dosyası değişmedi (bütün menü koddan kurulur).

| REQ | Föy maddesi | Durum | Kanıt / eksik |
|---|---|---|---|
| 1301 | Unity dışında açılan derleme, kapak geliyor | VERIFIED | `Builds/Yayin/NU.D.36_1.0.0_Windows/`; derlenmiş oyun kendi denetiminde kapakla açıldı |
| 1302 | Beş bölüm kapaktan açılıyor | VERIFIED (açılma), NOT TESTED (klavyeyle oynama) | Beşi de derlemede SERBEST UÇUŞ ile açıldı, 8'er saniye çalıştı, en uzun kare 15,8 ms |
| 1303 | Kapakta sürüm numarası | VERIFIED | "Sürüm 1.0.0", `Application.version`'dan |
| 1304 | Sürüm notu | IMPLEMENTED | `SURUM_NOTU.md` → pakette `SURUM_NOTU.txt` |
| 1305 | Künye ekranı | VERIFIED | 9 satır; `VARLIKLAR.md` ile uyumu testte; bağlantılar pakette `KUNYE.txt` |
| 1306 | Esc kapağa, Çıkış kapatır | VERIFIED | Derlemede Esc tuşu → ANA MENÜ → kapak beş bölümde de; ÇIKIŞ oyunu kapattı (çıkış kodu 0) |
| 1307 | Bir bölüm baştan sona | PARTIALLY VERIFIED | Bölüm 4 ve 5'in tam turu otomatik testte bitiyor; **derlemede oynamak kullanıcı işi** |
| 1308 | Etik sınır denetimi | VERIFIED | `Lab13_Etik_Denetim.md` |
| 1309 | Etik karar cümlesi | IMPLEMENTED, **onay bekliyor** | Sürüm notunda |
| 1310 | 1–2 dakikalık video | BLOCKED (kullanıcı) | `Lab13_Video_Yonergesi.md`, `Tools/Teslim/video_hazirla.ps1` (yapay bir kayıtla denendi) |
| 1311 | Postmortem | TASLAK, **kullanıcı düzeltecek** | `Lab13_Postmortem.md` |

## Parçalar
- `AnaMenu.cs`: sürüm yazısı, KÜNYE sayfası, SEFER sayfasında SERBEST UÇUŞ. Serbest uçuş oyun kapanınca ya da YENİ OYUNCU ile söner; kilitli bölümü kalıcı açmaz. Serbest uçuşta biten bölüm yine itibar kazandırır.
- `Kunye.cs`: hazır asset listesi. Yeni asset gelirse hem buraya hem `VARLIKLAR.md`'ye yazılır; eksik kalırsa `Lab13Tests` düşer.
- `YayinDenetimi.cs`: derlenmiş oyunu `-nu36-yayin <rapor.txt>` ile kendi kendine dener. Uçuş kaydı ve ilerleme yazmaz, oyuncunun kayıt sorusuna verdiği cevaba dokunmaz.
- `BuildCommands.BuildYayin` ve `Tools/Teslim/yayin_paketi.ps1`: derleme, yanına sürüm notu ile künye, zip.

## Test sonuçları (17.12.2026)
- **EditMode:** 320 test, 319 geçti / passed, 0 hata / failed, 1 explicit atlandı / skipped.
- **PlayMode (bütün haftalar / all weeks):** 186 test (124 + 62), 186 geçti / passed.
- **Derleme / build:** `BuildYayin` ve / and `BuildWindowsOyun`: 0 errors, 31 warnings.
- **Sahneler / scenes:** MD5 önce = sonra / unchanged (`Logs/lab13/md5_once.txt`).

## Kullanıcıya kalanlar
1. Derlemede bir bölümü baştan sona oynamak (madde 7) ve videoyu çekmek (madde 10).
2. Etik cümlesini onaylamak ya da değiştirmek (madde 9), postmortemi kendi görüşüyle düzeltmek (madde 11). Cümle değişirse `SURUM_NOTU.md` düzeltilip `yayin_paketi.ps1 -Yenile` çalıştırılır.
3. Hafta 12'nin üç kişilik oyun testi. Sonucu 1.0.1 sürümüne girer.
