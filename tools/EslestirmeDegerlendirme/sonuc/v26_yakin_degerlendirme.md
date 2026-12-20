# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 267; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.985 | 0.997 | 0.995–0.999 | 0.881 | 0.972 |
| Motor 2.4.2 (F3 var, konu F2, 0,50/0,20/0,15/0,15) | 0.985 | 0.998 | 0.995–0.999 | 0.887 | 0.960 |
| − ontoloji (Wu–Palmer) | 0.985 | 0.997 | 0.995–0.999 | 0.881 | 0.962 |
| − anlamsal (gereksinim) | 0.985 | 0.991 | 0.978–0.999 | 0.884 | 0.969 |
| − konu (F2) | 0.980 | 0.985 | 0.972–0.995 | 0.867 | 0.952 |
| − ceza (C) | 0.972 | 0.994 | 0.991–0.997 | 0.866 | 0.970 |
| − kardeş sınırı (2.4) | 0.965 | 0.985 | 0.971–0.996 | 0.850 | 0.966 |
| − etiket tavanları (2.4) | 0.985 | 0.997 | 0.995–0.999 | 0.881 | 0.972 |
| − metinde eş anlam (2.4) | 0.985 | 0.997 | 0.995–0.999 | 0.881 | 0.972 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.985 | 0.998 | 0.997–1.000 | 0.901 | 0.972 |
| Motor 2.3 (2.4 kuralları yok) | 0.972 | 0.992 | 0.984–0.998 | 0.850 | 0.975 |
| Yalnızca kesin eşleşme | 0.972 | 0.984 | 0.972–0.994 | 0.855 | 0.952 |
| Eşit ağırlık (F1–F4 0,25) | 0.972 | 0.996 | 0.993–0.998 | 0.899 | 0.957 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

