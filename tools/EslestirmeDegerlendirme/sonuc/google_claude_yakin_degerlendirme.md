# Değerlendirme (model: google/gemini-embedding-2)

Etiketli çift: 267; etiketleyici sayısı: 1.

## Etiketleyiciler arası uyum

Krippendorff alfa (aralık): —


## Algoritma ve parçaları

Doğru cevap: üç insanın ortalaması. Rapor profilleri (çift numaralı) ve tümü ayrı verilir.

| Yapılandırma | NDCG@5 (rapor) | NDCG@10 (rapor) | %95 GA NDCG@10 | Spearman (rapor) | NDCG@10 (tümü) |
|---|---|---|---|---|---|
| Tam algoritma | 0.904 | 0.967 | 0.944–0.983 | 0.772 | 0.959 |
| − ontoloji (Wu–Palmer) | 0.919 | 0.972 | 0.951–0.987 | 0.784 | 0.955 |
| − anlamsal (gereksinim) | 0.904 | 0.967 | 0.944–0.983 | 0.767 | 0.965 |
| − konu (F2) | 0.901 | 0.969 | 0.955–0.980 | 0.742 | 0.939 |
| − ceza (C) | 0.904 | 0.967 | 0.944–0.983 | 0.765 | 0.959 |
| Yalnızca kesin eşleşme | 0.929 | 0.974 | 0.960–0.985 | 0.769 | 0.942 |
| Eşit ağırlık (F1–F4 0,25) | 0.941 | 0.972 | 0.949–0.991 | 0.825 | 0.959 |

Ablasyonda bir parça kapatıldığında ağırlıklar kalan özelliklere göre yeniden ölçeklenir. GA: profiller üzerinden bootstrap (5000 tekrar).

