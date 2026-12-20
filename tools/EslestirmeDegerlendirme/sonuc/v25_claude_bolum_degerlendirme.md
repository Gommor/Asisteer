# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 194; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.998 | 0.998 | 0.995–1.000 | 0.880 | 0.996 |
| Motor 2.4.2 (F3 var, konu F2, 0,50/0,20/0,15/0,15) | 0.997 | 0.997 | 0.992–1.000 | 0.878 | 0.992 |
| − ontoloji (Wu–Palmer) | 0.998 | 0.998 | 0.995–1.000 | 0.880 | 0.996 |
| − anlamsal (gereksinim) | 0.998 | 0.998 | 0.995–1.000 | 0.880 | 0.994 |
| − konu (F2) | 1.000 | 1.000 | 1.000–1.000 | 0.876 | 0.997 |
| − ceza (C) | 0.997 | 0.997 | 0.992–1.000 | 0.882 | 0.993 |
| − kardeş sınırı (2.4) | 0.998 | 0.998 | 0.995–1.000 | 0.880 | 0.996 |
| − etiket tavanları (2.4) | 0.995 | 0.995 | 0.985–1.000 | 0.872 | 0.994 |
| − metinde eş anlam (2.4) | 0.998 | 0.998 | 0.995–1.000 | 0.880 | 0.996 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.997 | 0.997 | 0.992–1.000 | 0.882 | 0.993 |
| Motor 2.3 (2.4 kuralları yok) | 0.995 | 0.995 | 0.985–1.000 | 0.872 | 0.993 |
| Yalnızca kesin eşleşme | 0.998 | 0.998 | 0.994–1.000 | 0.868 | 0.995 |
| Eşit ağırlık (F1–F4 0,25) | 0.998 | 0.998 | 0.995–1.000 | 0.874 | 0.995 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

