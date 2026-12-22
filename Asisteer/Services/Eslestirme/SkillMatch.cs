using System.Text;
using System.Text.RegularExpressions;

namespace Asisteer.Services;

/// <summary>
/// İki becerinin aynı sayılıp sayılmadığı. Harf büyüklüğü ve Türkçe karakter farkı önemsizdir ("Doğal dil işleme" =
/// "dogal dil isleme"); İngilizce ve kısa yazımlar listedeki adlarına çevrilir ("machine learning", "ML" → Makine öğrenmesi).
/// Eşleşme sözcük bazlıdır: "Java" ile "JavaScript", "C" ile "C#" eşleşmez; "Python 3" ile "Python", "İngilizce C1" ile
/// "İngilizce" eşleşir (fazla sözcük yalnızca sürüm, düzey ya da "programlama" gibi dolgu sözcüğüyse).
/// "HTML / CSS" ve "Büyük veri (Spark)" gibi adlarda her seçenek ayrı denenir.
/// </summary>
public static partial class SkillMatch
{
    /// <summary>Listede olmayan kısa yazımlar. Kısa ve belirsiz olmayanlar seçildi ("CV", "AI" gibi belirsizler yok).</summary>
    private static readonly (string Alias, string Skill)[] ExtraAliases =
    [
        ("js", "JavaScript"), ("ts", "TypeScript"), ("ml", "Makine öğrenmesi"), ("dl", "Derin öğrenme"),
        ("k8s", "Kubernetes"), ("cpp", "C++"), ("c sharp", "C#"), ("csharp", "C#"), ("gcp", "Google Cloud"),
        ("amazon web services", "AWS"), ("azure", "Microsoft Azure"), ("react.js", "React"), ("vue", "Vue.js"),
        ("node", "Node.js"), ("scikit learn", "scikit-learn"), ("unreal", "Unreal Engine"), ("english", "İngilizce"),
        ("transformers", "Hugging Face"), ("german", "Almanca"), ("french", "Fransızca"), ("spring", "Spring Boot"), ("sql server", "Microsoft SQL Server"),
        // Beceri ağı genişletmesi (17.12)
        ("machine vision", "Bilgisayarla görü"),
        ("robot operating system", "ROS"),
        ("reinforced concrete", "Betonarme tasarım"),
        ("reinforced concrete design", "Betonarme tasarım"),
        ("steel structures", "Çelik yapılar"),
        ("transportation planning", "Ulaştırma planlama"),
        ("transportation engineering", "Ulaştırma mühendisliği"),
        ("traffic engineering", "Trafik mühendisliği"),
        ("highway design", "Karayolu tasarımı"),
        ("soil mechanics", "Zemin mekaniği"),
        ("rock mechanics", "Kaya mekaniği"),
        ("ground improvement", "Zemin iyileştirme"),
        ("soil improvement", "Zemin iyileştirme"),
        ("hydrology", "Hidroloji"),
        ("coastal engineering", "Kıyı mühendisliği"),
        ("building materials", "Yapı malzemeleri"),
        ("construction materials", "Yapı malzemeleri"),
        ("concrete technology", "Beton teknolojisi"),
        ("structural health monitoring", "Yapı sağlığı izleme"),
        ("seismic performance assessment", "Deprem performans değerlendirmesi"),
        ("geodesy", "Jeodezi"),
        ("adjustment computation", "Dengeleme hesabı"),
        ("cadastre", "Kadastro"),
        ("cartography", "Kartografya"),
        ("spatial analysis", "Mekânsal analiz"),
        ("gnss", "GNSS ölçmeleri"),
        ("metashape", "Agisoft Metashape"),
        ("erdas", "ERDAS Imagine"),
        ("structural geology", "Yapısal jeoloji"),
        ("sedimentology", "Sedimantoloji"),
        ("geochemistry", "Jeokimya"),
        ("engineering geology", "Mühendislik jeolojisi"),
        ("paleontology", "Paleontoloji"),
        ("mineralogy", "Mineraloji"),
        ("petrography", "Petrografi"),
        ("hydrogeology", "Hidrojeoloji"),
        ("geological mapping", "Jeolojik haritalama"),
        ("geophysical methods", "Jeofizik yöntemler"),
        ("seismic methods", "Sismik yöntemler"),
        ("seismic data processing", "Sismik veri işleme"),
        ("seismic interpretation", "Sismik yorumlama"),
        ("seismology", "Sismoloji"),
        ("ground penetrating radar", "Yer radarı (GPR)"),
        ("electrical resistivity", "Elektrik özdirenç yöntemi"),
        ("geophysical inversion", "Jeofizik ters çözüm"),
        ("mine planning", "Maden planlama"),
        ("mineral processing", "Cevher hazırlama"),
        ("flotation", "Flotasyon"),
        ("blast design", "Patlatma tasarımı"),
        ("geostatistics", "Jeoistatistik"),
        ("resource estimation", "Kaynak ve rezerv kestirimi"),
        ("mine ventilation", "Maden havalandırması"),
        ("open pit mining", "Açık ocak madenciliği"),
        ("underground mining", "Yeraltı madenciliği"),
        ("reservoir engineering", "Rezervuar mühendisliği"),
        ("reservoir simulation", "Rezervuar simülasyonu"),
        ("drilling engineering", "Sondaj mühendisliği"),
        ("petrophysics", "Petrofizik"),
        ("well log analysis", "Kuyu logu analizi"),
        ("well logging", "Kuyu logu analizi"),
        ("wireless communication", "Kablosuz haberleşme"),
        ("wireless communications", "Kablosuz haberleşme"),
        ("optical communication", "Optik haberleşme"),
        ("optical communications", "Optik haberleşme"),
        ("software defined radio", "Yazılım tanımlı radyo (SDR)"),
        ("antenna design", "Anten ve RF tasarımı"),
        ("rf design", "Anten ve RF tasarımı"),
        ("microwave circuit design", "Mikrodalga devre tasarımı"),
        ("radar systems", "Radar sistemleri"),
        ("cst microwave studio", "CST Studio Suite"),
        ("ansys hfss", "HFSS"),
        ("vlsi", "VLSI tasarımı"),
        ("vlsi design", "VLSI tasarımı"),
        ("vivado", "Xilinx Vivado"),
        ("quartus", "Intel Quartus"),
        ("circuit simulation", "Devre simülasyonu"),
        ("power systems analysis", "Güç sistemleri analizi"),
        ("power system analysis", "Güç sistemleri analizi"),
        ("load flow analysis", "Yük akışı analizi"),
        ("power flow analysis", "Yük akışı analizi"),
        ("power system protection", "Koruma ve röle koordinasyonu"),
        ("smart grid", "Akıllı şebekeler"),
        ("smart grids", "Akıllı şebekeler"),
        ("energy storage", "Enerji depolama sistemleri"),
        ("battery management system", "Batarya yönetim sistemleri"),
        ("battery management systems", "Batarya yönetim sistemleri"),
        ("solar energy", "Güneş enerjisi sistemleri"),
        ("photovoltaic systems", "Güneş enerjisi sistemleri"),
        ("wind energy", "Rüzgar enerjisi sistemleri"),
        ("digsilent", "DIgSILENT PowerFactory"),
        ("powerfactory", "DIgSILENT PowerFactory"),
        ("energy efficiency", "Enerji verimliliği"),
        ("hvac", "HVAC sistemleri"),
        ("heat exchanger design", "Isı değiştirici tasarımı"),
        ("combustion", "Yanma"),
        ("fuel cells", "Yakıt hücreleri"),
        ("hydrogen technologies", "Hidrojen teknolojileri"),
        ("building energy simulation", "Bina enerji simülasyonu"),
        ("engineering equation solver", "EES"),
        ("vehicle dynamics", "Taşıt dinamiği"),
        ("internal combustion engines", "İçten yanmalı motorlar"),
        ("electric vehicles", "Elektrikli araçlar"),
        ("advanced driver assistance systems", "ADAS"),
        ("ship hydrodynamics", "Gemi hidrodinamiği"),
        ("ship design", "Gemi tasarımı"),
        ("ship stability", "Gemi stabilitesi"),
        ("offshore structures", "Açık deniz yapıları"),
        ("heat treatment", "Isıl işlem"),
        ("powder metallurgy", "Toz metalurjisi"),
        ("corrosion", "Korozyon"),
        ("extractive metallurgy", "Ekstraktif metalurji"),
        ("fracture mechanics", "Kırılma mekaniği"),
        ("metallography", "Metalografi"),
        ("mechanical testing", "Mekanik testler"),
        ("hardness testing", "Sertlik ölçümü"),
        ("tensile testing", "Çekme testi"),
        ("fatigue testing", "Yorulma testi"),
        ("thermal analysis", "Termal analiz"),
        ("scanning electron microscopy", "SEM"),
        ("transmission electron microscopy", "TEM"),
        ("electron microscopy", "Elektron mikroskopisi"),
        ("x-ray diffraction", "XRD"),
        ("x-ray photoelectron spectroscopy", "XPS"),
        ("technical textiles", "Teknik tekstiller"),
        ("smart textiles", "Akıllı tekstiller"),
        ("electrospinning", "Elektroeğirme"),
        ("dyeing and finishing", "Boyama ve terbiye"),
        ("weaving", "Dokuma teknolojisi"),
        ("knitting", "Örme teknolojisi"),
        ("yarn technology", "İplik teknolojisi"),
        ("model predictive control", "Model öngörülü kontrol (MPC)"),
        ("fuzzy logic control", "Bulanık mantık denetimi"),
        ("system identification", "Sistem tanılama"),
        ("motion planning", "Hareket planlama"),
        ("industrial robot programming", "Endüstriyel robot programlama"),
        ("tia portal", "Siemens TIA Portal"),
        ("embedded linux", "Gömülü Linux"),
        ("creo", "PTC Creo"),
        ("machine design", "Makine elemanları tasarımı"),
        ("nastran", "MSC Nastran"),
        ("topology optimization", "Topoloji optimizasyonu"),
        ("machining", "Talaşlı imalat"),
        ("injection molding", "Plastik enjeksiyon"),
        ("sheet metal forming", "Sac metal şekillendirme"),
        ("mold design", "Kalıp tasarımı"),
        ("coordinate measuring machine", "Koordinat ölçüm makinesi (CMM)"),
        ("uav", "İnsansız hava araçları (İHA)"),
        ("unmanned aerial vehicles", "İnsansız hava araçları (İHA)"),
        ("aircraft design", "Uçak tasarımı"),
        ("facility layout", "Tesis planlama"),
        ("facility planning", "Tesis planlama"),
        ("inventory management", "Envanter yönetimi"),
        ("metaheuristics", "Metasezgisel algoritmalar"),
        ("integer programming", "Tamsayılı programlama"),
        ("mixed integer programming", "Tamsayılı programlama"),
        ("mathematical programming", "Matematiksel programlama"),
        ("multi-criteria decision making", "Çok kriterli karar verme"),
        ("multi criteria decision making", "Çok kriterli karar verme"),
        ("mcdm", "Çok kriterli karar verme"),
        ("analytic hierarchy process", "AHP"),
        ("data envelopment analysis", "Veri zarflama analizi"),
        ("statistical process control", "İstatistiksel süreç kontrolü"),
        ("demand forecasting", "Talep tahmini"),
        ("work study", "İş etüdü"),
        ("process simulation", "Proses simülasyonu"),
        ("hysys", "Aspen HYSYS"),
        ("bioprocess engineering", "Biyoproses mühendisliği"),
        ("fermentation", "Fermantasyon"),
        ("bioreactor design", "Biyoreaktör tasarımı"),
        ("catalysis", "Kataliz"),
        ("adsorption", "Adsorpsiyon"),
        ("membrane processes", "Membran prosesleri"),
        ("separation processes", "Ayırma prosesleri"),
        ("raman spectroscopy", "Raman spektroskopisi"),
        ("atomic absorption spectroscopy", "Atomik absorpsiyon spektroskopisi (AAS)"),
        ("fluorescence spectroscopy", "Floresans spektroskopisi"),
        ("electrochemistry", "Elektrokimya"),
        ("cyclic voltammetry", "Döngüsel voltametri"),
        ("spectroscopy", "Spektroskopi"),
        ("chromatography", "Kromatografi"),
        ("density functional theory", "Yoğunluk fonksiyonel teorisi"),
        ("molecular dynamics", "Moleküler dinamik simülasyonu"),
        ("air pollution modeling", "Hava kirliliği modelleme"),
        ("air quality modeling", "Hava kirliliği modelleme"),
        ("air quality", "Hava kalitesi"),
        ("biological treatment", "Biyolojik arıtma"),
        ("remediation", "Remediasyon"),
        ("water quality", "Su kalitesi ölçümü"),
        ("carbon footprint", "Karbon ayak izi"),
        ("environmental impact assessment", "Çevresel etki değerlendirmesi"),
        ("waste management", "Atık yönetimi"),
        ("lca", "Yaşam döngüsü analizi"),
        ("life cycle analysis", "Yaşam döngüsü analizi"),
        ("food safety", "Gıda güvenliği"),
        ("food chemistry", "Gıda kimyası"),
        ("food packaging", "Gıda ambalajlama"),
        ("functional foods", "Fonksiyonel gıdalar"),
        ("shelf life", "Raf ömrü analizi"),
        ("texture analysis", "Tekstür analizi"),
        ("sensory analysis", "Duyusal analiz"),
        ("sensory evaluation", "Duyusal analiz"),
        ("flow cytometry", "Akış sitometrisi"),
        ("immunohistochemistry", "İmmünohistokimya"),
        ("protein purification", "Protein saflaştırma"),
        ("next generation sequencing", "Yeni nesil dizileme"),
        ("next-generation sequencing", "Yeni nesil dizileme"),
        ("rna-seq", "RNA-seq analizi"),
        ("tissue engineering", "Doku mühendisliği"),
        ("biosensors", "Biyosensörler"),
        ("eeg analysis", "EEG analizi"),
        ("ecg analysis", "EKG analizi"),
        ("randomized controlled trial", "Randomize kontrollü çalışma"),
        ("logistic regression", "Lojistik regresyon"),
        ("regression analysis", "Regresyon analizi"),
        ("time series analysis", "Zaman serisi analizi"),
        ("design of experiments", "Deney tasarımı"),
        ("bayesian statistics", "Bayesçi istatistik"),
        ("multivariate analysis", "Çok değişkenli analiz"),
        ("factor analysis", "Faktör analizi"),
        ("structural equation modeling", "Yapısal eşitlik modellemesi"),
        ("structural equation modelling", "Yapısal eşitlik modellemesi"),
        ("graphpad", "GraphPad Prism"),
        ("econometrics", "Ekonometri"),
        ("panel data analysis", "Panel veri analizi"),
        ("cointegration analysis", "Eşbütünleşme analizi"),
        ("qualitative research", "Nitel araştırma"),
        ("quantitative research", "Nicel araştırma"),
        ("in-depth interview", "Derinlemesine görüşme"),
        ("focus group", "Odak grup"),
        ("content analysis", "İçerik analizi"),
        ("discourse analysis", "Söylem analizi"),
        ("thematic analysis", "Tematik analiz"),
        ("grounded theory", "Temellendirilmiş kuram"),
        ("mixed methods", "Karma yöntem araştırması"),
        ("mixed methods research", "Karma yöntem araştırması"),
        ("ethnography", "Etnografi"),
        ("psychometrics", "Psikometri"),
        ("scale development", "Ölçek geliştirme"),
        ("eye tracking", "Göz izleme"),
        ("organizational behavior", "Örgütsel davranış"),
        ("criminal law", "Ceza hukuku"),
        ("administrative law", "İdare hukuku"),
        ("constitutional law", "Anayasa hukuku"),
        ("labor law", "İş hukuku"),
        ("labour law", "İş hukuku"),
        ("information technology law", "Bilişim hukuku"),
        ("human rights law", "İnsan hakları hukuku"),
        ("commercial law", "Ticaret hukuku"),
        ("international law", "Uluslararası hukuk"),
        ("legal research", "Hukuki araştırma"),
        ("comparative law", "Karşılaştırmalı hukuk"),
        ("video editing", "Video kurgu"),
        ("usability testing", "Kullanılabilirlik testi"),
        ("user research", "Kullanıcı araştırması"),
        ("ui design", "UI tasarımı"),
        ("ux design", "UX tasarımı"),
        ("prototyping", "Prototipleme"),
        ("parametric design", "Parametrik tasarım"),
        ("architectural visualization", "Mimari görselleştirme"),
        ("laser scanning", "Lazer tarama"),
        ("space syntax", "Mekân dizimi analizi"),
        ("urban design", "Kentsel tasarım"),
        ("computer-assisted translation", "Bilgisayar destekli çeviri"),
        ("cat tools", "Bilgisayar destekli çeviri"),
        ("trados", "SDL Trados"),
        ("trados studio", "SDL Trados"),
        ("interpreting", "Sözlü çeviri"),
        ("consecutive interpreting", "Ardıl çeviri"),
        ("simultaneous interpreting", "Simultane çeviri"),
        ("post-editing", "Makine çevirisi sonrası düzenleme"),
        ("subtitling", "Altyazı çevirisi"),
        ("terminology management", "Terminoloji yönetimi"),
        ("stem education", "STEM eğitimi"),
        ("english language teaching", "Yabancı dil öğretimi"),
        ("foreign language teaching", "Yabancı dil öğretimi"),
        ("instructional design", "Öğretim tasarımı"),
        ("educational technology", "Eğitim teknolojileri"),
        ("action research", "Eylem araştırması"),
        ("classroom management", "Sınıf yönetimi"),
        ("measurement and evaluation", "Ölçme ve değerlendirme"),
        ("irrigation", "Sulama sistemleri"),
        ("plant breeding", "Bitki ıslahı"),
        ("precision agriculture", "Hassas tarım"),
        ("plant protection", "Bitki koruma"),
        ("soil analysis", "Toprak analizi"),
        ("plant nutrition", "Bitki besleme"),
        ("agricultural mechanization", "Tarımsal mekanizasyon"),
        ("greenhouse management", "Sera yönetimi"),
        // ESCO adları ve sık İngilizce adlar (23.12)
        ("assembly language", "Assembly dili"), ("web development", "Web geliştirme"), ("web programming", "Web geliştirme"),
        ("frontend development", "Ön yüz geliştirme"), ("front end development", "Ön yüz geliştirme"), ("backend development", "Arka uç geliştirme"),
        ("back end development", "Arka uç geliştirme"), ("mobile development", "Mobil geliştirme"), ("mobile app development", "Mobil geliştirme"),
        ("mobile application development", "Mobil geliştirme"), ("information extraction", "Bilgi çıkarımı"), ("machine translation", "Makine çevirisi"),
        ("text mining", "Metin madenciliği"), ("optical character recognition", "Optik karakter tanıma (OCR)"), ("data warehouse", "Veri ambarı"),
        ("data warehousing", "Veri ambarı"), ("computer forensics", "Adli bilişim"), ("digital forensics", "Adli bilişim"),
        ("information security standards", "Bilgi güvenliği standartları"), ("computer architecture", "Bilgisayar mimarisi"), ("human computer interaction", "İnsan-bilgisayar etkileşimi"),
        ("game development", "Oyun geliştirme"), ("decision support systems", "Karar destek sistemleri"), ("microelectronics", "Mikroelektronik"),
        ("optoelectronics", "Optoelektronik"), ("electromagnetism", "Elektromanyetik teori"), ("electromagnetics", "Elektromanyetik teori"),
        ("electric drives", "Elektrikli tahrik sistemleri"), ("instrumentation engineering", "Endüstriyel enstrümantasyon"), ("building automation", "Bina otomasyonu"),
        ("pneumatics", "Pnömatik sistemler"), ("electromechanics", "Elektromekanik sistemler"), ("computer aided design", "Bilgisayar destekli tasarım"),
        ("reverse engineering", "Tersine mühendislik"), ("microelectromechanical systems", "MEMS"), ("acoustical engineering", "Akustik ve gürültü kontrolü"),
        ("manufacturing processes", "İmalat yöntemleri"), ("forging", "Metal dövme"), ("metal rolling", "Haddeleme"),
        ("extrusion", "Ekstrüzyon"), ("non destructive testing", "Tahribatsız muayene"), ("nondestructive testing", "Tahribatsız muayene"),
        ("metrology", "Metroloji"), ("machine tools", "Takım tezgâhları"), ("guidance navigation and control", "Güdüm navigasyon ve kontrol"),
        ("electroplating", "Elektrokaplama"), ("aluminium alloys", "Alüminyum alaşımları"), ("aluminum alloys", "Alüminyum alaşımları"),
        ("refrigeration systems", "Soğutma sistemleri"), ("hydroelectric power", "Hidroelektrik enerji"), ("hydropower", "Hidroelektrik enerji"),
        ("geothermal energy", "Jeotermal enerji"), ("nuclear energy", "Nükleer enerji"), ("bridge engineering", "Köprü mühendisliği"),
        ("bridge design", "Köprü mühendisliği"), ("railway engineering", "Demiryolu mühendisliği"), ("airport planning", "Havaalanı planlama"),
        ("stormwater management", "Yağmur suyu yönetimi"), ("rainwater management", "Yağmur suyu yönetimi"), ("geographic information systems", "Coğrafi bilgi sistemleri"),
        ("topography", "Topografya"), ("bathymetry", "Batimetri"), ("petrology", "Petroloji"),
        ("geochronology", "Jeokronoloji"), ("climatology", "Klimatoloji"), ("oceanography", "Oşinografi"),
        ("analytical chemistry", "Analitik kimya"), ("organic chemistry", "Organik kimya"), ("inorganic chemistry", "İnorganik kimya"),
        ("mass spectrometry", "Kütle spektrometresi"), ("polymerization", "Polimerizasyon"), ("polymerisation", "Polimerizasyon"),
        ("petroleum refining", "Petrol rafinasyonu"), ("oil refining", "Petrol rafinasyonu"), ("pollution prevention", "Kirlilik önleme"),
        ("water reuse", "Suyun yeniden kullanımı"), ("materials science", "Malzeme bilimi"), ("semiconductors", "Yarı iletkenler"),
        ("nanotechnology", "Nanoteknoloji"), ("3d modeling", "3B modelleme"), ("3d modelling", "3B modelleme"),
        ("3d animation", "3B animasyon"), ("database design", "Veri modelleme"), ("scientific writing", "Akademik yazım"),
        ("numerical analysis", "Sayısal analiz"), ("user experience design", "UX tasarımı"), ("ocr", "Optik karakter tanıma (OCR)"),
        ("genetic engineering", "Genetik mühendisliği yöntemleri"), ("stem cells", "Kök hücre çalışmaları"), ("immunology", "İmmünoloji"),
        ("microbiology", "Mikrobiyoloji"), ("virology", "Viroloji"), ("parasitology", "Parazitoloji"),
        ("mycology", "Mikoloji"), ("molecular biology", "Moleküler biyoloji teknikleri"), ("entomology", "Entomoloji"),
        ("ornithology", "Ornitoloji"), ("pathology", "Patoloji"), ("histology", "Histoloji"),
        ("human anatomy", "İnsan anatomisi"), ("human physiology", "İnsan fizyolojisi"), ("public health", "Halk sağlığı"),
        ("toxicology", "Toksikoloji"), ("clinical biochemistry", "Klinik biyokimya"), ("medical imaging", "Tıbbi görüntüleme teknikleri"),
        ("prosthetic devices", "Protez ve ortez tasarımı"), ("pharmacognosy", "Farmakognozi"), ("pharmacotherapy", "Farmakoterapi"),
        ("pharmacovigilance", "Farmakovijilans"), ("infection control", "Enfeksiyon kontrolü"), ("first aid", "İlk yardım"),
        ("palliative care", "Palyatif bakım"), ("newborn care", "Yenidoğan bakımı"), ("electrotherapy", "Elektroterapi"),
        ("hydrotherapy", "Hidroterapi"), ("audiometry", "Odyometri"), ("speech therapy", "Dil ve konuşma terapisi uygulamaları"),
        ("occupational therapy", "Ergoterapi uygulamaları"), ("orthodontics", "Ortodonti"), ("oral surgery", "Ağız ve çene cerrahisi"),
        ("zoonotic diseases", "Zoonotik hastalıklar"), ("animal nutrition", "Hayvan besleme"), ("animal breeding", "Hayvan ıslahı"),
        ("cognitive psychology", "Bilişsel psikoloji"), ("developmental psychology", "Gelişim psikolojisi"), ("neuropsychology", "Nöropsikoloji"),
        ("cognitive behavioral therapy", "Bilişsel davranışçı terapi"), ("crisis intervention", "Kriz müdahalesi"), ("family therapy", "Aile danışmanlığı"),
        ("participant observation", "Katılımlı gözlem"), ("demography", "Demografi"), ("criminology", "Kriminoloji"),
        ("gender studies", "Toplumsal cinsiyet çalışmaları"), ("epigraphy", "Epigrafi"), ("logic", "Mantık"),
        ("ethics", "Etik analiz"), ("collection management", "Koleksiyon yönetimi"), ("osteology", "Osteoloji"),
        ("diplomacy", "Diplomasi"), ("microeconomics", "Mikroekonomik analiz"), ("auditing", "Finansal denetim"),
        ("financial statement analysis", "Finansal tablo analizi"), ("cost management", "Maliyet yönetimi"), ("investment analysis", "Yatırım analizi"),
        ("budgeting", "Bütçeleme"), ("brand management", "Marka yönetimi"), ("pricing strategies", "Fiyatlandırma stratejileri"),
        ("customer segmentation", "Müşteri segmentasyonu"), ("sales strategies", "Satış stratejileri"), ("corporate social responsibility", "Kurumsal sosyal sorumluluk"),
        ("business intelligence", "İş zekâsı"), ("multimodal transport", "Çok modlu taşımacılık"), ("green logistics", "Yeşil lojistik"),
        ("supplier management", "Tedarikçi yönetimi"), ("contract law", "Sözleşmeler hukuku"), ("intellectual property law", "Fikri mülkiyet hukuku"),
        ("competition law", "Rekabet hukuku"), ("consumer law", "Tüketici hukuku"), ("family law", "Aile hukuku"),
        ("corporate law", "Şirketler hukuku"), ("procedural law", "Usul hukuku"), ("environmental legislation", "Çevre mevzuatı"),
        ("advertising", "Reklamcılık teknikleri"), ("media planning", "Medya planlama"), ("media ethics", "Basın etiği"),
        ("color grading", "Renk düzenleme"), ("lighting techniques", "Işık teknikleri"), ("motion graphics", "Hareketli grafik tasarımı"),
        ("audio post-production", "Ses post prodüksiyonu"), ("3d lighting", "3B ışıklandırma"), ("3d texturing", "3B doku kaplama"),
        ("motion capture", "Hareket yakalama"), ("graphic design", "Grafik tasarım"), ("printing techniques", "Baskı teknikleri"),
        ("urban planning law", "İmar mevzuatı"), ("pruning techniques", "Budama teknikleri"), ("floriculture", "Süs bitkileri yetiştiriciliği"),
        ("semantics", "Anlambilim"), ("computational linguistics", "Hesaplamalı dilbilim"), ("lexicography", "Sözlükbilim"),
        ("speech recognition", "Konuşma tanıma"), ("special education", "Özel eğitim yöntemleri"), ("e-learning", "E-öğrenme"),
        ("adult education", "Yetişkin eğitimi"), ("curriculum development", "Müfredat geliştirme"), ("organic farming", "Organik tarım"),
        ("pest management", "Zararlı yönetimi"), ("viticulture", "Bağcılık"), ("fertilization", "Gübreleme"),
        ("agronomy", "Agronomi"), ("forest conservation", "Orman koruma"), ("fisheries management", "Balıkçılık yönetimi"),
        ("food hygiene", "Gıda hijyeni"), ("food preservation", "Gıda muhafaza"), ("hazardous waste management", "Tehlikeli atık yönetimi"),
        ("nuclear physics", "Nükleer fizik"), ("photonics", "Fotonik"), ("geometry", "Geometri"),
        ("music notation", "Nota yazımı"), ("vocal techniques", "Vokal teknikleri"),
        ("vb.net", "Visual Basic"), ("shell script", "Bash"), ("kabuk betiği", "Bash"),
        ("hadoop", "Apache Hadoop"), ("kafka", "Apache Kafka"), ("jupyter", "Jupyter Notebook"),
        ("ms access", "Microsoft Access"), ("cassandra", "Apache Cassandra"), ("airflow", "Apache Airflow"),
        ("visio", "Microsoft Visio"), ("google adwords", "Google Ads"), ("originlab", "OriginLab Origin"),
        ("originpro", "OriginLab Origin"), ("lightroom", "Adobe Lightroom"), ("staad", "STAAD.Pro"),
        ("vissim", "PTV Vissim"), ("swmm", "EPA SWMM"), ("powerworld", "PowerWorld Simulator"),
    ];

    /// <summary>Bir becerinin yanına yazılınca anlamını değiştirmeyen sözcükler.</summary>
    private static readonly HashSet<string> Filler =
    [
        "programlama", "programming", "dili", "language", "framework", "kutuphanesi", "library", "temel", "ileri",
        "basic", "advanced", "intermediate", "orta", "seviye", "seviyesi", "duzey", "duzeyi", "bilgisi", "knowledge",
        "a1", "a2", "b1", "b2", "c1", "c2", "anadil",
        "frontend", "backend",
    ];

    private static readonly string[] PartSeparators = [" / ", " - ", " – ", " — "];

    private static readonly Lazy<Dictionary<string, string>> Canonical = new(() =>
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (alias, skill) in CvExtractor.Aliases.Concat(ExtraAliases))
        {
            var key = Key(alias);
            if (key.Length > 0) map.TryAdd(key, Key(skill));
        }
        return map;
    });

    private static readonly Lazy<ILookup<string, string>> AliasesByCanonical = new(() =>
        Canonical.Value.Where(kv => kv.Key != kv.Value && kv.Key.Length >= 3).ToLookup(kv => kv.Value, kv => kv.Key, StringComparer.Ordinal));

    /// <summary>Becerinin metinde aranacak eş anlamları (normalleştirilmiş, en az 3 harf): "Makine öğrenmesi" → "machine learning".</summary>
    internal static IEnumerable<string> AliasKeysOf(string skill) => AliasesByCanonical.Value[CanonicalKey(skill)];

    public static bool Matches(string a, string b)
    {
        foreach (var x in Alternatives(a))
            foreach (var y in Alternatives(b))
                if (Single(x, y)) return true;
        return false;
    }

    private static bool Single(string a, string b)
    {
        var ka = Resolve(Key(a));
        var kb = Resolve(Key(b));
        if (ka.Length == 0 || kb.Length == 0) return false;
        if (ka == kb) return true;

        var ta = ka.Split(' ');
        var tb = kb.Split(' ');
        var (shorter, longer) = ta.Length <= tb.Length ? (ta, tb) : (tb, ta);
        if (shorter.Length == longer.Length) return false;
        if (!shorter.All(longer.Contains)) return false;
        return longer.Except(shorter).All(IsFiller);
    }

    /// <summary>Becerinin karşılaştırma anahtarı: normalleştirilmiş ve kısa/İngilizce yazımı listedeki adına çevrilmiş.</summary>
    internal static string CanonicalKey(string value) => Resolve(Key(value));

    private static string Resolve(string key)
    {
        if (Canonical.Value.TryGetValue(key, out var canonical)) return canonical;
        // "Python programlama", "İngilizce C1": dolgu sözcükleri atılınca listede karşılığı varsa o kullanılır.
        var core = string.Join(' ', key.Split(' ').Where(t => !IsFiller(t)));
        return core.Length > 0 && Canonical.Value.TryGetValue(core, out var c2) ? c2 : key;
    }

    private static bool IsFiller(string token) =>
        Filler.Contains(token) || VersionRegex().IsMatch(token);

    /// <summary>"HTML / CSS" → "HTML", "CSS"; "React.js - Frontend" → "React.js", "Frontend"; "Büyük veri (Spark)" → "Büyük veri", "Spark" ve adın kendisi.</summary>
    internal static IEnumerable<string> AlternativesOf(string value) => Alternatives(value);

    private static IEnumerable<string> Alternatives(string value)
    {
        var raw = (value ?? "").Trim();
        if (raw.Length == 0) yield break;
        yield return raw;
        var paren = ParenRegex().Match(raw);
        if (paren.Success)
        {
            yield return ParenRegex().Replace(raw, " ").Trim();
            yield return paren.Groups[1].Value.Trim();
        }
        // "HTML / CSS"; CV'lerde sık görülen "React.js - Frontend", "Flutter – Dart" (boşluklu tire; "e-ticaret" bölünmez).
        var parts = raw.Split(PartSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length > 1)
            foreach (var part in parts)
                yield return part;
    }

    /// <summary>Küçük harf, Türkçe harfler ASCII; "+", "#" ve "." korunur (C++, C#, Node.js). Sözcükler tek boşlukla.</summary>
    internal static string Key(string value)
    {
        var lower = TextUtil.Lower(value ?? "");
        var sb = new StringBuilder(lower.Length);
        foreach (var ch in lower)
        {
            var c = ch switch
            {
                'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u',
                '̇' => '\0',
                _ => ch,
            };
            if (c == '\0') continue;
            sb.Append(char.IsLetterOrDigit(c) || c is '+' or '#' or '.' ? c : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim('.')).Where(t => t.Length > 0));
    }

    [GeneratedRegex(@"\(([^)]{1,40})\)")]
    private static partial Regex ParenRegex();

    [GeneratedRegex(@"^(v?\d+(\.\d+)*|\d+x)$")]
    private static partial Regex VersionRegex();
}
