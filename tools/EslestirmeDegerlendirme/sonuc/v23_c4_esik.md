# Etiket sınırları (motor 2.3, model: ytu-ce-cosmos/turkish-e5-large)

Etiketli çift: 400 (ayar 200, rapor 200). Doğru cevap: etiket ortalamasının yuvarlanmışı (0–3).

| Sınırlar (Az / Uyumlu / Çok) | kappa (ayar) | kappa (rapor) | tam isabet (rapor) |
|---|---|---|---|
| Şu anki 35 / 55 / 75 | 0.962 | 0.972 | 97 % |
| Ayarlanan 27 / 55 / 62 | 0.988 | 0.961 | 96 % |

### Karışıklık tablosu, rapor profilleri (Şu anki)

Satır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).

| etiket \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 184 | 0 | 0 | 0 |
| 1 | 2 | 3 | 0 | 0 |
| 2 | 0 | 0 | 0 | 2 |
| 3 | 0 | 0 | 1 | 8 |

### Karışıklık tablosu, rapor profilleri (Ayarlanan)

Satır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).

| etiket \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 182 | 2 | 0 | 0 |
| 1 | 2 | 3 | 0 | 0 |
| 2 | 0 | 0 | 0 | 2 |
| 3 | 0 | 0 | 1 | 8 |

Etiket dağılımı (tümü): 0: 370, 1: 9, 2: 3, 3: 18
