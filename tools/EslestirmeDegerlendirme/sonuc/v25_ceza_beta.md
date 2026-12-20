# Ceza biçimi ve β (motor 2.5, 20.12.2026)

Soru (Berkay): eksik Gerekli beceri hem F1 ortalamasında (2 kat ağırlıkla 0) hem C çarpanıyla sayılıyor; C yumuşatılmalı mı, yoksa kaldırılıp Gerekli ağırlığı mı artırılmalı?

- (b) C = (karşılanan Gerekli / tüm Gerekli)^β, β ∈ {1; 0,75; 0,6; 0,5}
- (a) C yok, Gerekli ağırlığı 3 ya da 4 (Tercih edilen 1)

Seçim ayar profillerinde (tek numaralı), rapor çift numaralılarda. Bölüm kümesi: iki tur, başvurulabilir 150 çift (`claude_bolum2_etiketler.csv`); yakın küme: 267 çift. Sınırlar 35/55/75. Puan dosyaları: `beta*_puanlar.csv`, `cezayok_g*_puanlar.csv`. Seçenekler: `--beta`, `--ceza-yok --gerekli`.

| Seçenek | bölüm ayar κ | bölüm rapor κ | bölüm rapor isabet | yakın ayar κ | yakın rapor κ | yakın rapor isabet | yargıç 3 → motor 2 (bölüm) | yargıç ≤1 → motor ≥2 (bölüm) | iki kademe hata (iki küme) |
|---|---|---|---|---|---|---|---|---|---|
| **β=1 (şu an)** | **0.873** | 0.902 | 73% | **0.908** | **0.892** | **78%** | 12 | 2 | **5** |
| β=0,75 | 0.856 | 0.907 | 75% | 0.885 | 0.889 | 77% | 12 | 3 | 6 |
| β=0,6 | 0.851 | 0.921 | 77% | 0.876 | 0.876 | 74% | 9 | 5 | 7 |
| β=0,5 | 0.858 | 0.927 | 79% | 0.880 | 0.870 | 74% | 6 | 5 | 8 |
| C yok, Gerekli 3 | 0.857 | 0.900 | 73% | 0.810 | 0.830 | 69% | 3 | 14 | 20 |
| C yok, Gerekli 4 | 0.843 | 0.890 | 75% | 0.809 | 0.830 | 69% | 4 | 16 | 21 |

## Okuma

- Ayar profillerinde iki kümede de en iyi β=1; kural gereği β=1 kalır.
- β küçüldükçe bölüm kümesinin rapor profillerinde uyum artıyor, yakın kümede düşüyor. Yumuşatma "1 eksik ama çok uygun" çiftleri düzeltirken (12 → 6) zayıf eşleşmeleri yükseltiyor (2 → 5) ve iki kademelik hatayı artırıyor (5 → 8).
- (a) açıkça kötü: Gerekli ağırlığı ne olursa olsun zayıf eşleşmeler "Uyumlu"ya çıkıyor (14–16) ve iki kademelik hata 20'yi geçiyor. Telafisiz bileşen (C) gerekli.
- **Karar önerisi:** (b) ve β=1 kalır (Berkay 20.12: "B olması iyi"). Sistematik "1 eksik, yargıç 3" farkı bir sınırlılık olarak yazılır.
