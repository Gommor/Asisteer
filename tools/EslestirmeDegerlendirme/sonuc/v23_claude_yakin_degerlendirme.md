# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 267; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.972 | 0.992 | 0.984–0.997 | 0.846 | 0.975 |
| − ontoloji (Wu–Palmer) | 0.985 | 0.997 | 0.995–0.999 | 0.869 | 0.968 |
| − anlamsal (gereksinim) | 0.972 | 0.985 | 0.971–0.997 | 0.841 | 0.972 |
| − konu (F2) | 0.962 | 0.989 | 0.980–0.998 | 0.835 | 0.959 |
| − ceza (C) | 0.968 | 0.991 | 0.983–0.997 | 0.850 | 0.973 |
| Yalnızca kesin eşleşme | 0.964 | 0.984 | 0.972–0.995 | 0.842 | 0.955 |
| Eşit ağırlık (F1–F4 0,25) | 0.968 | 0.987 | 0.977–0.996 | 0.840 | 0.959 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

