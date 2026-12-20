# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 267; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.957 |
| − ontoloji (Wu–Palmer) | 0.985 | 0.990 | 0.978–0.998 | 0.875 | 0.949 |
| − anlamsal (gereksinim) | 0.993 | 0.991 | 0.978–0.999 | 0.898 | 0.957 |
| − konu (F2) | 0.979 | 0.986 | 0.973–0.996 | 0.878 | 0.952 |
| − ceza (C) | 0.972 | 0.994 | 0.991–0.997 | 0.866 | 0.969 |
| − kardeş sınırı (2.4) | 0.972 | 0.986 | 0.971–0.998 | 0.864 | 0.966 |
| − etiket tavanları (2.4) | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.957 |
| − metinde eş anlam (2.4) | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.955 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.985 | 0.998 | 0.996–1.000 | 0.896 | 0.972 |
| Motor 2.3 (2.4 kuralları yok) | 0.972 | 0.986 | 0.972–0.998 | 0.870 | 0.964 |
| Yalnızca kesin eşleşme | 0.972 | 0.985 | 0.972–0.995 | 0.849 | 0.945 |
| Eşit ağırlık (F1–F4 0,25) | 0.980 | 0.995 | 0.993–0.998 | 0.887 | 0.951 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

