# Örnek raporlar (motor 2.5, model: ytu-ce-cosmos/turkish-e5-large)

## B01 Selin Ocakoğlu

**1. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 24.9 (Gereksinim 0/55 · Profil uyumu 19/30 · Konum 6/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ ESP32 (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ IoT (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Mikrodenetleyici programlama (Gerekli, Semantic, 0.1): Yalnızca zayıf bir ilişki var (“Açık ocak basamak şevlerinde duraylılık analizi” projen: “Ders projesinde limit denge yöntemiyle farklı şev açıları için güvenlik katsayılarını hesapladım, ocak tasarı…”)
  - ✗ PCB tasarımı (Tercih edilen, Semantic, 0.29): Yalnızca zayıf bir ilişki var (“Açık ocak basamak şevlerinde duraylılık analizi” projen: “Ders projesinde limit denge yöntemiyle farklı şev açıları için güvenlik katsayılarını hesapladım, ocak tasarı…”)
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: Mikrodenetleyici programlama eklemek bu ilan için uyumunu artırır.

**2. Z01 Linyit açık ocağında basamak şevlerinin duraylılık analizi** — Düşük uyum, puan 74.1 (Gereksinim 43/55 · Profil uyumu 30/30 · Konum 1/15)

- Gerekli 2 becerinin 2'si sende, tercih edilen 3 becerinin 2'si sende (biri kısmen).
- Güçlü: Gerekli becerilerin hepsi sende: Kaya mekaniği ve Açık ocak madenciliği
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Açık ocak basamak şevlerinde duraylılık analizi” projen)
  - ✓ Kaya mekaniği (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Açık ocak madenciliği (Gerekli, Exact, 1): Profilinde yazılı
  - ~ Sonlu elemanlar analizi (Tercih edilen, Semantic, 0.53): “Açık ocak basamak şevlerinde duraylılık analizi” projen: “Açık ocak basamak şevlerinde duraylılık analizi.”
  - ✓ Surpac (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Sonlu elemanlar analizi profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**3. Z02 Mikrotremor ölçümleriyle ilçe ölçeğinde zemin hakim periyodu haritası** — Düşük uyum, puan 35 (Gereksinim 13/55 · Profil uyumu 19/30 · Konum 3/15, ceza ×0.67)

- Gerekli 3 becerinin 2'si sende (ikisi kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ~ Mikrotremor ölçümleri (Gerekli, Semantic, 0.7): “Kaya numunelerinde tek eksenli basınç deneyleri” projen: “Kaya numunelerinde tek eksenli basınç deneyleri.”
  - ~ Jeofizik yöntemler (Gerekli, Semantic, 0.7): “Kaya numunelerinde tek eksenli basınç deneyleri” projen: “Kaya numunelerinde tek eksenli basınç deneyleri.”
  - ✗ Python (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Geopsy (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Geopsy eklemek bu ilan için uyumunu artırır.
- Öneri: QGIS eklemek bu ilan için uyumunu artırır.

**4. Z03 Kuyu logu verisinden makine öğrenmesiyle litoloji tahmini** — Düşük uyum, puan 34.2 (Gereksinim 0/55 · Profil uyumu 19/30 · Konum 15/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Kuyu logu analizi (Gerekli, Semantic, 0.39): Yalnızca zayıf bir ilişki var (“Açık ocak basamak şevlerinde duraylılık analizi” projen: “Açık ocak basamak şevlerinde duraylılık analizi.”)
  - ✗ Python (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Makine öğrenmesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Petrofizik (Tercih edilen, Semantic, 0.33): Yalnızca zayıf bir ilişki var (“Kaya numunelerinde tek eksenli basınç deneyleri” projen: “Kaya numunelerinde tek eksenli basınç deneyleri.”)
  - ✗ scikit-learn (Tercih edilen, Semantic, 0.08): Yalnızca zayıf bir ilişki var (“Açık ocak basamak şevlerinde duraylılık analizi” projen: “Ders projesinde limit denge yöntemiyle farklı şev açıları için güvenlik katsayılarını hesapladım, ocak tasarı…”)
- Öneri: Kuyu logu analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.

**5. Z04 Düşük tenörlü bakır cevherinde flotasyon koşullarının optimizasyonu** — Düşük uyum, puan 19.4 (Gereksinim 0/55 · Profil uyumu 18/30 · Konum 2/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Kaya numunelerinde tek eksenli basınç deneyleri” projen)
  - ✗ Cevher hazırlama (Gerekli, Semantic, 0.2): Yalnızca zayıf bir ilişki var (“Açık ocak basamak şevlerinde duraylılık analizi” projen: “Ders projesinde limit denge yöntemiyle farklı şev açıları için güvenlik katsayılarını hesapladım, ocak tasarı…”)
  - ✗ Flotasyon (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Deney tasarımı (Gerekli, Semantic, 0.47): Yalnızca zayıf bir ilişki var (“Kaya numunelerinde tek eksenli basınç deneyleri” projen: “Laboratuvarda karot numuneleri hazırlayıp tek eksenli basınç ve nokta yükleme deneyleri yaptım, sonuçları Exc…”)
  - ✗ XRD (Tercih edilen, Semantic, 0.11): Yalnızca zayıf bir ilişki var (“Kaya numunelerinde tek eksenli basınç deneyleri” projen: “Kaya numunelerinde tek eksenli basınç deneyleri.”)
  - ✗ Minitab (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Cevher hazırlama eklemek bu ilan için uyumunu artırır.
- Öneri: Flotasyon eklemek bu ilan için uyumunu artırır.
- Öneri: Deney tasarımı eklemek bu ilan için uyumunu artırır.

Diğerleri: Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z19 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz; Z32 başvuramaz

## B02 Kerem Yalçınkaya

**1. Z05 Sanayi tesisi çatısı için güneş enerjisi ve batarya depolama fizibilitesi** — Çok uyumlu, puan 89.8 (Gereksinim 45/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 2 becerinin 2'si sende, tercih edilen 3 becerinin 2'si sende (biri kısmen).
- Güçlü: Gerekli becerilerin hepsi sende: Güneş enerjisi sistemleri ve PVsyst
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Kırsal tesis için hibrit sistem boyutlandırma” projen)
  - ✓ Güneş enerjisi sistemleri (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ PVsyst (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ HOMER Pro (Tercih edilen, Exact, 1): Profilinde yazılı
  - ~ Enerji depolama sistemleri (Tercih edilen, Semantic, 0.7): Deneyimin (Proje mühendisi yardımcısı, Bir güneş enerjisi proje firması): “Çatı ve arazi tipi GES'ler için PVsyst ile üretim tahmini ve gölgelenme analizi yaptım, teklif dosyalarını ha…”
  - ✗ Excel (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Excel eklemek bu ilan için uyumunu artırır.
- Öneri: Enerji depolama sistemleri profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**2. Z06 Okul binalarında yalıtım ve ısı pompası senaryolarının enerji simülasyonu** — Çok uyumlu, puan 84.5 (Gereksinim 39/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende (ikisi kısmen), tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: Bina enerji simülasyonu (deneyiminden), EnergyPlus ve Isı transferi (deneyiminden)
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Kampüs binasında yalıtım senaryolarının enerji analizi” projen)
  - ~ Bina enerji simülasyonu (Gerekli, Semantic, 0.7): “Kampüs binasında yalıtım senaryolarının enerji analizi” projen: “Fakülte binası için EnergyPlus modeli kurup dış duvar yalıtımı ve pencere değişiminin yıllık ısıtma yüküne et…”
  - ✓ EnergyPlus (Gerekli, Exact, 1): “Kampüs binasında yalıtım senaryolarının enerji analizi” projen içinde geçiyor
  - ~ Isı transferi (Gerekli, Semantic, 0.5): “Kampüs binasında yalıtım senaryolarının enerji analizi” projen: “Fakülte binası için EnergyPlus modeli kurup dış duvar yalıtımı ve pencere değişiminin yıllık ısıtma yüküne et…”
  - ✗ HVAC sistemleri (Tercih edilen, Semantic, 0.33): Yalnızca zayıf bir ilişki var (Deneyimin (Proje mühendisi yardımcısı, Bir güneş enerjisi proje firması): “Çatı ve arazi tipi GES'ler için PVsyst ile üretim tahmini ve gölgelenme analizi yaptım, teklif dosyalarını ha…”)
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: HVAC sistemleri eklemek bu ilan için uyumunu artırır.
- Öneri: Bina enerji simülasyonu profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.
- Öneri: Isı transferi profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**3. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 24.2 (Gereksinim 5/55 · Profil uyumu 5/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Doğal dil işleme (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, Semantic, 0.04): Yalnızca zayıf bir ilişki var (“Kırsal tesis için hibrit sistem boyutlandırma” projen: “Kırsal tesis için hibrit sistem boyutlandırma.”)
  - ✗ Git (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.
- Öneri: Büyük dil modelleri (LLM) eklemek bu ilan için uyumunu artırır.

**4. Z29 Hava kirliliği ile çocuklarda astım acil başvuruları arasındaki ilişki** — Düşük uyum, puan 22 (Gereksinim 0/55 · Profil uyumu 7/30 · Konum 15/15, ceza ×0)

- Gerekli 4 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlan senin şehrinde: Ankara (Çankaya); Haftalık ayırabileceğin süre yetiyor
  - ✗ Zaman serisi analizi (Gerekli, Semantic, 0.33): Yalnızca zayıf bir ilişki var (“Kampüs binasında yalıtım senaryolarının enerji analizi” projen: “Kampüs binasında yalıtım senaryolarının enerji analizi.”)
  - ✗ R (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Epidemiyolojik yöntemler (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hava kalitesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ QGIS (Tercih edilen, Semantic, 0.02): Yalnızca zayıf bir ilişki var (Deneyimin (Proje mühendisi yardımcısı, Bir güneş enerjisi proje firması): “Çatı ve arazi tipi GES'ler için PVsyst ile üretim tahmini ve gölgelenme analizi yaptım, teklif dosyalarını ha…”)
- Öneri: Zaman serisi analizi eklemek bu ilan için uyumunu artırır.
- Öneri: R eklemek bu ilan için uyumunu artırır.
- Öneri: Epidemiyolojik yöntemler eklemek bu ilan için uyumunu artırır.

**5. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Düşük uyum, puan 20.1 (Gereksinim 0/55 · Profil uyumu 5/30 · Konum 15/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Panel veri analizi (Gerekli, Semantic, 0.26): Yalnızca zayıf bir ilişki var (“Kampüs binasında yalıtım senaryolarının enerji analizi” projen: “sonuçları Python ile görselleştirdim”)
  - ✗ Stata (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Ekonometri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, Semantic, 0.02): Yalnızca zayıf bir ilişki var (Deneyimin (Proje mühendisi yardımcısı, Bir güneş enerjisi proje firması): “Çatı ve arazi tipi GES'ler için PVsyst ile üretim tahmini ve gölgelenme analizi yaptım, teklif dosyalarını ha…”)
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Panel veri analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Stata eklemek bu ilan için uyumunu artırır.
- Öneri: Ekonometri eklemek bu ilan için uyumunu artırır.

Diğerleri: Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z16 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B03 Arda Tunçel

**1. Z08 Elektrikli araç batarya paketinin ısıl modeli ve soğutma stratejisi** — Uyumlu, puan 59.5 (Gereksinim 20/55 · Profil uyumu 26/30 · Konum 13/15, ceza ×0.67)

- Gerekli 3 becerinin 2'si sende, tercih edilen 2 becerinin 1'i sende (biri kısmen).
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Elektrikli yarış aracı için batarya paketi modeli” projen)
- Güçlü: Gerekli becerilerden sende olanlar: MATLAB / Simulink ve Elektrikli araçlar
  - ✓ MATLAB / Simulink (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Elektrikli araçlar (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Isı transferi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ~ Batarya yönetim sistemleri (Tercih edilen, Semantic, 0.7): “Elektrikli yarış aracı için batarya paketi modeli” projen: “Elektrikli yarış aracı için batarya paketi modeli.”
  - ✗ GT-SUITE (Tercih edilen, Semantic, 0.37): Yalnızca zayıf bir ilişki var (“Elektrikli yarış aracı için batarya paketi modeli” projen: “Elektrikli yarış aracı için batarya paketi modeli.”)
- Öneri: Isı transferi eklemek bu ilan için uyumunu artırır.
- Öneri: GT-SUITE eklemek bu ilan için uyumunu artırır.
- Öneri: Batarya yönetim sistemleri profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**2. Z21 Karbon fiber İHA kol yapısının sonlu elemanlar analizi ve deneysel doğrulama** — Düşük uyum, puan 22 (Gereksinim 0/55 · Profil uyumu 16/30 · Konum 6/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Elektrikli yarış aracı için batarya paketi modeli” projen)
  - ✗ Sonlu elemanlar analizi (Gerekli, Semantic, 0.46): Yalnızca zayıf bir ilişki var (Deneyimin (Ar-Ge stajyeri, Bir otomotiv yan sanayi firması): “Koltuk mekanizması parçalarının CATIA modellerini güncelledim ve test raporlarının hazırlanmasına yardım ettim”)
  - ✗ Abaqus (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Kompozit malzemeler (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ SolidWorks (Tercih edilen, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: CATIA (ikisi de Bilgisayar destekli tasarım))
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Sonlu elemanlar analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Abaqus eklemek bu ilan için uyumunu artırır.
- Öneri: Kompozit malzemeler eklemek bu ilan için uyumunu artırır.

**3. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 20.3 (Gereksinim 0/55 · Profil uyumu 14/30 · Konum 6/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ ESP32 (Gerekli, Semantic, 0.12): Yalnızca zayıf bir ilişki var (“Elektrikli yarış aracı için batarya paketi modeli” projen: “Elektrikli yarış aracı için batarya paketi modeli.”)
  - ✗ IoT (Gerekli, Semantic, 0.09): Yalnızca zayıf bir ilişki var (“Elektrikli yarış aracı için batarya paketi modeli” projen: “Elektrikli yarış aracı için batarya paketi modeli.”)
  - ✗ Mikrodenetleyici programlama (Gerekli, Semantic, 0.18): Yalnızca zayıf bir ilişki var (“Elektrikli yarış aracı için batarya paketi modeli” projen: “Takımda Simulink'te hücre eşdeğer devre modeli kurup yarış profili boyunca paket sıcaklığını ve şarj durumunu…”)
  - ✗ PCB tasarımı (Tercih edilen, Semantic, 0.19): Yalnızca zayıf bir ilişki var (“Elektrikli yarış aracı için batarya paketi modeli” projen: “Elektrikli yarış aracı için batarya paketi modeli.”)
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: Mikrodenetleyici programlama eklemek bu ilan için uyumunu artırır.

**4. Z18 Model öngörülü kontrol ile mobil robotta engelden kaçınarak yörünge takibi** — Düşük uyum, puan 20.2 (Gereksinim 0/55 · Profil uyumu 14/30 · Konum 6/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Elektrikli yarış aracı için batarya paketi modeli” projen)
  - ✗ Model öngörülü kontrol (MPC) (Gerekli, Semantic, 0.31): Yalnızca zayıf bir ilişki var (“Elektrikli yarış aracı için batarya paketi modeli” projen: “Takımda Simulink'te hücre eşdeğer devre modeli kurup yarış profili boyunca paket sıcaklığını ve şarj durumunu…”)
  - ✗ ROS (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ C++ (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hareket planlama (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Model öngörülü kontrol (MPC) eklemek bu ilan için uyumunu artırır.
- Öneri: ROS eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.

**5. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 17.6 (Gereksinim 0/55 · Profil uyumu 3/30 · Konum 15/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Python (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Doğal dil işleme (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, Semantic, 0.3): Yalnızca zayıf bir ilişki var (“Çeyrek taşıt süspansiyon modeli” projen: “Taşıt dinamiği dersinde iki serbestlik dereceli süspansiyon modelini MATLAB'da çözüp yay ve sönüm katsayıları…”)
  - ✗ Git (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.

Diğerleri: Z09 16; Z32 11; Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z20 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B04 Zeynep Demirkol

**1. Z10 7xxx serisi alüminyum alaşımlarında ısıl işlem ve korozyon ilişkisi** — Çok uyumlu, puan 96.3 (Gereksinim 51/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 6 becerinin 6'sı sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: Isıl işlem, Metalografi, SEM, XRD, Korozyon ve Sertlik ölçümü
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“7075 alüminyum alaşımında yaşlandırma süresinin sertlik ve korozyona etkisi” projen)
  - ✓ Isıl işlem (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Metalografi (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ SEM (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ XRD (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Korozyon (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Sertlik ölçümü (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Elektrokimya (Tercih edilen, Semantic, 0.06): Yalnızca zayıf bir ilişki var (Sertifikan (Taramalı elektron mikroskobu kullanıcı eğitimi): “Taramalı elektron mikroskobu kullanıcı eğitimi”)
  - ✓ Thermo-Calc (Tercih edilen, Exact, 1): Deneyimin (Lisans araştırma stajyeri, İTÜ Metalurji ve Malzeme Mühendisliği laboratuvarı) içinde geçiyor
- Öneri: Elektrokimya eklemek bu ilan için uyumunu artırır.

**2. Z11 Eklemeli imalatla üretilmiş Ti-6Al-4V numunelerde yorulma davranışı** — Kısmen uyumlu, puan 36.1 (Gereksinim 10/55 · Profil uyumu 22/30 · Konum 4/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin 2'si sende (biri kısmen).
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (Lisans araştırma stajyeri deneyimin)
- Güçlü: Gerekli becerilerden sende olanlar: Mekanik testler (yakın beceriyle)
  - ✗ Yorulma testi (Gerekli, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: Sertlik ölçümü (ikisi de Mekanik testler))
  - ✗ Eklemeli imalat (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Mekanik testler (Gerekli, Ontology, 0.86): Profilinde Sertlik ölçümü var; Sertlik ölçümü, Mekanik testler kapsamında bir beceri
  - ✓ SEM (Tercih edilen, Exact, 1): Profilinde yazılı
  - ~ Sonlu elemanlar analizi (Tercih edilen, Semantic, 0.68): Deneyimin (Lisans araştırma stajyeri, İTÜ Metalurji ve Malzeme Mühendisliği laboratuvarı): “Thermo-Calc ile faz diyagramı hesapları yaptım, alüminyum alaşımlarında çökelme sertleşmesi deneylerinde numu…”
- Öneri: Yorulma testi eklemek bu ilan için uyumunu artırır.
- Öneri: Eklemeli imalat eklemek bu ilan için uyumunu artırır.
- Öneri: Sonlu elemanlar analizi profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**3. Z27 Perovskit güneş hücrelerinde nem ve ısı altında kararlılık ölçümleri** — Düşük uyum, puan 26.4 (Gereksinim 7/55 · Profil uyumu 19/30 · Konum 0/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (Lisans araştırma stajyeri deneyimin)
  - ✗ UV-Vis spektroskopisi (Gerekli, Semantic, 0.17): Yalnızca zayıf bir ilişki var (Sertifikan (Taramalı elektron mikroskobu kullanıcı eğitimi): “Taramalı elektron mikroskobu kullanıcı eğitimi”)
  - ✓ XRD (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Deneysel düzenek kurma (Gerekli, Semantic, 0.28): Yalnızca zayıf bir ilişki var (Deneyimin (Lisans araştırma stajyeri, İTÜ Metalurji ve Malzeme Mühendisliği laboratuvarı): “Thermo-Calc ile faz diyagramı hesapları yaptım, alüminyum alaşımlarında çökelme sertleşmesi deneylerinde numu…”)
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Katı hal fiziği (Tercih edilen, Semantic, 0.13): Yalnızca zayıf bir ilişki var (Deneyimin (Lisans araştırma stajyeri, İTÜ Metalurji ve Malzeme Mühendisliği laboratuvarı): “Thermo-Calc ile faz diyagramı hesapları yaptım, alüminyum alaşımlarında çökelme sertleşmesi deneylerinde numu…”)
- Öneri: UV-Vis spektroskopisi eklemek bu ilan için uyumunu artırır.
- Öneri: Deneysel düzenek kurma eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.

**4. Z12 Elektroeğirme ile hava filtrasyonu için nanolif membran geliştirme** — Düşük uyum, puan 21.1 (Gereksinim 7/55 · Profil uyumu 14/30 · Konum 0/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ Elektroeğirme (Gerekli, Semantic, 0.12): Yalnızca zayıf bir ilişki var (Sertifikan (Taramalı elektron mikroskobu kullanıcı eğitimi): “Taramalı elektron mikroskobu kullanıcı eğitimi”)
  - ✓ SEM (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Tekstil testleri (Gerekli, Semantic, 0.2): Yalnızca zayıf bir ilişki var (“7075 alüminyum alaşımında yaşlandırma süresinin sertlik ve korozyona etkisi” projen: “Farklı yaşlandırma sürelerinde ısıl işlem uygulayıp sertlik ölçümü, metalografi, XRD ve tuz püskürtme testler…”)
  - ✗ FTIR (Tercih edilen, Semantic, 0.22): Yalnızca zayıf bir ilişki var (“7075 alüminyum alaşımında yaşlandırma süresinin sertlik ve korozyona etkisi” projen: “Farklı yaşlandırma sürelerinde ısıl işlem uygulayıp sertlik ölçümü, metalografi, XRD ve tuz püskürtme testler…”)
  - ✗ Polimerler (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Elektroeğirme eklemek bu ilan için uyumunu artırır.
- Öneri: Tekstil testleri eklemek bu ilan için uyumunu artırır.
- Öneri: FTIR eklemek bu ilan için uyumunu artırır.

**5. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 17.2 (Gereksinim 0/55 · Profil uyumu 11/30 · Konum 7/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
  - ✗ ESP32 (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ IoT (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Mikrodenetleyici programlama (Gerekli, Semantic, 0.43): Yalnızca zayıf bir ilişki var (Sertifikan (Taramalı elektron mikroskobu kullanıcı eğitimi): “Taramalı elektron mikroskobu kullanıcı eğitimi”)
  - ✗ PCB tasarımı (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: Mikrodenetleyici programlama eklemek bu ilan için uyumunu artırır.

Diğerleri: Z04 16; Z29 2; Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z19 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z28 başvuramaz; Z30 başvuramaz; Z31 başvuramaz; Z32 başvuramaz

## B05 Ece Sarıgül

**1. Z15 5G için 28 GHz mikroşerit anten dizisi tasarımı** — Çok uyumlu, puan 96.3 (Gereksinim 51/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 2 becerinin 2'si sende, tercih edilen 2 becerinin 2'si sende (biri kısmen).
- Güçlü: Gerekli becerilerin hepsi sende: Anten ve RF tasarımı ve HFSS
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“2,4 GHz mikroşerit yama anten tasarımı” projen)
  - ✓ Anten ve RF tasarımı (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ HFSS (Gerekli, Exact, 1): “2,4 GHz mikroşerit yama anten tasarımı” projen içinde geçiyor
  - ~ CST Studio Suite (Tercih edilen, Ontology, 0.6): Profilinde daha genel olan Anten ve RF tasarımı var
  - ✓ MATLAB (Tercih edilen, Exact, 1): Profilinde yazılı

**2. Z14 Yazılım tanımlı radyo ile bilişsel radyo için spektrum algılama** — Uyumlu, puan 57.2 (Gereksinim 24/55 · Profil uyumu 22/30 · Konum 11/15, ceza ×0.83)

- Gerekli 6 becerinin 5'i sende (biri kısmen), tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerden sende olanlar: Yazılım tanımlı radyo (SDR) (yakın beceriyle), GNU Radio, Sinyal işleme, Python ve Kablosuz haberleşme (yakın beceriyle)
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“RTL-SDR ile FM alıcı” projen)
  - ✓ Yazılım tanımlı radyo (SDR) (Gerekli, Ontology, 0.86): Profilinde GNU Radio var; GNU Radio, Yazılım tanımlı radyo (SDR) kapsamında bir beceri
  - ✓ GNU Radio (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Sinyal işleme (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ~ Kablosuz haberleşme (Gerekli, Ontology, 0.6): Profilinde daha genel olan Haberleşme sistemleri var
  - ✗ Makine öğrenmesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ MATLAB (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ C++ (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.
- Öneri: C++ eklemek bu ilan için uyumunu artırır.

**3. Z13 İletken iplikli örme kumaşla nefes takibi yapan akıllı tişört** — Kısmen uyumlu, puan 37.5 (Gereksinim 5/55 · Profil uyumu 18/30 · Konum 15/15, ceza ×0.25)

- Gerekli 4 becerinin 1'i sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan senin şehrinde: İzmir (Buca); Haftalık ayırabileceğin süre yetiyor
  - ✗ Akıllı tekstiller (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Arduino (Gerekli, Semantic, 0.13): Yalnızca zayıf bir ilişki var (“2,4 GHz mikroşerit yama anten tasarımı” projen: “2,4 GHz mikroşerit yama anten tasarımı.”)
  - ✗ Örme teknolojisi (Gerekli, Semantic, 0.15): Yalnızca zayıf bir ilişki var (“2,4 GHz mikroşerit yama anten tasarımı” projen: “2,4 GHz mikroşerit yama anten tasarımı.”)
  - ✓ Sinyal işleme (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ 3B yazıcı (Tercih edilen, Semantic, 0.03): Yalnızca zayıf bir ilişki var (“2,4 GHz mikroşerit yama anten tasarımı” projen: “2,4 GHz mikroşerit yama anten tasarımı.”)
- Öneri: Akıllı tekstiller eklemek bu ilan için uyumunu artırır.
- Öneri: Arduino eklemek bu ilan için uyumunu artırır.
- Öneri: Örme teknolojisi eklemek bu ilan için uyumunu artırır.

**4. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 21.5 (Gereksinim 4/55 · Profil uyumu 5/30 · Konum 13/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Doğal dil işleme (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, Semantic, 0.14): Yalnızca zayıf bir ilişki var (“2,4 GHz mikroşerit yama anten tasarımı” projen: “2,4 GHz mikroşerit yama anten tasarımı.”)
  - ✗ Git (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.
- Öneri: Büyük dil modelleri (LLM) eklemek bu ilan için uyumunu artırır.

**5. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Düşük uyum, puan 14.9 (Gereksinim 0/55 · Profil uyumu 6/30 · Konum 9/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
  - ✗ Panel veri analizi (Gerekli, Semantic, 0.25): Yalnızca zayıf bir ilişki var (“RTL-SDR ile FM alıcı” projen: “Düşük maliyetli bir SDR alıcı ve GNU Radio akış grafiğiyle FM yayınlarını çözüp spektrumunu Python'da inceled…”)
  - ✗ Stata (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Ekonometri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Panel veri analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Stata eklemek bu ilan için uyumunu artırır.
- Öneri: Ekonometri eklemek bu ilan için uyumunu artırır.

Diğerleri: Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z16 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B06 Bora Kalkan

**1. Z18 Model öngörülü kontrol ile mobil robotta engelden kaçınarak yörünge takibi** — Çok uyumlu, puan 89.3 (Gereksinim 44/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: Gerekli becerilerin hepsi sende: Model öngörülü kontrol (MPC), ROS ve Python
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Mobil robotta yörünge takibi” projen)
  - ✓ Model öngörülü kontrol (MPC) (Gerekli, Exact, 1): “Mobil robotta yörünge takibi” projen içinde geçiyor
  - ✓ ROS (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ C++ (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hareket planlama (Tercih edilen, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: ROS (ikisi de Robotik))
- Öneri: C++ eklemek bu ilan için uyumunu artırır.
- Öneri: Hareket planlama eklemek bu ilan için uyumunu artırır.

**2. Z17 Şişe dolum hattı için PLC ve SCADA tabanlı dijital ikiz** — Uyumlu, puan 70.7 (Gereksinim 35/55 · Profil uyumu 30/30 · Konum 6/15, ceza ×0.83)

- Gerekli 6 becerinin 5'i sende (biri kısmen), tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerden sende olanlar: PLC programlama, Siemens TIA Portal, SCADA, Kontrol sistemleri (yakın beceriyle) ve Simülasyon modelleme (deneyiminden)
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (Otomasyon mühendisi deneyimin)
  - ✓ PLC programlama (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Siemens TIA Portal (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ SCADA (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Kontrol sistemleri (Gerekli, Ontology, 0.86): Profilinde PID ayarı var; PID ayarı, Kontrol sistemleri kapsamında bir beceri
  - ✗ Sensör entegrasyonu (Gerekli, Semantic, 0.35): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
  - ~ Simülasyon modelleme (Gerekli, Semantic, 0.6): “Sıvı seviye deney setinde PID ayarı” projen: “Laboratuvardaki iki tanklı sette sistem tanılama yapıp PID katsayılarını Simulink'te ayarladım ve gerçek sett…”
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ OPC UA (Tercih edilen, Semantic, 0): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
- Öneri: Sensör entegrasyonu eklemek bu ilan için uyumunu artırır.
- Öneri: OPC UA eklemek bu ilan için uyumunu artırır.
- Öneri: Simülasyon modelleme profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**3. Z09 Kamera tabanlı şerit takip yardımcısının gerçek zamanlı uygulaması** — Kısmen uyumlu, puan 46.4 (Gereksinim 6/55 · Profil uyumu 26/30 · Konum 15/15, ceza ×0.33)

- Gerekli 6 becerinin 2'si sende, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Mobil robotta yörünge takibi” projen)
- Güçlü: İlan senin şehrinde: İstanbul (Sarıyer); Haftalık ayırabileceğin süre yetiyor
  - ✗ ADAS (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Bilgisayarla görü (Gerekli, Semantic, 0.21): Yalnızca zayıf bir ilişki var (“Mobil robotta yörünge takibi” projen: “CasADi ile çözüp ROS üzerinden Gazebo'da denedim”)
  - ✗ OpenCV (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ C++ (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ ROS (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Taşıt dinamiği (Tercih edilen, Semantic, 0.11): Yalnızca zayıf bir ilişki var (“Sıvı seviye deney setinde PID ayarı” projen: “Laboratuvardaki iki tanklı sette sistem tanılama yapıp PID katsayılarını Simulink'te ayarladım ve gerçek sett…”)
  - ✗ CAN bus (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ PyTorch (Tercih edilen, Semantic, 0.1): Yalnızca zayıf bir ilişki var (“Mobil robotta yörünge takibi” projen: “Diferansiyel sürüşlü bir robot için model predictive control tabanlı yörünge takip denetleyicisi yazdım;”)
- Öneri: ADAS eklemek bu ilan için uyumunu artırır.
- Öneri: Bilgisayarla görü eklemek bu ilan için uyumunu artırır.
- Öneri: OpenCV eklemek bu ilan için uyumunu artırır.

**4. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 30 (Gereksinim 6/55 · Profil uyumu 17/30 · Konum 7/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende (biri kısmen), tercih edilen 3 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Sıvı seviye deney setinde PID ayarı” projen)
  - ✗ ESP32 (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ IoT (Gerekli, Semantic, 0.05): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Otomasyon mühendisi.”)
  - ~ Mikrodenetleyici programlama (Gerekli, Semantic, 0.7): “Mobil robotta yörünge takibi” projen: “Diferansiyel sürüşlü bir robot için model predictive control tabanlı yörünge takip denetleyicisi yazdım;”
  - ✗ PCB tasarımı (Tercih edilen, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
  - ✗ Su kalitesi ölçümü (Tercih edilen, Semantic, 0.33): Yalnızca zayıf bir ilişki var (“Sıvı seviye deney setinde PID ayarı” projen: “Sıvı seviye deney setinde PID ayarı.”)
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: PCB tasarımı eklemek bu ilan için uyumunu artırır.

**5. Z07 Elektrikli scooter bataryası için batarya yönetim sistemi kartı** — Düşük uyum, puan 26.6 (Gereksinim 0/55 · Profil uyumu 21/30 · Konum 5/15, ceza ×0)

- Gerekli 7 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (eğitimin (Kontrol ve Otomasyon Mühendisliği))
  - ✗ Batarya yönetim sistemleri (Gerekli, Semantic, 0.33): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
  - ✗ STM32 (Gerekli, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
  - ✗ C (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ PCB tasarımı (Gerekli, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
  - ✗ KiCad (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Güç elektroniği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ CAN bus (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ FreeRTOS (Tercih edilen, Semantic, 0.09): Yalnızca zayıf bir ilişki var (Deneyimin (Otomasyon mühendisi, Bir makine imalat firması): “Ambalaj makineleri için Siemens S7-1500 PLC yazılımı ve WinCC SCADA ekranları geliştirdim, sahada devreye alm…”)
  - ✓ MATLAB / Simulink (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Batarya yönetim sistemleri eklemek bu ilan için uyumunu artırır.
- Öneri: STM32 eklemek bu ilan için uyumunu artırır.
- Öneri: C eklemek bu ilan için uyumunu artırır.

Diğerleri: Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z08 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z19 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz; Z32 başvuramaz

## B07 Can Özbilgin

**1. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Çok uyumlu, puan 97.3 (Gereksinim 52/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin 2'si sende (biri kısmen).
- Güçlü: Gerekli becerilerin hepsi sende: Python, Doğal dil işleme ve Hugging Face
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Türkçe haber başlıklarında tık tuzağı tespiti” projen)
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Doğal dil işleme (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Hugging Face (Gerekli, Exact, 1): “Türkçe haber başlıklarında tık tuzağı tespiti” projen içinde geçiyor
  - ~ Büyük dil modelleri (LLM) (Tercih edilen, Ontology, 0.6): Profilinde daha genel olan Doğal dil işleme var
  - ✓ Git (Tercih edilen, Exact, 1): Profilinde yazılı

**2. Z03 Kuyu logu verisinden makine öğrenmesiyle litoloji tahmini** — Kısmen uyumlu, puan 53.7 (Gereksinim 26/55 · Profil uyumu 13/30 · Konum 15/15, ceza ×0.67)

- Gerekli 3 becerinin 2'si sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerden sende olanlar: Python ve Makine öğrenmesi (yakın beceriyle)
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Kuyu logu analizi (Gerekli, Semantic, 0.39): Yalnızca zayıf bir ilişki var (Deneyimin (Veri bilimi stajyeri, Bir e-ticaret şirketi): “Müşteri yorumlarında duygu analizi için veri hazırladım, scikit-learn ile temel modelleri kurup sonuçları SQL…”)
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Makine öğrenmesi (Gerekli, Ontology, 0.89): Profilinde scikit-learn var; scikit-learn, Makine öğrenmesi kapsamında bir beceri
  - ✗ Petrofizik (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ scikit-learn (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Kuyu logu analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Petrofizik eklemek bu ilan için uyumunu artırır.

**3. Z20 Derin öğrenmeyle dokuma kumaşta hata tespiti** — Kısmen uyumlu, puan 51.7 (Gereksinim 26/55 · Profil uyumu 10/30 · Konum 15/15, ceza ×0.67)

- Gerekli 3 becerinin 2'si sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerden sende olanlar: Python ve Derin öğrenme (yakın beceriyle)
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Derin öğrenme (Gerekli, Ontology, 0.91): Profilinde PyTorch var; PyTorch, Derin öğrenme kapsamında bir beceri
  - ✗ Bilgisayarla görü (Gerekli, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: Doğal dil işleme (ikisi de Yapay zeka))
  - ✓ PyTorch (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ Dokuma teknolojisi (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Bilgisayarla görü eklemek bu ilan için uyumunu artırır.
- Öneri: Dokuma teknolojisi eklemek bu ilan için uyumunu artırır.

**4. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Düşük uyum, puan 24.3 (Gereksinim 0/55 · Profil uyumu 10/30 · Konum 14/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
  - ✗ Panel veri analizi (Gerekli, Semantic, 0.5): Yalnızca zayıf bir ilişki var (Deneyimin (Veri bilimi stajyeri, Bir e-ticaret şirketi): “Müşteri yorumlarında duygu analizi için veri hazırladım, scikit-learn ile temel modelleri kurup sonuçları SQL…”)
  - ✗ Stata (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Ekonometri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Panel veri analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Stata eklemek bu ilan için uyumunu artırır.
- Öneri: Ekonometri eklemek bu ilan için uyumunu artırır.

**5. Z01 Linyit açık ocağında basamak şevlerinin duraylılık analizi** — Düşük uyum, puan 7.8 (Gereksinim 0/55 · Profil uyumu 7/30 · Konum 1/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin 2'si sende (biri kısmen).
  - ✗ Kaya mekaniği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Açık ocak madenciliği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ~ Sonlu elemanlar analizi (Tercih edilen, Semantic, 0.52): Deneyimin (Veri bilimi stajyeri, Bir e-ticaret şirketi): “Müşteri yorumlarında duygu analizi için veri hazırladım, scikit-learn ile temel modelleri kurup sonuçları SQL…”
  - ✗ Surpac (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Kaya mekaniği eklemek bu ilan için uyumunu artırır.
- Öneri: Açık ocak madenciliği eklemek bu ilan için uyumunu artırır.
- Öneri: Surpac eklemek bu ilan için uyumunu artırır.

Diğerleri: Z02 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z16 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B08 Mehmet Ali Gürsoy

**1. Z21 Karbon fiber İHA kol yapısının sonlu elemanlar analizi ve deneysel doğrulama** — Uyumlu, puan 58.4 (Gereksinim 22/55 · Profil uyumu 24/30 · Konum 12/15, ceza ×0.67)

- Gerekli 3 becerinin 2'si sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Kompozit braket tasarımı” projen)
- Güçlü: Gerekli becerilerden sende olanlar: Sonlu elemanlar analizi ve Abaqus
  - ✓ Sonlu elemanlar analizi (Gerekli, Exact, 1): “Kompozit braket tasarımı” projen içinde geçiyor
  - ✓ Abaqus (Gerekli, Exact, 1): “Kompozit braket tasarımı” projen içinde geçiyor
  - ✗ Kompozit malzemeler (Gerekli, Semantic, 0.49): Yalnızca zayıf bir ilişki var (“Kompozit braket tasarımı” projen: “Kompozit braket tasarımı.”)
  - ✓ SolidWorks (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Kompozit malzemeler eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.

**2. Z23 Gemi direnci için CFD ile tekne formu optimizasyonu** — Kısmen uyumlu, puan 37.3 (Gereksinim 17/55 · Profil uyumu 11/30 · Konum 9/15)

- Gerekli 3 becerinin 3'ü sende (ikisi kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: Gerekli becerilerin hepsi sende: Hesaplamalı akışkanlar dinamiği (CFD) (yakın beceriyle), OpenFOAM (yakın beceriyle) ve Gemi hidrodinamiği (yakın beceriyle)
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Kanatlı ısı değiştiricide sayısal analiz” projen)
  - ✓ Hesaplamalı akışkanlar dinamiği (CFD) (Gerekli, Ontology, 0.89): Profilinde ANSYS var; ANSYS, Hesaplamalı akışkanlar dinamiği (CFD) kapsamında bir beceri
  - ~ OpenFOAM (Gerekli, Ontology, 0.6): Profilinde daha genel olan Akışkanlar mekaniği var
  - ~ Gemi hidrodinamiği (Gerekli, Ontology, 0.6): Profilinde daha genel olan Akışkanlar mekaniği var
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Linux (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Linux eklemek bu ilan için uyumunu artırır.

**3. Z11 Eklemeli imalatla üretilmiş Ti-6Al-4V numunelerde yorulma davranışı** — Düşük uyum, puan 22.5 (Gereksinim 4/55 · Profil uyumu 8/30 · Konum 10/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende (biri kısmen), tercih edilen 2 becerinin 1'i sende.
  - ✗ Yorulma testi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Eklemeli imalat (Gerekli, Semantic, 0.22): Yalnızca zayıf bir ilişki var (“Kompozit braket tasarımı” projen: “Karbon fiber bir montaj braketinin finite element analysis'ini Abaqus'ta yaptım, katman dizilimini değiştirer…”)
  - ~ Mekanik testler (Gerekli, Semantic, 0.52): “Kompozit braket tasarımı” projen: “Karbon fiber bir montaj braketinin finite element analysis'ini Abaqus'ta yaptım, katman dizilimini değiştirer…”
  - ✗ SEM (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Sonlu elemanlar analizi (Tercih edilen, Exact, 1): “Kompozit braket tasarımı” projen içinde geçiyor
- Öneri: Yorulma testi eklemek bu ilan için uyumunu artırır.
- Öneri: Eklemeli imalat eklemek bu ilan için uyumunu artırır.
- Öneri: SEM eklemek bu ilan için uyumunu artırır.

**4. Z08 Elektrikli araç batarya paketinin ısıl modeli ve soğutma stratejisi** — Düşük uyum, puan 17 (Gereksinim 3/55 · Profil uyumu 10/30 · Konum 4/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ MATLAB / Simulink (Gerekli, Semantic, 0.08): Yalnızca zayıf bir ilişki var (“Kanatlı ısı değiştiricide sayısal analiz” projen: “Kanatlı ısı değiştiricide sayısal analiz.”)
  - ✗ Elektrikli araçlar (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Isı transferi (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Batarya yönetim sistemleri (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ GT-SUITE (Tercih edilen, Semantic, 0.05): Yalnızca zayıf bir ilişki var (“Kompozit braket tasarımı” projen: “Kompozit braket tasarımı.”)
- Öneri: MATLAB / Simulink eklemek bu ilan için uyumunu artırır.
- Öneri: Elektrikli araçlar eklemek bu ilan için uyumunu artırır.
- Öneri: Batarya yönetim sistemleri eklemek bu ilan için uyumunu artırır.

**5. Z05 Sanayi tesisi çatısı için güneş enerjisi ve batarya depolama fizibilitesi** — Düşük uyum, puan 15 (Gereksinim 0/55 · Profil uyumu 5/30 · Konum 10/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
  - ✗ Güneş enerjisi sistemleri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ PVsyst (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ HOMER Pro (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Enerji depolama sistemleri (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Excel (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Güneş enerjisi sistemleri eklemek bu ilan için uyumunu artırır.
- Öneri: PVsyst eklemek bu ilan için uyumunu artırır.
- Öneri: HOMER Pro eklemek bu ilan için uyumunu artırır.

Diğerleri: Z19 13; Z16 11; Z32 10; Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z22 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B09 Oğuzhan Erdem

**1. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Çok uyumlu, puan 79.7 (Gereksinim 38/55 · Profil uyumu 30/30 · Konum 11/15)

- Gerekli 3 becerinin 3'ü sende (biri kısmen), tercih edilen 3 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: ESP32, IoT (deneyiminden) ve Mikrodenetleyici programlama
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“ESP32 ile sera izleme düğümü” projen)
  - ✓ ESP32 (Gerekli, Exact, 1): Profilinde yazılı
  - ~ IoT (Gerekli, Semantic, 0.63): “ESP32 ile sera izleme düğümü” projen: “Sıcaklık ve nem verisini Wi-Fi üzerinden sunucuya gönderen düşük güçlü bir düğüm yaptım”
  - ✓ Mikrodenetleyici programlama (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ PCB tasarımı (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Su kalitesi ölçümü eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: IoT profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**2. Z07 Elektrikli scooter bataryası için batarya yönetim sistemi kartı** — Çok uyumlu, puan 76.9 (Gereksinim 35/55 · Profil uyumu 28/30 · Konum 14/15, ceza ×0.86)

- Gerekli 7 becerinin 6'sı sende (biri kısmen), tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerden sende olanlar: Batarya yönetim sistemleri (deneyiminden), STM32, C, PCB tasarımı, KiCad ve Güç elektroniği
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen)
  - ~ Batarya yönetim sistemleri (Gerekli, Semantic, 0.7): “Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “Lityum iyon pil için 4 hücreli aktif dengeleyici kart.”
  - ✓ STM32 (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ C (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ PCB tasarımı (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ KiCad (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Güç elektroniği (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ CAN bus (Gerekli, Semantic, 0.02): Yalnızca zayıf bir ilişki var (“ESP32 ile sera izleme düğümü” projen: “ESP32 ile sera izleme düğümü.”)
  - ✓ FreeRTOS (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ MATLAB / Simulink (Tercih edilen, Semantic, 0.16): Yalnızca zayıf bir ilişki var (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “Hücre gerilimlerini ölçüp dengeleme yapan kartı KiCad'de tasarladım, yazılımını STM32 üzerinde yazdım;”)
- Öneri: CAN bus eklemek bu ilan için uyumunu artırır.
- Öneri: MATLAB / Simulink eklemek bu ilan için uyumunu artırır.
- Öneri: Batarya yönetim sistemleri profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**3. Z17 Şişe dolum hattı için PLC ve SCADA tabanlı dijital ikiz** — Düşük uyum, puan 34.6 (Gereksinim 1/55 · Profil uyumu 18/30 · Konum 15/15, ceza ×0.17)

- Gerekli 6 becerinin 1'i sende (biri kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan senin şehrinde: Kocaeli (Gebze); Haftalık ayırabileceğin süre yetiyor
  - ✗ PLC programlama (Gerekli, Semantic, 0.24): Yalnızca zayıf bir ilişki var (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “Hücre gerilimlerini ölçüp dengeleme yapan kartı KiCad'de tasarladım, yazılımını STM32 üzerinde yazdım;”)
  - ✗ Siemens TIA Portal (Gerekli, Semantic, 0.08): Yalnızca zayıf bir ilişki var (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “Hücre gerilimlerini ölçüp dengeleme yapan kartı KiCad'de tasarladım, yazılımını STM32 üzerinde yazdım;”)
  - ✗ SCADA (Gerekli, Semantic, 0.09): Yalnızca zayıf bir ilişki var (“ESP32 ile sera izleme düğümü” projen: “ESP32 ile sera izleme düğümü.”)
  - ✗ Kontrol sistemleri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ~ Sensör entegrasyonu (Gerekli, Semantic, 0.7): “ESP32 ile sera izleme düğümü” projen: “ESP32 ile sera izleme düğümü.”
  - ✗ Simülasyon modelleme (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ OPC UA (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: PLC programlama eklemek bu ilan için uyumunu artırır.
- Öneri: Siemens TIA Portal eklemek bu ilan için uyumunu artırır.
- Öneri: SCADA eklemek bu ilan için uyumunu artırır.

**4. Z05 Sanayi tesisi çatısı için güneş enerjisi ve batarya depolama fizibilitesi** — Düşük uyum, puan 29.8 (Gereksinim 0/55 · Profil uyumu 15/30 · Konum 15/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ Güneş enerjisi sistemleri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ PVsyst (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ HOMER Pro (Tercih edilen, Semantic, 0.08): Yalnızca zayıf bir ilişki var (“ESP32 ile sera izleme düğümü” projen: “ESP32 ile sera izleme düğümü.”)
  - ✗ Enerji depolama sistemleri (Tercih edilen, Semantic, 0.14): Yalnızca zayıf bir ilişki var (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “Lityum iyon pil için 4 hücreli aktif dengeleyici kart.”)
  - ✗ Excel (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Güneş enerjisi sistemleri eklemek bu ilan için uyumunu artırır.
- Öneri: PVsyst eklemek bu ilan için uyumunu artırır.
- Öneri: HOMER Pro eklemek bu ilan için uyumunu artırır.

**5. Z15 5G için 28 GHz mikroşerit anten dizisi tasarımı** — Düşük uyum, puan 27.6 (Gereksinim 0/55 · Profil uyumu 13/30 · Konum 15/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Anten ve RF tasarımı (Gerekli, Semantic, 0.29): Yalnızca zayıf bir ilişki var (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “sıcaklık ve aşırı akım korumasını da ekledim”)
  - ✗ HFSS (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ CST Studio Suite (Tercih edilen, Semantic, 0.09): Yalnızca zayıf bir ilişki var (“Lityum iyon pil için 4 hücreli aktif dengeleyici kart” projen: “Hücre gerilimlerini ölçüp dengeleme yapan kartı KiCad'de tasarladım, yazılımını STM32 üzerinde yazdım;”)
  - ✗ MATLAB (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Anten ve RF tasarımı eklemek bu ilan için uyumunu artırır.
- Öneri: HFSS eklemek bu ilan için uyumunu artırır.
- Öneri: CST Studio Suite eklemek bu ilan için uyumunu artırır.

Diğerleri: Z13 25; Z32 19; Z20 18; Z19 17; Z29 5; Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z06 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z14 başvuramaz; Z18 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B10 Gizem Akbaş

**1. Z22 Betonarme binalarda ivme kayıtlarıyla deprem sonrası hızlı hasar tahmini** — Uyumlu, puan 74.5 (Gereksinim 29/55 · Profil uyumu 30/30 · Konum 15/15, ceza ×0.71)

- Gerekli 7 becerinin 5'i sende, tercih edilen 2 becerinin 2'si sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: Gerekli becerilerden sende olanlar: Deprem mühendisliği, Yapı sağlığı izleme, OpenSees, Python ve Betonarme tasarım
  - ✓ Deprem mühendisliği (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Yapı sağlığı izleme (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ OpenSees (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Sinyal işleme (Gerekli, Semantic, 0): Yalnızca zayıf bir ilişki var (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz.”)
  - ✓ Betonarme tasarım (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Makine öğrenmesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ SAP2000 (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✓ ETABS (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Sinyal işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.

**2. Z02 Mikrotremor ölçümleriyle ilçe ölçeğinde zemin hakim periyodu haritası** — Kısmen uyumlu, puan 50.1 (Gereksinim 8/55 · Profil uyumu 27/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan senin şehrinde: İstanbul (Avcılar); Haftalık ayırabileceğin süre yetiyor
  - ✗ Mikrotremor ölçümleri (Gerekli, Semantic, 0.4): Yalnızca zayıf bir ilişki var (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “OpenSees'te beş katlı bir çerçeve modelleyip 2023 depremlerinin kayıtlarıyla analiz ettim, göreli kat öteleme…”)
  - ✗ Jeofizik yöntemler (Gerekli, Semantic, 0.32): Yalnızca zayıf bir ilişki var (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “OpenSees'te beş katlı bir çerçeve modelleyip 2023 depremlerinin kayıtlarıyla analiz ettim, göreli kat öteleme…”)
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Geopsy (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Mikrotremor ölçümleri eklemek bu ilan için uyumunu artırır.
- Öneri: Jeofizik yöntemler eklemek bu ilan için uyumunu artırır.
- Öneri: Geopsy eklemek bu ilan için uyumunu artırır.

**3. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 20.9 (Gereksinim 0/55 · Profil uyumu 14/30 · Konum 7/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ ESP32 (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ IoT (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Mikrodenetleyici programlama (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ PCB tasarımı (Tercih edilen, Semantic, 0.14): Yalnızca zayıf bir ilişki var (Deneyimin (Statik proje mühendisi, Bir yapı tasarım ofisi): “Statik proje mühendisi.”)
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: Mikrodenetleyici programlama eklemek bu ilan için uyumunu artırır.

**4. Z01 Linyit açık ocağında basamak şevlerinin duraylılık analizi** — Düşük uyum, puan 25.7 (Gereksinim 0/55 · Profil uyumu 24/30 · Konum 2/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin 2'si sende (biri kısmen).
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen)
  - ✗ Kaya mekaniği (Gerekli, Semantic, 0.32): Yalnızca zayıf bir ilişki var (Deneyimin (Statik proje mühendisi, Bir yapı tasarım ofisi): “Statik proje mühendisi.”)
  - ✗ Açık ocak madenciliği (Gerekli, Semantic, 0.02): Yalnızca zayıf bir ilişki var (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “OpenSees'te beş katlı bir çerçeve modelleyip 2023 depremlerinin kayıtlarıyla analiz ettim, göreli kat öteleme…”)
  - ~ Sonlu elemanlar analizi (Tercih edilen, Semantic, 0.56): “Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz.”
  - ✗ Surpac (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Kaya mekaniği eklemek bu ilan için uyumunu artırır.
- Öneri: Açık ocak madenciliği eklemek bu ilan için uyumunu artırır.
- Öneri: Surpac eklemek bu ilan için uyumunu artırır.

**5. Z03 Kuyu logu verisinden makine öğrenmesiyle litoloji tahmini** — Düşük uyum, puan 42.1 (Gereksinim 7/55 · Profil uyumu 20/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Kuyu logu analizi (Gerekli, Semantic, 0.43): Yalnızca zayıf bir ilişki var (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz.”)
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Makine öğrenmesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Petrofizik (Tercih edilen, Semantic, 0.03): Yalnızca zayıf bir ilişki var (Deneyimin (Statik proje mühendisi, Bir yapı tasarım ofisi): “Statik proje mühendisi.”)
  - ✗ scikit-learn (Tercih edilen, Semantic, 0.33): Yalnızca zayıf bir ilişki var (“Betonarme çerçevede doğrusal olmayan zaman tanım alanında analiz” projen: “OpenSees'te beş katlı bir çerçeve modelleyip 2023 depremlerinin kayıtlarıyla analiz ettim, göreli kat öteleme…”)
- Öneri: Kuyu logu analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.
- Öneri: Petrofizik eklemek bu ilan için uyumunu artırır.

Diğerleri: Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z19 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz; Z32 başvuramaz

## B11 Deniz Oral

**1. Z02 Mikrotremor ölçümleriyle ilçe ölçeğinde zemin hakim periyodu haritası** — Çok uyumlu, puan 76.8 (Gereksinim 38/55 · Profil uyumu 26/30 · Konum 13/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: Gerekli becerilerin hepsi sende: Mikrotremor ölçümleri, Jeofizik yöntemler ve Python
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“HVSR yöntemiyle zemin hakim periyodu kestirimi” projen)
  - ✓ Mikrotremor ölçümleri (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Jeofizik yöntemler (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Geopsy (Tercih edilen, Semantic, 0.27): Yalnızca zayıf bir ilişki var (Deneyimin (Saha asistanı, Bölüm araştırma grubu): “Avrupa yakasında tek istasyon mikrotremor ölçümlerine katıldım, kayıtları ObsPy ile ön işledim”)
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Geopsy eklemek bu ilan için uyumunu artırır.
- Öneri: QGIS eklemek bu ilan için uyumunu artırır.

**2. Z03 Kuyu logu verisinden makine öğrenmesiyle litoloji tahmini** — Kısmen uyumlu, puan 36.8 (Gereksinim 7/55 · Profil uyumu 15/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Kuyu logu analizi (Gerekli, Semantic, 0.27): Yalnızca zayıf bir ilişki var (“HVSR yöntemiyle zemin hakim periyodu kestirimi” projen: “Otuz noktadaki mikrotremor kayıtlarından H/V oranlarını hesaplayıp hakim periyot haritası çıkardım”)
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Makine öğrenmesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Petrofizik (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ scikit-learn (Tercih edilen, Semantic, 0.31): Yalnızca zayıf bir ilişki var (Profilinde yazılı (ObsPy): “ObsPy”)
- Öneri: Kuyu logu analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.
- Öneri: Petrofizik eklemek bu ilan için uyumunu artırır.

**3. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 26.1 (Gereksinim 6/55 · Profil uyumu 5/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Doğal dil işleme (Gerekli, Semantic, 0.16): Yalnızca zayıf bir ilişki var (Profilinde yazılı (ObsPy): “ObsPy”)
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, Semantic, 0.25): Yalnızca zayıf bir ilişki var (Profilinde yazılı (ObsPy): “ObsPy”)
  - ✗ Git (Tercih edilen, Semantic, 0.25): Yalnızca zayıf bir ilişki var (Profilinde yazılı (ObsPy): “ObsPy”)
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.
- Öneri: Büyük dil modelleri (LLM) eklemek bu ilan için uyumunu artırır.

**4. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Düşük uyum, puan 25.5 (Gereksinim 0/55 · Profil uyumu 14/30 · Konum 11/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ Panel veri analizi (Gerekli, Semantic, 0.29): Yalnızca zayıf bir ilişki var (“HVSR yöntemiyle zemin hakim periyodu kestirimi” projen: “Otuz noktadaki mikrotremor kayıtlarından H/V oranlarını hesaplayıp hakim periyot haritası çıkardım”)
  - ✗ Stata (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Ekonometri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Panel veri analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Stata eklemek bu ilan için uyumunu artırır.
- Öneri: Ekonometri eklemek bu ilan için uyumunu artırır.

**5. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 23.2 (Gereksinim 0/55 · Profil uyumu 17/30 · Konum 7/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ ESP32 (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ IoT (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Mikrodenetleyici programlama (Gerekli, Semantic, 0.13): Yalnızca zayıf bir ilişki var (Deneyimin (Saha asistanı, Bölüm araştırma grubu): “Avrupa yakasında tek istasyon mikrotremor ölçümlerine katıldım, kayıtları ObsPy ile ön işledim”)
  - ✗ PCB tasarımı (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: Mikrodenetleyici programlama eklemek bu ilan için uyumunu artırır.

Diğerleri: Z01 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

## B12 Buse Kaplan

**1. Z12 Elektroeğirme ile hava filtrasyonu için nanolif membran geliştirme** — Çok uyumlu, puan 93.6 (Gereksinim 49/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: Elektroeğirme, SEM ve Tekstil testleri
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen)
  - ✓ Elektroeğirme (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ SEM (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Tekstil testleri (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ FTIR (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ Polimerler (Tercih edilen, Semantic, 0.07): Yalnızca zayıf bir ilişki var (“PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen: “PAN nanolif yüzeylerin elektroeğirmeyle üretimi.”)
- Öneri: Polimerler eklemek bu ilan için uyumunu artırır.

**2. Z01 Linyit açık ocağında basamak şevlerinin duraylılık analizi** — Düşük uyum, puan 11.9 (Gereksinim 0/55 · Profil uyumu 7/30 · Konum 5/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin 1'i sende (biri kısmen).
  - ✗ Kaya mekaniği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Açık ocak madenciliği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ~ Sonlu elemanlar analizi (Tercih edilen, Semantic, 0.5): “PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen: “Çözelti konsantrasyonunun lif çapına etkisini inceledim, lif morfolojisini SEM ile, kimyasal yapıyı FTIR ile…”
  - ✗ Surpac (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Kaya mekaniği eklemek bu ilan için uyumunu artırır.
- Öneri: Açık ocak madenciliği eklemek bu ilan için uyumunu artırır.
- Öneri: Surpac eklemek bu ilan için uyumunu artırır.

**3. Z02 Mikrotremor ölçümleriyle ilçe ölçeğinde zemin hakim periyodu haritası** — Düşük uyum, puan 9.5 (Gereksinim 0/55 · Profil uyumu 8/30 · Konum 1/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
  - ✗ Mikrotremor ölçümleri (Gerekli, Semantic, 0.19): Yalnızca zayıf bir ilişki var (“PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen: “Çözelti konsantrasyonunun lif çapına etkisini inceledim, lif morfolojisini SEM ile, kimyasal yapıyı FTIR ile…”)
  - ✗ Jeofizik yöntemler (Gerekli, Semantic, 0.1): Yalnızca zayıf bir ilişki var (“PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen: “Çözelti konsantrasyonunun lif çapına etkisini inceledim, lif morfolojisini SEM ile, kimyasal yapıyı FTIR ile…”)
  - ✗ Python (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Geopsy (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Mikrotremor ölçümleri eklemek bu ilan için uyumunu artırır.
- Öneri: Jeofizik yöntemler eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.

**4. Z03 Kuyu logu verisinden makine öğrenmesiyle litoloji tahmini** — Düşük uyum, puan 26.5 (Gereksinim 3/55 · Profil uyumu 9/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende (biri kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ~ Kuyu logu analizi (Gerekli, Semantic, 0.55): “PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen: “Çözelti konsantrasyonunun lif çapına etkisini inceledim, lif morfolojisini SEM ile, kimyasal yapıyı FTIR ile…”
  - ✗ Python (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Makine öğrenmesi (Gerekli, Semantic, 0.01): Yalnızca zayıf bir ilişki var (“İletken iplikle basınç algılayan eldiven” projen: “Gümüş kaplı iplikle örülmüş parmak uçlarındaki direnç değişimini Arduino ile okuyup basit bir akıllı tekstil…”)
  - ✗ Petrofizik (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ scikit-learn (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.
- Öneri: Petrofizik eklemek bu ilan için uyumunu artırır.

**5. Z04 Düşük tenörlü bakır cevherinde flotasyon koşullarının optimizasyonu** — Düşük uyum, puan 17.6 (Gereksinim 0/55 · Profil uyumu 17/30 · Konum 0/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ Cevher hazırlama (Gerekli, Semantic, 0.26): Yalnızca zayıf bir ilişki var (“PAN nanolif yüzeylerin elektroeğirmeyle üretimi” projen: “Çözelti konsantrasyonunun lif çapına etkisini inceledim, lif morfolojisini SEM ile, kimyasal yapıyı FTIR ile…”)
  - ✗ Flotasyon (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Deney tasarımı (Gerekli, Semantic, 0.11): Yalnızca zayıf bir ilişki var (Deneyimin (Laboratuvar stajyeri, Bir denim fabrikasının kalite laboratuvarı): “Kumaşlarda renk haslığı, yırtılma ve boncuklanma testlerini standartlara göre yaptım”)
  - ✗ XRD (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Minitab (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Cevher hazırlama eklemek bu ilan için uyumunu artırır.
- Öneri: Flotasyon eklemek bu ilan için uyumunu artırır.
- Öneri: Deney tasarımı eklemek bu ilan için uyumunu artırır.

Diğerleri: Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z16 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z19 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz; Z32 başvuramaz

## B13 Merve Çağlayan

**1. Z24 Kuraklık stresi altında buğdayda aday genlerin ifade analizi** — Çok uyumlu, puan 87.5 (Gereksinim 50/55 · Profil uyumu 22/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende (biri kısmen), tercih edilen 1 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: qPCR, RNA izolasyonu (deneyiminden) ve Jel elektroforezi
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Açık veri setinde diferansiyel gen ifadesi analizi” projen)
  - ✓ qPCR (Gerekli, Exact, 1): Profilinde yazılı
  - ~ RNA izolasyonu (Gerekli, Semantic, 0.7): “Açık veri setinde diferansiyel gen ifadesi analizi” projen: “GEO'dan aldığım RNA-seq sayım verisini Bioconductor paketlerinden DESeq2 ile analiz edip yolak zenginleştirme…”
  - ✓ Jel elektroforezi (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ R (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: RNA izolasyonu profilinde dolaylı geçiyor; biliyorsan becerilerine açıkça eklemen uyumunu artırır.

**2. Z25 Kolorektal kanser hücre hatlarında ilaç direncinin transkriptom düzeyinde incelenmesi** — Çok uyumlu, puan 81 (Gereksinim 36/55 · Profil uyumu 30/30 · Konum 15/15, ceza ×0.83)

- Gerekli 6 becerinin 5'i sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerden sende olanlar: RNA-seq analizi, R, Bioconductor, Hücre kültürü ve qPCR
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (Araştırma asistanı deneyimin)
  - ✓ RNA-seq analizi (Gerekli, Exact, 1): “Açık veri setinde diferansiyel gen ifadesi analizi” projen içinde geçiyor
  - ✓ R (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Bioconductor (Gerekli, Exact, 1): “Açık veri setinde diferansiyel gen ifadesi analizi” projen içinde geçiyor
  - ✓ Hücre kültürü (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ qPCR (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Linux (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Western blot (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Linux eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.

**3. Z29 Hava kirliliği ile çocuklarda astım acil başvuruları arasındaki ilişki** — Düşük uyum, puan 18 (Gereksinim 9/55 · Profil uyumu 8/30 · Konum 0/15, ceza ×0.5)

- Gerekli 4 becerinin 2'si sende (biri kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
  - ~ Zaman serisi analizi (Gerekli, Semantic, 0.66): “Açık veri setinde diferansiyel gen ifadesi analizi” projen: “Açık veri setinde diferansiyel gen ifadesi analizi.”
  - ✓ R (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Epidemiyolojik yöntemler (Gerekli, Semantic, 0.04): Yalnızca zayıf bir ilişki var (Deneyimin (Araştırma asistanı, Ege Üniversitesi hücre biyolojisi laboratuvarı): “Meme kanseri hücre hatlarında hücre kültürü yürütüyor, qPCR ve Western blot deneylerini yapıyorum”)
  - ✗ Hava kalitesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Epidemiyolojik yöntemler eklemek bu ilan için uyumunu artırır.
- Öneri: Hava kalitesi eklemek bu ilan için uyumunu artırır.
- Öneri: Python eklemek bu ilan için uyumunu artırır.

**4. Z16 Göletlerde su kalitesi izleme için LoRa tabanlı IoT düğümü** — Düşük uyum, puan 16.5 (Gereksinim 0/55 · Profil uyumu 15/30 · Konum 1/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ ESP32 (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ IoT (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Mikrodenetleyici programlama (Gerekli, Semantic, 0.15): Yalnızca zayıf bir ilişki var (“Açık veri setinde diferansiyel gen ifadesi analizi” projen: “GEO'dan aldığım RNA-seq sayım verisini Bioconductor paketlerinden DESeq2 ile analiz edip yolak zenginleştirme…”)
  - ✗ PCB tasarımı (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Su kalitesi ölçümü (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: ESP32 eklemek bu ilan için uyumunu artırır.
- Öneri: IoT eklemek bu ilan için uyumunu artırır.
- Öneri: Mikrodenetleyici programlama eklemek bu ilan için uyumunu artırır.

**5. Z26 Kıyı sedimanlarında mikroplastiklerin spektroskopik tanımlanması** — Düşük uyum, puan 15.1 (Gereksinim 0/55 · Profil uyumu 15/30 · Konum 0/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin 1'i sende.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (Araştırma asistanı deneyimin)
  - ✗ FTIR (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Raman spektroskopisi (Gerekli, Semantic, 0.01): Yalnızca zayıf bir ilişki var (“Açık veri setinde diferansiyel gen ifadesi analizi” projen: “Açık veri setinde diferansiyel gen ifadesi analizi.”)
  - ✗ Numune hazırlama (Gerekli, Semantic, 0.46): Yalnızca zayıf bir ilişki var (Deneyimin (Araştırma asistanı, Ege Üniversitesi hücre biyolojisi laboratuvarı): “Meme kanseri hücre hatlarında hücre kültürü yürütüyor, qPCR ve Western blot deneylerini yapıyorum”)
  - ✗ Mikroskopi (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ R (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: FTIR eklemek bu ilan için uyumunu artırır.
- Öneri: Raman spektroskopisi eklemek bu ilan için uyumunu artırır.
- Öneri: Numune hazırlama eklemek bu ilan için uyumunu artırır.

Diğerleri: Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z19 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z30 başvuramaz; Z31 başvuramaz; Z32 başvuramaz

## B14 Hatice Yurdakul

**1. Z28 Üniversite öğrencilerinde uyku kalitesi ve ekran süresi: kesitsel çalışma** — Çok uyumlu, puan 85.2 (Gereksinim 48/55 · Profil uyumu 22/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: Anket tasarımı, SPSS ve Epidemiyolojik yöntemler
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projen)
  - ✓ Anket tasarımı (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ SPSS (Gerekli, Exact, 1): “Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projende kullanmışsın
  - ✓ Epidemiyolojik yöntemler (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Lojistik regresyon (Tercih edilen, Exact, 1): Profilinde yazılı
  - ✗ Etik kurul başvurusu (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Etik kurul başvurusu eklemek bu ilan için uyumunu artırır.

**2. Z31 Sağlık çalışanlarında tükenmişlik için kısa ölçek geliştirme** — Kısmen uyumlu, puan 45.9 (Gereksinim 14/55 · Profil uyumu 17/30 · Konum 15/15, ceza ×0.5)

- Gerekli 4 becerinin 2'si sende (biri kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Ölçek geliştirme (Gerekli, Semantic, 0.43): Yalnızca zayıf bir ilişki var (“Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projen: “Kesitsel bir çalışmada anket formunu hazırladım, örneklem hesabını yaptım, SPSS'te lojistik regresyonla anali…”)
  - ✗ Psikometri (Gerekli, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
  - ~ Faktör analizi (Gerekli, Semantic, 0.56): “Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projen: “Kesitsel bir çalışmada anket formunu hazırladım, örneklem hesabını yaptım, SPSS'te lojistik regresyonla anali…”
  - ✓ SPSS (Gerekli, Exact, 1): “Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projende kullanmışsın
  - ✗ AMOS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ R (Tercih edilen, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: SPSS (ikisi de İstatistik yazılımları))
- Öneri: Ölçek geliştirme eklemek bu ilan için uyumunu artırır.
- Öneri: Psikometri eklemek bu ilan için uyumunu artırır.
- Öneri: AMOS eklemek bu ilan için uyumunu artırır.

**3. Z29 Hava kirliliği ile çocuklarda astım acil başvuruları arasındaki ilişki** — Kısmen uyumlu, puan 40 (Gereksinim 5/55 · Profil uyumu 20/30 · Konum 15/15, ceza ×0.25)

- Gerekli 4 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projen)
- Güçlü: İlan senin şehrinde: Ankara (Çankaya); Haftalık ayırabileceğin süre yetiyor
  - ✗ Zaman serisi analizi (Gerekli, Semantic, 0.37): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
  - ✗ R (Gerekli, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: SPSS (ikisi de İstatistik yazılımları))
  - ✓ Epidemiyolojik yöntemler (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Hava kalitesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Zaman serisi analizi eklemek bu ilan için uyumunu artırır.
- Öneri: R eklemek bu ilan için uyumunu artırır.
- Öneri: Hava kalitesi eklemek bu ilan için uyumunu artırır.

**4. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 29.4 (Gereksinim 0/55 · Profil uyumu 14/30 · Konum 15/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✗ Python (Gerekli, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
  - ✗ Doğal dil işleme (Gerekli, Semantic, 0.15): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, Semantic, 0.46): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
  - ✗ Git (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.

**5. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Düşük uyum, puan 29.4 (Gereksinim 5/55 · Profil uyumu 12/30 · Konum 13/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende (biri kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ~ Panel veri analizi (Gerekli, Semantic, 0.7): “Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projen: “Kesitsel bir çalışmada anket formunu hazırladım, örneklem hesabını yaptım, SPSS'te lojistik regresyonla anali…”
  - ✗ Stata (Gerekli, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: SPSS (ikisi de İstatistik yazılımları))
  - ✗ Ekonometri (Gerekli, Semantic, 0.02): Yalnızca zayıf bir ilişki var (“Lise öğrencilerinde sigara kullanımı ve ilişkili etmenler” projen: “Kesitsel bir çalışmada anket formunu hazırladım, örneklem hesabını yaptım, SPSS'te lojistik regresyonla anali…”)
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, Semantic, 0.29): Yalnızca zayıf bir ilişki var (Profilinde yazılı (SPSS Statistics): “SPSS Statistics”)
- Öneri: Stata eklemek bu ilan için uyumunu artırır.
- Öneri: Ekonometri eklemek bu ilan için uyumunu artırır.
- Öneri: QGIS eklemek bu ilan için uyumunu artırır.

Diğerleri: Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z16 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z30 başvuramaz

## B15 Yağmur Ateş

**1. Z30 Kısa video kullanımının sürekli dikkat performansına etkisi** — Uyumlu, puan 58.3 (Gereksinim 31/55 · Profil uyumu 17/30 · Konum 11/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: Gerekli becerilerin hepsi sende: Deney tasarımı, PsychoPy ve SPSS
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✓ Deney tasarımı (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ PsychoPy (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ SPSS (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ R (Tercih edilen, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: SPSS (ikisi de İstatistik yazılımları))
  - ✗ Göz izleme (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: R eklemek bu ilan için uyumunu artırır.
- Öneri: Göz izleme eklemek bu ilan için uyumunu artırır.

**2. Z28 Üniversite öğrencilerinde uyku kalitesi ve ekran süresi: kesitsel çalışma** — Düşük uyum, puan 33.4 (Gereksinim 5/55 · Profil uyumu 15/30 · Konum 13/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“Stroop görevinde uykusuzluğun etkisi” projen)
  - ✗ Anket tasarımı (Gerekli, Semantic, 0.23): Yalnızca zayıf bir ilişki var (“Stroop görevinde uykusuzluğun etkisi” projen: “PsychoPy'da Stroop görevini programladım, 40 katılımcıdan veri toplayıp JASP'te karşılaştırdım”)
  - ✓ SPSS (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Epidemiyolojik yöntemler (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Lojistik regresyon (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Etik kurul başvurusu (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Anket tasarımı eklemek bu ilan için uyumunu artırır.
- Öneri: Epidemiyolojik yöntemler eklemek bu ilan için uyumunu artırır.
- Öneri: Lojistik regresyon eklemek bu ilan için uyumunu artırır.

**3. Z31 Sağlık çalışanlarında tükenmişlik için kısa ölçek geliştirme** — Düşük uyum, puan 27.7 (Gereksinim 12/55 · Profil uyumu 8/30 · Konum 8/15, ceza ×0.75)

- Gerekli 4 becerinin 3'ü sende (biri kısmen), tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: Gerekli becerilerden sende olanlar: Ölçek geliştirme (yakın beceriyle), Psikometri ve SPSS
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ~ Ölçek geliştirme (Gerekli, Ontology, 0.6): Profilinde daha genel olan Psikometri var
  - ✓ Psikometri (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Faktör analizi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ SPSS (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ AMOS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ R (Tercih edilen, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: SPSS (ikisi de İstatistik yazılımları))
- Öneri: Faktör analizi eklemek bu ilan için uyumunu artırır.
- Öneri: AMOS eklemek bu ilan için uyumunu artırır.
- Öneri: R eklemek bu ilan için uyumunu artırır.

**4. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 14 (Gereksinim 0/55 · Profil uyumu 5/30 · Konum 9/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
  - ✗ Python (Gerekli, Semantic, 0.48): Yalnızca zayıf bir ilişki var (“Stroop görevinde uykusuzluğun etkisi” projen: “PsychoPy'da Stroop görevini programladım, 40 katılımcıdan veri toplayıp JASP'te karşılaştırdım”)
  - ✗ Doğal dil işleme (Gerekli, Semantic, 0.16): Yalnızca zayıf bir ilişki var (“Stroop görevinde uykusuzluğun etkisi” projen: “PsychoPy'da Stroop görevini programladım, 40 katılımcıdan veri toplayıp JASP'te karşılaştırdım”)
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Git (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Python eklemek bu ilan için uyumunu artırır.
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.

**5. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Düşük uyum, puan 11.8 (Gereksinim 0/55 · Profil uyumu 5/30 · Konum 7/15, ceza ×0)

- Gerekli 3 becerinin hiçbiri sende görünmüyor, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
  - ✗ Panel veri analizi (Gerekli, Semantic, 0.09): Yalnızca zayıf bir ilişki var (“Stroop görevinde uykusuzluğun etkisi” projen: “PsychoPy'da Stroop görevini programladım, 40 katılımcıdan veri toplayıp JASP'te karşılaştırdım”)
  - ✗ Stata (Gerekli, Ontology, 0.45): Yalnızca zayıf bir ilişki var (Profilinde yakın bir beceri var: SPSS (ikisi de İstatistik yazılımları))
  - ✗ Ekonometri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Python (Tercih edilen, Semantic, 0.48): Yalnızca zayıf bir ilişki var (“Stroop görevinde uykusuzluğun etkisi” projen: “PsychoPy'da Stroop görevini programladım, 40 katılımcıdan veri toplayıp JASP'te karşılaştırdım”)
- Öneri: Panel veri analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Stata eklemek bu ilan için uyumunu artırır.
- Öneri: Ekonometri eklemek bu ilan için uyumunu artırır.

Diğerleri: Z16 9; Z01 başvuramaz; Z02 başvuramaz; Z03 başvuramaz; Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z29 başvuramaz

## B16 Emre Sönmez

**1. Z32 Kapanan maden ocaklarının yerel istihdama etkisi: il ve ilçe düzeyinde panel veri** — Çok uyumlu, puan 93.1 (Gereksinim 48/55 · Profil uyumu 30/30 · Konum 15/15)

- Gerekli 3 becerinin 3'ü sende, tercih edilen 2 becerinin 1'i sende.
- Güçlü: Gerekli becerilerin hepsi sende: Panel veri analizi, Stata ve Ekonometri
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (“İl düzeyinde göç ve işsizlik” projen)
  - ✓ Panel veri analizi (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Stata (Gerekli, Exact, 1): Profilinde yazılı
  - ✓ Ekonometri (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: QGIS eklemek bu ilan için uyumunu artırır.

**2. Z19 Türkçe haber metinlerinde iddia tespiti için dil modeli ince ayarı** — Düşük uyum, puan 34.5 (Gereksinim 5/55 · Profil uyumu 15/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
- Güçlü: İlgi alanın ilanın konusuyla örtüşüyor (hedefin)
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Doğal dil işleme (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Hugging Face (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Büyük dil modelleri (LLM) (Tercih edilen, Semantic, 0.17): Yalnızca zayıf bir ilişki var (“İl düzeyinde göç ve işsizlik” projen: “Stata ile sabit etkiler panel modeli kurdum”)
  - ✗ Git (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Doğal dil işleme eklemek bu ilan için uyumunu artırır.
- Öneri: Hugging Face eklemek bu ilan için uyumunu artırır.
- Öneri: Büyük dil modelleri (LLM) eklemek bu ilan için uyumunu artırır.

**3. Z01 Linyit açık ocağında basamak şevlerinin duraylılık analizi** — Düşük uyum, puan 9.6 (Gereksinim 0/55 · Profil uyumu 10/30 · Konum 0/15, ceza ×0)

- Gerekli 2 becerinin hiçbiri sende görünmüyor, tercih edilen 3 becerinin 1'i sende.
  - ✗ Kaya mekaniği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Açık ocak madenciliği (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Sonlu elemanlar analizi (Tercih edilen, Semantic, 0.29): Yalnızca zayıf bir ilişki var (“İl düzeyinde göç ve işsizlik” projen: “Stata ile sabit etkiler panel modeli kurdum”)
  - ✗ Surpac (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Tercih edilen, Exact, 1): Profilinde yazılı
- Öneri: Kaya mekaniği eklemek bu ilan için uyumunu artırır.
- Öneri: Açık ocak madenciliği eklemek bu ilan için uyumunu artırır.
- Öneri: Sonlu elemanlar analizi eklemek bu ilan için uyumunu artırır.

**4. Z02 Mikrotremor ölçümleriyle ilçe ölçeğinde zemin hakim periyodu haritası** — Düşük uyum, puan 15.3 (Gereksinim 5/55 · Profil uyumu 11/30 · Konum 0/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
  - ✗ Mikrotremor ölçümleri (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Jeofizik yöntemler (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Geopsy (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ QGIS (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Mikrotremor ölçümleri eklemek bu ilan için uyumunu artırır.
- Öneri: Jeofizik yöntemler eklemek bu ilan için uyumunu artırır.
- Öneri: Geopsy eklemek bu ilan için uyumunu artırır.

**5. Z03 Kuyu logu verisinden makine öğrenmesiyle litoloji tahmini** — Düşük uyum, puan 32.2 (Gereksinim 5/55 · Profil uyumu 13/30 · Konum 15/15, ceza ×0.33)

- Gerekli 3 becerinin 1'i sende, tercih edilen 2 becerinin hiçbiri sende görünmüyor.
- Güçlü: İlan uzaktan, şehir sorun değil; Haftalık ayırabileceğin süre yetiyor
  - ✗ Kuyu logu analizi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✓ Python (Gerekli, Exact, 1): Profilinde yazılı
  - ✗ Makine öğrenmesi (Gerekli, None, 0): Profilinde karşılığı bulunamadı
  - ✗ Petrofizik (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
  - ✗ scikit-learn (Tercih edilen, None, 0): Profilinde karşılığı bulunamadı
- Öneri: Kuyu logu analizi eklemek bu ilan için uyumunu artırır.
- Öneri: Makine öğrenmesi eklemek bu ilan için uyumunu artırır.
- Öneri: Petrofizik eklemek bu ilan için uyumunu artırır.

Diğerleri: Z04 başvuramaz; Z05 başvuramaz; Z06 başvuramaz; Z07 başvuramaz; Z08 başvuramaz; Z09 başvuramaz; Z10 başvuramaz; Z11 başvuramaz; Z12 başvuramaz; Z13 başvuramaz; Z14 başvuramaz; Z15 başvuramaz; Z16 başvuramaz; Z17 başvuramaz; Z18 başvuramaz; Z20 başvuramaz; Z21 başvuramaz; Z22 başvuramaz; Z23 başvuramaz; Z24 başvuramaz; Z25 başvuramaz; Z26 başvuramaz; Z27 başvuramaz; Z28 başvuramaz; Z29 başvuramaz; Z30 başvuramaz; Z31 başvuramaz

