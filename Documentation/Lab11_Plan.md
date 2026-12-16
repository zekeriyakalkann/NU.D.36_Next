# Lab 11 (Hafta 11): Kokpit — Plan

Kaynak: kullanıcının 2026-12-16'da yapıştırdığı 11 maddelik föy ("Oyununa bir kokpit kur: oyuncu bilgiyi HUD'dan okusun,
arkasındaki avcıyı duysun, isabeti ekranda hissetsin"). Föyde sayı, çizim, teslim tarihi yok. Kullanıcı onayı: plan ve
geliştirme birlikte, her şey **ilgili sahnede** (`Bolum5_KartalGecidi`), yeni sahne yok.

## 1. Gereksinimler (hepsi CONFIRMED) ve yaklaşım
| REQ | Föy maddesi | Yaklaşım |
|---|---|---|
| 1101 | Can, mermi ve bomba sayısı ekranda | Sol üst köşe: "CAN %…", "MERMİ … · BOMBA …" |
| 1102 | Göstergeler köşelerde, ortada yalnız nişangâh | Orta hattaki yazılar üst ve alt kenara; yeni nişangâh (`Nisangah`): mermilerin gittiği yön |
| 1103 | "Arkanda avcı" uyarısı | `ArkaUyarisi`: uçağın arkasındaki konide, menzil içindeki avcı; alt kenarda yazı, yön ve uzaklık |
| 1104 | Uyarının sesi; ses kapalıyken yazı kalır | Kodla üretilen iki tonlu uyarı sesi; yazı sese bağlı değil |
| 1105 | Bomba isabetinde ve vurulunca sarsıntı | `EkranSarsintisi`: kamera dönüşüne kısa, sönen titreme |
| 1106 | Motor, ateş, patlama, uyarı sesleri; motorun perdesi gazla değişiyor | İlk üçü Hafta 8'den var; uyarı eklenir, perde ölçülür |
| 1107 | Esc → duraklat → Ayarlar → geri | `DuraklatmaMenusu` içine AYARLAR sayfası; Esc de geri döner |
| 1108 | Müzik ve efekt sesi ayrı | `OyunAyarlari.MuzikSesi`, `EfektSesi`; `Muzik` bileşeni (CC0 parça) |
| 1109 | Sarsıntı azaltılır / kapatılır | `OyunAyarlari.Sarsinti`: tam, yarım, kapalı |
| 1110 | Dost ve düşman şekille de ayrılır | `HudSekil`: dost bakır üçgen, düşman gri altıgen; HUD işaretleri, GPS ve GPS'in açıklaması |
| 1111 | HUD'da ve menülerde insan yüzü / çizimi yok | Menü resimlerinin gözle, HUD ve menü görsellerinin testle denetimi |

## 2. Değerler (INFERRED, Inspector alanları)
- Arka uyarısı: 800 m, burnun tam tersinden ±50°; kalkması için 950 m / 60° (titreşmesin). Geri çekilen avcı saymaz.
- Sarsıntı: bomba isabeti tam, uçağın her vuruluşu daha küçük; yaklaşık 0,5 s'de söner; eksen başına en çok 2,5° dönüş (ilk değer 1,6° idi).
- Ses adımları %100 → %75 → … → %0 (Hafta 7 menüsündeki gibi); sarsıntı %100, %50, kapalı.

## 3. Yorumlar (INFERRED)
- "Bakır üçgen, gri altıgen" föydeki sırayla dost, düşman.
- Gemi ve avcı işaretleri hedefin üstünde kalır (Hafta 10: durumlar oyunda görünmeli); onlar gösterge değil, hedef işareti.
- Nişangâh sabit ekran ortası değil, namlunun baktığı yöndür: kamera uçağı arkadan ve yukarıdan izler, sabit bir artı
  uçağın üstüne düşer ve yalan söylerdi.
- "Kokpit" kabin içi kamera değil; maddelerin hiçbiri onu istemiyor.

## 4. Korunanlar
Öteki sahneler bayt bayt değişmez. Duraklatma menüsü ve ayarlar ortak koddur: AYARLAR sayfası ve efekt sesi ayarı bütün
haftalarda çalışır. Hafta 8–10 testleri geçmeye devam eder.

## 5. Testler
TEST-1101 … TEST-1111 gereksinimlerle aynı numarada: `Lab11Tests` (EditMode), `Lab11PlayTests` (PlayMode), görüntüler
`Lab11GorselKayit`. Sonra bütün testler, `BuildWindowsOyun`, belgeler.

## 6. Riskler
- Sarsıntının kamera takibini bozması: yalnız dönüş eklenir, takip kodu her karede dönüşü baştan kurar.
- Duraklatınca müziğin susması: Ayarlar'da müzik duyulmalı, bu yüzden müzik duraklatmada da çalar.
- Uyarının sürekli ötmesi: eşikte histerezis, geri çekilen avcı hariç.
