# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 267; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.969 |
| Motor 2.4.2 (F3 var, konu F2, 0,50/0,20/0,15/0,15) | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.957 |
| − ontoloji (Wu–Palmer) | 0.985 | 0.990 | 0.978–0.998 | 0.880 | 0.960 |
| − anlamsal (gereksinim) | 0.993 | 0.991 | 0.978–0.999 | 0.897 | 0.969 |
| − konu (F2) | 0.987 | 0.986 | 0.974–0.997 | 0.886 | 0.953 |
| − ceza (C) | 0.972 | 0.994 | 0.991–0.997 | 0.866 | 0.969 |
| − kardeş sınırı (2.4) | 0.972 | 0.986 | 0.972–0.998 | 0.869 | 0.966 |
| − etiket tavanları (2.4) | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.969 |
| − metinde eş anlam (2.4) | 0.993 | 0.991 | 0.978–0.999 | 0.900 | 0.969 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.985 | 0.992 | 0.978–0.999 | 0.901 | 0.969 |
| Motor 2.3 (2.4 kuralları yok) | 0.972 | 0.992 | 0.984–0.998 | 0.850 | 0.975 |
| Yalnızca kesin eşleşme | 0.972 | 0.984 | 0.972–0.994 | 0.855 | 0.952 |
| Eşit ağırlık (F1–F4 0,25) | 0.980 | 0.996 | 0.993–0.999 | 0.904 | 0.955 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

