# Hız ölçümü (motor 2.4.1, turkish-e5-large ONNX) — 18.12.2026

Komut (araç klasöründen, Release): `dotnet run -c Release -- puanla --model <modeller/turkish-e5>`
Makine: geliştirme bilgisayarı (Windows 11, 20 mantıksal çekirdek). Ana küme: 20 profil × 20 ilan = 400 çift.
Her çalıştırma yeni süreçte, gömme önbelleği boş başlar (bütün gereksinim ve kanıt metinleri ilk kez gömülür).

| Çalıştırma | Model yükleme | 400 çiftin puanlanması | Çift başına |
|---|---|---|---|
| 1 | 7.749 ms | 35.176 ms | ~88 ms |
| 2 | 6.974 ms | 34.878 ms | ~87 ms |

Not: Önbellek doluyken (aynı metinler) ayrı ölçülmedi. Sitede sonuçlar MatchResults'ta saklandığı için bu süre sayfa açılışına yansımaz.
