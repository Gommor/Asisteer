# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 223; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.976 | 0.995 | 0.994–0.997 | 0.857 | 0.969 |
| − ontoloji (Wu–Palmer) | 0.989 | 0.999 | 0.997–1.000 | 0.878 | 0.958 |
| − anlamsal (gereksinim) | 0.976 | 0.985 | 0.964–0.997 | 0.850 | 0.964 |
| − konu (F2) | 0.959 | 0.990 | 0.979–0.998 | 0.840 | 0.950 |
| − ceza (C) | 0.970 | 0.994 | 0.989–0.997 | 0.862 | 0.967 |
| Yalnızca kesin eşleşme | 0.971 | 0.982 | 0.966–0.997 | 0.847 | 0.945 |
| Eşit ağırlık (F1–F4 0,25) | 0.970 | 0.987 | 0.976–0.997 | 0.848 | 0.948 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

