# Hafta 1–3 görsel iyileştirme (27.12.2026)

Kaynak: kullanıcı isteği (27.12.2026): "Grafiksel olarak iyileştirmeler yapmak istiyorum her haftada … ilk olarak ilk 3 haftanın". Kararlar: D-179 … D-188. Föy gereksinimi değildir; föy nesneleri, konumları, bileşenleri ve değerleri aynıdır.

**Yorum:** Hafta 1'in kendi sahnesi yoktur (D-175); konusu NU.D.36 modelidir. Bu yüzden Hafta 1'in iyileştirmesi uçağın kendisidir ve Hafta 2 (Rota02) ile Hafta 3'te (Rota03) görünür. Yeni sahne açılmadı.

## 1. Ne değişti

| Hafta | Önce | Şimdi |
|---|---|---|
| 1 · Uçak | Düz renk malzemeler, duran pervane, sabit kumanda yüzeyleri | Kumaş kaburgaları, panel ekleri ve perçinler, vernikli ahşap, fırçalanmış metal, hafif kir; dönen pervane bulanıklığı; kanatçık, irtifa ve istikamet dümeni uçağın gerçek dönüşüyle oynar. Renkler ve geometri modeldeki gibi |
| 2 · Rota02 | Boş zemin, düz gökyüzü, küre ve silindir | Aynı kamera, aynı uçuş; çevre: çayır, orman, nehir, dağlar, bulutlar. Balon: dilimli kumaş, halatlar, sepet, vinç. Uçaksavar: kum torbalı mevzi ve hedefi izleyen çift namlu. Radarın alanı zeminde: hedefi görünce yeşil, görmeyince kırmızı |
| 3 · Rota03 | Düz renkli üçgen arazi | Rota02 ile aynı dünya, her yönde sonsuz: dokulu arazi, karlı sıradağlar, su, 40 bin bitki, bulut gölgeleri, hava perspektifi |

## 2. Nasıl çalışır

| Parça | Dosya | Not |
|---|---|---|
| Arazi yüksekliği | `Scripts/Runtime/ManzaraUretici.cs` | Lab 3'ün yükseklik fonksiyonu (değişmedi, sonraki haftalar kullanıyor) + sırtlar, uzak sıradağlar, nehir. Başlangıç düzlüğü −1 m'de kalır |
| Yakın arazi | `SonsuzArazi.cs` (`manzara` anahtarı; öbür haftalarda kapalı) | Yeni pencere iş parçacıklarında hazırlanır, tek seferde değişir |
| Ufka kadar arazi | `UzakArazi.cs` | İki kaba halka, 13 km'ye kadar |
| Bitkiler | `BitkiOrtusu.cs`, `ManzaraBitki.shader` | Bitkiler ekran kartının belleğinde durur; her karede yalnız görünenlerin numarası gider |
| Işık, hava, su | `ManzaraOrtami.cs`, `Manzara/Shaderlar/` | Gölge mesafesi ve MSAA yalnız bu sahnelerde büyür; sahneden çıkınca eski değer geri gelir |
| Uçak | `UcakGorseli.cs`, `UcakYuzeyi.shader` | Model UV'siz olduğu için desenler modelin içindeki konumdan hesaplanır. Menteşe çizgileri mesh'ten ölçülür |
| Radar ve mevzi | `RadarGorseli.cs`, `RadarAlani.shader` | `Radar` bileşeninin sonucunu gösterir, kendisi karar vermez |
| Kurulum | `Scripts/Editor/Hafta123Gorsel.cs`, `ManzaraVarliklari.cs`, `ManzaraMesh.cs` | Menü: NU36 → Görsel → Hafta 1–3 Görünümünü Uygula. Tekrar çalıştırılabilir; yalnız Rota02 ve Rota03'ü kaydeder |

**Düşük kalite (DÜŞÜK):** ot yok, ağaçlar 1,1 km'ye kadar, gölge 120 m, zemin ve su sade.

## 3. Bulunan ve düzeltilen hatalar
- Pervane, kanatçıklar ve irtifa dümeni gövdenin ortasına toplanıyordu: bu parçaların kendi başlangıç noktaları var. Şimdi kendi yerlerinde dönerler (testte denetlenir).
- İstikamet dümeni yüksek kare hızında oynamıyordu: Unity'nin `ToAngleAxis` işlevi çok küçük açıları atıyor. Test yakaladı, hesap değişti.
- Yamaç dokusunun tekrarı uzakta yatay şerit yapıyordu: dokular kendi yerel ortalamasına bölünür, renk ayrıca verilir.
- Bitkiler ana iş parçacığını kare başına 14–17 ms tutuyordu: matris kopyalamak yerine kalıcı tampon kullanılır.

## 4. Sınırlar
- Ağaçların, kayaların ve arazinin çarpışması yoktur (Lab 3 kararı: arazi yalnız görseldir).
- Motor kaputunun arkasındaki tırtıklı çizgi modelin kendi geometrisidir (yuvarlak kaput, çokgen gövde). Geometri korunduğu için dokunulmadı.
- Yakın ağaçtan uzak ağaca geçiş 150 m'de noktalı bir erimeyle olur.
- Hafta 4–13: `Hafta4-13_Gorsel.md`.
