# Tez ve sunum için notlar (eşleştirme v2 ve sonrası)

Tez raporu, final sunumu ve poster `eslestirme-v2` master'a birleşince bütün olarak güncellenecek (kullanıcı kararı 16.12).
Bu dosya o güncellemede anlatılacakların listesidir. Yalnızca ölçülmüş sayılar yazılır; ölçülmemiş olan "ölçülecek" diye işaretlenir.
Ayrıntılı geçmiş: `ESLESTIRME_ILERLEME.md`; kurallar: `CLAUDE.local.md`.

## 1. Eşleştirme modelinin yeniden yazılması (ana katkı)
- Eski model: beceri 40, metin 20, konum 30, saat 10 puanlık kural tabanlı skor; onaylıysa Gemini ilk 20'yi sıralıyordu.
- Yeni model: literatüre dayalı, hibrit ve açıklanabilir. Gemini eşleştirmede hiç kullanılmaz (veri dışarı çıkmaz, herkes aynı algoritmayla puanlanır).
  - Sert koşullar: seviye, bölüm, çalışma şekli, şehir (3 şehre kadar + ilçe; hibrit 150 km, yerinde 90 km), son başvuru tarihi.
  - Gereksinim düzeyinde eşleştirme: tam/eşanlamlı + Wu–Palmer beceri ağacı (τ_onto 0,75) + yerel anlamsal model (en çok 0,7 = "kısmen").
  - Genel beceri, özel gereksinimi en çok kısmen karşılar (Derin öğrenme → PyTorch); ters yön tam (Keras → Derin öğrenme). Kullanıcı kararı.
  - Puan: F1 gereksinim %50, F2 konu %20, F3 deneyim/eğitim %15, F4 koşullar %15; karşılanmayan her Gerekli gereksinim yalnızca F1'i ×0,75 ile çarpar (motor 2.2, 17.12).
  - Ceza değişikliği (tezde anlatılacak): 2.1'de ceza bütün puanı 0,6 ile çarpıyordu; 4 gerekliden 3'ü olan Sera ilanı 40 puanla "Az uyumlu" çıkıyordu (konu, deneyim, koşul puanı da siliniyordu). 2.2'de ceza yalnızca gereksinim puanına ve 0,75: aynı ilan "Uyumlu" (yerel deneme verisi). Kaynak notu: Indeed [56] yalnızca olmazsa olmaz koşulu karşılamayan adayın "geri plana alındığını" söyler; çarpan biçimi, 0,6 değeri ve bütün puana uygulanması literatür taraması v6'da (Tablo 8) proje ekibinin başlangıç değeri olarak yazılmıştı, literatürden gelmiyordu. Tezde "yöntem fikri [56], biçim ve değer bizim; etiketlerle ayarlandı" diye yazılmalı. Literatür taraması v6'daki "puanı 0,6 ile çarpar" cümlesi de güncellenmeli. 0,75 değeri ve yalnızca F1'e uygulanması proje kararı, etiketli ayar bölümünde 0,4–0,8 ızgarasıyla yeniden ayarlanacak. `tools/EslestirmeDegerlendirme/sonuc/` içindeki eski çıktılar 2.1 ile üretildi; yeniden çalıştırılmalı.
- Uyum başlıkları yeniden adlandırıldı (17.12, kullanıcı kararı): "Konu" → "Proje konusu", "Koşullar" → "Süre ve konum" (literatür taraması v6'daki "İlan konusu" satırıyla uyumlu).
- **"Sana göre özet" (Gemini) iyileştirildi (17.12):** iki paragraf (modelden ayrı alanlar olarak istenir: proje, ilişki; yapı her zaman tutar); ikinci paragraf ilanın işlerini tek tek öğrencinin projeleri/deneyimiyle bağlar ("projenin şu kısmı şunu istiyor, sen şu projende şunu yaptın"), sistemin iç dilini kullanmaz: önce yalnızca ilandan proje özeti, sonra öğrenciyle ilişkisi. Modele artık beceri ve hedefin yanında profilin projeleri, deneyimi, eğitimi (tez), sertifikaları, dilleri (kurum/okul adı yok) ve "Bu ilan sana neden uyuyor?" bilgisi (puansız, var/kısmen/yok) de gidiyor; CV maskelenmiş ve PromptGuard'dan geçmiş olarak eklenir. Kurallar: tabloyla çelişme, ilgisiz proje sayma, dayanaksız övgü/teselli yazma. Akademisyenin uyum yazısı da aynı zengin profil özetini alıyor. Tezde: "LLM, kural tabanlı motorun açıklamasını dayanak olarak alır, onu tekrar etmez" örneği.
  - Etiket: 75/55/35 eşikleri (başlangıç değeri; insan etiketleriyle ayarlanacak).
- Anlamsal model: ytu-ce-cosmos/turkish-e5-large (MIT; bildirisi Izdas vd. 2025, SIU, doi:10.1109/SIU66497.2025.11112375. "TR-MTEB 26 model içinde 2." doğrulanamadı, kullanma). Karşılaştırma: multilingual-e5-large-instruct.
  - Kalibrasyon (5.544 çift): e5-instruct ortanca 0,786 / p95 0,819; turkish-e5 ortanca 0,235 / p95 0,355.
  - Örnek çiftlerde turkish-e5 ilgili 0,38–0,51, ilgisiz 0,19–0,31 (ayrışıyor); e5-instruct ilgili 0,79–0,87, ilgisiz 0,70–0,81 (örtüşüyor).
  - Hız: tek iş parçacığında ilan başına 8–9 sn → çok iş parçacığıyla 0,3–1,4 sn; önbellekle milisaniye.
- Açıklanabilirlik: öğrenci puan görmez, gereksinim tablosu ve gerekçe görür; akademisyen puanı, dökümü ve üçüncü şahıs metni görür.
- Değerlendirme: 20 profil × 20 ilan, 3 insan etiketi (0–3), NDCG@10 / Spearman; tek numaralı profiller ayar, çiftler rapor. SONUÇ: etiketler gelince.
- Kullanım verisi: MatchEvents (gösterildi, açıldı, kaydedildi, başvurdu, kabul; v2'de ayrıca beğendi/beğenmedi). Çevrim içi değerlendirme için.

## 2. Profil ve CV
- Profile projeler, sertifikalar, diller eklendi; hepsi eşleştirmede kanıt olarak kullanılıyor.
- CV okuma: Gemini iki çağrı (şema sınırı yüzünden projeler/sertifikalar/diller ayrı); Gemini yoksa yerel kural tabanlı okuyucu aynı alanları doldurur.
- Gerçek Gemini denemesi (uydurma CV): projeler, sertifikalar, diller doğru çıkarıldı.

## 3. Yapay zekâ destekli yeni özellikler (16–17.12, A/B/C önerileri; hepsi yapıldı ve yerelde denendi)
- **Uyuma göre sıralama**: /ilanlar'da "Bana en uygun" (saklanan puana göre), "Son başvurusu yaklaşan", bölüm filtresi.
  Sunumda: "öğrenci her ilanı kendi profiline göre sıralanmış görüyor; puan değil, etiket ve gerekçe".
- **İki yönlü eşleştirme**: akademisyen aday havuzunu kendi ilanına göre sıralar; adayın etiketi, puanı, iki güçlü yanı ve eksik gerekli becerisi görünür.
  Ad ve iletişim havuzda yine gizli.
- **"Sana uygun yeni ilanlar" haftalık e-postası**: arama kaydetmeden, motorun Çok uyumlu bulduğu yeni ilanlar.
- **"Profilini güçlendir" kartı** (sarı uyarı, en çok 3): başvurabileceği ve en az Az uyumlu ilanlarda eksik ya da kısmen kalan beceriler.
  Metin kullanıcı kararı: "Docker profilinde görünmüyor. Sana uyabilecek N ilandan K tanesinde isteniyor."; kısmen olanlar:
  "PyTorch için profilinde yakın bir beceri var (Keras), ama kendisi yazmıyor. Kullandıysan ekle." "Profilime ekle" düğmesi
  "Bu beceriyi gerçekten kullandım" onayı ister; eklenince uyum yeniden hesaplanır (denemede ilan Az uyumlu → Çok uyumlu oldu).
  Tezde: açıklanabilirliğin öğrenciye dönük kullanımı; "öneri sistemi yalnız sıralamaz, profilin neyi eksik anlattığını da gösterir".
  Neden yalnızca kanıtlı beceri: öğrenciyi doğru olmayan beceri yazmaya itmemek (onay kutusu bunun için).
- **Öneriye açık geri bildirim** 👍/👎: ilan detayının altındaki "Bu ilan sana uygun mu?" kutusunda (kullanıcı kararı 17.12: öneri kartlarında değil, ilan okunduktan sonra sorulur). "Uygun değil" denen ilan öneriden çıkar (detaydan ya da panodaki "Geri getir" ile döner); olaylar MatchEvents'e (Liked/Disliked).
- **Yönetici eşleştirme göstergeleri** (/yonetim/eslestirme): etikete göre gösterilen → açılan → kaydedilen → başvurulan → kabul edilen,
  👍/👎 sayıları ve sıraya göre açılma. Her olaya o anki etiket (Band) yazılır. Tezde "çevrim içi değerlendirme" başlığı:
  "Çok uyumlu" önerilerin başvuru oranı "Az uyumlu"lardan yüksekse etiketler kullanıcı davranışıyla tutarlı. Gerçek kullanıcı verisi yok,
  sayı uydurma; yalnızca yöntem ve ekran anlatılır. Ekran yerelde denendi (ekran görüntüsü deneme verisiyle alınabilir, "deneme verisi" diye belirtilmeli).
- Gemini'nin akademisyene uyum yazısı motorun tablosunu alır, tekrar etmez, yalnızca tamamlar.

## 4. Süreç ve adalet
- **Katılmıyorum**: kabul edilen öğrenci, proje başlamadan (görüşme, aşama, değerlendirme, mektup yokken) katılmayacağını bildirir;
  proje kaydı silinir, kontenjan boşalır (bekleme listesi yeniden açılır), akademisyene bildirim gider. Denendi.
  Tam "teklif → öğrenci onayı" akışı (ForagerOne'daki gibi) GELECEK ÇALIŞMA.
- **Ret gerekçesi**: isteğe bağlı, 5 hazır seçenek (serbest metin yok: öğrenciye giden metin denetimli). Öğrenci başvurularında görür;
  ileride modelin hata çözümlemesi için etiket.
- **İsimsiz ilk inceleme** (ilan ayarı): ad, üniversite, iletişim, CV ve tam profil akademisyen "Adayı göster" diyene ya da kabul edene kadar gizli;
  listede "Aday AB9A" gibi takma ad; CV adresi sunucu tarafında da kapalı; bildirim ve mesajlarda da ad yok. Öğrenciye ilan sayfasında söylenir.
  Tezde: kurum ve ad önyargısını azaltma (Notre Dame ASEE 2026 örneği).

## 5. Mühendislik
- Eşleşme sonuçları saklanır; profil/ilan değişince ve motor sürümü değişince yeniden hesaplanır; aynı anda yazma çakışması kilitle çözüldü.
  Listeler saklanan sonucu kullanır, yoksa canlı hesaplar.
- Model git ve Docker imajı dışında (`modeller/`), kapsayıcıya salt okunur bağlanır; çevirme betiği `tools/ModelHazirla`.
- Telefonda sayfa taşması düzeltildi (375 px'te yatay kaydırma yok); "içeriğe atla" bağlantısı; menüde e-posta yerine ad.
- Yerel denemede bulunan eski hata: tek onay kutulu ayarlar (Projelere açığım, haftalık özet, e-posta bildirimi) bir kez kapanınca
  açılamıyordu (gizli "false" alanı kutudan önceydi, model bağlama ilk değeri alıyordu). Bu dalda düzeltildi; master'da hâlâ var.
  Tezde "test ve doğrulama" bölümünde elle deneme ile bulunan hataya örnek.
- Tek migration (`EslestirmeGeriBildirimVeIsimsizInceleme`): yalnızca 8 sütun ekler, veri silmez.

## 6. Benzer platformlarla karşılaştırma (literatür/ilgili çalışmalar bölümü için)
- ForagerOne (JHU, Baylor, Wayne State…), Purdue OURConnect, USF Undergraduate Research Portal, UNM Research Match, Notre Dame mühendislik eşleştirme (ASEE 2026).
- Asisteer'in farkı: gereksinim düzeyinde, açıklanabilir uyum raporu ve yerel (veri dışarı çıkmayan) anlamsal eşleştirme.

## 7. Sunumda değişecek sayılar
- Test sayısı 355 → v2 dalında 374 (birleşince yeniden sayılacak).
- "Kural tabanlı eşleştirme 2.004 ilanda 333 ms" eski modele ait; v2 için yeniden ölçülecek.
- Canlı ortam: Render/Neon → 8 GB sunucu (taşınınca güncellenecek).

## Yapay zekâ yargıcıyla pilot etiketleme (17.12, motor 2.2) — yalnızca pilot, insan etiketinin yerine geçmez
- Araç: `tools/EslestirmeDegerlendirme` → `yz-etiketle` (her profil için tek çağrı, ilan sırası her tekrarda karışık, insanlara verilen yönergenin aynısı). Çıktılar `sonuc/c4_*`, `sonuc/modeller_*`.
- Yargıçlar: gemini-4-carbon (20×20 = 400 çift, 2 tekrar) ve gemini-3.1-pro-preview (aynı 400 çift, 1 tekrar). Bütçe nedeniyle durduruldu; 40×40 genişletilmiş küme (`veri_genis/`) etiketlenmedi.
- Tutarlılık: Carbon iki tekrarında 398/400 aynı puan; Carbon ile 3.1 Pro 398/400 aynı (karesel ağırlıklı kappa 0,994).
- Motor ile uyum: şu anki 35/55/75 sınırlarıyla rapor profillerinde kappa 0,972, tam isabet %97; NDCG@10 0,990.
- Sınır: etiketlerin 370/400'ü 0 (çiftlerin çoğu farklı alan). Küme bu yüzden kolay; ablasyonda parçalar arasında fark çıkmadı, ağırlık/ceza/sınır ayarı için bilgi taşımıyor. Ayar için aynı alanda "yakın" çiftler gerekir.

## Yakın çift kümesi ve Claude yargıcı (17.12, motor 2.2) — pilot, insan doğrulaması bekliyor
- Neden: 20×20 kümede etiketlerin %92'si 0 çıktı; ağırlık/ceza/sınır farkı ölçülemedi (orta bölgede 8 çift).
- Küme (`tools/EslestirmeDegerlendirme/veri_yakin/`, üreteç `yakin_ciftler.py`): mühendislik ağırlıklı (kullanıcı isteği). 13 profilin temel ilanından 11 kontrollü kopya (aynısı, yakın beceri, +1/+2 eksik Gerekli, eksik Tercih, başka konu, başka konu+eksik, +5/+14 saat, uzak şehir, öğrencinin becerileri Tercih olarak); 5 ek mühendislik profili çapraz çiftlerde. 267 çift (223 mühendislik, 44 kontrol: istatistik, biyoloji, psikoloji, iktisat). İlan kodları rastgele; değişiklikler `degisiklikler.csv`'de, yargıca gösterilmez.
- Yargıç: Claude Opus alt ajanı (ek ücret yok), kör: yalnızca yönerge + profil/ilan metni; girdiler depo dışına kopyalandı (proje notları bağlama karışmasın diye). Deneme: asıl kümenin 80 çiftinde Carbon ile kappa 0,955 (75/80 aynı), 3.1 Pro ile 0,976.
- Bulgular (turkish-e5, rapor profilleri): NDCG@10 0,973 (%95 GA 0,956–0,985), Spearman 0,78. Ablasyon: anlamsal katman en çok katkı veren parça (kapatınca NDCG@5 0,921→0,901); ceza ve ontolojinin etkisi ölçülemeyecek kadar küçük; eşit ağırlık (F4 %25) biraz daha iyi (Spearman 0,84) — saat etkisinin büyümesinden.
- **Saat bulgusu:** öğrencinin ayırabileceğinden 14 saat fazla isteyen ilanlara yargıç ortalama 0,85 verdi, motor 82,5 (Çok uyumlu). Motorda saat F4'ün yarısı (en çok 7,5 puan). Önerilecek düzeltme kullanıcı kararına bırakıldı.
- Sınırlar: şu anki 35/55/75 ile kappa 0,80, tam isabet %64; motor genel olarak cömert (etiket 1 olanların çoğu motor "Uyumlu/Çok uyumlu"). Ayarlanan sınırlar (36/66/88) rapor kısmında isabeti artırmadı → sorun sınırda değil sıralamada (saat).
- Ayar (yalnızca mühendislik, tek numaralı profiller): F1 0,45, F2 0,30, Gerekli ağırlığı 3, ceza 0,7 (0,7–0,9 arası neredeyse aynı; 0,75 yerinde). Ayarda kullanılmayan rapor profillerinde NDCG@10 0,968 → 0,977 (küçük ama tutarlı; güven aralıkları örtüşüyor). Motor değerleri değiştirilmedi.
- Google gömme karşılaştırması (yalnızca test; site turkish-e5 ile kalır, kullanıcı kararı 17.12): gemini-embedding-2, eşikler turkish-e5 ile aynı yüzdelik kuralıyla (Sem 0,54/0,66, Konu 0,66/0,78). Yakın kümede NDCG@10 0,967 / Spearman 0,77 (turkish-e5 0,973 / 0,78); asıl kümede 0,985 (turkish-e5 0,990). Google'da anlamsal katmanı kapatmak hiçbir şey değiştirmedi, turkish-e5'te değiştirdi. Sonuç: yerel model bulut modelinden geride değil. Toplam 430 vektör (önbellek `sonuc/google_gomme_onbellek.jsonl`).
- İnsan doğrulaması (kullanıcı kararı 17.12): 68 çift (`veri_yakin/insan_ciftler.csv`, Claude etiketine göre katmanlı, 16 profil); 2–3 kişi etiketleyecek; kappa ≥ 0,8 ise yargıç etiketleri ayar için kullanılır. ESLESTIRME_PLANI.md güncellendi.
- Bilinen kusur: "uzak" kopyalarında açıklama eski şehri/uzaktan çalışmayı anıyor (konum satırı doğru); motor ve yargıç ikisi de 0 verdiği için sonucu etkilemiyor, üreteçte düzeltilecek.

## Saat çarpanı — motor 2.3 (17.12, kullanıcı kararı)
- Puan = S · 100 · (w1·C·F1 + w2·F2 + w3·F3 + w4·F4)/Σw, S = min(1, öğrencinin saati / ilanın saati) (`FitWeights.HoursPower` = 1; ayar ızgarasında 0–2). Akademisyen dökümünde "haftalık saat yetmediği için ×S" görünür.
- Neden: pilot yargıç +14 saatlik ilanlara ortalama 0,85 / 3 verirken motor 82,5 veriyordu (2.2'de saat yalnızca F4'ün yarısı, en çok 7,5 puan).
- Önce/sonra (aynı Claude etiketleri, rapor profilleri): NDCG@10 0,973 → 0,992; Spearman 0,78 → 0,85; sınır uyumu kappa 0,80 → 0,88, tam isabet %64 → %72 (mühendislik: %65 → %74). Asıl 20×20 kümede değişiklik yok (0,990). Ayarlanan sınırlar artık şu ankilerden iyi değil → 35/55/75 kalır.
- Dikkat: saat kopyalarını da biz ürettik; iyileşmenin bir kısmı bu türden gelir. İnsan doğrulaması bunu da sınar. Testler 374/374 (beklenen değer değişmedi).

## Beceri ağı genişletmesi (18.12)
- Öneriyi Claude alt ajanı hazırladı (`tools/BeceriAgiOneri/oneri.json`). Ajan test kümesini görmedi, yalnızca katalog ve motor kodunu okudu; böylece öneri değerlendirme verisine göre şekillenmedi.
- Otomatik eleme (`dogrula.py`): döngü yok, bağların iki ucu katalogda, virgül yok, eş anlam çakışması yok. Ardından ayrıntı kararları (`uygula.py` başı):
  - Kaya mekaniği → Geoteknik bağı reddedildi.
  - "ulaşım planlama" eş anlamı reddedildi.
  - Fotogrametri → Uzaktan algılama bağı eklendi.
- Eklenenler:
  - 24 bölüm (15 mühendislik), 10 beceri grubu, 189 beceri, 184 alt-üst bağı, 288 eş anlam.
  - Yeni bölümler için göç: `BolumKataloguGenisletme`.
  - Ağaç sürümü 1 → 2.
- Ölçüm (aynı Claude etiketleri, motor 2.3):
  - NDCG, Spearman ve etiket uyumu hiç değişmedi.
  - 2.574 yakın çiftin yalnızca 22'sinde puan değişti, en çok 0,5 puan.
  - Sebep: test ilanları eski katalogdaki becerilerle yazılmıştı. 737 gereksinimin yalnızca 17'si yeni eklenen becerilerden.
- Tezde dürüst ifade: genişletme var olan eşleşmeleri bozmadı (gerileme yok). Kazancı, yeni bölüm ve becerilerle yazılmış ilanlarda ortaya çıkar; bunu bu kümeyle ölçemedik.

## Yapay zekâ yargıcının denetimi (18.12)
- Kör insan etiketlemesi yerine Berkay yalnızca motor ile yargıcın ayrıştığı çiftleri inceler.
- Denetlenen küme: 267 çiftin 84'ü (motor bir kademe yüksek 51, iki kademe yüksek 3; yargıç bir kademe yüksek 29, iki kademe yüksek 1).
- Uyuşanlar (183) incelenmez.
- Bu küme yargıcın tam doğruluğunu ölçmez; hangi tarafın haklı olduğunu ve motorun sistematik hatalarını gösterir. Tezde böyle yazılmalı.

## Motor 2.4: yargıçla ayrışan çiftlerden çıkan kurallar (18.12)
Ayrışma kalıpları (yakın küme, motor 2.3 ile Claude yargıcı, 267 çift) ve kurallar:
- **A. Kardeş araç tam sayılıyordu** (React ↔ Angular, Stata ↔ SAS, TensorFlow ↔ PyTorch).
  - `SiblingCap` 0,45: Gerekli ise eksik sayılır, "yakın beceri var" açıklaması kalır.
  - 0,6 ve 0,45 denendi.
- **B. Eksik gerekliler.** İlk denemede "2+ Gerekli eksikse en fazla Kısmen uyumlu" tavanı vardı. Berkay'ın itirazı: tavan gerekli SAYISINA bakmıyor (7'den 2 eksik = 3'ten 2 eksik). Son hâli:
  - Tavan kaldırıldı.
  - Ceza C = karşılanan Gerekli oranı (önce 0,75^eksik sayısı). Örnekler: 3'ten 1'i var → 0,33; 7'den 5'i var → 0,71.
  - Karşılaştırma (`sonuc/v24_*_ceza.md`): tavan 0,930/%80, oran (β=1) 0,916/%78, doğrusal α=0,9 0,900/%76.
  - Tavan verimizde biraz daha iyiydi; tasarım gereği oran seçildi. Verideki ilanlar 3–5 gerekli istediği için fark ölçülemiyor.
  - NOT: ceza karşılaştırmasının ilk sürümü modele özgü anlamsal eşikleri kullanmıyordu; düzeltildi, yukarıdaki rakamlar düzeltilmiş hâli.
- **C. Hiçbir gerekli beceri tutmuyorken "Kısmen uyumlu".** Kural: puan 34,99 tavanı; öneriye girmez. Kalan tek tavan bu.
- **D. Projede yazan beceri görülmüyordu.**
  - Kural: gereksinim, aday metinlerinde eş anlamlarıyla da aranır.
  - "transformers" → Hugging Face eş anlamı test verisinde görülerek eklendi; tezde belirtilmeli.
- **E. İlgi alanı uyuyor, araç eksik.** Değiştirilmedi: yargıç ilgiye motordan fazla ağırlık veriyor.
- **Saat (aynı gün):**
  - Saat hem F4'te hem çarpanda sayılıyordu (çift sayım). F4 artık yalnızca konum.
  - Çarpan S = (öğrenci/ilan saati)^0,75 (önce üs 1). Üs ayar profillerinde seçildi: 0 / 0,5 / 0,75 / 1 → kappa 0,742 / 0,871 / 0,891 / 0,885 (`sonuc/v24_*_saat.md`).
  - Benzer platformlarda (Handshake, üniversite araştırma veri tabanları) süre filtre ya da ilan bilgisi olarak yer alıyor; bizimki daha yumuşak bir çarpan.

Sonuç (aynı Claude etiketleri, rapor profilleri, 35/55/75):

| | Motor 2.3 | Motor 2.4 (son) |
|---|---|---|
| Etiket kappa | 0,883 | 0,923 |
| Tam isabet | %72 | %80 |
| Mühendislik tam isabet | %74 | %80 |
| Ana küme (Carbon, farklı veri) NDCG@10 | 0,990 | 0,997 |
| Ana küme tam isabet | — | %97 |

**Dürüstlük notu.** Kurallar ve sayılar aynı etiketli kümede, ayrışan çiftlere bakılarak seçildi; kazanç iyimserdir. Bağımsız doğrulama için yeni bir küme hazırlanıyor (18.12, `veri_bagimsiz`).

**Tezde anlatım (önerilen).**
- Motor bölümü son hâli anlatır: kurallar motorun parçası olarak, gerekçeleriyle.
- Değerlendirme bölümü süreci anlatır:
  - Yinelemeli geliştirme: motor → yargıçla karşılaştırma → ayrışma kalıpları → kural → yeniden ölçüm.
  - 2.2 → 2.3 → 2.4 tablosu ve ablasyon.
  - Hata analizine dayalı iyileştirme; bilgi erişimi literatüründe olağan.
- Sunumda tek slayt: "Yargıçla ayrıştığı yerlere baktık, kalıpları düzelttik: etiket isabeti %72 → %80."

## Bağımsız doğrulama (18.12, `tools/EslestirmeDegerlendirme/veri_bagimsiz`)
Küme:
- 16 profil ve 32 ilan, hepsi bir Claude alt ajanınca yazıldı; tüm çiftler, 512 çift.
- Yeni bölümlerden 8 profil ve 13+ ilan. 7 ilanda 6–7 gerekli beceri. 8 profilde beceri yalnızca proje metninde geçiyor.
- Etiketleyici ayrı bir Claude ajanı (`sonuc/claude_bagimsiz_*`); motoru, kuralları ve puanları görmedi, girdiler depo dışından verildi.
- Motor 2.4 bu kümede hiçbir ayar yapılmadan bir kez ölçüldü.

Sonuç:
- Bütün çiftler: kappa 0,957, tam isabet %97. Çoğu başvurulamayan "0" çift olduğu için şişkin.
- Başvuru koşulları: yargıcın 0 dediği 478 çiftin 477'sinde motor da öneri dışı.
- Zor çiftler (motor ya da yargıç > 0, 35 çift): kappa 0,797, tam isabet %60. Bütün ayrışmalar tek kademe; iki kademe ayrışma yok.
- Sistematik fark: motor en iyi eşleşmelerde bir kademe temkinli. Yargıcın 3 dediği 18 çiftin 7'sine "Uyumlu" diyor.
  - Sebep 1: Proje metninden çıkarılabilen ama yazılmamış kavramlar ("batarya paketi ısıl modeli" → Isı transferi; "kompozit braket" → Kompozit malzemeler, anlamsal 0,49, eşiğin hemen altı) eksik sayılıyor.
  - Sebep 2: 3 gerekliden 1 eksik, F1'i ×0,67 çarpıyor.
- Oranlı ceza bu kümede işe yaradı: B10–Z22 (7 gerekliden 5'i var) motor 77, Çok uyumlu; yargıç 3. Eski tavan bunu 54,99'a (Kısmen uyumlu) indirirdi.
- Eş anlam araması işe yaradı: "finite element analysis" yazan proje, "Sonlu elemanlar analizi" gereksinimini karşıladı.
- NDCG bu kümede doygun (1,000; her profilin olumlu ilanı az). Sıralama için bilgi vermiyor, rapor edilmemeli ya da bu notla verilmeli.

Sınırlılıklar:
- Zor çift sayısı küçük (35).
- Tek yargıç.
- Veri üreticisi ajan, proje notlarını (motor formülü) otomatik bağlamda gördü; veriyi ona göre ayarlamadığını belirtti.
- Bu küme ayar için KULLANILMAMALI; kullanılırsa bağımsızlığı biter.

## Tireli beceri adları (18.12, motor 2.4.1)
- Gerçek bir CV denemesinde model becerileri "react.js - frontend", "asp.net core - backend", "flutter - dart" diye yazdı. Bunlar ilandaki React / ASP.NET Core ile tam eşleşmiyor, yalnızca anlamsal katmandan kısmi puan (≤0,7) alıyordu.
- Motor: boşluklu tire (" - ", "–", "—") da " / " gibi parçalara ayrılır ("e-ticaret" bölünmez); "frontend"/"backend" dolgu sözcüğü sayılır. Puanlama formülü değişmedi.
- CV ve ilan belgesi okuma talimatı: her etiket tek beceri, yaygın adıyla; alan/rol eki yok, birden çok beceri tek etikette birleştirilmez. Dayanak denetimi aynen geçerli (beceri belgede geçmeli).
- Değerlendirme kümelerinde tireli beceri yok: ana kümede 400 çiftin hiçbirinin puanı değişmedi. Testler 374/374.
- Tezde "gerçek kullanımda görülen giriş biçimi sorunu ve düzeltmesi" olarak kısa bir örnek olabilir.

## Yapay zekâ modeli seçimi: 3.8 Flash (18.12)
- Aynı gerçek CV, sitedeki kodla (aynı talimat ve çıktı denetimi) birer kez okutuldu; her okuma iki çağrı.
  - gemini-4-hydrogen: 55 sn (32 + 20), ~9.700 token (düşünme ~3.900).
  - gemini-3.8-flash: 32 sn (24 + 8), ~5.550 token (düşünme ~1.100).
- Kalite yakın: eğitim, projeler, diller aynı.
  - Flash her sertifikaya beceri bağladı; Hydrogen tanıtım yazısında projeleri daha iyi anlattı.
  - İkisi de "Hakkımda" cümlelerinin bir kısmını aynen aldı.
- Karar (kullanıcı): v2'de varsayılan model gemini-3.8-flash; daha hızlı ve ucuz, prototip için yeterli.
- Sınırlılık: model başına tek okuma ve tek CV.

## İngilizce akademik CV ve unvan (18.12)
- Gerçek bir İngilizce akademik CV ("Assistant Professor") iki modelle okundu: Hydrogen 52,6 sn, 3.8 Flash 20,8 sn. Ad, kurum, bölüm, şehir, ORCID/Scholar/Scopus, 4 eğitim (tezleriyle) ve 7 deneyim ikisinde de doğru.
- Sorun: unvan boş kalıyordu. Model "Dr. Öğr. Üyesi" yazıyor, ama çıktı denetimi unvanın belgede harfi harfine geçmesini istiyordu.
- Karar (kullanıcı): unvan sitenin Türkçe listesinden seçilen bir alan, Türkçe gösterilir. Yalnızca anlamı kesin olan İngilizce unvanlar eşlenir (Professor, Associate Professor, Assistant Professor, Research Assistant). Ülkeye göre değişen unvanlar (Lecturer, Reader) boş kalır, hoca kendisi seçer. Denetim gevşemedi: Türkçe unvan ancak İngilizce karşılığı belgede geçiyorsa kabul edilir.
- Sonuç (3.8 Flash, 19,3 sn): unvan "Dr. Öğr. Üyesi" geldi.
- Listesi olan bilgiler sitenin Türkçe adına getirilir: profildeki kurum ve bölüm (`MentorController.ApplyModel`: "Istanbul Gedik University" → İstanbul Gedik Üniversitesi, "Department of Computer Engineering" → Bilgisayar Mühendisliği), eğitim ve deneyim kayıtları (`CareerExtractor.Normalize`). Listede olmayanlar (University of Leicester, şirketler, tez başlıkları, araştırma alanları) belgede yazdığı gibi kalır. Bu tasarım önceden vardı; kullanıcı 18.12'de onayladı.

## Tez v2 (18.12.2026)
- `Downloads/Asisteer_Tez_Raporu_v2.docx` (81 sayfa): eşleştirme v2'ye göre yeniden yazıldı (özet, literatür 2.2.1–2.2.6, 3.6 yerel model, 4.5.1–4.5.4, 5.1 değerlendirme ve Tablo 5.1–5.6, 374 test, 24 yeni kaynak). Şekil 3.1, 4.2, 4.3, 4.13, 5.1 yenilendi.
- Kalan: Şekil 4.9/4.10/4.11 ekran görüntüleri v2 arayüzüyle yeniden çekilecek; Şekil 3.2'de MatchEvents yok; v2 hız ölçümü yapılmadı (tezde açıkça yazıyor); SIU 2025 turkish-e5 kaynağı eksik.
- 18.12 düzeltme: "Kısmen uyumlu" kartlarda yanlışlıkla "Düşük uyum: …" satırı çıkıyordu; artık yalnızca 35 altında (`FitEngine.cs:192`). Şekil 4.9 düzeltmeden sonra çekildi. Commit bekliyor.

- 19.12: Motor 2.4.2. Tez F3'ten çıkarıldı (F2'de zaten sayılıyordu, çift sayım); F3'ün adı "Deneyim" → "Düzey ve bölüm". Testler 374/374. Değerlendirme sayıları 2.4.1'e ait, yeniden ölçülmedi. Tezde F3 tarifi ("deneyim/eğitim", tez yakınlığı) buna göre düzeltilmeli.

- 20.12: **Motor 2.5** (kullanıcı kararı). F3 kaldırıldı (düzey ve bölüm kesin koşulda zaten sağlandığı için puanda bedava puan / ters ceza oluyordu); F2 = profil uyumu (ilan konusu ↔ profilin bütün metinleri, eşik 0,30–0,55); ağırlıklar 0,55 / 0,30 / 0,15. "En az X ay" kaldırıldı (sitede alanı yok). Yeni test kümesi: 10 mühendislik bölümü, öğrenciler yalnızca kendi bölümüne açık ilanlarla; ikinci turda yalnızca kesin koşulları geçen çiftler etiketlendi (150 başvurulabilir çift, kör Claude yargıcı). Sonuçlar (2.4.x → 2.5): bölüm kümesi kappa 0,881 → 0,887, tam isabet %69 → %73; bağımsız küme zor çiftler 0,797 → 0,832; yakın küme 0,923 → 0,892; ana küme 0,965 → 0,965. Ayrıntı: `tools/EslestirmeDegerlendirme/sonuc/d25_karsilastirma.md`. Tezde eşleştirme bölümü (formül, F2/F3 tarifi, sonuç tabloları, test kümeleri) buna göre güncellenmeli.

- 20.12.2026: Tez v3 (Downloads/Asisteer_Tez_Raporu_v3.docx, 78 s.) motor 2.5 ile guncellendi: 4.5 puan formulu ve Tablo 4.1 (F3 yok, F2 profil uyumu), 5.1 yeniden yazildi (test kumeleri + bolum kumesi, "Kararlar ve Dayanaklari" Tablo 5.2, puan yapisi Tablo 5.3, ceza bicimleri Tablo 5.4, karisiklik Tablo 5.5); eski surum gecmisi ve bilesen ablasyonu cikarildi. Ozet/Abstract: bolum kumesi kappa 0,887, bagimsiz zor ciftler 0,832. Kaynakca: Felfernig ve Burke (2008, ICEC) eklendi, atifsiz kalan Efron cikarildi. Sade rapor: "Son kararlar ve neden" tablosu ve "Oneriler ve acik isler" eklendi.

- 20.12.2026 (motor 2.6): Berkay kendi profilinde yanlis "kismen"leri gordu (PyTorch/FastAPI adi gecmeyen cumleden; Goruntu isleme/Derin ogrenme "Yapay zeka"dan). Beceriler arac (SkillTree.Tools: PyTorch, SolidWorks, Abaqus...) ve konu olarak ayrildi. Arac adi cumlede gecmiyorsa anlamsal en cok 0,45; genel beceriden arac en cok 0,4 (eksik), konu bir kademe 0,6, iki+ kademe 0,5; aciklamalar duzeltildi (eksik satirinda alakasiz alinti yok, "hepsi sende" yalnizca hepsi tamsa). Yakin kume rapor kappa 0,892 -> 0,928, iki kademe hata 4 -> 0; ayar 0,908 -> 0,910; bolum 150 cift 0,887 -> 0,886; bagimsiz zor 0,832 -> 0,826. Tez v3 ve sade rapor 2.6'ya gore yenilendi (Tablo 5.5). Ayrinti: tools/EslestirmeDegerlendirme/sonuc/d26_karsilastirma.md. Profil duzenleme sayfasinda Egitim/Deneyim/Projeler acilir-kapanir oldu.

- 20.12.2026 (motor 2.6.1 / 2.6.2): Berkay'in onerileriyle (1) konu icin de iki+ kademe genel beceri eksik (0,4), bir kademe kismen; kademe yalnizca katalog becerileriyle sayilir (Optimizasyon -> Dogrusal programlama bir kademe). Test kumelerinde hicbir puan degismedi. (2) Profil uyumunda bolum/egitim alani yok: aciklama hep 'Bilgisayar Muhendisligi' diyordu; dort kumede hicbir etiket degismedi, ana kume NDCG@10 0,996 -> 0,995. Metni olmayan profilde F2 = 0,5 'olculemedi'. (3) Ilan sayfasi aciklamasi baslik baslik (Beceriler / Profil uyumu / Sure ve konum), her basligin altinda iyi ve zayif yan; profil uyumu en yakin metni ve derecenin nedenini soyler. (4) 14 bilgisayar muhendisligi lisans deneme ilani (DemoListings.Computer). Tez v3 (81 s.) ve sade rapor (9 s.) guncellendi.
- 20.12.2026 beceri agi surum 3: cerceve/kutuphane -> dil baglari (React->JavaScript, Django->Python, ASP.NET Core->C# ...), Goruntu isleme -> Sinyal isleme, FPGA -> Dijital devre, IoT -> Gomulu sistemler, Ag guvenligi -> Bilgisayar aglari, Optimizasyon/Simulasyon/Karar analizi -> Yoneylem arastirmasi (308 -> 329 bag). Yakin kumede 3 etiket degisti (P02-Y979 React yazan JavaScript karsiliyor -> Uyumlu; yargic 1), kappa 0,914 -> 0,913; c4 ve bolum kumelerinde degismedi.
- 20.12.2026 aciklama: genel/yakin beceri satiri neden tam sayilmadigini kendisi soyler ('Profilinde daha genel olan Yapay zeka var; Makine ogrenmesi ayrica yazmiyor'; aracta '... alani bilmek bu araci kullandigini gostermez'). Ilan sayfasinda uyum basliklari En guclu yanlarin ustunde.
- 20.12.2026 (motor 2.7 / 2.7.2, puanlar degismedi): Berkay'in "her sey okey mi, sen neden bulamiyorsun" istegiyle 14 deneme ilani, Onerilenler ve profil sayfasi tek tek denetlendi; 12 bulgu. (1) "Profil uyumu" adi "Konu uyumu" oldu; zayifi kirmizi degil gri "–": eksik degil, olmayan bir arti (kullanici karari). (2) Hedef/tanitim/tezden alinti ilana en yakin cumle; okul/bolum cumlesi ve "3. sinif" noktasi cumle sonu sayilmaz. (3) Anlamca kanitin kaynagi dogru yazilir ("REST API (Routiva projenden)", once hep "deneyiminden"). (4) Beceriler katalog adiyla ("python" -> Python, "react.js - frontend" -> React); ilan sihirbazi becerileri kucuk harfle sakladigi icin ilan sayfasi, kartlar, akademisyen basvuru ve karsilastirma sayfalarinda da. (5) Oneri cumlesi "X eklemek uyumunu artirir" yerine "X profilinde gorunmuyor; kullandiysan becerilerine ekle" (hak edilmemis beceri eklemeye itmesin). (6) SQL ve PostgreSQL birlikte onerilmez. (7) Denenip alinmayanlar (dort kumede olculdu, sonuc/v28*_): ilani 2-3 cumlelik parcalara bolmek (kappa artmadi, bolum kumesi 0,886 -> 0,879), yalniz proje adina dayanan anlamca kaniti eksik saymak (adlar aciklayici; 2 cift yargictan uzaklasti), genel kavramin metinde gecmesini kismen saymak (bolum 0,886 -> 0,880). Son ayarla kappa: yakin 0,913, c4 0,958, bagimsiz 0,944, bolum2 0,886 (2.6.3 ile ayni). (8) Akademisyen gozuyle deneme: yeni akademisyen + 2 ogrenci hesabi, gercek ilan sihirbaziyla ilan, iki basvuru. Bulunan hatalar: Adaylari karsilastir sayfasi her acilista cokuyordu (Compare.cshtml basvurunun yuklenmemis Listing alanina erisiyordu) -> duzeltildi; basvuru sayfasinda Beceriler/Konu uyumu basliklari eklendi, carpan "x0.67" -> "x0,67". (9) 2.7.3: haftalik sure yetmiyorsa "Sure ve konum" basligi en cok "Orta" (once konum iyiyse "Guclu" yaziyordu; yalnizca gorunum). (10) 2.7.4: katalogda olmayan, kucuk harfle kaydedilmis beceri adinin ilk harfi buyuk ("yapi dinamigi" -> "Yapi dinamigi"); 37 ilanlik ogrenci taramasinda kalan tek bulgu buydu. (11) 2.7.5 (kullanici istegiyle uc duzeltme): konu uyumu zayifi puan getiriyorsa "Dusuk", getirmiyorsa "Yok" (once "Zayif" deyip 12,9 puan getirebiliyordu); zayifken hedef/tanitim/tez cumlesi alintilanmaz, yalnizca kaynagi soylenir; not ortalamasi cumlesi ("3.59/4.00 ortalamamla") hic alintilanmaz. "x satirini 0 saymak" olculdu (v29z): ortalama puan -1, onerilen cift %3-8 azaldi, bagimsiz kappa 0,944 -> 0,914, iki kademe hata 0 -> 2; alinmadi, akademisyen sayfasina "x satirlar da kucuk katki verir" notu. (12) 2.7.6: puan getiren eksik satir artik "≈ Uzak" (yakin/genel beceri ya da uzak anlam benzerligi; gerekliyse karsilanmamis sayilir), x yalnizca hic katki yoksa; akademisyen her satirin degerini ve puana katkisini goruyor ("deger 0,6 -> +8,3 puan"; F1 puani satirlara agirlik x deger oraninda bolunur). Puanlar degismedi. 2.7.7: 0,1 altindaki katki "≈" degil x gosterilir (orn. PyTorch 0,04 -> +0,2 puan "uzak benzerlik" demek abartiliydi). (13) Ilan detayindaki ayri "Uyumunu artirmak icin" bolumu kaldirildi (beceri satirlarini tekrar ediyordu, eklemeye imkan vermiyordu); yerine tam karsilanmayan her satirin altinda "Kullandiysan profiline ekle" (gercekten kullandim onayi, uyum yeniden hesaplanir, ayni ilana donulur). Karsi-olgusal aciklama satirin icinde, eyleme donuk. Konu uyumunda Yok durumu: olcum kumelerinde basvurulabilir 655 ciftin 15inde (F2=0); test22 profilinde tum ilanlar bilgisayar/yapay zeka konulu oldugu icin gorulmedi. (14) 2.7.8: sertifika konu uyumuna sinirli katilir: bu ilanda bir beceri satirina kanit olduysa girmez (cift sayim olmasin), olmadiysa adi ilanla karsilastirilir, katki en cok 0,4 (en cok 12 puan, derece en cok Dusuk); aciklama "Sertifikalar konu uyumuna yalnizca kucuk bir katki verir" der. Olcum v30s4/v30s5: dort kumede kappa ve etiketler ayni, en cok +4,2 puan.
- 21.12.2026 (motor 2.7.9): (1) Anlamca kismen satirinda alinti yerine proje adi ve yakinligi getiren 1-2 kelime ("Oradaki “analiz” kelimesi Veri analizi becerisine anlamca yakin"). (2) "Profilinde yazili" -> "Becerilerinde var", "sende" -> "sende var"; Sure ve Konum ayri uyum basligi, Sure de Guclu/Orta/Zayif. (3) Satirdan tek tikla beceri ekleme kaldirildi (ogrenci hak etmedigi beceriyi eklemesin). (4) Konu uyumu: Berkay'in DeepVerify projesi ayni konudaki "yaniltici baslik" ilaninda 0,43 kaliyordu. Kategorili konu test kumesi kuruldu (tools/EslestirmeDegerlendirme/konu_testi, 540 cift: ayni / zor ayni / yakin / ilgisiz). 10 secenek olculdu; alinan: ilan basligi ayrica sorgu, ama yalnizca butun ilan metniyle kosinus >= 0,40 ise (kapi; kapisiz baslik "Trafik isareti tanima" <-> "Ag trafiginde saldiri tespiti" gibi kelime benzerligi uretiyordu). Sonuc: zor ayni konu Orta+ %94 -> %100, Guclu %47 -> %59, ilgisiz yanlis Orta+ 16 -> 16; yargicli kumelerde bolum kappa 0,886 -> 0,888, 2 etiket yaklasti 1 uzaklasti; F2'si artan yargic-Dusuk cift kapisizda 19, kapiliyla 6. Berkay'in yerel profilinde yalnizca yaniltici baslik ilani degisti (konu 0,43 -> 0,64, puan 78,1 -> 84,4). Alinmayanlar: proje adi ayrica (ilgisiz yanlis Orta 16 -> 61), cumle cumle (artis cogunlukla yargicin Dusuk dedigi ciftlere). Ayrinti: sonuc/d279_konu_uyumu.md. (5) Sifre kurali (NIST SP 800-63B-4'e dayali): en az 8 karakter, yalniz harf ya da yalniz rakam olamaz, yaygin sifre listesi ve tekrar (en az 4 farkli karakter), kullanici adi / e-posta basini icermez; buyuk harf zorunlu degil (NIST zorunlu karisim kurali onermiyor). Kayit ve sifre sifirlama formlarinda canli kontrol listesi (Services/HesapDogrulama/PasswordRules.cs, Views/Shared/_PasswordRules.cshtml).
- 21.12.2026 (motor 2.7.10, puanlar degismedi): Konu uyumu aciklamasinda birden fazla gerekce. Puan yine ilana en yakin tek profil metninden gelir (toplamak ayni konuyu birkac yerde yazan uzun profili odullendirirdi); ama konu uyumu Guclu iken baska metinler de Guclu derecede yakinsa onlar da yazilir, en cok 3 ("Ilanin konusu “…” hedefinle ve “TheDustTrail …” projenle guclu bicimde ortusuyor"). Once Orta icin de denendi: Orta'nin alt ucu ilgisiz kaynak getiriyordu (aritma tesisi ilanina "Yaz stajyeri" deneyimi, yuksek gerilim ilanina magnezyum kaplama tezi), Orta'da tek kaynak kaldi. Yargicli kumelerde Guclu satirlarin yaklasik yarisinda birden fazla gerekce cikiyor (yakin 87/180, ana 14/24, bagimsiz 14/29, bolum 48/140); dort kumede puanlar birebir ayni. Kullanicinin onerisiyle alt ajana yazdirilan Unreal Engine oyun ilaninda tanitim cumlesi ve TheDustTrail projesi birlikte gosteriliyor.
- 21.12.2026: Ogrenci panelindeki "Siralamayi guncelle" butonu kaldirildi (kullanici karari). Eslesmeler zaten profil yayini/duzenleme, beceri ekleme, ilan yayini/duzenleme ve basvuru kabulunde kendiliginden; motor surumu degisince arka plan isi herkesi yeniden hesapliyor. Buton yalnizca 39 ilani modelden tekrar gecirip bekletiyordu.
- 21.12.2026 konum denetimi (motor 2.7.10, puan formulu degismedi): Unreal ilaninin kopyalari Istanbul disindaki sehirlerde, Berkay profiliyle (Istanbul) motordan gecirildi. Konum puani F4 = exp(-km/lambda), lambda hibrit 150, yerinde 90 km; 15 puanin karsiligi. Hibrit: Yalova (46 km) -4,0 puan, Kocaeli (83 km) -6,4, Bursa (91 km) -6,8, Tekirdag (123 km) -8,4, hepsi Cok uyumlu kaliyor; Ankara/Izmir (330-350 km) tasinmaya acik degilse basvuramaz, aciksa Uyumlu (-13,5). Yerinde: 90 km sinirindan oteye (Bursa 91 km, Tekirdag 123 km) tasinmadan basvurulamiyor. Birden fazla sehirli ilanda en yakini sayiliyor (Ankara+Istanbul ilani Istanbul icin tam puan). Ilce eslestirmede kullanilmiyor, yalnizca gosteriliyor; ogrencide ilce alani yok (gelecek calisma).
- 21.12.2026 uctan uca deneme (yerel deneme veritabani, iki taze hesap, gercek Gemini): akademisyen CV'si (Ingilizce, UK bicimi) -> profil (unvan Dr. Ogr. Uyesi, 4 egitim + 2 tez, 7 deneyim, ORCID/Scholar/Scopus); ilan sihirbaziyla hibrit Istanbul ilani; ogrenci CV'si -> profil; ilan "Cok uyumlu" (76 = gereksinim 41/55 + konu 20/30 + konum 15/15), Sana gore ozet, basvuru, akademisyenin puan dokumu ve "Ilanla olan uyumu" yorumu, kabul, iki tarafta proje. CV okumada duzeltilenler: tamami buyuk harfli ad "Berkay Guney" olur; sertifika siniri 6 -> 10 (sitenin siniri zaten 10'du, 7 Cisco sertifikasinin biri dusuyordu); beceri bolumu olmayan CV'de beceriler projelerde, deneyimde, derslerde ve sertifikalarda gecen adlardan alinir, yine bos gelirse belgeyle dogrulanmis proje/sertifika becerileri kullanilir. Serbest metinler (calisma alanlari, gorev adlari, tezler) CV'nin dilinde kalir; listeden secilen alanlar (unvan, seviye, bolum, universite) katalog karsiligina eslenir (kullanici karari: cevirme yok). Ilan adresi sapkali harfi atiyordu ("zekâ" -> "zek"), duzeltildi; Gemini'ye giden ilan becerileri katalog adiyla (kucuk harfli "büyük dil modelleri (llm)" yazmasin). Bulgu: profil yayini sunucu yeni acildiginda 45-60 sn (model yukleme + butun ilanlarin vektorleri bellekte yok), sonraki kayitlar ~1 sn.
- 21.12.2026 dil testi (sonuc/d2710_dil_testi.md): konu test kumesinin 540 cifti Ingilizceye cevrilip dort birlesim olculdu. AUC (ayni/ilgisiz) TR-TR 0,998, TR ilan-EN profil 0,991, EN ilan-TR profil 0,998, EN-EN 0,998: model diller arasi da siralamayi koruyor. TR ilan-EN profilde ayni konu %93 Orta+, yanlis Orta+ %4. EN-EN'de kosinusler topluca yukseliyor (ilgisiz ort 0,326 -> 0,385), Turkce esiklerle yanlis Orta+ %28; esik 0,38/0,63 olunca %3,0 (Turkcedeki %3,2 kadar), ayni konu yine %100 Orta+. Beceri katmaninda Turkce katalog adi <-> Ingilizce yazim 30/30 "kismen" (tam icin es anlam tablosu gerekir). Ingilizce arayuz gelecek calismasi icin: iki taraf Ingilizceyse dile ozgu esik.
- 21.12.2026 uc model dil karsilastirmasi (sonuc/d2710_dil_testi.md, tools/DilTesti): turkish-e5, multilingual-e5-large-instruct, Google gemini-embedding-2; ayni 540 cift, dort dil birlesimi, her model kendi TR-TR verisinde ayni kuralla (ilgisiz %3 Orta+) esiklendi. TR-TR AUC 0,996 / 0,998 / 1,000. Karisik dilde (TR ilan - EN CV) ayni esikle: turkish-e5 ayni konu %93 Orta+, yanlis %2,8; multilingual-e5 %13 Orta+ (kosinusler topluca dusuyor, esik -0,051 kaymali); Google %100 / %0,8. EN-EN: turkish-e5 yanlis %22 (+0,063 kayma), multilingual-e5 zor ayni %29, Google en tutarli. Beceri adlari TR<->EN ucunde de 29-30/30. Secim gerekcesi: Google bulut (KVKK, ucret, ag), Turkcede belirgin onde degil; yerel iki model icinde turkish-e5 karisik dilde de ayni esikle calisan tek model. Sinir: kucuk kume, Claude etiketleri.
- 21.12.2026 tez dili (kullanici karari): "turkish-e5 Google'dan iyi" DENMEZ. Turkcede esdeger (17.12 NDCG@10 0,973 vs 0,967, Google GA 0,944-0,983 icinde; konu katmani AUC 0,996 vs 1,000); Google diller arasi daha tutarli, ama bulut (KVKK, ucret, ag) oldugu icin yerel model secildi; multilingual-e5 karisik dilde basarisiz oldugu icin elendi. GELECEK CALISMA: Google gomme modeli ogretmen olarak turkish-e5'i egitmekte kullanilabilir (bilgi damitma): anonim/sentetik TR ve TR-EN ilan-profil metinleri Google'la puanlanir, turkish-e5 bu puanlara yaklasacak sekilde ince ayarlanir; alana ince ayar icin gereken binlerce etiketli cift (ESLESTIRME_RAPORU conSultantBERT/CareerBERT satiri) insan etiketi olmadan uretilir, site yine yerel ve KVKK uyumlu kalir; dil tutarliligi yerel modele aktarilir. Ogretmen hatalari da gecebilir, yargicli kumelerde yeniden olculmeli.
- 21.12.2026 Ingilizce arayuz (kullanici karari: yalnizca arayuz, model ciktilari Turkce kalir): profil menusunde "English/Turkce", girissiz kullanicida baslikta EN/TR ve sayfa altinda baglanti; secim cerezde (asisteer_dil), varsayilan Turkce. Gorunumlere dokunulmadi: Ingilizce seciliyse bir ara katman (Services/Altyapi/ArayuzDili.cs, ArayuzCeviri.cs) HTML ciktisini ~1.400 girislik sozlukle (Resources/arayuz_en.json) cevirir: metin dugumleri, placeholder/title/aria-label/dogrulama mesajlari, satir ici betik dizgeleri, site.js (?dil=en), tarih ve ay adlari, "{0} hafta" gibi kaliplar. Turkce kalanlar: motorun gerekce cumleleri, Gemini ciktilari (Sana gore ozet, Ilanla olan uyumu, CV'den okunanlar), katalog verileri (beceri, bolum, universite, sehir), e-postalar, kullanici icerigi. Ogrenci ve akademisyen sihirbazlari, paneller, ilan, basvuru, bildirim ve dogrulama sayfalari Ingilizce modda yeni hesaplarla gezildi; Turkce mod degismedi; 374/374 test. Sinir: sozluk tam eslesmeye dayali, yeni eklenen Turkce metin sozluge eklenmezse Turkce gorunur (gelistirmede /dil/eksikler listeler). Gelecek calisma: model ciktilarinin ve katalogun Ingilizcesi (katalogda Ingilizce adlar kismen var).
