# Lab 12 (Hafta 12): Denge — Uygulama

- **Plan:** `Lab12_Plan.md`. **Kararlar:** `DecisionLog.md` D-161 … D-168. **Test sonuçları:** `TestReport.md` §20. **Denge notu:** `Lab12_Denge_Notu.md`.
- **Sahne:** Yeni sahne yok ve hiçbir sahne dosyası değişmedi. İzleyici oyun açılınca kendini kurar; Bölüm 1–5'in hepsinde çalışır.

## 1. Föyün maddeleri
| # | Föy maddesi | Durum | Nerede | Kanıt |
|---|---|---|---|---|
| 1 | Olay kaydı, zaman ve konum | **VERIFIED** | `Kayitlar/ucus_*.csv` | TEST-1201: Bölüm 5'te bir uçuşun bütün olayları; beş bölümün hepsinde uçuş sonu |
| 2 | Kişisel bilgi yok, rastgele kimlik | **VERIFIED** | 8 haneli oturum no | TEST-1202: dosyada kullanıcı ve bilgisayar adı yok |
| 3 | Önceden bilgi, kapatabilme | **VERIFIED** | İlk açılışta KAYDET / KAYDETME; ayarlarda OYUN KAYDI | TEST-1203: cevaptan önce ve kapalıyken satır yazılmadı |
| 4 | Üç kişiyle test, gözlem formları | **BLOCKED** (kişiler) | `OyunTesti/gozlem_formu.html` hazır | — |
| 5 | Vurulma haritası | **PARTIALLY VERIFIED** | `Lab12Cozumleme` | Araç yapay veriyle denendi (`Logs/lab12/arac_denemesi`); gerçek veri yok |
| 6 | İtibar eşiği veriye göre | **BLOCKED** (veri) | İtibar, eşikler ve SEFER sayfası çalışıyor | TEST-1206 |
| 7 | Avcının saldırganlığı veriye göre | **BLOCKED** (veri) | Ölçüler kayıtta ve raporda | — |
| 8 | Profilleyici görüntüsü, en pahalı iş, kare süresi | **VERIFIED** | `Lab12_Gorseller/`, denge notu §3 | Derlenmiş oyunda ölçüldü |
| 9 | Nesne havuzu | **VERIFIED** | `NesneHavuzu` | TEST-1209: 160 atış, 320 nesne, 29 yeni; aynı mermi yeniden vuruyor |
| 10 | Kare süresi hedefin altında | **VERIFIED** | Denge notu §3 | RTX 3050: en uzun 14,4 ms. Intel UHD, grafik düşük: en uzun 28,9 ms |
| 11 | Testte bulunan hata yazıldı ve düzeltildi | **PARTIALLY VERIFIED** | Denge notu §5 | İki hata yazıldı ve düzeltildi, ama ikisi de ölçümde bulundu; oyunculu testten hata bekleniyor |
| 12 | İlerleme sürüm numaralı dosyada | **VERIFIED** | `ilerleme.json` (`surum`: 1), SEFER sayfası | TEST-1212: dosya yeniden okununca aynı; bozuk dosyada yedek |

## 2. Kod
| Dosya | Görev |
|---|---|
| `BolumIzleyici` | Bölümü tanır, olayları dinler, sonucu itibara çevirir, ekrana yazar |
| `OlayKaydi` | İzin, oturum numarası, CSV satırı |
| `Sefer`, `Ilerleme` | Bölüm listesi, itibar kuralı, eşikler; kayıt dosyası |
| `NesneHavuzu`, `HavuzUyesi` | Mermi, namlu alevi, kıvılcım, patlama, duman; `SesBankasi` ses kaynaklarını yeniden kullanır |
| `KareOlcumu` | Yalnız derlenmiş oyunda, komut satırıyla: kalabalık anı kurar ve ölçer |
| `AnaMenu`, `OyunAyarlari`, `DuraklatmaMenusu` | SEFER sayfası, izin levhası, OYUN KAYDI ayarı |
| `KiyiYolu`, `YolEngeli` | Takılmanın düzeltmesi |
| `Lab12Cozumleme`, `Lab12Profil` (Editor) | Vurulma haritası ve tablolar; profil raporu ve penceresi |
| `Tools/Denge/kayitlari_topla.ps1` | Kayıtları toplar ve çözer |

## 3. Dosyaların yeri
`%USERPROFILE%\AppData\LocalLow\DefaultCompany\NU.D.36_Unity\`: `Kayitlar\*.csv`, `ilerleme.json`, `ilerleme.json.yedek`.
Editörde her şey `Editor` alt klasörüne gider; testler geçici klasör kullanır.

## 4. Testten sonra yapılacaklar
1. `kayitlari_topla.ps1` → `OyunTesti/sonuc/sonuc.html`.
2. En az bir eşiği değiştir (`Sefer.Esikler`). 3. Avcının bir değerini **yalnız Bölüm 5 sahnesinde** değiştir (prefab Bölüm 4'te de kullanılıyor).
4. Bulunan bir hatayı yaz ve düzelt. 5. Denge notundaki `BEKLİYOR` satırlarını doldur.

## 5. Sınırlar
- Bombalar havuzda değil (uçuşta altı tane).
- Rota07'de uçak pistte durur; kalkış, tekerlek yerden kesilince yazılır.
- KAYDETME diyen oyuncunun itibarı yine saklanır, uçuşu kaydedilmez.
