using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Asisteer.Data;

namespace Asisteer.Services;

public sealed record CvLocalExtraction(
    string FullName,
    string University,
    int? DepartmentId,
    string? DepartmentCustom,
    IReadOnlyList<string> Skills,
    string Goal,
    string ContactEmail,
    string GithubUrl,
    IReadOnlyList<string> OtherLinks,
    string? City,
    Stage? Stage,
    StudyStatus? Status)
{
    /// <summary>Eğitim kayıtları (birden çok okul olabilir).</summary>
    public IReadOnlyList<EducationEntry> Education { get; init; } = [];

    /// <summary>Staj, iş ve görevler, zaman aralıklarıyla.</summary>
    public IReadOnlyList<ExperienceEntry> Experience { get; init; } = [];

    public IReadOnlyList<ProjectEntry> Projects { get; init; } = [];
    public IReadOnlyList<CertificationEntry> Certifications { get; init; } = [];
    public IReadOnlyList<LanguageEntry> Languages { get; init; } = [];

    public bool HasAnyData =>
        Education.Count > 0
        || Projects.Count > 0 || Certifications.Count > 0 || Languages.Count > 0
        || Experience.Count > 0
        ||
        !string.IsNullOrWhiteSpace(FullName)
        || !string.IsNullOrWhiteSpace(University)
        || DepartmentId is not null
        || !string.IsNullOrWhiteSpace(ContactEmail)
        || !string.IsNullOrWhiteSpace(GithubUrl)
        || OtherLinks.Count > 0
        || Skills.Count > 0
        || !string.IsNullOrWhiteSpace(City)
        || Goal.Length >= 20;
}

/// <summary>
/// Gemini kapalıyken veya onaysızken de CV metninden ve köprülerden iletişim, okul, bölüm, beceri,
/// şehir, seviye ve kısa tanıtımı yerel olarak çıkarır.
/// </summary>
public static partial class CvExtractor
{
    private static readonly Lazy<IReadOnlyList<string>> AllCatalogSkills = new(() =>
        SkillCatalog.Groups
            .SelectMany(g => g.Skills)
            .Distinct(StringComparer.Create(Catalog.Tr, true))
            .OrderByDescending(s => s.Length)
            .ToList());

    /// <summary>İngilizce ve kısa yazımların listedeki karşılığı; beceri eşleştirmesi de bunu kullanır.</summary>
    internal static IReadOnlyList<(string Alias, string Skill)> Aliases => SkillAliases;

    private static readonly (string Alias, string Skill)[] SkillAliases =
    [
        ("natural language processing", "Doğal dil işleme"),
        ("artificial intelligence", "Yapay zeka"),
        ("ai", "Yapay zeka"),
        ("large language models", "Büyük dil modelleri (LLM)"),
        ("large language model", "Büyük dil modelleri (LLM)"),
        ("llm", "Büyük dil modelleri (LLM)"),
        ("llms", "Büyük dil modelleri (LLM)"),
        ("generative ai", "Üretken yapay zeka"),
        ("prompt engineering", "Prompt mühendisliği"),
        ("image processing", "Görüntü işleme"),
        ("data mining", "Veri madenciliği"),
        ("recommender systems", "Öneri sistemleri"),
        ("recommendation systems", "Öneri sistemleri"),
        ("cloud computing", "Bulut bilişim"),
        ("penetration testing", "Sızma testi"),
        ("network security", "Ağ güvenliği"),
        ("blockchain", "Blokzincir"),
        ("agile", "Agile / Scrum"),
        ("scrum", "Agile / Scrum"),
        ("operations research", "Yöneylem araştırması"),
        ("fluid mechanics", "Akışkanlar mekaniği"),
        ("strength of materials", "Mukavemet"),
        ("mechatronics", "Mekatronik"),
        ("autonomous systems", "Otonom sistemler"),
        ("digital marketing", "Dijital pazarlama"),
        ("oracle", "Oracle Database"),
        ("machine learning", "Makine öğrenmesi"),
        ("deep learning", "Derin öğrenme"),
        ("computer vision", "Bilgisayarla görü"),
        ("reinforcement learning", "Pekiştirmeli öğrenme"),
        ("data analysis", "Veri analizi"),
        ("data visualization", "Veri görselleştirme"),
        ("data modeling", "Veri modelleme"),
        ("software architecture", "Yazılım mimarisi"),
        ("software testing", "Yazılım testi"),
        ("operating systems", "İşletim sistemleri"),
        ("computer networks", "Bilgisayar ağları"),
        ("distributed systems", "Dağıtık sistemler"),
        ("algorithms", "Algoritmalar"),
        ("data structures", "Veri yapıları"),
        ("project management", "Proje yönetimi"),
        ("literature review", "Literatür taraması"),
        ("academic writing", "Akademik yazım"),
        ("cyber security", "Siber güvenlik"),
        ("cybersecurity", "Siber güvenlik"),
        ("finite element analysis", "Sonlu elemanlar analizi"),
        ("embedded systems", "Gömülü sistemler"),
        ("control systems", "Kontrol sistemleri"),
        ("signal processing", "Sinyal işleme"),
        ("object oriented", "Nesne yönelimli tasarım"),
        ("microsoft sql server", "Microsoft SQL Server"),
        ("ms sql", "Microsoft SQL Server"),
        ("mssql", "Microsoft SQL Server"),
        ("postgres", "PostgreSQL"),
        ("asp.net core", "ASP.NET Core"),
        ("asp.net", "ASP.NET Core"),
        (".net core", "ASP.NET Core"),
        (".net", "ASP.NET Core"),
        ("dotnet", "ASP.NET Core"),
        ("nodejs", "Node.js"),
        ("reactjs", "React"),
        ("vuejs", "Vue.js"),
        ("nextjs", "React"),
        ("golang", "Go"),
        ("sklearn", "scikit-learn"),
        ("pytorch", "PyTorch"),
        ("tensorflow", "TensorFlow"),
        ("html5", "HTML / CSS"),
        ("css3", "HTML / CSS"),
        ("html", "HTML / CSS"),
        ("css", "HTML / CSS"),
        ("nlp", "Doğal dil işleme"),
        // İngilizce CV'lerde sık geçen ve listede Türkçe adıyla duran beceriler
        ("medical image processing", "Tıbbi görüntü işleme"),
        ("medical image analysis", "Tıbbi görüntü işleme"),
        ("big data", "Büyük veri (Spark)"),
        ("apache spark", "Büyük veri (Spark)"),
        ("parallel programming", "Paralel programlama"),
        ("compilers", "Derleyiciler"),
        ("object-oriented programming", "Nesne yönelimli tasarım"),
        ("oop", "Nesne yönelimli tasarım"),
        ("requirements analysis", "Gereksinim analizi"),
        ("business analysis", "İş analizi"),
        ("process modeling", "Süreç modelleme (BPMN)"),
        ("bpmn", "Süreç modelleme (BPMN)"),
        ("robotics", "Robotik"),
        ("sensor integration", "Sensör entegrasyonu"),
        ("pid control", "PID ayarı"),
        ("plc programming", "PLC programlama"),
        ("power electronics", "Güç elektroniği"),
        ("analog circuit design", "Analog devre tasarımı"),
        ("digital circuit design", "Dijital devre tasarımı"),
        ("pcb design", "PCB tasarımı"),
        ("communication systems", "Haberleşme sistemleri"),
        ("renewable energy", "Yenilenebilir enerji sistemleri"),
        ("microcontroller programming", "Mikrodenetleyici programlama"),
        ("real-time systems", "Gerçek zamanlı sistemler"),
        ("internet of things", "IoT"),
        ("technical drawing", "Teknik resim"),
        ("finite element method", "Sonlu elemanlar analizi"),
        ("fea", "Sonlu elemanlar analizi"),
        ("computational fluid dynamics", "Hesaplamalı akışkanlar dinamiği (CFD)"),
        ("cfd", "Hesaplamalı akışkanlar dinamiği (CFD)"),
        ("heat transfer", "Isı transferi"),
        ("vibration analysis", "Titreşim analizi"),
        ("cnc programming", "CNC programlama"),
        ("3d printing", "3B yazıcı"),
        ("additive manufacturing", "Eklemeli imalat"),
        ("quality control", "Kalite kontrol"),
        ("lean manufacturing", "Yalın üretim"),
        ("aerodynamics", "Aerodinamik"),
        ("composite materials", "Kompozit malzemeler"),
        ("structural analysis", "Yapısal analiz"),
        ("earthquake engineering", "Deprem mühendisliği"),
        ("geotechnics", "Geoteknik"),
        ("geotechnical engineering", "Geoteknik"),
        ("hydraulics", "Hidrolik"),
        ("construction management", "Yapım yönetimi"),
        ("geographic information systems", "Coğrafi bilgi sistemleri"),
        ("gis", "Coğrafi bilgi sistemleri"),
        ("remote sensing", "Uzaktan algılama"),
        ("photogrammetry", "Fotogrametri"),
        ("optimization", "Optimizasyon"),
        ("linear programming", "Doğrusal programlama"),
        ("simulation modeling", "Simülasyon modelleme"),
        ("supply chain management", "Tedarik zinciri yönetimi"),
        ("production planning", "Üretim planlama"),
        ("quality management", "Kalite yönetimi"),
        ("six sigma", "Altı Sigma"),
        ("ergonomics", "Ergonomi"),
        ("decision analysis", "Karar analizi"),
        ("thermodynamics", "Termodinamik"),
        ("process control", "Proses kontrolü"),
        ("reactor design", "Reaktör tasarımı"),
        ("wastewater treatment", "Su ve atık su arıtımı"),
        ("life cycle assessment", "Yaşam döngüsü analizi"),
        ("sustainability", "Sürdürülebilirlik"),
        ("food microbiology", "Gıda mikrobiyolojisi"),
        ("food analysis", "Gıda analizi"),
        ("materials characterization", "Malzeme karakterizasyonu"),
        ("polymers", "Polimerler"),
        ("nanomaterials", "Nanomalzemeler"),
        ("cell culture", "Hücre kültürü"),
        ("dna isolation", "DNA izolasyonu"),
        ("gel electrophoresis", "Jel elektroforezi"),
        ("microscopy", "Mikroskopi"),
        ("cloning", "Klonlama"),
        ("bioinformatics", "Biyoinformatik"),
        ("sequence analysis", "Dizi analizi"),
        ("genomic data analysis", "Genomik veri analizi"),
        ("phylogenetics", "Filogenetik"),
        ("biosignal processing", "Biyosinyal işleme"),
        ("biomaterials", "Biyomalzemeler"),
        ("medical device design", "Medikal cihaz tasarımı"),
        ("biomechanics", "Biyomekanik"),
        ("clinical research", "Klinik çalışma tasarımı"),
        ("systematic review", "Sistematik derleme"),
        ("meta-analysis", "Meta-analiz"),
        ("meta analysis", "Meta-analiz"),
        ("biostatistics", "Biyoistatistik"),
        ("survival analysis", "Sağkalım analizi"),
        ("pharmacology", "Farmakoloji"),
        ("patient care", "Hasta bakımı"),
        ("survey design", "Anket tasarımı"),
        ("data collection", "Veri toplama"),
        ("report writing", "Rapor yazımı"),
        ("english", "İngilizce"),
        ("german", "Almanca"),
        ("french", "Fransızca"),
        ("arabic", "Arapça"),
        ("russian", "Rusça"),
        ("spanish", "İspanyolca"),
        ("italian", "İtalyanca"),
        ("japanese", "Japonca"),
        ("chinese", "Çince"),
        ("korean", "Korece"),
    ];

    private static readonly string[] SkillSectionHeads =
    [
        "skills", "technical skills", "core skills", "key skills", "skills and tools", "tools and technologies", "technologies",
        "competencies", "core competencies", "beceriler", "teknik beceriler", "yetenekler", "yetkinlikler", "bilgisayar becerileri",
    ];

    private static readonly string[] OtherSectionHeads =
    [
        "experience", "work experience", "professional experience", "education", "projects", "languages", "references",
        "certificates", "certifications", "publications", "awards", "interests", "hobbies", "summary", "profile", "about me",
        "deneyim", "is deneyimi", "egitim", "projeler", "diller", "yabanci diller", "referanslar", "sertifikalar", "yayinlar",
        "oduller", "ilgi alanlari", "hobiler", "hakkimda", "ozet",
        "contact", "contact information", "personal information", "iletisim", "iletisim bilgileri", "kisisel bilgiler",
        "kurslar", "courses", "yetenekler ve ilgi alanlari",
    ];

    /// <summary>Beceri bölümüne karışan kurum adları: iki sütunlu CV'lerde fakülte ya da okul adı beceri gibi okunmasın.</summary>
    private static readonly string[] InstitutionWords =
    [
        "fakultesi", "universitesi", "yuksekokulu", "enstitusu", "lisesi", "bolumu", "meslek yuksekokulu",
        "faculty", "university", "college", "school", "institute", "department",
    ];

    /// <summary>
    /// "Skills / Beceriler" bölümünde yazılı, listede olmayan beceriler ("Image Analysis", "OpenCV"). Bölüm başlığından sonraki
    /// en fazla 6 satır, başka bir bölüm başlığına kadar okunur. Listedeki bir beceriye denk gelen yazım tekrar eklenmez.
    /// </summary>
    private static IEnumerable<string> SkillSectionItems(string text)
    {
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var colon = line.IndexOf(':');
            var head = Catalog.FoldPlain(colon > 0 ? line[..colon] : line);
            if (!SkillSectionHeads.Contains(head)) continue;
            var chunk = new List<string>();
            if (colon > 0 && colon < line.Length - 1) chunk.Add(line[(colon + 1)..]);
            for (var j = i + 1; j < lines.Length && j <= i + 6; j++)
            {
                var next = lines[j].Trim();
                if (next.Length == 0) continue;
                var nc = next.IndexOf(':');
                var nextHead = Catalog.FoldPlain(nc > 0 ? next[..nc] : next);
                if (OtherSectionHeads.Contains(nextHead) || SkillSectionHeads.Contains(nextHead)) break;
                chunk.Add(nc > 0 && nc < 30 ? next[(nc + 1)..] : next);
            }
            foreach (var item in string.Join(",", chunk).Split([',', ';', '•', '·', '|', '\t'], StringSplitOptions.RemoveEmptyEntries))
            {
                var t = item.Trim(' ', '.', '-', '–', '*', '(', ')');
                if (t.Length is < 2 or > 40 || t.Count(ch => ch == ' ') > 4 || t.Contains(':') || t.All(ch => !char.IsLetter(ch))) continue;
                var folded = Catalog.FoldPlain(t);
                if (OtherSectionHeads.Contains(folded) || SkillSectionHeads.Contains(folded)) continue;
                if (InstitutionWords.Any(w => (" " + folded + " ").Contains(" " + w + " ", StringComparison.Ordinal))) continue;
                yield return t;
            }
            yield break;
        }
    }

    private static readonly Lazy<IReadOnlyList<(string City, string Folded)>> FoldedCities = new(() =>
        Catalog.Cities
            .Select(c => (City: c, Folded: FoldAscii(c)))
            .OrderByDescending(x => x.Folded.Length)
            .ToList());

    public static CvLocalExtraction Extract(string? text, IEnumerable<string>? links = null, string? fallbackUniversity = null, string? fallbackDepartment = null, IReadOnlyList<string>? fallbackSkills = null)
    {
        var linkPick = CvLinks.From(text, links);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new CvLocalExtraction(
                "", "", null, null, [], "",
                linkPick.ContactEmail, linkPick.GithubUrl, linkPick.OtherLinks,
                null, null, null);
        }

        var sanitized = PromptGuard.Sanitize(text, PdfText.MaxChars).Text;
        var lines = sanitized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var (university, dept) = ExtractEducation(lines);
        var skills = ExtractSkills(sanitized);
        var city = ExtractCity(lines);
        var (stage, status) = ExtractStageAndStatus(sanitized);
        var fullName = ExtractFullName(lines, university, dept?.Name);
        skills = WithoutName(skills, fullName);

        var effectiveUni = !string.IsNullOrEmpty(university) ? university : fallbackUniversity;
        var effectiveDept = dept?.Name ?? fallbackDepartment;
        var effectiveSkills = skills.Count > 0 ? skills : fallbackSkills;
        var goal = StudentVoice.FromDocument(sanitized, effectiveUni, effectiveDept, effectiveSkills);
        var career = CareerExtractor.Extract(sanitized);
        var education = career.Education.Count > 0
            ? career.Education
            : FallbackEducation(sanitized, university, dept, stage, career.Experience);

        return new CvLocalExtraction(
            fullName,
            university,
            dept?.Id,
            null,
            skills,
            goal,
            linkPick.ContactEmail,
            linkPick.GithubUrl,
            linkPick.OtherLinks,
            city,
            stage,
            status)
        {
            Education = education,
            Experience = career.Experience,
            Projects = ExtractProjects(sanitized),
            Certifications = ExtractCertifications(sanitized),
            Languages = ExtractLanguages(sanitized),
        };
    }

    [GeneratedRegex(@"(?<!\d)((?:19|20)\d{2})\s*[-–—]\s*((?:19|20)\d{2}(?!\d)|halen|devam ediyor|günümüz|present|current|now)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YearRangeRegex();

    /// <summary>
    /// Eğitim bölümü satır satır okunamadıysa (iki sütunlu tasarımda PDF metni karışık sırayla gelir) okul, bölüm ve
    /// metindeki bir yıl aralığından tek bir eğitim kaydı kurulur: "2023-2027" + "Bilgisayar Mühendisliği" + "Gedik Üniversitesi".
    /// Deneyim kayıtlarının yıl aralıkları kullanılmaz. Okul bulunamadıysa kayıt kurulmaz.
    /// </summary>
    private static IReadOnlyList<EducationEntry> FallbackEducation(
        string text, string university, Department? dept, Stage? stage, IReadOnlyList<ExperienceEntry> experience)
    {
        if (string.IsNullOrWhiteSpace(university)) return [];
        var nowYear = DateTime.UtcNow.Year;
        int? start = null, end = null;
        var ongoing = false;
        foreach (Match m in YearRangeRegex().Matches(text))
        {
            var from = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            if (from < 1950 || from > nowYear) continue;
            if (experience.Any(x => x.StartYear == from)) continue;
            int? to = int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var y) ? y : null;
            if (to is int t && (t < from || t > nowYear + 7)) continue;
            start = from;
            end = to;
            ongoing = to is null;
            break;
        }
        var level = stage switch
        {
            Stage.Associate => EducationLevel.Associate,
            Stage.Masters => EducationLevel.Master,
            Stage.PhD => EducationLevel.PhD,
            _ => EducationLevel.Bachelor,
        };
        return
        [
            new EducationEntry
            {
                Level = level,
                Field = dept?.Name ?? "",
                Institution = university,
                StartYear = start,
                EndYear = end,
                Ongoing = ongoing,
            },
        ];
    }

    private static (string University, Department? Dept) ExtractEducation(string[] lines)
    {
        string university = "";
        var universityScore = 0;
        Department? dept = null;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = LabelPrefixRegex().Replace(lines[i], "").Trim();
            if (line.Length < 4) continue;
            var joined = i + 1 < lines.Length
                ? line + " " + LabelPrefixRegex().Replace(lines[i + 1], "").Trim()
                : line;

            foreach (var segment in SplitEducationSegments(line).Concat(SplitEducationSegments(joined)))
            {
                if (MentionsSchool(segment))
                {
                    var (matched, score) = MatchUniversityWords(segment);
                    if (matched is not null && score > universityScore)
                    {
                        university = matched;
                        universityScore = score;
                    }
                }
                if (dept is null)
                {
                    var d = MatchDepartmentWords(segment);
                    if (d is not null) dept = d;
                }
            }
        }

        // İngilizce bölüm adı ("Computer Engineering", "B.Sc. in Physics"): yalnızca okul ya da derece geçen satırlarda aranır,
        // "Work History" gibi başlıklar Tarih bölümü sayılmasın diye.
        if (dept is null)
        {
            for (var i = 0; i < lines.Length && dept is null; i++)
            {
                var context = lines[i] + (i + 1 < lines.Length ? " " + lines[i + 1] : "");
                if (!MentionsSchoolOrDegree(context)) continue;
                dept = Catalog.MatchDepartmentEnglish(lines[i]);
                if (dept is null && i + 1 < lines.Length && MentionsSchoolOrDegree(lines[i]))
                    dept = Catalog.MatchDepartmentEnglish(lines[i + 1]);
            }
        }

        return (university, dept);
    }

    private static bool MentionsSchoolOrDegree(string text)
    {
        var words = (" " + Catalog.FoldPlain(text) + " ");
        foreach (var w in DegreeWords)
            if (words.Contains(" " + w + " ", StringComparison.Ordinal)) return true;
        return false;
    }

    private static readonly string[] DegreeWords =
    [
        "university", "universite", "universitesi", "college", "faculty", "department", "bachelor", "bachelors", "master", "masters",
        "b sc", "bsc", "b s", "b eng", "beng", "b a", "m sc", "msc", "m s", "m eng", "meng", "ph d", "phd", "doctorate", "doctoral",
        "degree", "major", "undergraduate", "graduate", "lisans", "bolumu", "fakultesi",
    ];

    /// <summary>Listedeki okulun ayırt edici sözcükleri parçada ayrı sözcük olarak durmalı. En uzun karşılık kalır.</summary>
    private static (string? Name, int Score) MatchUniversityWords(string segment)
    {
        var words = Words(segment);
        string? best = null;
        var bestScore = 0;
        foreach (var uni in Catalog.Universities)
        {
            var core = CoreWords(uni);
            if (core.Count == 0 || !core.All(words.Contains)) continue;
            var score = core.Sum(w => w.Length) + core.Count;
            if (score > bestScore)
            {
                best = uni;
                bestScore = score;
            }
        }
        return (best, bestScore);
    }

    /// <summary>Bölüm adının bütün sözcükleri parçada durmalı. "Bilgisayar" tek başına bölüm olmaz.</summary>
    private static Department? MatchDepartmentWords(string segment)
    {
        var words = Words(segment);
        Department? best = null;
        var bestScore = 0;
        foreach (var department in Catalog.Departments)
        {
            var core = CoreWords(department.Name);
            if (core.Count == 0 || !core.All(words.Contains)) continue;
            var score = core.Sum(w => w.Length);
            if (score > bestScore)
            {
                best = department;
                bestScore = score;
            }
        }
        return best;
    }

    private static bool MentionsSchool(string segment)
    {
        var folded = FoldAscii(segment);
        return folded.Contains("universite", StringComparison.Ordinal)
            || folded.Contains("university", StringComparison.Ordinal);
    }

    private static HashSet<string> Words(string raw)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        var folded = FoldAscii(raw);
        // İngilizce üniversite adlarındaki genel sözcükler Türkçeye çevrilir: "Technical" → "teknik".
        foreach (var word in WordSplitRegex().Split(folded))
            if (word.Length > 0) set.Add(Catalog.UniversityWord(word));
        return set;
    }

    private static List<string> CoreWords(string name)
    {
        var drop = new HashSet<string>(StringComparer.Ordinal)
        {
            "universitesi", "universite", "university", "univ", "bolumu", "fakultesi", "fakultesi",
        };
        return Words(name).Where(w => w.Length >= 3 && !drop.Contains(w)).ToList();
    }

    private static IEnumerable<string> SplitEducationSegments(string line)
    {
        var chunks = line.Split(['-', '–', '—', '|', ',', '/', '\t', '(', ')'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var chunk in chunks)
        {
            if (chunk.Length < 2) continue;
            yield return chunk;

            // "Gedik Üniversitesi Bilgisayar Mühendisliği" gibi ayraçsız satırları üniversite kelimesinden böl.
            var m = UniversityEndRegex().Match(chunk);
            if (m.Success)
            {
                var left = chunk[..(m.Index + m.Length)].Trim();
                var right = chunk[(m.Index + m.Length)..].Trim();
                if (left.Length >= 4) yield return left;
                if (right.Length >= 3) yield return right;
            }
        }
    }

    private static IReadOnlyList<string> ExtractSkills(string text)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Create(Catalog.Tr, true));

        void Add(string skill)
        {
            if (found.Count >= 20) return;
            if (seen.Add(skill)) found.Add(skill);
        }

        foreach (var skill in AllCatalogSkills.Value)
        {
            if (ContainsSkillToken(text, skill))
                Add(skill);
            if (found.Count >= 20) return found;
        }

        foreach (var (alias, skill) in SkillAliases)
        {
            if (ContainsSkillToken(text, alias))
                Add(skill);
            if (found.Count >= 20) return found;
        }

        foreach (var item in SkillSectionItems(text))
        {
            var known = AllCatalogSkills.Value.Any(k => ContainsSkillToken(item, k))
                || SkillAliases.Any(a => ContainsSkillToken(item, a.Alias));
            if (!known) Add(item);
            if (found.Count >= 20) return found;
        }

        return found;
    }

    /// <summary>İki sütunlu CV'de ad soyad beceri bölümüne karışabilir ("BERKAY", "GÜNEY"): addaki sözcükler beceri sayılmaz.</summary>
    private static IReadOnlyList<string> WithoutName(IReadOnlyList<string> skills, string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return skills;
        var nameWords = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Catalog.FoldPlain).ToHashSet();
        return skills.Where(sk => !Catalog.FoldPlain(sk).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(nameWords.Contains)).ToList();
    }

    private static bool ContainsSkillToken(string text, string skill)
    {
        if (skill is "C" or "R")
        {
            // Tek harfli diller (C, R) yalnızca büyük harfle ve ayıraçlarla çevriliyse eşleşir.
            return FindBounded(text, skill, StringComparison.Ordinal);
        }
        if (skill == "Go")
        {
            return FindBounded(text, "Go", StringComparison.Ordinal);
        }
        return FindBounded(text, skill, StringComparison.OrdinalIgnoreCase)
            || FindBounded(FoldAscii(text), FoldAscii(skill), StringComparison.Ordinal);
    }

    private static bool FindBounded(string haystack, string needle, StringComparison comparison)
    {
        if (needle.Length == 0 || haystack.Length < needle.Length) return false;
        var idx = 0;
        while ((idx = haystack.IndexOf(needle, idx, comparison)) >= 0)
        {
            var beforeOk = idx == 0 || !char.IsLetterOrDigit(haystack[idx - 1]);
            var end = idx + needle.Length;
            var afterOk = end >= haystack.Length || (!char.IsLetterOrDigit(haystack[end]) && haystack[end] is not ('+' or '#'));
            if (beforeOk && afterOk)
                return true;
            idx += Math.Max(1, needle.Length);
        }
        return false;
    }

    private static string? ExtractCity(string[] lines)
    {
        // Önce adres/konum ipucu taşıyan satırlara bakılır; üniversite adındaki şehirler karışmaz.
        foreach (var line in lines)
        {
            var folded = FoldAscii(line);
            if (!IsLocationHintLine(folded)) continue;
            var match = FindCityInLine(line, folded, strictCaseForShort: false);
            if (match is not null) return match;
        }

        // Açık konum satırı yoksa yalnızca üst bölümdeki kısa satırlarda şehir ara (üniversite satırı hariç).
        foreach (var line in lines.Take(15))
        {
            var folded = FoldAscii(line);
            if (folded.Contains("universite", StringComparison.Ordinal) || folded.Contains("university", StringComparison.Ordinal))
                continue;
            var match = FindCityInLine(line, folded, strictCaseForShort: true);
            if (match is not null) return match;
        }
        return null;
    }

    private static bool IsLocationHintLine(string folded) =>
        folded.Contains("adres", StringComparison.Ordinal)
        || folded.Contains("sehir", StringComparison.Ordinal)
        || folded.Contains("konum", StringComparison.Ordinal)
        || folded.Contains("location", StringComparison.Ordinal)
        || folded.Contains("turkiye", StringComparison.Ordinal)
        || folded.Contains("turkey", StringComparison.Ordinal)
        || folded.Contains(" / ", StringComparison.Ordinal);

    private static string? FindCityInLine(string rawLine, string foldedLine, bool strictCaseForShort)
    {
        foreach (var (city, foldedCity) in FoldedCities.Value)
        {
            if (strictCaseForShort && foldedCity.Length <= 4)
            {
                if (FindBounded(rawLine, city, StringComparison.Ordinal))
                    return city;
                continue;
            }
            if (FindBounded(foldedLine, foldedCity, StringComparison.Ordinal))
                return city;
        }
        return null;
    }

    private static (Stage? Stage, StudyStatus? Status) ExtractStageAndStatus(string text)
    {
        var folded = FoldAscii(text);
        Stage? stage = null;
        // "B.Sc.", "M.Sc.", "Ph.D." gibi yazımlar noktasız biçime getirilerek de aranır.
        var plain = " " + Catalog.FoldPlain(text) + " ";
        bool Plain(params string[] ws) => ws.Any(w => plain.Contains(" " + w + " ", StringComparison.Ordinal));
        if (FindBounded(folded, "doktora", StringComparison.Ordinal) || FindBounded(folded, "phd", StringComparison.Ordinal) || Plain("ph d", "doctorate", "doctoral"))
            stage = Data.Stage.PhD;
        else if (FindBounded(folded, "yuksek lisans", StringComparison.Ordinal) || FindBounded(folded, "master", StringComparison.Ordinal) || FindBounded(folded, "msc", StringComparison.Ordinal)
            || Plain("m sc", "masters", "m eng", "meng", "mba", "m a"))
            stage = Data.Stage.Masters;
        else if (FindBounded(folded, "on lisans", StringComparison.Ordinal) || FindBounded(folded, "onlisans", StringComparison.Ordinal) || FindBounded(folded, "associate", StringComparison.Ordinal))
            stage = Data.Stage.Associate;
        else if (FindBounded(folded, "lisans", StringComparison.Ordinal) || FindBounded(folded, "bachelor", StringComparison.Ordinal) || FindBounded(folded, "bsc", StringComparison.Ordinal)
            || Plain("b sc", "bachelors", "b eng", "beng", "b a", "b s", "undergraduate"))
            stage = Data.Stage.Undergraduate;

        // "Lise mezunu" süren üniversite eğitimini mezun yapmaz; o satırlar mezuniyet aramasından çıkarılır.
        var withoutHighSchool = string.Join('\n', folded.Split('\n').Where(line => !line.Contains("lise", StringComparison.Ordinal)));
        var stillStudying = FindBounded(folded, "devam ediyor", StringComparison.Ordinal)
            || FindBounded(folded, "ogrencisiyim", StringComparison.Ordinal);
        StudyStatus? status = null;
        if (!stillStudying && (FindBounded(withoutHighSchool, "mezun", StringComparison.Ordinal)
            || FindBounded(withoutHighSchool, "mezunu", StringComparison.Ordinal)
            || FindBounded(withoutHighSchool, "mezunuyum", StringComparison.Ordinal)
            || FindBounded(withoutHighSchool, "graduated", StringComparison.Ordinal)))
            status = StudyStatus.Graduate;
        else if (FindBounded(folded, "ogrenci", StringComparison.Ordinal)
            || FindBounded(folded, "ogrencisi", StringComparison.Ordinal)
            || FindBounded(folded, "ogrencisiyim", StringComparison.Ordinal)
            || FindBounded(folded, "student", StringComparison.Ordinal)
            || FindBounded(folded, "devam ediyor", StringComparison.Ordinal)
            || FindBounded(folded, "expected", StringComparison.Ordinal))
            status = StudyStatus.Student;

        return (stage, status);
    }

    private static string ExtractFullName(string[] lines, string university, string? department)
    {
        foreach (var raw in lines.Take(40))
        {
            var line = raw.Trim();
            if (line.Length is < 5 or > 60) continue;
            if (line.Contains('@') || line.Contains("://", StringComparison.Ordinal) || line.Contains("www.", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.Any(char.IsDigit)) continue;
            if (!string.IsNullOrEmpty(university) && line.Contains(university, StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrEmpty(department) && line.Contains(department, StringComparison.OrdinalIgnoreCase)) continue;

            var folded = FoldAscii(line);
            if (IsNonNameHeader(folded)) continue;

            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length is < 2 or > 3) continue;
            if (words.Any(w => IsSkillOrLabel(w))) continue;
            if (words.All(IsNameToken))
                return FullNameCase(string.Join(' ', words), string.Join('\n', lines));
        }

        for (var i = 0; i < lines.Length - 1 && i < 50; i++)
        {
            var first = lines[i].Trim();
            var second = lines[i + 1].Trim();
            if (IsNameToken(first) && IsNameToken(second)
                && !IsNonNameHeader(FoldAscii(first)) && !IsNonNameHeader(FoldAscii(second)))
                return FullNameCase(first + " " + second, string.Join('\n', lines));
        }
        return "";
    }

    /// <summary>
    /// Bütünüyle büyük harfle yazılmış ad soyad ("BERKAY GÜNEY") Türkçe kurala göre "Berkay Güney" olur.
    /// İçinde küçük harf olan ad (McDonald, de la Cruz) olduğu gibi kalır.
    /// </summary>
    /// <summary>
    /// Büyük harfle yazılmış ad küçültülür: "BERKAY GÜNEY" → "Berkay Güney", "EMILY CARTER" → "Emily Carter", "Zeynep ARSLAN" → "Zeynep Arslan".
    /// Türkçe kural (I → ı) adda Türkçe harf varsa ya da belge Türkçeyse uygulanır; yoksa "Emıly" olurdu.
    /// </summary>
    internal static string FullNameCase(string name, string? document = null)
    {
        // Yalnızca tamamı büyük olan kelimeler küçültülür: "Zeynep ARSLAN" → "Zeynep Arslan"; "McLean" olduğu gibi kalır.
        if (string.IsNullOrWhiteSpace(name)) return name;
        var culture = IsTurkish(name, minShare: 0) || IsTurkish(document, minShare: 0.004) ? Catalog.Tr : System.Globalization.CultureInfo.InvariantCulture;
        return string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => string.Join('-', w.Split('-').Select(p => NameCase(p, culture)))));
    }

    private static bool IsTurkish(string? text, double minShare)
    {
        if (string.IsNullOrEmpty(text)) return false;
        int letters = 0, turkish = 0;
        foreach (var ch in text)
        {
            if (!char.IsLetter(ch)) continue;
            letters++;
            if ("çğıöşüÇĞİÖŞÜ".IndexOf(ch) >= 0) turkish++;
        }
        return turkish > 0 && turkish >= letters * minShare;
    }

    private static string NameCase(string word, System.Globalization.CultureInfo culture) =>
        word.Length > 1 && word.All(ch => !char.IsLetter(ch) || char.IsUpper(ch))
            ? word[..1] + word[1..].ToLower(culture)
            : word;

    private static bool IsNameToken(string word) =>
        word.Length >= 2
        && !word.Any(char.IsDigit)
        && word.All(char.IsLetter)
        && char.IsUpper(word[0])
        && !IsSkillOrLabel(word);

    private static bool IsSkillOrLabel(string word)
    {
        var folded = FoldAscii(word);
        if (folded.Length < 2) return true;
        if (NotAName.Contains(folded)) return true;
        return SkillWords.Value.Contains(folded);
    }

    private static readonly HashSet<string> NotAName = new(StringComparer.Ordinal)
    {
        "engine", "core", "frontend", "backend", "fullstack", "gelistirme", "gelistirici",
        "tasarim", "modelleme", "animasyon", "isiklandirma", "oyun", "proje", "deneyim",
        "staj", "beceri", "beceriler", "diller", "unreal", "unity", "blender", "flutter",
        "react", "python", "github", "linkedin", "dotnet", "mobile", "web", "sql",
        "modelleme", "isik", "dil", "dili", "muhendislik", "muhendisligi", "fakultesi", "fakulte",
        "muhendisi", "muhendis", "engineer", "developer", "ogrencisi", "student", "bilgisayar", "computer",
        "projeler", "sertifikalar", "hakkimda", "egitim", "iletisim", "referanslar", "ozet", "profil",
        "projects", "certificates", "summary", "profile", "languages",
    };

    private static readonly Lazy<HashSet<string>> SkillWords = new(() =>
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var skill in AllCatalogSkills.Value)
            foreach (var word in Words(skill))
                if (word.Length >= 3) set.Add(word);
        foreach (var (alias, _) in SkillAliases)
            foreach (var word in Words(alias))
                if (word.Length >= 3) set.Add(word);
        return set;
    });

    private static bool IsNonNameHeader(string folded) =>
        folded is "ozgecmis" or "cv" or "curriculum vitae" or "resume" or "egitim" or "education"
            or "deneyim" or "experience" or "beceriler" or "skills" or "iletisim" or "contact"
            or "hakkinda" or "about" or "projeler" or "projects" or "adres" or "address"
        || folded.Contains("universite", StringComparison.Ordinal)
        || folded.Contains("university", StringComparison.Ordinal)
        || folded.Contains("muhendislig", StringComparison.Ordinal)
        || folded.Contains("engineering", StringComparison.Ordinal);

    private static string FoldAscii(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw.ToLower(Catalog.Tr))
        {
            sb.Append(ch switch
            {
                'ç' => 'c',
                'ğ' => 'g',
                'ı' => 'i',
                'ö' => 'o',
                'ş' => 's',
                'ü' => 'u',
                _ => ch,
            });
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"^(?:eğitim|egitim|education|okul|üniversite|universite|bölüm|bolum)\s*:\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LabelPrefixRegex();

    [GeneratedRegex(@"\b(?:üniversitesi|universitesi|university)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UniversityEndRegex();

    [GeneratedRegex(@"[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex WordSplitRegex();
}
