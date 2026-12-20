# Etiket sınırları (motor 2.5, model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 512 (ayar 256, rapor 256). Doğru cevap: etiket ortalamasının yuvarlanmışı (0–3).

| Sınırlar (Az / Uyumlu / Çok) | kappa (ayar) | kappa (rapor) | tam isabet (rapor) |
|---|---|---|---|
| Şu anki 35 / 55 / 75 | 0.962 | 0.965 | 98 % |
| Ayarlanan 33 / 51 / 58 | 0.977 | 0.979 | 98 % |

### Karışıklık tablosu, rapor profilleri (Şu anki)

Satır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).

| etiket \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 238 | 0 | 0 | 0 |
| 1 | 2 | 5 | 0 | 0 |
| 2 | 0 | 1 | 0 | 0 |
| 3 | 0 | 0 | 3 | 7 |

### Karışıklık tablosu, rapor profilleri (Ayarlanan)

Satır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).

| etiket \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 237 | 1 | 0 | 0 |
| 1 | 2 | 5 | 0 | 0 |
| 2 | 0 | 1 | 0 | 0 |
| 3 | 0 | 0 | 0 | 10 |

Etiket dağılımı (tümü): 0: 478, 1: 12, 2: 4, 3: 18
