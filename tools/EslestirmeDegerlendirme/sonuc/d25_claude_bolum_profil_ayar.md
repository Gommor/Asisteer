# Profil uyumu denemesi (motor 2.4.2 tabanı, model: ytu-ce-cosmos/turkish-e5-large)

Deneme: F3 (düzey ve bölüm) puana girmez; F2 = ilan konusu ile profilin bütün metinleri (en yakın k metnin ortalaması). Ağırlıklar F1 0,55 / F2 0,30 / F4 0,15. Seçim yalnızca ayar profillerinde (kappa, sınırlar 35/55/75 sabit).

## Ayar profillerinde en iyi 10 (toplam 1 seçenek)

| Seçenek | kappa (ayar) | Spearman (ayar) |
|---|---|---|
| k=1, cümle=hepsi, eğitim=var, eşik 0.30–0.55 (yakın kümede seçildi) | 0.944 | 0.844 |

## Karşılaştırma (rapor profilleri; ayarda kullanılmadı)

| Motor | kappa (ayar) | kappa (rapor) | tam isabet (rapor) | Spearman (rapor) | NDCG@10 (rapor) | F2 zayıf payı | rapor etiket dağılımı 0/1/2/3 |
|---|---|---|---|---|---|---|---|
| Şu anki (2.4.2) | 0.922 | 0.963 | 93 % | 0.878 | 0.997 | 57 % | 77/7/2/11 |
| Şu anki, konu alt eşiği 0,30 | 0.928 | 0.974 | 95 % | 0.884 | 0.998 | 40 % | 75/9/2/11 |
| Deneme: k=1, cümle=hepsi, eğitim=var, eşik 0.30–0.55 (yakın kümede seçildi) | 0.944 | 0.979 | 96 % | 0.880 | 0.998 | 37 % | 75/9/3/10 |
| Deneme, aynı seçenek, eşik = konu eşikleri | 0.939 | 0.952 | 91 % | 0.872 | 0.995 | 52 % | 80/4/3/10 |

Şu anki motorda başvurulabilen etiketli çiftlerde F3 ortalaması 0.63, F3 = 1 olanların payı 30 % (92 çift).

F2 zayıf payı: başvurulabilen etiketli çiftlerde F2 < 0,45 ("Zayıf" gösterilen) olanların oranı.
