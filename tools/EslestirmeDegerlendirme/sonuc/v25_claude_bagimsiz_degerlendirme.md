# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 512; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.992 |
| Motor 2.4.2 (F3 var, konu F2, 0,50/0,20/0,15/0,15) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.994 |
| − ontoloji (Wu–Palmer) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.992 |
| − anlamsal (gereksinim) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 1.000 |
| − konu (F2) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.994 |
| − ceza (C) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.998 |
| − kardeş sınırı (2.4) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.994 |
| − etiket tavanları (2.4) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.992 |
| − metinde eş anlam (2.4) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.992 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.992 |
| Motor 2.3 (2.4 kuralları yok) | 1.000 | 1.000 | 1.000–1.000 | 0.770 | 0.994 |
| Yalnızca kesin eşleşme | 0.974 | 0.974 | 0.948–0.994 | 0.757 | 0.984 |
| Eşit ağırlık (F1–F4 0,25) | 0.997 | 0.997 | 0.992–1.000 | 0.766 | 0.991 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

