using System.Globalization;
using System.Text.Json;

namespace Asisteer.Data;

/// <summary>Seçim listeleri: bölümler ve iller. Örnek kullanıcı ya da ilan içermez.</summary>
public static partial class Catalog
{
    private static readonly string[] DepartmentNames =
    [
        "Mimarlık", "İç Mimarlık", "Şehir ve Bölge Planlama", "Peyzaj Mimarlığı", "Endüstriyel Tasarım", "Grafik Tasarım",
        "Bilgisayar Mühendisliği", "Yazılım Mühendisliği", "Elektrik-Elektronik Mühendisliği", "Makine Mühendisliği",
        "İnşaat Mühendisliği", "Endüstri Mühendisliği", "Kimya Mühendisliği", "Çevre Mühendisliği", "Gıda Mühendisliği",
        "Biyomedikal Mühendisliği", "Malzeme Bilimi ve Mühendisliği", "Jeoloji Mühendisliği", "Harita Mühendisliği",
        "Havacılık ve Uzay Mühendisliği", "Mekatronik Mühendisliği", "Yapay Zeka ve Veri Mühendisliği", "Bilişim Sistemleri Mühendisliği",
        "Matematik", "İstatistik", "Fizik", "Kimya", "Biyoloji", "Moleküler Biyoloji ve Genetik", "Astronomi", "Aktüerya Bilimleri",
        "Tıp", "Diş Hekimliği", "Eczacılık", "Hemşirelik", "Fizyoterapi ve Rehabilitasyon", "Beslenme ve Diyetetik", "Veteriner Hekimlik",
        "Sağlık Yönetimi", "Halk Sağlığı",
        "Psikoloji", "Sosyoloji", "Antropoloji", "Felsefe", "Tarih", "Arkeoloji", "Coğrafya", "Siyaset Bilimi ve Kamu Yönetimi",
        "Uluslararası İlişkiler", "Sosyal Hizmet", "Psikolojik Danışmanlık ve Rehberlik",
        "İşletme", "İktisat", "Maliye", "Ekonometri", "Uluslararası Ticaret ve Lojistik", "Bankacılık ve Finans", "Yönetim Bilişim Sistemleri",
        "Hukuk", "İletişim", "Gazetecilik", "Halkla İlişkiler ve Reklamcılık", "Radyo, Televizyon ve Sinema", "Yeni Medya",
        "Türk Dili ve Edebiyatı", "İngiliz Dili ve Edebiyatı", "Mütercim Tercümanlık", "Dilbilim",
        "Sınıf Öğretmenliği", "Matematik Öğretmenliği", "Fen Bilgisi Öğretmenliği", "Okul Öncesi Öğretmenliği", "Eğitim Bilimleri",
        "Tarım Bilimleri", "Orman Mühendisliği", "Su Ürünleri", "Ziraat Mühendisliği",
        "Müzik", "Güzel Sanatlar", "Spor Bilimleri", "Turizm İşletmeciliği",
        // Beceri ağı genişletmesi (17.12): yeni bölümler yalnızca sona eklenir, kimlikler sıradan gelir.
        "Elektrik Mühendisliği",
        "Elektronik ve Haberleşme Mühendisliği",
        "Kontrol ve Otomasyon Mühendisliği",
        "Enerji Sistemleri Mühendisliği",
        "Metalurji ve Malzeme Mühendisliği",
        "Maden Mühendisliği",
        "Petrol ve Doğal Gaz Mühendisliği",
        "Jeofizik Mühendisliği",
        "Fizik Mühendisliği",
        "Biyomühendislik",
        "Tekstil Mühendisliği",
        "Otomotiv Mühendisliği",
        "Gemi İnşaatı ve Gemi Makineleri Mühendisliği",
        "İmalat Mühendisliği",
        "Biyosistem Mühendisliği",
        "Bilgisayar ve Öğretim Teknolojileri Eğitimi",
        "İngilizce Öğretmenliği",
        "Türkçe Öğretmenliği",
        "Sosyal Bilgiler Öğretmenliği",
        "Özel Eğitim Öğretmenliği",
        "Ebelik",
        "Gastronomi ve Mutfak Sanatları",
        "Sanat Tarihi",
        "Çalışma Ekonomisi ve Endüstri İlişkileri",
    ];

    public static IReadOnlyList<Department> Departments { get; } =
        DepartmentNames.Select((n, i) => new Department { Id = i + 1, Name = n }).ToList();

    /// <summary>Türkçe alfabe sırasıyla bölümler (seçim listeleri için).</summary>
    public static IReadOnlyList<Department> DepartmentsSorted { get; } =
        Departments.OrderBy(d => d.Name, StringComparer.Create(new CultureInfo("tr-TR"), false)).ToList();

    public static string DepartmentsJson { get; } = JsonSerializer.Serialize(DepartmentsSorted.Select(d => d.Name));

    /// <summary>Akademik unvanlar, kıdem sırasıyla.</summary>
    public static IReadOnlyList<string> AcademicTitles { get; } =
    [
        "Prof. Dr.", "Prof.", "Doç. Dr.", "Doç.", "Dr. Öğr. Üyesi", "Dr. Öğr. Gör.", "Öğr. Gör. Dr.", "Öğr. Gör.",
        "Arş. Gör. Dr.", "Arş. Gör.", "Dr.", "Uzm. Dr.", "Uzm.", "Okutman",
        "Doktora öğrencisi", "Postdoktora araştırmacısı", "Araştırmacı",
    ];

    public static string AcademicTitlesJson { get; } = JsonSerializer.Serialize(AcademicTitles);

    public static IReadOnlyList<string> Cities { get; } =
    [
        "Adana", "Adıyaman", "Afyonkarahisar", "Ağrı", "Aksaray", "Amasya", "Ankara", "Antalya", "Ardahan", "Artvin", "Aydın",
        "Balıkesir", "Bartın", "Batman", "Bayburt", "Bilecik", "Bingöl", "Bitlis", "Bolu", "Burdur", "Bursa", "Çanakkale",
        "Çankırı", "Çorum", "Denizli", "Diyarbakır", "Düzce", "Edirne", "Elazığ", "Erzincan", "Erzurum", "Eskişehir",
        "Gaziantep", "Giresun", "Gümüşhane", "Hakkari", "Hatay", "Iğdır", "Isparta", "İstanbul", "İzmir", "Kahramanmaraş",
        "Karabük", "Karaman", "Kars", "Kastamonu", "Kayseri", "Kırıkkale", "Kırklareli", "Kırşehir", "Kilis", "Kocaeli",
        "Konya", "Kütahya", "Malatya", "Manisa", "Mardin", "Mersin", "Muğla", "Muş", "Nevşehir", "Niğde", "Ordu", "Osmaniye",
        "Rize", "Sakarya", "Samsun", "Siirt", "Sinop", "Sivas", "Şanlıurfa", "Şırnak", "Tekirdağ", "Tokat", "Trabzon",
        "Tunceli", "Uşak", "Van", "Yalova", "Yozgat", "Zonguldak",
    ];

    public static readonly CultureInfo Tr = new("tr-TR");

    public static bool IsCity(string? value) => value is not null && Cities.Contains(value);

    /// <summary>CV'deki adı listedeki kayıtla eşler. Tek karşılık yoksa null.</summary>
    public static string? MatchUniversity(string raw) => Match(raw, Universities, UniversityAliases, englishWords: true);

    public static Department? MatchDepartment(string raw)
    {
        var name = Match(raw, Departments.Select(d => d.Name).ToList(), DepartmentAliases);
        return name is null ? MatchDepartmentEnglish(raw) : Departments.First(d => d.Name == name);
    }

    private static readonly (string Alias, string Phrase)[] UniversityAliases =
    [
        ("odtu", "orta dogu teknik"),
        ("metu", "orta dogu teknik"),
        ("itu", "istanbul teknik"),
        ("ytu", "yildiz teknik"),
        ("ktu", "karadeniz teknik"),
        ("gtu", "gebze teknik"),
        ("deu", "dokuz eylul"),
    ];

    private static readonly (string Alias, string Phrase)[] DepartmentAliases =
    [
        ("ybs", "yonetim bilisim sistemleri"),
        ("mis", "yonetim bilisim sistemleri"),
        ("mbg", "molekuler biyoloji ve genetik"),
        ("computer engineering", "bilgisayar muhendisligi"),
        ("computer science", "bilgisayar muhendisligi"),
        ("software engineering", "yazilim muhendisligi"),
        ("electrical and electronics engineering", "elektrik elektronik muhendisligi"),
        ("electrical electronics engineering", "elektrik elektronik muhendisligi"),
        ("industrial engineering", "endustri muhendisligi"),
        ("mechanical engineering", "makine muhendisligi"),
        ("civil engineering", "insaat muhendisligi"),
        ("management information systems", "yonetim bilisim sistemleri"),
        ("artificial intelligence", "yapay zeka ve veri muhendisligi"),
        ("psychology", "psikoloji"),
        ("economics", "iktisat"),
        ("business administration", "isletme"),
        ("electrical engineering", "elektrik muhendisligi"),
        ("electronics and communication engineering", "elektronik ve haberlesme muhendisligi"),
        ("control and automation engineering", "kontrol ve otomasyon muhendisligi"),
        ("energy systems engineering", "enerji sistemleri muhendisligi"),
        ("metallurgical and materials engineering", "metalurji ve malzeme muhendisligi"),
        ("mining engineering", "maden muhendisligi"),
        ("petroleum and natural gas engineering", "petrol ve dogal gaz muhendisligi"),
        ("geophysical engineering", "jeofizik muhendisligi"),
        ("engineering physics", "fizik muhendisligi"),
        ("bioengineering", "biyomuhendislik"),
        ("textile engineering", "tekstil muhendisligi"),
        ("automotive engineering", "otomotiv muhendisligi"),
        ("naval architecture and marine engineering", "gemi insaati ve gemi makineleri muhendisligi"),
        ("manufacturing engineering", "imalat muhendisligi"),
        ("biosystems engineering", "biyosistem muhendisligi"),
    ];

    private static string? Match(string raw, IReadOnlyList<string> catalog, (string Alias, string Phrase)[] aliases, bool englishWords = false)
    {
        var folded = englishWords ? string.Join(' ', Fold(raw).Split(' ').Select(UniversityWord)) : Fold(raw);
        var core = Core(folded);
        if (core.Length < 2 && folded.Length < 2) return null;

        var alias = aliases.FirstOrDefault(a => a.Alias == folded || a.Alias == core).Phrase;
        if (alias is not null)
        {
            var hits = catalog.Where(c => Core(Fold(c)).Contains(alias, StringComparison.Ordinal)).ToList();
            if (hits.Count == 1) return hits[0];
        }

        var exact = catalog.FirstOrDefault(c =>
        {
            var f = Fold(c);
            return f == folded || Core(f) == core;
        });
        if (exact is not null) return exact;
        if (core.Length < 6) return null;

        var contains = catalog.Where(c =>
        {
            var item = Core(Fold(c));
            return item.Contains(core, StringComparison.Ordinal) || core.Contains(item, StringComparison.Ordinal);
        }).ToList();
        return contains.Count == 1 ? contains[0] : null;
    }

    private static string Fold(string raw)
    {
        var s = raw.ToLower(Tr).Replace("müh.", "mühendisliği").Replace("muh.", "mühendisliği");
        var sb = new System.Text.StringBuilder();
        foreach (var ch in s)
        {
            var c = ch switch
            {
                'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u',
                _ => ch,
            };
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else sb.Append(' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string Core(string folded)
    {
        string[] drop =
        [
            "universitesi", "universite", "univ", "university",
            "bolumu", "department", "dept", "fakultesi", "faculty",
            "yuksekokulu", "meslek", "institute", "enstitusu",
        ];
        return string.Join(' ', folded.Split(' ').Where(w => !drop.Contains(w)));
    }
}
