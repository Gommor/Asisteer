# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 400; etiketleyici sayısı: 2.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): 0.993

- Etiketleyici 1 – 2: karesel ağırlıklı kappa 0.994 (400 çift)

## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.985 | 0.990 | 0.979–1.000 | 0.703 | 0.995 |
| − ontoloji (Wu–Palmer) | 0.987 | 0.992 | 0.981–1.000 | 0.703 | 0.996 |
| − anlamsal (gereksinim) | 0.985 | 0.990 | 0.979–1.000 | 0.703 | 0.995 |
| − konu (F2) | 0.985 | 0.990 | 0.979–1.000 | 0.703 | 0.995 |
| − ceza (C) | 0.985 | 0.990 | 0.979–1.000 | 0.703 | 0.995 |
| Yalnızca kesin eşleşme | 0.983 | 0.988 | 0.971–1.000 | 0.701 | 0.994 |
| Eşit ağırlık (F1–F4 0,25) | 0.984 | 0.989 | 0.977–1.000 | 0.703 | 0.994 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

