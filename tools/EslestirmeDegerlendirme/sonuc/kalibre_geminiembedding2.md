# Kalibrasyon: google/gemini-embedding-2

## Test kümesi kosinüs dağılımı

| Çift | n | %50 | %90 | %95 | %99 | %99,5 | en çok |
|---|---|---|---|---|---|---|---|
| Gereksinim–kanıt cümlesi | 5544 | 0.452 | 0.531 | 0.554 | 0.634 | 0.663 | 0.794 |
| İlan konusu–en yakın ilgi metni | 400 | 0.659 | 0.714 | 0.744 | 0.805 | 0.817 | 0.822 |

## Örnek çiftler

| Tür | Gereksinim | Kanıt | Kosinüs |
|---|---|---|---|
| TR ilgili | Büyük dil modelleri (LLM) | Açık kaynak bir dil modeline ders notlarını getirme (RAG) yöntemiyle bağlayan küçük bir uygulama | 0.741 |
| TR ilgili | Veri görselleştirme | Datawrapper ile seçim sonuçlarını haritalara döktüm | 0.613 |
| TR ilgili | Laboratuvar güvenliği | Kimya laboratuvarında atık yönetimi ve güvenlik kurallarından sorumluydum | 0.663 |
| TR ilgisiz | Flutter | Yaz stajyeri | 0.376 |
| TR ilgisiz | SQL | Keras ile transfer öğrenme kullanarak açık veri setinde %91 doğruluk elde ettim | 0.506 |
| TR ilgisiz | Nitel araştırma | Arduino ile sera sıcaklığını ölçen bir devre kurdum | 0.433 |
| EN ilgili | Large language models | Built a small app connecting an open-source language model to lecture notes with retrieval | 0.724 |
| EN ilgili | Data visualization | Created interactive election maps with Datawrapper | 0.658 |
| EN ilgisiz | Flutter | Summer intern | 0.502 |
| EN ilgisiz | Qualitative research | Built an Arduino circuit to measure greenhouse temperature | 0.562 |
| TR–EN ilgili | Büyük dil modelleri (LLM) | Built a small app connecting an open-source language model to lecture notes with retrieval | 0.659 |
| TR–EN ilgili | Veri görselleştirme | Created interactive election maps with Datawrapper | 0.596 |
| EN–TR ilgili | Data visualization | Datawrapper ile seçim sonuçlarını haritalara döktüm | 0.557 |
| TR–EN ilgisiz | Nitel araştırma | Built an Arduino circuit to measure greenhouse temperature | 0.457 |
