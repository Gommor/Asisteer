# Konu uyumu iyileştirmesi (motor 2.7.9, 21.12.2026)

**Sorun.** Berkay'ın "AI Yalan Haber Tespiti (DeepVerify)" projesi, "Türkçe haber başlıklarında yanıltıcı başlık tespiti" ilanıyla
aynı konuda olduğu hâlde konu uyumu 0,43 (Düşük/Orta sınırı) çıkıyordu. Neden: Gemini proje açıklamasını kısaltıyor ve açıklama teknoloji
ağırlıklı ("Python ve Gemini API kullanılarak geliştirilen… doğrulama platformu"); "yanıltıcı başlık", "sınıflandırma" gibi kelimeler geçmiyor.

**Karar.** İlan başlığı ayrıca, tek başına sorgu olur; ama yalnızca bütün ilan metniyle kosinüs zaten en az 0,40 ise sayılır
(`ProfileListingTitle`, `ProfileListingTitleGate`). Başlık tek başına eşleşme yaratamaz; yalnızca tam metnin yakın bulduğu çifti yukarı taşır.
Kapısız başlık, kısa başlıklarda tek kelime benzerliğiyle yanlış eşleşme üretiyordu ("Trafik işareti tanıma" ↔ "Ağ trafiğinde saldırı tespiti").

## 1. Kategorili konu test kümesi (`konu_testi/`, 540 çift)

F2 ölçeği: Güçlü ≥ 0,75, Orta ≥ 0,45. "Zor aynı konu": konu ürün adı ve teknoloji arkasında, gerçek DeepVerify dahil 16 çift.

| Seçenek | Aynı konu Orta+ / Güçlü | Zor aynı konu Orta+ / Güçlü | Yakın konu Orta+ | İlgisiz: yanlış Orta+ | AUC zor/ilgisiz | Gerçek DeepVerify |
|---|---|---|---|---|---|---|
| Taban (2.7.8) | %100 / %87 | %94 / %47 | %75 | 16 (%3,2) | 0,994 | 0,47 |
| Proje adı ayrıca | %100 / %100 | %94 / %59 | %75 | 61 (%12,2) | 0,986 | 1,00 |
| Cümle cümle (ilk hali, `;` da böler, ≥3 sözcük) | %100 / %87 | %100 / %47 | %75 | 24 (%4,8) | 0,993 | 0,58 |
| Cümle, düzeltilmiş (`;` bölmez, ≥6 sözcük) | %100 / %87 | %94 / %47 | %75 | 16 (%3,2) | 0,996 | 0,58 |
| İlan başlığı ayrıca (kapısız) | %100 / %87 | %100 / %59 | %75 | 19 (%3,8) | 0,997 | 0,63 |
| İlan 2 cümlelik pencere | %100 / %87 | %100 / %59 | %88 | 21 (%4,2) | 0,995 | 0,61 |
| Talimat "aynı araştırma konusu" (TR) | %100 / %87 | %94 / %59 | %75 | 64 (%12,8) | 0,986 | 0,76 |
| Simetrik (talimatsız) | %100 / %93 | %100 / %88 | %100 | 142 (%28,4) | 0,992 | 0,66 |
| **İlan başlığı, kapı 0,40 (alınan)** | %100 / %87 | **%100 / %59** | %75 | **16 (%3,2)** | **0,997** | **0,63** |
| İlan başlığı, kapı 0,38 | %100 / %87 | %100 / %59 | %75 | 17 (%3,4) | 0,997 | 0,63 |

## 2. Yargıçlı dört küme (motorun kendisi)

| Sürüm | κ yakın / ana / bağımsız / bölüm | Etiketi değişen (yargıca yaklaşan / uzaklaşan / etiketsiz) | F2'si artan çiftler: yargıç Düşük / Kısmen / Uyumlu / Çok |
|---|---|---|---|
| v31b taban | 0,913 / 0,958 / 0,944 / 0,886 | — | — |
| v31c cümle (ilk hali) | aynı | 0 / 0 / 1 | 23 / 4 / 1 / 1 |
| v32s cümle, düzeltilmiş | aynı | hiç değişmedi | 0 |
| v32t ilan başlığı, kapısız | 0,913 / 0,958 / 0,948 / 0,888 | 3 / 1 / 2 | 19 / 17 / 12 / 12 |
| **v32k ilan başlığı, kapı 0,40** | 0,913 / 0,958 / 0,944 / **0,888** | **2 / 1 / 2** | **6** / 13 / 11 / 12 |
| v32k38 kapı 0,38 | 0,913 / 0,958 / 0,948 / 0,888 | 3 / 1 / 2 | 9 / 15 / 12 / 12 |

Kapı, uygun olmayan çiftlere giden artışı 19'dan 6'ya indirdi; uygun çiftlere gidenler büyük ölçüde kaldı. 0,38 bir etiketi daha
yaklaştırıyor ama Düşük çiftlerde artış 9; "uymayan düşük kalsın" ilkesiyle 0,40 seçildi.

## 3. Yerel sitede Berkay'ın profili (24 başvurulabilir ilan)

Yalnızca "Türkçe haber başlıklarında yanıltıcı başlık tespiti" değişti: konu uyumu 0,43 → 0,64 (Orta), puan 78,1 → 84,4.
Diğer 23 ilanın konu uyumu ve puanı aynı kaldı (kapı yanlış eşleşmeyi engelledi).

## Alınmayanlar ve neden

- **Proje adı ayrıca:** iddialı adlar puanı şişiriyor (ilgisiz yanlış Orta 16 → 61; bağımsız kümede 2 çift yargıçtan uzaklaştı).
- **Cümle cümle:** artış çoğunlukla yargıcın Düşük dediği çiftlere gidiyordu (en kötü örnek: astım ilanı ↔ "sonuçları Python ile görselleştirdim").
  Düzeltilmiş hali zararsız ama yargıçlı kümelerde hiçbir şey değiştirmiyor. Kod duruyor, kapalı.
- **Talimatı değiştirmek / talimatsız:** ilgisiz çiftleri de yükseltiyor; eşikler bu talimata göre ayarlı.

## Bilinen sınır

Konu uyumu, proje açıklaması konuyu anlatmadığında Güçlü olamaz; DeepVerify Orta'da kalır. Profilin "hedef" metni beceri listesi
içerdiğinde (örnekte "Unreal Engine, C#, Modelleme…") birçok ilan için en yakın metin hedef oluyor ve konu uyumunu genel olarak taşıyor.
