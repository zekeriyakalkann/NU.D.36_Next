# Lab 10 (Hafta 10): Düşman Hattı — Uygulama

- **Plan:** `Lab10_Plan.md`. **Kararlar:** `DecisionLog.md` D-147 … D-153. **Test sonuçları:** `TestReport.md` §18.
- **Sahne:** `Bolum5_KartalGecidi`, yerinde değiştirildi (kullanıcı: yeni sahne yok). Diğer sahneler değişmedi.
- **Uygulayan araç:** **NU36 → Lab 10 → Apply Dusman Hatti To Bolum5** (`Lab10SceneBuilder.Apply`). Yeniden çalıştırılabilir.
  Hafta 9'un "Rebuild Bolum5" komutu sahneyi baştan kurar; ondan sonra bu komut da çalıştırılmalı.

## 1. Föyün maddeleri
| # | Föy maddesi | Durum | Oyunda nerede | Kanıt |
|---|---|---|---|---|
| 1 | Gemi durumu: Açıkta → Yanaş → İndir → Çekil | **VERIFIED** | Geminin işaretinde ve sol üstteki GEMİLER satırında | TEST-1001: dört durum bu sırayla, HUD'da okundu |
| 2 | Boşalan gemi çekilip koydan çıkıyor | **VERIFIED** | Geri çıkar, döner, şeritlerin arasından koy ağzına gider | TEST-1002: x = 3 980 m'de (burunların dışında) kayboldu |
| 3 | Avcının beş durumu | **VERIFIED** | Avcının işaretinde (renk de değişir) ve AVCILAR satırında | TEST-1003: Devriye → Tespit → Takip → Ateş → … → Geri çekil |
| 4 | Yalnız burnunun önündeki konide görür | **VERIFIED** | Menzil 1 400 m, ±45°; koni GPS'te çizili, görünce kırmızı | TEST-1004: 250 m arkasında 30 s fark etmedi |
| 5 | Dağ / kayalık arkasında izini kaybeder | **VERIFIED** (dağ ile) | Görüş hattı kesilince 1,5 s sonra Tespit (son görülen yeri arar), sonra Devriye | TEST-1005. Koydaki üç kayalık aynı kuralla engeller; ayrı test edilmedi |
| 6 | Ateş edince sesin yönüne döner | **VERIFIED** | 1 200 m içinde; ses 343 m/s ile gider | TEST-1006: 600 m arkadan ateş, 1,8 s sonra duydu, burnunu çevirdi; 1 700 m'den duymadı |
| 7 | Canı azalan avcı gemilerin üstüne çekilir | **VERIFIED** | Can %50'ye inince ateşi keser, gemilerin üstünde döner | TEST-1007: en çok 400 m uzaklaştı, atış yok |
| 8 | Tank yolunu kendi bulur, enkaz ve kayadan dolaşır | **VERIFIED** | Kumsalın arkasında 18 kaya, 4 enkaz tank; toplanma noktası geçidin ağzında (GPS'te kırmızı kare) | TEST-1008: 6 tank da vardı, engele en az 3,0 m; önüne yeni enkaz konunca yeniden hesapladı |
| 9 | Geliş sırası ve yanaşma yerleri tohumdan; tohum ekranda | **VERIFIED** | TOHUM satırı (geliş sırasıyla) ve son panel | TEST-1009 |
| 10 | Aynı tohum aynı düzen; yeni başlatmada yeni tohum | **VERIFIED** | Bölüm bitince **R** yeni düzen, **Y** aynı düzen | TEST-1010: aynı tohumla 8 geminin yeri aynı |
| 11 | Hiçbir yerde insan görünmüyor | **VERIFIED** (ad ve model denetimi) | Yeni parçalar kaya, çelik engel, boş enkaz tank | TEST-911 sahnenin yeni hâliyle geçti |

KULLANICI: klavyeyle oynayarak zorluğu ve görünüşü değerlendirmek.

## 2. Kod
| Dosya | Görev |
|---|---|
| `AvciAkli` (yeni) | Avcının beş durumu, görüş konisi, görüş hattı, işitme, geri çekilme. `DusmanUcagi` yalnız uçar ve ateş eder |
| `CikarmaDuzeni` (yeni) | Tohumdan düzen: yanaşma yerleri, geliş sırası, gecikmeler (saf fonksiyon) |
| `KiyiYolu`, `YolEngeli` (yeni) | 4 m'lik ızgarada A*, engellere 4,5 m pay, yolu düzleştirme; engel listesi |
| `CikarmaGemisi` | `SimdikiHal` (föydeki adlar), koydan çıkış yolu |
| `CikarmaTanki` | Karaya çıkınca yolunu planlar, yeni engelde yeniden planlar, öndeki tanka yol verir |
| `CikarmaFilosu` | Tohum seçimi (`SonrakiTohum`, `sabitTohum`), şerit başına düzen |
| `KorumaUcuslari`, `KartalGecidiGorevi`, `Bolum5Hud`, `Bolum5Gps` | Bağlantılar, Y tuşu, durum satırları, koniler |
| `Lab10SceneBuilder` (yeni, Editor) | Sahneye uygulama |

Belirli bir düzeni göstermek için: sahnede `Cikarma Filosu` → **Sabit Tohum** alanına sayı yazılır (0 = her seferinde yeni).

## 3. Sınırlar
- Aynı tohum aynı **düzeni** verir. Hangi şeride ne zaman yeni gemi geldiği, oyuncunun o şeritteki gemiyi ne zaman durdurduğuna bağlıdır.
- Karadaki tanklar vurulamaz (Hafta 9'daki gibi); enkazlar sahnede hazır durur.
- Kayalıklar GPS haritasında görünmez (harita araziden çizilir).
