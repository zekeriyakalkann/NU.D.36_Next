# Hafta 13 · Oynanış videosu (1–2 dakika)

Video canlı sunum bozulursa yedek olacak. **Unity'den değil, derlemeden** kaydedilir.

1. `Builds\Yayin\NU.D.36_1.0.0_Windows\NU.D.36.exe` dosyasını aç.
2. Oyun öndeyken **Win + Alt + R** ile kaydı başlat (Xbox Game Bar, sesi de alır). Aynı tuşlarla durdur. Dosya `Videolar\Captures` klasörüne düşer.
3. Önerilen akış:

| Süre | Ekranda |
|---|---|
| 0:00–0:10 | Kapak: sürüm numarası, KÜNYE'yi aç ve kapat |
| 0:10–0:20 | SEFER → SERBEST UÇUŞ: AÇIK → 5 · KARTAL GEÇİDİ |
| 0:20–1:25 | Geçitten koya uçuş, bir gemiye bomba, bir avcıyla karşılaşma |
| 1:25–1:40 | Esc → ANA MENÜ → kapak |

4. Kaydı kes ve küçült (süreleri kendi kaydına göre yaz):
   ```powershell
   powershell -ExecutionPolicy Bypass -File Tools\Teslim\video_hazirla.ps1 -Girdi "C:\...\kayit.mp4" -Baslangic 0:05 -Bitis 1:45
   ```
   Çıktı: `Builds\Yayin\oynanis_1.0.0.mp4`. Kesit 60–120 saniye dışındaysa betik durur.
5. Videoyu baştan sona bir kez izle; ses ve görüntü tamam mı bak.

**Föyün 7. maddesi için ayrıca** bir bölümü baştan sona oyna (en kısası Bölüm 1). Donma ya da kapanma olursa hangi anda olduğunu yaz.
