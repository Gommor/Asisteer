# Değerlendirme (model: google/gemini-embedding-2)

Etiketli çift: 400; etiketleyici sayısı: 2.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): 0.994

- Etiketleyici 1 – 2: karesel ağırlıklı kappa 0.994 (400 çift)

## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.985 | 0.985 | 0.962–1.000 | 0.722 | 0.992 |
| − ontoloji (Wu–Palmer) | 0.992 | 0.992 | 0.975–1.000 | 0.723 | 0.996 |
| − anlamsal (gereksinim) | 0.985 | 0.985 | 0.962–1.000 | 0.722 | 0.992 |
| − konu (F2) | 0.986 | 0.986 | 0.966–1.000 | 0.723 | 0.993 |
| − ceza (C) | 0.985 | 0.985 | 0.962–1.000 | 0.722 | 0.992 |
| Yalnızca kesin eşleşme | 0.993 | 0.993 | 0.978–1.000 | 0.723 | 0.996 |
| Eşit ağırlık (F1–F4 0,25) | 0.986 | 0.986 | 0.964–1.000 | 0.723 | 0.993 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

