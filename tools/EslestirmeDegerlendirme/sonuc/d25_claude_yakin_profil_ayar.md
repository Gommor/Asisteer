# Profil uyumu denemesi (motor 2.4.2 tabanı, model: ytu-ce-cosmos/turkish-e5-large)

Deneme: F3 (düzey ve bölüm) puana girmez; F2 = ilan konusu ile profilin bütün metinleri (en yakın k metnin ortalaması). Ağırlıklar F1 0,55 / F2 0,30 / F4 0,15. Seçim yalnızca ayar profillerinde (kappa, sınırlar 35/55/75 sabit).

## Ayar profillerinde en iyi 10 (toplam 288 seçenek)

| Seçenek | kappa (ayar) | Spearman (ayar) |
|---|---|---|
| k=1, cümle=hepsi, eğitim=var, eşik 0.30–0.55 | 0.908 | 0.795 |
| k=1, cümle=hepsi, eğitim=yok, eşik 0.30–0.55 | 0.908 | 0.795 |
| k=3, cümle=2, eğitim=yok, eşik 0.25–0.50 | 0.906 | 0.798 |
| k=1, cümle=2, eğitim=yok, eşik 0.30–0.55 | 0.903 | 0.794 |
| k=1, cümle=2, eğitim=var, eşik 0.30–0.55 | 0.903 | 0.794 |
| k=3, cümle=hepsi, eğitim=yok, eşik 0.30–0.50 | 0.902 | 0.804 |
| k=2, cümle=hepsi, eğitim=var, eşik 0.30–0.55 | 0.902 | 0.804 |
| k=3, cümle=hepsi, eğitim=yok, eşik 0.25–0.50 | 0.901 | 0.793 |
| k=1, cümle=hepsi, eğitim=var, eşik 0.35–0.55 | 0.900 | 0.807 |
| k=3, cümle=2, eğitim=var, eşik 0.25–0.50 | 0.899 | 0.795 |

## Karşılaştırma (rapor profilleri; ayarda kullanılmadı)

| Motor | kappa (ayar) | kappa (rapor) | tam isabet (rapor) | Spearman (rapor) | NDCG@10 (rapor) | F2 zayıf payı | rapor etiket dağılımı 0/1/2/3 |
|---|---|---|---|---|---|---|---|
| Şu anki (2.4.2) | 0.891 | 0.923 | 80 % | 0.900 | 0.991 | 33 % | 53/12/25/26 |
| Deneme: k=1, cümle=hepsi, eğitim=var, eşik 0.30–0.55 | 0.908 | 0.892 | 78 % | 0.900 | 0.991 | 21 % | 53/8/25/30 |
| Deneme, aynı seçenek, eşik = konu eşikleri | 0.900 | 0.890 | 78 % | 0.901 | 0.992 | 32 % | 53/8/27/28 |

F2 zayıf payı: başvurulabilen etiketli çiftlerde F2 < 0,45 ("Zayıf" gösterilen) olanların oranı.
