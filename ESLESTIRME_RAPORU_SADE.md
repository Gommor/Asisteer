# Asisteer eşleştirme modeli: nasıl çalışıyor

**Kapsam.** Öğrenci profili ile proje ilanının eşleştirilmesi (`eslestirme-v2` dalı, motor 2.7.8).

**Kimin için.** Ekip arkadaşları: modelin bugün ne yaptığını ve neden böyle olduğunu bilmek, sunumda anlatabilmek için. Ayrıntılı geçmiş `ESLESTIRME_RAPORU.md` dosyasındadır; burada yalnızca son hâl ve son kararlar var.

**Sunumda tek cümleyle.** Asisteer, ilanın her gereksinimini öğrencinin profilinde tek tek arar, olmazsa olmaz becerileri ayrıca tartar, profilin ilan konusuna yakınlığını yerel bir Türkçe modelle ölçer ve öğrenciye puan yerine gerekçeli bir etiket gösterir; öğrenci verisi eşleştirme için dışarı çıkmaz.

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

Beceriler iki türe ayrılır (motor 2.6):

- **Araç:** yazılım, programlama dili ya da ürün adı. Örnek: PyTorch, SQL, SolidWorks, ANSYS, Abaqus, Arduino.
- **Konu:** bir alan ya da yöntem. Örnek: Görüntü işleme, Sonlu elemanlar analizi, Doğrusal programlama.

Öğrencide istenen beceri yoksa, sadece yakın bir beceri varsa:

| Öğrencide olan | İstenen | Sonuç | Neden |
|---|---|---|---|
| Bir üst konu ("Optimizasyon") | Konu ("Doğrusal programlama") | ~ kısmen (0,6) | Alanı bilen alt konuyu kısmen bilir (ağaçtaki görünmeyen ara kavramlar kademe sayılmaz) |
| Bir üst konu ("Yapay zeka") | Konu ("Makine öğrenmesi") | ~ kısmen (0,6) | Doğrudan alt konusu |
| İki+ kademe üst konu ("Yapay zeka") | Konu ("Derin öğrenme") | ≈ uzak (0,4) | Çok genel bir alan adı alt konuyu bildiğini göstermez |
| Genel beceri ("Sonlu elemanlar analizi") | Araç ("Abaqus") | ≈ uzak (0,4) | Alanı bilmek o aracı kullandığını göstermez |
| Kardeş araç ("React") | Araç ("Angular") | ≈ uzak (0,45) | Benzer aracı bilmek yetmez |
| Alt beceri ("Keras") | Üst beceri ("Derin öğrenme") | ✓ var | Ters yön sınırsız |

Anlamsal benzerlik en çok 0,7 verir, çünkü açıkça yazılmış bir beceri metinden çıkarılandan her zaman üstün sayılmalıdır. İstenen bir araçsa ve adı cümlede geçmiyorsa anlamsal benzerlik en çok 0,45 olur, yani eksik: "Python ve Gemini API ile web uygulaması" cümlesi FastAPI ya da PyTorch kullanıldığını göstermez. Adın bir parçası geçiyorsa ("Simulink'te model kurdum" → MATLAB / Simulink) sınır yoktur. 3 harften kısa adlara ("R") uygulanmaz.

Her gereksinim ekranda şöyle gösterilir:

| Değer | İşaret | Anlamı |
|---|---|---|
| 0,85 ve üstü | ✓ | var |
| 0,5 – 0,85 | ~ | kısmen var |
| 0,1 – 0,5 | ≈ | uzak: karşılanmış sayılmaz, puana küçük katkı |
| 0,1 altı | ✗ | yok (katkısı en çok birkaç onda bir puan) |

---

## 4. Puan

**Puan = S · 100 · (0,55 · C · F1 + 0,30 · F2 + 0,15 · F4)**

| Parça | Ağırlık | Neyi ölçer |
|---|---|---|
| **F1 Gereksinimler** | %55 | Gereksinimlerin ne kadarının karşılandığı. Gerekli olanlar 2, tercih edilenler 1 kat sayılır. |
| **F2 Konu uyumu** | %30 | İlanın konusu öğrencinin projelerine, deneyimlerine ve hedefine ne kadar yakın (bkz. aşağıda). Ek bir artıdır: çoğu adayda zayıf çıkması beklenir. |
| **F4 Konum** | %15 | Uzaktan ya da aynı şehirse tam puan; uzaklık arttıkça azalır. |

Düzey ve bölüm puana girmez. İkisi de kesin koşuldur: öneride görünen her ilan zaten öğrencinin düzeyine ve bölümüne açıktır, bu yüzden puanda ayrıca sayılmaz.

İki çarpan:

- **C (eksik gerekli beceri).** Karşılanan Gerekli sayısı / bütün Gerekli sayısı. Yalnızca F1'i küçültür. Örnek: 3 gerekliden 2'si varsa F1 × 0,67.
- **S (haftalık saat).** Öğrenci ilanın istediğinden az saat ayırabiliyorsa bütün puan küçülür: S = (öğrenci saati / ilan saati)^0,75, en çok 1. Örnek: 15 saat isteyen ilana 10 saat ayıran öğrenci için S = 0,74.

Bir sınır daha var: öğrenci hiçbir Gerekli beceriyi karşılamıyorsa puan 35'in altında kalır ve ilan ona önerilmez.

Yerel model yüklenemezse anlamsal benzerlik ve F2 kapanır. Kalan parçaların ağırlıkları yeniden ölçeklenir.

### F2 Konu uyumu nasıl hesaplanır

Önceki adı "Profil uyumu" idi. Ad, neyi ölçtüğünü daha açık söylesin diye 2.7'de değişti.

- İlanın başlığı ve açıklaması tek bir metin olarak alınır.
- Öğrenci tarafında profilin metinleri ayrı ayrı alınır: hedef, tanıtım yazısı, tez konusu, her proje ve her deneyim.
- Bölüm ve eğitim alanı sayılmaz: önerilen ilanlar zaten öğrencinin bölümüne açık. Önceden çoğu ilanda en yakın metin "Bilgisayar Mühendisliği" çıkıyor ve açıklama bir şey söylemiyordu. Çıkarılınca dört test kümesinde hiçbir etiket değişmedi.
- Bu metinlerin hiçbiri yoksa F2 = 0,5 (orta) sayılır ve "ölçülemedi" yazılır.
- Model ilan metnini bunların her biriyle karşılaştırır; en yakın olanı sayılır.
- Sertifikalar sınırlı sayılır (2.7.8): bir sertifika bu ilanda bir beceri satırına kanıt olduysa (ör. "Yapay zeka ✓ — Sertifikan var") konu uyumuna girmez, çift sayılmasın diye. Olmadıysa adı ilanla karşılaştırılır ve ne kadar ilgiliyse o kadar, en çok 0,4 değer verir (en çok 12 puan; derece en çok "Düşük"). Açıklama bunu söyler: "İlanın konusuna en yakın olan “…” sertifikan. Sertifikalar konu uyumuna yalnızca küçük bir katkı verir…". Ölçümde dört kümede hiçbir etiket ve kappa değişmedi; yalnızca konu uyumu çok düşük çiftlerde puan biraz arttı (en çok +4,2).
- Benzerlik 0,30'un altındaysa F2 = 0, 0,55'in üstündeyse F2 = 1, arada orantılıdır.
- Açıklama en yakın metni adıyla söyler ve derecenin nedenini yazar:
  - ✓ "İlanın konusu “Tweet duygu sınıflandırıcı” projenle güçlü biçimde örtüşüyor."
  - ~ "İlanın konusuna en yakın olan “Routiva” projen, ama konuları yalnızca kısmen benziyor; daha yakın bir proje, deneyim ya da hedef görünmüyor."
  - – (Düşük) "İlanın konusuna en yakın olan “DeepVerify” projen, ama benzerlik düşük; uyuma yalnızca küçük bir katkı verdi. Bu başlık ek bir artıdır…"
  - – (Yok) "Sende ilanın konusuna yakın bir proje, deneyim ya da hedef görünmüyor; en yakını olan hedefin bile çok uzak. Bu başlık ek bir artıdır…"
- Zayıf hâli kırmızı ✗ değil, gri "–" ile gösterilir: bir eksiklik değil, olmayan bir artıdır. Derecesi puana küçük katkı veriyorsa "Düşük", hiç vermiyorsa "Yok" diye yazılır; "Zayıf" deyip puan getirmesi çelişkili okunuyordu.
- En yakın metin hedef, tanıtım ya da tezse, bu metnin ilana en yakın cümlesi alıntılanır. Okul ve bölüm cümlesi ("… Bilgisayar Mühendisliği 3. sınıf öğrencisiyim") ile not ortalaması cümlesi ("3.59/4.00 ortalamamla …") konuyu anlatmadığı için alıntılanmaz. Benzerlik düşükken hedef, tanıtım ve tezden cümle alıntılanmaz, yalnızca kaynağı söylenir (o zaman "en yakın cümle" çoğu zaman rastgele olur).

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
| **Öğrenci** | Puanı görmez. Etiketi, "Gerekli 3 becerinin 2'si sende" özetini ve en güçlü iki gerekçeyi görür. İlan sayfasında açıklama üç başlığa ayrılır: **Beceriler**, **Konu uyumu**, **Süre ve konum**. Her başlığın yanında derecesi (güçlü / orta / zayıf; konu uyumunda düşük / yok), altında iyi ve zayıf yanları birlikte yazar (örnek: “Profilinde daha genel olan Yapay zeka var; Makine öğrenmesi ayrıca yazmıyor”). Tam karşılanmayan her beceri satırının altında "Kullandıysan profiline ekle" bağlantısı vardır: öğrenci "gerçekten kullandım" diye onaylayınca beceri eklenir, uyum yeniden hesaplanır ve aynı ilana dönülür. (Önceden ayrı bir "Uyumunu artırmak için" bölümü satırları tekrar ediyordu, kaldırıldı.) Panodaki "Profilini güçlendir" kartı birçok ilanda istenen eksik becerileri toplar. Beceri adları katalogdaki gibi yazılır (ilan "python" diye kaydetse de "Python"); anlamca bulunan kanıtın kaynağı söylenir ("REST API (Routiva projenden)"). |
| **Akademisyen** | Puanı ve dökümünü görür. Örnek: "Gereksinim 30/55 · Konu uyumu 25/30 · Konum 13/15, ceza ×0,67, haftalık saat yetmediği için ×0,74". Başvuru sayfasında aynı açıklamayı Beceriler ve Konu uyumu başlıklarıyla, üçüncü şahısla ("Adayın profilinde …") okur; her beceri satırında değeri ve puana katkısı yazar ("değer 0,6 → +7,6 puan"; ≈ olan gerekli satırda "karşılanmış gerekli sayılmaz"). |

Gemini'nin akademisyene yazdığı "uyum yazısı" eşleştirme değildir. Motorun tablosunu dayanak alır ve yalnızca tamamlar; puan üretmez.

Kod: `FitReport.cs`, `FitWording.cs`, `Views/MentorListings/Review.cshtml`.

---

## 8. Yerel anlamsal model

- **Model.** `ytu-ce-cosmos/turkish-e5-large`, MIT lisanslı (Izdas vd., SIU 2025). multilingual-e5-large-instruct modelinin Türkçe için geliştirilmiş sürümüdür.
- **Çalışma biçimi.** ONNX biçiminde, sunucuda yerel çalışır. Dosyaları depo kökündeki `modeller/turkish-e5/` klasöründedir.
- **Eşikler.** Modele özgüdür ve `modeller/turkish-e5/asisteer_model.json` dosyasında tutulur:
  - gereksinim için 0,33 / 0,45
  - konu uyumu için 0,30 / 0,55
- **Hız** (`tools/EslestirmeDegerlendirme/sonuc/hiz_olcumu.md`):
  - model yükleme 7,0–7,7 sn
  - 400 çift, önbellek boşken yaklaşık 35 sn (çift başına ~88 ms)
  - Sonuçlar saklandığı için aynı çift yeniden hesaplanmaz.

---

## 9. Beceri ağı

- **Yapı.** Alan → beceri grubu → (ara kavram) → beceri. Bir becerinin birden çok üstü olabilir.
- **Boyut.** 105 bölüm, 870 beceri, 329 alt-üst bağı, 23 ara kavram, 20 alan; ayrıca eş anlamlar.
- **Sürüm 3 (20.12).** Çerçeve ve kütüphaneler diline bağlandı: React, Vue.js, Node.js, TypeScript → JavaScript; Angular → TypeScript; Django, Flask, Pandas, NumPy → Python; ASP.NET Core → C#; Spring Boot → Java; Flutter → Dart; Laravel → PHP. React yazan öğrenci JavaScript isteğini tam karşılar; tersi eksik kalır (dil genel beceri, çerçeve araç). Ayrıca Görüntü işleme → Sinyal işleme (Bilgisayarla görünün yanında), OpenCV → Görüntü işleme, FPGA → Dijital devre tasarımı, IoT → Gömülü sistemler, Ağ güvenliği → Bilgisayar ağları, Optimizasyon / Simülasyon modelleme / Karar analizi → Yöneylem araştırması. Etkisi: yakın kümede 3 etiket değişti, uyum katsayısı 0,914 → 0,913; diğer kümelerde değişmedi.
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

## 11. Son kararlar ve neden böyle

Her kararda önce bir gerekçe kondu, sonra seçenekler test kümelerinde karşılaştırıldı. Seçimler tek numaralı profillerde yapıldı, sonuçlar çift numaralılarda okundu.

| Karar | Neden | Hangi test gösterdi |
|---|---|---|
| Eşleştirmede Gemini yok, yerel Türkçe model var | Veri dışarı çıkmaz, herkes aynı yöntemle puanlanır | Yerel model Google'ın bulut modeliyle aynı düzeyde sıraladı (yakın küme NDCG@10 0,973 / 0,967) |
| Haftalık saat bütün puanı çarpar (S) | Saat bir benzerlik değil, "yapabilir mi" sorusu | Fazladan saat isteyen ilanlar önceden 82 puan alıyordu; S ile yakın kümede kappa 0,800 → 0,883 |
| Düzey ve bölüm puana girmez, yalnızca kesin koşul | Önerilen her ilan zaten bunları sağlıyor; puanda ikinci kez sayılıyordu | Mühendislik bölüm kümesi 1. turda zor çiftlerde kappa 0,849 → 0,884 |
| Proje konusu yerine profil (bugün konu) uyumu (profilin bütün metinleri, eşik 0,30–0,55) | Uygun çiftlerin yarısından çoğunda "proje konusu zayıf" görünüyordu | "Zayıf" görünen çift oranı %57 → %37 |
| Eksik gerekli beceri cezası (C) kalır, sertliği 1 | Tercih edilen beceriler olmazsa olmaz beceriyi kapatmamalı | C kaldırılıp gerekliye fazla ağırlık verilince iki kademelik hata 5 → 20 |
| "En az X ay deneyim" puana girmez | Sitede bu alan yok | — |
| Etiket sınırları 35 / 55 / 75 | Literatürdeki başlangıç değerleri | — |
| Sertifika konu uyumuna sınırlı katılır (2.7.8) | Beceriye kanıt olmayan sertifika (ör. "Medical Image Analysis") ilgi alanını gösterebilir | Yalnızca beceri satırında kullanılmadıysa, en çok 0,4; dört kümede etiket ve kappa değişmedi |
| Konu uyumunda bölüm sayılmaz (2.6.2) | Önerilen ilanlar zaten bölüme açık; açıklama hep "Bilgisayar Mühendisliği" diyordu | Dört kümede hiçbir etiket değişmedi |
| İki+ kademe uzak genel beceri eksik (2.6.1) | "Yapay zeka" yazmak derin öğrenme ya da görüntü işleme bildiğini göstermez | Test kümelerinde puan değişmedi; etkisi gerçek profillerde |
| "Profil uyumu" adı "Konu uyumu" oldu, zayıfı nötr (2.7) | Çoğu adayda zayıf çıkıyor ve kırmızı görünüp kafa karıştırıyordu; aslında ek bir artı | Yalnızca görünüm; puan değişmedi |
| Konu uyumunda ilanı 2–3 cümlelik parçalara bölmek denendi, alınmadı (2.7) | Uzun ilanda konu dağılıyor mu diye bakıldı | Kappa artmadı, bölüm kümesinde 0,886 → 0,879 |
| Yalnızca proje adına dayanan anlamca kanıtı eksik saymak denendi, alınmadı (2.7) | "Routiva" adı dağıtık sistemlere kanıt sayılıyordu | Adlar çoğu zaman açıklayıcı ("Lityum iyon pil için 4 hücreli aktif dengeleyici kart"); iki çift yargıçtan uzaklaştı |
| Genel bir kavramın yalnızca metinde geçmesini kısmen saymak denendi, alınmadı (2.7) | "Algoritmalar" bir proje cümlesinde geçince ✓ oluyordu | Bölüm kümesinde kappa 0,886 → 0,880 |
| Eksik (✗) satırı 0 saymak denendi, alınmadı (2.7.5) | Öğrenci ✗ görürken satırın küçük değeri (0,4 gibi) puana giriyordu | Ortalama puan ~1 düştü ama sınırdaki çiftler bir alt etikete indi, önerilen çift %3–8 azaldı; bağımsız kümede kappa 0,944 → 0,914. Bunun yerine puan getiren eksik satır "≈ Uzak" işaretiyle gösterilir (✗ yalnızca hiç katkı yoksa); akademisyen her satırın değerini ve puana katkısını görür (2.7.6) |
| Araç ve konu ayrımı (2.6) | Adı geçmeyen araç benzer cümleden, alt konu çok genel bir alandan "kısmen" sayılıyordu | Yakın kümede kappa 0,892 → 0,928, iki kademelik hata 4 → 0 |

## 12. Nasıl test edildi

Gerçek kullanıcı verisi olmadığı için uydurma test kümeleri hazırlandı. Kümeler yapay zekâ yargıcıyla 0–3 arasında etiketlendi. Motorun etiketleri bunlarla karşılaştırıldı.

| Küme | Boyut | Sonuç |
|---|---|---|
| Ana küme | 20 profil × 20 ilan (400 çift) | NDCG@10 0,995; tam isabet %97 |
| Yakın çift kümesi (benzer ilanların kontrollü kopyaları) | 267 çift | Etiket uyumu (kappa) 0,918; tam isabet %79; iki kademelik hata yok |
| Bağımsız küme (ayar için kullanılmadı) | 512 çift | Zor çiftlerde kappa 0,826; iki kademelik hata yok |
| Mühendislik bölüm kümesi (10 bölüm; yalnızca öğrencinin bölümüne açık ve başvurabildiği ilanlar) | 150 çift | Kappa 0,886; tam isabet %72; iki kademelik hata 1 |

Mühendislik bölüm kümesinde öğrenciler yalnızca kendi bölümlerine açık ilanlarla karşılaştırıldı. Kesin koşulları geçemeyen çiftler etiketlenmedi: ilk turda motorun "başvuramaz" dediği 102 çiftin hepsine yargıç da 0 vermişti.

Motorun bilinen eğilimi temkinli olmak: yargıcın "çok uygun" dediği çiftlerin bir kısmında 1 gerekli beceri eksik olduğu için "Uyumlu" diyor.

Sonuçlar motor 2.6 ile ölçüldü (`tools/EslestirmeDegerlendirme/sonuc/d26_karsilastirma.md`; 2.5 ile karşılaştırma orada). Araç: `tools/EslestirmeDegerlendirme/`. Birim testleri: 374, hepsi geçiyor (`Asisteer.Tests`).

---

## 13. Sınırlılıklar

- Test kümeleri uydurma; gerçek kullanıcı verisi yok.
- Etiketler insan değil, yapay zekâ yargıcından geliyor. İnsan yalnızca motorla yargıcın ayrıştığı çiftleri inceledi.
- Motor, projeden çıkarılabilen ama yazılmamış becerileri kaçırabiliyor. Bu yüzden en iyi eşleşmelerde temkinli kalıyor.
- Hız yalnızca 400 çiftte ölçüldü; binlerce ilanla ölçülmedi.
- Test verisini yazan ve etiketleyen aynı model ailesi (Claude); tek yargıç.

---

## 14. Öneriler ve açık işler

**Sunumda vurgulanabilecekler**

- Puan değil gerekçe: öğrenci her gereksinim için ✓ / ~ / ≈ / ✗ ve nedenini görür. Örnekler:
  - ✓ "Profilinde yazılı" / "Sertifikan içinde geçiyor"
  - ~ "Profilinde daha genel olan Yapay zeka var; Makine öğrenmesi ayrıca yazmıyor" / "Adı geçmiyor; anlamca en yakın kanıt … projen"
  - ≈ "Profilinde yalnızca genel bir alan olarak Yapay zeka var; Derin öğrenme çok daha özel bir konu ve ayrıca yazmıyor"
  - ≈ "Profilinde daha genel olan Derin öğrenme var; TensorFlow ayrıca yazmıyor, alanı bilmek bu aracı kullandığını göstermez"
  - Her kısmen ya da yakın-beceri satırı neden tam sayılmadığını kendisi söyler.
  - ✗ "Profilinde SQL ya da ona yakın bir beceri görünmüyor" (eksikte alakasız alıntı gösterilmez)
  - Özet tam ve kısmeni ayırır: "Gerekli becerilerden sende olanlar: Python; kısmen olanlar: Makine öğrenmesi".
- Araç ve konu ayrımı: "Yapay zeka" yazan öğrenci "PyTorch" isteyen ilanda kısmen sayılmaz; aracı kullandığını gösteren bir şey yoksa eksik görünür. Konuda da yalnızca bir kademe aşağısı kısmen sayılır.
- Konu uyumu öğrencinin hangi projesinin ya da deneyiminin ilana yakın olduğunu söyler; bölümden söz etmez. Zayıfsa bir eksik olarak değil, olmayan bir artı olarak gösterilir.
- Olmazsa olmaz beceriler telafi edilemez: tercih edilen beceriler eksik bir gerekli beceriyi kapatamaz.
- Kesin koşullar yargıçla birebir uyuştu: motorun "başvuramaz" dediği 102 çiftin hepsine yargıç da 0 verdi.
- Model temkinli: emin olmadığında bir kademe düşük etiket verir; zayıf ilanı göstermemek, uygunsuz ilanı göstermekten daha az zararlı.

**Açık işler**

- `modeller/turkish-e5/asisteer_model.json` git'te yok. Canlıya alırken içinde `ProfileLow 0,30` ve `ProfileHigh 0,55` olmalı; güncel kopya `tools/ModelHazirla/asisteer_model.turkish-e5.json`.
- v2 master'a birleşince canlıda da `gemini-3.8-flash` kullanılacak (karar 20.12). Render'da `Gemini__Model` ortam değişkeni varsa kaldırılmalı.
- Sunum ve posterdeki test sayısı (355 → 374) ve eşleştirme anlatımı 2.6'ya göre güncellenmeli.

**İleride**

- Gerçek kullanıcılarla ölçüm: `MatchEvents` tablosu öneri gösterme, açma, başvuru ve 👍/👎 olaylarını etiketle birlikte zaten kaydediyor; "Çok uyumlu" önerilerin gerçekten daha çok başvuru alıp almadığına bakılabilir.
- Akademisyenlerden küçük bir insan etiketi kümesi (ör. 50 çift) toplayıp yapay zekâ yargıcıyla karşılaştırmak.
- "1 gerekli eksik ama çok uygun" çiftler: ilan sahibi bir gerekli beceriyi "öğrenilebilir" diye işaretleyebilirse ceza o beceri için yumuşatılabilir.
- Binlerce ilanla hız ölçümü.
