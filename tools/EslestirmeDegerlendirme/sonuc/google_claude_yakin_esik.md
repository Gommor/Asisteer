# Etiket sınırları (motor 2.2, model: google/gemini-embedding-2)

Etiketli çift: 267 (ayar 151, rapor 116). Doğru cevap: etiket ortalamasının yuvarlanmışı (0–3).

| Sınırlar (Az / Uyumlu / Çok) | kappa (ayar) | kappa (rapor) | tam isabet (rapor) |
|---|---|---|---|
| Şu anki 35 / 55 / 75 | 0.703 | 0.798 | 62 % |
| Ayarlanan 33 / 59 / 87 | 0.794 | 0.789 | 55 % |

### Karışıklık tablosu, rapor profilleri (Şu anki)

Satır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).

| etiket \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 47 | 8 | 0 | 1 |
| 1 | 0 | 3 | 10 | 7 |
| 2 | 0 | 1 | 7 | 12 |
| 3 | 0 | 0 | 5 | 15 |

### Karışıklık tablosu, rapor profilleri (Ayarlanan)

Satır: etiket, sütun: motorun etiketi (0 = Uyumsuz/başvuramaz).

| etiket \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 37 | 18 | 1 | 0 |
| 1 | 0 | 4 | 14 | 2 |
| 2 | 0 | 1 | 15 | 4 |
| 3 | 0 | 0 | 12 | 8 |

Etiket dağılımı (tümü): 0: 115, 1: 58, 2: 52, 3: 42
