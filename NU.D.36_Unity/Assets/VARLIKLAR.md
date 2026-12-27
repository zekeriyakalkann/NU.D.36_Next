# VARLIKLAR — Bölüm 4 · Kurşun Dağları

Hafta 8 föyü, adım 01: Bölüm 4'te kullanılan her hazır varlık (asset) için bir satır. Hazır varlıkların hepsi `Assets/Bolum4` içindedir. İndirme tarihi: 11.11.2026.

| Varlık | Proje içindeki yeri | Kaynak bağlantısı | Lisans | Değiştirildi mi |
|---|---|---|---|---|
| Lokomotif (kömür vagonuyla) ve 4 yük vagonu: `Locomotive_Front`, `Locomotive_CoalTender`, `Locomotive_Wagon`, `CargoTrain_Container`, `CargoTrain_CoalContainer` | `Bolum4/Modeller/Tren` | Quaternius, "Modular Train": https://quaternius.com/packs/modulartrain.html | CC0 1.0 | Evet: ×1,10 ölçeklendi (lokomotif 15 m). Lokomotif ile kömür vagonu tek araçta birleştirildi. Malzeme renkleri açıldı (orijinali gün ışığında neredeyse siyahtı). Geometri değişmedi |
| Ray: `RailwayTrack_Straight` | `Bolum4/Modeller/Ray` | Quaternius, "Modular Train": https://quaternius.com/packs/modulartrain.html | CC0 1.0 | Evet: Ray açıklığı 1,435 m olacak biçimde ölçeklendi (×1,139). Düz parça, ray hattının eğrisi boyunca bükülerek döşendi (`Bolum4/Meshler/Ray_*`) |
| Tank: `Tank` | `Bolum4/Modeller/Tank` | Quaternius, "Animated Tanks": https://quaternius.com/packs/animatedtanks.html | CC0 1.0 | Evet: 7 m gövde olacak biçimde ölçeklendi; kule ve namlu, kodla dönen bir pivota taşındı; animasyonlar alınmadı. Geometri değişmedi |
| Düşman uçağı: "Aeroplane" (`DusmanUcagi`, dokusuyla) | `Bolum4/Modeller/DusmanUcagi` | Poly Pizza, yazar **Gilang Romadhan**: https://poly.pizza/m/9VeIc0cybp4 | CC BY 3.0. Yazar: Gilang Romadhan | Evet: GLB biçiminden Blender'la FBX'e çevrildi (`Tools/Blender/bolum4/glb_to_fbx.py`) ve dosya adı değiştirildi. 11 m kanat açıklığına ölçeklendi; dokusu yeni bir malzemeye bağlandı. Geometri değişmedi |
| Çam ağaçları (`PineTree_1–3`), kayalar (`Rock_1`, `Rock_2`, `Rock_Moss_1`, `Rock_Moss_3`) | `Bolum4/Modeller/Doga` | Quaternius, "Ultimate Nature Pack": https://quaternius.com/packs/ultimatenature.html | CC0 1.0 | Evet: Ölçeklendi ve proje malzemeleri (`Doga_*`) verildi. Arazi ağacı olarak dağıtıldı |
| Arazi dokuları: `cliff_side` (dik yamaç), `aerial_rocks_02` (kayalık), `aerial_grass_rock` (düzlük), `gravel_road` (ray yatağı); 2K, Diffuse ve Normal (GL) | `Bolum4/Dokular` | Poly Haven: https://polyhaven.com/a/cliff_side, https://polyhaven.com/a/aerial_rocks_02, https://polyhaven.com/a/aerial_grass_rock, https://polyhaven.com/a/gravel_road | CC0 | Hayır: dosyalar aynen; arazi katmanında renk tonu verildi |

## Hazır olmayan öğeler (kendi yapımımız)
- **Arazinin biçimi:** Dağların, vadinin, boğazın ve düzlüklerin yükseklikleri ray hattına göre kodla üretilir (`Scripts/Editor/Lab8Arazi.cs`). Yüzey dokuları, ağaçlar ve kayalar yukarıdaki hazır varlıklardır.
- **Yapılar:** Kalkış istasyonu, güvenli bölge deposu, üs (pist, hangarlar, kule) ve viyadük Unity'nin temel şekilleriyle kodla kurulur (`Scripts/Editor/Lab8Yapilar.cs`).
- **Oyuncunun uçağı:** NU.D.36, projenin kendi modelidir.
- **Uçaksavar mevzisi:** Hafta 7'deki kendi mevzi modelimizdir.
- **Sesler:** Motor, atış ve patlama sesleri hazır dosya değil, kodla üretilir (`Scripts/Runtime/MotorSesi.cs`, `SesBankasi.cs`).

## Denetim
- **Arma, bayrak, devlet sembolü:** Yok. Dokusu olan tek model düşman uçağı; dokusu (`DusmanUcagi_Doku.png`) düz yeşil gövdeden ve sarı şeritlerden oluşuyor. Tren, tank ve doğa modelleri düz renk malzemeli ve üzerlerinde işaret yok (11.11.2026, doku ve model görüntülerine bakılarak denetlendi; görüntüler `Logs/lab8/gorsel/yon_*.png`). Son gözle denetimi kullanıcı yapacak.
- **İnsan figürü:** Modellerin parça listesinde sürücü ya da pilot figürü yok (`Logs/lab8/model_inceleme.txt`). Düşman uçağı tek parçalı bir mesh; kabini kapalı ve dokusu koyu renkte. Kabinde figür olup olmadığı yakın plan görüntüde denetlenecek (Faz 4).

# VARLIKLAR — Bölüm 5 · Kartal Geçidi (Hafta 9)

Bölüm 5'te kullanılan hazır varlıklar. Yeni indirilenler: kum dokusu (24.11.2026) ve Hafta 11'de müzik (16.12.2026); geri kalanı Bölüm 4'teki varlıkların yeniden kullanımı.

| Varlık | Proje içindeki yeri | Kaynak bağlantısı | Lisans | Değiştirildi mi |
|---|---|---|---|---|
| Kum dokusu: `coast_sand_01` (kumsal ve sığ deniz dibi); 2K, Diffuse ve Normal (GL) | `Bolum5/Dokular` | Poly Haven: https://polyhaven.com/a/coast_sand_01 | CC0 | Hayır: dosyalar aynen; arazi katmanında hafif renk tonu verildi |
| Müzik (Hafta 11): "Determined Pursuit (epic orchestra loop)", 108 s, döngülü | `Bolum5/Sesler/determined_pursuit_loop.ogg` | OpenGameArt, yazar **Emma_MA**: https://opengameart.org/content/determined-pursuit-epic-orchestra-loop | CC0 | Evet: WAV dosyası OGG biçimine çevrildi; beste ve süre aynı |
| Tank (gemiden inen araç) | `Bolum4/Modeller/Tank` (Bölüm 4'teki dosya) | Quaternius, "Animated Tanks": https://quaternius.com/packs/animatedtanks.html | CC0 1.0 | Evet: 7 m gövde olacak biçimde ölçeklendi; silahsız `CikarmaTanki` prefab'ı (`Bolum5/Prefablar`). Geometri değişmedi |
| Düşman (koruma) uçağı: "Aeroplane" | `Bolum4/Modeller/DusmanUcagi` (Bölüm 4'teki prefab) | Poly Pizza, yazar **Gilang Romadhan**: https://poly.pizza/m/9VeIc0cybp4 | CC BY 3.0. Yazar: Gilang Romadhan | Evet: Bölüm 4'teki değişiklikler (ek değişiklik yok) |
| Çam ağaçları ve kayalar | `Bolum4/Modeller/Doga` | Quaternius, "Ultimate Nature Pack": https://quaternius.com/packs/ultimatenature.html | CC0 1.0 | Evet: Bölüm 4'teki değişiklikler (ek değişiklik yok) |
| Arazi dokuları (`aerial_grass_rock`, `aerial_rocks_02`, `cliff_side`, `gravel_road`) | `Bolum4/Dokular` | Poly Haven: https://polyhaven.com (her dokunun bağlantısı yukarıdaki Bölüm 4 tablosunda) | CC0 | Hayır: Bölüm 4'teki katmanlar aynen |

## Hazır olmayan öğeler (kendi yapımımız)
- **Çıkarma gemisi:** Unity'nin temel şekillerinden (küp, silindir) kodla kurulur (`Scripts/Editor/Lab9Varliklar.cs`): gövde, açık güverte, kıç köşkü, köprü üstü, direk, baca ve menteşeli pruva rampası. İçinde ve üstünde insan figürü yok; bayrak, arma ya da numara yok.
- **Arazinin biçimi:** Vadi, sırt, Kartal Geçidi, kıyı ovası, kumsal ve koyun dibi kodla üretilir (`Scripts/Runtime/KartalGecidiHaritasi.cs`, `Scripts/Editor/Lab9Arazi.cs`).
- **Deniz:** Kodla üretilmiş dalga normal haritası (`Bolum5/Uretilen/DalgaNormal.asset`) ve kaydırılan malzeme.
- **Uyarı sesi, nişangâh, dost / düşman işaretleri (Hafta 11):** Hazır dosya değil, kodla üretilir (`Scripts/Runtime/SesBankasi.cs`, `HudSekil.cs`).
- **Kumsal engelleri:** Üç çapraz çelik kirişten oluşur; temel şekillerle kurulur.

## Denetim (Bölüm 5)
- **İnsan figürü:** Gemi prefab'ında tanklar dışındaki her parça temel şekildir. Sahnede adı insanı çağrıştıran nesne yoktur; bu denetimi `Lab9Tests` yapar (`Logs/lab9/harita_olcumu.txt`). Gemiden yalnız tank iner. Görüntüler: `Logs/lab9/gorsel/`.
- **Arma, bayrak:** Gemi düz gri; tank ve uçak Bölüm 4'teki gibi işaretsiz.

# VARLIKLAR — Hafta 1–3 görünümü (27.12.2026)

Rota02 ve Rota03 sahnelerinin manzarası. İndirme tarihi: 27.12.2026. İndirilen dosyaların asılları `Indirilenler/Manzara/` klasöründedir (`KAYNAKLAR.txt`).

| Varlık | Proje içindeki yeri | Kaynak bağlantısı | Lisans | Değiştirildi mi |
|---|---|---|---|---|
| Gökyüzü: `Gokyuzu_Kumulus.exr` | `Manzara/Dokular` | Poly Haven, "Kloofendal 48d Partly Cloudy (Pure Sky)", **Greg Zaal**, gökyüzü düzenlemesi **Jarod Guest**: https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky | CC0 | Evet: ufkun altı kesildi, güneş diski kaldırıldı ve en parlak değerler sınırlandı (`Tools/Blender/manzara/gokyuzu.py`); oyunda mavi tonu hafif değiştirildi |
| Çayır dokusu: `rocky_terrain_02`; 2K, Diffuse ve Normal (GL) | `Manzara/Dokular` | Poly Haven, **Amal Kumar**: https://polyhaven.com/a/rocky_terrain_02 | CC0 | Hayır: dosyalar aynen; renk tonu gölgelendiricide verilir |
| Yakın zemin dokusu: `forrest_ground_01`; 2K, Diffuse ve Normal (GL) | `Manzara/Dokular` | Poly Haven, **Rob Tuytel**: https://polyhaven.com/a/forrest_ground_01 | CC0 | Hayır (aynı) |
| Kar dokusu: `snow_02`; 2K, Diffuse | `Manzara/Dokular` | Poly Haven, **Rob Tuytel**: https://polyhaven.com/a/snow_02 | CC0 | Hayır (aynı) |
| Kaya, yamaç ve kum dokuları: `aerial_rocks_02`, `cliff_side`, `coast_sand_01` | `Bolum4/Dokular`, `Bolum5/Dokular` | Poly Haven: https://polyhaven.com (her dokunun bağlantısı yukarıdaki Bölüm 4 ve 5 tablolarında) | CC0 | Hayır (aynı) |

Kendi yapımımız: dal, yaprak ve ot resimleri (`Tools/Blender/manzara/bitki_dokulari.py` ile çizildi), ağaç, çalı, kaya, balon donanımı ve mevzi modelleri (`Scripts/Editor/ManzaraVarliklari.cs`, `Hafta123Gorsel.cs`), gürültü ve dalga dokuları, bütün gölgelendiriciler (`Manzara/Shaderlar`). İnsan figürü, bayrak ve arma yoktur; balonun kırmızı-krem dilimleri bir işaret taşımaz.

**Hafta 4–13 (27.12.2026):** aynı dosyalar kullanılır; yeni indirme yoktur. Kendi yapımımız olan ekler: örtü haritaları (`Manzara/Dokular/Ortu_*.png`, `Scripts/Editor/OrtuHaritasi.cs`), pist, kamp, mühimmat mevzii, dinleyici ve deniz kayası modelleri (`HaftaYapilari.cs`, `Hafta789Gorsel.cs`), yapı yüzeyleri (`Manzara/Shaderlar/YapiYuzeyi.shader`) ve menünün kapak resmi (`UI/menu-arkaplan-ucus.png`, oyunun içinden çekildi).

# Yapımcılar ve yazı tipleri (Hafta 13)
Poly Haven dokularının yapımcıları, sitenin kendi kaydından (17.12.2026): `cliff_side`: James Ray Cock, Dario Barresi (fotoğraf), Jenelle van Heerden (işleme); `aerial_rocks_02`, `aerial_grass_rock`, `coast_sand_01`: Rob Tuytel; `gravel_road`: Amal Kumar.

- **Inter:** Kadranlardaki yazılar (resmin içinde); Blender ile gelir. The Inter Project Authors, SIL OFL 1.1: https://github.com/rsms/inter
- **Arial:** Menü ve HUD yazıları. Unity'nin yerleşik yazı tipi (LegacyRuntime) bilgisayardaki Arial'ı kullanır; oyunla birlikte dağıtılmaz.
- **Aeroplane** (Gilang Romadhan) lisansı, CC BY 3.0: https://creativecommons.org/licenses/by/3.0/
