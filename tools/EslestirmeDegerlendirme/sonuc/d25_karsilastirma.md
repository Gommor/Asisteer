# Profil uyumu denemesi: karşılaştırma (20.12.2026)

**Deneme.** F3 (düzey ve bölüm) puandan çıkar; düzey ve bölüm yalnızca kesin koşul olur. F2, ilan konusu (başlık + açıklama) ile profilin bütün metinleri (hedef, tanıtım, tez, proje, deneyim, eğitim alanı) arasındaki en yüksek kosinüstür; eşikler 0,30–0,55. İlan "en az X ay" istiyorsa deneyim süresi F1'e Gerekli ağırlığında bir satır olarak girer. Ağırlıklar F1 0,55 / F2 0,30 / F4 0,15. Etiket sınırları 35/55/75. Ayar: `--deneme profil,k=1,cumle=0,egitim=1,alt=0.30,ust=0.55`.

**Seçim.** Seçenekler yakın çift kümesinin ayar profillerinde seçildi (`d25_claude_yakin_profil_ayar.md`). Bölüm kümesinde hiç ayar yapılmadı.

## Yakın çift kümesi (rapor profilleri)

| | 2.4.2 | Deneme |
|---|---|---|
| Etiket kappa | 0,923 | 0,892 |
| Tam isabet | %80 | %78 |
| Spearman / NDCG@10 | 0,900 / 0,991 | 0,900 / 0,991 |
| F2 "zayıf" payı | %33 | %21 |

Bu kümede ilanların bölüm ve "en az X ay" alanı yok; F3'ün sorunu burada görünmüyor.

## Mühendislik bölüm kümesi (`veri_bolum/`)

- 10 mühendislik bölümü, 20 profil, 52 ilan (40 tek bölümlü, 8 çok bölümlü, 4 herkese açık; 10 ilanda en az X ay).
- Çiftler: yalnızca öğrencinin bölümünü kapsayan ya da herkese açık ilanlar (194 çift).
- Veriyi bir Claude ajanı yazdı (motor kodunu ve notları açmadı). Etiketleri ayrı, kör bir Claude ajanı verdi (`claude_bolum_etiketler.csv`, gerekçeli: `claude_bolum_etiketler_gerekce.csv`).
- Etiket dağılımı 0/1/2/3: 140/27/5/22. 0'ların çoğu başvuru koşullarından (düzey, çalışma şekli, şehir).
- Başvuru koşulları: motorun başvuramaz dediği 102 çiftin hepsinde yargıç da 0 verdi; yargıcın 0'dan büyük verdiği hiçbir çifti motor engellemedi.

Bütün profiller (bu kümede ayar yapılmadı):

| Motor | Başvurulabilir 92 çift: kappa | tam isabet | Zor çiftler (motor ya da yargıç > 0): kappa | tam isabet | Ortalama puan |
|---|---|---|---|---|---|
| 2.4.2 | 0,921 | %77 | 0,849 (56 çift) | %62 | 45,9 |
| 2.4.2, yalnızca konu alt eşiği 0,30 | 0,931 | %80 | 0,859 (56 çift) | %68 | 48,1 |
| **Deneme** | **0,946** | **%85** | **0,884 (54 çift)** | **%74** | 46,5 |

İki kademelik hata hiçbirinde yok. Puan dosyaları: `bolum_v242_puanlar.csv`, `bolum_v242k30_puanlar.csv`, `bolum_d25_puanlar.csv`.

Zor çiftlerde karışıklık (satır yargıç, sütun motor 0/1/2/3):

| | 2.4.2 | Deneme |
|---|---|---|
| yargıç 1 | 13 / 14 / 0 / 0 | 9 / 18 / 0 / 0 |
| yargıç 2 | 0 / 2 / 2 / 1 | 0 / 2 / 3 / 0 |
| yargıç 3 | 0 / 0 / 3 / 19 | 0 / 0 / 3 / 19 |

## Okuma

- Bölüm kümesinde deneme açıkça daha iyi; kazancın bir kısmı eşikten, daha büyük kısmı yapıdan (F3'ün kalkması, profil uyumu) geliyor.
- Ortalama puan neredeyse değişmedi (45,9 → 46,5). Ceza ya da saat çarpanını gevşetmeye gerek görünmüyor.
- Motor zayıf eşleşmelerde hâlâ yargıçtan sert: yargıcın 1 dediği 27 çiftin 9'unu öneri dışında bırakıyor.
- Yakın kümede deneme rapor profillerinde biraz geride (0,923 → 0,892); sıralama aynı. İki küme farklı sonuç veriyor; bölüm kümesi F3 sorusunu test eden tek küme.

## Sınırlılıklar

- Veriyi yazan ve etiketleyen aynı model ailesi (Claude). Tek yargıç, tek tekrar.
- Bölüm kümesinde 0'lar ağırlıkta; zor çift sayısı 54–56.
- Deneme ayarı yakın kümenin ayar profillerinde seçildi; bölüm kümesi ilk kez bu karşılaştırmada kullanıldı.

---

# Motor 2.5 (varsayılan, 20.12.2026; kullanıcı kararı)

Deneme motorun varsayılanı oldu (sürüm 2.5). "En az X ay" puana girmiyor (sitede girilecek alanı yok; kullanıcı kararı 20.12). Etiket sınırları 35/55/75 kaldı (ayarlanan sınırlar rapor profillerinde tutarlı iyileşme vermedi: `v25_*_esik.md`). Testler 374/374.

| Küme | Ölçü | 2.4.x | 2.5 | Dosya |
|---|---|---|---|---|
| Yakın çift (rapor profilleri) | Etiket kappa / tam isabet | 0,923 / %80 | 0,892 / %78 | `v25_claude_yakin_esik.md` |
| Yakın çift (rapor profilleri) | NDCG@10 / Spearman | 0,991 / 0,900 | 0,991 / 0,900 | `v25_claude_yakin_degerlendirme.md` |
| Ana küme (rapor profilleri) | Etiket kappa / tam isabet | 0,965 / %97 | 0,965 / %97 | `v25_c4_esik.md` |
| Bağımsız küme, başvurulabilir (79) | kappa / tam isabet | 0,938 / %82 | 0,948 / %85 | `v25_claude_bagimsiz_puanlar.csv` |
| Bağımsız küme, zor çiftler | kappa / tam isabet | 0,797 / %60 (35) | 0,832 / %65 (34) | |
| Bölüm kümesi 1. tur, başvurulabilir (92) | kappa / tam isabet | 0,921 / %77 | 0,946 / %85 | `v25_claude_bolum_puanlar.csv` |
| Bölüm kümesi 2. tur (58) | kappa / tam isabet | 0,797 / %55 | 0,769 / %53 | `v25_bolum2_puanlar.csv` |
| **Bölüm kümesi iki tur, başvurulabilir (150)** | kappa / tam isabet | 0,881 / %69 | **0,887 / %73** | `v242_bolum2_puanlar.csv`, `v25_bolum2_puanlar.csv` |

Bağımsız küme bu karşılaştırmada ikinci kez kullanıldı (ayar yapılmadı).

## Bölüm kümesi 2. tur

- Kullanıcı kararı (20.12): yalnızca kesin koşulları geçen çiftler etiketlenir (`uygun-ciftler` komutu). 1. turda motorun başvuramaz dediği 102 çiftin hepsine yargıç da 0 vermişti.
- 40 yeni ilan (E53–E92; uzaktan/hibrit, geniş düzey, beceriler kademeli olarak kısmen tutuyor). Veri: `veri_bolum2/`, etiketler: `claude_bolum2_etiketler.csv` (1. tur + 2. tur), gerekçeler `claude_bolum2_etiketler_gerekce.csv`.
- 2. tur etiket dağılımı 0/1/2/3: 19/18/9/12.
- Veriyi yazan ajanın bağlamına proje notları (`CLAUDE.local.md`) otomatik yüklendi; ajan kullanmadığını belirtti.

İki tur, başvurulabilir 150 çift, karışıklık (satır yargıç, sütun motor 0/1/2/3):

| | 2.4.2 | 2.5 |
|---|---|---|
| yargıç 0 | 51 / 6 / 0 / 0 | 53 / 4 / 0 / 0 |
| yargıç 1 | 21 / 22 / 2 / 0 | 17 / 26 / 1 / 1 |
| yargıç 2 | 0 / 5 / 8 / 1 | 0 / 6 / 8 / 0 |
| yargıç 3 | 0 / 0 / 12 / 22 | 0 / 0 / 12 / 22 |

## Okuma

- Zor çiftlerde 2.5, 2.4.2'ye göre bir kümede belirgin iyi (bölüm 1. tur), birinde iyi (bağımsız), birinde biraz geride (bölüm 2. tur, yakın küme). Birleşik bölüm kümesinde yaklaşık eşit (0,887 / 0,881).
- 2.5'in asıl kazancı kavramsal: düzey ve bölüm puanda iki kez sayılmıyor; "proje konusu zayıf" görünen çift oranı düştü.
- **Sistematik fark (iki sürümde de):** Yargıcın 3 dediği 34 çiftin 12'sinde motor "Uyumlu" diyor. Bunların neredeyse hepsinde 1 Gerekli beceri eksik ve yargıç "kolay öğrenilir" diyor; ceza C (örn. 3 gerekliden 1 eksik → F1 ×0,67) puanı Çok uyumlu sınırının altına indiriyor.
- Tek iki kademelik hata (2.5): M09/E72, motor Çok uyumlu (75,9), yargıç 1 ("lojistik regresyon deneyimi gösterilmemiş, konu hedefle örtüşmüyor").
