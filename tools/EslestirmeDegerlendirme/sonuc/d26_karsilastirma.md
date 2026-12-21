# Motor 2.6: "kısmen" kuralları (20.12.2026)

**Neden.** Berkay'ın profilinde (5019, deneme ilanları) iki yanlış "kısmen" görüldü:
- PyTorch ve FastAPI, adları geçmeyen "Python ve Gemini API…" proje cümlesinden anlamsal benzerlikle kısmen sayılıyordu.
- Görüntü işleme ve Derin öğrenme, profildeki "Yapay zeka" alan adından (iki kademe yukarı) kısmen sayılıyordu.

**Değişiklik (kullanıcı kararı 20.12).**
- Araç/konu ayrımı: katalogdaki araç, dil ve ürün adları `SkillTree.Tools` listesinde (mühendislik ve bilişim öncelikli, 20.12); katalog dışı adlarda `SkillOntology.IsNamedTool` ad biçimine bakar (iç büyük harf, 5+ harf büyük harf, rakam ya da . # + /; Türkçe harf ya da küçük harfle başlayan ikinci sözcük = konu; 4 harf ve altı kısaltma = konu).
- `ToolSemanticCap` 0,45: istenen beceri bir araçsa anlamsal eşleşme en çok 0,45 = eksik. Adın bir parçası cümlede geçiyorsa ("MATLAB/Simulink" ← "Simulink'te") sınır yok.
- Genel beceriden gelen eşleşme (Berkay: "iki+ kademeye toptan eksik demek konular için sert"): istenen ARAÇ ise her kademede en çok 0,4 = eksik (`BroaderToolCap`; Sonlu elemanlar analizi → Abaqus, Derin öğrenme → PyTorch). İstenen KONU ise bir kademe 0,6 = kısmen (`BroaderCap`), iki+ kademe 0,5 = en zayıf kısmen (`BroaderFarCap`; Yapay zeka → Görüntü işleme, Optimizasyon → Doğrusal programlama).
- Açıklamalar: eksik satırında zayıf alıntı yok ("Profilinde X ya da ona yakın bir beceri görünmüyor"); anlamsal kısmen "Adı geçmiyor; anlamca en yakın kanıt …"; "Gerekli becerilerin hepsi sende" yalnızca hepsi tam ise, yoksa "sende olanlar: …; kısmen olanlar: …"; genel beceriden gelen "(genel becerinden: X)"; F2 en yakın metin eğitim/bölüm ise "İlanın konusu eğitim alanınla ilgili: X"; öneri "X adı profilinde geçmiyor; kullandıysan becerilerine ekle".

**Ölçüm** (sınırlar 35/55/75; puan dosyaları `v26_*_puanlar.csv`; 2.5 = `v25_*`; araç: `--motor 2.5`).

| Küme | Profiller | 2.5 κ / isabet / 2 kademe | 2.6 κ / isabet / 2 kademe |
|---|---|---|---|
| Ana | ayar | 0,987 / %99 / 0 | 0,987 / %99 / 0 |
| Ana | rapor | 0,971 / %98 / 0 | 0,971 / %98 / 0 |
| Yakın çift | ayar | 0,908 / %77 / 0 | 0,910 / %78 / 0 |
| Yakın çift | rapor | 0,892 / %78 / 4 | **0,928 / %79 / 0** |
| Bağımsız, zor çiftler | ayar | 0,815 / %62 / 0 | 0,815 / %62 / 0 |
| Bağımsız, zor çiftler | rapor | 0,846 / %67 / 0 | 0,835 / %61 / 0 |
| Bölüm, başvurulabilir | ayar | 0,873 / %72 / 1 | 0,864 / %70 / 1 |
| Bölüm, başvurulabilir | rapor | 0,902 / %73 / 0 | 0,908 / %75 / 0 |
| **Bölüm, 150 çift** | tümü | 0,887 / %73 / 1 | 0,886 / %72 / 1 |
| **Bağımsız, 34 zor çift** | tümü | 0,832 / %65 / 0 | 0,826 / %62 / 0 |
| **Yakın, 267 çift** | tümü | 0,900 / %78 / 4 | **0,918 / %79 / 0** |

(Ana küme burada e1/e2 ortalamasıyla hesaplandı; önceki raporlardaki 0,965 başka yuvarlamadır, karşılaştırma aynı yöntemle.)

**Ara adımlar.** (1) İlk biçimde iki+ kademe genel beceri her durumda 0,4 idi; araç/konu ayrımıyla yakın rapor 0,932 → 0,928, ayar 0,908 → 0,910, diğerleri aynı. (2) İlk sürümde (parça kontrolü ve kısaltma kuralı yokken) ayar profillerinde bölüm 0,826, yakın 0,894 çıktı: "MATLAB/Simulink" ve "IoT" yanlışlıkla sınırlandı. İki düzeltmeden sonra ayar profilleri 2.5 ile aynı (bölümde −0,009, iki çift).

**Değişen çiftler.** Yakın kümede P02'nin 7 çifti iyileşti (2.5 "Çok uyumlu" diyordu, yargıç 0–2). Kötüleşen 3 çiftte yargıç 1 (kısmen), motor 0: Spring Boot ← ASP.NET Core (kardeş), ICP-OES, bir hiç-gerekli-yok tavanı. Genel beceri kuralı test kümelerinde neredeyse hiç devreye girmedi (tek başına ölçüm: yakın ve bölüm aynı, bağımsız raporda bir çift).

**Karar.** 2.6 varsayılan: ayar profillerinde eşdeğer, rapor profillerinde yakın kümede belirgin iyi, iki kademe hata 4 → 0; açıklamalar daha dürüst. Testler 374/374.


**Değişen çiftler (2.5 → 2.6, son biçim).** Yakın kümede 9 çift bir kademe düştü, 8'i yargıca yaklaştı (P04/Y289 uzaklaştı). Bölümde 4 çift: M06/E61 yaklaştı; M01/E55 (Spring Boot, kardeş), M05/E63 ve M06/E63 (Abaqus ← Sonlu elemanlar analizi, artık araç = eksik) yargıç 1 iken 0 oldu. Bağımsızda B08/Z23 (OpenFOAM) 1 → 0. Bu dört çift bilinçli bedel: yargıç "kısmen" diyor, motor aracı kanıtsız saymıyor.

Ana küme ayrıca resmi araçla: rapor kappa 0,965 (tam isabet %97), NDCG@10 0,996 (`v26_c4_esik.md`, `v26_c4_degerlendirme.md`). Birim testleri 374/374.

## 2.6.1 ve 2.6.2 (20.12.2026)

- 2.6.1: konu için de iki+ kademe genel beceri en çok 0,4 = eksik (`BroaderFarCap` 0,5 → 0,4); kademeler yalnızca katalog becerileriyle sayılır (`SkillOntology.StepsBelow`). Dört kümede hiçbir puan değişmedi (`v260_*` ile `v26_*` aynı); etkisi gerçek profillerde (Yapay zeka → Derin öğrenme / Görüntü işleme / Öneri sistemleri).
- 2.6.2: profil uyumunda bölüm ve eğitim alanı yok (`ProfileIncludeEducation` false). Deneme `v26e_*`: dört kümede hiçbir etiket değişmedi, puanlar ortalama −0,3…−0,5; ana küme NDCG@10 0,996 → 0,995, rapor kappa 0,965. Metni olmayan profilde F2 = 0,5. Açıklama: `FitReport.ProfileLine`, ilan sayfası başlık başlık.

## Beceri ağı sürüm 3 (20.12.2026, `v27_*`, karşılaştırma `v262_*`)

21 yeni bağ (308 → 329). Etiket değişimi: yakın 3 (P02–Y979 Kısmen → Uyumlu, yargıç 1; P03–Y781 Düşük → Kısmen; P27–Y781 Kısmen → Uyumlu, ikisi etiketsiz), ana / bağımsız / bölüm 0. Ağırlıklı kappa (başvurabilir etiketli çiftler): yakın 0,914 → 0,913 (n 254), ana 0,958 → 0,958 (n 61), bölüm 0,886 → 0,886 (n 150).

## 2.7 denemeleri (20.12.2026, `v28*_*`)

Görünüm değişiklikleri (Konu uyumu adı, nötr zayıf, en yakın cümle alıntısı, kanıt kaynağı, katalog adları, öneri cümleleri) puana dokunmaz. Puana dokunan üç kural denendi; ağırlıklı kappa, başvurabilir etiketli çiftler:

| Deneme | yakın (254) | ana (61) | bağımsız (79) | bölüm (150) |
|---|---|---|---|---|
| `v28` son ayar (2.6.3 ile aynı puanlar) | 0,913 | 0,958 | 0,944 | 0,886 |
| `v28b45` yalnız proje/deneyim adına dayanan anlamca kanıt en çok 0,45 | 0,913 | 0,958 | 0,939 | 0,884 |
| `v28p2` ilan ayrıca 2 cümlelik parçalar (konu uyumu) | 0,907 | 0,958 | 0,939 | 0,879 |
| `v28p3` 3 cümlelik parçalar | 0,913 | 0,958 | 0,939 | 0,884 |
| `v28m7` genel kavramın metinde geçmesi en çok 0,7 | 0,914 | 0,958 | 0,939 | 0,880 |

**Karar.** Üçü de alınmadı (`TitleSemanticCap` 1, `ProfileListingWindow` 0, `TextConceptCap` 1). Ad sınırı iki çifti yargıçtan uzaklaştırdı: B09–Z07 "Lityum iyon pil için 4 hücreli aktif dengeleyici kart" ~ Batarya yönetim sistemleri (Çok uyumlu → Uyumlu, yargıç 3), M08–E49 "Yağış verilerinin trend analizi" ~ Veri analizi (Uyumlu → Kısmen, yargıç 2). Adlar çoğu zaman açıklayıcı. Testler 374/374.

## ✗ satırını 0 saymak (20.12.2026, `v29z_*`, karşılaştırma `v28_*`)

Öğrenci ✗ görürken satırın değeri (0,4 gibi) gereksinim ortalamasına giriyordu; "işaret ile puan tutarlı olsun" diye eksik satır 0 sayıldı (`MissingCountsZero`).

| Küme | κ v28 → v29z | iki kademe hata | ort. puan farkı | etiketi değişen (yaklaşan / uzaklaşan / etiketsiz) | önerilen (≥35) |
|---|---|---|---|---|---|
| yakın | 0,913 → 0,912 | 0 → 1 | −1,1 | 26 (10 / 7 / 9) | 183 → 174 |
| ana | 0,958 → 0,953 | 0 → 0 | −0,7 | 3 (1 / 2 / 0) | 25 → 23 |
| bağımsız | 0,944 → 0,914 | 0 → 2 | −0,8 | 3 (0 / 3 / 0) | 29 → 27 |
| bölüm | 0,886 → 0,886 | 1 → 1 | −0,7 | 2 (1 / 1 / 0) | 76 → 75 |

**Karar.** Alınmadı. Puan ortalama yalnızca ~1 düşüyor ama sınırdaki çiftler (35, 55, 75) bir alt etikete iniyor; yargıcın "kısmen" dediği bazı ilanlar öneriden çıkıyor, bağımsız kümede iki kademe hata 2 oluyor. Genel bir beceriye sahip olmak hiç olmamaktan biraz iyi sayılmaya devam ediyor; akademisyenin başvuru sayfasına "✗ satırlar da küçük bir katkı verir" notu eklendi.

## Sertifika konu uyumunda (20.12.2026, `v30s4_*`, `v30s5_*`, karşılaştırma `v28_*`)

Beceri satırına kanıt olmayan sertifikanın adı ilanla karşılaştırılır; katkı `CertTopicCap` × ölçeklenmiş benzerlik. Kümelerde sertifikalı profil az (74 profilden 12'si).

| Küme | κ v28 → 0,4 → 0,5 | F2'si değişen çift (0,4 / 0,5) | etiketi değişen |
|---|---|---|---|
| yakın | 0,913 → 0,913 → 0,913 | 25 / 26 | 0 |
| ana | 0,958 → 0,958 → 0,958 | 5 / 7 | 0 |
| bağımsız | 0,944 → 0,944 → 0,944 | 4 / 4 | 0 |
| bölüm | 0,886 → 0,886 → 0,886 | 3 / 8 | 0 |

**Karar.** 0,4 alındı (kullanıcı: "az da olsa etkisi olsun, çok fazla etkilemesin"). Yalnızca konu uyumu çok düşük çiftlerde puan biraz artıyor (en çok +4,2, B04-Z18); derece en çok "Düşük".

## Konu uyumunda ilan başlığı (21.12.2026, motor 2.7.9, `v32k_*`; karşılaştırma `v31b_*`)

İlan başlığı ayrıca sorgu, kapı 0,40. Kappa: yakın 0,913, ana 0,958, bağımsız 0,944, bölüm 0,886 → 0,888; 2 etiket yargıca yaklaştı, 1 uzaklaştı.
Denenip alınmayanlar: proje adı ayrıca (`v31a`, `v31p`), cümle cümle (`v31c`, `v32s`), kapısız başlık (`v32t`), kapı 0,38 (`v32k38`).
Kategorili konu test kümesi ve bütün tablo: `d279_konu_uyumu.md`.

## Konu uyumunda birden fazla gerekçe (21.12.2026, motor 2.7.10)

Yalnızca açıklama: konu uyumu Güçlü iken Güçlü derecede yakın başka profil metinleri de yazılır (en çok 3). Puanlar dört kümede `v32k_*` ile birebir aynı.
Güçlü satırlardan birden fazla gerekçeli: yakın 87/180, ana 14/24, bağımsız 14/29, bölüm 48/140. Orta'da da denendi; ilgisiz kaynaklar getirdiği için alınmadı.
