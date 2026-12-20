# Eşleştirme v2 — ilerleme günlüğü

Plan: `ESLESTIRME_PLANI.md`. Dal: `eslestirme-v2` (master'a dokunulmaz; push kullanıcıda).
Kullanım limiti biterse yeni oturum bu dosyadan devam eder.

Kurallar (kullanıcıyla anlaşılan):
- Testler bitince ya da bir karar gerekince kullanıcıya sor.
- Commit/push kullanıcıda; Claude commit komutunu önerir.
- Gemini eşleştirmede yok; Gemini anahtarı/secrets okunmaz, yazdırılmaz.

## Durum

| # | Adım | Durum |
|---|---|---|
| 1 | Dal + ilerleme dosyası | bitti |
| 2 | Test kümesi (20 profil, 20 ilan, etiket Excel) | bitti |
| 3 | Değerlendirme aracı (NDCG, Spearman, bootstrap) | bitti (etiket bekliyor) |
| 4 | Beceri ağacı + Wu–Palmer | bitti |
| 5 | Motor (eşleştiriciler, birleştirme, rapor) | bitti |
| 6 | Yerel SBERT (ONNX) | bitti: turkish-e5-large varsayılan, eşikler kalibre, açılışta ısınır, çok iş parçacığı |
| 7 | Veri modeli, göç, formlar | bitti (ilan sihirbazı; profil proje/sertifika/dil; Gemini ve yerel CV okuma) |
| 8 | Arayüz | bitti (öneriler, ilan sayfası "neden uyuyor", tüm ilanlar satırı, akademisyen sayfaları, MatchEvent) |
| 9 | Testler | 374/374 geçti (eski 11 eşleştirme testi silindi, `MatchEngineTests` 30 test) |
| 10 | Etiketleme sonrası ölçüm ve ayar (kullanıcı etiketleri gerekli) | bekliyor |

## Notlar

- Test kümesi: `tools/EslestirmeDegerlendirme/veri/{profiller,ilanlar}.json` (Claude yazdı, motordan önce).
  Etiket Excel'i: `Downloads/Asisteer_Eslestirme_Etiketleme.xlsx` (üretici: `etiketleme_excel.py`; openpyxl scratchpad/pylib'de).
- Değerlendirme aracı: `tools/EslestirmeDegerlendirme` → `dotnet run -- puanla|degerlendir|ayarla [--model dir] [--etiketler csv]`.
  Ayar profilleri tek numaralı (P01, P03…), rapor profilleri çift numaralı. Etiket CSV: profil,ilan,e1,e2,e3[,yz].
- Motor: `Services/Eslestirme/{FitEngine,FitReport,FitWeights,FitInputs,SkillOntology,IEmbeddingProvider,OnnxEmbeddingProvider}.cs`,
  ağaç `Data/Katalog/SkillTree.cs`. Model yoksa anlamsal katman ve F2 kapalı çalışır.
- Karar (Claude): τ_onto başlangıcı 0,5 → 0,75 (kardeş beceriler 0,67–0,75 alıyordu). Belge v6'da Tablo 8 güncellenmeli.
- Karar (Claude): `Listing.City` kaldırılmadı; ilk konumla eşitlenen "ana şehir" olarak kalıyor (arama/filtre uyumu).
- Karar (Claude): `TextEmbedding` tablosu yapılmadı; vektörler süreç içi önbellekte (veri saklamamak daha az risk).
- Göç: `20261216161836_EslestirmeV2` (yeni sütunlar, MatchEvents, eski ilan verisinin taşınması, MatchResults silinir → yeniden hesap).
- Paketler: Microsoft.ML.OnnxRuntime 1.32.0, Microsoft.ML.Tokenizers 3.0.0.
- Entegrasyon: `MatchService` (saklanan rapor, `RecomputeStaleAsync` arka plan işinde), `EmbeddingHost` singleton
  (`Matching:ModelPath`, varsayılan `models/sbert`), `_FitRequirements.cshtml`, `ApplicantFit.From(FitReport)`.
  Şehir araması `LocationsJson` içinde de arar. `GeminiClient.RankAsync` ve testleri henüz duruyor (kullanılmıyor).
- Değerlendirme (modelsiz, τ_onto 0,75): grup kardeşleri (Python~SQL) artık eşleşmiyor; ağaçtaki kardeşler
  (Keras~PyTorch, Spring Boot~ASP.NET Core, R~Stata, Bilgisayarla görü~NLP) 0,75 ile "kısmen". Etiketlerle `ayarla` karar verir.
- Açık: profil formu, CV okuma istemi, model indirme izni, CLAUDE.local.md "Eşleştirme/Testler" bölümü (kullanıcıya sorarak), commit.

## Model (karar 16.12, kullanıcı onayladı; Render/bellek kısıtı yok)
- Ana aday `ytu-ce-cosmos/turkish-e5-large` (MIT, TR-MTEB 66,0; SIU 2025). Karşılaştırma/yedek `intfloat/multilingual-e5-large-instruct` (MIT).
  İkisi de XLM-R SentencePiece + mean pooling → `OnnxEmbeddingProvider` ile çalışır (Tokenizer sentencepiece, SpmOffset 1).
  Sorgu öneki: `Instruct: Given a Turkish search query, retrieve relevant passages written in Turkish that best answer the query\nQuery: `; pasaj öneki yok.
- İndirme betiği: scratchpad `indir.sh` (günlük `indir.log`, sonunda BITTI). Yerler:
  `Asisteer/models/e5-instruct/` (hazır ONNX), ham turkish-e5: scratchpad `indir/turkish-e5/`, paketler scratchpad `pylib2/`.
  `Asisteer/models/` .gitignore'a eklendi.
- 16.12 durum: iki model indi (e5-instruct ONNX + asisteer_model.json hazır; turkish-e5 ham safetensors scratchpad`ta). pip paketleri kuruluyor (ilk deneme --user çakışmasıyla düştü; PIP_USER=0, --isolated olmadan). Scratchpad silinmişse betiği yeniden çalıştır (curl -C - kaldığı yerden sürer).
- Sıradaki adımlar:
  1. turkish-e5'i ONNX'e çevir (optimum, feature-extraction) → `Asisteer/models/turkish-e5/`; tokenizer dosyalarını kopyala.
  2. Her klasöre `asisteer_model.json` yaz (Id, Tokenizer=sentencepiece, MaxTokens 256, QueryPrefix yukarıdaki, PassagePrefix "", SpmOffset 1).
  3. Kısa kontrol: TR–TR, EN–EN, TR–EN beceri/cümle çiftleri; iki modelin kosinüs dağılımı.
  4. `puanla --model` ile süre/bellek; SemanticLow/High, TopicLow/High eşiklerini modele göre kalibre et (e5 kosinüsleri dar aralıkta).
  5. `appsettings` `Matching:ModelPath` varsayılanı seçilen modele; Dockerfile/canlı ortam sonra.
- Testler: 370/370 (RankAsync, ValidateRank ve 4 testi silindi; ConsentAndRankingTests → ConsentTests).

## Canlı ortam (karar 16.12, kullanıcı)
- Azure öğrenci kredisi denendi: "not eligible" → Hetzner Cloud, 8 GB bellekli sunucu (x86 ya da ARM; ONNX Runtime ve .NET ikisinde de çalışır),
  model sıkıştırılmadan (tam). Docker Desktop gerekmez; sunucuda Docker Engine ya da doğrudan .NET servisi (kurulumda seçilecek).
- Domain dışarıdan (Namecheap `asisteer.org`, kilit açılınca): DNS A kaydı → Hetzner sunucusunun sabit genel IP'si; HTTPS Caddy + Let's Encrypt.
- Model sunucuya bir kez kopyalanır (`/opt/asisteer/models`), `Matching:ModelPath` ile gösterilir; repoya/imaja girmez.

## İlk model çalıştırması (16.12, e5-instruct, eşikler henüz SBERT'e göre)
- Yükleme 5,7 sn; 400 çift 72,7 sn (önbellek boşken, tek iş parçacığı). Çıktı: `sonuc/puanlar_e5instruct.csv`, `raporlar_e5instruct.md`.
- SORUN (beklenen): e5 kosinüsleri dar ve yüksek aralıkta → SemanticLow 0,45 / High 0,80 ile neredeyse her gereksinim
  tavana (0,7) çıkıyor (ör. Flutter ← "Yaz stajyeri"). Eşikler modele göre ayarlanmalı:
  öneri: `asisteer_model.json`'a isteğe bağlı SemanticLow/High, TopicLow/High alanları ekle, FitEngine bunları FitWeights'e uygulasın;
  değerleri ilgisiz/ilgili çiftlerin kosinüs dağılımından (ör. ilgisizlerin %95'lik dilimi = Low) seç. Sonra `puanla` yeniden.

## turkish-e5 çalıştırması (16.12)
- ONNX'e çevrildi: optimum 1.27 transformers 5 ile uyumsuz → scratchpad `betik/onnx_cevir.py` (torch.onnx.export, opset 17, dynamo=False),
  ağırlıklar `onnx` ile tek `model.onnx_data`'ya toplandı. `models/turkish-e5/asisteer_model.json` yazıldı (e5-instruct ile aynı ayar).
- Yükleme 5,1 sn; 400 çift 201 sn (e5-instruct 73 sn; yavaşlık dışa aktarımdan olabilir → ORT graf optimizasyonu/kaydedilmiş optimize model denenebilir).
- Kosinüs dağılımları ters yönde kaymış: e5-instruct'ta 352 gereksinim anlamsal tavana çıkıyor (eşik çok gevşek),
  turkish-e5'te yalnızca 4 anlamsal eşleşme, 351 "✗" (eşik çok sıkı; ör. "LLM" ← RAG/dil modeli projesi 0,03 aldı, kısmen olmalıydı).
  → İki model için ayrı eşik şart (yukarıdaki asisteer_model.json önerisi). Çıktılar `sonuc/*_e5instruct.*`, `sonuc/*_turkishe5.*`.

## Kalibrasyon ve eşikler (16.12 akşam)
- Kod: `ModelThresholds` (IEmbeddingProvider), `asisteer_model.json` SemanticLow/High, TopicLow/High; `FitWeights.ForModel`;
  FitEngine ağırlık verilmezse modelin eşiklerini kullanır. Araç: `kalibre` komutu (`sonuc/kalibre_<model>.md`), `ayarla` τ ızgarası modele göreli (±0,05/±0,10).
- Dağılım (gereksinim–kanıt, n=5544): e5-instruct %50 0,786 / %95 0,819 / en çok 0,893; turkish-e5 %50 0,235 / %95 0,355 / en çok 0,563.
- Örnek çiftler (TR, EN, TR–EN): turkish-e5'te ilgililer 0,38–0,51, ilgisizler 0,19–0,31 → AYRIŞIYOR (İngilizce ve karışık dahil).
  e5-instruct'ta ilgililer 0,79–0,87, ilgisizler 0,70–0,81 → ÖRTÜŞÜYOR (SQL~Keras cümlesi 0,805 > TR–EN ilgili 0,787).
- Seçilen eşikler: turkish-e5 Sem 0,33/0,45, Konu 0,35/0,55; e5-instruct Sem 0,82/0,87, Konu 0,81/0,87 (etiketlerle `ayarla` inceltilecek).
- turkish-e5 sonuçları: Datawrapper→Veri görselleştirme, spektrofotometre→UV-Vis, RAG projesi→LLM/NLP "kısmen" (P16, P19 zor durumları doğru).
  Kalan yanlış: PyTorch ← "Python ile kesit hesap aracı" (0,7). "R" ~ "RAG" hatası düzeltildi: 3 karakterden kısa beceri adına anlamsal eşleşme yok.
- Yavaşlık: modelden değil makine yükünden (aynı koşulda turkish-e5 80 sn, e5-instruct 225 sn; sonraki turda tersi). Tek iş parçacığı.
- Testler: 372/372 (+2: kısa ad kuralı, ForModel).
- KARAR (kullanıcı, 16.12): varsayılan model turkish-e5; EmbeddingHost varsayılanı güncellendi (`Matching:ModelPath=models/turkish-e5`).

## Profil formu ve CV okuma (16.12 gece)
- `_StudentExtras.cshtml` (Projeler, Sertifikalar, Diller; _CareerEditor'ün data-career betiğiyle) → Student/Profile ve Start (adım 3).
  Satır modelleri `ProjectRowVm/CertificationRowVm/LanguageRowVm`; okuyucular `CareerForm.ReadProjects/ReadCertifications/ReadLanguages`.
- CV okuma (Gemini): şema + istem projects/certifications/languages; `LlmOutputGuard.ValidateProjects/Certifications/Languages`
  (ad ve beceriler belgede geçmeli; dil adı Türkçe kapalı liste, belgede TR ya da EN adı geçmeli; düzey A1–C2/Anadil).
  Yerel (Gemini'siz) CvExtractor bu alanları henüz okumuyor.
- Testler 374/374 (+2 CV). Gemini ile gerçek CV denemesi yapılmadı (anahtarı kullanıcı user-secrets'a girerse yapılabilir).
- Azure kullanıcının hesabında çalıştı (16.12): canlı ortam Azure'da da olabilir; sonraki iş.
- Gerçek Gemini denemesi (16.12, uydurma CV, gemini-3.5-flash-lite): tek şemada 400 "too many states" → projeler/sertifikalar/diller
  ikinci çağrıya alındı (`ReadCvExtrasAsync`, `CvExtrasSchema`, `ValidateCvExtras`; başarısızsa ana sonuç döner). İki çağrı da geçti;
  projeler, sertifikalar (SQL becerisi bağlandı), diller (English B2 → İngilizce B2, Turkish native → Anadil) doğru. Eksik: 2. projede
  özette geçen LangChain/FastAPI beceri listesine alınmadı (istem iyileştirilebilir). Deneme programı scratchpad `cvdeneme/`.

## 16.12 akşam — eksiklerin tamamlanması ve tarayıcı denemesi
- Olaylar: kaydetme (`ListingsController.Save`), başvuru (`ApplicationService.ApplyAsync`), kabul (karar) artık `MatchEvents`'e yazılıyor.
- CV: proje becerileri için istem netleşti (açıklamada geçen araçlar da). Yerel okuyucu `CvExtractor.Extras.cs`: başlıklı
  Projeler/Sertifikalar/Diller bölümlerini okur (katalog dışı araçları bulamaz; beklenen).
- Etiket birleştirici `tools/EslestirmeDegerlendirme/etiketleri_topla.py` (3+ Excel → profil,ilan,e1..en[,yz]); sahte etiketle uçtan uca denendi.
  Çalıştırma: `PYTHONPATH=<scratchpad>/pylib PYTHONIOENCODING=utf-8 python etiketleri_topla.py cikti.csv e1.xlsx e2.xlsx e3.xlsx`.
- Tarayıcı denemesi (yerel `asisteer_v2deneme` veritabanı): ilan sihirbazı (Gerekli/Tercih, İstanbul (Maslak)+Kocaeli), Word CV
  yükleme → Gemini → proje/sertifika/dil kutuları, öğrenci paneli ve ilan sayfası açıklamaları, başvuru, akademisyen inceleme, kabul.
  Bulunan ve düzeltilenler:
  - İlan ayrıntısında konum yalnız ana şehri gösteriyordu → `LocationLabel`; uzaktan ilanda şehir gizli.
  - Önizleme/profilde proje, sertifika, dil görünmüyordu → `_StudentExtrasView.cshtml` (öğrenci önizleme, herkese açık profil).
  - Profil yayını ile arka plan işi aynı anda yazınca `PK_MatchResults` çakışması → hesap önce, yazma tek işlemde ve kilitle (`ReplaceAsync`).
  - ONNX tek iş parçacığıydı: ilk hesap ilan başına 8–9 sn → `Matching:Threads` (varsayılan çekirdek/2, en çok 8): 0,3–1,4 sn; önbellekle ~0 ms.
    Model açılışta arka planda yüklenir (`Program.cs`).
  - Akademisyen inceleme sayfasında açıklamalar öğrenciye hitaptı ("Sertifikan var") → `FitWording.ThirdPerson`.
- Açık sorular (kullanıcıya): genel beceri özel gereksinimi tam karşılıyor (Deep Learning → PyTorch ✓); "görüntü işleme" röntgen projesinden
  bulunmadı (anlamsal eşik, etiketle `ayarla`). Beceri etiketleri küçük harfe çevriliyor (master'dan gelen `ParseTags` davranışı).
- Testler 374/374. Commit yok.
- Literatür belgesi v6: `Downloads/Asisteer_Eslestirme_Literatur_Taramasi_v6.docx` (v5 korunur; üretici scratchpad `lit/build6.js`).
  Değişenler: Tablo 8 τ_onto 0,75 ve model eşikleri; 8.5 önbellek açıklaması; Tablo 10'a turkish-e5-large (seçildi) ve
  e5-large-instruct; Render kısıtının kalktığı, kalibrasyon ölçümleri ve hız paragrafları; kaynak [69] model kartı, [70] arXiv:2605.29992.
  Eksik: turkish-e5-large'ın SIU 2025 bildirisinin tam künyesi (yazar/başlık) bulunmadı; kullanıcı eklemeli.

## 16.12 gece — tarama sonrası düzeltmeler (kullanıcı onayladı)
- Genel beceri → özel gereksinim en çok "kısmen" (`FitWeights.BroaderCap` 0,6); motor sürümü 2.1. Deneme: PyTorch 0,83 kısmen (Keras kardeşinden).
- Model klasörü `Asisteer/models/` → depo kökü `modeller/` (Windows'ta `Models/` ile aynı klasördü; `.gitignore` yeni .cs dosyalarını gizliyordu,
  Docker bağlamına 4,4 GB giriyordu). Varsayılan `Matching:ModelPath=../modeller/turkish-e5`; Dockerfile `/modeller/turkish-e5`, compose bağlar.
  Yukarıdaki `/opt/asisteer/models` notu yerine bu geçerli. Çevirme betiği `tools/ModelHazirla/`.
- İnceleme sayfası beceri çipleri motor raporundan (`RequirementLine.Source`; ✓ tam, ~ kısmen).
- Ölü kod: `SkillCoverage`, `FitScale.Coverage/FromSkills/FromCoverage/Lower`, `MatchService.SkillsMatch` silindi.
- Gemini uyum yazısı motorun tablosunu alır ve yalnızca tamamlar (`SummarizeListingAsync(matchReport:)`, `MatchReportText`); Gizlilik metni güncellendi.
- README "Eşleştirme modeli" bölümü; literatür v6'ya genel beceri satırı (Tablo 8) eklendi.

## 17.12 — A/B/C önerileri (kullanıcı onayladı)
- A: telefonda `.page` taşması, içeriğe atla bağlantısı, menüde ad; listeler saklanan sonucu kullanır (`MatchService.StoredAsync`, `ReportOrStored`).
- /ilanlar: `sira=yeni|uyum|son-tarih`, `bolum` filtresi (kayıtlı aramada da `SavedSearch.DepartmentId`).
- Aday havuzu `?ilan=`: yalnızca o ilana başvurabilecekler, saklanan puana göre; `PoolFitLines` iki güçlü yan + eksik gerekli.
- `User.FitDigest/FitDigestSentAt`: haftalık "uygun yeni ilanlar" (BackgroundJobs `FitDigestAsync`, yalnızca Çok uyumlu, başvurulmamış).
- `SkillGaps` (Services/Eslestirme): yalnızca başvurulabilir ve Band ≤ Weak raporlar; Required 2 / Preferred 1 ağırlık; ilan < 4 ise tek ilan yeter, yoksa en az 2;
  eksikler önce. `/ogrenci/beceri-ekle` onay kutusu ister, sonra `RecomputeForStudentAsync`.
- `MatchEventKind` 5 Liked, 6 Disliked, 7 FeedbackCleared (son olay geçerli); `MatchEvent.Band` olay anındaki etiket (`NewEventAsync`).
- `MatchMetrics.Compute` + `/yonetim/eslestirme` (sürüm süzgeci `?tum=true`). Bütün etiketler (Uyumsuz dahil) satır; oranlar Türkçe (%33,3).
  Yerelde `Yonetim__Kullanicilar=v2_hoca` ile denendi: huni toplamı = gösterilen, dağılım toplamı = eşleşme. Etiketi olmayan eski olaylar huniye girmez.
- `ApplicationService.DeclineAcceptedAsync` + `ProjectNotStartedAsync`; `Application.RejectReason` (`RejectReasons` listesi), `DeclinedAt`, `RevealedAt`;
  `Listing.BlindReview` + `BlindReview` yardımcı sınıfı; CV erişimi (`StudentDataAccess.CanViewCvAsync`) isimsizken kapalı.
- Migration `EslestirmeGeriBildirimVeIsimsizInceleme` (yalnızca AddColumn). Testler 374/374. Yerelde (asisteer_v2deneme) denendi:
  kart, ekleme, 👍/👎 ve geri getirme, sıralamalar, bölüm filtresi, Katılmıyorum → yeniden başvuru → isimsiz → göster → kabul, ret gerekçesi, havuz, telefon.
- Bulunan eski hata: onay kutusu + gizli "false" sırası (Student/Index görünürlük, Saved haftalık özet, AccountPanel bildirim). Düzeltildi; master'da var.

- 17.12 (sonra): 👍/👎 öneri kartlarından ilan detayının altına taşındı ("Bu ilan sana uygun mu?"); basılı düğmeye tekrar basmak geri alır. Tarayıcıda denendi: 👎 → panoda gizli, detaydan geri alındı. Testler 374/374.
- 17.12: Motor 2.2 — eksik Gerekli cezası yalnızca F1'e, 0,6 → 0,75 (kullanıcı kararı). Sera ilanı Az uyumlu (40) → Uyumlu; Uyumsuz görünen 2 öneri Az uyumlu oldu. `MatchEngineTests` ceza testinin beklenen değeri 0,36 → 0,5625 (test eklenmedi/silinmedi). Kayıtlı eşleşmeler açılışta 2.2.1s ile yenilendi. Değerlendirme çıktıları yeniden üretilmeli.
- 17.12: "Sana göre özet" iki paragraf (proje / öğrenciyle ilişki); `StudentBrief.From` profilin projeleri, deneyimi, eğitimi, sertifika ve dilleriyle; öğrenci özetine `StudentMatchText` (puansız uyum açıklaması) gider. Gerçek Gemini ile Sera ve Web ilanlarında denendi.

## 17.12 gece: yakın çift kümesi, Claude yargıcı, saat çarpanı (motor 2.3)
- Gemini pilotu (Carbon 400 çift ×2, 3.1 Pro ×1) bütçe nedeniyle durduruldu; 20×20 kümede etiketlerin %92'si 0, ayar için bilgi yok.
- `veri_yakin/` (üreteç `yakin_ciftler.py`, çiftler `ciftler.csv`, değişiklikler `degisiklikler.csv`): 267 çift, mühendislik ağırlıklı. Claude Opus alt ajanı kör etiketledi (`sonuc/claude_yakin_*`).
- `yz-metin` (elle verilecek etiketleme metinleri), `--google-model` (gemini-embedding-2, yalnızca karşılaştırma, önbellekli), `ayarla` artık rapor profillerinde de sınıyor.
- Motor 2.3: saat çarpanı. Ayrıntılar ve sayılar TEZ_ICIN_NOTLAR.md.
- İnsan doğrulaması: `veri_yakin/insan_ciftler.csv` (68 çift), Excel `sonuc/insan_dogrulama_etiketleme.xlsx`.

### 18.12 gece
- Etiketler: "Az uyumlu" → "Kısmen uyumlu". 35 altı ilanlar öğrenci önerilerinde gösterilmiyor; ilan sayfasında "Düşük uyum" yazıyor.
- Beceri ağı sürüm 2 (`tools/BeceriAgiOneri`): 24 bölüm, 10 grup, 189 beceri, 184 bağ, 288 eş anlam.
  - Göç: `BolumKataloguGenisletme`.
  - Testler 374/374.
  - Ölçüm değişmedi; ayrıntı TEZ_ICIN_NOTLAR.
- Yargıç denetimi: Berkay motorla Claude'un ayrıştığı çiftlere bakacak.
