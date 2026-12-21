# Konu uyumu test kümesi: ilan ↔ öğrenci profili.
# Her profilin a: aynı konu (en az Orta beklenir), b: yakın/ilgili konu (Orta olabilir) ilanları var; geri kalan çiftler ilgisiz (Zayıf kalmalı).
ILANLAR = {
 "L01": ("Türkçe haber başlıklarında yanıltıcı başlık tespiti",
         "Haber sitelerinden toplanan başlık ve gövde metinlerini kullanarak tık tuzağı ve yanıltıcı başlıkları otomatik sınıflandıran bir model geliştireceğiz. BERTurk tabanlı modeller ince ayarlanacak ve etiketli bir veri kümesi oluşturulacak. Haftada 10 saat, çevrim içi çalışılabilir."),
 "L02": ("Akciğer röntgenlerinde derin öğrenme ile pnömoni tespiti",
         "Göğüs röntgeni görüntülerinden pnömoniyi ayırt eden evrişimli sinir ağı modelleri eğitilecek, açıklanabilirlik için Grad-CAM haritaları üretilecek. Hastane verisiyle dış doğrulama yapılacak. Haftada 12 saat, İstanbul'da hibrit."),
 "L03": ("Konut binalarında yalıtım iyileştirmesinin ısıtma enerjisine etkisinin simülasyonu",
         "Farklı iklim bölgelerindeki tipik konut binaları için dinamik enerji simülasyonu modelleri kurulacak; dış cephe yalıtımı ve pencere değişiminin yıllık ısıtma ihtiyacına etkisi karşılaştırılacak. Haftada 8 saat."),
 "L04": ("Hava kirliliği ile çocuklarda astım acil başvuruları arasındaki ilişki",
         "Ankara'daki hava kalitesi istasyonlarının PM2.5 ve NO2 ölçümleri ile hastane acil başvuru kayıtlarını birleştirip zaman serisi yöntemleriyle gecikmeli etkileri tahmin edeceğiz. Analizler R ile yapılacak. Haftada bir gün Ankara'da çalışılır."),
 "L05": ("Betonarme binaların deprem performansının itme analiziyle değerlendirilmesi",
         "Mevcut betonarme okul binalarının deprem yönetmeliğine göre doğrusal olmayan itme analizleri yapılacak, güçlendirme seçenekleri karşılaştırılacak. Saha ölçümleri ve modelleme birlikte yürütülecek. Haftada 10 saat."),
 "L06": ("Seralarda toprak nemi sensörleriyle akıllı sulama sistemi",
         "Seralara yerleştirilecek düşük maliyetli nem ve sıcaklık sensörlerinden toplanan verilerle sulamayı otomatik yöneten gömülü bir sistem geliştirilecek; veriler kablosuz olarak buluta aktarılacak. Haftada 10 saat, Antalya'da."),
 "L07": ("Asgari ücret artışlarının il düzeyinde istihdama etkisi: panel veri analizi",
         "2010-2024 dönemi il düzeyi verilerle asgari ücret artışlarının kayıtlı istihdam ve kayıt dışılık üzerindeki etkisi sabit etkiler panel modelleriyle tahmin edilecek. Stata ya da R kullanılacak. Haftada 8 saat, uzaktan."),
 "L08": ("Ağ trafiğinde makine öğrenmesiyle saldırı tespiti",
         "Kurumsal ağ trafiği akış kayıtları üzerinde anomali ve saldırı tespiti için makine öğrenmesi modelleri geliştirilecek; dağıtık hizmet engelleme ve port tarama saldırıları ayırt edilecek. Haftada 10 saat."),
 "L09": ("Kanser RNA-seq verilerinde farklı ifade edilen genlerin belirlenmesi",
         "Kamuya açık tümör ve normal doku RNA dizileme verilerinde farklı ifade edilen genler belirlenecek, yolak zenginleştirme analizi yapılacak. R/Bioconductor kullanılacak. Haftada 8 saat, uzaktan."),
 "L10": ("Borsa İstanbul hisse getirilerinin derin öğrenme ile tahmini",
         "BIST 100 hisselerinin günlük fiyat ve hacim verileriyle LSTM ve Transformer tabanlı tahmin modelleri kurulacak, klasik ARIMA modelleriyle karşılaştırılacak. Haftada 10 saat."),
 "L11": ("Üniversite öğrencilerinde sınav kaygısı ile uyku kalitesi ilişkisi",
         "Lisans öğrencilerine uygulanacak sınav kaygısı ve Pittsburgh uyku kalitesi ölçekleriyle iki değişken arasındaki ilişki incelenecek; anket verileri SPSS ile analiz edilecek. Haftada 6 saat."),
 "L12": ("Mobil robotlarda ROS ile eş zamanlı konum belirleme ve haritalama",
         "Lidar donanımlı bir mobil robot üzerinde ROS 2 ortamında SLAM algoritmaları uygulanacak, iç mekân haritalama ve otonom navigasyon test edilecek. Haftada 12 saat, laboratuvarda."),
 "L13": ("Polimer kompozitlerde karbon nanotüp katkısının mekanik özelliklere etkisi",
         "Epoksi matrisli kompozitlere farklı oranlarda karbon nanotüp katılarak numuneler hazırlanacak; çekme, eğilme ve darbe testleriyle mekanik özellikler karşılaştırılacak. Haftada 10 saat, laboratuvarda."),
 "L14": ("Baraj havzalarında yağış-akış modellemesiyle su seviyesi tahmini",
         "Havza yağış ve sıcaklık verileriyle hidrolojik yağış-akış modeli kurulacak, baraj göl seviyesi ve taşkın debileri tahmin edilecek. Haftada 8 saat."),
}

# Her profil: hedef, projeler [(ad, özet)], a = aynı konudaki ilanlar, b = yakın konu
PROFILLER = {
 "S01": dict(hedef="Yapay zekâ ve yazılım alanında kendimi geliştirmek istiyorum.",
   projeler=[("AI Yalan Haber Tespiti (DeepVerify)", "Python ve Gemini API kullanılarak geliştirilen, haber metinlerini doğal dil işleme yöntemleriyle analiz eden yapay zeka tabanlı bir doğrulama platformudur. Güvenilirlik ölçen algoritmalar ve web arayüzü entegrasyonu içerir."),
             ("Kütüphane Otomasyonu", "ASP.NET Core MVC ve SQL Server ile geliştirilen kitap ödünç takip sistemi.")],
   a=["L01"], b=[]),
 "S02": dict(hedef="Doğal dil işleme üzerine yüksek lisans yapmak istiyorum.",
   projeler=[("Twitter'da nefret söylemi sınıflandırma", "Türkçe tweet'ler üzerinde BERTurk ince ayarıyla nefret söylemi içeren paylaşımları sınıflandıran model; F1 0,81."),
             ("Hava durumu mobil uygulaması", "Flutter ile geliştirilen, açık hava API'sinden veri çeken mobil uygulama.")],
   a=[], b=["L01"]),
 "S03": dict(hedef="Sağlıkta yapay zekâ uygulamaları üzerine çalışmak istiyorum.",
   projeler=[("ChestNet", "PyTorch ile ResNet50 ince ayarı yapılarak göğüs X-ray görüntülerinden hastalık sınıflandırması; Kaggle veri kümesi, %92 doğruluk."),
             ("Öğrenci not takip sistemi", "React ve Node.js ile geliştirilen web uygulaması.")],
   a=["L02"], b=[]),
 "S04": dict(hedef="Bilgisayarlı görü alanında uzmanlaşmak istiyorum.",
   projeler=[("Trafik işareti tanıma", "YOLOv8 ile gerçek zamanlı trafik işareti algılama; OpenCV ve Raspberry Pi üzerinde çalışıyor."),
             ("Kişisel blog", "Next.js ile kişisel blog sitesi.")],
   a=[], b=["L02"]),
 "S05": dict(hedef="Enerji verimliliği ve sürdürülebilir binalar üzerine çalışmak istiyorum.",
   projeler=[("Kampüs binasında yalıtım senaryolarının enerji analizi", "Fakülte binası için EnergyPlus modeli kurup dış duvar yalıtımı ve pencere değişiminin yıllık ısıtma yüküne etkisini karşılaştırdım; sonuçları Python ile görselleştirdim."),
             ("Excel makro ile stok takibi", "VBA ile küçük bir işletme için stok takip tablosu.")],
   a=["L03"], b=[]),
 "S06": dict(hedef="Yenilenebilir enerji sistemleri alanında kariyer hedefliyorum.",
   projeler=[("Kırsal tesis için hibrit sistem boyutlandırma", "HOMER Pro ile güneş, batarya ve dizel jeneratörden oluşan bir sistemin maliyet optimizasyonunu yaptım."),
             ("Arduino ile hat izleyen robot", "Kızılötesi sensörlerle çizgi takip eden robot.")],
   a=[], b=["L03"]),
 "S07": dict(hedef="Halk sağlığı ve çevre epidemiyolojisi alanında araştırma yapmak istiyorum.",
   projeler=[("İstanbul'da partikül madde ve solunum hastalıkları", "Çevre Bakanlığı PM10 verileri ile hastane yatış sayıları arasında dağıtılmış gecikmeli doğrusal olmayan model (R, dlnm) kurdum."),
             ("Anket uygulaması", "Google Forms ile kampüs memnuniyet anketi hazırlayıp sonuçları raporladım.")],
   a=["L04"], b=[]),
 "S08": dict(hedef="Deprem mühendisliği alanında yüksek lisans yapmak istiyorum.",
   projeler=[("Okul binasının sismik değerlendirmesi", "SAP2000 ile dört katlı betonarme okul binasını modelleyip TBDY 2018'e göre performans analizi yaptım."),
             ("AutoCAD çizim seti", "Konut projesi için mimari ve statik çizimler.")],
   a=["L05"], b=[]),
 "S09": dict(hedef="Yapı sağlığı izleme konusunda çalışmak istiyorum.",
   projeler=[("Köprü kablosu titreşim ölçümü", "İvmeölçerlerle asma köprü kablosunun doğal frekanslarını ölçüp kablo kuvvetini tahmin ettim; MATLAB ile sinyal işleme."),
             ("Beton karışım hesaplayıcı", "Python ile beton karışım oranı hesaplayan masaüstü araç.")],
   a=[], b=["L05"]),
 "S10": dict(hedef="Tarım teknolojileri ve gömülü sistemler alanında çalışmak istiyorum.",
   projeler=[("TarlaNet", "ESP32 ve LoRa modülleriyle tarladan nem ve sıcaklık verisi toplayıp ThingSpeak'e gönderen düşük güçlü izleme sistemi."),
             ("Discord botu", "Python ile sunucu yönetimi için Discord botu.")],
   a=["L06"], b=[]),
 "S11": dict(hedef="Nesnelerin interneti projelerinde yer almak istiyorum.",
   projeler=[("Akıllı ev enerji izleme", "Raspberry Pi ve akım sensörleriyle evdeki cihazların tüketimini izleyen, MQTT ile panoya aktaran sistem."),
             ("Film öneri sitesi", "Django ile film öneri sitesi.")],
   a=[], b=["L06"]),
 "S12": dict(hedef="Uygulamalı ekonometri alanında akademik kariyer hedefliyorum.",
   projeler=[("Bölgesel işsizlik ve iç göç", "TÜİK il verileriyle işsizlik oranı ve net göç arasındaki ilişkiyi panel regresyonla inceledim (Stata)."),
             ("Kişisel bütçe uygulaması", "Excel ile aylık gelir gider takibi.")],
   a=[], b=["L07"]),
 "S13": dict(hedef="Emek ekonomisi üzerine çalışmak istiyorum.",
   projeler=[("Asgari ücret ve kayıt dışılık", "SGK ve TÜİK verileriyle asgari ücret artışlarının kayıt dışı istihdama etkisini fark-içinde-fark yöntemiyle analiz ettim; R kullandım."),
             ("Münazara kulübü", "Kulüp başkanlığı ve turnuva organizasyonu.")],
   a=["L07"], b=[]),
 "S14": dict(hedef="Siber güvenlik alanında uzmanlaşmak istiyorum.",
   projeler=[("IDS-ML", "CICIDS2017 veri kümesiyle Random Forest ve XGBoost kullanarak ağ akışlarında anomali tespiti; Snort kurallarıyla karşılaştırma."),
             ("Portfolyo sitesi", "HTML, CSS ve JavaScript ile kişisel site.")],
   a=["L08"], b=[]),
 "S15": dict(hedef="Biyoinformatik ve kanser genomiği alanında araştırma yapmak istiyorum.",
   projeler=[("TCGA meme kanseri gen ifadesi", "TCGA-BRCA sayım verileriyle DESeq2 kullanarak tümör ve normal örnekler arasında anlamlı genleri bulup GO zenginleştirmesi yaptım."),
             ("Laboratuvar envanteri", "Google Sheets ile kimyasal envanter takibi.")],
   a=["L09"], b=[]),
 "S16": dict(hedef="Finansal teknoloji ve makine öğrenmesi alanında çalışmak istiyorum.",
   projeler=[("Kripto fiyat tahmini", "Binance API'den alınan Bitcoin saatlik verileriyle Keras LSTM modeli eğittim; ARIMA ile karşılaştırdım."),
             ("Yemek tarifi uygulaması", "Kotlin ile Android tarif uygulaması.")],
   a=["L10"], b=[]),
 "S17": dict(hedef="Eğitim psikolojisi alanında yüksek lisans yapmak istiyorum.",
   projeler=[("Sosyal medya ve dikkat", "Lise öğrencilerinde sosyal medya kullanım süresi ile dikkat dağınıklığı arasındaki ilişkiyi anketle inceledim."),
             ("Okul gazetesi", "Gazete editörlüğü ve sayfa tasarımı.")],
   a=[], b=["L11"]),
 "S18": dict(hedef="Klinik psikoloji alanında araştırma yapmak istiyorum.",
   projeler=[("Öğrencilerde stres ve uyku", "Üniversite öğrencilerine algılanan stres ölçeği ve uyku kalitesi indeksi uygulayıp korelasyon ve regresyon analizlerini SPSS ile yaptım."),
             ("Gönüllü mentorluk", "Lise öğrencilerine ders desteği.")],
   a=["L11"], b=[]),
 "S19": dict(hedef="Otonom robotlar üzerine çalışmak istiyorum.",
   projeler=[("TurtleBot otonom navigasyon", "ROS Noetic'te gmapping ile laboratuvarın haritasını çıkarıp move_base ile hedefe gitmeyi sağladım."),
             ("3B yazıcı kalibrasyonu", "Ender 3 yazıcının ayarları ve bakım rehberi.")],
   a=["L12"], b=[]),
 "S20": dict(hedef="Malzeme bilimi ve kompozitler alanında araştırma yapmak istiyorum.",
   projeler=[("Grafen katkılı epoksi", "Farklı oranlarda grafen nanoplakalet katılan epoksi numunelerin çekme dayanımı ve elastisite modülünü ölçtüm."),
             ("Python ile grafik çizimi", "Matplotlib ile laboratuvar verilerinin grafiklerini hazırladım.")],
   a=["L13"], b=[]),
 "S21": dict(hedef="Su kaynakları mühendisliği alanında çalışmak istiyorum.",
   projeler=[("Havza taşkın analizi", "HEC-HMS ile yağış verilerinden alt havzaların taşkın hidrografını hesapladım; ölçülen debilerle kalibre ettim."),
             ("Topografya ödevi", "Total station ile arazi ölçümü ve çizimi.")],
   a=["L14"], b=[]),
}

def ciftler():
    for pid, p in PROFILLER.items():
        for lid in ILANLAR:
            k = "aynı" if lid in p["a"] else ("yakın" if lid in p["b"] else "ilgisiz")
            yield pid, lid, k

# Gerçek "yanıltıcı başlık" deneme ilanı (yerel sitedeki metin)
_L = eval(open(__file__.replace('veri.py', 'gercek.txt'), encoding='utf-8').readline())
ILANLAR["L01R"] = (_L.split('. ', 1)[0], _L.split('. ', 1)[1])
PROFILLER["S01"]["a"].append("L01R"); PROFILLER["S02"]["b"].append("L01R")
# Kullanıcının gerçek profili: hedef + Gemini'nin kısalttığı DeepVerify açıklaması
PROFILLER["S00"] = dict(hedef="Yapay Zeka teknolojilerine duyduğum ilgiyle, doğal dil işleme tabanlı proje geliştiriyorum.",
   projeler=[("AI Yalan Haber Tespiti (DeepVerify)", "Python ve Gemini API kullanılarak geliştirilen, haber metinlerini doğal dil işleme yöntemleriyle analiz eden yapay zeka tabanlı bir doğrulama platformudur. Güvenilirlik ölçen algoritmalar ve web arayüzü entegrasyonu içerir.")],
   a=["L01", "L01R"], b=[], zor=True)

# Zor "aynı konu": konu ürün adı ve teknoloji arkasında, konu kelimeleri az (Gemini'nin kısa özetleri gibi)
GENEL = "Yazılım ve mühendislik projelerinde kendimi geliştirmek istiyorum."
_Z = [
 ("H01", ["L01", "L01R"], "TrueHeadline", "Haber başlıklarını ve içeriklerini karşılaştırıp güven skoru üreten Chrome eklentisi; Python, FastAPI ve BERT kullanıldı."),
 ("H02", ["L02"], "MedScan", "Keras ve EfficientNet ile radyoloji görüntülerinde otomatik tanı destek aracı; Streamlit arayüzü ve Docker ile dağıtım."),
 ("H03", ["L03"], "EcoHome", "Bir konutun ısı kayıplarını hesaplayıp mantolama ve doğrama değişikliğinin yakıt tasarrufunu gösteren web hesaplayıcı; JavaScript ve TS 825 katsayıları."),
 ("H04", ["L04"], "AirKids", "Belediye açık verisiyle okul çevresindeki ölçüm istasyonlarını haritalayıp pediatrik solunum vakalarıyla eşleştiren R Shiny panosu."),
 ("H05", ["L05"], "SeismoCheck", "ETABS modelleri üzerinden mevcut yapıların hasar düzeyini değerlendiren raporlama aracı; Python ile otomatik hedef performans kontrolü."),
 ("H06", ["L06"], "AquaSense", "Arduino, kapasitif sensör ve röle ile saksı ve sera bitkileri için otomatik su verme düzeneği; Blynk mobil uygulaması."),
 ("H07", ["L07"], "Ücret politikası analizi", "Hanehalkı İşgücü Anketi mikro verisiyle 2016 ücret artışının düşük gelirli çalışanlara etkisini Stata ile inceledim."),
 ("H08", ["L08"], "NetGuard", "Zeek kayıtlarından öznitelik çıkarıp LightGBM ile şüpheli bağlantıları işaretleyen güvenlik panosu; Elasticsearch ve Kibana."),
 ("H09", ["L09"], "OncoExpr", "Kamuya açık GEO veri setlerinde limma ile hasta ve sağlıklı örnekleri karşılaştıran Shiny uygulaması."),
 ("H10", ["L10"], "StockBot", "yfinance ile THYAO ve ASELS verilerini çekip PyTorch tabanlı sıralı model ile ertesi gün kapanışını öngören Telegram botu."),
 ("H11", ["L11"], "Kampüs iyi oluş araştırması", "Psikolojik danışma merkeziyle birlikte öğrencilere ölçek uygulayıp final haftası öncesi ve sonrası karşılaştırma yaptım; JASP kullandım."),
 ("H12", ["L12"], "Rover-X", "Jetson Nano ve RPLIDAR A1 ile Cartographer kullanarak kendi kendine dolaşan kapalı alan aracı."),
 ("H13", ["L13"], "Nano katkılı numuneler", "Malzeme laboratuvarında MWCNT dağıtılmış reçine plakalar hazırlayıp Instron cihazında test ettim."),
 ("H14", ["L14"], "Hidro-Tahmin", "DSİ akım gözlem istasyonu ve MGM verileriyle SWAT modeli kurup rezervuar girişlerini öngördüm."),
]
for hid, a, t, s in _Z:
    PROFILLER[hid] = dict(hedef=GENEL, projeler=[(t, s), ("Kişisel web sitesi", "HTML, CSS ve JavaScript ile portfolyo sitesi.")], a=a, b=[], zor=True)

def ciftler():
    for pid, p in PROFILLER.items():
        for lid in ILANLAR:
            k = "aynı" if lid in p["a"] else ("yakın" if lid in p["b"] else "ilgisiz")
            if k == "aynı" and p.get("zor"): k = "zor aynı"
            yield pid, lid, k
