using System.Text.Json;

namespace Asisteer.Data;

public record SkillGroup(string Key, string Name, string[] Skills);

/// <summary>
/// Beceri seçicisinin listesi: gruplar ve her bölüme uygun gruplar.
/// Beceri adlarında virgül olmamalı; profil becerileri virgülle ayrılarak saklanır.
/// </summary>
public static class SkillCatalog
{
    public static IReadOnlyList<SkillGroup> Groups { get; } =
    [
        // Ortak
        new("research", "Araştırma ve akademik çalışma",
            ["Literatür taraması", "Akademik yazım", "Zotero / Mendeley", "Veri toplama", "Anket tasarımı", "Rapor yazımı",
             "Sunum hazırlama", "Proje yönetimi", "LaTeX", "Excel"]),
        new("languages", "Yabancı diller",
            ["İngilizce", "Almanca", "Fransızca", "Arapça", "Rusça", "İspanyolca", "İtalyanca", "Japonca", "Çince", "Korece"]),

        // Bilişim
        new("prog", "Programlama dilleri",
            ["Python", "Java", "C", "C++", "C#", "JavaScript", "TypeScript", "Go", "Rust", "Kotlin", "Swift", "PHP", "R", "MATLAB", "SQL",
             "Dart"]),
        new("web", "Web ve mobil geliştirme",
            ["HTML / CSS", "React", "Angular", "Vue.js", "Node.js", "ASP.NET Core", "Spring Boot", "Django", "Flask", "REST API",
             "Flutter", "React Native", "Android geliştirme", "iOS geliştirme", "Next.js", "Express.js", "Laravel", "Firebase",
             "GraphQL"]),
        new("data_ai", "Veri bilimi ve yapay zeka",
            ["Yapay zeka", "Makine öğrenmesi", "Derin öğrenme", "Doğal dil işleme", "Bilgisayarla görü", "Görüntü işleme",
             "Büyük dil modelleri (LLM)", "Üretken yapay zeka", "Prompt mühendisliği", "Öneri sistemleri", "Veri madenciliği",
             "Veri analizi", "Veri görselleştirme", "Pandas", "NumPy", "scikit-learn", "TensorFlow", "PyTorch", "Keras", "OpenCV",
             "Hugging Face", "Büyük veri (Spark)", "Pekiştirmeli öğrenme"]),
        new("db", "Veritabanları",
            ["PostgreSQL", "MySQL", "Microsoft SQL Server", "MongoDB", "Redis", "SQLite", "Oracle Database", "Veri modelleme", "ETL"]),
        new("infra", "Altyapı ve araçlar",
            ["Git", "Linux", "Docker", "Kubernetes", "CI/CD", "DevOps", "Bulut bilişim", "AWS", "Microsoft Azure", "Google Cloud",
             "Siber güvenlik", "Ağ güvenliği", "Sızma testi", "Blokzincir", "Yazılım testi"]),
        new("cs_theory", "Bilgisayar bilimi temelleri",
            ["Algoritmalar", "Veri yapıları", "İşletim sistemleri", "Bilgisayar ağları", "Dağıtık sistemler", "Paralel programlama",
             "Yazılım mimarisi", "Nesne yönelimli tasarım", "Derleyiciler"]),
        new("game", "Oyun geliştirme ve 3B",
            ["Unreal Engine", "Unity", "Godot", "Blender", "3B modelleme", "3B animasyon", "Oyun tasarımı", "Bilgisayar grafiği"]),
        new("is", "Bilgi sistemleri ve iş analizi",
            ["İş analizi", "Süreç modelleme (BPMN)", "UML", "Gereksinim analizi", "Agile / Scrum", "Jira", "ERP sistemleri", "Power BI",
             "Tableau"]),

        // Elektrik, elektronik, kontrol
        new("ee_circuits", "Devre ve elektronik",
            ["Analog devre tasarımı", "Dijital devre tasarımı", "PCB tasarımı", "Güç elektroniği", "Sinyal işleme",
             "Haberleşme sistemleri", "Anten ve RF tasarımı", "Elektrik makineleri", "Yenilenebilir enerji sistemleri", "VLSI tasarımı"]),
        new("embedded", "Gömülü sistemler",
            ["Arduino", "Raspberry Pi", "STM32", "Mikrodenetleyici programlama", "FPGA", "VHDL", "Verilog", "Gerçek zamanlı sistemler", "IoT", "ESP32", "FreeRTOS", "CAN bus"]),
        new("ee_tools", "Tasarım ve simülasyon araçları",
            ["MATLAB / Simulink", "LTspice", "Altium Designer", "KiCad", "LabVIEW", "Osiloskop kullanımı", "Multisim", "PSpice", "Xilinx Vivado", "Intel Quartus", "Cadence Virtuoso"]),
        new("control", "Kontrol ve otomasyon",
            ["Kontrol sistemleri", "PID ayarı", "PLC programlama", "SCADA", "Robotik", "ROS", "Sensör entegrasyonu", "Mekatronik",
             "Otonom sistemler", "Model öngörülü kontrol (MPC)", "Bulanık mantık denetimi", "Sistem tanılama", "Hareket planlama", "SLAM", "Endüstriyel robot programlama", "Siemens TIA Portal"]),

        // Makine, üretim, havacılık
        new("mech_design", "Tasarım ve modelleme",
            ["SolidWorks", "AutoCAD", "CATIA", "Siemens NX", "Fusion 360", "Teknik resim", "GD&T", "PTC Creo", "Autodesk Inventor", "Solid Edge", "Makine elemanları tasarımı"]),
        new("mech_sim", "Analiz ve simülasyon",
            ["ANSYS", "Sonlu elemanlar analizi", "Hesaplamalı akışkanlar dinamiği (CFD)", "Abaqus", "COMSOL", "Isı transferi", "Titreşim analizi",
             "Termodinamik", "Akışkanlar mekaniği", "Mukavemet", "OpenFOAM", "Ansys Fluent", "STAR-CCM+", "LS-DYNA", "HyperMesh", "MSC Nastran", "Topoloji optimizasyonu"]),
        new("manufacturing", "Üretim",
            ["CNC programlama", "3B yazıcı", "Eklemeli imalat", "Kaynak teknolojileri", "Kalite kontrol", "Yalın üretim", "Malzeme seçimi", "Talaşlı imalat", "Plastik enjeksiyon", "Sac metal şekillendirme", "Kalıp tasarımı", "Mastercam", "Koordinat ölçüm makinesi (CMM)"]),
        new("aero", "Havacılık ve uzay",
            ["Aerodinamik", "Uçuş mekaniği", "İtki sistemleri", "Kompozit malzemeler", "Yapısal analiz", "Uydu sistemleri", "İnsansız hava araçları (İHA)", "Uçak tasarımı", "XFLR5", "Roket motoru tasarımı"]),

        // İnşaat, harita, yer bilimleri
        new("civil", "Yapı ve inşaat",
            ["Yapı statiği", "Betonarme tasarım", "Çelik yapılar", "Deprem mühendisliği", "Geoteknik", "Ulaştırma planlama", "Hidrolik", "Yapım yönetimi", "Zemin mekaniği", "Zemin iyileştirme", "Hidroloji", "Kıyı mühendisliği", "Trafik mühendisliği", "Karayolu tasarımı", "Yapı malzemeleri", "Beton teknolojisi", "Yapı sağlığı izleme", "Deprem performans değerlendirmesi"]),
        new("civil_tools", "Mühendislik yazılımları",
            ["SAP2000", "ETABS", "AutoCAD Civil 3D", "Revit", "BIM", "Primavera P6", "MS Project", "ideCAD", "STA4CAD", "Probina Orion", "Tekla Structures", "Navisworks", "PLAXIS", "OpenSees", "HEC-RAS", "HEC-HMS"]),
        new("gis", "Coğrafi bilgi sistemleri",
            ["ArcGIS", "QGIS", "Uzaktan algılama", "Fotogrametri", "GNSS ölçmeleri", "Kartografya", "Mekânsal analiz", "Jeodezi", "Dengeleme hesabı", "Kadastro", "Mühendislik ölçmeleri", "Netcad", "Google Earth Engine", "ERDAS Imagine", "ENVI", "LiDAR", "Agisoft Metashape", "Pix4D"]),
        new("geo", "Yer bilimleri",
            ["Saha jeolojisi", "Mineraloji", "Petrografi", "Hidrojeoloji", "Jeofizik yöntemler", "Jeolojik haritalama", "Yapısal jeoloji", "Sedimantoloji", "Jeokimya", "Mühendislik jeolojisi", "Paleontoloji"]),

        // Endüstri
        new("ie", "Endüstri mühendisliği yöntemleri",
            ["Yöneylem araştırması", "Optimizasyon", "Doğrusal programlama", "Simülasyon modelleme", "Tedarik zinciri yönetimi",
             "Üretim planlama", "Kalite yönetimi", "Altı Sigma", "Ergonomi", "Karar analizi", "Tesis planlama", "Envanter yönetimi", "Çizelgeleme", "Metasezgisel algoritmalar", "Tamsayılı programlama", "Çok kriterli karar verme", "AHP", "TOPSIS", "Veri zarflama analizi", "İstatistiksel süreç kontrolü", "Talep tahmini", "İş etüdü"]),
        new("ie_tools", "Optimizasyon araçları",
            ["GAMS", "CPLEX", "Gurobi", "Excel Solver", "Minitab", "AnyLogic", "Arena", "FlexSim"]),

        // Kimya, çevre, gıda, malzeme
        new("lab_chem", "Kimya laboratuvarı",
            ["Titrasyon", "UV-Vis spektroskopisi", "FTIR", "HPLC", "GC-MS", "NMR yorumlama", "Numune hazırlama", "Laboratuvar güvenliği", "Sentez", "Raman spektroskopisi", "Atomik absorpsiyon spektroskopisi (AAS)", "ICP-OES", "Floresans spektroskopisi", "LC-MS", "Elektrokimya", "Döngüsel voltametri"]),
        new("chem_eng", "Proses mühendisliği",
            ["Kütle ve enerji denklikleri", "Reaktör tasarımı", "Ayırma prosesleri", "Aspen Plus", "Proses kontrolü", "Termodinamik", "Proses simülasyonu", "Aspen HYSYS", "ChemCAD", "DWSIM", "Biyoproses mühendisliği", "Fermantasyon", "Biyoreaktör tasarımı", "Kataliz", "Adsorpsiyon", "Membran prosesleri"]),
        new("env", "Çevre",
            ["Su ve atık su arıtımı", "Hava kalitesi", "Atık yönetimi", "Çevresel etki değerlendirmesi", "Yaşam döngüsü analizi",
             "Sürdürülebilirlik", "Karbon ayak izi", "Hidroloji", "Su kalitesi ölçümü", "Hava kirliliği modelleme", "AERMOD", "Biyolojik arıtma", "Remediasyon", "SimaPro", "OpenLCA"]),
        new("food", "Gıda",
            ["Gıda analizi", "Gıda mikrobiyolojisi", "HACCP", "Duyusal analiz", "Gıda prosesleri", "Ürün geliştirme", "Gıda güvenliği", "Gıda kimyası", "Gıda ambalajlama", "Fonksiyonel gıdalar", "Raf ömrü analizi", "Tekstür analizi"]),
        new("materials", "Malzeme karakterizasyonu",
            ["SEM", "XRD", "Mekanik testler", "Metalografi", "Polimerler", "Seramikler", "Nanomalzemeler", "TEM", "XPS", "Termal analiz", "DSC", "TGA", "Sertlik ölçümü", "Çekme testi", "Yorulma testi", "Kompozit malzemeler"]),

        // Biyoloji
        new("lab_bio", "Moleküler ve hücre biyolojisi",
            ["PCR", "qPCR", "Western blot", "ELISA", "Hücre kültürü", "DNA izolasyonu", "Jel elektroforezi", "Mikroskopi", "CRISPR", "Klonlama", "Akış sitometrisi", "İmmünohistokimya", "Protein saflaştırma", "Yeni nesil dizileme"]),
        new("bioinfo", "Biyoinformatik",
            ["Dizi analizi", "BLAST", "Genomik veri analizi", "Bioconductor", "Filogenetik", "Protein yapı analizi", "RNA-seq analizi"]),
        new("ecology", "Saha ve ekoloji",
            ["Saha örneklemesi", "Tür teşhisi", "Biyoçeşitlilik ölçümü", "Ekolojik modelleme", "Herbaryum çalışması"]),
        new("biomed", "Biyomedikal",
            ["Biyosinyal işleme", "Tıbbi görüntü işleme", "Biyomalzemeler", "Medikal cihaz tasarımı", "Biyomekanik", "Doku mühendisliği", "Biyosensörler", "EEG analizi", "EKG analizi", "3D Slicer"]),

        // Sağlık
        new("clinical", "Klinik araştırma",
            ["Klinik çalışma tasarımı", "Hasta verisi toplama", "Olgu sunumu yazımı", "İyi klinik uygulamalar", "Etik kurul başvurusu",
             "Sistematik derleme", "Meta-analiz", "Randomize kontrollü çalışma"]),
        new("biostat", "Biyoistatistik",
            ["SPSS", "R", "Stata", "Sağkalım analizi", "Epidemiyolojik yöntemler", "Örneklem hesabı", "GraphPad Prism", "Lojistik regresyon"]),
        new("pharm", "Eczacılık",
            ["Farmakoloji", "Farmasötik teknoloji", "İlaç analizi", "Farmakokinetik", "Fitoterapi", "Klinik eczacılık"]),
        new("nursing", "Hemşirelik ve bakım",
            ["Hasta bakımı", "Hasta eğitimi", "Sağlık taraması", "Bakım planı hazırlama", "Ölçek uygulama", "Doğum öncesi bakım", "Doğum sonu bakım"]),
        new("rehab", "Rehabilitasyon ve egzersiz",
            ["Egzersiz programı hazırlama", "Hareket analizi", "Manuel terapi", "Fonksiyonel değerlendirme", "Postür analizi"]),
        new("nutrition", "Beslenme",
            ["Diyet planlama", "Antropometrik ölçüm", "Besin tüketim kaydı", "BeBiS", "Toplum beslenmesi"]),
        new("dental", "Diş hekimliği",
            ["Ağız sağlığı taraması", "Dental görüntüleme", "Dental materyaller", "Klinik gözlem"]),
        new("vet", "Veteriner hekimlik",
            ["Hayvan muayenesi", "Hayvan refahı", "Veteriner mikrobiyoloji", "Zootekni", "Laboratuvar hayvanlarıyla çalışma"]),
        new("health_mgmt", "Sağlık yönetimi",
            ["Sağlık politikası analizi", "Hastane yönetimi", "Sağlık ekonomisi", "Kalite akreditasyonu", "Sağlık bilişimi"]),

        // Temel bilimler
        new("math", "Matematik",
            ["Lineer cebir", "Diferansiyel denklemler", "Sayısal analiz", "Olasılık teorisi", "Matematiksel modelleme", "Optimizasyon",
             "Kriptografi", "Graf teorisi"]),
        new("stats", "İstatistik ve analiz",
            ["Regresyon analizi", "Zaman serisi analizi", "Deney tasarımı", "Bayesçi istatistik", "Çok değişkenli analiz", "SPSS", "R", "Stata", "SAS", "Faktör analizi", "Yapısal eşitlik modellemesi"]),
        new("physics", "Fizik",
            ["Kuantum mekaniği", "Katı hal fiziği", "Optik", "Parçacık fiziği", "Deneysel düzenek kurma", "Monte Carlo simülasyonu"]),
        new("sci_comp", "Bilimsel hesaplama",
            ["Python", "MATLAB", "Fortran", "C++", "Mathematica", "Yüksek başarımlı hesaplama", "Yoğunluk fonksiyonel teorisi", "VASP", "Quantum ESPRESSO", "Moleküler dinamik simülasyonu", "LAMMPS", "GROMACS"]),
        new("astro", "Astronomi",
            ["Gözlem planlama", "Fotometri", "Tayfsal analiz", "Astropy", "Teleskop kullanımı"]),
        new("actuary", "Aktüerya ve risk",
            ["Risk modelleme", "Hayat sigortası matematiği", "Hasar modelleme", "Finansal matematik", "Excel VBA"]),

        // Sosyal ve beşerî bilimler
        new("social_methods", "Sosyal bilim yöntemleri",
            ["Nitel araştırma", "Nicel araştırma", "Derinlemesine görüşme", "Odak grup", "Anket tasarımı", "Etnografi",
             "İçerik analizi", "Söylem analizi", "Saha çalışması", "Tematik analiz", "Temellendirilmiş kuram", "Karma yöntem araştırması"]),
        new("social_tools", "Analiz araçları",
            ["SPSS", "NVivo", "MAXQDA", "R", "Stata", "AMOS", "JASP", "Jamovi", "SmartPLS", "LISREL", "ATLAS.ti"]),
        new("psych", "Psikoloji",
            ["Deney tasarımı", "Psikometri", "Ölçek geliştirme", "Bilişsel testler", "Gözlem kodlama", "PsychoPy", "E-Prime", "Klinik görüşme", "Göz izleme"]),
        new("counsel", "Psikolojik danışmanlık",
            ["Psikolojik danışma becerileri", "Grup çalışması yürütme", "Rehberlik programı hazırlama", "Ölçek uygulama", "Vaka takibi"]),
        new("humanities", "Beşerî bilimler",
            ["Arşiv çalışması", "Kaynak eleştirisi", "Osmanlı Türkçesi", "Paleografi", "Metin çözümleme", "Kavram analizi", "Akademik çeviri"]),
        new("archaeo", "Arkeoloji",
            ["Kazı çalışması", "Buluntu belgeleme", "Seramik analizi", "Arkeolojik çizim", "Fotogrametri", "Müze envanteri"]),
        new("politics", "Siyaset ve uluslararası ilişkiler",
            ["Politika analizi", "Karşılaştırmalı siyaset", "Dış politika analizi", "Kamuoyu araştırması", "Medya takibi", "Uluslararası hukuk"]),
        new("social_work", "Sosyal hizmet",
            ["Vaka yönetimi", "Saha ziyareti", "İhtiyaç analizi", "Gönüllü koordinasyonu", "Sosyal politika"]),

        // İktisadi ve idari bilimler
        new("econ", "İktisat ve ekonometri",
            ["Ekonometri", "Panel veri analizi", "Zaman serisi analizi", "EViews", "Stata", "Makroekonomik modelleme", "Politika değerlendirmesi", "Eşbütünleşme analizi", "Gretl"]),
        new("finance", "Finans",
            ["Finansal analiz", "Değerleme", "Portföy yönetimi", "Risk yönetimi", "Finansal modelleme", "Muhasebe", "Vergi mevzuatı"]),
        new("business", "İşletme ve yönetim",
            ["Pazar araştırması", "Pazarlama stratejisi", "Dijital pazarlama", "Tüketici davranışı", "İnsan kaynakları", "Stratejik yönetim",
             "Girişimcilik", "İş planı hazırlama", "Vaka analizi", "CRM", "Örgütsel davranış"]),
        new("logistics", "Lojistik ve ticaret",
            ["Tedarik zinciri yönetimi", "Dış ticaret işlemleri", "Gümrük mevzuatı", "Depo yönetimi", "Lojistik planlama"]),
        new("office", "Veri ve raporlama araçları",
            ["Excel ileri düzey", "Power BI", "Tableau", "SQL", "Python", "SPSS"]),

        // Hukuk
        new("law", "Hukuk",
            ["Hukuki araştırma", "İçtihat taraması", "Mevzuat analizi", "Dilekçe yazımı", "Karşılaştırmalı hukuk", "KVKK",
             "İnsan hakları hukuku", "Ticaret hukuku", "Uluslararası hukuk", "Ceza hukuku", "İdare hukuku", "Anayasa hukuku", "Medeni hukuk", "İş hukuku", "Bilişim hukuku"]),
        new("law_tools", "Hukuk veri tabanları",
            ["Lexpera", "Kazancı", "HeinOnline", "Westlaw"]),

        // İletişim ve medya
        new("comm", "İletişim ve içerik",
            ["Haber yazımı", "Röportaj", "İçerik stratejisi", "Sosyal medya yönetimi", "Kurumsal iletişim", "Kampanya planlama",
             "Metin yazarlığı", "Medya analizi"]),
        new("media", "Medya üretimi",
            ["Video çekimi", "Video kurgu", "Adobe Premiere", "DaVinci Resolve", "Fotoğrafçılık", "Podcast üretimi", "Senaryo yazımı", "Ses kaydı", "Final Cut Pro"]),
        new("digital", "Dijital yayıncılık",
            ["Google Analytics", "SEO", "Web yayıncılığı", "Veri gazeteciliği", "Canva", "WordPress"]),

        // Tasarım ve mimarlık
        new("arch", "Mimari tasarım",
            ["Mimari proje çizimi", "Maket yapımı", "Kentsel tasarım", "Restorasyon", "Rölöve", "Sürdürülebilir tasarım", "Yapı fiziği", "Parametrik tasarım", "Lazer tarama"]),
        new("arch_tools", "Tasarım yazılımları",
            ["AutoCAD", "Revit", "Rhino", "Grasshopper", "SketchUp", "3ds Max", "Lumion", "V-Ray", "Adobe Photoshop", "ArchiCAD", "Dynamo", "Enscape", "Twinmotion"]),
        new("planning", "Şehir planlama",
            ["Kentsel analiz", "Arazi kullanım planlaması", "Kentsel dönüşüm", "Ulaşım planlama", "Katılımcı planlama", "Mekân dizimi analizi"]),
        new("graphic", "Görsel tasarım",
            ["Adobe Illustrator", "Adobe Photoshop", "Adobe InDesign", "Figma", "Tipografi", "Kurumsal kimlik", "İllüstrasyon", "After Effects"]),
        new("product", "Ürün ve kullanıcı deneyimi",
            ["Kullanıcı araştırması", "Prototipleme", "UX tasarımı", "UI tasarımı", "Ürün tasarımı", "3B modelleme", "Ergonomi", "Adobe XD", "Kullanılabilirlik testi"]),
        new("landscape", "Peyzaj",
            ["Bitki bilgisi", "Peyzaj planlama", "Peyzaj proje çizimi", "Ekolojik planlama", "Saha analizi"]),

        // Dil ve edebiyat
        new("lit", "Dil ve edebiyat",
            ["Metin çözümleme", "Edebiyat eleştirisi", "Yaratıcı yazarlık", "Redaksiyon", "Eski Türk edebiyatı", "Karşılaştırmalı edebiyat"]),
        new("translation", "Çeviri",
            ["Yazılı çeviri", "Ardıl çeviri", "Simultane çeviri", "SDL Trados", "MemoQ", "Altyazı çevirisi", "Terminoloji yönetimi", "Makine çevirisi sonrası düzenleme"]),
        new("linguistics", "Dilbilim",
            ["Fonetik analiz", "Praat", "Sözdizim analizi", "Derlem oluşturma", "Sosyodilbilim", "Dil edinimi", "Doğal dil işleme"]),

        // Eğitim
        new("edu", "Eğitim ve öğretim",
            ["Ders planı hazırlama", "Materyal geliştirme", "Ölçme ve değerlendirme", "Sınıf yönetimi", "Öğretim tasarımı",
             "Eğitim teknolojileri", "Kaynaştırma eğitimi", "Çocuk gelişimi gözlemi", "Moodle", "STEM eğitimi", "Yabancı dil öğretimi", "İlk okuma yazma öğretimi", "Bireyselleştirilmiş eğitim programı hazırlama"]),
        new("edu_research", "Eğitim araştırmaları",
            ["Eylem araştırması", "Ölçek geliştirme", "Gözlem formu hazırlama", "SPSS", "NVivo"]),

        // Tarım, orman, su ürünleri
        new("agri", "Tarım ve bitki bilimleri",
            ["Bitki yetiştiriciliği", "Toprak analizi", "Bitki koruma", "Sera yönetimi", "Tarla denemesi kurma", "Hassas tarım", "Tohum bilimi", "Sulama sistemleri", "Bitki ıslahı", "Tarımsal mekanizasyon", "Bitki besleme"]),
        new("forest", "Ormancılık",
            ["Orman envanteri", "Ağaç ölçümü", "Orman ekolojisi", "Silvikültür", "Orman yangını yönetimi"]),
        new("aqua", "Su ürünleri",
            ["Balık yetiştiriciliği", "Su kalitesi ölçümü", "Balıkçılık biyolojisi", "Deniz ekolojisi", "Örnekleme teknikleri"]),

        // Sanat, spor, turizm
        new("music", "Müzik",
            ["Enstrüman icrası", "Armoni", "Müzik teorisi", "Kompozisyon", "Ses kaydı ve miksaj", "Logic Pro", "Ableton Live",
             "Sibelius / MuseScore", "Müzikoloji araştırması"]),
        new("fine_arts", "Güzel sanatlar",
            ["Resim", "Heykel", "Seramik", "Baskı resim", "Sanat tarihi araştırması", "Küratörlük", "Sergi tasarımı", "Dijital sanat", "İkonografik analiz"]),
        new("sports", "Spor bilimleri",
            ["Antrenman programlama", "Performans testleri", "Hareket analizi", "Spor fizyolojisi", "Spor psikolojisi",
             "Kinantropometri", "Spor beslenmesi", "Spor yönetimi"]),
        new("tourism", "Turizm",
            ["Turizm pazarlaması", "Otel yönetimi", "Rezervasyon sistemleri", "Etkinlik yönetimi", "Destinasyon analizi",
             "Misafir ilişkileri", "Gastronomi", "Menü planlama", "Mutfak uygulamaları"]),
        // Beceri ağı genişletmesi (17.12)
        new("telecom", "Haberleşme ve RF",
            ["Haberleşme sistemleri", "Kablosuz haberleşme", "Mobil ağlar (5G)", "Optik haberleşme", "Anten ve RF tasarımı", "Mikrodalga devre tasarımı", "Radar sistemleri", "Yazılım tanımlı radyo (SDR)", "GNU Radio", "HFSS", "CST Studio Suite", "Sinyal işleme"]),
        new("power_energy", "Elektrik enerji sistemleri",
            ["Güç sistemleri analizi", "Yük akışı analizi", "Koruma ve röle koordinasyonu", "Akıllı şebekeler", "Enerji depolama sistemleri", "Batarya yönetim sistemleri", "Yenilenebilir enerji sistemleri", "Güneş enerjisi sistemleri", "Rüzgar enerjisi sistemleri", "Güç elektroniği", "Elektrik makineleri", "DIgSILENT PowerFactory", "ETAP", "PSCAD", "PVsyst", "HOMER Pro"]),
        new("thermal_energy", "Isı ve enerji sistemleri",
            ["Termodinamik", "Isı transferi", "Enerji verimliliği", "HVAC sistemleri", "Isı değiştirici tasarımı", "Yanma", "Yakıt hücreleri", "Hidrojen teknolojileri", "Bina enerji simülasyonu", "EnergyPlus", "TRNSYS", "EES"]),
        new("automotive", "Otomotiv",
            ["Taşıt dinamiği", "İçten yanmalı motorlar", "Elektrikli araçlar", "Batarya yönetim sistemleri", "ADAS", "AUTOSAR", "CarSim", "GT-SUITE"]),
        new("marine", "Gemi ve deniz teknolojisi",
            ["Gemi tasarımı", "Gemi hidrodinamiği", "Gemi direnci ve sevki", "Gemi stabilitesi", "Gemi yapıları", "Açık deniz yapıları", "Maxsurf"]),
        new("metallurgy", "Metalurji",
            ["Isıl işlem", "Döküm teknolojisi", "Toz metalurjisi", "Korozyon", "Ekstraktif metalurji", "Kırılma mekaniği", "Kaplama teknolojileri", "Thermo-Calc", "Metalografi", "Kaynak teknolojileri"]),
        new("textile", "Tekstil",
            ["Lif teknolojisi", "İplik teknolojisi", "Dokuma teknolojisi", "Örme teknolojisi", "Boyama ve terbiye", "Teknik tekstiller", "Akıllı tekstiller", "Tekstil testleri", "Konfeksiyon teknolojisi", "Elektroeğirme"]),
        new("mining", "Madencilik",
            ["Açık ocak madenciliği", "Yeraltı madenciliği", "Maden planlama", "Kaya mekaniği", "Patlatma tasarımı", "Cevher hazırlama", "Flotasyon", "Kaynak ve rezerv kestirimi", "Jeoistatistik", "Maden havalandırması", "Surpac", "Datamine"]),
        new("petroleum", "Petrol ve doğal gaz",
            ["Rezervuar mühendisliği", "Rezervuar simülasyonu", "Sondaj mühendisliği", "Petrofizik", "Kuyu logu analizi", "PVT analizi", "Petrel"]),
        new("geophysics", "Jeofizik",
            ["Jeofizik yöntemler", "Sismik veri işleme", "Sismik yorumlama", "Sismoloji", "Gravite ve manyetik yöntemler", "Elektrik özdirenç yöntemi", "Yer radarı (GPR)", "Mikrotremor ölçümleri", "Jeofizik ters çözüm"]),
    ];

    /// <summary>Her bölümün sonuna eklenen ortak gruplar.</summary>
    public static readonly string[] CommonGroups = ["research", "languages"];

    private static readonly Dictionary<string, string[]> GroupsByDepartmentName = new()
    {
        ["Mimarlık"] = ["arch", "arch_tools", "planning"],
        ["İç Mimarlık"] = ["arch", "arch_tools", "product"],
        ["Şehir ve Bölge Planlama"] = ["planning", "gis", "arch_tools", "social_methods"],
        ["Peyzaj Mimarlığı"] = ["landscape", "arch_tools", "gis"],
        ["Endüstriyel Tasarım"] = ["product", "mech_design", "graphic"],
        ["Grafik Tasarım"] = ["graphic", "product", "media"],
        ["Bilgisayar Mühendisliği"] = ["prog", "web", "data_ai", "db", "infra", "cs_theory", "game", "embedded"],
        ["Yazılım Mühendisliği"] = ["prog", "web", "db", "infra", "cs_theory", "data_ai", "game"],
        ["Elektrik-Elektronik Mühendisliği"] = ["ee_circuits", "embedded", "ee_tools", "control", "prog", "data_ai", "telecom", "power_energy"],
        ["Makine Mühendisliği"] = ["mech_design", "mech_sim", "manufacturing", "control", "thermal_energy", "automotive"],
        ["İnşaat Mühendisliği"] = ["civil", "civil_tools", "gis"],
        ["Endüstri Mühendisliği"] = ["ie", "ie_tools", "data_ai", "is", "manufacturing"],
        ["Kimya Mühendisliği"] = ["chem_eng", "lab_chem", "materials", "env"],
        ["Çevre Mühendisliği"] = ["env", "lab_chem", "gis"],
        ["Gıda Mühendisliği"] = ["food", "lab_chem", "lab_bio"],
        ["Biyomedikal Mühendisliği"] = ["biomed", "embedded", "ee_tools", "lab_bio", "prog", "data_ai", "materials"],
        ["Malzeme Bilimi ve Mühendisliği"] = ["materials", "lab_chem", "mech_sim", "metallurgy"],
        ["Jeoloji Mühendisliği"] = ["geo", "gis", "geophysics"],
        ["Harita Mühendisliği"] = ["gis", "sci_comp", "civil_tools"],
        ["Havacılık ve Uzay Mühendisliği"] = ["aero", "mech_design", "mech_sim", "control"],
        ["Mekatronik Mühendisliği"] = ["control", "embedded", "mech_design", "ee_circuits", "prog", "data_ai"],
        ["Yapay Zeka ve Veri Mühendisliği"] = ["data_ai", "prog", "db", "stats", "infra"],
        ["Bilişim Sistemleri Mühendisliği"] = ["prog", "web", "db", "is", "infra"],
        ["Matematik"] = ["math", "sci_comp", "stats"],
        ["İstatistik"] = ["stats", "data_ai", "sci_comp"],
        ["Fizik"] = ["physics", "sci_comp", "math"],
        ["Kimya"] = ["lab_chem", "materials", "sci_comp"],
        ["Biyoloji"] = ["lab_bio", "ecology", "bioinfo", "biostat"],
        ["Moleküler Biyoloji ve Genetik"] = ["lab_bio", "bioinfo", "biostat"],
        ["Astronomi"] = ["astro", "physics", "sci_comp"],
        ["Aktüerya Bilimleri"] = ["actuary", "stats", "finance"],
        ["Tıp"] = ["clinical", "biostat", "lab_bio"],
        ["Diş Hekimliği"] = ["dental", "clinical", "biostat"],
        ["Eczacılık"] = ["pharm", "lab_chem", "clinical"],
        ["Hemşirelik"] = ["nursing", "clinical", "biostat"],
        ["Fizyoterapi ve Rehabilitasyon"] = ["rehab", "clinical", "biostat"],
        ["Beslenme ve Diyetetik"] = ["nutrition", "clinical", "biostat"],
        ["Veteriner Hekimlik"] = ["vet", "lab_bio", "biostat"],
        ["Sağlık Yönetimi"] = ["health_mgmt", "biostat", "social_methods"],
        ["Halk Sağlığı"] = ["biostat", "clinical", "health_mgmt", "social_methods"],
        ["Psikoloji"] = ["psych", "social_methods", "social_tools"],
        ["Sosyoloji"] = ["social_methods", "social_tools"],
        ["Antropoloji"] = ["social_methods", "humanities", "social_tools"],
        ["Felsefe"] = ["humanities", "lit"],
        ["Tarih"] = ["humanities", "archaeo"],
        ["Arkeoloji"] = ["archaeo", "humanities", "gis"],
        ["Coğrafya"] = ["gis", "social_methods", "ecology"],
        ["Siyaset Bilimi ve Kamu Yönetimi"] = ["politics", "social_methods", "social_tools"],
        ["Uluslararası İlişkiler"] = ["politics", "social_methods", "econ"],
        ["Sosyal Hizmet"] = ["social_work", "social_methods", "social_tools"],
        ["Psikolojik Danışmanlık ve Rehberlik"] = ["counsel", "psych", "social_tools"],
        ["İşletme"] = ["business", "finance", "office"],
        ["İktisat"] = ["econ", "finance", "office"],
        ["Maliye"] = ["econ", "finance", "office"],
        ["Ekonometri"] = ["econ", "stats", "office"],
        ["Uluslararası Ticaret ve Lojistik"] = ["logistics", "business", "ie"],
        ["Bankacılık ve Finans"] = ["finance", "econ", "office"],
        ["Yönetim Bilişim Sistemleri"] = ["is", "prog", "db", "data_ai", "office"],
        ["Hukuk"] = ["law", "law_tools"],
        ["İletişim"] = ["comm", "media", "social_methods"],
        ["Gazetecilik"] = ["comm", "media", "digital"],
        ["Halkla İlişkiler ve Reklamcılık"] = ["comm", "digital", "graphic"],
        ["Radyo, Televizyon ve Sinema"] = ["media", "comm"],
        ["Yeni Medya"] = ["digital", "media", "comm", "web"],
        ["Türk Dili ve Edebiyatı"] = ["lit", "humanities"],
        ["İngiliz Dili ve Edebiyatı"] = ["lit", "translation", "linguistics"],
        ["Mütercim Tercümanlık"] = ["translation", "linguistics"],
        ["Dilbilim"] = ["linguistics", "lit"],
        ["Sınıf Öğretmenliği"] = ["edu", "edu_research"],
        ["Matematik Öğretmenliği"] = ["edu", "edu_research", "math"],
        ["Fen Bilgisi Öğretmenliği"] = ["edu", "edu_research", "lab_chem"],
        ["Okul Öncesi Öğretmenliği"] = ["edu", "edu_research"],
        ["Eğitim Bilimleri"] = ["edu", "edu_research", "psych"],
        ["Tarım Bilimleri"] = ["agri", "ecology"],
        ["Orman Mühendisliği"] = ["forest", "gis", "ecology"],
        ["Su Ürünleri"] = ["aqua", "ecology", "lab_bio"],
        ["Ziraat Mühendisliği"] = ["agri", "gis", "food"],
        ["Müzik"] = ["music"],
        ["Güzel Sanatlar"] = ["fine_arts", "graphic"],
        ["Spor Bilimleri"] = ["sports", "rehab", "biostat"],
        ["Turizm İşletmeciliği"] = ["tourism", "business"],
        ["Elektrik Mühendisliği"] = ["power_energy", "ee_circuits", "control", "ee_tools", "embedded"],
        ["Elektronik ve Haberleşme Mühendisliği"] = ["telecom", "ee_circuits", "embedded", "ee_tools", "prog", "data_ai"],
        ["Kontrol ve Otomasyon Mühendisliği"] = ["control", "embedded", "ee_tools", "ee_circuits", "prog", "data_ai"],
        ["Enerji Sistemleri Mühendisliği"] = ["power_energy", "thermal_energy", "mech_sim", "env"],
        ["Metalurji ve Malzeme Mühendisliği"] = ["materials", "metallurgy", "manufacturing", "lab_chem", "mech_sim"],
        ["Maden Mühendisliği"] = ["mining", "geo", "gis"],
        ["Petrol ve Doğal Gaz Mühendisliği"] = ["petroleum", "geo", "geophysics"],
        ["Jeofizik Mühendisliği"] = ["geophysics", "geo", "gis", "sci_comp"],
        ["Fizik Mühendisliği"] = ["physics", "sci_comp", "materials", "math"],
        ["Biyomühendislik"] = ["lab_bio", "chem_eng", "bioinfo", "lab_chem"],
        ["Tekstil Mühendisliği"] = ["textile", "materials", "lab_chem", "manufacturing"],
        ["Otomotiv Mühendisliği"] = ["automotive", "mech_design", "mech_sim", "manufacturing", "control"],
        ["Gemi İnşaatı ve Gemi Makineleri Mühendisliği"] = ["marine", "mech_design", "mech_sim", "thermal_energy"],
        ["İmalat Mühendisliği"] = ["manufacturing", "mech_design", "mech_sim", "metallurgy", "ie"],
        ["Biyosistem Mühendisliği"] = ["agri", "mech_design", "embedded", "gis"],
        ["Bilgisayar ve Öğretim Teknolojileri Eğitimi"] = ["edu", "edu_research", "prog", "web", "media"],
        ["İngilizce Öğretmenliği"] = ["edu", "edu_research", "linguistics", "lit"],
        ["Türkçe Öğretmenliği"] = ["edu", "edu_research", "lit", "linguistics"],
        ["Sosyal Bilgiler Öğretmenliği"] = ["edu", "edu_research", "humanities"],
        ["Özel Eğitim Öğretmenliği"] = ["edu", "edu_research", "psych"],
        ["Ebelik"] = ["nursing", "clinical", "biostat"],
        ["Gastronomi ve Mutfak Sanatları"] = ["tourism", "food", "business"],
        ["Sanat Tarihi"] = ["fine_arts", "humanities", "archaeo"],
        ["Çalışma Ekonomisi ve Endüstri İlişkileri"] = ["econ", "law", "business", "social_methods"],
    };

    /// <summary>Bölüm kimliğine göre grup anahtarları; ortak gruplar sonda.</summary>
    public static IReadOnlyDictionary<int, string[]> GroupsByDepartment { get; } = BuildDepartmentMap();

    /// <summary>Tarayıcıdaki beceri seçicisi için JSON.</summary>
    public static string Json { get; } = JsonSerializer.Serialize(new
    {
        groups = Groups.Select(g => new { k = g.Key, n = g.Name, s = g.Skills }),
        depts = GroupsByDepartment.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
    });

    private static Dictionary<int, string[]> BuildDepartmentMap()
    {
        var keys = Groups.Select(g => g.Key).ToHashSet();
        var map = new Dictionary<int, string[]>();
        foreach (var d in Catalog.Departments)
        {
            var own = GroupsByDepartmentName.TryGetValue(d.Name, out var g) ? g : [];
            var all = own.Concat(CommonGroups).Distinct().ToArray();
            var unknown = all.Where(k => !keys.Contains(k)).ToList();
            if (unknown.Count > 0)
                throw new InvalidOperationException($"Bilinmeyen beceri grubu: {string.Join(", ", unknown)} ({d.Name})");
            map[d.Id] = all;
        }
        var missing = GroupsByDepartmentName.Keys.Where(n => Catalog.Departments.All(d => d.Name != n)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Katalogda olmayan bölüm: {string.Join(", ", missing)}");
        return map;
    }
}
