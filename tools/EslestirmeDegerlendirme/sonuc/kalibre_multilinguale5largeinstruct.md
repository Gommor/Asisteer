# Kalibrasyon: intfloat/multilingual-e5-large-instruct

## Test kümesi kosinüs dağılımı

| Çift | n | %50 | %90 | %95 | %99 | %99,5 | en çok |
|---|---|---|---|---|---|---|---|
| Gereksinim–kanıt cümlesi | 5544 | 0.786 | 0.812 | 0.819 | 0.840 | 0.852 | 0.893 |
| İlan konusu–en yakın ilgi metni | 400 | 0.811 | 0.840 | 0.856 | 0.875 | 0.878 | 0.893 |

## Örnek çiftler

| Tür | Gereksinim | Kanıt | Kosinüs |
|---|---|---|---|
| TR ilgili | Büyük dil modelleri (LLM) | Açık kaynak bir dil modeline ders notlarını getirme (RAG) yöntemiyle bağlayan küçük bir uygulama | 0.858 |
| TR ilgili | Veri görselleştirme | Datawrapper ile seçim sonuçlarını haritalara döktüm | 0.839 |
| TR ilgili | Laboratuvar güvenliği | Kimya laboratuvarında atık yönetimi ve güvenlik kurallarından sorumluydum | 0.869 |
| TR ilgisiz | Flutter | Yaz stajyeri | 0.784 |
| TR ilgisiz | SQL | Keras ile transfer öğrenme kullanarak açık veri setinde %91 doğruluk elde ettim | 0.805 |
| TR ilgisiz | Nitel araştırma | Arduino ile sera sıcaklığını ölçen bir devre kurdum | 0.772 |
| EN ilgili | Large language models | Built a small app connecting an open-source language model to lecture notes with retrieval | 0.813 |
| EN ilgili | Data visualization | Created interactive election maps with Datawrapper | 0.807 |
| EN ilgisiz | Flutter | Summer intern | 0.734 |
| EN ilgisiz | Qualitative research | Built an Arduino circuit to measure greenhouse temperature | 0.699 |
| TR–EN ilgili | Büyük dil modelleri (LLM) | Built a small app connecting an open-source language model to lecture notes with retrieval | 0.787 |
| TR–EN ilgili | Veri görselleştirme | Created interactive election maps with Datawrapper | 0.793 |
| EN–TR ilgili | Data visualization | Datawrapper ile seçim sonuçlarını haritalara döktüm | 0.842 |
| TR–EN ilgisiz | Nitel araştırma | Built an Arduino circuit to measure greenhouse temperature | 0.711 |
