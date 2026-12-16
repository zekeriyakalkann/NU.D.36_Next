# Lab 11 (Hafta 11): Kokpit — Uygulama

- **Plan:** `Lab11_Plan.md`. **Kararlar:** `DecisionLog.md` D-154 … D-160. **Test sonuçları:** `TestReport.md` §19.
- **Sahne:** `Bolum5_KartalGecidi`, yerinde değiştirildi (kullanıcı: ilgili sahnede çalış). Diğer sahneler bayt bayt aynı.
- **Uygulayan araç:** **NU36 → Lab 11 → Apply Kokpit To Bolum5** (`Lab11SceneBuilder.Apply`). Yeniden çalıştırılabilir.
  Hafta 9'un "Rebuild Bolum5" komutundan sonra önce Lab 10'un, sonra bu komutun çalıştırılması gerekir.

## 1. Föyün maddeleri
| # | Föy maddesi | Durum | Oyunda nerede | Kanıt |
|---|---|---|---|---|
| 1 | Can, mermi, bomba ekranda | **VERIFIED** | Sol üst köşe | TEST-1101: üç sayı da değiştikçe okundu |
| 2 | Göstergeler köşede, ortada yalnız nişangâh | **VERIFIED** | Bildirimler üst kenarda, uyarılar alt kenarda; nişangâh namlunun baktığı yerde | TEST-1102: ekranın orta %44 × %44'ünde başka HUD öğesi yok; nişangâh atış hattından 0 piksel sapıyor |
| 3 | "Arkanda avcı" uyarısı | **VERIFIED** | Alt kenarda kırmızı yazı: uzaklık, avcının olduğu yana `<<` / `>>` | TEST-1103: arkada anında çıktı; önde, yanda ve geri çekilirken çıkmadı |
| 4 | Aynı uyarı sesle; ses kapalıyken yazı kalır | **VERIFIED** (çalma ve yazı) | İki tonlu ses, avcı yaklaştıkça sıklaşır | TEST-1104: efekt %0'da ve genel ses %0'da yazı kaldı |
| 5 | Bomba isabetinde ve vurulunca sarsıntı | **VERIFIED** | Kısa, sönen kamera titremesi | TEST-1105: isabette en çok 2,6°, 0,43 s; vurulunca 1,5°; ıskalayan bombada 0 |
| 6 | Motor, ateş, patlama, uyarı sesleri; motorun perdesi gazla değişiyor | **VERIFIED** (üretim ve değer) | — | TEST-1106: %10 gazda 51 Hz, %100 gazda 77 Hz |
| 7 | Esc → duraklat → Ayarlar → geri | **VERIFIED** | Duraklatma menüsünde AYARLAR; GERİ ya da Esc | TEST-1107 |
| 8 | Müzik ve efekt ayrı ayrı | **VERIFIED** | AYARLAR ve ana menüde SEÇENEKLER | TEST-1108: biri değişince öteki değişmedi |
| 9 | Sarsıntı azaltılır / kapatılır | **VERIFIED** | SARSINTI: %100 → %50 → KAPALI | TEST-1109: %50'de yarı güç, kapalıyken 0 |
| 10 | Dost / düşman şekille de ayrılıyor | **VERIFIED** | GPS'te uçağın bakır üçgen, düşmanlar gri altıgen, altta açıklama; ekranda düşman işaretleri altıgen | TEST-1110 |
| 11 | HUD'da ve menülerde insan yok | **VERIFIED** (resimlere bakıldı, liste testte) | — | TEST-1111, §3 |

KULLANICI: klavyeyle oynamak; seslerin ve müziğin kulağa nasıl geldiğini, sarsıntının rahat olup olmadığını değerlendirmek.

## 2. Kod
| Dosya | Görev |
|---|---|
| `ArkaUyarisi` (yeni) | Arkadaki avcıyı bulur, yazıyı gösterir, sesi çalar. Yazı sese bağlı değildir |
| `EkranSarsintisi` (yeni) | Ana kamerada; takip kamerası dönüşü kurduktan sonra küçük bir dönüş ekler |
| `HudSekil` (yeni) | Üçgen, altıgen, seçim çizgisi, nişangâh: kodla çizilir, koyu kenarlı |
| `Muzik` (yeni) | Bölümün müziği; duraklatınca da çalar ki Ayarlar'da duyulsun |
| `OyunAyarlari` | Müzik, efekt, sarsıntı; iki menünün ortak ayar listesi (`Liste`) |
| `DuraklatmaMenusu` | AYARLAR sayfası (bütün haftalarda çalışır) |
| `AnaMenu` | SEÇENEKLER aynı listeyi gösterir |
| `SesBankasi`, `MotorSesi` | Uyarı sesi; bütün efektler efekt ayarına uyar |
| `Bolum5Hud`, `Bolum5Gps` | Yeni yerleşim, nişangâh, şekiller, GPS açıklaması |
| `Patlama` | `SonHasar`: son patlama kaç hedefe gerçekten hasar verdi (isabet mi?) |
| `Lab11SceneBuilder` (yeni, Editor) | Sahneye uygulama |

## 3. İnsan denetimi (madde 11)
Bakılan resimler (16.12.2026): menü arka planı (boş kokpitli uçak), düğme takımı, hız kadranı ve ibresi, gaz kolu plakası ve
topuzu, sekiz hafta önizlemesi (`Logs/lab11/gorsel/onizlemeler.png`). Hiçbirinde insan ya da yüz yok. `Lab11Tests` HUD'un ve duraklatma menüsünün
kullandığı resimleri bu listeyle karşılaştırır: yeni bir resim eklenirse test, bakılana kadar kalır.

## 4. Sınırlar
- Müzik yalnız Bölüm 5'te var; efekt sesi ayarı Bölüm 4'te de geçerli (öteki haftalarda ses yok).
- Nişangâh sabit ekran ortasında değil, namlunun baktığı yöndedir (D-156).
- Gemi ve avcı işaretleri hedefin üstünde, yani bazen ekranın ortasında görünür: gösterge değil hedef işaretidirler ve
  Hafta 10 durumların oyunda görünmesini ister.
