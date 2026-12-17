# Lab 12 (Hafta 12): Denge — Plan

- **Kaynak:** Föy metni "Laboratuvar Föyü: Denge" (12 madde), 16.12.2026'da yapıştırıldı. Teslim tarihi ve sayı verilmedi.
- **Kullanıcı kararı (16.12.2026):** Öneriler kabul edildi; plan yazılıp doğrudan geliştirmeye geçilecek, ilgili sahnede
  (`Bolum5_KartalGecidi`) çalışılacak, yeni oyun sahnesi açılmayacak.
- **Kural:** Oyun testi sonucu uydurulmaz. 4, 5, 6, 7 ve 11. maddeler en az üç kişi oynamadan tamamlanmış sayılmaz.

## 1. Gereksinimler ve testler
| REQ / TEST | Föy maddesi | Çözüm |
|---|---|---|
| 1201 | Her uçuşta olay kaydı: kalkış, vurulma, bomba, hedef, bölüm sonu; zaman ve konum | `BolumIzleyici` beş bölümün olaylarını dinler, `OlayKaydi` CSV satırı yazar |
| 1202 | Ad, e-posta, cihaz adı yok; rastgele kimlik | Her oyuncuya yeni 8 haneli rastgele oturum kimliği; kimlik bilgisayardan türetilmez |
| 1203 | Kayıttan önce bilgi, kapatabilme | İlk açılışta bilgi levhası (KAYDET / KAYDETME); ayarlarda OYUN KAYDI. Cevap yoksa kayıt yok |
| 1204 | En az üç kişiyle test, gözlem formları | Form, yönerge ve araştırma sorusu hazırlanır. **Test kullanıcıda** |
| 1205 | Vurulma yerleri haritada | `Lab12Cozumleme`: kayıtlardan Bölüm 5 haritasına nokta + ısı haritası ve özet. **Veri bekliyor** |
| 1206 | İtibar eşiği veriye göre değişti | İtibar ve eşikler (`Sefer`) kurulur; değişiklik **veri bekliyor** |
| 1207 | Avcının saldırganlığı veriye göre | Ölçülenler: avcı atışı, isabet, dakikadaki vurulma. Değişiklik **veri bekliyor** |
| 1208 | En kalabalık anın profil görüntüsü, en pahalı iş, kare süresi | `KareOlcumu` oyunun içinde kalabalık anı kurar ve ölçer; Profiler penceresinin görüntüsü alınır |
| 1209 | Mermi ve patlamalar havuzdan | `NesneHavuzu`: mermi, namlu alevi, kıvılcım, patlama, su sıçraması; ses kaynakları da yeniden kullanılır |
| 1210 | Kare süresi 16,6 ms altında | Bu bilgisayarda derlenmiş oyunda ölçülür (ortalama, %95, %99) |
| 1211 | Testte bulunan bir hata yazıldı ve düzeltildi | Hata raporu şablonu. **Test bekliyor** |
| 1212 | İlerleme sürüm numaralı dosyada | `Ilerleme`: `ilerleme.json`, `surum` alanı, yedekli yazma, bozuk ya da yeni sürümlü dosyayı silmeden kenara alma |

## 2. İtibar (INFERRED; föy sayı vermiyor)
- Bölüm tamamlanınca 100 + kalan canın yarısı (en çok 150); başarısız bitince yapılan işin oranına göre en çok 40.
- Her bölümün **en iyi** sonucu sayılır, yani aynı bölümü tekrarlayarak itibar biriktirilemez.
- İlk eşikler: Bölüm 2: 80, Bölüm 3: 180, Bölüm 4: 300, Bölüm 5: 420. Testten sonra kayda göre en az biri değişecek.
- Açılan bölüm yeniden kilitlenmez (eşik sonradan yükselse bile).
- Ana menüde yeni **SEFER** sayfası (Bölüm 1–5). TÜM HAFTALAR ve GÖREVE BAŞLA kilitsiz kalır.

## 3. Araştırma sorusu
"Oyuncular Bölüm 5'te en çok nerede ve neden vuruluyor?" Her kişi önce Bölüm 1'i (ısınma ve itibar verisi), sonra Bölüm 5'i
iki kez oynar.

## 4. Sınırlar ve riskler
- **Havuz:** Geri verilen mermi yok olmaz, gizlenir. Eski haftaların davranışı aynı kalmalı: bütün testler yeniden koşulur.
- **Testler oyuncunun kaydına yazmamalı:** Editör ayrı klasör kullanır.
- **Sahneler:** İzleyici kendini oyun açılınca kurar, sahne dosyaları değişmez. Avcı ayarı testten sonra yalnız Bölüm 5 sahnesinde değişir.
- **Bombalar** havuza alınmaz: uçuş başına altı tanedir ve föy yalnız mermi ile patlamayı ister.
