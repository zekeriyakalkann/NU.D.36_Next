# Hafta 4–13 görsel iyileştirme (27.12.2026)

Kaynak: kullanıcı isteği (27.12.2026): "aynı iyileştirme ve geliştirmeleri diğer haftalar için de". Kararlar: D-189 … D-200. Föy gereksinimi değildir. Föy nesneleri, konumları, çarpıştırıcıları, betikleri ve değerleri aynıdır; yeni sahne açılmadı. İlk üç hafta: `Hafta1-3_Gorsel.md`.

## 1. Ne değişti

| Hafta | Sahne | Önce | Şimdi |
|---|---|---|---|
| 4 | Rota04, Rota04Hud | Düz renkli arazi, silindir üs ve hedefler | Hafta 2–3'ün manzarası; pist, bez hangarlar, rüzgâr tulumu; keşif hedefleri çadırlı kamplar. Hedef ve üs işaretleri ışık sütunu ve zemin halkası |
| 5 | Rota05 | Düz renkli arazi, küp mevziler | Aynı manzara, bölümün kendi tepeleri ve nehri; mühimmat mevzileri kum torbalı sandık yığını, vurulunca enkaz; uçaksavar ve ses dinleyicisi gerçek biçiminde; patlamada şok dalgası, ateş ve duman |
| 6 | Bolum3_GriKutu | Gri kutular | Hâlâ gri kutu (föyün aşaması bu), ama masa üstü maket gibi: 200 m çizgili karton zemin, temiz renkler, yarı saydam alanlar |
| 7 | Rota07 | Çok karanlık, düz renkli zemin | Ay ışığında okunur arazi: tarlalar, orman, kayalık tepeler, ışıldayan su, yıldızlar ve Samanyolu; projektör ve fener araziyi, ağaçları ve suyu aydınlatır; şafakta hepsi birlikte aydınlanır |
| 8 | Bolum4_KursunDaglari | Tek dokulu sarı arazi | Kaya duvarları, karlı doruklar, çam ormanı, taş balast, nehir; tren, viyadük, istasyon ve hangarlarda ahşap, taş, perçinli sac yüzeyler; trenin üstündeki işaret ışık sütunu |
| 9–12 | Bolum5_KartalGecidi | Tek dokulu arazi, düz deniz | Kayalık geçit, kumsal ve kırılan dalgalar, köpüklü deniz; pas izli perçinli gemiler, tanklara boya ve kir |
| 13 | AnaMenu | Boş fon önünde uçak | Kapak resmi oyunun içinden; hafta kartlarının önizlemeleri yenilendi |

## 2. Nasıl çalışır

| Parça | Dosya | Not |
|---|---|---|
| Bölümün arazisi | `ManzaraHaritasi.cs`, `ManzaraYeri.cs` | Manzara sistemi her sahnede o bölümün kendi yükseklik haritasını çizer. Bölüm 4–5'te Unity Terrain, Hafta 7'de gece arazisi **çarpıştırıcı olarak kalır, yalnız çizilmez** |
| Örtü haritası | `Scripts/Editor/OrtuHaritasi.cs` → `Manzara/Dokular/Ortu_*.png` | Çakıl, kum, toprak ve tarlanın nerede olduğu; haritanın kendi fonksiyonlarından üretilir (8 km, 2 m/piksel) |
| Yapı yüzeyleri | `YapiYuzeyi.shader`, `YapiMalzemeleri.cs` | Eski malzeme dosyaları yerinde kaldı; beton, taş, ahşap, sac, perçin, kiremit, asfalt, kum torbası ve kaya deseni gerçek ölçüde eklenir |
| Gece | `ManzaraOrtami.SahneyiIzle` | Işık ve sisi her karede sahneden alır; `Safak` değişmedi |
| İşaret ışıkları, maket | `IsaretIsigi.shader`, `Maket.shader`, `MaketGok.shader` | Sütunlar kameraya yaklaşınca solar |
| Kurulum | `Hafta456Gorsel.cs`, `Hafta789Gorsel.cs`, `HaftaYapilari.cs` | Menü: NU36 → Görsel. Tekrar çalıştırılabilir. Bir bölüm Lab kurucusuyla yeniden kurulursa bunlar **en son** çalıştırılır |

## 3. Bulunan ve düzeltilen hatalar
- Hafta 5'in ses dinleyicisi Tepe 3'ün eteğinde 8 m toprağın içindeydi (eski hata). Artık zeminin üstünde duruyor; yalnız yüksekliği değişti.
- Tek renk çadır bezleri iki yüzlü çizilince kendi gölgesinde kalıp kararıyordu: tek yüz yeterli.
- Denizde ve uzak kayalarda dokunun tekrarı ızgara gibi görünüyordu: her dalga katmanı ayrı açıda, uzakta ince kabartma kapanıyor.
- Dik kayalarda ot bitiyordu: eğim sınırı eklendi.
- Görünen zemin, dik yerlerde çarpışma zemininden 20 metreye kadar ayrılıyordu: kareler iki yerde farklı köşegenden üçgene bölünüyordu. Bölüm 4 ve 5 ile gece haritasında artık aynı köşegen kullanılıyor (fark en çok 15 cm, testte denetlenir).

## 4. Sınırlar
- Ağaçların çarpışması yoktur (önceki sürümde de yoktu).
- Hafta 7'nin düz tepeli tepeleri kâğıt haritanın ölçüsüdür (D-085); biçimleri değiştirilmedi.
- Gemiler ve tanklar eski modellerdir; yalnız yüzeyleri değişti.

## 5. Kare süreleri (derlenmiş oyun, 1920×1080, 27.12.2026)
Hedef (Hafta 12): güçlü bilgisayar 16,6 ms, zayıf bilgisayar 33,3 ms. Ortanca / en uzun kare (ms):

| Sahne | RTX 3050, yüksek | RTX 3050, düşük | Intel UHD, düşük |
|---|---|---|---|
| Rota02 | 9,9 / 14,4 | 3,3 / 8,3 | 26,7 / 29,9 |
| Rota03 | 13,0 / 16,1 | 3,7 / 8,9 | 29,6 / 34,2 |
| Rota04Hud | 10,6 / 14,9 | 3,9 / 9,1 | 27,5 / 31,2 |
| Rota05 | 7,2 / 11,5 | 3,3 / 8,0 | 24,2 / 28,0 |
| Rota07 | 6,4 / 10,7 | 3,9 / 6,8 | 16,3 / 19,6 |
| Bölüm 4 | 8,9 / 12,9 | 3,5 / 9,5 | 23,7 / 31,5 |
| Bölüm 5, en kalabalık an | 9,8 / 16,8 | 4,8 / 9,0 | 26,5 / 32,6 |

- Zayıf bilgisayarda hedefi yalnız Rota03 az aşar (en uzun kare 34,2 ms).
- Yüksek grafikte Bölüm 5'te 1504 karenin biri 16,6 ms'yi geçti (16,8 ms).
- Intel UHD gibi tümleşik kartlarda GRAFİK: DÜŞÜK seçilmeli: yüksek grafik orada Bölüm 5'te kare başına 119 ms sürüyor (Hafta 12'de 68 ms).
- Ölçüm bölüm başındaki görüntüyle, birkaç saniye için yapıldı; bölümün tamamı ölçülmedi.
