# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 400; etiketleyici sayısı: 2.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): 0.994

- Etiketleyici 1 – 2: karesel ağırlıklı kappa 0.994 (400 çift)

## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.997 | 0.997 | 0.992–1.000 | 0.726 | 0.999 |
| − ontoloji (Wu–Palmer) | 0.997 | 0.997 | 0.990–1.000 | 0.726 | 0.998 |
| − anlamsal (gereksinim) | 0.997 | 0.997 | 0.992–1.000 | 0.726 | 0.999 |
| − konu (F2) | 0.993 | 0.993 | 0.980–1.000 | 0.724 | 0.997 |
| − ceza (C) | 0.990 | 0.990 | 0.975–1.000 | 0.726 | 0.995 |
| − kardeş sınırı (2.4) | 0.990 | 0.990 | 0.975–1.000 | 0.726 | 0.995 |
| − etiket tavanları (2.4) | 0.997 | 0.997 | 0.992–1.000 | 0.726 | 0.999 |
| − metinde eş anlam (2.4) | 0.997 | 0.997 | 0.992–1.000 | 0.726 | 0.999 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.997 | 0.997 | 0.992–1.000 | 0.726 | 0.999 |
| Motor 2.3 (2.4 kuralları yok) | 0.990 | 0.990 | 0.975–1.000 | 0.726 | 0.995 |
| Yalnızca kesin eşleşme | 0.993 | 0.993 | 0.978–1.000 | 0.723 | 0.996 |
| Eşit ağırlık (F1–F4 0,25) | 0.990 | 0.990 | 0.972–1.000 | 0.724 | 0.995 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

