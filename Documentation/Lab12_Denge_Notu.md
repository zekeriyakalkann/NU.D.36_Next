# Denge notu — Hafta 12

**Araştırma sorusu:** Oyuncular Bölüm 5'te en çok nerede ve neden vuruluyor?

> `BEKLİYOR` yazan yerler en az üç kişinin oynadığı testin kayıtlarıyla doldurulacak. Ölçülmemiş hiçbir sayı buraya yazılmadı.

## 1. Oyun testi
| | |
|---|---|
| Oyuncu sayısı, tarih | BEKLİYOR |
| Uçuş ve vurulma sayısı | BEKLİYOR (`OyunTesti/sonuc/sonuc.html`) |
| En çok vurulunan yer | BEKLİYOR (`vurulma_haritasi.png`) |
| Sorunun cevabı | BEKLİYOR |

## 2. Değişen değerler
| Değer | Nerede | Eski | Yeni | Dayandığı sayı |
|---|---|---|---|---|
| İtibar eşiği (Bölüm 2 / 3 / 4 / 5) | `Sefer.Esikler` | 80 / 180 / 300 / 420 | BEKLİYOR (en az biri) | BEKLİYOR: kazanılan itibarın en azı, ortalaması, en çoğu |
| Avcının ateş aralığı | `DusmanUcagi.atisAraligi`, Bölüm 5 | 0,25 s | BEKLİYOR | BEKLİYOR: dakikada avcıdan vurulma |
| Avcının isabeti (saçılma) | `DusmanUcagi.sacilma`, Bölüm 5 | 1,2° | BEKLİYOR | BEKLİYOR: isabet yüzdesi |
| Aynı anda avcı sayısı | `KorumaUcuslari.ayniAnda`, Bölüm 5 | 2 | BEKLİYOR | BEKLİYOR: vurularak biten uçuş |

Üç avcı değerinden en az birinin değişmesi yeter. Gerekçe: BEKLİYOR.

## 3. En kalabalık an
**Nasıl kuruldu:** Derlenmiş oyun, 1920×1080, 30 s. Geliş düzeni hep aynı (tohum 48213): 7 gemi gelmiş, aynı anda 4 gemi
kıyıya geliyor, karada 11 tank, 2 avcı; oyuncu ateş ediyor, bombalar patlıyor. Ölçen: `KareOlcumu`.

| Durum | Ortalama | %95 | %99 | En uzun kare | Hedef | Sonuç |
|---|---|---|---|---|---|---|
| RTX 3050 Laptop, grafik yüksek (3 ölçüm) | 8,0 ms | 9,8 ms | 11,0 ms | 14,4 ms | 16,6 ms | **Altında** |
| Intel UHD (zayıf), grafik yüksek | 68,5 ms | 71,6 ms | 73,8 ms | 74,4 ms | 33,3 ms | Üstünde |
| Intel UHD (zayıf), grafik düşük | 24,4 ms | 27,5 ms | 28,0 ms | 28,9 ms | 33,3 ms | **Altında** |

İşlemci her ölçümde i5-11400H. Daha zayıf bir işlemci denenmedi.

**Profilleyici görüntüsü:** `Lab12_Gorseller/profil_en_kalabalik_an.png` (geliştirici derlemesi; bu 5 saniyenin ortalaması 8,8 ms).

**En pahalı iş: görüntünün çizilmesi**, 8,7 ms'lik karenin 5,1 ms'si. İçinde:
- Ana kamera 2,1 ms, sağ üstteki kıyı kamerası 1,8 ms: ikinci kamera neredeyse ana kamera kadar pahalı.
- Tek başına en pahalı iş ağaçların çizimi (`TreeRenderer.Render`): 1,2 ms.
- Bizim kodumuzun en pahalısı HUD (`Bolum5Hud`): 0,1 ms.

## 4. Nesne havuzu
| 30 s kalabalık an | Havuz açık | Havuz kapalı |
|---|---|---|
| Alınan nesne (mermi, alev, kıvılcım, patlama, duman) | 1467–1497 | — |
| Yeni yaratılan | 12 | hepsi |
| Ortalama kare | 8,0 ms | 8,1 ms |
| En uzun kare | 13,6–14,4 ms | 14,6 ms |

**Dürüst sonuç:** Havuz yeni nesne yaratmayı yaklaşık yüzde bire indirdi, ama bu bilgisayarda kare süresini ölçülebilir biçimde
değiştirmedi. Kare süresini asıl düzelten, aşağıdaki iki hatanın giderilmesi oldu.

## 5. Hatalar
Aşağıdaki ikisi oyunculu testte değil, **ölçüm sırasında** bulundu. Oyunculu testte bulunacak hata: BEKLİYOR.

### Hata 1: Tank karaya çıkınca oyun takılıyor
- **Adımlar:** 1) Bölüm 5'i başlat. 2) Gemilerin yanaşmasını bekle. 3) Karada 8–9 tank varken yenisinin karaya çıkmasını izle.
- **Beklenen:** Oyun akıcı kalır, kare 16,6 ms'yi geçmez.
- **Gerçekleşen:** Oyun bir an donar: tek kare 50–333 ms.
- **Neden:** Tank yolunu ararken (`KiyiYolu`) her 1,5 metrede sahnedeki 71 engelin hepsine uzaklık soruluyordu (`CikarmaTanki.Update` 167 ms).
- **Düzeltme:** Yalnız çizginin yakınındaki engellere soruluyor; yol kuralı aynı.
- **Doğrulama:** Yol araması en çok 2,1 ms. Üç ölçümde 16,6 ms'yi geçen kare yok. Test: `TankPath_IsFoundWithoutAHitch`. Önceki hâlin
  görüntüsü: `Lab12_Gorseller/profil_takilma_duzeltmeden_once.png`.

### Hata 2: GRAFİK düğmesi derlenmiş oyunda çalışmıyor
- **Adımlar:** 1) `Builds\Windows_Oyun\NU.D.36.exe`'yi aç. 2) SEÇENEKLER → GRAFİK'e tıkla.
- **Beklenen:** YÜKSEK ile DÜŞÜK arasında değişir.
- **Gerçekleşen:** Hep YÜKSEK kalır; zayıf ekran kartında oyun saniyede 15 karede kalır.
- **Neden:** Düşük seviye (`Mobile`) proje ayarında Windows derlemesinden çıkarılmıştı; editörde göründüğü için fark edilmemişti.
- **Düzeltme:** Seviye derlemeye alındı.
- **Doğrulama:** Derlenmiş oyunda Intel UHD 68,5 ms → 24,4 ms. Test: `BothGraphicsLevels_AreInTheWindowsPlayer`.
