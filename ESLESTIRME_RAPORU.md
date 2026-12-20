# Asisteer eşleştirme modeli: nasıl kurduk, neye dayandık, nasıl ölçtük

**Amaç.** Sunumdan ve tez güncellemesinden önce ekibin bilmesi gerekenler: hangi fikri nereden aldık, hangi değere biz karar verdik, bir değişikliğe neyi ölçerek vardık ve bunun kanıtı hangi dosyada.

**Kapsam.** Yalnızca profil–ilan eşleştirmesi (`eslestirme-v2` dalı, motor 2.4.1). Son durum: 18.12.2026.

**Dosya yolları.** Depo köküne (`Asisteer/`) göredir. `Downloads\` ile başlayanlar `C:\Users\b\Downloads\` klasöründedir.

**Sayılar.** Bu belgedeki her sayı, yanında adı geçen dosyadan alındı. Ölçülmemiş olan "ölçülmedi" diye yazıldı.

---

> **20.12 güncellemesi: motor 2.5 (Berkay'ın kararı).** F3 (düzey ve bölüm) puandan çıktı; düzey ve bölüm yalnızca kesin koşul. F2 "profil uyumu" oldu: ilan konusu profilin bütün metinleriyle (hedef, tanıtım, tez, proje, deneyim, eğitim alanı, bölüm) karşılaştırılıyor, en yakını sayılıyor, eşikler 0,30–0,55 (`asisteer_model.json`: `ProfileLow`, `ProfileHigh`). Ağırlıklar F1 0,55 / F2 0,30 / F4 0,15. "En az X ay" puana girmiyor (sitede girilecek alanı yok). Yeni mühendislik bölüm kümesi (`veri_bolum/`, `veri_bolum2/`) eklendi. Gerekçe ve bütün sayılar: `tools/EslestirmeDegerlendirme/sonuc/d25_karsilastirma.md`. Aşağıdaki bölümler 2.4.1'i anlatır; güncel durum için `ESLESTIRME_RAPORU_SADE.md`.

## 0. Tek sayfada özet

- **Ne yaptık?** Eski puanlama (beceri 40 + metin 20 + konum 30 + saat 10 puan; Gemini ilk 20'yi yeniden sıralıyordu) kaldırıldı. Yerine literatüre dayanan, **açıklanabilir, hibrit** bir uyum modeli yazıldı.
- **Gemini'nin rolü.** Eşleştirmede Gemini hiç kullanılmaz. Anlamsal benzerliği sunucuda yerel çalışan Türkçe bir model hesaplar (`turkish-e5-large`). Öğrenci verisi dışarı çıkmaz ve herkes aynı algoritmayla puanlanır.
- **Model nasıl çalışır?**
  1. Önce kesin koşullar: düzey, bölüm, çalışma şekli, şehir, son tarih.
  2. Sonra ilanın her gereksinimi tek tek eşleştirilir: kesin ad, beceri ağı (Wu–Palmer) ya da anlamsal benzerlik.
  3. Dört puan grubu ağırlıklı toplanır: gereksinim %50, proje konusu %20, deneyim/eğitim %15, konum %15.
  4. Karşılanmayan gerekli beceriler yalnızca gereksinim puanını küçültür (ceza C).
  5. Haftalık saat yetmiyorsa bütün puan küçülür (çarpan S).
  6. Öğrenci puanı değil, etiketi ve gerekçeyi görür.
- **Nasıl ölçtük?** Gerçek kullanıcı verisi olmadığı için uydurma test kümeleri hazırladık ve yapay zekâ yargıcıyla 0–3 arası etiketledik.
  - İlk yargıç Gemini 4 Carbon'du (bütçe nedeniyle durduruldu), sonra Claude oldu.
  - Motoru bu etiketlere karşı ölçtük.
  - Yargıçla ayrıştığı yerlere bakıp kuralları düzelttik.
  - En sonda hiç görmediği yeni bir kümede bir kez ölçtük.
- **Sonuç** (son sürüm, rapor profilleri):

  | Küme | Ölçü | Sonuç |
  |---|---|---|
  | Yakın çift kümesi | Etiket uyumu (kappa) | 0,883 → **0,923** |
  | Yakın çift kümesi | Tam isabet | %72 → **%80** |
  | Ana küme | NDCG@10 | **0,997** |
  | Bağımsız küme | Zor çiftlerde kappa | **0,797** (iki kademe hata yok) |

---

## 1. Problem ve kısıtlar

Bir öğrenci profili ile bir proje ilanını karşılaştırıp şunları üretmemiz gerekiyordu:

- 0–100 arası bir uyum puanı
- bir etiket
- gerekçe

Aynı hesap iki yerde kullanılır: öğrenciye ilanları sıralarken ve akademisyene başvuranları sıralarken.

Yöntemi belirleyen kısıtlar:

| Kısıt | Sonucu |
|---|---|
| **Soğuk başlangıç**: tıklama ya da başvuru geçmişi yok | Geçmişten öğrenen modeller (işbirlikçi filtreleme, derin kişi–iş uyumu, LambdaMART) kullanılamaz |
| **Türkçe** | ESCO'da Türkçe yok; Türkçeyi iyi bilen bir gömme modeli gerekiyor |
| **Açıklanabilirlik ve adalet** | Puan parçalarına ayrılabilmeli. AB Yapay Zekâ Yasası işe alımda aday sıralayan sistemleri yüksek riskli sayıyor |
| **KVKK** | Aday verisi yurt dışına ancak açık rızayla gidebilir. Rıza vermeyen öğrencinin farklı algoritmayla puanlanması adil olmaz |

Ayrıntı: literatür taraması v6, Bölüm 1 ve 3.11 (`Downloads\Asisteer_Eslestirme_Literatur_Taramasi_v6.docx`).

---

## 2. Literatür taraması nasıl yapıldı

- **Belge.** `Downloads\Asisteer_Eslestirme_Literatur_Taramasi_v6.docx`, 16.12.2026. Önceki sürümler v1–v5 aynı klasörde duruyor. Kaynakçada 70 kaynak var; bu belgedeki köşeli parantezli numaralar onun numaralarıdır.
- **Aranan yerler.** ACL Anthology, arXiv, ACM DL, Springer, Elsevier ve resmî kaynaklar (ESCO, O\*NET, AB Yapay Zekâ Yasası).
- **Arama terimleri.** "person-job fit", "job recommendation", "e-recruitment recommender", "skill extraction", "sentence embeddings", "explainable recommendation", "reciprocal recommender", "student project allocation".
- **Sıra.** Önce sistematik derlemeler okundu [3, 4, 5, 9], sonra onların öne çıkardığı temel çalışmalar, en son 2023–2026 arası LLM çalışmaları.
- **Sektör.** Ayrıca sektörün yayımladığı belgeler incelendi: LinkedIn, Indeed, CareerBuilder, Talent.com, Textkernel, Eightfold, Handshake ve SEEK (Bölüm 4).
- **Kuramsal çerçeve.** Kişi–çevre uyumu [1, 2]. Uyumun iki boyutu var:
  - talep–yetenek: işin istediği beceri kişide var mı
  - ihtiyaç–olanak: işin koşulları kişiye uyuyor mu

  F1–F4 puan grupları bu iki boyuttan çıktı.

---

## 3. Literatürden ve sektörden ne aldık

"Kim karar verdi" sütunu: **L** = literatürden, **S** = sektörden, **B** = bizim kararımız (başlangıç değeri), **Ö** = ölçerek seçildi, **K** = Berkay'ın kararı.

| Fikir | Dayanak | Bizdeki karşılığı | Kim karar verdi | Kod |
|---|---|---|---|---|
| Kural + içerik tabanlı hibrit öneri | Burke [6]; derlemeler [3–5] | Genel yapı | L | `FitEngine.cs` |
| Uyumun iki boyutu | Edwards [1]; Kristof-Brown vd. [2] | F1, F3 talep–yetenek; F2, F4 ihtiyaç–olanak | L | `FitEngine.cs` |
| Gereksinim düzeyinde eşleştirme | PJFNN [28], APJFNN [29] | İlanın her becerisi ayrı satır (✓ ~ ✗) | L | `FitEngine.MatchRequirement` |
| Gerekli / Tercih edilen ayrımı | LinkedIn [55], Indeed [56], ESCO [62], O\*NET [63] | Gereksinimler iki düzeyde | L+S | `ListingRequirement.Importance` |
| Gerekli 2 : Tercih 1 ağırlığı | Kaynaklar iki düzey öngörür, oran vermez | 2 : 1 | B | `FitWeights.RequiredWeight` |
| Kesin (sözcüksel) eşleştirme | Robertson ve Zaragoza [12] | Normalleştirilmiş ad + eş anlam sözlüğü | L | `SkillMatch.cs` |
| Beceri ağı + Wu–Palmer | ESCO [24], Wu–Palmer [27], LinkedIn Skills Graph [54], Textkernel [59] | Türkçe beceri ağacı, Wu–Palmer benzerliği | L+S | `SkillOntology.cs`, `Data/Katalog/SkillTree.cs` |
| Ağı "makine önerir, insan onaylar" yöntemiyle genişletmek | Textkernel [59] | Claude alt ajanı önerdi, otomatik eleme, son kararı biz verdik | S | `tools/BeceriAgiOneri/` |
| Anlamsal eşleştirme (SBERT) | Reimers ve Gurevych [14, 15], LinkedIn [52], Talent.com [58] | Yerel `turkish-e5-large` | L+S | `OnnxEmbeddingProvider.cs` |
| Sözcüksel ve yoğun yöntemler birbirini tamamlar | Luan vd. [23] | Üç eşleştiricinin en iyisi alınır (max) | L | `MatchRequirement` |
| Açık beceri, metinden çıkarılandan üstün | LinkedIn açık/örtük ayrımı [55] | Anlamsal eşleşme en çok 0,7 | S | `FitWeights.SemanticCap` |
| Ağırlıklı toplamsal birleştirme | Burke [6], Rudin [42], Eightfold [60] | Puan = ağırlıklı toplam | L+S | `FitEngine.Evaluate` |
| Gerekli olanı karşılamayan aday elenmez, geriye düşer | Indeed "olmazsa olmaz" [56] | Ceza C | S fikir; biçimi ve değeri B→Ö→K (Bölüm 7.1) | `FitWeights.PenaltyByRatio` |
| Sayısal ölçütler için doyan oran (fazlası daha iyi değil) | Lit. Bölüm 3.6 | min(1, öğrenci/ilan) | L | `FitEngine.Conditions` |
| Gerekçe, puanı üreten hesaptan gelmeli (sadakat) | Jacovi ve Goldberg [41]; Rudin [42] | Açıklama sabit Türkçe kalıplarla aynı hesaptan; LLM yazmaz | L | `FitReport.cs`, `FitEngine.StrengthsOf` |
| Kısa açıklama, "y becerinin x'i sende" | Schellingerhout vd. [39]; LinkedIn [55] | Öğrenciye özet satırı | L+S | `FitEngine.SummaryLine` |
| Karşı-olgusal öneri ("şunu ekleseydin…") | Wachter vd. [43] | "Profilini güçlendir" kartı, eksik beceri önerisi | L | `SkillGaps.cs` |
| 0–3 kademeli etiket + NDCG | Järvelin ve Kekäläinen [50] | Değerlendirme ölçütü | L | `tools/EslestirmeDegerlendirme/Metrics.cs` |
| Yapay zekâ ile alaka etiketleme | Thomas vd. [51] | Gemini/Claude yargıcı | L | `tools/EslestirmeDegerlendirme/YzYargic.cs` |
| Kullanım olaylarıyla yinelemeli iyileştirme | Indeed [56], SEEK [65], Handshake [64] | `MatchEvents`: gösterildi, açıldı, kaydedildi, başvurdu, kabul, 👍/👎 | S | `MatchService.cs`, `MatchMetrics.cs` |
| İki yönlü kullanım | Karşılıklı öneri [44] | Aynı motor öğrenciye ilan, akademisyene aday sıralar | L | `ApplicantOrder.cs` |

### Seçmediklerimiz ve nedenleri (v6, Tablo 5)

| Seçilmeyen | Neden |
|---|---|
| LLM ile sıralama ya da puanlama [34] | Konum ve popülerlik yanlılığı [34, 35]. Gerekçe ile sıra tutarsız olur [41]. Her çağrıda farklı sonuç çıkar. **Eski sistemdeki Gemini sıralaması bu yüzden silindi.** |
| Derin kişi–iş uyumu modelleri [28, 29] | Yüz binlerce geçmiş başvuru ister. Yalnızca fikirleri alındı. |
| Alana ince ayarlı modeller (conSultantBERT, CareerBERT) [19, 21] | Binlerce etiketli çift gerekir. Gelecek çalışma. |
| Çapraz kodlayıcı ile yeniden sıralama [22] | Yavaş ve açıklaması zor. |
| İki aşamalı getirme [52, 57] | Milyonlarca ilan için gerekli; bizde bütün ilanlar doğrudan puanlanabiliyor. |
| LambdaMART [33] | Etiketli etkileşim verisi gerekir. Gelecek çalışma. |
| Gemini Embedding API [17] | Veri dışarı çıkar, rıza ister; rızasız aday farklı algoritmayla puanlanırdı. Yalnızca karşılaştırma için ölçüldü (Bölüm 5.3). |

---

## 4. Algoritma (son hâli, motor 2.4.1)

Kod: [`Asisteer/Services/Eslestirme/FitEngine.cs`](Asisteer/Services/Eslestirme/FitEngine.cs). Sayılar: [`FitWeights.cs`](Asisteer/Services/Eslestirme/FitWeights.cs).

### 4.1 Kesin koşullar (başvuru)

İlanın düzey, bölüm, çalışma şekli, konum ve son tarih koşullarından biri sağlanmıyorsa öğrenci başvuramaz ve ilan öneride görünmez (`FitEngine.Block`). Boş bırakılan alan "herkese açık" demektir.

Konum kuralları:

- İlanda en çok 3 şehir ve isteğe bağlı ilçe olabilir.
- Öğrencinin şehri, ilanın şehirlerinden herhangi birine gidip gelinebilir uzaklıktaysa koşul sağlanır.
- Hibritte yakın şehir yeter; yerinde çalışmada günlük gidip gelme sınırı uygulanır.
- Öğrenci taşınmaya açıksa konum koşulu aranmaz.

### 4.2 Gereksinim düzeyinde eşleştirme

İlanın her gereksinimi r için:

**m(r) = max(kesin, ontoloji, anlamsal)**

| Eşleştirici | Ne yapar | Değer | Sınırlar ve dayanağı |
|---|---|---|---|
| **Kesin** | Normalleştirilmiş ad ya da eş anlam ("ML" = "Makine öğrenmesi"). Gereksinim adı proje, deneyim, tez ve sertifika metinlerinde bütün sözcük olarak da aranır. 2.4'ten beri eş anlamlarıyla da aranır ("finite element analysis" → Sonlu elemanlar analizi). | 1 | 3 harften kısa adlar metinde aranmaz ("R"). |
| **Ontoloji** (Wu–Palmer) | WP(a,b) = 2·derinlik(ortak üst) / (derinlik(a)+derinlik(b)) [27] | WP | τ_onto = 0,75 altı 0 sayılır (B, Bölüm 7.3). Yalnızca daha genel beceri varsa (Derin öğrenme → istenen PyTorch) en çok 0,6 (`BroaderCap`, K 16.12). Kardeş araç varsa (React → istenen Angular) en çok 0,45 (`SiblingCap`, Ö+K 18.12). Ters yön sınırsız: Keras → istenen Derin öğrenme tam. |
| **Anlamsal** | Gereksinim ile kanıt cümleleri (deneyim, proje, tez, sertifika) arasındaki en yüksek kosinüs | 0,7 · kırp((cos − τ_alt)/(τ_üst − τ_alt)) | En çok 0,7: açık beceri üstün kalmalı [55]. Eşikler modele özgü: turkish-e5 için 0,33 / 0,45 (Ö, Bölüm 5.2). 3 harften kısa adlara uygulanmaz ("R" ~ "RAG" hatası). |

**Gösterim:**

| m(r) | İşaret | Anlamı |
|---|---|---|
| ≥ 0,85 | ✓ | tam |
| 0,5 – 0,85 | ~ | kısmen |
| < 0,5 | ✗ | eksik; Gerekli ise cezaya girer |

### 4.3 Puan

**Puan = S · 100 · (0,50·C·F1 + 0,20·F2 + 0,15·F3 + 0,15·F4) / Σw**

| Parça | Hesap | Kod |
|---|---|---|
| F1 Gereksinim | Σ w·m(r) / Σ w (Gerekli 2, Tercih 1) | `Evaluate` |
| F2 Proje konusu | İlan başlık+açıklama ↔ hedef, tanıtım, tez, proje, deneyim. En yüksek kosinüs 0,35–0,55 arasında ölçeklenir. | `Evaluate` |
| F3 Deneyim ve eğitim | Ortalaması alınır: düzey (1 / bir alt 0,5 / 0); bölüm listedeyse 1, değilse alan ve tezin konuya yakınlığı; istenen ay varsa ilgili deneyim süresi | `Background` |
| F4 Konum | Uzaktan ya da aynı şehir 1; değilse exp(−km/λ), λ hibritte 150 km, yerinde 90 km | `Conditions` |
| **C** Ceza | karşılanan Gerekli / tüm Gerekli. **Yalnızca F1'i çarpar.** | `penalty` |
| **S** Saat | min(1, öğrenci saati / ilan saati)^0,75. **Bütün puanı çarpar.** | `hoursFactor` |
| Tavan | Hiçbir Gerekli karşılanmıyorsa puan ≤ 34,99 (öneriye girmez) | `UseBandCaps` |

Model yüklenemezse anlamsal katman ve F2 kapanır, ağırlıklar kalanlara göre yeniden ölçeklenir.

**Etiketler:**

| Puan | Etiket |
|---|---|
| ≥ 75 | Çok uyumlu |
| ≥ 55 | Uyumlu |
| ≥ 35 | Kısmen uyumlu |
| < 35 | Düşük uyum (öneri listesinde gösterilmez) |

Dosya: `FitScale.cs`.

### 4.4 Örnek hesap (uydurma)

Literatür v6'daki örneğin son formülle yeniden hesabı:

- **İlan.** Gerekli: Python, Veri analizi, Derin öğrenme. Tercih edilen: Docker, İngilizce.
- **Öğrenci.** Python, Veri analizi, Keras, İngilizce. Docker yok.

| Gereksinim | w | Eşleştirici | m |
|---|---|---|---|
| Python | 2 | Kesin | 1 |
| Veri analizi | 2 | Kesin | 1 |
| Derin öğrenme | 2 | Ontoloji (Keras, daha özel) | 0,89 |
| Docker | 1 | — | 0 |
| İngilizce | 1 | Kesin | 1 |

- **Hesap.** F1 = 6,78 / 8 = 0,848. F2 = 0,75, F3 = 0,60, F4 = 0,80 ve C = 1 olsun.
- **Puan** = 100·(0,424 + 0,15 + 0,09 + 0,12) = **78,4 → Çok uyumlu.**

Aynı örnekte iki değişiklik:

- **Saat yetmezse.** Öğrenci 10 saat ayırabiliyor, ilan 15 saat istiyor: S = (10/15)^0,75 = 0,738. Puan **57,8 → Uyumlu.**
- **Keras olmasaydı (Derin öğrenme eksik).** F1 = 0,625, C = 2/3. Puan **56,8 → Uyumlu.** Aynı durum eski sürümlerde şöyle çıkardı:
  - 2.2'de 59,4
  - 2.1'de 40,4 → Kısmen uyumlu (Bölüm 7.1)

### 4.5 Açıklama: kim neyi görür

| Kişi | Ne görür |
|---|---|
| **Öğrenci** | Puanı görmez. Etiketi, "Gerekli 3 becerinin 2'si sende" özetini, en güçlü iki gerekçeyi, ✓ ~ ✗ satırlarını kanıtlarıyla ("“X” projende kullanmışsın"), eksikleri ve "Profilini güçlendir" önerisini görür [39, 43, 55]. |
| **Akademisyen** | Puanı ve dökümü görür: "Gereksinim 18/50 · Proje konusu 17/20 · Deneyim 10/15 · Konum 13/15, ceza ×0.67, haftalık saat yetmediği için ×0,74". Metinler üçüncü şahısla yazılır (`FitWording.cs`). |
| **Gemini'nin "uyum yazısı"** | Eşleştirme değildir. Motorun tablosunu dayanak olarak alır, tekrar etmez, yalnızca tamamlar. Puan üretmez. |

Kodlar: `FitReport.cs`, `Views/MentorListings/Review.cshtml`.

**19.12 değişikliği (motor 2.4.2, Berkay'ın kararı).** Tez metni artık F3'te sayılmıyor; yalnızca F2'de ilgi alanı olarak karşılaştırılıyor (çift sayım kaldırıldı). F3'ün gösterilen adı "Deneyim" yerine "Düzey ve bölüm" oldu, çünkü çoğu ilanda ay istenmediği için puan düzey ve bölümden geliyor. Testler 374/374. Bu belgedeki ölçümler 2.4.1 ile alındı; 2.4.2 yeniden ölçülmedi.

**18.12 düzeltmesi.** "Düşük uyum: …" satırı (`NotRecommendedReason`) yalnızca 35 altı bantta (`FitScale.None`) üretilir. Önceden "Kısmen uyumlu" (`FitScale.Weak`) kartlarda da çıkıyor ve etiketle çelişiyordu (`FitEngine.cs:192`). Testler 374/374. Motor sürümü değişmedi (2.4.1), yalnızca gösterim metni etkilendi.

---

## 5. Anlamsal model ve beceri ağı

### 5.1 Model seçimi

- **Seçilen.** `ytu-ce-cosmos/turkish-e5-large` (MIT lisanslı). Bildirisi: Izdas vd. (2025), "Turkish-e5: E5 Model Enhanced for Turkish with Multi-Positive Contrastive Learning", SIU 2025, doi:10.1109/SIU66497.2025.11112375. Taban model multilingual-e5-large-instruct. (Önceki "TR-MTEB'de 26 model içinde 66,0 ile ikinci" bilgisi 18.12'de doğrulanamadı: TR-MTEB'de 26 veri kümesi var; tezden çıkarıldı.)
- **Karşılaştırma modeli.** `multilingual-e5-large-instruct` [16].
- **Nasıl çalışıyor.** ONNX biçiminde, sunucuda yerel. Model dosyaları depoda değil, depo kökündeki `modeller/turkish-e5/` klasöründe. Çevirme aracı: `tools/ModelHazirla/`.
- Karar: Berkay, 16.12.

### 5.2 Kalibrasyon (eşikler neden modele özgü)

5.544 gereksinim–kanıt çiftinde ölçüldü:

| Model | Ortanca kosinüs | %95 dilimi | İlgili çiftler | İlgisiz çiftler |
|---|---|---|---|---|
| e5-instruct | 0,786 | 0,819 | 0,79–0,87 | 0,70–0,81 (**örtüşüyor**) |
| turkish-e5 | 0,235 | 0,355 | 0,38–0,51 | 0,19–0,31 (**ayrışıyor**) |

- **Sonuç.** Eşikler model başına seçildi ve modelin klasöründeki `asisteer_model.json`'da tutuluyor. turkish-e5 için anlamsal 0,33 / 0,45, konu 0,35 / 0,55.
- **Kanıt dosyaları.** `tools/EslestirmeDegerlendirme/sonuc/kalibre_turkishe5large.md`, `kalibre_multilinguale5largeinstruct.md`.
- **Hız.** Bir ilanın ilk hesabı tek iş parçacığında 8–9 sn sürüyordu; çok iş parçacığıyla 0,3–1,4 sn. Önbellekteyse milisaniye düzeyinde. Kaynak: `ESLESTIRME_ILERLEME.md`, 16.12 akşam. Son ölçüm (18.12, `tools/EslestirmeDegerlendirme/sonuc/hiz_olcumu.md`): model yükleme 7,0–7,7 sn; 400 çift önbellek boşken 34,9–35,2 sn (çift başına ~88 ms).
  - Eski sunumdaki "2.004 ilanda 333 ms" eski modele ait. v2 için **ölçülmedi.**

### 5.3 Google gömmesiyle karşılaştırma (yalnızca test)

`gemini-embedding-2` aynı yüzdelik kuralıyla kalibre edildi ve aynı kümelerde ölçüldü (motor 2.2 dönemi):

| Küme | Google NDCG@10 | turkish-e5 NDCG@10 |
|---|---|---|
| Yakın küme | 0,967 | 0,973 |
| Ana küme | 0,985 | 0,990 |

- **Sonuç.** Yerel model bulut modelinden geride değil. Karar kuralı ölçümden önce sabitlenmişti: daha iyi çıksa bile sitede yerel model kullanılacaktı.
- **Dosyalar.** `sonuc/google_claude_yakin_degerlendirme.md`, `google_c4_degerlendirme.md`, önbellek `google_gomme_onbellek.jsonl`.

### 5.4 Beceri ağı

- **Yapı.** Alan → beceri grubu → (ara kavram) → beceri. Çok ebeveyn desteklenir. Diller birbirine ağaç üzerinden eşleşmez.
- **Kod.** `Data/Katalog/SkillTree.cs`, `SkillCatalog.cs`, `Catalog.cs`, `Services/Eslestirme/SkillMatch.cs` (eş anlamlar).
- **Sürüm 2 genişletmesi** (18.12):
  - Bir Claude alt ajanı katalog ve motor kodunu okuyarak öneri hazırladı. Test kümesini görmedi.
  - `dogrula.py` otomatik eledi: döngü, katalog dışı uç, eş anlam çakışması.
  - Ayrıntı kararlarını biz verdik: Kaya mekaniği → Geoteknik bağı reddedildi, "ulaşım planlama" eş anlamı reddedildi, Fotogrametri → Uzaktan algılama bağı eklendi.
  - **Eklenenler:** 24 bölüm, 10 grup, 189 beceri, 184 alt-üst bağı, 288 eş anlam. Göç: `BolumKataloguGenisletme`.
  - **Bugünkü toplam:** 105 bölüm, 870 beceri, 308 alt-üst bağı, 23 ara kavram, 20 alan.
  - **Dosyalar:** `tools/BeceriAgiOneri/oneri.json`, `dogrula.py`, `uygula.py`, `beceri_agi_onay.xlsx`.
- **Etkisi.**
  - Eski kümelerde 2.574 çiftin yalnızca 22'sinde puan değişti, en çok 0,5 puan. Yani gerileme yok.
  - Kazancı bu kümeyle ölçülemedi: 737 gereksinimin yalnızca 17'si yeni beceri.
  - Dosya: `sonuc/agac2_*`.

---

## 6. Nasıl ölçtük

### 6.1 Test kümeleri

Hepsi `tools/EslestirmeDegerlendirme/` altında:

| Küme | Klasör | Boyut | Ne için |
|---|---|---|---|
| Ana küme | `veri/` | 20 profil × 20 ilan = 400 çift | İlk ölçüm. Etiketlerin 370/400'ü 0 çıktı, yani çok kolay; ayar için bilgi taşımıyor. |
| Yakın çift kümesi | `veri_yakin/` | 267 çift (223 mühendislik, 44 kontrol) | Ayar ve hata analizi. Üreteç: `yakin_ciftler.py`. |
| Bağımsız küme | `veri_bagimsiz/` | 16 profil × 32 ilan = 512 çift | Son, tek seferlik doğrulama. **Ayar için kullanılmadı.** |
| Genişletilmiş pilot | `veri_genis/` | 40×40 | Bütçe nedeniyle etiketlenmedi. |

**Yakın çift kümesi nasıl kuruldu?**

- 13 profilin temel ilanından 11 kontrollü kopya üretildi:
  - aynısı
  - yakın beceri
  - +1 ya da +2 eksik Gerekli
  - eksik Tercih edilen
  - başka konu
  - başka konu + eksik beceri
  - +5 ya da +14 saat
  - uzak şehir
  - öğrencinin becerileri Tercih edilen olarak
- Hangi kopyada ne değiştiği `veri_yakin/degisiklikler.csv`'de yazıyor. Yargıca bu bilgi gösterilmedi.

**Ayar ve rapor bölmesi.** Tek numaralı profiller (P01, P03…) ayar, çift numaralılar rapor içindir. Bölme ölçümden önce sabitlendi. Raporlanan sayılar rapor profillerinden gelir.

### 6.2 Etiketler: neden yapay zekâ yargıcı

- **Plan.** İlk plan, 2–3 kişinin 0–3 ölçeğinde kör etiketlemesiydi (literatür v6, Bölüm 9).
- **Gemini pilotu** (17.12, ana küme):
  - Carbon 2 tekrar yaptı ve 400 çiftin 398'ine aynı puanı verdi.
  - Carbon ile 3.1 Pro 398/400 aynı (kappa 0,994).
  - Bütçe nedeniyle durduruldu.
  - Dosyalar: `sonuc/c4_*`, `modeller_degerlendirme.md`.
- **Claude yargıcı** (yakın ve bağımsız kümeler):
  - Opus alt ajanı ek ücret istemiyor.
  - Kör çalıştı: yalnızca yönerge ve profil/ilan metnini gördü. Girdiler depo dışına kopyalandı ki proje notlarını görmesin.
  - Ana kümenin 80 çiftinde Carbon ile kappa 0,955, 3.1 Pro ile 0,976.
- **Karar** (Berkay, 18.12): Tam insan etiketlemesi yerine Berkay yalnızca motor ile yargıcın **ayrıştığı** çiftleri inceliyor. 267 çiftin 84'ü ayrıştı. Uyuşan 183 çift incelenmedi.
- **Dayanak.** LLM ile alaka etiketleme [51].
- **Dürüst ifade.** Etiketler insan değil yapay zekâ yargıcından geliyor. Bu, yargıcın doğruluğunu ölçmez; motorun **sistematik** hatalarını gösterir.

### 6.3 Ölçütler

Kod: `tools/EslestirmeDegerlendirme/Metrics.cs`.

| Ölçüt | Ne ölçer | Kaynak |
|---|---|---|
| **NDCG@5 / @10** | Her öğrenci için sıralama kalitesi | Järvelin ve Kekäläinen [50] |
| **Spearman** | Puan ile etiket arasındaki sıra korelasyonu | |
| **Karesel ağırlıklı kappa (QWK)** | Motorun etiketi ile yargıcın etiketi ne kadar uyuşuyor (0–3) | Cohen 1968. **Kaynakçada yok, eklenmeli.** |
| **Tam isabet** | Aynı etikette buluşma yüzdesi | |
| **%95 güven aralığı** | Profiller üzerinden bootstrap, 5.000 tekrar | Efron ve Tibshirani 1993. **Kaynakçada yok, eklenmeli.** |
| **Ablasyon** | Bir parça kapatıldığında ne değişiyor | Literatür v6, Bölüm 9 |

### 6.4 Araç ve komutlar

- **Araç.** `tools/EslestirmeDegerlendirme/` (`Program.cs` başında hepsi yazılı).
- **Komutlar.** `puanla`, `degerlendir`, `esik`, `ayarla`, `kalibre`, `ceza`, `saat`, `yz-etiketle`, `yz-metin`.
- **Seçenekler.** Başka küme için `--veri`, çıktı adı için `--onek`.

---

## 7. Motor nasıl gelişti: her değişiklik, nedeni ve kanıtı

| Sürüm | Tarih | Değişiklik | Neden | Kanıt |
|---|---|---|---|---|
| İlk sürüm | 16.12 | Yeni motor; ceza = 0,6^(eksik Gerekli), **bütün puana** | Literatür v6 Tablo 8 başlangıç değeri | `ESLESTIRME_ILERLEME.md` |
| — | 16.12 | τ_onto 0,5 → 0,75 | 0,5'te Python ~ SQL gibi ilgisiz kardeşler eşleşiyordu | Aynı dosya |
| 2.1 | 16.12 | Genel beceri → özel gereksinim en çok 0,6 | "Derin öğrenme" bilmek "PyTorch" bildiğini kanıtlamaz (K) | `FitWeights.BroaderCap` |
| 2.2 | 17.12 | Ceza yalnızca F1'e, 0,6 → 0,75 | 4 gerekliden 3'ü olan Sera ilanı 40 puanla "Az uyumlu" çıkıyordu (K) | `TEZ_ICIN_NOTLAR.md` §1 |
| 2.3 | 17.12 | Saat çarpanı S (bütün puana) | Yargıç +14 saatlik ilanlara ortalama 0,85/3 verirken motor 82,5 veriyordu (K) | `sonuc/v23_*` |
| 2.4 | 18.12 | Kardeş sınırı, oranlı ceza, "hiç gerekli yok" tavanı, metinde eş anlam, saat üssü 0,75, F4 yalnızca konum | Yargıçla ayrışma kalıpları A–D ve Berkay'ın itirazı (aşağıda) | `sonuc/v24_*` |
| 2.4.1 | 18.12 | Tireli beceri adları parçalanır ("react.js - frontend" → React) | Gerçek CV denemesinde görüldü | Ana kümede 400 çiftin hiçbiri değişmedi |

Her sürüm değişince kayıtlı eşleşmeler arka planda yeniden hesaplanır. Sürüm, `{motor}.{ağaç}s` biçiminde `MatchService.CurrentVersion`'da tutulur.

### 7.1 Ceza nasıl son hâline geldi (adım adım)

1. **Fikir** (Indeed [56]): Olmazsa olmaz koşulu karşılamayan aday elenmez, **geri plana alınır**. Çarpan biçimi, değeri ve bütün puana uygulanması kaynaktan gelmiyor; literatür v6'da proje ekibinin başlangıç değeri olarak yazıldı (Tablo 8: 0,6).
2. **2.1'deki sorun.** Ceza bütün puanı çarpıyordu. Gerekli becerilerinden biri eksik olan öğrencinin konu, deneyim ve konum puanı da siliniyordu. Sera ilanı (4 gerekliden 3'ü var) 40 puanla "Az uyumlu" çıktı.
3. **2.2** (Berkay'ın kararı, 17.12). Ceza yalnızca gereksinim puanına, 0,75 ile. Sera ilanı "Uyumlu" oldu.
4. **2.4, ilk deneme.** Yargıçla ayrışmada **B kalıbı** bulundu: 2 gerekli eksikken motor "Uyumlu" diyordu, yargıç daha düşük. "2+ eksikse en çok Kısmen uyumlu" tavanı eklendi.
5. **Berkay'ın itirazı.** "7 gerekliden 5'i tutan Kısmen olmasın." Tavan gerekli **sayısına** bakmıyor: 7'den 2 eksik ile 3'ten 2 eksik aynı sayılıyor.
6. **Ölçüm** (`sonuc/v24_claude_yakin_ceza.md`, rapor profilleri):

   | Seçenek | kappa | Tam isabet |
   |---|---|---|
   | Tavan + sayıya göre 0,75 | 0,930 | %80 |
   | Oran β=1 | 0,916 | %78 |
   | Doğrusal α=0,9 | 0,900 | %76 |

7. **Karar** (Berkay, 18.12). Oran β=1, yani **C = karşılanan Gerekli oranı** (3'ten 2'si → 0,67; 7'den 5'i → 0,71). Tavan kaldırıldı.
   - Tavan verimizde biraz daha iyiydi, ama verideki ilanlar 3–5 gerekli istediği için fark ortaya çıkmıyor. Oranlı ceza **tasarım gereği** seçildi.
   - Dürüstlük notu: bu karşılaştırmanın ilk sürümü modele özgü eşikleri kullanmıyordu ve yanlış sayılar verdi. Düzeltilip yeniden ölçüldü; yukarıdakiler düzeltilmiş hâli.
8. **Bağımsız doğrulama bu kararı destekledi.** B10–Z22 (7 gerekliden 5'i var): motor 77, Çok uyumlu; yargıç 3. Eski tavan bunu 54,99'a (Kısmen) indirirdi.

### 7.2 Saat nasıl son hâline geldi

1. **2.2.** Saat yalnızca F4'ün yarısıydı (en çok 7,5 puan). Yargıç +14 saatlik ilanlara ortalama 0,85/3 verirken motor 82,5 veriyordu.
2. **2.3.** Bütün puana çarpan eklendi: S = min(1, öğrenci/ilan). Yakın kümede:

   | Ölçü | Önce | Sonra |
   |---|---|---|
   | NDCG@10 | 0,973 | 0,992 |
   | kappa | 0,80 | 0,88 |
   | Tam isabet | %64 | %72 |

   Dosyalar: `sonuc/claude_yakin_esik.md`, `v23_claude_yakin_esik.md`.
3. **2.4.** Saat hem F4'te hem çarpanda sayılıyordu (çift sayım). Kaldırıldı, F4 yalnızca konum oldu. Üs ayar profillerinde seçildi (`sonuc/v24_claude_yakin_saat.md`):

   | Üs | 0 | 0,5 | **0,75** | 1 |
   |---|---|---|---|---|
   | kappa | 0,742 | 0,871 | **0,891** | 0,885 |

4. **Benzer platformlar** (web taraması, 18.12):
   - Handshake'te yarı zamanlı iş filtresi var.
   - Üniversitelerin araştırma asistanlığı veri tabanlarında haftalık saat ilan bilgisi olarak yazılıyor.
   - Bizimki daha yumuşak: eleme yapmıyor, orantılı düşürüyor. **Bu kaynakların bağlantıları teze girmeden doğrulanıp kaynakçaya eklenmeli.**

### 7.3 Yargıçla ayrışmadan çıkan diğer kurallar (2.4)

Motor 2.3 ile Claude yargıcı 267 çiftin 183'ünde aynı etiketi verdi. Ayrışanlar: motor 1 kademe yüksek 51, 2 kademe yüksek 3; yargıç 1 kademe yüksek 29, 2 kademe yüksek 1.

| Kalıp | Örnek | Kural | Kanıt |
|---|---|---|---|
| **A** Kardeş araç tam sayılıyordu | React ↔ Angular, Stata ↔ SAS | `SiblingCap` 0,45 (0,6 ve 0,45 denendi; 0,6 hiçbir etiketi değiştirmedi) | `v24_*_degerlendirme.md`, "− kardeş sınırı" satırı |
| **B** Eksik gerekliler | Bölüm 7.1 | Oranlı ceza | `v24_*_ceza.md` |
| **C** Hiçbir gerekli beceri yokken "Kısmen uyumlu" | Konu, deneyim ve konum puanı tek başına öneriye sokuyordu | Puan ≤ 34,99 | Kalan tek tavan |
| **D** Projede yazan beceri görülmüyordu | "machine learning" yazan proje ↔ "Makine öğrenmesi" | Metinde eş anlamlarıyla arama | "transformers" → Hugging Face eş anlamı **test verisi görülerek** eklendi; tezde belirtilmeli |
| **E** Yargıç ilgiye daha çok ağırlık veriyor | — | **Değiştirilmedi** | — |

Örnek çiftler (2.3 → 2.4): P02/Y923 85 → 71 (Uyumlu); P05/Y344 62 → Kısmen; P03/Y925 53 → 73.

---

## 8. Sonuçlar

### 8.1 Yakın çift kümesi

Claude etiketleri, rapor profilleri, sınırlar 35/55/75:

| | 2.2 | 2.3 | **2.4 (son)** |
|---|---|---|---|
| NDCG@10 | 0,973 | 0,992 | 0,991 |
| Spearman | 0,78 | 0,85 | 0,90 |
| Etiket kappa | 0,800 | 0,883 | **0,923** |
| Tam isabet | %64 | %72 | **%80** |
| Yalnızca mühendislik, tam isabet | %65 | %74 | %80 |

Dosyalar (hepsi `sonuc/` altında):

| Sürüm | Dosyalar |
|---|---|
| 2.2 | `claude_yakin_degerlendirme.md`, `claude_yakin_esik.md` |
| 2.3 | `v23_claude_yakin_*.md` |
| 2.4 | `v24_claude_yakin_degerlendirme.md`, `v24_claude_yakin_esik.md`, `v24_claude_yakin_muh_esik.md` |

**2.4 karışıklık tablosu** (rapor profilleri; satır yargıç, sütun motor):

| yargıç \ motor | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 0 | 53 | 3 | 0 | 0 |
| 1 | 0 | 9 | 10 | 1 |
| 2 | 0 | 0 | 13 | 7 |
| 3 | 0 | 0 | 2 | 18 |

Etiketler başka sınırlarla da ayarlandı (34/57/73), ama rapor profillerinde daha kötü çıktı (0,897). **35/55/75 kaldı.**

### 8.2 Ablasyon (2.4, yakın küme, rapor NDCG@10 / Spearman)

Dosya: `sonuc/v24_claude_yakin_degerlendirme.md`.

| Yapılandırma | NDCG@10 | Spearman |
|---|---|---|
| Tam algoritma | 0,991 | 0,900 |
| − ontoloji | 0,990 | 0,875 |
| − anlamsal | 0,991 | 0,898 |
| − konu (F2) | 0,986 | 0,878 |
| − ceza | 0,994 | 0,866 |
| − kardeş sınırı | 0,986 | 0,864 |
| − oranlı ceza (sayıya göre 0,75) | **0,998** | 0,896 |
| Motor 2.3 | 0,986 | 0,870 |
| Yalnızca kesin eşleşme | 0,985 | 0,849 |
| Eşit ağırlık | 0,995 | 0,887 |

**Dürüst okuma:**

- NDCG bu kümede tavana yakın (0,985–0,998); parçalar arasındaki farklar güven aralıkları içinde. Ayrımı daha çok Spearman ve etiket uyumu gösteriyor.
- "− oranlı ceza" satırı NDCG'de biraz daha yüksek. Oranlı ceza veriden değil tasarım gereği seçildi (Bölüm 7.1).
- 2.2'de anlamsal katman en çok katkı veren parçaydı (kapatınca NDCG@5 0,921 → 0,901). 2.4'te metinde eş anlam araması eklendiği için anlamsal katmanın payı küçüldü.

### 8.3 Ana küme

Carbon etiketleri, 2 tekrar. Dosyalar: `sonuc/v24_c4_degerlendirme.md`, `v24_c4_esik.md`.

| Ölçü | Sonuç |
|---|---|
| NDCG@10 | 0,990 (2.3) → **0,997** (2.4) |
| Etiket kappa | 0,965 |
| Tam isabet | %97 |

Kolay küme: çiftlerin çoğu başka alandan ve etiketi 0.

### 8.4 Bağımsız doğrulama (tek seferlik)

- **Veri.**
  - 16 profil ve 32 ilan; bir Claude ajanı yazdı.
  - Yeni bölümlerden 8 profil var.
  - 7 ilanda 6–7 gerekli beceri var.
  - 8 profilde beceri yalnızca proje metninde geçiyor.
- **Etiketler.** Ayrı bir Claude ajanı etiketledi. Motoru ve kuralları görmedi. Motor 2.4 hiç ayar yapılmadan bir kez çalıştırıldı.
- **Dosyalar.** `veri_bagimsiz/`, `sonuc/claude_bagimsiz_etiketler.csv`, `claude_bagimsiz_ham.jsonl`, `veri_bagimsiz/motor24_puanlari.csv`, `sonuc/bagimsiz_degerlendirme.md`.

| | Çift | kappa | Tam isabet |
|---|---|---|---|
| Bütün çiftler (şişkin, çoğu "0") | 512 | 0,957 | %97 |
| **Zor çiftler** (motor ya da yargıç > 0) | 35 | **0,797** | %60 |

- **Başvuru koşulları.** Yargıcın 0 dediği 478 çiftin 477'sinde motor da ilanı önermiyor.
- **Ayrışmalar.** Hepsi tek kademe; iki kademe yok.
- **Sistematik fark: motor en iyi eşleşmelerde temkinli.** Yargıcın 3 dediği 18 çiftin 7'sine "Uyumlu" diyor. İki sebep var:
  1. Projeden çıkarılabilen ama yazılmamış kavramları kaçırıyor. "Batarya paketi ısıl modeli" projesinden Isı transferi anlaşılmıyor. "Kompozit braket" için anlamsal benzerlik 0,49, eşiğin hemen altında.
  2. 3 gerekliden 1 eksik olunca F1 ×0,67 çarpılıyor.
- **Kararlar.** Bu küme ayar için kullanılmadı ve kullanılmamalı. Temkinli hata bir öneri sisteminde daha zararsız; tezde gelecek çalışma olarak yazılır.
- **NDCG.** Bu kümede 1,000 çıktı (doygun), raporlanmamalı.

---

## 9. Gemini nerede ve hangi modelle

| İş | Gemini | Not |
|---|---|---|
| Puan, sıra, etiket, gerekçe | **Yok** | Sadakat ve tutarlılık [34, 41] |
| CV'den profil önerisi | Var, **rıza** ve **onayla** | İki çağrı: ana bilgiler, sonra proje/sertifika/dil. Çıktı denetimi: beceri belgede geçmeli, kişisel veri yok (`LlmOutputGuard.cs`). |
| İlan belgesinden form önerisi | Var, rızayla | |
| "Sana göre özet" ve akademisyene uyum yazısı | Var | Motorun tablosunu alır, puan üretmez |

**Model seçimi** (18.12, Berkay'ın kararı): `gemini-3.8-flash`. Aynı gerçek CV ile birer kez ölçüldü:

| Model | Öğrenci CV'si | Akademisyen CV'si | Kalite |
|---|---|---|---|
| Hydrogen | 55 sn | 52,6 sn | |
| 3.8 Flash | 32 sn | 20,8 sn | Yakın |

- **Sınırlılık.** Model başına tek okuma yapıldı.
- **Canlı site.** `gemini-3.5-flash-lite` kalıyor (17.12 kararı). v2 master'a birleşmeden önce Render ayarı konuşulacak.
- **Dosyalar.** `Services/YapayZeka/GeminiClient.cs`, `appsettings.json`.

**Gerçek CV denemesinden iki düzeltme:**

- **Tireli beceri adları** (motor 2.4.1). Hem motor tireli adı parçalarına ayırıyor, hem CV talimatı modelden becerileri "tek beceri, yaygın adıyla" yazmasını istiyor.
- **İngilizce unvan.** "Assistant Professor" → "Dr. Öğr. Üyesi". Yalnızca anlamı kesin olan unvanlar eşleniyor; "Lecturer" boş kalıyor.

---

## 10. Sunumda sorulabilecekler ve kısa cevaplar

- **"Neden yapay zekâ (LLM) ile eşleştirmiyorsunuz?"**
  - LLM sıralaması konum ve popülerlik yanlılığı gösterir [34, 35]; aynı girdiye farklı sonuç verebilir.
  - Gerekçesi puanı üreten hesap değildir [41].
  - Veri dışarı çıkar ve KVKK rızası gerekir [49].
  - Bizim motorumuz aynı girdiye her zaman aynı puanı ve gerekçeyi verir. Bunu `MatchEngineTests` doğruluyor: `Same_inputs_give_the_same_report`, `Explanation_points_add_up_to_the_score`.
- **"Ağırlıklar nereden?"**
  - Yöntem literatürden.
  - 0,50 / 0,20 / 0,15 / 0,15 başlangıç değeridir (v6, Tablo 8).
  - Ceza, saat üssü, kardeş sınırı ve etiket sınırları etiketli kümede ölçülerek seçildi (Bölüm 7).
  - Veri biriktiğinde LambdaMART ile öğrenilecek [33].
- **"Etiketleri kim verdi? İnsan değil mi?"**
  - Yapay zekâ yargıcı [51]. Gemini Carbon ile Pro arasında ve Claude ile Gemini arasında uyum çok yüksek (0,955–0,994).
  - İnsan katkısı: Berkay ayrışan çiftleri inceledi.
  - Bu bir sınırlılıktır ve öyle yazılıyor.
- **"Aynı veriyle hem ayarlayıp hem ölçmediniz mi?"**
  - Ayar ve rapor profilleri baştan ayrıldı.
  - Yine de kurallar ayrışan çiftlere bakılarak seçildi; kazanç iyimser olabilir.
  - Bu yüzden ayrı bir bağımsız kümede tek seferlik ölçüm yaptık: zor çiftlerde kappa 0,797, iki kademe hata yok.
- **"Ceza neden oran?"** 7 gerekliden 5'ini bilen öğrenci, 3'ten 1'ini bilenle aynı muameleyi görmemeli. Bağımsız kümede bunun örneği çıktı (B10–Z22).
- **"Saat neden bütün puanı çarpıyor?"** Saat bir benzerlik değil, yapabilirlik koşulu. İşin yarısını ayırabilen öğrenci işin yarısını yapabilir.
- **"Öğrenci neden puanı görmüyor?"** Kısa ve gerekçeli açıklama daha anlaşılır [39]. Sektörde de adaya ham puan yerine uyum düzeyi gösteriliyor [55].

---

## 11. Sınırlılıklar (tezde açıkça yazılmalı)

1. **Gerçek kullanıcı verisi yok.**
   - Test kümeleri uydurma.
   - Olay kaydı ve yönetici göstergeleri hazır (`/yonetim/eslestirme`), ama gerçek sayı yok; **sayı uydurulmamalı.**
2. **Etiketler tek bir yapay zekâ yargıcından.** İnsan doğrulaması yalnızca ayrışan çiftler için yapıldı.
3. **Yakın kümedeki değişiklikleri biz ürettik.** Saat ve eksik beceri kopyaları da buna dahil. İyileşmenin bir kısmı bu türden geliyor olabilir.
4. **2.4 kuralları aynı kümedeki ayrışmalara bakılarak çıktı.** Bağımsız küme bunu kısmen dengeliyor, ama orada da yalnızca 35 zor çift var.
5. **Bağımsız kümeyi üreten ajan proje notlarını gördü** (motor formülü otomatik bağlama yüklendi). Veriyi buna göre ayarlamadığını belirtti; yine de yazılmalı.
6. **Bir eş anlam test verisi görülerek eklendi:** "transformers" → Hugging Face.
7. **Beceri ağı genişletmesinin kazancı bu kümelerle ölçülemedi.**
8. **NDCG kolay kümelerde tavana yakın.** Ayrımı Spearman ve kappa gösteriyor.
9. **Motor projeden çıkarılabilen ama yazılmamış becerileri kaçırıyor.** Gelecek çalışma.
10. **v2 hızı yalnızca 400 çiftte ölçüldü** (`sonuc/hiz_olcumu.md`); binlerce ilanla ölçek ölçümü yok. "333 ms" eski modele ait.

---

## 12. Teze aktarırken düzeltilecekler

> **Durum (18.12):** Tez bu rapora göre güncellendi: `Downloads/Asisteer_Tez_Raporu_v2.docx`. SIU 2025 künyesi ve v2 hız ölçümü de 18.12'de eklendi; sunum/poster sayıları ve kod yorumları hâlâ bekliyor.

- **Literatür taraması v6'daki eski değerler.**
  - "Karşılanmayan her Gerekli gereksinim puanı 0,6 ile çarpar" cümleleri (Bölüm 7.1 ve 8.7, formül satırları) yerine son formül yazılmalı: C = karşılanan oran, yalnızca F1'e; S saat çarpanı.
  - Tablo 8'e son değerler girmeli: 0,75 saat üssü, 0,45 kardeş sınırı, 34,99 tavanı.
  - F4 "Koşullar (saat ve mesafe)" değil, **"Konum"** olmalı.
  - Etiket adları "Az uyumlu" değil **"Kısmen uyumlu"**.
- **Kaynakçaya eklenecekler.**
  - Cohen (1968), ağırlıklı kappa.
  - Efron ve Tibshirani (1993), bootstrap.
  - Saat konusundaki platform kaynakları (bağlantılar doğrulanmalı).
  - ~~turkish-e5-large'ın SIU 2025 künyesi~~ eklendi: Izdas vd. (2025).
- **Eski sunum ve poster sayıları.**
  - Test sayısı 355 → v2 dalında 374.
  - "333 ms" eski modele ait.
- **Kodda küçük, eski kalmış yorumlar** (davranışı etkilemiyor):
  - `FitEngine.cs` başındaki "F4 saat ve mesafe" yorumu.
  - `FitWeights.WConditions` yorumu.
  - `FitWeights.UseBandCaps` açıklamasında hâlâ "Uyumlu tavanı" anılıyor.
  - `SkillTree.Version` yorumunda tarih 17.12; genişletme 18.12'de yapıldı.
  - Test adları eski: `Each_missing_required_skill_multiplies_the_score_by_the_penalty` artık oranı, `Hours_below_the_listing_lower_the_conditions_score` artık S çarpanını sınıyor.

---

## 13. Dosya dizini

**Motor** (`Asisteer/Services/Eslestirme/`):

| Dosya | İçerik |
|---|---|
| `FitEngine.cs` | Hesap |
| `FitWeights.cs` | Bütün sayılar ve gerekçeleri |
| `FitReport.cs` | Rapor |
| `FitScale.cs` | Etiketler |
| `FitWording.cs` | Akademisyen metni |
| `SkillMatch.cs` | Ad normalleştirme ve eş anlamlar |
| `SkillOntology.cs` | Wu–Palmer |
| `OnnxEmbeddingProvider.cs`, `IEmbeddingProvider.cs` | Yerel model |
| `MatchService.cs` | Saklama, yeniden hesap, olaylar |
| `MatchMetrics.cs` | Yönetici göstergeleri |
| `SkillGaps.cs` | Profilini güçlendir |
| `CityDistance.cs` | Mesafe |
| `ApplicantOrder.cs` | Akademisyen sıralaması |

**Katalog** (`Asisteer/Data/Katalog/`): `SkillTree.cs` (ağ, sürüm 2), `SkillCatalog.cs`, `Catalog.cs`.

**Testler:** `Asisteer.Tests/MatchEngineTests.cs` (32 test). Bütün dal 374/374. Komut:

```powershell
dotnet test Asisteer.Tests --artifacts-path $env:TEMP\asisteer-artifacts
```

**Değerlendirme aracı** (`tools/EslestirmeDegerlendirme/`):

| Dosya | İçerik |
|---|---|
| `Program.cs` | Komutlar |
| `Metrics.cs` | NDCG, kappa, bootstrap |
| `TestSet.cs` | Küme okuma |
| `Labels.cs` | Etiket okuma |
| `YzYargic.cs` | Gemini yargıcı |
| `GoogleGomme.cs` | Google gömme karşılaştırması |
| `yakin_ciftler.py` | Yakın küme üreteci |
| `etiketleri_topla.py`, `etiketleme_excel.py` | Etiket tabloları |

**Veri ve sonuçlar:**

- Veri: `veri/`, `veri_yakin/`, `veri_bagimsiz/`, `veri_genis/`.
- Sonuçlar (`sonuc/` altında):

  | Konu | Dosyalar |
  |---|---|
  | Kalibrasyon | `kalibre_*.md` |
  | Model karşılaştırması | `modeller_degerlendirme.md`, `google_*` |
  | 2.2 | `claude_yakin_*` |
  | 2.3 | `v23_*` |
  | 2.4 | `v24_*` (`_degerlendirme`, `_esik`, `_ceza`, `_saat`) |
  | Ağaç sürüm 2 | `agac2_*` |
  | Bağımsız küme | `bagimsiz_*`, `claude_bagimsiz_*` |
  | Etiketler | `c4_etiketler.csv` (Gemini), `claude_yakin_etiketler.csv`, `claude_bagimsiz_etiketler.csv` (Claude) |

**Beceri ağı genişletmesi:** `tools/BeceriAgiOneri/` (`oneri.json`, `dogrula.py`, `uygula.py`, `beceri_agi_onay.xlsx`).

**Notlar:**

| Dosya | İçerik |
|---|---|
| `TEZ_ICIN_NOTLAR.md` | Tezde anlatılacaklar, tarih sırasıyla |
| `ESLESTIRME_ILERLEME.md` | Günlük |
| `ESLESTIRME_PLANI.md` | İlk plan |
| `README.md` | "Eşleştirme modeli" bölümü |

**Downloads klasöründe:**

- `Asisteer_Eslestirme_Literatur_Taramasi_v6.docx`: literatür ve yöntem, kaynakça [1]–[70].
- `Asisteer_Tez_Raporu.docx`: güncellenecek tez.
- `Asisteer_Final_Sunumu.pptx`, `Asisteer_Poster.pptx`.
