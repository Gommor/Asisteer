using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>Geliştirme ortamında, var olan akademisyen profillerine deneme ilanı ekler. Yeni kullanıcı açmaz.</summary>
public static class DemoListings
{
    private const string Web =
        """
        Bu çalışmada üç adımlı bir kayıt formu vardır: hesap, profil ve onay. Amaç, kişinin hangi adımda ne kadar süre durduğunu ve formu hangi adımda bıraktığını görmektir. Kayıtta ad, e-posta veya serbest metin tutulmaz. Tutulan alanlar adım adı, adıma giriş anı, çıkış anı ve formun tamamlanıp tamamlanmadığıdır.

        İş üç parçadır. Form C# ve ASP.NET Core ile çalışır hale getirilir. Her adım geçişi PostgreSQL tablosuna yazılır. Tablodan kısa bir döküm çıkarılır: hangi adım en uzun sürüyor, hangi adımda bırakma çoğalıyor, tamamlayan ile bırakan arasında süre farkı var mı.

        Veri, hazır bir deneme akışından gelir. Yeni bir anket tasarlanmaz ve görüşme yapılmaz. Sayfa sade kalır: HTML form, sunucuda kayıt, veritabanında bir olay tablosu. Grafik şart değildir. Adım adı, ortalama süre ve bırakma sayısı yeterlidir.

        Süre on haftadır, haftada yaklaşık altı saat. Çıktı çalışan sayfa, tablo şeması ve bir sayfalık bulgu notudur.
        """;

    private const string Veri =
        """
        Eldeki dosya, durak bazında saatlik yolcu sayısını tutan bir CSV'dir. Sütunlar durak adı, saat ve yolcu sayısıdır. Dosya çalışma başında verilir. Amaç, sabah ve akşam hangi durakların dolduğunu sayılarla göstermektir. Sahaya çıkılmaz, yeni sayım yapılmaz.

        Dosya Python ile okunur. Bozuk veya eksik satır ayrılır. Her durak için iki toplam çıkarılır: sabah yediden dokuza ve akşam beşten yediye. En yoğun beş durak ile en sakin beş durak yan yana yazılır. Sonuç bir tablo ve sade bir grafik olarak bırakılır.

        Karşılaştırma yalnızca bu dosyanın içindedir. Başka bir şehirden veya başka bir yıldan sayı eklenmez. Grafiğin ekseninde saat ve yolcu sayısı okunur. Kısa not, yoğunluğun güne nasıl yayıldığını iki veya üç cümleyle anlatır.

        Süre on haftadır, haftada yaklaşık altı saat. Çıktı temizlenmiş tablo, grafik ve kısa nottur.
        """;

    private const string Sensor =
        """
        Masada, dakikada bir sıcaklık ve nem okuyan küçük bir kart vardır. Kart ölçümü seri hattan yazar. Amaç, bir odanın gün içindeki sıcaklık ve nemini kayda geçirmek ve önceden yazılmış aralığın dışına çıkan dakikaları işaretlemektir. Yeni bir devre çizilmez. Kart hazırdır.

        Seri hattan gelen satır zaman, sıcaklık ve nem olarak ayrılır. Kayıt bir dosyaya eklenir. Sıcaklık veya nem, verilen alt ve üst sınırın dışındaysa o dakika işaretlenir. Günün sonunda sıcaklık ve nem için birer çizgi grafik çıkarılır. İşaretli dakikaların sayısı ayrıca yazılır.

        Ölçüm bir odadadır. Kimyasal bir işlem veya yeni bir deney düzeneği yoktur. Sınırlar çalışma başında sayı olarak verilir. Bu sınırlar kaydırılıp yeniden yorumlanmaz. Yalnızca dışarıda kalan dakika gösterilir.

        Süre on haftadır, haftada yaklaşık altı saat. Çıktı kayıt dosyası, iki grafik ve işaretli dakikaların listesidir. İş elektrik-elektronik tarafındadır: gömülü kart, seri haberleşme ve sensör okuması.
        """;

    private const string Rulman =
        """
        İki kısa titreşim kaydı vardır. Biri sağlam bir rulmandan, biri aşınmış bir rulmandan alınmıştır. Dosyalar CSV'dir. Sütunlar zaman ve ivmedir. Amaç, iki kaydı aynı yöntemle işleyip hangi frekans bandında ayrıştıklarını göstermektir. Tezgah kurulmaz. Kayıtlar hazır verilir.

        Kayıtlar Python ile okunur. Her kayıt için RMS değeri ve basit bir spektrum hesaplanır. Spektrum üç banda bölünür: alçak, orta ve yüksek. Sağlam ve aşınmış kayıt bu üç bantta yan yana konur. Hangi bantta farkın büyüdüğü bir tablo ve kısa bir notla yazılır.

        Karşılaştırma yalnızca verilen iki dosyayla yapılır. Yeni bir rulman sökülmez, devir sayısı eklenmez. Yöntem her iki dosyaya aynı uygulanır. Not, farkın hangi bantta görüldüğünü söyler. Arıza nedeni yazılmaz.

        Süre on haftadır, haftada yaklaşık altı saat. Çıktı bant tablosu, spektrum grafiği ve kısa nottur. İş makine tarafındadır: titreşim, sinyal ve makine elemanı.
        """;


    // ---- Mühendislik dalları: her biri tek bir akademisyene düşer (sırayla dağıtılır), ilan sayısı şişmesin. ----

    private const string Beton =
        """
        Bir laboratuvarın son iki yılda kırdığı beton küp numunelerinin tablosu vardır. Sütunlar döküm tarihi, karışım kodu, numune yaşı (7 ve 28 gün) ve basınç dayanımıdır. Amaç, karışım kodlarına göre 7 günlük dayanımın 28 günlük dayanımı ne kadar öngördüğünü göstermektir. Yeni numune dökülmez, pres kullanılmaz.

        Tablo Excel veya Python ile temizlenir. Eşi olmayan numuneler (yalnızca 7 ya da yalnızca 28 günlük sonucu olanlar) ayrılır. Her karışım kodu için 7 ve 28 günlük ortalamalar ve oranları çıkarılır. Oranın karışımlar arasında nasıl değiştiği bir tablo ve dağılım grafiğiyle gösterilir.

        Karşılaştırma yalnızca bu tablonun içindedir. Yönetmelik yorumu veya yapı güvenliği kararı yazılmaz. Süre sekiz haftadır, haftada yaklaşık beş saat. Çıktı temiz tablo, grafik ve iki sayfalık nottur. İş inşaat tarafındadır: yapı malzemesi ve deney verisi.
        """;

    private const string Kuyruk =
        """
        Bir atölyede üç tezgâhtan geçen işlerin bir aylık kayıtları vardır: iş numarası, tezgâha geliş anı, işlemin başlangıcı ve bitişi. Amaç, işlerin hangi tezgâhın önünde en çok beklediğini bulmak ve basit bir sıralama kuralı değişikliğinin (önce gelen önce yerine en kısa iş önce) bekleme süresini nasıl etkileyeceğini bir benzetimle göstermektir.

        Önce kayıtlardan tezgâh başına bekleme ve işlem süreleri çıkarılır. Sonra bu sürelerle Python'da (SimPy veya düz döngü) küçük bir benzetim kurulur. İki sıralama kuralı aynı iş listesiyle çalıştırılır; ortalama bekleme, en uzun bekleme ve tezgâh doluluk oranı yan yana yazılır.

        Atölyeye gidilmez, yeni ölçüm yapılmaz. Süre on haftadır, haftada yaklaşık altı saat. Çıktı benzetim kodu, sonuç tablosu ve kısa öneri notudur. İş endüstri tarafındadır: üretim planlama, kuyruk ve benzetim.
        """;

    private const string Hava =
        """
        Bir şehirdeki dört ölçüm istasyonunun bir yıllık saatlik PM10 ve PM2.5 verisi açık veri olarak indirilmiştir. Amaç, hangi istasyonda hangi aylarda sınır değerin aşıldığını saymak ve aşımın gün içinde hangi saatlerde yoğunlaştığını göstermektir.

        Eksik saatler işaretlenir ve sayılır; doldurma yapılmaz. Her istasyon için aylık aşım günü sayısı ve saat bazında ortalama derişim çıkarılır. Sonuç bir ısı haritası ve bir tabloyla verilir.

        Kaynak tahmini veya sağlık etkisi yorumu yapılmaz; yalnızca ölçülen değerler sayılır. Süre sekiz haftadır, haftada yaklaşık beş saat, tamamen uzaktan. Çıktı tablo, ısı haritası ve kısa nottur. İş çevre tarafındadır: hava kalitesi ve zaman serisi.
        """;

    private const string Ekg =
        """
        Açık bir veri tabanından alınmış, her biri beş dakikalık on EKG kaydı vardır. Amaç, her kayıtta R tepelerini bulup kalp atım hızını ve atımlar arası süreyi (RR) çıkaran küçük bir program yazmaktır. Hasta ile çalışılmaz, yeni kayıt alınmaz.

        Kayıtlar Python ile okunur, basit bir bant geçiren süzgeç uygulanır ve tepe bulma yapılır. Bulunan tepeler, veri tabanının kendi işaretleriyle karşılaştırılır; kaçan ve fazladan bulunan tepe sayısı her kayıt için yazılır.

        Tanı koyulmaz, ritim bozukluğu sınıflandırılmaz. Süre on iki haftadır, haftada yaklaşık altı saat. Çıktı kod, kayıt başına doğruluk tablosu ve örnek grafiklerdir. İş biyomedikal tarafındadır: biyosinyal ve sinyal işleme.
        """;

    private const string Gunes =
        """
        Kampüsteki bir çatı tipi güneş santralinin bir yıllık 15 dakikalık üretim verisi ve aynı dönemin meteoroloji ışınım verisi vardır. Amaç, panellerin beklenen üretime göre hangi günlerde belirgin biçimde düşük ürettiğini işaretlemektir.

        Işınım ve panel gücünden basit bir beklenen üretim hesabı yapılır. Gerçek üretimin beklenenin belirli bir oranın altında kaldığı günler listelenir; bu günlerin mevsime ve saate göre dağılımı çıkarılır. Çalışmanın bir kısmı santral alanında, panel etiketlerinin ve inverter kayıtlarının kontrolüyle yapılır.

        Yeni panel veya ölçüm cihazı takılmaz. Süre on haftadır, haftada yaklaşık sekiz saat; hibrit çalışılır. Çıktı işaretli gün listesi, grafikler ve kısa rapordur. İş elektrik ve enerji tarafındadır.
        """;

    private const string Motor =
        """
        Laboratuvarda enkoderli küçük bir DC motor ve sürücü kartı hazırdır. Amaç, motorun hızını bir PID denetleyiciyle istenen değerde tutmak ve üç farklı katsayı takımının basamak cevabını karşılaştırmaktır.

        Denetleyici mikrodenetleyicide (Arduino veya STM32) yazılır. Her katsayı takımı için hız seri hattan kaydedilir; yükselme süresi, aşım ve oturma süresi kayıttan hesaplanır. Sonuçlar tek grafikte üst üste çizilir.

        Mekanik tasarım veya yeni kart çizimi yoktur. Süre sekiz haftadır, haftada yaklaşık sekiz saat, yerinde laboratuvarda. Çıktı kod, ölçüm kayıtları ve karşılaştırma tablosudur. İş mekatronik ve kontrol tarafındadır.
        """;

    private const string Cekme =
        """
        Üç farklı ısıl işlem görmüş alüminyum numunelerin çekme deneyi çıktıları (kuvvet ve uzama) CSV olarak vardır. Amaç, her numune için akma dayanımı, çekme dayanımı ve kopma uzamasını aynı yöntemle hesaplayıp ısıl işlemleri karşılaştırmaktır.

        Kuvvet-uzama verisi gerilme-şekil değiştirme eğrisine çevrilir. Akma dayanımı yüzde 0,2 kaydırma yöntemiyle bulunur. Her ısıl işlem için ortalama ve yayılım bir tabloda verilir, eğriler aynı grafikte gösterilir.

        Yeni deney yapılmaz, mikroyapı incelenmez. Süre altı haftadır, haftada yaklaşık beş saat. Çıktı hesap dosyası, grafik ve kısa nottur. İş malzeme tarafındadır: mekanik deney verisi.
        """;

    private const string Reaktor =
        """
        Pilot ölçekli bir kesikli reaktörde yapılmış on iki deneyin sıcaklık, süre ve dönüşüm değerleri bir tabloda vardır. Amaç, bu verilerden basit bir hız ifadesinin katsayılarını (Arrhenius sabitleri) bulmak ve modelin her deneyi ne kadar iyi tuttuğunu göstermektir.

        Veri Python veya MATLAB ile okunur. Birinci mertebe kabulüyle hız sabitleri bulunur, sonra ln k - 1/T doğrusundan aktivasyon enerjisi çıkarılır. Model eğrisi ile ölçülen dönüşüm her deney için yan yana çizilir.

        Laboratuvarda yeni deney yapılmaz. Süre on haftadır, haftada yaklaşık beş saat. Çıktı hesap dosyası, katsayı tablosu ve uyum grafikleridir. Proje bütçesinden aylık burs verilir. İş kimya tarafındadır: reaksiyon kinetiği.
        """;

    private const string Gps =
        """
        Bir öğrenci servis aracının bir haftalık GPS izleri (enlem, boylam, zaman) vardır. Amaç, izleri yol ağı üzerine oturtup durakta bekleme sürelerini ve iki durak arası ortalama süreyi çıkarmaktır.

        İzler QGIS veya Python (geopandas) ile okunur. Sıçrayan noktalar ayıklanır, durak çevresine tampon bölge çizilir ve aracın bu bölgede kaldığı süre hesaplanır. Sonuç bir harita ve durak çifti başına süre tablosuyla verilir.

        Sahada ölçüm yapılmaz. Süre sekiz haftadır, haftada yaklaşık beş saat. Çıktı harita, tablo ve işlem adımlarını anlatan kısa nottur. İş harita ve geomatik tarafındadır.
        """;

    private const string Kanat =
        """
        Rüzgâr tünelinde ölçülmüş bir NACA kanat profilinin hücum açısına göre taşıma ve sürükleme katsayıları bir tabloda vardır. Amaç, aynı profili XFOIL ile hesaplayıp ölçümle karşılaştırmak ve farkın hangi açılarda büyüdüğünü göstermektir.

        XFOIL'de aynı Reynolds sayısında açı taraması yapılır. Ölçülen ve hesaplanan katsayılar aynı grafiğe konur; tutunma kaybı açısı her ikisinde ayrı ayrı işaretlenir.

        Tünelde yeni deney yapılmaz, üç boyutlu akış analizi yoktur. Süre on haftadır, haftada yaklaşık altı saat. Çıktı karşılaştırma grafikleri, tablo ve kısa nottur. İş havacılık tarafındadır: aerodinamik.
        """;


    private const string Kaynak =
        """
        Bir fabrikanın kalite biriminden alınmış, kaynak dikişlerinin yaklaşık iki bin fotoğrafı vardır. Fotoğrafların bir kısmı "sağlam", bir kısmı "gözenek", "çatlak" ve "eksik dolgu" olarak etiketlenmiştir. Amaç, bu etiketli fotoğraflarla küçük bir görüntü sınıflandırma modeli eğitmek ve hangi hata türünü ne kadar doğru ayırdığını göstermektir.

        Fotoğraflar eğitim, doğrulama ve test olarak ayrılır. Hazır bir model (ResNet ya da MobileNet) PyTorch ile ince ayarlanır. Test kümesinde sınıf başına doğruluk ve karışıklık matrisi çıkarılır. Yanlış sınıflanan örneklerden birkaçı kısa notta gösterilir.

        Yeni fotoğraf çekilmez, üretim hattına model yerleştirilmez. Makine ve malzeme tarafındaki öğrenci, hata türlerinin doğru okunmasında ve notun yazımında görev alır. Süre on iki haftadır, haftada yaklaşık sekiz saat. Çıktı eğitim kodu, sonuç tablosu ve kısa rapordur.
        """;

    private const string Sulama =
        """
        Araştırma serasında altı toprak nem sensörü ve bir sıcaklık sensörü on dakikada bir ölçüm gönderir; ölçümler bir veritabanında birikir. Amaç, bu ölçümleri gösteren basit bir web paneli yapmak ve nem önceden verilen eşiğin altına düştüğünde sorumluya uyarı göstermektir.

        Panel Python (Flask ya da FastAPI) ve basit bir ön yüzle yazılır. Her sensör için son 24 saatin grafiği, eşik çizgisi ve eşik altında geçen süre gösterilir. Bilgisayar tarafındaki öğrenci paneli ve veritabanı sorgularını, ziraat ya da elektrik tarafındaki öğrenci sensör yerleşimini ve eşik değerlerinin sera notlarıyla eşleşmesini üstlenir.

        Sulama vanası otomatik açılmaz, yalnızca uyarı verilir. Süre on haftadır, haftada yaklaşık altı saat; sera ziyareti için hibrit çalışılır. Çıktı çalışan panel, kurulum notu ve iki haftalık deneme kaydıdır.
        """;

    private const string Ivme =
        """
        Kampüsteki altı katlı bir binanın üç katına yerleştirilmiş ivmeölçerlerin son bir yıllık kayıtları vardır. Kayıtlar küçük sarsıntılarda ve rüzgârlı günlerde tetiklenmiştir. Amaç, bu kayıtları açıp katların tepkisini yan yana gösteren bir masaüstü ya da web aracı yazmak ve binanın baskın titreşim frekansını her olay için çıkarmaktır.

        Kayıtlar okunur, taban düzeltmesi yapılır ve her kat için en büyük ivme ile Fourier spektrumu hesaplanır. Araç, olay seçilince üç katın zaman grafiğini ve spektrumunu aynı ekranda gösterir. Olaylar arasında baskın frekansın değişip değişmediği bir tabloda verilir.

        Yapı güvenliği değerlendirmesi yazılmaz, yeni sensör takılmaz. Süre on haftadır, haftada yaklaşık altı saat. Proje bütçesinden aylık burs verilir. Çıktı araç, olay tablosu ve kısa nottur.
        """;

    private static readonly (string Key, string Title, string Description, string[] Skills, string[] Departments,
        int Weeks, int Hours, WorkMode Mode, int Capacity, string? PaidNote, int ApplyInDays)[] Engineering =
    [
        ("beton", "Deneme: Beton numunelerinde 7 ve 28 günlük dayanım", Beton,
            ["Excel", "Python", "yapı malzemesi", "veri analizi"], ["İnşaat Mühendisliği"], 8, 5, WorkMode.Remote, 2, null, 30),
        ("kuyruk", "Deneme: Atölye kuyruğunda sıralama kuralı benzetimi", Kuyruk,
            ["Python", "benzetim", "üretim planlama", "SimPy"], ["Endüstri Mühendisliği"], 10, 6, WorkMode.Remote, 2, null, 40),
        ("hava", "Deneme: İstasyon verisiyle PM2.5 aşım sayımı", Hava,
            ["Python", "zaman serisi", "hava kalitesi", "pandas"], ["Çevre Mühendisliği"], 8, 5, WorkMode.Remote, 3, null, 25),
        ("ekg", "Deneme: EKG kaydında R tepesi bulma", Ekg,
            ["Python", "sinyal işleme", "biyosinyal", "NumPy"], ["Biyomedikal Mühendisliği", "Elektrik-Elektronik Mühendisliği"], 12, 6, WorkMode.Remote, 1, null, 45),
        ("gunes", "Deneme: Çatı güneş santralinde düşük üretim günleri", Gunes,
            ["Python", "enerji sistemleri", "veri analizi", "fotovoltaik"], ["Elektrik-Elektronik Mühendisliği"], 10, 8, WorkMode.Hybrid, 2, null, 35),
        ("motor", "Deneme: DC motorda PID ile hız denetimi", Motor,
            ["Arduino", "C", "PID", "kontrol sistemleri"], ["Mekatronik Mühendisliği", "Elektrik-Elektronik Mühendisliği", "Makine Mühendisliği"], 8, 8, WorkMode.OnSite, 2, null, 20),
        ("cekme", "Deneme: Isıl işlem görmüş alüminyumda çekme verisi", Cekme,
            ["malzeme testleri", "Python", "Excel", "mekanik"], ["Malzeme Bilimi ve Mühendisliği", "Makine Mühendisliği"], 6, 5, WorkMode.Remote, 2, null, 30),
        ("reaktor", "Deneme: Kesikli reaktör verisinden hız sabitleri", Reaktor,
            ["MATLAB", "Python", "reaksiyon kinetiği", "eğri uydurma"], ["Kimya Mühendisliği"], 10, 5, WorkMode.Remote, 1, "Proje bütçesinden aylık burs", 40),
        ("gps", "Deneme: Servis aracı GPS izlerinden durak süreleri", Gps,
            ["QGIS", "Python", "geopandas", "CBS"], ["Harita Mühendisliği", "İnşaat Mühendisliği"], 8, 5, WorkMode.Remote, 2, null, 30),
        ("kanat", "Deneme: Kanat profilinde XFOIL ile tünel verisi karşılaştırması", Kanat,
            ["XFOIL", "aerodinamik", "Python", "MATLAB"], ["Havacılık ve Uzay Mühendisliği", "Makine Mühendisliği"], 10, 6, WorkMode.Remote, 2, null, 50),
        ("kaynak", "Deneme: Kaynak dikişi fotoğraflarında hata sınıflandırma", Kaynak,
            ["Python", "PyTorch", "görüntü işleme", "derin öğrenme"],
            ["Bilgisayar Mühendisliği", "Yapay Zeka ve Veri Mühendisliği", "Makine Mühendisliği", "Malzeme Bilimi ve Mühendisliği"], 12, 8, WorkMode.Remote, 3, null, 35),
        ("sulama", "Deneme: Sera nem sensörleri için uyarı paneli", Sulama,
            ["Python", "FastAPI", "SQL", "IoT"],
            ["Bilgisayar Mühendisliği", "Yazılım Mühendisliği", "Ziraat Mühendisliği", "Elektrik-Elektronik Mühendisliği"], 10, 6, WorkMode.Hybrid, 2, null, 30),
        ("ivme", "Deneme: Bina ivme kayıtlarını katlara göre gösteren araç", Ivme,
            ["Python", "sinyal işleme", "veri görselleştirme", "yapı dinamiği"],
            ["Bilgisayar Mühendisliği", "İnşaat Mühendisliği", "Jeoloji Mühendisliği"], 10, 6, WorkMode.Remote, 2, "Proje bütçesinden aylık burs", 40),
    ];

    // ---- Bilgisayar mühendisliği, yalnızca lisans: açıklamaları farklı uyum düzeylerinde incelemek için (20.12).
    // "?" ile başlayan beceri Tercih edilen, diğerleri Gerekli. Her ilan bir akademisyene düşer (sırayla).
    private static readonly (string Key, string Title, string Description, string[] Skills, int Weeks, int Hours, WorkMode Mode)[] Computer =
    [
        ("haber", "Deneme: Türkçe haber başlıklarında yanıltıcı başlık tespiti",
            "Elde, Türkçe haber sitelerinden toplanmış ve elle “yanıltıcı” ya da “değil” diye etiketlenmiş yaklaşık dört bin başlık vardır. Amaç, başlığın gövde metniyle uyuşup uyuşmadığına bakan basit bir sınıflandırıcı kurmak ve hangi başlık kalıplarının yanıltıcı bulunduğunu göstermektir.\n\nÖnce TF-IDF ile lojistik regresyon taban çizgisi kurulur, ardından hazır bir Türkçe dil modeli ince ayarlanır. Sonuçlar doğruluk ve F1 ile karşılaştırılır, yanlış sınıflanan örneklerden birkaçı notta yorumlanır.\n\nYeni veri toplanmaz. Süre on haftadır, haftada yaklaşık altı saat. Çıktı kod, sonuç tablosu ve kısa rapordur.",
            ["Python", "Doğal dil işleme", "Makine öğrenmesi", "?Hugging Face"], 10, 6, WorkMode.Remote),
        ("randevu", "Deneme: ASP.NET Core ile laboratuvar randevu sistemi",
            "Bölüm laboratuvarındaki cihazlar şu an e-postayla ayrılıyor. Amaç, öğrencinin cihaz ve saat seçip randevu aldığı, sorumlunun onayladığı küçük bir web uygulaması yazmaktır.\n\nUygulama C# ve ASP.NET Core MVC ile yazılır, veriler ilişkisel bir veritabanında tutulur. Çakışan randevu engellenir, iptal edilen saat yeniden açılır. Basit bir yönetim sayfası cihaz ekleyip kapatabilir.\n\nSüre on haftadır, haftada yaklaşık altı saat; haftada bir laboratuvarda görüşülür. Çıktı çalışan uygulama, veritabanı şeması ve kurulum notudur.",
            ["C#", "ASP.NET Core", "SQL", "?Docker"], 10, 6, WorkMode.Hybrid),
        ("ozet", "Deneme: Yapay zekâ destekli ders notu özetleyici",
            "Öğrencilerin paylaştığı ders notları (PDF) uzun ve dağınık. Amaç, bir notu yükleyince bölüm bölüm özet ve beş soruluk kendini sınama listesi üreten bir web servisi yapmaktır.\n\nServis Python ile yazılır ve hazır bir büyük dil modeli API'siyle çalışır. Metin parçalara bölünür, her parça özetlenir, sonra birleştirilir. Özetin nota sadık kalıp kalmadığı yirmi notta elle kontrol edilir.\n\nSüre sekiz haftadır, haftada yaklaşık altı saat. Çıktı servis kodu, basit arayüz ve değerlendirme tablosudur.",
            ["Python", "Büyük dil modelleri (LLM)", "REST API", "?Prompt mühendisliği"], 8, 6, WorkMode.Remote),
        ("mqtt", "Deneme: Kampüs IoT sensörleri için uyarı servisi",
            "Kampüsteki derslik ve laboratuvarlara yerleştirilmiş sıcaklık, nem ve CO2 sensörleri ölçümlerini MQTT ile gönderiyor. Amaç, bu ölçümleri dinleyip eşik aşıldığında uyarı üreten ve son durumu gösteren bir servis yazmaktır.\n\nServis Python ile yazılır; ölçümler bir zaman serisi tablosunda tutulur. Uyarı kuralları bir yapılandırma dosyasından okunur. Basit bir panel her odanın son değerini ve son uyarıyı gösterir.\n\nYeni sensör takılmaz. Süre on haftadır, haftada yaklaşık altı saat.",
            ["Python", "IoT", "SQL", "?Raspberry Pi"], 10, 6, WorkMode.Remote),
        ("takvim", "Deneme: React ile kampüs etkinlik takvimi",
            "Kulüplerin ve bölümlerin etkinlikleri farklı sosyal medya hesaplarında duyuruluyor. Amaç, etkinliklerin tek bir takvimde görüldüğü, bölüme ve türe göre süzülebildiği bir web arayüzü yapmaktır.\n\nArayüz React ile yazılır, veriler hazır bir REST API'den gelir. Takvim, liste ve etkinlik ayrıntısı olmak üzere üç görünüm vardır. Mobil ekranda da kullanılabilir olmalıdır.\n\nSüre sekiz haftadır, haftada yaklaşık beş saat. Çıktı çalışan arayüz ve bileşen belgesidir.",
            ["JavaScript", "React", "REST API", "?TypeScript"], 8, 5, WorkMode.Remote),
        ("kutuphane", "Deneme: Flutter ile kütüphane doluluk uygulaması",
            "Kütüphane girişindeki turnike sayıları anlık olarak bir veritabanına yazılıyor. Amaç, öğrencinin hangi katta ne kadar boş yer olduğunu telefondan gördüğü bir mobil uygulama yapmaktır.\n\nUygulama Flutter ile yazılır, veriler Firebase üzerinden okunur. Kat başına doluluk, gün içindeki yoğunluk grafiği ve “en sakin saat” önerisi gösterilir.\n\nSüre on haftadır, haftada yaklaşık altı saat. Çıktı Android ve iOS için çalışan uygulama ve kısa kullanıcı denemesi notudur.",
            ["Flutter", "Dart", "Firebase"], 10, 6, WorkMode.Remote),
        ("anomali", "Deneme: Ağ trafiğinde anomali tespiti",
            "Açık bir ağ saldırısı veri kümesinde normal trafik ve birkaç saldırı türü etiketli olarak bulunur. Amaç, akış özelliklerinden anormal trafiği ayıran bir model kurmak ve hangi saldırıların kaçtığını göstermektir.\n\nVeri Python ile hazırlanır, gözetimsiz (Isolation Forest) ve gözetimli (gradyan artırma) iki yöntem karşılaştırılır. Saldırı türü başına yakalama oranı tabloyla verilir.\n\nGerçek ağa müdahale edilmez. Süre on haftadır, haftada yaklaşık altı saat.",
            ["Python", "Siber güvenlik", "Makine öğrenmesi", "?Linux"], 10, 6, WorkMode.Remote),
        ("otopark", "Deneme: Kamera görüntülerinden otopark doluluk sayımı",
            "Kampüs otoparkına bakan sabit bir kameradan alınmış, saat başı çekilmiş görüntüler vardır. Amaç, her görüntüde dolu ve boş park yerlerini saymak ve günlük doluluk eğrisini çıkarmaktır.\n\nPark yerleri bir kez elle işaretlenir. Her yer OpenCV ile kırpılır ve küçük bir sınıflandırıcıyla dolu ya da boş diye ayrılır. Gece ve yağmurlu görüntülerdeki hatalar ayrıca raporlanır.\n\nSüre on haftadır, haftada yaklaşık altı saat. Çıktı kod, doğruluk tablosu ve doluluk grafiğidir.",
            ["Python", "OpenCV", "Görüntü işleme", "?Derin öğrenme"], 10, 6, WorkMode.Remote),
        ("kulup", "Deneme: Öğrenci kulüpleri için öneri sistemi",
            "Öğrenci kulüplerine üyelik kayıtları ve öğrencilerin seçtiği ilgi alanları anonim olarak verilmiştir. Amaç, yeni bir öğrenciye katılabileceği üç kulübü öneren basit bir öneri sistemi kurmaktır.\n\nÖnce popülerlik ve ilgi alanı eşleşmesine dayalı iki taban çizgisi kurulur, sonra işbirlikçi süzme denenir. Öneriler geçmiş üyeliklerle sınanır ve isabet oranı karşılaştırılır.\n\nSüre sekiz haftadır, haftada yaklaşık beş saat. Çıktı kod, karşılaştırma tablosu ve kısa nottur.",
            ["Python", "Öneri sistemleri", "SQL", "?Pandas"], 8, 5, WorkMode.Remote),
        ("dagitim", "Deneme: Ders projelerinin Docker ve Kubernetes ile dağıtımı",
            "Bölümde her dönem onlarca öğrenci projesi teslim ediliyor ve çalıştırılması zor oluyor. Amaç, projelerin tek komutla ayağa kalktığı bir dağıtım şablonu ve küçük bir Kubernetes kümesi kurmaktır.\n\nÖrnek üç projeye Dockerfile yazılır, bir CI/CD hattı her teslimde imaj üretir. Kümede her proje kendi ad alanında çalışır, kaynak sınırları konur.\n\nSüre on haftadır, haftada yaklaşık sekiz saat. Çıktı şablon depo, kurulum belgesi ve deneme raporudur.",
            ["Docker", "Kubernetes", "Linux", "CI/CD"], 10, 8, WorkMode.Hybrid),
        ("unity", "Deneme: Unity ile fizik deneyi simülasyonu",
            "Birinci sınıf fizik laboratuvarındaki eğik atış ve sarkaç deneyleri için öğrencilerin evde deneyebileceği bir simülasyon isteniyor. Amaç, parametreleri değiştirilebilen iki etkileşimli sahne yapmaktır.\n\nSahneler Unity ile C# kullanılarak yazılır. Ölçülen değerler tabloya dökülür ve deney föyündeki formüllerle karşılaştırılır. WebGL çıktısıyla tarayıcıda çalışması hedeflenir.\n\nSüre on haftadır, haftada yaklaşık altı saat. Çıktı iki sahne ve kullanım kılavuzudur.",
            ["Unity", "C#", "Bilgisayar grafiği"], 10, 6, WorkMode.Remote),
        ("kuyruk-mesaj", "Deneme: Mesaj kuyruklarının gecikme karşılaştırması",
            "Mikro servis mimarilerinde kullanılan iki mesaj kuyruğu sisteminin (RabbitMQ ve Kafka) yük altında gecikme ve kayıp davranışı ölçülecektir. Amaç, aynı senaryoda iki sistemi karşılaştıran tekrarlanabilir bir deney düzeneği kurmaktır.\n\nÜretici ve tüketiciler Java ile yazılır. Mesaj boyutu ve hızı değiştirilerek gecikme yüzdelikleri ölçülür. Bir düğüm kapatılınca ne olduğu ayrıca gözlenir.\n\nSüre on iki haftadır, haftada yaklaşık sekiz saat. Çıktı deney kodu ve karşılaştırma raporudur.",
            ["Java", "Dağıtık sistemler", "Linux", "?Docker"], 12, 8, WorkMode.Remote),
        ("gorsel", "Deneme: Veri yapıları dersi için görsel öğretim aracı",
            "Veri yapıları dersinde öğrenciler ağaç ve graf algoritmalarını kâğıt üzerinde izlemekte zorlanıyor. Amaç, ikili arama ağacı, yığın ve en kısa yol algoritmalarını adım adım canlandıran bir web aracı yapmaktır.\n\nAraç tarayıcıda JavaScript ile çalışır. Kullanıcı kendi verisini girer, algoritma her adımda hangi düğümü değiştirdiğini renkle gösterir. Ders asistanlarıyla iki oturumda denenir.\n\nSüre sekiz haftadır, haftada yaklaşık beş saat.",
            ["Veri yapıları", "Algoritmalar", "JavaScript", "?HTML / CSS"], 8, 5, WorkMode.Remote),
        ("rag", "Deneme: Yönetmelikler için soru-cevap asistanı",
            "Üniversitenin sınav, staj ve ders kaydı yönetmelikleri uzun PDF'ler hâlinde. Amaç, öğrencinin sorusunu ilgili maddeyi göstererek yanıtlayan bir soru-cevap asistanı yapmaktır.\n\nBelgeler maddelere bölünür, gömme vektörleriyle bir veritabanında aranır ve bulunan maddeler büyük dil modeline verilir (RAG). Yanıtın kaynak maddeyle uyuşması elli soruluk bir kümede kontrol edilir.\n\nSüre on haftadır, haftada yaklaşık altı saat. Çıktı servis, arayüz ve değerlendirme tablosudur.",
            ["Python", "Büyük dil modelleri (LLM)", "Doğal dil işleme", "?PostgreSQL"], 10, 6, WorkMode.Remote),
    ];

    private static async Task EnsureComputerAsync(AppDbContext db, IReadOnlyList<(Guid UserId, string City, InstitutionType Type)> mentors)
    {
        var today = Clock.Today();
        var levels = new List<string> { "Undergraduate:Student", "Undergraduate:Graduate" };
        var departments = Departments(["Bilgisayar Mühendisliği"]);
        for (var i = 0; i < Computer.Length; i++)
        {
            var sample = Computer[i];
            var mentor = mentors[i % mentors.Count];
            if (await db.Listings.AnyAsync(l => l.Slug.StartsWith($"deneme-bm-{sample.Key}-"))) continue;
            var mode = sample.Mode != WorkMode.Remote && !Catalog.IsCity(mentor.City) ? WorkMode.Remote : sample.Mode;
            var listing = new Listing
            {
                MentorId = mentor.UserId,
                Slug = $"deneme-bm-{sample.Key}-{mentor.UserId.ToString("N")[..8]}",
                Title = sample.Title,
                Description = sample.Description.Trim(),
                CandidateLevels = levels.ToList(),
                DepartmentIds = departments.ToList(),
                DurationWeeks = sample.Weeks,
                HoursPerWeek = sample.Hours,
                OutputType = OutputType.Data,
                WorkMode = mode,
                City = mentor.City,
                Capacity = 2,
                Compensation = Compensation.Volunteer,
                InstitutionType = mentor.Type,
                ApplyBy = today.AddDays(30 + i),
                StartsAround = today.AddDays(44 + i),
                Status = ListingStatus.Published,
                WizardStep = 6,
                PublishedAt = DateTimeOffset.UtcNow.AddHours(-i),
            };
            listing.Requirements = sample.Skills.Select(s => new ListingRequirement
            {
                Skill = s.TrimStart('?'),
                Importance = s.StartsWith('?') ? Importance.Preferred : Importance.Required,
            }).ToList();
            db.Listings.Add(listing);
        }
    }

    private static async Task EnsureEngineeringAsync(AppDbContext db, IReadOnlyList<(Guid UserId, string City, InstitutionType Type)> mentors, List<string> levels)
    {
        var today = Clock.Today();
        for (var i = 0; i < Engineering.Length; i++)
        {
            var sample = Engineering[i];
            var mentor = mentors[i % mentors.Count];
            var slug = $"deneme-{sample.Key}-{mentor.UserId.ToString("N")[..8]}";
            if (await db.Listings.AnyAsync(l => l.Slug.StartsWith($"deneme-{sample.Key}-"))) continue;
            // Hibrit ve yerinde ilan şehir ister; akademisyenin şehri geçerli değilse uzaktan yazılır.
            var mode = sample.Mode != WorkMode.Remote && !Catalog.IsCity(mentor.City) ? WorkMode.Remote : sample.Mode;
            db.Listings.Add(new Listing
            {
                MentorId = mentor.UserId,
                Slug = slug,
                Title = sample.Title,
                Description = sample.Description.Trim(),
                CandidateLevels = levels.ToList(),
                Skills = sample.Skills.ToList(),
                DepartmentIds = Departments(sample.Departments),
                DurationWeeks = sample.Weeks,
                HoursPerWeek = sample.Hours,
                OutputType = OutputType.Data,
                WorkMode = mode,
                City = mentor.City,
                Capacity = sample.Capacity,
                Compensation = sample.PaidNote is null ? Compensation.Volunteer : Compensation.Paid,
                CompensationNote = sample.PaidNote,
                InstitutionType = mentor.Type,
                ApplyBy = today.AddDays(sample.ApplyInDays),
                StartsAround = today.AddDays(sample.ApplyInDays + 14),
                Status = ListingStatus.Published,
                WizardStep = 6,
                PublishedAt = DateTimeOffset.UtcNow.AddDays(-i),
            });
        }
    }

    public static async Task EnsureAsync(AppDbContext db)
    {
        await RemoveAsync(db, "metin");
        await RemoveAsync(db, "olcum");

        var mentors = await db.MentorProfiles.AsNoTracking()
            .Select(m => new { m.UserId, m.City, m.InstitutionType })
            .ToListAsync();
        if (mentors.Count == 0) return;

        var levels = new List<string>
        {
            "Associate:Student", "Undergraduate:Student", "Masters:Student", "PhD:Student",
            "Associate:Graduate", "Undergraduate:Graduate", "Masters:Graduate", "PhD:Graduate",
        };
        var samples = new (string Key, string Title, string Description, string[] Skills, string[] Departments, OutputType Output)[]
        {
            ("web", "Deneme: Web arayüzünde gezinme kaydı", Web,
                ["C#", "ASP.NET Core", "PostgreSQL", "HTML"],
                ["Bilgisayar Mühendisliği", "Yazılım Mühendisliği", "Bilişim Sistemleri Mühendisliği"], OutputType.Data),
            ("veri", "Deneme: Açık veriyle durak yoğunluğu", Veri,
                ["Python", "veri analizi", "CSV"],
                ["Bilgisayar Mühendisliği", "Yazılım Mühendisliği", "Yapay Zeka ve Veri Mühendisliği"], OutputType.Data),
            ("sensor", "Deneme: Sensörle oda koşullarının kaydı", Sensor,
                ["gömülü sistemler", "C", "sensör", "seri haberleşme"],
                ["Elektrik-Elektronik Mühendisliği", "Mekatronik Mühendisliği"], OutputType.Data),
            ("rulman", "Deneme: Titreşim kaydında rulman kontrolü", Rulman,
                ["titreşim", "sinyal işleme", "Python", "makine elemanları"],
                ["Makine Mühendisliği"], OutputType.Data),
        };

        foreach (var mentor in mentors)
        {
            foreach (var sample in samples)
            {
                var slug = $"deneme-{sample.Key}-{mentor.UserId.ToString("N")[..8]}";
                var departments = Departments(sample.Departments);
                var row = await db.Listings.FirstOrDefaultAsync(l => l.Slug == slug);
                if (row is null)
                {
                    db.Listings.Add(new Listing
                    {
                        MentorId = mentor.UserId,
                        Slug = slug,
                        Title = sample.Title,
                        Description = sample.Description.Trim(),
                        CandidateLevels = levels.ToList(),
                        Skills = sample.Skills.ToList(),
                        DepartmentIds = departments,
                        DurationWeeks = 10,
                        HoursPerWeek = 6,
                        OutputType = sample.Output,
                        WorkMode = WorkMode.Remote,
                        City = mentor.City,
                        Capacity = 2,
                        Compensation = Compensation.Volunteer,
                        InstitutionType = mentor.InstitutionType,
                        Status = ListingStatus.Published,
                        WizardStep = 6,
                        PublishedAt = DateTimeOffset.UtcNow,
                    });
                    continue;
                }

                row.Title = sample.Title;
                row.Description = sample.Description.Trim();
                row.Skills = sample.Skills.ToList();
                row.DepartmentIds = departments;
                row.OutputType = sample.Output;
                row.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }
        await EnsureEngineeringAsync(db, mentors.Select(m => (m.UserId, m.City, m.InstitutionType)).ToList(), levels);
        await EnsureComputerAsync(db, mentors.Select(m => (m.UserId, m.City, m.InstitutionType)).ToList());
        await db.SaveChangesAsync();
    }

    private static List<int> Departments(IEnumerable<string> names) =>
        names.Select(n => Catalog.Departments.First(d => d.Name == n).Id).ToList();

    private static async Task RemoveAsync(AppDbContext db, string key)
    {
        var prefix = $"deneme-{key}-";
        var listings = await db.Listings.Where(l => l.Slug.StartsWith(prefix))
            .Include(l => l.Applications).ThenInclude(a => a.Project!).ThenInclude(p => p.CheckIns)
            .Include(l => l.Applications).ThenInclude(a => a.Project!).ThenInclude(p => p.Evaluations)
            .Include(l => l.Applications).ThenInclude(a => a.Project!).ThenInclude(p => p.ReferenceLetter)
            .ToListAsync();
        if (listings.Count == 0) return;

        var ids = listings.Select(l => l.Id).ToList();
        db.ListingSummaries.RemoveRange(await db.ListingSummaries.Where(s => ids.Contains(s.ListingId)).ToListAsync());
        db.MatchResults.RemoveRange(await db.MatchResults.Where(m => ids.Contains(m.ListingId)).ToListAsync());
        foreach (var listing in listings)
        {
            foreach (var application in listing.Applications)
            {
                if (application.Project is null) continue;
                db.CheckIns.RemoveRange(application.Project.CheckIns);
                db.Evaluations.RemoveRange(application.Project.Evaluations);
                if (application.Project.ReferenceLetter is not null) db.Remove(application.Project.ReferenceLetter);
                db.Remove(application.Project);
            }
            db.Applications.RemoveRange(listing.Applications);
        }
        db.Listings.RemoveRange(listings);
        await db.SaveChangesAsync();
    }
}
