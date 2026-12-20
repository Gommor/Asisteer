# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 223; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.989 | 0.988 | 0.969–1.000 | 0.891 | 0.943 |
| − ontoloji (Wu–Palmer) | 0.989 | 0.988 | 0.969–1.000 | 0.891 | 0.933 |
| − anlamsal (gereksinim) | 0.989 | 0.988 | 0.969–1.000 | 0.888 | 0.942 |
| − konu (F2) | 0.983 | 0.982 | 0.968–0.997 | 0.873 | 0.940 |
| − ceza (C) | 0.970 | 0.994 | 0.989–0.997 | 0.863 | 0.959 |
| − kardeş sınırı (2.4) | 0.976 | 0.985 | 0.963–0.998 | 0.869 | 0.957 |
| − etiket tavanları (2.4) | 0.989 | 0.988 | 0.969–1.000 | 0.891 | 0.943 |
| − metinde eş anlam (2.4) | 0.989 | 0.988 | 0.969–1.000 | 0.891 | 0.940 |
| − oranlı ceza (2.4; sayıya göre 0,75) | 0.989 | 0.999 | 0.996–1.000 | 0.894 | 0.963 |
| Motor 2.3 (2.4 kuralları yok) | 0.976 | 0.985 | 0.964–0.998 | 0.871 | 0.954 |
| Yalnızca kesin eşleşme | 0.983 | 0.982 | 0.968–0.997 | 0.858 | 0.930 |
| Eşit ağırlık (F1–F4 0,25) | 0.970 | 0.995 | 0.991–0.998 | 0.887 | 0.934 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

