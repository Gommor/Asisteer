# Eşleştirme modülünü yeniden yazma planı (sürüm 2)

> Not (16.12): Bu, uygulamadan önceki plandır. Güncel değerler (τ_onto 0,75, genel beceri sınırı 0,6, model turkish-e5-large ve eşikleri, model klasörü) için `ESLESTIRME_ILERLEME.md` ve `CLAUDE.local.md`'ye bakın.

Dayanak: `Downloads\Asisteer_Eslestirme_Literatur_Taramasi_v5.docx`. Bölüm 4 sektör, Bölüm 6 seçtiklerimiz, Bölüm 7 algoritma (7.3: kaynaktan gelenler / bizim değerlerimiz), Bölüm 8 ayrıntılar, Bölüm 9 değerlendirme.
Durum: **taslak, "build" bekliyor.** Kodda henüz hiçbir şey değişmedi.

Sürüm 1'den farklar:
- Eşleştirmede Gemini **yok**: ne sıralama, ne gömme, ne gereksinim çıkarımı.
- Anlamsal eşleştirme sunucuda yerel SBERT ile yapılır (ONNX).
- Önem derecesi üç düzey yerine iki düzey: **Gerekli / Tercih edilen**. Dayanağı LinkedIn, Indeed, ESCO ve O*NET (belge Bölüm 6.1).
- Profil verisine projeler, sertifikalar ve dil düzeyi eklenir.
- Kullanım olayları kaydedilir ve yinelemeli ayar döngüsü kurulur.
- Testler baştan yazılır; 355 sayısı korunmaz.

## Hedef

Puan, sıra, etiket ve gerekçe **tek bir hesaptan** gelir. Öğrenciye ham puan değil, gerekçe gösterilir (LinkedIn'deki gibi). Akademisyen puanı ve dağılımını görür.

**Öğrenci:**
- **Önerilen ilanlar:** Yalnızca başvurulabilir ilanlar, en uygundan en az uyguna. Kartta etiket ve "Gerekli 3 becerinin 3'ü sende (biri kısmen), tercih edilen 2 becerinin 1'i sende". Altta "önerilmeyenler" bölümü yok.
- **İlan sayfası, "Bu ilan sana neden uyuyor?":**
  - en güçlü iki gerekçe (puana en çok katkı yapan),
  - gereksinimler ✓ ~ ✗ ve kanıtı ("profilinde yazılı", "deneyiminde geçiyor", "Keras bir derin öğrenme kütüphanesidir"),
  - uyum başlıkları sayısız: Beceriler / Konu / Deneyim ve eğitim / Koşullar → Güçlü, Orta, Zayıf,
  - zayıf yanlar ve eksikler, puan kazancı yazmadan ("Docker eklemek bu ilan için uyumunu artırır"),
  - koşullar (mesafe, saat).
- **Tüm ilanlar sayfası:** Her ilan görünür. Uymayanda tek satır: "Başvuramazsın: …" (kesin koşul, son tarih) ya da "Düşük uyum: Gerekli 4 becerinin 1'i sende; Python ve SQL eksik."

**Akademisyen:**
- Başvuranlar listesi: etiket, puan, "Gerekli 3/3, Tercih edilen 1/2".
- Aday ayrıntısı: ✓ ~ ✗ tablosu ve kanıtı, puanın dört gruba dağılımı.
- Karşılaştırma: adaylar yan yana, aynı gereksinim satırlarıyla.

**Kesin koşullar:** akademisyenin seçtiği düzey, bölüm, çalışma şekli, şehir ve son tarih. Boş bırakılan alan herkese açık demektir.

**Birden çok şehir ve ilçe:** Yerinde ve hibrit ilanda akademisyen konum seçerken bir ya da birden çok şehir ekleyebilir (ör. İstanbul + Kocaeli); isterse her şehre bir ilçe de ekler (ör. İstanbul / Sarıyer). Öğrenci ilan kartında ve sayfasında "İstanbul (Sarıyer), Kocaeli" biçiminde görür. Öğrencinin şehri bunlardan herhangi birine günlük gidip gelinebilecek mesafedeyse koşul sağlanır; taşınmaya açıksa geçer. Mesafe puanı en yakın şehre göre hesaplanır; ilçe ilk aşamada yalnızca gösterilir (ilçe koordinatları ileride eklenebilir).

**Geliştirme dalı:** Çalışma `eslestirme-v2` dalında yapılır. Render yalnızca `master`'ı yayınladığı için bu dal push edilse bile canlı site değişmez.

## Puan formülü (başlangıç değerleri, A6'da ayarlanır)

```
m(r)   = max(kesin, ontoloji, anlamsal ≤ 0,7)
WP(a,b)= 2·derinlik(LCS) / (derinlik(a) + derinlik(b))   (Wu–Palmer; kök = 1)
ontoloji(r) = WP  (WP ≥ τ_onto = 0,5 ise), aksi hâlde 0
F1     = Σ w_r·m(r) / Σ w_r          (Gerekli 2, Tercih edilen 1)
F2     = konu/ilgi uyumu (SBERT: ilan konusu ↔ ilgi alanı, tez, proje başlıkları)
F3     = düzey, ilgili deneyim süresi, ilgili eğitim
F4     = saat ve mesafe
C      = 0,6 ^ (m < 0,5 olan Gerekli gereksinim sayısı)
Puan   = 100 · C · (0,50·F1 + 0,20·F2 + 0,15·F3 + 0,15·F4)
```

## Veri akışı değişiklikleri

| Veri | Değişiklik |
|---|---|
| Projeler | **Yeni**: `ProjectEntry` (başlık, kısa açıklama, beceriler, bağlantı, yıl). Profil düzenleme formu ve CV okuma |
| Sertifikalar | **Yeni**: `CertificationEntry` (ad, kurum, yıl, bağlı beceri) |
| Diller | Beceri adından ayrılır: dil + düzey (A1–C2, anadil) |
| Beceri kaynağı | Raporda "profilinde yazılı" (açık) ile "deneyim/proje metninde geçiyor" (kanıtlı) ayrımı |
| Hedef/tanıtım | Yalnızca F2'de kullanılır, beceri kanıtı sayılmaz |
| CV okuma (Gemini ve yerel) | İstemdeki "projeleri ve sertifikaları yazma" kuralı kalkar; projeler ve sertifikalar ayrı listeler olarak çıkarılır. Akış aynı kalır: öneri → kullanıcı onayı. Rızasız yolda `CvExtractor` aynı alanları kuralla doldurmaya çalışır |
| İlan konumları | `Listing.City` → `Listing.LocationsJson` (jsonb: `[{ City, District? }]`). Göçte mevcut şehir ilk konum olur. Sihirbazın 2. adımında şehir ekle/çıkar ve isteğe bağlı ilçe; kartta "İstanbul (Sarıyer), Kocaeli". İlçe listesi için `Data/Katalog`'a il–ilçe kataloğu eklenir |
| İlan becerileri | `Listing.RequirementsJson`: beceri + Gerekli/Tercih edilen + isteğe bağlı asgari düzey/süre. Sihirbazda her beceri varsayılan "Gerekli" gelir, tek tıkla "Tercih edilen" yapılır. Mevcut ilanlar göçte "Gerekli" olur |

## Gemini kuralı

**Gemini öneri yapar, insan onaylar, eşleştirme yalnızca onaylanmış veriyi kullanır.** Gemini kapalıysa formlar elle doldurulur; eşleştirme etkilenmez.

| Kullanım | Durum |
|---|---|
| Beceri ağına ilişki/kavram önerisi (`tools/` altında çevrim dışı betik; kişisel veri yok; Berkay onaylar) | Kullanılır |
| CV'den profil önerisi (projeler, sertifikalar dahil) | Kullanılır, rıza + onay |
| İlan belgesinden form ve Gerekli/Tercih edilen önerisi | Kullanılır, rıza + onay |
| İlan metni yardımı, ilan özeti | Kullanılır |
| Değerlendirme kümesi için uydurma profil taslakları | Kullanılır (geliştirme); etiketleri insanlar verir |
| Puan, sıra, etiket, gerekçe, eleme | **Kullanılmaz** |

**Model seçimi (ücretli katman):** Model adı görev başına ayardan okunur (`Gemini:Models:Form`, `Gemini:Models:Offline`; appsettings'te, anahtar değil). Sitedeki form önerileri (CV, ilan belgesi) → **Gemini 4 Hydrogen** (hızlı, ucuz; yedek: Gemini 3.8 Flash). Çevrim dışı işler (beceri ağı önerisi, yapay zekâ yargıcı) → **Gemini 4 Carbon** (en güçlü akıl yürütme). Test profilleri ve ilanları Claude yazar, Gemini gerekmez. Sitede önizleme (preview) modeli kullanılmaz; model kodları AI Studio'dan kopyalanır. Yargıç çalıştırılmadan önce birkaç çiftle token sayısı ölçülüp maliyet hesaplanır (gerekirse Batch ile yarı fiyat).
- **Gemini Embedding karşılaştırması (karar verildi):** A1'de yalnızca uydurma test kümesiyle ölçülür. Karşılaştırma iki düzeyde: (1) yalnızca anlamsal katman, (2) algoritmanın tamamı (SBERT yerine Gemini Embedding takılı). Sitede yerel SBERT ile başlanır.
- **Karar kuralı (ölçümden önce sabitlendi):** Algoritmanın tamamında NDCG@10 farkı bootstrap güven aralığında anlamlı değilse ya da 0,03'ten küçükse → yerel SBERT kalır. Büyük ve anlamlı olsa bile **yerel SBERT kalır** ve fark raporlanır (karar verildi). Damıtma gelecek çalışma.

## Mimari (`Services/Eslestirme/` altında)

| Dosya | Görev |
|---|---|
| `Requirement.cs` | İlan gereksinimi: metin, katalog anahtarı, `Gerekli`/`TercihEdilen`, asgari düzey/süre |
| `Evidence.cs` | Aday kanıt birimi: metin + kaynak (beceri listesi, deneyim #i, proje #i, tez, sertifika) |
| `SkillOntology.cs` | Türkçe beceri ağacı: üst kavram (ağaç) ve eş anlam, isteğe bağlı ESCO URI; düğüm derinlikleri ve LCS hesabı |
| `ExactMatcher.cs` | Mevcut `SkillMatch` sarmalanır |
| `OntologyMatcher.cs` | Wu–Palmer benzerliği + eşik τ_onto |
| `SemanticMatcher.cs` | Gereksinim ↔ kanıt kosinüs benzerliği, eşikli ölçek, en iyi kanıtı döndürür |
| `IEmbeddingProvider.cs` + `OnnxEmbeddingProvider.cs` | Yerel SBERT: `Microsoft.ML.OnnxRuntime` + `Microsoft.ML.Tokenizers` (BertTokenizer), mean pooling, L2 normalleştirme. Tekil (singleton), tembel yükleme |
| `NumericFeatures.cs` | Saat, deneyim, düzey, mesafe (`CityDistance` korunur; ilanın şehirlerinden en yakınına göre) |
| `FitEngine.cs` | Ön koşullar → gereksinim eşleştirme → F1–F4 → ceza → puan; `FitReport` üretir. Saf fonksiyon |
| `FitReport.cs` | Puan, etiket, özet satırı, katkılar, gereksinim satırları, öneriler |
| `FitWeights.cs` | Tüm ağırlık, eşik ve kısmi değerler tek yerde, `EngineVersion` ile |
| `MatchEventLog.cs` | Gösterim (sıra), tıklama, kaydetme, başvuru, kabul olayları + motor sürümü |

`MatchService` ince bir orkestratöre dönüşür. Şunlar kalkar: `FitScale`, `FitPenalty`, `Explain`, `FitSentence`, `Order`, `GeminiClient.RankAsync` ve sıralama için rıza/kısıtlama kodu.

## Veritabanı göçü

- `Listing.RequirementsJson` (jsonb). `Skills` arama ve kart için bir süre daha kalır.
- `Listing.LocationsJson` (jsonb); `City` buraya taşınıp kaldırılır. Şehir filtresi ve arama buna göre güncellenir.
- `StudentProfile.ProjectsJson`, `CertificationsJson`, `LanguagesJson` (jsonb).
- `TextEmbedding`: `(ContentHash, Model) → real[]`. Metin saklanmaz. Hesap silinince adayın vektörleri de silinir (`AccountDataService`).
- `MatchResult`: `Score` kalır; yeni alanlar `Band`, `ReportJson`, `EngineVersion`. Sürüm değişince arka planda yeniden hesaplanır.
- `MatchEvent` tablosu (kişisel veri içermez: öğrenci kimliği, ilan kimliği, olay, sıra, sürüm, zaman).

## Aşamalar

**A0 Değerlendirme altyapısı (önce bu).**
- `tools/EslestirmeDegerlendirme` konsol projesi.
- Etiketli küme: **20 uydurma profil × 20 uydurma ilan = 400 çift**. Profil ve ilanları Claude sıfırdan yazar (mevcut demo ilanlar kullanılmaz); farklı alanlar, düzeyler, şehirler ve zor durumlar (beceriyi yazmamış ama deneyimde anlatmış, yakın bölüm, komşu şehir vb.) kapsanır.
- Küme, motor yazılmadan **önce** hazırlanır; böylece algoritmaya göre veri yazılmamış olur.
- Etiketleme: Excel dosyası; **3 kişi** (Berkay + 2 arkadaş) her çifti bağımsız olarak 0–3 etiketler (kişi başı yaklaşık 3–4 saat, oturumlara bölünebilir). Doğru cevap = üç kişinin ortalaması. Etiketleyiciler arası uyum (Krippendorff alfa / ağırlıklı kappa) raporlanır.
- İnsanlar **tam sayı** verir: 0 = uygun değil (başvurmasını önermem), 1 = zayıf (bazı şeyler tutuyor, önemli eksikler var), 2 = uygun (gerekli şeylerin çoğu var), 3 = çok uygun (tam bu öğrenci için). Üç kişinin ortalaması ondalıklı doğru cevabı verir (ör. 2,33).
- **Yapay zekâ yargıcı (ek, 17.12 kararıyla değişti):** Aynı yönergeyle bir dil modeli her çifte 0–3 puan verir (pilot: Gemini 4 Carbon, Claude Opus alt ajanı). Önce **küçük bir insan kümesiyle doğrulanır**: 2–3 kişi yakın çift kümesinden seçilen 68 çifti (`veri_yakin/insan_ciftler.csv`) etiketler, yargıcın insanlarla uyumu (karesel ağırlıklı kappa) ölçülür. Uyum yeterliyse (ör. ≥ 0,8) büyük kümede yargıç etiketleri ayar ve değerlendirme için kullanılır ve tezde bu doğrulamayla birlikte raporlanır; yeterli değilse yalnızca karşılaştırma için kalır (kullanıcı kararı 17.12).
- Profillerin yarısı ayar, yarısı raporlama için.
- NDCG@5/10, Spearman, ablasyon raporu (yalnızca yeni algoritma ve parçaları; eski algoritma ölçülmez).
- Gözle kontrol için siteye farklı alanlardan çok sayıda demo ilan eklenir.

**A1 Model denemesi (bellek ölçümü).**
- Aday modeller: `trmteb/turkish-embedding-model`, `emrecan/bert-base-turkish-cased-mean-nli-stsb-tr` (ikisi de WordPiece), `paraphrase-multilingual-MiniLM-L12-v2`, `multilingual-e5-small`.
- ONNX'e çevirme ve int8 nicemleme (çevrim dışı, Python ile bir kez).
- Ölçülecekler: A0 kümesinde NDCG@10; 512 MB sınırlı Docker kapsayıcısında bellek ve bir metnin gömme süresi.
- Model dosyası Docker imajına girer; repoya girmez (build sırasında indirilir).

**A2 Ontoloji.**
- `tools/BeceriAgiOneri`: Gemini'ye katalogdaki beceri adlarını verip eş anlam, üst kavram ve ilişkili beceri önerisi alan betik. Çıktı bir öneri dosyasıdır.
- Otomatik eleme (döngü, katalogda olmayan kavram), ardından Berkay'ın onayı.
- Onaylananlar `SkillOntology` dosyasına girer, sürüm artırılır.

**A3 Motor.** Eşleştiriciler, `NumericFeatures`, `FitEngine`, `FitReport`. Sadakat kontrolü: katkıların toplamı puana eşit.

**A4 Veri modeli ve formlar.** Göç; profil formuna projeler, sertifikalar, diller; ilan sihirbazında gereksinim listesi (Gerekli/Tercih edilen); CV okuma istemi ve `CvExtractor` güncellemesi.

**A5 Entegrasyon ve arayüz.**
- `RecomputeForStudentAsync` / `RecomputeForListingAsync` motoru kullanır; gömme arka plan işinde yapılır.
- Sayfalar: öğrenci ana sayfası (önerilenler), tüm ilanlar ("Başvuramazsın" / "Düşük uyum" satırı), ilan detayı ("Bu ilan sana neden uyuyor?"), `_ListingCard`, `_ListingBody`, `Manage`, `Compare`, `Review`, `ApplicantOrder`.
- `MatchEvent` kaydı.

**A6 Ayar ve ölçüm.** Eşik ve ağırlıklar ayar bölümünde ayarlanır, test bölümünde raporlanır. Ad/cinsiyet değiştirme testi. Bulgular yalnızca ölçülen değerlerle yazılır.

**A7 Testler ve belgeler.**
- Eski eşleştirme testleri (`Explain`, `Order`, `RankAsync`) silinir; motor, eşleştiriciler, sadakat, ceza, göç ve gömme sağlayıcısı için yeni testler yazılır.
- `CLAUDE.local.md`'deki "Eşleştirme" ve "Testler" bölümleri yenilenir.
- Tez raporu, poster ve sunum yalnızca sen istersen, yeni dosya adıyla güncellenir.

## Senin karar vermen gerekenler

- **K1 Bellek sığmazsa:** A1'de model 512 MB'a sığmazsa seçenekler: (a) gömmeyi ayrı küçük bir hizmette çalıştırmak, (b) daha büyük Render planı, (c) rızalı adaylar için gömme API'si. Ölçümden sonra konuşuruz.
- **K2 Varsayılan önem:** Yeni ilanda beceriler varsayılan "Gerekli" gelsin mi? (Önerilen: evet.)
- **K3 (karar verildi, 17.12 güncellendi):** 20 × 20 küme + mühendislik ağırlıklı yakın çift kümesi (`veri_yakin/`); yapay zekâ yargıcı, küçük bir insan kümesiyle doğrulanırsa ayar için kullanılır.
- **K6 (karar verildi):** Gemini Embedding daha iyi çıksa da SBERT kalır, fark raporlanır. Damıtma (Gemini Embedding öğretmen, yerel SBERT öğrenci) sonraya, gelecek çalışma.
- **Kaynak/karar ayrımı:** `FitWeights.cs`'teki her sabitin yanına belgedeki Tablo 8 satırı yorum olarak yazılır (başlangıç değeri, gerekçe, ayar aralığı).
- **K5 Gemini katmanı:** CV gibi kişisel veriler işlendiği için ücretli katman önerilir (ücretsiz katmanda girdiler Google ürünlerini geliştirmek için kullanılabiliyor). Model adlarını AI Studio'dan birlikte kontrol edelim.
- **K4 Model dosyası:** Docker build sırasında Hugging Face'ten indirme uygun mu, yoksa modeli başka bir yerde mi tutalım?
