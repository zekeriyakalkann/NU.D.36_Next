# Hafta 13 · Etik sınır denetimi (17.12.2026)

**Sonuç: geçti.** Derlemedeki 11 sahne `Lab13Tests.Ethics_…` ile tarandı (nesne, mesh, malzeme ve doku adları, prefab'lar dahil; çıktı `Logs/lab13/etik_denetim.txt`). Düşman uçağının dokusuna, menü ve HUD resimlerine ve beş bölümün görüntüsüne ayrıca gözle bakıldı.

| Soru | Sonuç | Dayanak |
|---|---|---|
| Gerçek bayrak, arma, siyasi sembol var mı? | Yok | Düşman uçağı yeşil, sarı şeritli; HUD işaretleri düz üçgen ve altıgen. Hiçbir dokuda amblem yok |
| İnsan görünüyor mu? | Hayır | Hiçbir sahnede insan modeli ya da iskeletli (skinned) mesh yok |
| Sivil hedef var mı? | Yok | Can taşıyan nesneler: mühimmat mevzii, ışıldak kulesi, köprü, uçaksavar, tank, çıkarma gemisi, düşman uçağı. Oyuncunun kendi uçağı ve koruduğu tren de vurulabilir |

## Bakılıp kabul edilen iki şey
- **"Bayrak" adlı nesne** (Bölüm 2 ve gri kutu): mühimmat mevziinin yerini gösteren, düz kırmızı, desensiz bir levha. Bayrak değildir.
- **Gece görevindeki üç köy:** yalnız manzara. Evlerin canı yok, yıkılmaz, hiçbir görev onları hedef göstermez.

İkisi de testte koşula bağlıdır: levhaya desen eklenirse ya da köye can bileşeni konursa test düşer.

## Sürüm notundaki cümle (taslak; son söz kullanıcıda)
"Oyunda insan, gerçek bayrak ve sivil hedef göstermiyoruz; çünkü amaç uçmayı ve görevi anlatmak, gerçek bir savaşı ya da can kaybını eğlenceye çevirmek değil."
