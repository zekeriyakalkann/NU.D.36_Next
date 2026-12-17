# Tüm Haftalar menüsü (2026-12-11)

Kaynak: kullanıcının isteği (2026-12-11): "Yaptığımız bütün haftaları tek bir menü üzerinde birleştir; son haftaya, tüm haftaların görünebileceği ve oynanabileceği şekilde menüyü getir." Föy yok; kararlar `DecisionLog.md` D-139 … D-141.

## 1. Ne değişti
| Öğe | Önce | Şimdi |
|---|---|---|
| Ana menü düğmesi | BÖLÜM SEÇ | **TÜM HAFTALAR** (GÖREVE BAŞLA hâlâ en son görevi, Bölüm 5'i açar; 2026-12-16'dan beri araya **SEFER** sayfası girdi, `Lab12_Implementation.md`) |
| Hafta listesi | Yalnız isimler; 8 haftayla GERİ ekranın altına taşıyordu | Sol sütunda Hafta 2–9; adım sayıya göre küçülür, GERİ ekranda |
| Ayrıntı kartı | Yok | Sağda: önizleme resmi, başlık, sahne adı ve sırası, haftanın kısa açıklaması (ne yapılır, nasıl oynanır). Fareyle üstüne gelinen ya da klavye / gamepad ile seçilen haftayı gösterir |
| Oynama | Tık | Tık ya da Enter (değişmedi) |
| Geri dönüş | Ana panel açılırdı | Haftadan Esc → ANA MENÜ ile dönünce liste, oynanan hafta seçili olarak açılır |

Her hafta sahnesinde Esc çalışır: Bölüm 3–5 (Rota07, Bölüm 4, Bölüm 5) kendi duraklatma menüsünü, eski lab sahneleri ana menünün açtığı kalıcı duraklatma menüsünü kullanır (D-083).

## 2. Haftalar
| Hafta | Sahne | Kart açıklaması (özet) |
|---|---|---|
| 2 | Rota02 | Uçak balona kendi uçar, radar (izleme; kontrol yok) |
| 3 | Rota03 | Pilot koltuğu, serbest uçuş |
| 4 | Rota04Hud | Keşif turu, süre, iniş, HUD |
| 5 | Rota05 | Sınır Hattı: saklan, mühimmat mevzilerini bombala |
| 6 | Bolum3_GriKutu | Bölüm 3 gri kutu, kronometre |
| 7 | Rota07 | Gece görevi: köprü, ışıldaklar, şafaktan önce dönüş |
| 8 | Bolum4_KursunDaglari | Treni koru |
| 9 | Bolum5_KartalGecidi | Çıkarma gemilerini durdur |

Rota04 (HUD'suz Lab 4) ayrı satır değil: Hafta 4 son hâliyle (Rota04Hud) gösterilir. Rota04 ve SampleScene build'de kalır.

## 3. Dosyalar
- `Assets/Scripts/Runtime/AnaMenu.cs`: `TumHaftalar()` listesi, `Bolum.aciklama` / `Bolum.onizleme`, panel ve kart, dönüş hafızası.
- `Assets/Scripts/Runtime/MenuDugmesi.cs`: `Secildi` olayı (üstüne gelme / seçilme).
- `Assets/Scripts/Editor/HaftalarMenu.cs`: listeyi ve resimleri AnaMenu sahnesine yazar (**NU36 → Menu → Update TÜM HAFTALAR List**, batch `-executeMethod NU36.Editor.HaftalarMenu.Guncelle`); önizleme içe aktarma ayarı.
- `Assets/UI/Haftalar/*.png`: önizlemeler (yeniden çekmek: `-runTests -testPlatform PlayMode -testFilter NU36.Tests.HaftaOnizlemeKayit`, ardından `HaftalarMenu.Guncelle`).
- Testler: `MenuTests` (liste, açıklama, önizleme), `MenuPlayTests` (kart seçimi izler, düğmeler ve kart ekranda), `HaftalarTurTests` (her hafta menüden gerçekten açılır, 2 s çalışır, Esc menüsüyle ana menüye dönülür, liste o haftada açılır).
- Sahnelerden yalnız `AnaMenu.unity` değişti; öteki sahneler bayt bayt aynı (`Logs/haftalar/sahne_md5_once.txt`).

## 4. Oyuncu
`Builds/Windows_Oyun/NU.D.36.exe`: menüyle başlar, bütün haftalar içinde (`-executeMethod NU36.Editor.BuildCommands.BuildWindowsOyun`).
