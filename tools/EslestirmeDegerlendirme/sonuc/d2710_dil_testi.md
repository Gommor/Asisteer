# Dil testi: Türkçe–İngilizce ve İngilizce–İngilizce (21.12.2026, motor 2.7.10)

Soru: turkish-e5 (çok dilli multilingual-e5-large'ın Türkçe ince ayarı) İngilizce metinlerle de konu uyumu kurabiliyor mu?

Yöntem: konu test kümesinin (15 ilan, 36 profil, 540 çift; `konu_testi/veri.py`) bütün metinleri Claude tarafından
İngilizceye çevrildi (`tools/DilTesti/veri_en.json`, anlam birebir). Dört birleşim ölçüldü: ilan dili × profil dili.
Konu uyumu motor 2.7.9 gibi hesaplandı (birimler hedef + "proje adı. özet"; sorgu bütün ilan, başlık ayrıca, kapı 0,40),
F2 = (kos − 0,30) / 0,25. Model sitenin kendi C# kodundan (`OnnxEmbeddingProvider`). Araç: `tools/DilTesti` (veri_tr.json konu_testi/veri.py'den dışa aktarıldı).

| İlan ↔ profil | aynı Orta+ | aynı Güçlü | zor aynı Orta+ | zor aynı Güçlü | yakın Orta+ | ilgisiz yanlış Orta+ | ilgisiz ort. kos | AUC aynı/ilgisiz | gerçek DeepVerify F2 |
|---|---|---|---|---|---|---|---|---|---|
| TR ↔ TR (bugünkü) | 100% | 87% | 100% | 59% | 75% | 3% (16) | 0,326 | 0,998 | 0,63 |
| TR ilan ↔ EN profil | 93% | 80% | 94% | 53% | 88% | 4% (20) | 0,335 | 0,991 | 0,47 |
| EN ilan ↔ TR profil | 100% | 100% | 100% | 100% | 88% | 6% (30) | 0,336 | 0,998 | 0,80 |
| EN ↔ EN | 100% | 100% | 100% | 100% | 100% | 28% (139) | 0,385 | 0,998 | 0,93 |

Sonuç:
- Sıralama her dilde iyi: aynı konuyu ilgisizden ayırma (AUC) dört birleşimde de 0,99 üstü.
- Diller arası (TR↔EN) kullanılabilir: Türkçe ilan ↔ İngilizce profilde aynı konunun %93'ü Orta+, yanlış Orta+ %4.
- İngilizce ↔ İngilizce'de kosinüsler topluca yükseliyor (ilgisiz ortalaması 0,326 → 0,385): Türkçeye göre ayarlı eşiklerle
  ilgisiz çiftlerin %28'i Orta+ olur. Eşikler İngilizce için kaydırılmalı. Eşik taraması: 0,38/0,63'te ilgisiz yanlış Orta+ %3,0
  (Türkçedeki %3,2 ile aynı), aynı ve zor aynı konu yine %100 Orta+, yakın %88.
- Sorgu talimatını dilden bağımsız yapmak ("Given a search query…") yardımcı olmadı: yanlış Orta+ her birleşimde arttı (EN↔EN %44).

Beceri katmanı (30 terim, ilan becerisi Türkçe katalog adı ↔ CV'deki İngilizce yazımı): doğru çiftlerin kosinüsü 0,44–0,62
(ort. 0,557), 30/30 anlamsal "kısmen" (0,66–0,70) çıkıyor, hiçbiri tam değil (anlamsal katman en çok 0,7). Tam eşleşme için
İngilizce karşılık eş anlam tablosunda olmalı (`CvExtractor.Aliases`; "natural language processing" gibi). Yanlış çiftlerin
(870) %3'ü kısmen düzeyine çıkıyor; en yüksekleri zaten ilgili terimler (Veri analizi ↔ Data mining 0,52).

Öneri: İngilizce arayüzle İngilizce ilanlar gelirse eşikler ilan ve profil dilinin ikisi de İngilizce olduğunda 0,38/0,63
olmalı (dil algılama ile); karışık dilde bugünkü eşikler kalabilir. Etiketleri Claude yazdı; yargıçlı İngilizce küme yok.


## Üç model karşılaştırması (21.12.2026): turkish-e5, multilingual-e5-large-instruct, Google gemini-embedding-2

Aynı 540 çift, dört dil birleşimi. Modellerin kosinüs aralıkları farklı olduğundan (multilingual-e5'te ilgisiz çiftler bile 0,8 civarı)
sabit eşik yerine her model kendi TR ↔ TR verisinde aynı kuralla ayarlandı: ilgisiz çiftlerin %3'ü Orta+ olacak eşik
(turkish-e5'in sitedeki 0,30/0,55 eşiğinin verdiği oran). Bu eşik sonra öteki dil birleşimlerine değiştirilmeden uygulandı:
bir model diller arasında tutarlıysa oranlar benzer kalır. Konu skoru = profil birimleriyle (hedef, "proje adı. özet") bütün ilan
metninin en yüksek kosinüsü (ilan başlığı sorgusu yok, üç modele aynı). "Gereken eşik kayması": o birleşimde yine %3 yanlış için
eşiğin ne kadar oynaması gerektiği (0'a yakınsa model o dilde de aynı eşikle kullanılabilir). Araç: `tools/DilTesti`
(`dotnet run --project tools/DilTesti -- tools/DilTesti google`); Google vektörleri `sonuc/google_gomme_onbellek.jsonl`'da (242 yeni çağrı).

| Model | Dil | aynı Orta+ | zor aynı Orta+ | yakın Orta+ | ilgisiz yanlış Orta+ | AUC aynı/ilgisiz | AUC zor/ilgisiz | gerçek DeepVerify sırası | %3 için gereken eşik kayması |
|---|---|---|---|---|---|---|---|---|---|
| turkish-e5-large | TR ↔ TR | 100% | 94% | 75% | 3.0% | 0.996 | 0.994 | 2/15 | 0.000 |
| turkish-e5-large | TR ilan ↔ EN profil | 93% | 82% | 88% | 2.8% | 0.990 | 0.987 | 2/15 | -0.002 |
| turkish-e5-large | EN ilan ↔ TR profil | 100% | 100% | 88% | 5.2% | 0.996 | 0.996 | 2/15 | +0.023 |
| turkish-e5-large | EN ↔ EN | 100% | 100% | 100% | 22.0% | 0.993 | 0.992 | 3/15 | +0.063 |
| multilingual-e5-large-instruct | TR ↔ TR | 100% | 100% | 50% | 3.0% | 0.998 | 0.997 | 2/15 | 0.000 |
| multilingual-e5-large-instruct | TR ilan ↔ EN profil | 13% | 6% | 0% | 0.0% | 0.978 | 0.969 | 2/15 | -0.051 |
| multilingual-e5-large-instruct | EN ilan ↔ TR profil | 100% | 100% | 63% | 3.8% | 0.999 | 0.998 | 2/15 | +0.003 |
| multilingual-e5-large-instruct | EN ↔ EN | 80% | 29% | 13% | 0.2% | 0.986 | 0.982 | 2/15 | -0.027 |
| gemini-embedding-2 (Google) | TR ↔ TR | 100% | 100% | 75% | 3.0% | 1.000 | 1.000 | 2/15 | 0.000 |
| gemini-embedding-2 (Google) | TR ilan ↔ EN profil | 100% | 88% | 50% | 0.8% | 0.998 | 0.997 | 1/15 | -0.021 |
| gemini-embedding-2 (Google) | EN ilan ↔ TR profil | 100% | 94% | 50% | 0.8% | 0.999 | 0.999 | 2/15 | -0.025 |
| gemini-embedding-2 (Google) | EN ↔ EN | 100% | 100% | 88% | 4.4% | 1.000 | 0.999 | 2/15 | +0.007 |

Beceri katmanı (30 Türkçe katalog becerisi ↔ İngilizce yazımı, 870 yanlış çift):

| Model | AUC doğru/yanlış | doğru karşılık 1. sırada | doğru çift yanlışların %97'sinin üstünde |
|---|---|---|---|
| turkish-e5-large | 0.998 | 30/30 | 30/30 |
| multilingual-e5-large-instruct | 0.998 | 29/30 | 30/30 |
| gemini-embedding-2 (Google) | 1.000 | 30/30 | 30/30 |

### Yorum
- **Türkçe ↔ Türkçe** (sitenin bugünkü kullanımı): üçü de çok iyi ayırıyor (AUC 0,996 / 0,998 / 1,000). Bu küçük, Claude etiketli
  kümede multilingual-e5 turkish-e5'ten çok az önde; yargıçlı Türkçe kümelerdeki asıl seçim ölçümleri (NDCG, kappa) ayrıca geçerli.
- **Karışık dil** (Türkçe ilan ↔ İngilizce CV; Türkiye'de en olası durum): turkish-e5 aynı eşikle tutarlı kalıyor (aynı konu %93
  Orta+, yanlış %2,8, kayma −0,002). multilingual-e5'te sıralama korunuyor (AUC 0,978) ama kosinüsler topluca düşüyor: aynı eşikle
  aynı konunun yalnızca %13'ü Orta+ (kayma −0,051). Yani multilingual-e5 ile karışık dilde konu uyumu neredeyse hiç "Orta" çıkmaz.
- **İngilizce ↔ İngilizce**: turkish-e5'te kosinüsler yükseliyor (yanlış Orta+ %22, kayma +0,063); dil algılayıp eşiği kaydırmak
  gerekir. multilingual-e5 ters yönde kayıyor (zor aynı konu %29). Google üç birleşimde de en tutarlı (kayma en çok 0,025).
- **Beceri adları** (TR katalog ↔ EN yazım): üçü de doğru karşılığı buluyor (30/30, 29/30, 30/30).
- **Seçim gerekçesi:** Google en tutarlı model, ama bulut hizmeti: her eşleşmede profil metinleri dışarı gider (KVKK), çağrı başına
  ücret ve ağ bağımlılığı var; Türkçede yerel modelden belirgin önde değil (yargıçlı kümelerde de değildi, 17.12). İki yerel model
  arasında turkish-e5, Türkçede eşit düzeyde ve karışık dilde aynı eşikle çalışan tek model; multilingual-e5 karışık dilde eşiği
  kaybediyor. Bu yüzden site turkish-e5 ile kalır; İngilizce ↔ İngilizce için dile özgü eşik gelecek çalışmadır.
- **Gelecek çalışma: Google modeli öğretmen olarak.** Google modeli sitede kullanılmasa da yerel modeli eğitmek için
  kullanılabilir (bilgi damıtma, knowledge distillation). Anonim ya da sentetik ilan–profil metinleri (gerçek kullanıcı verisi
  dışarı gönderilmeden) Google'la gömülür; onun benzerlik puanları ya da sıralamaları etiket olarak alınıp turkish-e5 bunlara
  yaklaşacak biçimde ince ayarlanır. Özellikle Türkçe–İngilizce çiftler eklenerek Google'ın dil tutarlılığı yerel modele
  aktarılabilir; EN ↔ EN'deki eşik kayması küçülür. Böylece alana ince ayar için gereken binlerce etiketli çift (ESLESTIRME_RAPORU,
  conSultantBERT/CareerBERT satırı) insan etiketi olmadan üretilir; site yine yerel, ücretsiz ve KVKK uyumlu kalır. Öğretmenin
  hataları da öğrenciye geçebileceği için sonuç yargıçlı kümelerde yeniden ölçülmelidir.
- Sınırlar: 15 ilan, 36 profil; etiketler ve çeviriler Claude'un; yargıçlı İngilizce küme yok. Kayma ve oranlar bu kümeye özgüdür.
