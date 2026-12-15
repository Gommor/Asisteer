namespace Asisteer.Data;

/// <summary>
/// İngilizce yazılmış CV, özgeçmiş ve proje belgeleri için bölüm adları ve üniversite adlarındaki genel sözcüklerin
/// Türkçe karşılıkları. "Istanbul Technical University" → İstanbul Teknik Üniversitesi, "Computer Engineering" →
/// Bilgisayar Mühendisliği.
/// </summary>
public static partial class Catalog
{
    /// <summary>Bölümün Türkçe adı → İngilizce adları (küçük harf, aksansız).</summary>
    public static IReadOnlyDictionary<string, string[]> DepartmentEnglishNames { get; } = new Dictionary<string, string[]>
    {
        ["Mimarlık"] = ["architecture"],
        ["İç Mimarlık"] = ["interior architecture", "interior design", "interior architecture and environmental design"],
        ["Şehir ve Bölge Planlama"] = ["urban and regional planning", "city and regional planning", "urban planning"],
        ["Peyzaj Mimarlığı"] = ["landscape architecture"],
        ["Endüstriyel Tasarım"] = ["industrial design", "industrial product design"],
        ["Grafik Tasarım"] = ["graphic design", "graphic arts", "visual communication design"],
        ["Bilgisayar Mühendisliği"] = ["computer engineering", "computer science", "computer sciences", "computer science and engineering"],
        ["Yazılım Mühendisliği"] = ["software engineering"],
        ["Elektrik-Elektronik Mühendisliği"] = ["electrical and electronics engineering", "electrical and electronic engineering", "electrical electronics engineering", "electrical engineering", "electronics engineering", "electronics and communication engineering"],
        ["Makine Mühendisliği"] = ["mechanical engineering"],
        ["İnşaat Mühendisliği"] = ["civil engineering"],
        ["Endüstri Mühendisliği"] = ["industrial engineering", "industrial and systems engineering"],
        ["Kimya Mühendisliği"] = ["chemical engineering"],
        ["Çevre Mühendisliği"] = ["environmental engineering"],
        ["Gıda Mühendisliği"] = ["food engineering"],
        ["Biyomedikal Mühendisliği"] = ["biomedical engineering"],
        ["Malzeme Bilimi ve Mühendisliği"] = ["materials science and engineering", "materials engineering", "metallurgical and materials engineering"],
        ["Jeoloji Mühendisliği"] = ["geological engineering", "geology engineering"],
        ["Harita Mühendisliği"] = ["geomatics engineering", "surveying engineering"],
        ["Havacılık ve Uzay Mühendisliği"] = ["aerospace engineering", "aeronautical engineering", "aeronautics and astronautics", "aeronautical and astronautical engineering"],
        ["Mekatronik Mühendisliği"] = ["mechatronics engineering", "mechatronics"],
        ["Yapay Zeka ve Veri Mühendisliği"] = ["artificial intelligence and data engineering", "artificial intelligence engineering", "artificial intelligence", "data science and engineering", "data engineering", "data science"],
        ["Bilişim Sistemleri Mühendisliği"] = ["information systems engineering"],
        ["Matematik"] = ["mathematics", "mathematics and computer science"],
        ["İstatistik"] = ["statistics"],
        ["Fizik"] = ["physics"],
        ["Kimya"] = ["chemistry"],
        ["Biyoloji"] = ["biology"],
        ["Moleküler Biyoloji ve Genetik"] = ["molecular biology and genetics", "molecular biology"],
        ["Astronomi"] = ["astronomy", "astronomy and space sciences", "astronomy and space science"],
        ["Aktüerya Bilimleri"] = ["actuarial science", "actuarial sciences"],
        ["Tıp"] = ["medicine", "faculty of medicine"],
        ["Diş Hekimliği"] = ["dentistry", "dental medicine"],
        ["Eczacılık"] = ["pharmacy"],
        ["Hemşirelik"] = ["nursing"],
        ["Fizyoterapi ve Rehabilitasyon"] = ["physiotherapy and rehabilitation", "physical therapy and rehabilitation", "physiotherapy", "physical therapy"],
        ["Beslenme ve Diyetetik"] = ["nutrition and dietetics"],
        ["Veteriner Hekimlik"] = ["veterinary medicine"],
        ["Sağlık Yönetimi"] = ["health management", "healthcare management"],
        ["Halk Sağlığı"] = ["public health"],
        ["Psikoloji"] = ["psychology"],
        ["Sosyoloji"] = ["sociology"],
        ["Antropoloji"] = ["anthropology"],
        ["Felsefe"] = ["philosophy"],
        ["Tarih"] = ["history"],
        ["Arkeoloji"] = ["archaeology", "archeology"],
        ["Coğrafya"] = ["geography"],
        ["Siyaset Bilimi ve Kamu Yönetimi"] = ["political science and public administration", "political science", "public administration"],
        ["Uluslararası İlişkiler"] = ["international relations"],
        ["Sosyal Hizmet"] = ["social work"],
        ["Psikolojik Danışmanlık ve Rehberlik"] = ["guidance and psychological counseling", "psychological counseling and guidance", "guidance and counseling"],
        ["İşletme"] = ["business administration"],
        ["İktisat"] = ["economics"],
        ["Maliye"] = ["public finance"],
        ["Ekonometri"] = ["econometrics"],
        ["Uluslararası Ticaret ve Lojistik"] = ["international trade and logistics", "international trade and logistics management", "international trade"],
        ["Bankacılık ve Finans"] = ["banking and finance"],
        ["Yönetim Bilişim Sistemleri"] = ["management information systems"],
        ["Hukuk"] = ["law", "faculty of law"],
        ["İletişim"] = ["communication sciences", "communication studies", "communication and design"],
        ["Gazetecilik"] = ["journalism"],
        ["Halkla İlişkiler ve Reklamcılık"] = ["public relations and advertising", "public relations"],
        ["Radyo, Televizyon ve Sinema"] = ["radio television and cinema", "radio tv and cinema", "radio television and film"],
        ["Yeni Medya"] = ["new media", "new media and communication"],
        ["Türk Dili ve Edebiyatı"] = ["turkish language and literature"],
        ["İngiliz Dili ve Edebiyatı"] = ["english language and literature"],
        ["Mütercim Tercümanlık"] = ["translation and interpreting", "translation and interpretation", "translation studies"],
        ["Dilbilim"] = ["linguistics"],
        ["Sınıf Öğretmenliği"] = ["primary school teaching", "primary school education", "elementary education", "classroom teaching"],
        ["Matematik Öğretmenliği"] = ["mathematics education", "mathematics teaching", "elementary mathematics education"],
        ["Fen Bilgisi Öğretmenliği"] = ["science education", "science teaching"],
        ["Okul Öncesi Öğretmenliği"] = ["preschool education", "early childhood education", "preschool teaching"],
        ["Eğitim Bilimleri"] = ["educational sciences"],
        ["Tarım Bilimleri"] = ["agricultural sciences"],
        ["Orman Mühendisliği"] = ["forest engineering", "forestry engineering", "forestry"],
        ["Su Ürünleri"] = ["fisheries", "aquaculture", "fisheries and aquaculture"],
        ["Ziraat Mühendisliği"] = ["agricultural engineering"],
        ["Müzik"] = ["music"],
        ["Güzel Sanatlar"] = ["fine arts"],
        ["Spor Bilimleri"] = ["sport sciences", "sports sciences", "sport science", "sports science"],
        ["Turizm İşletmeciliği"] = ["tourism management", "tourism and hotel management"],
    };

    /// <summary>Üniversite adlarındaki genel İngilizce sözcüklerin Türkçe karşılığı (küçük harf, aksansız).</summary>
    private static readonly Dictionary<string, string> UniversityWords = new(StringComparer.Ordinal)
    {
        ["technical"] = "teknik",
        ["technology"] = "teknoloji",
        ["technological"] = "teknoloji",
        ["sciences"] = "bilimler",
        ["science"] = "bilim",
        ["fine"] = "guzel",
        ["arts"] = "sanatlar",
        ["health"] = "saglik",
        ["social"] = "sosyal",
        ["middle"] = "orta",
        ["east"] = "dogu",
        ["and"] = "ve",
        ["music"] = "muzik",
        ["aegean"] = "ege",
        ["international"] = "uluslararasi",
    };

    /// <summary>Küçük harf, aksansız tek sözcüğü üniversite adındaki Türkçe karşılığına çevirir; yoksa olduğu gibi döner.</summary>
    public static string UniversityWord(string foldedWord) =>
        UniversityWords.TryGetValue(foldedWord, out var tr) ? tr : foldedWord;

    /// <summary>
    /// İngilizce bölüm adı (ya da onu içeren metin) listedeki bölüme eşlenir. En uzun İngilizce ad kazanır.
    /// Tek sözcüklü ad ("physics", "architecture") ya metnin tamamıdır ya da "of/in" ile gelir ("B.Sc. in Physics",
    /// "Department of Physics"): "Software Architecture" Mimarlık sayılmaz.
    /// </summary>
    public static Department? MatchDepartmentEnglish(string raw)
    {
        var folded = FoldPlain(raw);
        var text = " " + folded + " ";
        var stripped = " " + string.Join(' ', folded.Split(' ').Where(w => !DegreeNoise.Contains(w))) + " ";
        Department? best = null;
        var bestLen = 0;
        foreach (var (tr, names) in DepartmentEnglishNames)
            foreach (var en in names)
            {
                if (en.Length <= bestLen) continue;
                var hit = en.Contains(' ')
                    ? text.Contains(" " + en + " ", StringComparison.Ordinal)
                    : stripped.Trim() == en || text.Contains(" of " + en + " ", StringComparison.Ordinal) || text.Contains(" in " + en + " ", StringComparison.Ordinal);
                if (hit)
                {
                    best = Departments.FirstOrDefault(d => d.Name == tr);
                    bestLen = en.Length;
                }
            }
        return best;
    }

    private static readonly HashSet<string> DegreeNoise = new(StringComparer.Ordinal)
    {
        "b", "sc", "bsc", "ba", "bs", "beng", "m", "msc", "ma", "ms", "meng", "ph", "d", "phd", "bachelor", "bachelors", "master",
        "masters", "of", "in", "degree", "department", "dept", "faculty", "major", "the",
    };

    /// <summary>Küçük harf, aksansız, harf ve rakam dışı karakterler boşluk; sözcük çevirisi yapılmaz.</summary>
    public static string FoldPlain(string raw)
    {
        var sb = new System.Text.StringBuilder(raw.Length);
        foreach (var original in raw)
        {
            // "İ".ToLowerInvariant() "i" + birleşik nokta verir; harf harf çevrilir.
            var ch = original is 'İ' or 'I' ? 'i' : char.ToLowerInvariant(original);
            var c = ch switch
            {
                'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u',
                _ => ch,
            };
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
