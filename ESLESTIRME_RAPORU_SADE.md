# Asisteer eşleştirme modeli: nasıl çalışıyor

**Kapsam.** Öğrenci profili ile proje ilanının eşleştirilmesi (`eslestirme-v2` dalı, motor 2.5).

**Dosya yolları.** Depo köküne (`Asisteer/`) göredir. Geçmişin ve her kararın ayrıntısı `ESLESTIRME_RAPORU.md` dosyasındadır.

---

## 1. Kısaca

- Motor bir öğrenci ile bir ilanı karşılaştırır. Sonuçta üç şey çıkar: 0–100 arası bir puan, bir etiket ve gerekçeler.
- Aynı hesap iki yerde kullanılır:
  - öğrenciye ilanları sıralarken
  - akademisyene başvuranları sıralarken
- Hesap tamamen sunucuda yapılır. Gemini eşleştirmede kullanılmaz.
- Anlamsal benzerliği yerel bir Türkçe model hesaplar: `turkish-e5-large`. Böylece öğrenci verisi dışarı çıkmaz ve herkes aynı yöntemle puanlanır.
- Aynı girdi her zaman aynı puanı ve aynı gerekçeyi verir.

Motor dört adımda çalışır:

1. Kesin koşullara bakar. Biri sağlanmıyorsa öğrenci başvuramaz.
2. İlanın her gereksinimini öğrencinin profiliyle tek tek eşleştirir.
3. Üç parçayı ağırlıklı toplar ve puanı hesaplar.
4. Puanı etikete çevirir ve gerekçeleri yazar.

Kod: `Services/Eslestirme/FitEngine.cs`. Bütün sayılar: `Services/Eslestirme/FitWeights.cs`.

---

## 2. Kesin koşullar

Aşağıdakilerden biri sağlanmıyorsa öğrenci ilana başvuramaz ve ilan ona önerilmez. İlanda boş bırakılan alan "herkese açık" demektir.

| Koşul | Ne zaman sağlanır |
|---|---|
| Düzey | Öğrencinin düzeyi (lisans, yüksek lisans…) ilanın kabul ettikleri arasında |
| Bölüm | Öğrencinin bölümü ilanın istediği bölümlerden biri |
| Çalışma şekli | Uzaktan, hibrit ya da yerinde tercihi uyuyor |
| Konum | Hibritte en çok 150 km, yerinde en çok 90 km. Taşınmaya açık öğrenci için konum aranmaz. İlanda en çok 3 şehir olabilir; en yakını sayılır. |
| Son tarih | Başvuru süresi dolmamış |

---

## 3. Gereksinimlerin eşleştirilmesi

İlanın her gereksinimi (örneğin "Python", "Sonlu elemanlar analizi") ayrı ayrı ele alınır. Gereksinimler "Gerekli" ya da "Tercih edilen" olarak işaretlenir.

Motor her gereksinim için profilde üç yoldan kanıt arar ve en yüksek sonucu alır:

| Yol | Ne yapar | Değer |
|---|---|---|
| **Kesin ad** | Beceri listesinde aynı adı ya da eş anlamını arar ("ML" = "Makine öğrenmesi"). Adı proje, deneyim, tez ve sertifika metinlerinde de arar. | 1 |
| **Beceri ağı** | Becerileri bir ağaçta tutar (alan → grup → beceri). İki beceri ağaçta yakınsa puan verir (Wu–Palmer benzerliği, en az 0,75). | En çok 1 |
| **Anlamsal benzerlik** | Gereksinimi profildeki cümlelerle (deneyim, proje, tez, sertifika) yerel modelle karşılaştırır. | En çok 0,7 |

Beceri ağının iki sınırı vardır:

- Öğrencide yalnızca daha genel beceri varsa en çok 0,6 alır. Örnek: öğrencide "Derin öğrenme" var, ilan "PyTorch" istiyor.
- Öğrencide yalnızca kardeş bir araç varsa en çok 0,45 alır. Örnek: öğrencide "React" var, ilan "Angular" istiyor.
- Ters yön sınırsızdır: öğrencide "Keras" varsa, istenen "Derin öğrenme" tam karşılanır.

Anlamsal benzerlik en çok 0,7 verir, çünkü açıkça yazılmış bir beceri metinden çıkarılandan her zaman üstün sayılmalıdır. 3 harften kısa adlara ("R") uygulanmaz.

Her gereksinim ekranda şöyle gösterilir:

| Değer | İşaret | Anlamı |
|---|---|---|
| 0,85 ve üstü | ✓ | var |
| 0,5 – 0,85 | ~ | kısmen var |
| 0,5 altı | ✗ | yok |

---

## 4. Puan

**Puan = S · 100 · (0,55 · C · F1 + 0,30 · F2 + 0,15 · F4)**

| Parça | Ağırlık | Neyi ölçer |
|---|---|---|
| **F1 Gereksinimler** | %55 | Gereksinimlerin ne kadarının karşılandığı. Gerekli olanlar 2, tercih edilenler 1 kat sayılır. |
| **F2 Profil uyumu** | %30 | İlanın konusu öğrencinin profiline ne kadar yakın (bkz. aşağıda). |
| **F4 Konum** | %15 | Uzaktan ya da aynı şehirse tam puan; uzaklık arttıkça azalır. |

Düzey ve bölüm puana girmez. İkisi de kesin koşuldur: öneride görünen her ilan zaten öğrencinin düzeyine ve bölümüne açıktır, bu yüzden puanda ayrıca sayılmaz.

İki çarpan:

- **C (eksik gerekli beceri).** Karşılanan Gerekli sayısı / bütün Gerekli sayısı. Yalnızca F1'i küçültür. Örnek: 3 gerekliden 2'si varsa F1 × 0,67.
- **S (haftalık saat).** Öğrenci ilanın istediğinden az saat ayırabiliyorsa bütün puan küçülür: S = (öğrenci saati / ilan saati)^0,75, en çok 1. Örnek: 15 saat isteyen ilana 10 saat ayıran öğrenci için S = 0,74.

Bir sınır daha var: öğrenci hiçbir Gerekli beceriyi karşılamıyorsa puan 35'in altında kalır ve ilan ona önerilmez.

Yerel model yüklenemezse anlamsal benzerlik ve F2 kapanır. Kalan parçaların ağırlıkları yeniden ölçeklenir.

### F2 Profil uyumu nasıl hesaplanır

- İlanın başlığı ve açıklaması tek bir metin olarak alınır.
- Öğrenci tarafında profilin bütün metinleri ayrı ayrı alınır: hedef, tanıtım yazısı, tez konusu, her proje, her deneyim, eğitim alanı ve bölüm.
- Model ilan metnini bunların her biriyle karşılaştırır; en yakın olanı sayılır.
- Benzerlik 0,30'un altındaysa F2 = 0, 0,55'in üstündeyse F2 = 1, arada orantılıdır.

---

## 5. Etiketler

| Puan | Etiket |
|---|---|
| 75 ve üstü | Çok uyumlu |
| 55 – 75 | Uyumlu |
| 35 – 55 | Kısmen uyumlu |
| 35 altı | Düşük uyum (öneri listesinde gösterilmez) |

---

## 6. Örnek hesap (uydurma)

- **İlan.** Gerekli: Python, Veri analizi, Derin öğrenme. Tercih edilen: Docker, İngilizce.
- **Öğrenci.** Python, Veri analizi, Keras, İngilizce. Docker yok.

| Gereksinim | Kat | Nasıl bulundu | Değer |
|---|---|---|---|
| Python | 2 | Kesin ad | 1 |
| Veri analizi | 2 | Kesin ad | 1 |
| Derin öğrenme | 2 | Beceri ağı (Keras) | 0,89 |
| Docker | 1 | Bulunamadı | 0 |
| İngilizce | 1 | Kesin ad | 1 |

- F1 = 6,78 / 8 = 0,848. Bütün Gerekli beceriler var, yani C = 1.
- F2 = 0,75, F4 = 0,80 olsun.
- Puan = 100 · (0,55 · 0,848 + 0,30 · 0,75 + 0,15 · 0,80) = 100 · (0,466 + 0,225 + 0,12) = **81,1 → Çok uyumlu**.

Aynı örnekte iki değişiklik:

- **Öğrenci haftada 10 saat ayırabiliyor, ilan 15 saat istiyor.** S = 0,74, puan **59,9 → Uyumlu**.
- **Öğrencide Keras yok.** Derin öğrenme eksik kalır: F1 = 0,625 ve C = 2/3. Puan **57,4 → Uyumlu**.

---

## 7. Kim neyi görür

| Kişi | Ne görür |
|---|---|
| **Öğrenci** | Puanı görmez. Etiketi, "Gerekli 3 becerinin 2'si sende" özetini, en güçlü iki gerekçeyi, ✓ ~ ✗ satırlarını kanıtlarıyla (örnek: “X” projende kullanmışsın), eksikleri ve "Profilini güçlendir" önerisini görür. |
| **Akademisyen** | Puanı ve dökümünü görür. Örnek: "Gereksinim 18/50 · Profil uyumu 25/30 · Konum 13/15, ceza ×0,67, haftalık saat yetmediği için ×0,74". |

Gemini'nin akademisyene yazdığı "uyum yazısı" eşleştirme değildir. Motorun tablosunu dayanak alır ve yalnızca tamamlar; puan üretmez.

Kod: `FitReport.cs`, `FitWording.cs`, `Views/MentorListings/Review.cshtml`.

---

## 8. Yerel anlamsal model

- **Model.** `ytu-ce-cosmos/turkish-e5-large`, MIT lisanslı (Izdas vd., SIU 2025). multilingual-e5-large-instruct modelinin Türkçe için geliştirilmiş sürümüdür.
- **Çalışma biçimi.** ONNX biçiminde, sunucuda yerel çalışır. Dosyaları depo kökündeki `modeller/turkish-e5/` klasöründedir.
- **Eşikler.** Modele özgüdür ve `modeller/turkish-e5/asisteer_model.json` dosyasında tutulur:
  - gereksinim için 0,33 / 0,45
  - profil uyumu için 0,30 / 0,55
- **Hız** (`tools/EslestirmeDegerlendirme/sonuc/hiz_olcumu.md`):
  - model yükleme 7,0–7,7 sn
  - 400 çift, önbellek boşken yaklaşık 35 sn (çift başına ~88 ms)
  - Sonuçlar saklandığı için aynı çift yeniden hesaplanmaz.

---

## 9. Beceri ağı

- **Yapı.** Alan → beceri grubu → (ara kavram) → beceri. Bir becerinin birden çok üstü olabilir.
- **Boyut.** 105 bölüm, 870 beceri, 308 alt-üst bağı, 23 ara kavram, 20 alan; ayrıca eş anlamlar.
- **Kod.** `Data/Katalog/SkillTree.cs`, `SkillCatalog.cs`, `Services/Eslestirme/SkillMatch.cs`.

---

## 10. Gemini nerede kullanılır

| İş | Gemini |
|---|---|
| Puan, sıra, etiket, gerekçe | **Kullanılmaz** |
| CV'den profil önerisi | Öğrencinin rızası ve onayıyla |
| İlan belgesinden form önerisi | Rızayla |
| "Sana göre özet" ve akademisyene uyum yazısı | Kullanılır; puan üretmez |

Model: `gemini-3.8-flash` (`Services/YapayZeka/GeminiClient.cs`).

---

## 11. Nasıl test edildi

Gerçek kullanıcı verisi olmadığı için uydurma test kümeleri hazırlandı. Kümeler yapay zekâ yargıcıyla 0–3 arasında etiketlendi. Motorun etiketleri bunlarla karşılaştırıldı.

| Küme | Boyut | Sonuç |
|---|---|---|
| Ana küme | 20 profil × 20 ilan (400 çift) | NDCG@10 0,996; tam isabet %97 |
| Yakın çift kümesi (benzer ilanların kontrollü kopyaları) | 267 çift | Etiket uyumu (kappa) 0,892; tam isabet %78 |
| Bağımsız küme (ayar için kullanılmadı) | 512 çift | Zor çiftlerde kappa 0,832; iki kademelik hata yok |
| Mühendislik bölüm kümesi (10 bölüm; yalnızca öğrencinin bölümüne açık ve başvurabildiği ilanlar) | 150 çift | Kappa 0,887; tam isabet %73; iki kademelik hata 1 |

Mühendislik bölüm kümesinde öğrenciler yalnızca kendi bölümlerine açık ilanlarla karşılaştırıldı. Kesin koşulları geçemeyen çiftler etiketlenmedi: ilk turda motorun "başvuramaz" dediği 102 çiftin hepsine yargıç da 0 vermişti.

Motorun bilinen eğilimi temkinli olmak: yargıcın "çok uygun" dediği çiftlerin bir kısmında 1 gerekli beceri eksik olduğu için "Uyumlu" diyor.

Sonuçlar motor 2.5 ile ölçüldü (`tools/EslestirmeDegerlendirme/sonuc/d25_karsilastirma.md`). Araç: `tools/EslestirmeDegerlendirme/`. Birim testleri: 374, hepsi geçiyor (`Asisteer.Tests`).

---

## 12. Sınırlılıklar

- Test kümeleri uydurma; gerçek kullanıcı verisi yok.
- Etiketler insan değil, yapay zekâ yargıcından geliyor. İnsan yalnızca motorla yargıcın ayrıştığı çiftleri inceledi.
- Motor, projeden çıkarılabilen ama yazılmamış becerileri kaçırabiliyor. Bu yüzden en iyi eşleşmelerde temkinli kalıyor.
- Hız yalnızca 400 çiftte ölçüldü; binlerce ilanla ölçülmedi.
- Test verisini yazan ve etiketleyen aynı model ailesi (Claude); tek yargıç.
