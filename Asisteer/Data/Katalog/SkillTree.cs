namespace Asisteer.Data;

/// <summary>
/// Beceri ağacı (ontoloji). Yapı: alan (derinlik 1) → katalog grubu (2) → beceri (3) → daha özel beceri (4, 5…).
/// Katalogdaki her beceri kendi grubunun altındadır; birden çok gruptaki beceri (R, SPSS…) her grubun altında yer alır,
/// yani ağaç çok ebeveynli olabilir. <see cref="Refinements"/> bir beceriyi daha genel bir becerinin altına koyar
/// ("Keras" → "Derin öğrenme"); bu kavramlar katalogda olmayabilir ("Arka uç geliştirme").
/// Wu–Palmer benzerliği bu ağaçtan hesaplanır (<see cref="Services.SkillOntology"/>).
/// Sürüm değişince eşleşmeler yeniden hesaplanır.
/// </summary>
public static class SkillTree
{
    public const string Version = "4"; // 2: genişletme (17.12); 3: dil–çerçeve bağları, eksik üst kavramlar (20.12); 4: ESCO'dan temel beceriler, O*NET'ten araçlar (23.12)

    /// <summary>Grup anahtarı → alan adı (derinlik 1).</summary>
    public static readonly IReadOnlyDictionary<string, string> DomainOfGroup = new Dictionary<string, string>
    {
        ["research"] = "Araştırma", ["languages"] = "Diller",
        ["prog"] = "Bilişim", ["web"] = "Bilişim", ["data_ai"] = "Bilişim", ["db"] = "Bilişim", ["infra"] = "Bilişim",
        ["cs_theory"] = "Bilişim", ["game"] = "Bilişim", ["is"] = "Bilişim",
        ["ee_circuits"] = "Elektrik-elektronik", ["embedded"] = "Elektrik-elektronik", ["ee_tools"] = "Elektrik-elektronik",
        ["control"] = "Elektrik-elektronik",
        ["mech_design"] = "Makine ve üretim", ["mech_sim"] = "Makine ve üretim", ["manufacturing"] = "Makine ve üretim",
        ["aero"] = "Makine ve üretim",
        ["civil"] = "İnşaat ve yer bilimleri", ["civil_tools"] = "İnşaat ve yer bilimleri", ["gis"] = "İnşaat ve yer bilimleri",
        ["geo"] = "İnşaat ve yer bilimleri",
        ["ie"] = "Endüstri", ["ie_tools"] = "Endüstri",
        ["lab_chem"] = "Kimya ve çevre", ["chem_eng"] = "Kimya ve çevre", ["env"] = "Kimya ve çevre", ["food"] = "Kimya ve çevre",
        ["materials"] = "Kimya ve çevre",
        ["lab_bio"] = "Biyoloji", ["bioinfo"] = "Biyoloji", ["ecology"] = "Biyoloji", ["biomed"] = "Biyoloji",
        ["clinical"] = "Sağlık", ["biostat"] = "Sağlık", ["pharm"] = "Sağlık", ["nursing"] = "Sağlık", ["rehab"] = "Sağlık",
        ["nutrition"] = "Sağlık", ["dental"] = "Sağlık", ["vet"] = "Sağlık", ["health_mgmt"] = "Sağlık",
        ["math"] = "Temel bilimler", ["stats"] = "Temel bilimler", ["physics"] = "Temel bilimler", ["sci_comp"] = "Temel bilimler",
        ["astro"] = "Temel bilimler", ["actuary"] = "Temel bilimler",
        ["social_methods"] = "Sosyal ve beşerî bilimler", ["social_tools"] = "Sosyal ve beşerî bilimler",
        ["psych"] = "Sosyal ve beşerî bilimler", ["counsel"] = "Sosyal ve beşerî bilimler", ["humanities"] = "Sosyal ve beşerî bilimler",
        ["archaeo"] = "Sosyal ve beşerî bilimler", ["politics"] = "Sosyal ve beşerî bilimler", ["social_work"] = "Sosyal ve beşerî bilimler",
        ["econ"] = "İktisat ve işletme", ["finance"] = "İktisat ve işletme", ["business"] = "İktisat ve işletme",
        ["logistics"] = "İktisat ve işletme", ["office"] = "İktisat ve işletme",
        ["law"] = "Hukuk", ["law_tools"] = "Hukuk",
        ["comm"] = "İletişim ve medya", ["media"] = "İletişim ve medya", ["digital"] = "İletişim ve medya",
        ["arch"] = "Mimarlık ve tasarım", ["arch_tools"] = "Mimarlık ve tasarım", ["planning"] = "Mimarlık ve tasarım",
        ["graphic"] = "Mimarlık ve tasarım", ["product"] = "Mimarlık ve tasarım", ["landscape"] = "Mimarlık ve tasarım",
        ["lit"] = "Dil ve edebiyat", ["translation"] = "Dil ve edebiyat", ["linguistics"] = "Dil ve edebiyat",
        ["edu"] = "Eğitim", ["edu_research"] = "Eğitim",
        ["agri"] = "Tarım ve doğa", ["forest"] = "Tarım ve doğa", ["aqua"] = "Tarım ve doğa",
        ["music"] = "Sanat ve spor", ["fine_arts"] = "Sanat ve spor", ["sports"] = "Sanat ve spor", ["tourism"] = "Sanat ve spor",
        ["telecom"] = "Elektrik-elektronik", ["power_energy"] = "Elektrik-elektronik", ["thermal_energy"] = "Makine ve üretim", ["automotive"] = "Makine ve üretim", ["marine"] = "Makine ve üretim", ["metallurgy"] = "Kimya ve çevre", ["textile"] = "Kimya ve çevre", ["mining"] = "İnşaat ve yer bilimleri", ["petroleum"] = "İnşaat ve yer bilimleri", ["geophysics"] = "İnşaat ve yer bilimleri",
    };

    /// <summary>
    /// Kardeşleri birbirinin yerine geçmeyen gruplar: aynı gruptaki iki dil (İngilizce, Almanca) ontolojiyle eşleşmez,
    /// yalnızca kesin eşleşme sayılır.
    /// </summary>
    public static readonly IReadOnlySet<string> ExactOnlyGroups = new HashSet<string> { "languages" };

    /// <summary>
    /// Araç, dil, yazılım ya da ürün adı olan beceriler (kavram değil). Eşleştirmede (motor 2.6) bunlar metinde adı geçmeden
    /// anlamsal benzerlikle ya da yalnızca genel bir becerinin varlığıyla "kısmen" sayılmaz: alanı bilmek aracı kullandığını
    /// göstermez. Listede olmayan katalog becerisi kavramdır; katalog dışı adlar için <see cref="Services.SkillOntology.IsNamedTool"/>
    /// ad biçimine bakar. Mühendislik ve bilişim öncelikli derlendi (kullanıcı kararı 20.12).
    /// </summary>
    public static readonly IReadOnlySet<string> Tools = new HashSet<string>
    {
        // Bilişim
        "Python", "Java", "C", "C++", "C#", "JavaScript", "TypeScript", "Go", "Rust", "Kotlin", "Swift", "PHP", "R", "MATLAB", "SQL", "Dart",
        "HTML / CSS", "React", "Angular", "Vue.js", "Node.js", "ASP.NET Core", "Spring Boot", "Django", "Flask", "Flutter", "React Native",
        "Next.js", "Express.js", "Laravel", "Firebase", "GraphQL",
        "Pandas", "NumPy", "scikit-learn", "TensorFlow", "PyTorch", "Keras", "OpenCV", "Hugging Face",
        "PostgreSQL", "MySQL", "Microsoft SQL Server", "MongoDB", "Redis", "SQLite", "Oracle Database",
        "Git", "Linux", "Docker", "Kubernetes", "AWS", "Microsoft Azure", "Google Cloud",
        "Unity", "Unreal Engine", "Godot", "Blender", "Jira", "Power BI", "Tableau",
        "Ruby", "Scala", "Perl", "Objective-C", "Assembly dili", "Ansible", "Jenkins", "Wireshark",
        // Elektrik-elektronik
        "Arduino", "Raspberry Pi", "STM32", "ESP32", "FreeRTOS", "VHDL", "Verilog",
        "MATLAB / Simulink", "LTspice", "Altium Designer", "KiCad", "LabVIEW", "Multisim", "PSpice", "Xilinx Vivado", "Intel Quartus",
        "Cadence Virtuoso", "Siemens TIA Portal", "ROS", "GNU Radio", "CST Studio Suite", "HFSS",
        "DIgSILENT PowerFactory", "PSCAD", "PVsyst", "HOMER Pro", "ETAP",
        // Makine, üretim, enerji, otomotiv, gemi, havacılık
        "SolidWorks", "AutoCAD", "CATIA", "Siemens NX", "Fusion 360", "PTC Creo", "Autodesk Inventor", "Solid Edge",
        "ANSYS", "COMSOL", "OpenFOAM", "Ansys Fluent", "STAR-CCM+", "LS-DYNA", "HyperMesh", "MSC Nastran", "Abaqus", "Mastercam",
        "XFLR5", "EnergyPlus", "TRNSYS", "EES", "AUTOSAR", "CarSim", "GT-SUITE", "Maxsurf", "Thermo-Calc",
        // İnşaat, harita, maden, petrol
        "SAP2000", "ETABS", "AutoCAD Civil 3D", "Revit", "Primavera P6", "MS Project", "ideCAD", "STA4CAD", "Probina Orion",
        "Tekla Structures", "Navisworks", "PLAXIS", "OpenSees", "HEC-RAS", "HEC-HMS",
        "ArcGIS", "QGIS", "Google Earth Engine", "ERDAS Imagine", "Agisoft Metashape", "Pix4D", "Netcad", "ENVI",
        "Surpac", "Datamine", "Petrel",
        // Endüstri, kimya, çevre
        "GAMS", "CPLEX", "Gurobi", "Excel Solver", "Minitab", "AnyLogic", "Arena", "FlexSim",
        "Aspen Plus", "Aspen HYSYS", "ChemCAD", "DWSIM", "AERMOD", "SimaPro", "OpenLCA",
        // Bilimsel hesaplama, istatistik, araştırma
        "Fortran", "Mathematica", "VASP", "Quantum ESPRESSO", "LAMMPS", "GROMACS", "Astropy",
        "SPSS", "Stata", "SAS", "GraphPad Prism", "NVivo", "MAXQDA", "AMOS", "JASP", "Jamovi", "SmartPLS", "LISREL", "ATLAS.ti",
        "EViews", "Gretl", "PsychoPy", "E-Prime", "Praat", "Zotero / Mendeley", "LaTeX", "Excel VBA", "BLAST", "Bioconductor",
        "3D Slicer", "BeBiS",
        // Tasarım, medya, diğer
        "SketchUp", "3ds Max", "Adobe Photoshop", "ArchiCAD", "Rhino", "Grasshopper", "Lumion", "V-Ray", "Dynamo", "Enscape",
        "Twinmotion", "Adobe Illustrator", "Adobe InDesign", "After Effects", "Figma", "Adobe XD", "Canva",
        "Adobe Premiere", "DaVinci Resolve", "Final Cut Pro", "Google Analytics", "WordPress", "Moodle",
        "Logic Pro", "Ableton Live", "Sibelius / MuseScore", "SDL Trados", "MemoQ", "Lexpera", "Kazancı", "Westlaw", "HeinOnline",
        // O*NET'ten eklenen araçlar (23.12)
        "Visual Basic", "PL/SQL", "Bash", "PowerShell", "jQuery", "Hibernate", "Apache Hadoop", "Apache Kafka",
        "XGBoost", "Weka", "RapidMiner", "Jupyter Notebook", "Microsoft Access", "MariaDB", "Elasticsearch", "Apache Cassandra",
        "Neo4j", "Apache Hive", "Snowflake", "Apache Airflow", "Selenium", "JUnit", "Terraform", "VMware",
        "Splunk", "Nmap", "Snort", "Metasploit", "Burp Suite", "SAP ERP", "Microsoft Visio", "QlikView",
        "Salesforce", "Google Ads", "Drupal", "PowerPoint", "EndNote", "REDCap", "Qualtrics", "Mplus",
        "JMP", "Statistica", "WinBUGS", "Maple", "Mathcad", "OriginLab Origin", "SigmaPlot", "ChemDraw",
        "ImageJ", "FlowJo", "Autodesk Maya", "Cinema 4D", "ZBrush", "Avid Media Composer", "Audacity", "Pro Tools",
        "CorelDRAW", "GIMP", "Inkscape", "Adobe Lightroom", "MicroStation", "STAAD.Pro", "PTV Vissim", "EPA SWMM",
        "WaterCAD", "MapInfo", "Global Mapper", "MODFLOW", "Golden Software Surfer", "MSC Adams", "Tecplot", "SolidCAM",
        "PowerWorld Simulator", "WAsP", "windPRO", "RETScreen", "DesignBuilder", "eQUEST", "GaBi", "SuperPro Designer",
        "Maptek Vulcan", "LINGO", "ProModel", "Crystal Ball", "Bloomberg Terminal", "LexisNexis",
    };

    /// <summary>
    /// Daha özel beceri → daha genel beceri ya da kavram. Ebeveyn katalogda yoksa ara kavramdır ve
    /// <see cref="ConceptGroups"/>'ta hangi grubun altında olduğu yazılıdır.
    /// </summary>
    public static readonly (string Child, string Parent)[] Refinements =
    [
        // Yapay zekâ ve veri
        ("Makine öğrenmesi", "Yapay zeka"), ("Derin öğrenme", "Makine öğrenmesi"),
        ("Keras", "Derin öğrenme"), ("PyTorch", "Derin öğrenme"), ("TensorFlow", "Derin öğrenme"),
        ("scikit-learn", "Makine öğrenmesi"), ("Pekiştirmeli öğrenme", "Makine öğrenmesi"), ("Öneri sistemleri", "Makine öğrenmesi"),
        ("Bilgisayarla görü", "Yapay zeka"), ("Görüntü işleme", "Bilgisayarla görü"), ("OpenCV", "Bilgisayarla görü"),
        ("Tıbbi görüntü işleme", "Görüntü işleme"),
        // Görüntü işleme sinyal işlemenin de dalıdır (filtre, dönüşüm); OpenCV görüntü işleme aracıdır (sürüm 3).
        ("Görüntü işleme", "Sinyal işleme"), ("OpenCV", "Görüntü işleme"),
        ("Doğal dil işleme", "Yapay zeka"), ("Büyük dil modelleri (LLM)", "Doğal dil işleme"), ("Hugging Face", "Doğal dil işleme"),
        ("Üretken yapay zeka", "Yapay zeka"), ("Büyük dil modelleri (LLM)", "Üretken yapay zeka"),
        ("Prompt mühendisliği", "Büyük dil modelleri (LLM)"),
        ("Pandas", "Veri analizi"), ("NumPy", "Veri analizi"), ("Veri görselleştirme", "Veri analizi"), ("Veri madenciliği", "Veri analizi"),
        ("Power BI", "Veri görselleştirme"), ("Tableau", "Veri görselleştirme"),
        // Web ve mobil
        ("ASP.NET Core", "Arka uç geliştirme"), ("Spring Boot", "Arka uç geliştirme"), ("Django", "Arka uç geliştirme"),
        ("Flask", "Arka uç geliştirme"), ("Node.js", "Arka uç geliştirme"), ("Express.js", "Node.js"), ("Laravel", "Arka uç geliştirme"),
        ("REST API", "Arka uç geliştirme"), ("GraphQL", "Arka uç geliştirme"),
        ("React", "Ön yüz geliştirme"), ("Angular", "Ön yüz geliştirme"), ("Vue.js", "Ön yüz geliştirme"), ("Next.js", "React"),
        ("HTML / CSS", "Ön yüz geliştirme"),
        ("Flutter", "Mobil geliştirme"), ("React Native", "Mobil geliştirme"), ("Android geliştirme", "Mobil geliştirme"),
        ("iOS geliştirme", "Mobil geliştirme"),
        // Çerçeve ve kütüphane → dili (sürüm 3): React bilen JavaScript bilir; tersi değil (dil genel beceri, çerçeve araç).
        ("TypeScript", "JavaScript"), ("React", "JavaScript"), ("Angular", "TypeScript"), ("Vue.js", "JavaScript"), ("Node.js", "JavaScript"),
        ("Django", "Python"), ("Flask", "Python"), ("Pandas", "Python"), ("NumPy", "Python"),
        ("ASP.NET Core", "C#"), ("Spring Boot", "Java"), ("Flutter", "Dart"), ("Laravel", "PHP"),
        // Veritabanı ve altyapı
        ("PostgreSQL", "SQL"), ("MySQL", "SQL"), ("Microsoft SQL Server", "SQL"), ("SQLite", "SQL"), ("Oracle Database", "SQL"),
        ("Kubernetes", "Docker"), ("AWS", "Bulut bilişim"), ("Microsoft Azure", "Bulut bilişim"), ("Google Cloud", "Bulut bilişim"),
        ("Ağ güvenliği", "Siber güvenlik"), ("Ağ güvenliği", "Bilgisayar ağları"), ("Sızma testi", "Siber güvenlik"), ("CI/CD", "DevOps"),
        // Elektronik ve kontrol
        ("Arduino", "Mikrodenetleyici programlama"), ("STM32", "Mikrodenetleyici programlama"),
        ("Raspberry Pi", "Gömülü Linux"), ("VHDL", "FPGA"), ("Verilog", "FPGA"), ("FPGA", "Dijital devre tasarımı"), ("IoT", "Gömülü sistemler"),
        ("PID ayarı", "Kontrol sistemleri"), ("ROS", "Robotik"), ("Otonom sistemler", "Robotik"),
        ("Altium Designer", "PCB tasarımı"), ("KiCad", "PCB tasarımı"),
        // Makine
        ("ANSYS", "Sonlu elemanlar analizi"), ("Abaqus", "Sonlu elemanlar analizi"), ("COMSOL", "Sonlu elemanlar analizi"),
        ("ANSYS", "Hesaplamalı akışkanlar dinamiği (CFD)"),
        ("SolidWorks", "Bilgisayar destekli tasarım"), ("CATIA", "Bilgisayar destekli tasarım"), ("Siemens NX", "Bilgisayar destekli tasarım"),
        ("Fusion 360", "Bilgisayar destekli tasarım"), ("AutoCAD", "Bilgisayar destekli tasarım"),
        // İnşaat ve harita
        ("SAP2000", "Yapı statiği"), ("ETABS", "Yapı statiği"), ("Betonarme tasarım", "Yapı statiği"),
        ("Revit", "BIM"), ("ArcGIS", "Coğrafi bilgi sistemleri yazılımı"), ("QGIS", "Coğrafi bilgi sistemleri yazılımı"),
        // Kimya ve çevre
        ("UV-Vis spektroskopisi", "Spektroskopi"), ("FTIR", "Spektroskopi"), ("NMR yorumlama", "Spektroskopi"),
        ("HPLC", "Kromatografi"), ("GC-MS", "Kromatografi"),
        // Biyoloji
        ("qPCR", "PCR"), ("Western blot", "Protein analizi"), ("ELISA", "Protein analizi"), ("CRISPR", "Gen düzenleme"),
        ("Dizi analizi", "Genomik veri analizi"), ("BLAST", "Dizi analizi"), ("Bioconductor", "Genomik veri analizi"),
        // İstatistik ve iktisat
        ("SPSS", "İstatistik yazılımları"), ("R", "İstatistik yazılımları"), ("Stata", "İstatistik yazılımları"),
        ("SAS", "İstatistik yazılımları"), ("EViews", "İstatistik yazılımları"), ("Minitab", "İstatistik yazılımları"),
        ("Panel veri analizi", "Ekonometri"), ("Zaman serisi analizi", "Ekonometri"),
        // Sosyal bilimler ve psikoloji
        ("Derinlemesine görüşme", "Nitel araştırma"), ("Odak grup", "Nitel araştırma"), ("Etnografi", "Nitel araştırma"),
        ("İçerik analizi", "Nitel araştırma"), ("Söylem analizi", "Nitel araştırma"), ("NVivo", "Nitel araştırma"),
        ("MAXQDA", "Nitel araştırma"), ("Anket tasarımı", "Nicel araştırma"),
        ("PsychoPy", "Deney tasarımı"), ("E-Prime", "Deney tasarımı"), ("Ölçek geliştirme", "Psikometri"),
        // Hukuk
        ("İçtihat taraması", "Hukuki araştırma"), ("Mevzuat analizi", "Hukuki araştırma"), ("Lexpera", "Hukuki araştırma"),
        ("Kazancı", "Hukuki araştırma"), ("HeinOnline", "Hukuki araştırma"), ("Westlaw", "Hukuki araştırma"),
        // İletişim
        ("Adobe Premiere", "Video kurgu"), ("DaVinci Resolve", "Video kurgu"),
        // Mimarlık
        ("Rölöve", "Restorasyon"),
        // Eğitim
        ("Materyal geliştirme", "Öğretim tasarımı"), ("Ders planı hazırlama", "Öğretim tasarımı"), ("Canva", "Eğitim teknolojileri"),
        // Genişletme (17.12, tools/BeceriAgiOneri)
        ("Kablosuz haberleşme", "Haberleşme sistemleri"), ("Optik haberleşme", "Haberleşme sistemleri"), ("Mobil ağlar (5G)", "Kablosuz haberleşme"),
        ("GNU Radio", "Yazılım tanımlı radyo (SDR)"), ("HFSS", "Anten ve RF tasarımı"), ("CST Studio Suite", "Anten ve RF tasarımı"),
        ("Mikrodalga devre tasarımı", "Anten ve RF tasarımı"), ("Yük akışı analizi", "Güç sistemleri analizi"), ("Koruma ve röle koordinasyonu", "Güç sistemleri analizi"),
        ("DIgSILENT PowerFactory", "Güç sistemleri analizi"), ("ETAP", "Güç sistemleri analizi"), ("PSCAD", "Güç sistemleri analizi"),
        ("Güneş enerjisi sistemleri", "Yenilenebilir enerji sistemleri"), ("Rüzgar enerjisi sistemleri", "Yenilenebilir enerji sistemleri"), ("PVsyst", "Güneş enerjisi sistemleri"),
        ("HOMER Pro", "Yenilenebilir enerji sistemleri"), ("Batarya yönetim sistemleri", "Enerji depolama sistemleri"), ("EnergyPlus", "Bina enerji simülasyonu"),
        ("Isı değiştirici tasarımı", "Isı transferi"), ("CarSim", "Taşıt dinamiği"), ("Hesaplamalı akışkanlar dinamiği (CFD)", "Akışkanlar mekaniği"),
        ("Aerodinamik", "Akışkanlar mekaniği"), ("Gemi hidrodinamiği", "Akışkanlar mekaniği"), ("Gemi direnci ve sevki", "Gemi hidrodinamiği"),
        ("Maxsurf", "Gemi tasarımı"), ("OpenFOAM", "Hesaplamalı akışkanlar dinamiği (CFD)"), ("Ansys Fluent", "Hesaplamalı akışkanlar dinamiği (CFD)"),
        ("STAR-CCM+", "Hesaplamalı akışkanlar dinamiği (CFD)"), ("LS-DYNA", "Sonlu elemanlar analizi"), ("HyperMesh", "Sonlu elemanlar analizi"),
        ("MSC Nastran", "Sonlu elemanlar analizi"), ("PTC Creo", "Bilgisayar destekli tasarım"), ("Autodesk Inventor", "Bilgisayar destekli tasarım"),
        ("Solid Edge", "Bilgisayar destekli tasarım"), ("Mastercam", "CNC programlama"), ("3B yazıcı", "Eklemeli imalat"),
        ("Koordinat ölçüm makinesi (CMM)", "Kalite kontrol"), ("İstatistiksel süreç kontrolü", "Kalite kontrol"), ("Kalite kontrol", "Kalite yönetimi"),
        ("Altı Sigma", "Kalite yönetimi"), ("XFLR5", "Aerodinamik"), ("Roket motoru tasarımı", "İtki sistemleri"),
        ("Optimizasyon", "Yöneylem araştırması"), ("Simülasyon modelleme", "Yöneylem araştırması"), ("Karar analizi", "Yöneylem araştırması"),
        ("Matematiksel programlama", "Optimizasyon"), ("Doğrusal programlama", "Matematiksel programlama"), ("Tamsayılı programlama", "Matematiksel programlama"),
        ("Metasezgisel algoritmalar", "Optimizasyon"), ("GAMS", "Matematiksel programlama"), ("CPLEX", "Matematiksel programlama"),
        ("Gurobi", "Matematiksel programlama"), ("Excel Solver", "Matematiksel programlama"), ("Çok kriterli karar verme", "Karar analizi"),
        ("AHP", "Çok kriterli karar verme"), ("TOPSIS", "Çok kriterli karar verme"), ("Çizelgeleme", "Üretim planlama"),
        ("AnyLogic", "Simülasyon modelleme"), ("Arena", "Simülasyon modelleme"), ("FlexSim", "Simülasyon modelleme"),
        ("Zemin mekaniği", "Geoteknik"), ("Zemin iyileştirme", "Geoteknik"), ("PLAXIS", "Geoteknik"),
        ("Beton teknolojisi", "Yapı malzemeleri"), ("Deprem performans değerlendirmesi", "Deprem mühendisliği"), ("OpenSees", "Deprem mühendisliği"),
        ("ideCAD", "Yapı statiği"), ("STA4CAD", "Yapı statiği"), ("Probina Orion", "Yapı statiği"),
        ("Tekla Structures", "BIM"), ("Navisworks", "BIM"), ("ArchiCAD", "BIM"),
        ("HEC-RAS", "Hidrolik"), ("HEC-HMS", "Hidroloji"), ("Ulaştırma planlama", "Ulaştırma mühendisliği"),
        ("Trafik mühendisliği", "Ulaştırma mühendisliği"), ("Karayolu tasarımı", "Ulaştırma mühendisliği"), ("Coğrafi bilgi sistemleri yazılımı", "Coğrafi bilgi sistemleri"),
        ("Netcad", "Coğrafi bilgi sistemleri yazılımı"), ("Google Earth Engine", "Uzaktan algılama"), ("ERDAS Imagine", "Uzaktan algılama"),
        ("ENVI", "Uzaktan algılama"), ("LiDAR", "Uzaktan algılama"), ("Agisoft Metashape", "Fotogrametri"),
        ("Pix4D", "Fotogrametri"), ("Sismik yöntemler", "Jeofizik yöntemler"), ("Sismik veri işleme", "Sismik yöntemler"),
        ("Sismik yorumlama", "Sismik yöntemler"), ("Gravite ve manyetik yöntemler", "Jeofizik yöntemler"), ("Elektrik özdirenç yöntemi", "Jeofizik yöntemler"),
        ("Yer radarı (GPR)", "Jeofizik yöntemler"), ("Mikrotremor ölçümleri", "Jeofizik yöntemler"), ("Flotasyon", "Cevher hazırlama"),
        ("Surpac", "Maden planlama"), ("Datamine", "Maden planlama"), ("Rezervuar simülasyonu", "Rezervuar mühendisliği"),
        ("Kuyu logu analizi", "Petrofizik"), ("Gömülü Linux", "Gömülü sistemler"), ("Mikrodenetleyici programlama", "Gömülü sistemler"),
        ("ESP32", "Mikrodenetleyici programlama"), ("FreeRTOS", "Gerçek zamanlı sistemler"), ("LTspice", "Devre simülasyonu"),
        ("Multisim", "Devre simülasyonu"), ("PSpice", "Devre simülasyonu"), ("Xilinx Vivado", "FPGA"),
        ("Intel Quartus", "FPGA"), ("Cadence Virtuoso", "VLSI tasarımı"), ("Model öngörülü kontrol (MPC)", "Kontrol sistemleri"),
        ("Bulanık mantık denetimi", "Kontrol sistemleri"), ("Hareket planlama", "Robotik"), ("SLAM", "Robotik"),
        ("Endüstriyel robot programlama", "Robotik"), ("Siemens TIA Portal", "PLC programlama"), ("Aspen Plus", "Proses simülasyonu"),
        ("Aspen HYSYS", "Proses simülasyonu"), ("ChemCAD", "Proses simülasyonu"), ("DWSIM", "Proses simülasyonu"),
        ("Fermantasyon", "Biyoproses mühendisliği"), ("Biyoreaktör tasarımı", "Biyoproses mühendisliği"), ("Biyoreaktör tasarımı", "Reaktör tasarımı"),
        ("Membran prosesleri", "Ayırma prosesleri"), ("Adsorpsiyon", "Ayırma prosesleri"), ("Raman spektroskopisi", "Spektroskopi"),
        ("Atomik absorpsiyon spektroskopisi (AAS)", "Spektroskopi"), ("ICP-OES", "Spektroskopi"), ("Floresans spektroskopisi", "Spektroskopi"),
        ("XPS", "Spektroskopi"), ("LC-MS", "Kromatografi"), ("Döngüsel voltametri", "Elektrokimya"),
        ("SEM", "Elektron mikroskopisi"), ("TEM", "Elektron mikroskopisi"), ("Sertlik ölçümü", "Mekanik testler"),
        ("Çekme testi", "Mekanik testler"), ("Yorulma testi", "Mekanik testler"), ("DSC", "Termal analiz"),
        ("TGA", "Termal analiz"), ("VASP", "Yoğunluk fonksiyonel teorisi"), ("Quantum ESPRESSO", "Yoğunluk fonksiyonel teorisi"),
        ("LAMMPS", "Moleküler dinamik simülasyonu"), ("GROMACS", "Moleküler dinamik simülasyonu"), ("Hava kirliliği modelleme", "Hava kalitesi"),
        ("AERMOD", "Hava kirliliği modelleme"), ("Biyolojik arıtma", "Su ve atık su arıtımı"), ("SimaPro", "Yaşam döngüsü analizi"),
        ("OpenLCA", "Yaşam döngüsü analizi"), ("HACCP", "Gıda güvenliği"), ("Tekstür analizi", "Gıda analizi"),
        ("Akıllı tekstiller", "Teknik tekstiller"), ("RNA-seq analizi", "Genomik veri analizi"), ("EEG analizi", "Biyosinyal işleme"),
        ("EKG analizi", "Biyosinyal işleme"), ("3D Slicer", "Tıbbi görüntü işleme"), ("Randomize kontrollü çalışma", "Klinik çalışma tasarımı"),
        ("Sistematik derleme", "Literatür taraması"), ("Lojistik regresyon", "Regresyon analizi"), ("Faktör analizi", "Çok değişkenli analiz"),
        ("Yapısal eşitlik modellemesi", "Çok değişkenli analiz"), ("AMOS", "Yapısal eşitlik modellemesi"), ("LISREL", "Yapısal eşitlik modellemesi"),
        ("SmartPLS", "Yapısal eşitlik modellemesi"), ("JASP", "İstatistik yazılımları"), ("Jamovi", "İstatistik yazılımları"),
        ("Gretl", "İstatistik yazılımları"), ("GraphPad Prism", "İstatistik yazılımları"), ("Eşbütünleşme analizi", "Zaman serisi analizi"),
        ("ATLAS.ti", "Nitel araştırma"), ("Tematik analiz", "Nitel araştırma"), ("Temellendirilmiş kuram", "Nitel araştırma"),
        ("Final Cut Pro", "Video kurgu"), ("Figma", "UI tasarımı"), ("Adobe XD", "UI tasarımı"),
        ("Kullanılabilirlik testi", "Kullanıcı araştırması"), ("Grasshopper", "Parametrik tasarım"), ("Dynamo", "Parametrik tasarım"),
        ("Lumion", "Mimari görselleştirme"), ("V-Ray", "Mimari görselleştirme"), ("Enscape", "Mimari görselleştirme"),
        ("Twinmotion", "Mimari görselleştirme"), ("Lazer tarama", "Rölöve"), ("Mekân dizimi analizi", "Kentsel analiz"),
        ("Praat", "Fonetik analiz"), ("SDL Trados", "Bilgisayar destekli çeviri"), ("MemoQ", "Bilgisayar destekli çeviri"),
        ("Ardıl çeviri", "Sözlü çeviri"), ("Simultane çeviri", "Sözlü çeviri"), ("Moodle", "Eğitim teknolojileri"),
        ("Fotogrametri", "Uzaktan algılama"),
        // ESCO'da olup katalogda eksik olan temel beceriler (23.12; bağlar bize ait, ESCO'nun üst kavramları alınmadı)
        ("Ön yüz geliştirme", "Web geliştirme"), ("Arka uç geliştirme", "Web geliştirme"), ("Bilgi çıkarımı", "Doğal dil işleme"), ("Makine çevirisi", "Doğal dil işleme"),
        ("Metin madenciliği", "Doğal dil işleme"), ("Optik karakter tanıma (OCR)", "Görüntü işleme"), ("Ansible", "DevOps"), ("Jenkins", "CI/CD"),
        ("Wireshark", "Bilgisayar ağları"), ("Adli bilişim", "Siber güvenlik"), ("Bilgi güvenliği standartları", "Siber güvenlik"), ("Elektrikli tahrik sistemleri", "Elektrik makineleri"),
        ("Elektromekanik sistemler", "Mekatronik"), ("Tahribatsız muayene", "Kalite kontrol"), ("Metroloji", "Kalite kontrol"), ("Takım tezgâhları", "Talaşlı imalat"),
        ("Elektrokaplama", "Kaplama teknolojileri"), ("Soğutma sistemleri", "HVAC sistemleri"), ("Hidroelektrik enerji", "Yenilenebilir enerji sistemleri"), ("Jeotermal enerji", "Yenilenebilir enerji sistemleri"),
        ("Demiryolu mühendisliği", "Ulaştırma mühendisliği"), ("Havaalanı planlama", "Ulaştırma mühendisliği"), ("Yağmur suyu yönetimi", "Hidroloji"), ("Topografya", "Mühendislik ölçmeleri"),
        ("Batimetri", "Mühendislik ölçmeleri"), ("Petrol rafinasyonu", "Ayırma prosesleri"), ("Suyun yeniden kullanımı", "Su ve atık su arıtımı"), ("MongoDB", "NoSQL"),
        ("Redis", "NoSQL"),
        // Gözden geçirme (23.12): eksik bağlar
        ("Unreal Engine", "Oyun geliştirme"), ("Unity", "Oyun geliştirme"), ("Godot", "Oyun geliştirme"), ("Blender", "3B modelleme"),
        ("React Native", "JavaScript"), ("Jira", "Agile / Scrum"), ("Çelik yapılar", "Yapı statiği"), ("Primavera P6", "Yapım yönetimi"),
        ("MS Project", "Proje yönetimi"), ("TRNSYS", "Bina enerji simülasyonu"), ("Koordinat ölçüm makinesi (CMM)", "Metroloji"), ("GC-MS", "Kütle spektrometresi"),
        ("LC-MS", "Kütle spektrometresi"), ("Petrografi", "Petroloji"), ("Nanomalzemeler", "Nanoteknoloji"), ("Jeofizik ters çözüm", "Jeofizik yöntemler"),
        // Diğer bölümlerde ESCO'dan eklenenler (23.12)
        ("Katılımlı gözlem", "Nitel araştırma"), ("Tedarikçi yönetimi", "Tedarik zinciri yönetimi"), ("Renk düzenleme", "Video kurgu"), ("Konuşma tanıma", "Doğal dil işleme"),
        ("E-öğrenme", "Eğitim teknolojileri"), ("Zararlı yönetimi", "Bitki koruma"), ("Gübreleme", "Bitki besleme"), ("Gıda hijyeni", "Gıda güvenliği"),
        ("Tehlikeli atık yönetimi", "Atık yönetimi"),
        // O*NET'ten eklenen araçların üst becerileri (23.12)
        ("PL/SQL", "SQL"), ("jQuery", "JavaScript"), ("Hibernate", "Java"), ("XGBoost", "Makine öğrenmesi"),
        ("Weka", "Makine öğrenmesi"), ("RapidMiner", "Veri madenciliği"), ("MariaDB", "SQL"), ("Elasticsearch", "NoSQL"),
        ("Apache Cassandra", "NoSQL"), ("Neo4j", "NoSQL"), ("Apache Hive", "Veri ambarı"), ("Snowflake", "Veri ambarı"),
        ("Apache Airflow", "ETL"), ("Selenium", "Yazılım testi"), ("JUnit", "Yazılım testi"), ("Terraform", "DevOps"),
        ("Nmap", "Ağ güvenliği"), ("Snort", "Ağ güvenliği"), ("Metasploit", "Sızma testi"), ("Burp Suite", "Sızma testi"),
        ("SAP ERP", "ERP sistemleri"), ("QlikView", "Veri görselleştirme"), ("Salesforce", "CRM"), ("Google Ads", "Dijital pazarlama"),
        ("PowerPoint", "Sunum hazırlama"), ("REDCap", "Hasta verisi toplama"), ("Qualtrics", "Anket tasarımı"), ("Mplus", "Yapısal eşitlik modellemesi"),
        ("JMP", "İstatistik yazılımları"), ("Statistica", "İstatistik yazılımları"), ("WinBUGS", "Bayesçi istatistik"), ("ImageJ", "Görüntü işleme"),
        ("FlowJo", "Akış sitometrisi"), ("Autodesk Maya", "3B modelleme"), ("Autodesk Maya", "3B animasyon"), ("Cinema 4D", "3B modelleme"),
        ("Cinema 4D", "3B animasyon"), ("ZBrush", "3B modelleme"), ("Avid Media Composer", "Video kurgu"), ("Audacity", "Ses kaydı"),
        ("Pro Tools", "Ses kaydı ve miksaj"), ("CorelDRAW", "Grafik tasarım"), ("Inkscape", "İllüstrasyon"), ("Adobe Lightroom", "Fotoğrafçılık"),
        ("MicroStation", "Bilgisayar destekli tasarım"), ("STAAD.Pro", "Yapı statiği"), ("PTV Vissim", "Trafik mühendisliği"), ("EPA SWMM", "Yağmur suyu yönetimi"),
        ("WaterCAD", "Hidrolik"), ("MapInfo", "Coğrafi bilgi sistemleri yazılımı"), ("Global Mapper", "Coğrafi bilgi sistemleri yazılımı"), ("MODFLOW", "Hidrojeoloji"),
        ("SolidCAM", "CNC programlama"), ("PowerWorld Simulator", "Güç sistemleri analizi"), ("WAsP", "Rüzgar enerjisi sistemleri"), ("windPRO", "Rüzgar enerjisi sistemleri"),
        ("RETScreen", "Yenilenebilir enerji sistemleri"), ("DesignBuilder", "Bina enerji simülasyonu"), ("eQUEST", "Bina enerji simülasyonu"), ("GaBi", "Yaşam döngüsü analizi"),
        ("SuperPro Designer", "Proses simülasyonu"), ("Maptek Vulcan", "Maden planlama"), ("LINGO", "Matematiksel programlama"), ("ProModel", "Simülasyon modelleme"),
        ("Crystal Ball", "Monte Carlo simülasyonu"), ("LexisNexis", "Hukuki araştırma"),
    ];

    /// <summary>Katalogda olmayan ara kavramların bağlandığı grup.</summary>
    public static readonly IReadOnlyDictionary<string, string> ConceptGroups = new Dictionary<string, string>
    {
        ["Gömülü Linux"] = "embedded",
        ["Coğrafi bilgi sistemleri yazılımı"] = "gis", ["Spektroskopi"] = "lab_chem", ["Kromatografi"] = "lab_chem",
        ["Protein analizi"] = "lab_bio", ["Gen düzenleme"] = "lab_bio", ["İstatistik yazılımları"] = "stats",
        ["Nitel araştırma"] = "social_methods", ["Nicel araştırma"] = "social_methods",
        ["Devre simülasyonu"] = "ee_tools", ["Elektron mikroskopisi"] = "materials", ["Matematiksel programlama"] = "ie", ["Ulaştırma mühendisliği"] = "civil", ["Sismik yöntemler"] = "geophysics", ["Mimari görselleştirme"] = "arch_tools", ["Bilgisayar destekli çeviri"] = "translation", ["Sözlü çeviri"] = "translation",
    };
}
