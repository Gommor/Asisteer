# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 400; etiketleyici sayısı: 2.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): 0.994

- Etiketleyici 1 – 2: karesel ağırlıklı kappa 0.994 (400 çift)

## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.985 | 0.996 | 0.987–1.000 | 0.723 | 0.997 |
| Motor 2.4.2 (F3 var, konu F2, 0,50/0,20/0,15/0,15) | 0.997 | 0.997 | 0.992–1.000 | 0.726 | 0.999 |
| − ontoloji (Wu–Palmer) | 0.985 | 0.996 | 0.987–1.000 | 0.723 | 0.997 |
| − anlamsal (gereksinim) | 0.985 | 0.996 | 0.987–1.000 | 0.723 | 0.997 |
| − konu (F2) | 0.999 | 0.999 | 0.997–1.000 | 0.729 | 0.999 |
| − ceza (C) | 0.993 | 0.993 | 0.979–1.000 | 0.731 | 0.996 |
| − kardeş sınırı (2.4) | 0.978 | 0.989 | 0.972–1.000 | 0.723 | 0.994 |
| − etiket tavanları (2.4) | 0.985 | 0.996 | 0.987–1.000 | 0.723 | 0.997 |
| − metinde eş anlam (2.4) | 0.985 | 0.996 | 0.987–1.000 | 0.723 | 0.997 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.997 | 0.997 | 0.990–1.000 | 0.726 | 0.998 |
| Motor 2.3 (2.4 kuralları yok) | 0.990 | 0.990 | 0.972–1.000 | 0.726 | 0.994 |
| Yalnızca kesin eşleşme | 0.993 | 0.993 | 0.983–1.000 | 0.727 | 0.997 |
| Eşit ağırlık (F1–F4 0,25) | 0.992 | 0.992 | 0.978–1.000 | 0.727 | 0.996 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

