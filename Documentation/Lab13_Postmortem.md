# NU.D.36 · Postmortem

> **TASLAK.** Proje kayıtlarından çıkarıldı. Kendi yaşadıklarınla düzelt, katılmadığın maddeyi değiştir, sonra bu satırı sil.

## İyi giden üç şey
1. **Tek projede biriktirmek.** Her hafta öncekinin üstüne kuruldu ve eski sahneler çalışır kaldı. Sonunda elimizde on ayrı ödev yerine beş bölümlük tek bir oyun oldu.
2. **Her hafta otomatik test.** Yeni bir şey eski bir haftayı bozunca aynı gün görüldü. Hafta 12'de efektler havuza alınınca Hafta 7'nin duman testi hemen kırıldı.
3. **Tahmin yerine ölçmek.** Kartal Geçidi'ndeki 50–330 ms'lik takılmanın yerini profil kaydı gösterdi: tankların yol araması. Tek yerde düzeltildi.

## Kötü giden üç şey
1. **Uçuşu geç kolaylaştırdık.** Hafta 6–8'de fizik kurallarıyla uçan uçak oynanamayacak kadar zordu. Arcade uçuş ancak Hafta 8'de geldi; o zamana kadar bölümler rahat denenemedi.
2. **Gerçek oyuncu testi sona kaldı.** İtibar eşikleri ve düşman ayarları tahminle seçildi. 1.0.0 çıkarken denge testi hâlâ bekliyordu.
3. **Derlenmiş oyuna az baktık.** Seçeneklerdeki GRAFİK düğmesi editörde çalışıyor, derlemede çalışmıyordu. Bunu Hafta 12'de fark ettik.

## Bir sonraki projede değiştireceğim tek şey
Her haftanın sonunda oyunu derleyip projeyi bilmeyen bir kişiye on dakika oynatacağım. Yukarıdaki üç sorunu da bu tek alışkanlık erken gösterirdi.
