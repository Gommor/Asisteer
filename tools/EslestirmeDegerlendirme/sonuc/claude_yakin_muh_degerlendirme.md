# Değerlendirme (model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 223; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.909 | 0.968 | 0.943–0.985 | 0.790 | 0.955 |
| − ontoloji (Wu–Palmer) | 0.909 | 0.970 | 0.946–0.988 | 0.805 | 0.948 |
| − anlamsal (gereksinim) | 0.879 | 0.961 | 0.927–0.981 | 0.767 | 0.953 |
| − konu (F2) | 0.933 | 0.971 | 0.958–0.984 | 0.779 | 0.943 |
| − ceza (C) | 0.909 | 0.968 | 0.940–0.988 | 0.804 | 0.953 |
| Yalnızca kesin eşleşme | 0.910 | 0.970 | 0.957–0.982 | 0.761 | 0.929 |
| Eşit ağırlık (F1–F4 0,25) | 0.956 | 0.977 | 0.947–0.996 | 0.848 | 0.950 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

