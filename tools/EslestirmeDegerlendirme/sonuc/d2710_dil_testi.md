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
