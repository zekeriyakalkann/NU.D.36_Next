# Lab 10 / Hafta 10 "Düşman Hattı" — Plan (2026-12-16)

Kaynak: kullanıcının 2026-12-16'da yapıştırdığı 11 maddelik föy ("Bölüm 5'in düşmanlarına akıl ver: gemi, tank ve avcı
kendi durumunu bilsin, oyuncuyu görsün, yolunu bulsun"). Föyde sayı, çizim, teslim tarihi yok. Kullanıcı onayı: plan ve
geliştirme birlikte, **yeni sahne yok**, her şey `Bolum5_KartalGecidi` sahnesinde.

## 1. Gereksinimler (hepsi CONFIRMED) ve yaklaşım
| REQ | Föy maddesi | Yaklaşım |
|---|---|---|
| 1001 | Gemi durumu görünüyor: Açıkta → Yanaş → İndir → Çekil | `CikarmaGemisi.Hal`; gemi işaretinde ve sol üstteki "GEMİLER" satırında |
| 1002 | Boşalan gemi kıyıdan çekilip koydan çıkıyor | Şeritlerin arasından koy ağzının dışına giden rota; ancak orada kaybolur |
| 1003 | Avcının beş durumu: Devriye → Tespit → Takip → Ateş → Geri çekil | Yeni `AvciAkli` bileşeni; durum işarette ve "AVCILAR" satırında |
| 1004 | Yalnız burnunun önündeki konide görür | Menzil + yarım açı; GPS'te koni çizilir |
| 1005 | Dağ / kayalık arkasında izini kaybeder | Arazi + Yapı katmanlarına ışın (Hafta 5 kuralı); koya kayalıklar |
| 1006 | Ateş sesine döner | Oyuncunun makinelisi, yarıçap içinde, ses hızı gecikmesiyle |
| 1007 | Canı azalan avcı gemilerin üstüne çekilir | Eşik altında ateş etmez, gemilerin üstünde döner |
| 1008 | Tank toplanma noktasına yolunu bulur, enkaz / kayadan dolaşır | Izgara üstünde A* (`KiyiYolu`), engel bileşeni `YolEngeli`, engel belirince yeniden hesap |
| 1009 | Geliş sırası ve yanaşma yerleri tohumdan; tohum ekranda | `CikarmaDuzeni` (saf fonksiyon), HUD "TOHUM n" |
| 1010 | Aynı tohum aynı düzen; yeni başlatmada yeni tohum | R = yeni tohum, Y = aynı tohum; Inspector'da sabit tohum alanı |
| 1011 | İnsan görünmüyor | Yeni parçalar: kaya, enkaz tank; ad ve model testi |

## 2. Değerler (INFERRED, hepsi Inspector alanı)
Gemi: son 400 m "Yanaş"; çıkışta 11 m/s. Avcı: görüş 1400 m, ±45°; 1,2 s görünce Takip; 1,5 s göremeyince iz kaybı, 8 s
arama; duyma 1200 m, 343 m/s; can 120, %50'de geri çekilme. Yanaşma yerleri |z| ≤ 600 m, gemiler arası en az 250 m.
Toplanma alanı geçidin ağzında, kıyıdan ~200 m içeride. Izgara 4 m.

## 3. Korunanlar
`DusmanUcagi` Bölüm 4 ile ortak: akıl bileşeni yoksa eski davranış aynen sürer. Diğer sahneler bayt bayt değişmez. Hafta 9
testleri geçmeye devam eder; yalnız yeni kuralla çelişen beklentiler (park yeri, süre sınırı) bilerek güncellenir.

## 4. Testler
TEST-1001 … TEST-1011 gereksinimlerle aynı numarada: `Lab10Tests` (EditMode), `Lab10PlayTests` (PlayMode), görüntüler
`Lab10GorselKayit`. Sonra bütün testler, `BuildWindowsOyun`, belgeler.

## 5. Riskler
Tankın köşe kesip engele sürtmesi (ölçülecek), avcının oyuncuyu hiç bulamaması (devriye rotası konileri koyun üstünden
geçirir), yeni kayalıklara çarpma (gemi yollarından uzak, `Arazi` katmanında: uçuş yardımı onları zemin sayar).
