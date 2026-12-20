# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 267; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.921 | 0.973 | 0.956–0.985 | 0.781 | 0.962 |
| − ontoloji (Wu–Palmer) | 0.924 | 0.977 | 0.959–0.990 | 0.804 | 0.958 |
| − anlamsal (gereksinim) | 0.901 | 0.968 | 0.944–0.984 | 0.766 | 0.961 |
| − konu (F2) | 0.929 | 0.974 | 0.963–0.983 | 0.759 | 0.952 |
| − ceza (C) | 0.921 | 0.973 | 0.953–0.986 | 0.791 | 0.961 |
| Yalnızca kesin eşleşme | 0.931 | 0.975 | 0.963–0.985 | 0.765 | 0.942 |
| Eşit ağırlık (F1–F4 0,25) | 0.959 | 0.980 | 0.959–0.995 | 0.842 | 0.960 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

