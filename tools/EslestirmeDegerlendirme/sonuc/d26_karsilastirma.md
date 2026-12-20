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
