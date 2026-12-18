# TÜM HAFTALAR → sunum menüsü · Plan (2026-12-18)

**Kaynak:** kullanıcının isteği (2026-12-18): "son sahne için de aynı menüyü oluştur … bütün sahneleri oynayabileceğim ve gösterebileceğim şekilde adım adım menüde olsun; menüden seçerek istediğim sahneyi oynayıp sunumumu rahat bir şekilde yapabileyim." Föy yok. **Durum: kullanıcı onayladı (2026-12-18), uygulandı; ayrıntı `Haftalar_Menusu.md` §5.**

## 1. Bugünkü durum
- Ana menüdeki TÜM HAFTALAR listesi **Hafta 2–9'da bitiyor** (8 satır, her satır bir sahne).
- Hafta 10 ve 11 `Bolum5_KartalGecidi` sahnesinin içinde yapıldı. Hafta 12 SEFER sayfası ve oyun kaydı, Hafta 13 kapak ve KÜNYE. Bu dört haftanın listede satırı yok.
- Hafta 1'in sahnesi yok: modelin içe aktarılması, oynanacak bir şey değil.

## 2. Ne yapılacak
| # | Değişiklik | Ayrıntı |
|---|---|---|
| S1 | Liste **Hafta 2–13**, 12 satır | Hafta 10 ve 11 Kartal Geçidi'ni açar. Hafta 12 menüdeki SEFER sayfasını, Hafta 13 KÜNYE sayfasını açar (sahne değil, sayfa) |
| S2 | Kartta **"Sunumda göster" adımları** | Her haftaya 3–4 kısa adım. Örnek, Hafta 10: 1) sol üstte gemi durumları (Açıkta / Yanaş / İndir / Çekil), 2) avcının durumu (DEVRİYE → TAKİP …), 3) tankların toplanma yeri, 4) tohum: bitince R yeni düzen, Y aynı düzen |
| S3 | **Oyun içinde sunum notu** (öneri) | Hafta listeden açıldıysa **F1** küçük bir panelde o haftanın adımlarını gösterir ve gizler. Bölüm SEFER'den açıldıysa görünmez |
| S4 | **Dönüşte sıradaki hafta seçili** (öneri) | Esc → ANA MENÜ ile dönünce liste açılır ve bir sonraki hafta seçili gelir: Enter'a basmak yeter. Bugün oynanan hafta seçili geliyor |
| S5 | Yeni önizleme resimleri | Hafta 10, 11, 12 ve 13 için oyunun kendisinden çekilir |
| S6 | Sığma | 12 satır 1920×1080 ve 4:3 (1440×1080) ekrana sığar; resimlerine gözle bakılır |

## 3. Teknik
- Satırlar sahne adıyla değil **hafta numarasıyla** tanınır (`Hafta_10`). Üç satır aynı sahneyi açtığı için dönüş hafızası da hafta numarasına geçer.
- Değişen sahne yalnız `AnaMenu.unity`: liste `HaftalarMenu.Guncelle` ile yazılır. Öteki sahneler bayt bayt aynı kalır (MD5 önce/sonra).
- Testler: `MenuTests`, `MenuPlayTests`, `HaftalarTurTests` 12 haftaya göre güncellenir. Tur testi her haftayı menüden açar, Esc → ANA MENÜ ile döner ve sıradaki haftanın seçili geldiğine bakar. Ardından bütün testler ve derleme.
- **Derleme:** `Builds/Windows_Oyun` yenilenir. 1.0.0 zip'ine dokunulmaz. Yeni derleme **1.0.1** olarak `Builds/Yayin/` içine ayrı zip'le çıkar; sürüm notuna "Eklenenler" satırı yazılır.

## 4. Yapılmayacak
- Yeni sahne yok. Bölümlerin oynanışı değişmez.
- Hafta 1 için satır yok, çünkü sahnesi yok.
