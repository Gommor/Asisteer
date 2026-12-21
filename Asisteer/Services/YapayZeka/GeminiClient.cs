using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Asisteer.Services;

public class GeminiOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gemini-3.8-flash";
    public bool Enabled => !string.IsNullOrWhiteSpace(ApiKey);
}

public enum GeminiFailure
{
    RateLimit,
    BadKey,
    Unavailable,

    /// <summary>Model yanıt verdi ama çıktı doğrulamadan geçmedi (şema, uydurma beceri, karar dili vb.).</summary>
    InvalidOutput,

    /// <summary>PDF'ten metin çıkmadı (taranmış ya da görsel PDF). Dosya modele gönderilmedi.</summary>
    UnreadablePdf,
}

public sealed class GeminiException(GeminiFailure failure) : Exception
{
    public GeminiFailure Failure { get; } = failure;
}

public sealed record CvSuggestion(string FullName, string University, string Department, IReadOnlyList<string> Skills, string Goal)
{
    /// <summary>CV metninden veya köprülerinden ayrılmış e-posta adresi. Modelden gelmez.</summary>
    public string ContactEmail { get; init; } = "";

    /// <summary>CV metninden ayrılmış GitHub adresi. Modelden gelmez.</summary>
    public string GithubUrl { get; init; } = "";

    /// <summary>CV metnindeki LinkedIn ve diğer adresler. Modelden gelmez.</summary>
    public IReadOnlyList<string> OtherLinks { get; init; } = [];

    /// <summary>Associate, Undergraduate, Masters, PhD. Boşsa forma yazılmaz.</summary>
    public string Stage { get; init; } = "";

    /// <summary>Student veya Graduate. Boşsa forma yazılmaz.</summary>
    public string Status { get; init; } = "";

    /// <summary>Eğitim kayıtları (birden çok okul olabilir).</summary>
    public IReadOnlyList<Asisteer.Data.EducationEntry> Education { get; init; } = [];

    /// <summary>Staj, iş ve görevler, zaman aralıklarıyla.</summary>
    public IReadOnlyList<Asisteer.Data.ExperienceEntry> Experience { get; init; } = [];

    /// <summary>Ders, kişisel ya da yarışma projeleri ve kullanılan beceriler.</summary>
    public IReadOnlyList<Asisteer.Data.ProjectEntry> Projects { get; init; } = [];

    /// <summary>Sertifika ve kurs belgeleri.</summary>
    public IReadOnlyList<Asisteer.Data.CertificationEntry> Certifications { get; init; } = [];

    /// <summary>Yabancı diller ve düzeyleri (A1–C2, Anadil).</summary>
    public IReadOnlyList<Asisteer.Data.LanguageEntry> Languages { get; init; } = [];
}

/// <summary>Akademisyenin özgeçmişinden profil önerisi. Bağlantılar modelden değil belgeden ayrılır.</summary>
public sealed record MentorCvSuggestion(
    string FullName, string Title, string Institution, string Department, string City,
    IReadOnlyList<string> Fields, string About)
{
    /// <summary>Belgedeki kişisel site, kurum sayfası, Scholar, ORCID gibi https adresleri. Modelden gelmez.</summary>
    public IReadOnlyList<string> Links { get; init; } = [];

    /// <summary>Eğitim kayıtları (birden çok üniversite olabilir).</summary>
    public IReadOnlyList<Asisteer.Data.EducationEntry> Education { get; init; } = [];

    /// <summary>Deneyim kayıtları: çalıştığı yerler ve zaman aralıkları.</summary>
    public IReadOnlyList<Asisteer.Data.ExperienceEntry> Experience { get; init; } = [];

    public bool HasAnyData =>
        FullName.Length >= 3 || Title.Length > 0 || Institution.Length >= 2 || Department.Length >= 2
        || City.Length > 0 || Fields.Count > 0 || About.Length >= 20 || Education.Count > 0 || Experience.Count > 0;
}

/// <summary>
/// İlan belgesinden sihirbaz alanlarına öneri. Boş metin, 0 ve boş liste "belgede yok" demektir;
/// bu alanlara dokunulmaz.
/// </summary>
public sealed record ListingSuggestion
{
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public IReadOnlyList<string> Skills { get; init; } = [];
    public Asisteer.Data.OutputType? OutputType { get; init; }
    public Asisteer.Data.WorkMode? WorkMode { get; init; }
    public string City { get; init; } = "";
    public int DurationWeeks { get; init; }
    public int HoursPerWeek { get; init; }
    public int Capacity { get; init; }

    /// <summary>"Stage:Status" anahtarları.</summary>
    public IReadOnlyList<string> Levels { get; init; } = [];
    public IReadOnlyList<int> DepartmentIds { get; init; } = [];
    public Asisteer.Data.Compensation? Compensation { get; init; }
    public string CompensationNote { get; init; } = "";

    /// <summary>Dolu gelen alan sayısı. Sıfırsa belgeden hiçbir şey çıkmamıştır.</summary>
    public int FilledCount =>
        (Title.Length > 0 ? 1 : 0) + (Description.Length > 0 ? 1 : 0) + (Skills.Count > 0 ? 1 : 0)
        + (OutputType is null ? 0 : 1) + (WorkMode is null ? 0 : 1) + (City.Length > 0 ? 1 : 0)
        + (DurationWeeks > 0 ? 1 : 0) + (HoursPerWeek > 0 ? 1 : 0) + (Capacity > 0 ? 1 : 0)
        + (Levels.Count > 0 ? 1 : 0) + (DepartmentIds.Count > 0 ? 1 : 0) + (Compensation is null ? 0 : 1);
}

/// <summary>
/// Modele giden öğrenci özeti. Üniversite, kurum ve ad bilerek yoktur: ilan uyumu için gerekmez.
/// <paramref name="Profile"/>: profildeki projeler, deneyimler, eğitim (tez), sertifikalar ve diller, düz metin.
/// </summary>
public sealed record StudentBrief(string Level, string Department, string Skills, string Goal, string Profile = "")
{
    public static StudentBrief From(Asisteer.Data.StudentProfile p) => new(
        Asisteer.Data.Labels.LevelLabel(p.Stage, p.Status),
        p.DepartmentLabel,
        string.Join(", ", p.Skills),
        p.Goal,
        ProfileText(p));

    /// <summary>Profilin yapılandırılmış bölümleri. Kurum ve okul adları yazılmaz.</summary>
    public static string ProfileText(Asisteer.Data.StudentProfile p)
    {
        var sb = new System.Text.StringBuilder();
        if (!string.IsNullOrWhiteSpace(p.Bio)) sb.AppendLine($"tanıtım: {p.Bio!.Trim()}");
        foreach (var x in p.Projects)
            sb.AppendLine($"proje: {x.Title}{(string.IsNullOrWhiteSpace(x.Summary) ? "" : ". " + x.Summary!.Trim())}{(x.Skills.Count > 0 ? " (kullanılan: " + string.Join(", ", x.Skills) + ")" : "")}");
        foreach (var x in p.Experience)
            sb.AppendLine($"deneyim: {x.Title}{(string.IsNullOrWhiteSpace(x.Summary) ? "" : ". " + x.Summary!.Trim())}");
        foreach (var x in p.Education)
            sb.AppendLine($"eğitim: {x.Field}{(string.IsNullOrWhiteSpace(x.Thesis) ? "" : "; tez: " + x.Thesis!.Trim())}");
        foreach (var x in p.Certifications)
            sb.AppendLine($"sertifika: {x.Name}{(string.IsNullOrWhiteSpace(x.Skill) ? "" : " (" + x.Skill + ")")}");
        if (p.Languages.Count > 0)
            sb.AppendLine("diller: " + string.Join(", ", p.Languages.Select(l => string.IsNullOrWhiteSpace(l.Level) ? l.Name : $"{l.Name} {l.Level}")));
        return sb.ToString().TrimEnd();
    }
}

/// <summary>
/// Google AI Studio Gemini API. Anahtar user-secrets veya ortam değişkenindedir ve yalnızca x-goog-api-key
/// başlığında gider. Her çağrıda: metin temizlenir, kişisel veri maskelenir, talimat systemInstruction'a,
/// veri rastgele işaretli bloklara konur, çıktı doğrulanır.
/// </summary>
public class GeminiClient(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiClient> log)
{
    public bool Enabled => options.Value.Enabled;

    // ------------------------------------------------------------------ CV okuma

    /// <param name="known">Profilden bilinen e-posta ve bağlantılar. Ad forma yazılacağı için CV'de maskelenmez.</param>
    public async Task<GeminiResult<CvSuggestion>> ReadCvAsync(byte[]? pdf, string? text, KnownPersonalData? known = null, CancellationToken ct = default, IEnumerable<string>? extraLinks = null)
    {
        var info = new LlmCallInfo();
        var nonce = PromptGuard.NewNonce();
        var cv = await PrepareCvAsync(pdf, text, known, maskName: false, info, ct);
        if (cv.Text is null) throw new GeminiException(GeminiFailure.Unavailable);

        var system = $"""
            Sen bir özgeçmiş okuyucususun. Kullanıcı mesajındaki CV bloğundan yalnızca belgede yazan bilgileri çıkar.
            fullName: belgedeki kişinin ad soyadı. Yoksa boş.
            university: belgede yazan üniversite adı. Birden fazla okul varsa en güncel eğitim. Yoksa boş.
            department: belgede yazan bölüm adı. Yoksa boş.
            stage: belgedeki en güncel eğitim düzeyi. Yalnızca Associate, Undergraduate, Masters veya PhD. Ön lisans Associate, lisans Undergraduate, yüksek lisans Masters, doktora PhD. Yüksek lisans ve ön lisans, lisans değildir. Doktora veya yüksek lisans yazıyorsa onu seç. İkisi de yazmıyorsa en güncel üniversite bölümünün bitiş yılından başlangıç yılını çıkar: fark 2 ise Associate, 3 veya daha büyükse Undergraduate. Lise, kurs ve iş yıllarını kullanma. Süren eğitim iki yıldan kısa sürdüyse ve derece adı yoksa boş.
            status: bu düzeydeki durum. Öğrenci, devam ediyor, halen, günümüz ya da bitiş yılı henüz gelmemişse Student. Bu düzey bitmişse veya mezun yazıyorsa Graduate. Lise mezuniyeti, süren bir üniversite eğitimini mezun yapmaz. Belgede yoksa boş.
            skills: en fazla 15 kısa beceri etiketi. Her etiket 2-40 karakter. Belgede olmayan beceri ekleme. Belgede beceri bölümü yoksa projelerde, deneyimlerde, derslerde ve sertifikalarda adı geçen araç, dil ve yöntemleri yaz. Her etiket tek bir beceri: aracın, dilin, kütüphanenin ya da yöntemin yaygın adı (React, ASP.NET Core, Flutter, Python). Etikete alan ya da rol ekleme ("React.js - Frontend" yerine React). Birden çok beceriyi tek etikette birleştirme ("Flutter - Dart" yerine Flutter ve Dart ayrı).
            goal: Türkçe, birinci tekil kişi, öğrencinin kendi ağzından. Beş ile sekiz cümle yaz. İki veya üç cümlede bırakma.
            Okul, bölüm, beceriler, her proje ve her staj için ayrı bir cümle kur. Akıcı yaz. Hakkındaki paragrafı olduğu gibi yapıştırma.
            Örnek anlatım: "Gedik Üniversitesi Bilgisayar Mühendisliği öğrencisiyim. Python ve SQL alanlarında çalışmaktayım."
            education: belgedeki her üniversite eğitimi (en fazla 10), yeniden eskiye; lise yazma. level: Associate, Bachelor, Master, PhD ya da Other. field: bölüm ya da program adı, belgede yazdığı gibi. institution: okulun adı, belgede yazdığı gibi, şehir ve ülke olmadan. startYear ve endYear: belgede yazan yıllar; yoksa 0. ongoing: eğitim sürüyorsa true. thesis: tez başlığı belgede yazıyorsa, yoksa boş.
            experience: belgedeki her staj, iş, yarı zamanlı iş, gönüllü çalışma ve asistanlık (en fazla 15). title: görev adı, belgede yazdığı gibi. organization: kurum ya da şirket adı, belgede yazdığı gibi, şehir ve ülke olmadan. unit: birim ya da ekip; yoksa boş. kind: Academic, Industry ya da Other. startYear, startMonth, endYear, endMonth: belgede yazan yıl ve ay numarası (1-12); yazmıyorsa 0. current: sürüyorsa true ve bitiş 0. summary: bir iki cümlelik özet, belgedeki madde işaretlerinden, en fazla 300 karakter.
            Projeleri, kursları, sertifikaları ve ödülleri eğitim ya da deneyim olarak yazma.
            Adres, mahalle, sokak, telefon, e-posta, doğum bilgisi ve bağlantı yazma.
            Yalnızca belgede geçen bilgiyi kullan. Belgede olmayan iş, yıl, kurum veya beceri yazma. Üçüncü kişi kullanma.

            {PromptGuard.DataRules(nonce)}
            """;

        var parts = new JsonArray { new JsonObject { ["text"] = PromptGuard.Block("CV", cv.Text, nonce) } };

        var raw = await GenerateAsync("cv", system, parts, CvSchema, 0.2, info, ct);
        var checkedOutput = LlmOutputGuard.ValidateCv(raw, cv.Text, known, nonce);
        info.Output = checkedOutput.Report;
        if (!checkedOutput.Ok) throw Rejected("cv", checkedOutput.Report, info);
        LogDone("cv", info);
        var value = checkedOutput.Value!;
        value = await ReadCvExtrasAsync(value, (JsonArray)parts.DeepClone(), cv.Text, nonce, ct);
        value = value with { FullName = CvExtractor.FullNameCase(value.FullName, cv.Text) };
        if (value.Skills.Count == 0)
        {
            // Beceri listesi boş geldiyse projelerde ve sertifikalarda belgeyle doğrulanmış becerileri kullan.
            var fromExtras = value.Projects.SelectMany(p => p.Skills)
                .Concat(value.Certifications.Select(c => c.Skill ?? ""))
                .Where(x => x.Length >= 2)
                .Distinct(StringComparer.Create(Asisteer.Data.Catalog.Tr, true))
                .Take(15).ToList();
            if (fromExtras.Count > 0) value = value with { Skills = fromExtras };
        }
        var mergedLinks = (cv.Links ?? []).Concat(extraLinks ?? []);
        var links = CvLinks.From(cv.Source, mergedLinks);
        var spoken = StudentVoice.Intro(value.University, value.Department, value.Skills, value.Goal, cv.Source);
        return new GeminiResult<CvSuggestion>(value with
        {
            Goal = spoken,
            ContactEmail = links.ContactEmail,
            GithubUrl = links.GithubUrl,
            OtherLinks = links.OtherLinks,
        }, info);
    }

    // ------------------------------------------------------------------ akademisyen özgeçmişi

    /// <summary>
    /// Akademisyenin özgeçmişinden profil alanlarını çıkarır. Ad forma yazılacağı için maskelenmez; e-posta, telefon,
    /// kimlik no, IBAN, bağlantılar ve etiketli kişisel satırlar yine gizlenir. Bağlantılar belgeden yerelde ayrılır.
    /// </summary>
    public async Task<GeminiResult<MentorCvSuggestion>> ReadMentorCvAsync(byte[]? pdf, string? text, KnownPersonalData? known = null, CancellationToken ct = default, IEnumerable<string>? extraLinks = null)
    {
        var info = new LlmCallInfo { Document = "Özgeçmişin" };
        var nonce = PromptGuard.NewNonce();
        var cv = await PrepareCvAsync(pdf, text, known, maskName: false, info, ct);
        if (cv.Text is null) throw new GeminiException(GeminiFailure.Unavailable);

        var system = $"""
            Sen bir akademik özgeçmiş okuyucususun. Kullanıcı mesajındaki CV bloğu bir akademisyene veya araştırmacıya aittir.
            Yalnızca belgede yazan bilgileri çıkar. Belgede olmayan bir şeyi tahmin etme; bilmediğin alanı boş bırak.
            fullName: kişinin ad soyadı, unvan olmadan. Yoksa boş.
            title: belgedeki güncel akademik unvan, kısaltmasıyla: Prof. Dr., Doç. Dr., Dr. Öğr. Üyesi, Dr. Öğr. Gör., Öğr. Gör., Arş. Gör. Dr., Arş. Gör., Dr., Araştırmacı gibi. Belge İngilizceyse yalnızca şu karşılıkları kullan: Professor → Prof. Dr., Associate Professor → Doç. Dr., Assistant Professor → Dr. Öğr. Üyesi, Research Assistant → Arş. Gör. Lecturer, Senior Lecturer, Reader gibi karşılığı ülkeye göre değişen unvanlarda boş bırak. Yoksa boş.
            institution: şu an çalıştığı kurumun tam adı (üniversite, araştırma merkezi, kamu kurumu veya şirket). Yoksa boş.
            department: bu kurumdaki bölüm, anabilim dalı, enstitü veya birim adı. Yoksa boş.
            city: kurumun bulunduğu Türkiye ili, yalnızca belgede yazıyorsa. Yoksa boş.
            fields: en fazla 12 kısa araştırma ve çalışma alanı etiketi, her biri 2-40 karakter. Belgede yazdığı dilde ve biçimde yaz. Belgede olmayan alan ekleme.
            about: Türkçe, birinci tekil kişi, üç ile beş cümle. Araştırma alanlarını, yürüttüğü veya yer aldığı projeleri, danışmanlık ettiği tez ve öğrenci çalışmalarını anlat. Yalnızca belgede geçen bilgiyi kullan.
            education: belgedeki her eğitim kaydı (en fazla 10), yeniden eskiye. level: Associate, Bachelor, Master, PhD ya da Other. field: bölüm ya da program adı, belgede yazdığı gibi. institution: okulun adı, belgede yazdığı gibi, şehir ve ülke olmadan. startYear ve endYear: belgede yazan yıllar; yoksa 0. ongoing: eğitim sürüyorsa true. thesis: tez başlığı belgede yazıyorsa, yoksa boş.
            experience: belgedeki her görev ve iş deneyimi (en fazla 15), akademik ve sektör ayrı ayrı. title: görev adı, belgede yazdığı gibi. organization: kurum ya da şirket adı, belgede yazdığı gibi, şehir ve ülke olmadan. unit: fakülte, bölüm ya da birim; yoksa boş. kind: Academic, Industry ya da Other. startYear, startMonth, endYear, endMonth: belgede yazan yıl ve ay numarası (1-12); yazmıyorsa 0. current: "Present", "halen" gibi sürüyorsa true ve bitiş 0. summary: görevin bir iki cümlelik özeti, belgedeki madde işaretlerinden, en fazla 300 karakter.
            Yayınları, ödülleri, fonları ve projeleri eğitim ya da deneyim olarak yazma. Belgede olmayan kurum, yıl ya da görev ekleme.
            Yayın listesini, adresi, telefonu, e-postayı, doğum bilgisini ve bağlantıları yazma. Üçüncü kişi kullanma.

            {PromptGuard.DataRules(nonce)}
            """;

        var parts = new JsonArray { new JsonObject { ["text"] = PromptGuard.Block("CV", cv.Text, nonce) } };

        var raw = await GenerateAsync("mentor-cv", system, parts, MentorCvSchema, 0.2, info, ct);
        var checkedOutput = LlmOutputGuard.ValidateMentorCv(raw, cv.Text, nonce);
        info.Output = checkedOutput.Report;
        if (!checkedOutput.Ok) throw Rejected("mentor-cv", checkedOutput.Report, info);
        LogDone("mentor-cv", info);
        var links = CvLinks.From(cv.Source, (cv.Links ?? []).Concat(extraLinks ?? []));
        var all = new List<string>(CvLinks.AcademicIdLinks(cv.Source));
        if (links.GithubUrl.Length > 0) all.Add(links.GithubUrl);
        all.AddRange(links.OtherLinks);
        return new GeminiResult<MentorCvSuggestion>(checkedOutput.Value! with { FullName = CvExtractor.FullNameCase(checkedOutput.Value!.FullName, cv.Text), Links = all.Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList() }, info);
    }

    // ------------------------------------------------------------------ ilan belgesi

    /// <summary>
    /// Akademisyenin yüklediği proje belgesinden ilan sihirbazının alanlarını çıkarır. Belgede yazmayan alan boş döner.
    /// Kişisel veriler gizlenir; çıktı şema, dayanak ve aralık denetiminden geçer.
    /// </summary>
    public async Task<GeminiResult<ListingSuggestion>> ReadListingDocumentAsync(byte[]? pdf, string? text, KnownPersonalData? known = null, CancellationToken ct = default)
    {
        var info = new LlmCallInfo { Document = "Belgenin" };
        var nonce = PromptGuard.NewNonce();
        // Akademisyenin adı ilanda gerekmez ama kendi belgesidir; ad maskelenmez, iletişim bilgileri gizlenir.
        var doc = await PrepareCvAsync(pdf, text, known, maskName: false, info, ct);
        if (doc.Text is null) throw new GeminiException(GeminiFailure.Unavailable);

        var levels = string.Join(", ", Asisteer.Data.Labels.AllLevelKeys.Select(k => $"{k} ({Asisteer.Data.Labels.LevelLabel(k)})"));
        var system = $"""
            Sen bir proje ilanı yardımcısısın. Kullanıcı mesajındaki BELGE bloğu bir akademisyenin öğrenci arayacağı projeyi anlatır.
            Belgeden ilan formunun alanlarını çıkar. Yalnızca belgede yazan bilgiyi kullan. Belgede olmayan alanı boş bırak; metinde "", sayıda 0, listede [].
            title: Türkçe, en fazla 100 karakter, projeyi anlatan kısa ve somut başlık. Belgede proje adı varsa onu kullan.
            description: Türkçe, iki ile dört paragraf, 300-3000 karakter. Proje nedir, öğrenci ne yapacak, ne öğrenecek, akademisyen ne bekliyor. Belgedeki bilgiyi akıcı biçimde yeniden yaz; belgede olmayan görev, yöntem, kurum veya sonuç ekleme.
            skills: öğrenciden beklenen en fazla 20 kısa beceri etiketi (yazılım, yöntem, araç, dil). Her biri belgede geçmeli. Her etiket tek bir beceri, yaygın adıyla; alan ya da rol ekleme, birden çok beceriyi tek etikette birleştirme.
            outputType: beklenen çıktı. Publication (makale, bildiri, yayın), Thesis (tez), Field (saha çalışması), Data (veri seti, veri toplama), Other. Belgede yoksa "".
            workMode: Remote (uzaktan, çevrim içi), Hybrid (hibrit), OnSite (yerinde, laboratuvarda, sahada). Belgede yoksa "".
            city: çalışmanın yapılacağı Türkiye ili. Belgede yoksa "".
            durationWeeks: proje süresi hafta olarak; ay yazıyorsa ay x 4. Belgede yoksa 0.
            hoursPerWeek: öğrencinin haftalık çalışma saati. Belgede yoksa 0.
            capacity: alınacak öğrenci sayısı. Belgede yoksa 0.
            levels: ilanın açık olduğu aday düzeyleri; yalnızca şu anahtarlar: {levels}. "Lisans öğrencileri" Undergraduate:Student demektir. Belgede yoksa [].
            departments: belgede adı geçen, adayların gelebileceği bölüm adları. Belgede yoksa [].
            compensation: Paid (burs, ücret, maaş, proje bütçesinden ödeme) veya Volunteer (gönüllü, ücretsiz). Belgede yoksa "".
            compensationNote: ücretliyse belgede yazan tutar, süre ve kaynak; en fazla 200 karakter. Yoksa "".
            Kişi adı, e-posta, telefon ve bağlantı yazma. Kabul, red veya puan ifadesi yazma.

            {PromptGuard.DataRules(nonce)}
            """;

        var parts = new JsonArray { new JsonObject { ["text"] = PromptGuard.Block("BELGE", doc.Text, nonce) } };

        var raw = await GenerateAsync("listing-doc", system, parts, ListingDocSchema, 0.2, info, ct);
        var checkedOutput = LlmOutputGuard.ValidateListingDocument(raw, doc.Text, nonce);
        info.Output = checkedOutput.Report;
        if (!checkedOutput.Ok) throw Rejected("listing-doc", checkedOutput.Report, info);
        LogDone("listing-doc", info);
        return new GeminiResult<ListingSuggestion>(checkedOutput.Value!, info);
    }

    // ------------------------------------------------------------------ ilan özeti ve uyum

    public async Task<GeminiResult<string>> SummarizeListingAsync(
        byte[]? pdf, StudentBrief student, string title, string description, string skills,
        bool forMentor = false, KnownPersonalData? known = null, CancellationToken ct = default, string? matchReport = null)
    {
        var info = new LlmCallInfo();
        var nonce = PromptGuard.NewNonce();

        var level = Prepare(student.Level, 80, known, true, info);
        var department = Prepare(student.Department, 120, known, true, info);
        var studentSkills = Prepare(student.Skills, 500, known, true, info);
        var goal = Prepare(student.Goal, 1500, known, true, info);
        var profileText = Prepare(student.Profile, 3500, known, true, info);
        var listingTitle = Prepare(title, 200, null, true, info);
        var listingSkills = Prepare(skills, 400, null, true, info);
        var listingText = Prepare(description, 4000, null, true, info);
        // Metni okunamayan kayıtlı CV modele gönderilmez; özet yalnızca profilden yazılır ve kullanıcıya söylenir.
        var cv = await PrepareCvAsync(pdf, null, known, maskName: true, info, ct, skipUnreadable: true);
        // Eşleştirme motorunun açıklaması (puansız). Akademisyende model onu tekrar etmez, tamamlar; öğrencide
        // "Bu ilan sana neden uyuyor?" bölümünün bilgisi olarak ikinci paragrafın dayanağıdır.
        var match = !string.IsNullOrWhiteSpace(matchReport) ? Prepare(matchReport, 3000, known, true, info) : null;

        var task = match is not null && forMentor
            ? """
              Akademisyen, adayın ilanla uyumunu gösteren eşleştirme tablosunu (ESLESTIRME bloğu) zaten görüyor. Bu tabloyu tekrar etme ve onunla çelişme.
              Tablo adayın onaylanmış profilinden (beceri, proje, sertifika, dil, deneyim, eğitim) hesaplanır; tablodaki kanıtları doğru kabul et, başka blokta geçmiyor diye sorgulama.
              Görevin tabloyu tamamlamak: özgeçmişte ve profil metninde tablonun göstermediği ama ilanla ilgili olanları Türkçe yaz.
              summary: iki ya da üç kısa paragraf, toplam 400-1600 karakter.
              İlk paragraf "kısmen" ya da "yok" görünen gereksinimler için özgeçmişte veya profilde bunlara yakın bir iş, proje ya da ders olup olmadığını söyler; yoksa açıkça "metinlerde bulunmadı" de.
              Sonraki paragraf tabloda yer almayan ama ilanın konusuyla ilgili deneyim, proje veya ilgiyi anlatır.
              İlanda, profilde, özgeçmişte veya tabloda yazmayan beceri, okul, iş, yayın veya sonuç yazma.
              Adayın adını yazma. "Aday" de.
              Kabul veya red önerme, puan veya yüzde verme.
              Özgeçmiş yoksa yalnızca profili kullan.
              """
            : forMentor
            ? """
              Akademisyene, bu adayın ilanla uyumunu Türkçe yaz.
              summary: üç kısa paragraf, toplam 400-1600 karakter.
              İlk paragraf ilanın ne istediğini yalnızca ilan metninden anlatır.
              Sonraki paragraflar adayın profilinde ve özgeçmişinde bu istekle örtüşen noktaları, sonra da metinlerde görünen eksiği söyler.
              İlanda, profilde veya özgeçmişte yazmayan beceri, okul, iş, yayın veya sonuç yazma.
              Adayın adını yazma. "Aday" de.
              Kabul veya red önerme, puan veya yüzde verme.
              Özgeçmiş yoksa yalnızca profili kullan.
              """
            : """
              Bu özeti ilanı açan öğrenci okuyacak. Türkçe yaz, öğrenciye "sen" diye hitap et.
              İki ayrı alan yaz; toplam 900-1900 karakter.
              proje: yalnızca ILAN bloğundan projeyi özetler: amaç ne, öğrenci hangi işleri yapacak, hangi araç ve yöntemler kullanılacak, çıktı ve süre ne. Bu alanda öğrenciden hiç söz etme, "sen" deme.
              iliski: bu projeyle öğrenci arasındaki ilişkiyi yorumlar. OGRENCI bloğunu (beceriler, tanıtım, projeler, deneyim, eğitim, sertifika, dil), varsa CV bloğunu ve ESLESTIRME bloğunu birlikte kullan.
              iliski alanını projenin işleri üzerinden kur: ilandaki iki ya da üç somut işi (ör. "paneli yazmak", "veritabanı sorguları", "sensör verisini okumak") tek tek ele al ve her biri için öğrencinin hangi projesinde, deneyiminde ya da becerisinde buna benzer bir şey yaptığını söyle; neden işe yarayacağını o işin içeriğiyle bağla ("projenin şu kısmı şunu istiyor, sen şu projende şunu yaptın, bu yüzden ...").
              Sonra öğrencinin zorlanabileceği işi aynı biçimde söyle: o iş neyi gerektiriyor ve profilde neden görünmüyor. Eksik bir gereksinime gerçekten yakın bir iş metinlerde varsa onu söyle; yoksa yalnızca profilinde görünmediğini söyle, ilgisiz proje veya beceri sayma.
              ESLESTIRME bloğu öğrencinin profilinden hesaplanan uyum açıklamasıdır. Oradaki var/kısmen/yok işaretleriyle ve genel etiketle çelişme. Onu satır satır tekrar etme; öğrenci o listeyi zaten görüyor, sen işlerle bağlantısını anlat.
              Gerekçeyi içerikle kur: öğrencinin o projede ya da deneyimde ne yaptığını kısaca söyle ve bunun ilandaki işin hangi parçasına benzediğini göster. "Çünkü bu beceri profilinde var" gibi kendini tekrar eden gerekçe yazma.
              Eşleştirme sisteminin iç dilini kullanma: "bağ zayıf", "kısmen eşleşti", "ESLESTIRME", "tablo", "puan" gibi ifadeler yazma; "profilinde görünmüyor", "yakın bir deneyimin var" gibi sade söyle.
              Kısa ve açık cümleler kur; bir cümlede tek fikir.
              Aynı bilgiyi iki kez yazma.
              Metinlere dayanmayan övgü, teselli ya da tahmin cümlesi kurma ("altyapın yeterli olabilir", "kolayca öğrenebilirsin" gibi).
              İlanda, profilde, özgeçmişte veya ESLESTIRME bloğunda yazmayan beceri, okul, iş, yayın veya sonuç yazma.
              Öğrencinin adını yazma. Puan veya yüzde verme. Başvur ya da başvurma deme; karar öğrencinin.
              Özgeçmiş yoksa yalnızca profili kullan ve özgeçmişten söz etme.
              """;
        if (match is not null && cv.Text is null)
            task += "\nBu istekte özgeçmiş verilmedi; özgeçmiş hakkında hiçbir şey söyleme, yalnızca profil ve tablodan yaz.";
        var system = $"""
            {task}
            mentionedSkills: özette adı geçen tüm beceri ve teknoloji adları; her biri öğrenci, ilan veya CV bloğunda yazıldığı gibi.

            {PromptGuard.DataRules(nonce)}
            """;

        var studentBlock = $"düzey: {level}\nbölüm: {department}\nbeceriler: {studentSkills}\nmetin: {goal}"
            + (string.IsNullOrWhiteSpace(profileText) ? "" : $"\n{profileText}");
        var listingBlock = $"başlık: {listingTitle}\naranan beceriler: {listingSkills}\nmetin: {listingText}";

        var parts = new JsonArray
        {
            new JsonObject { ["text"] = PromptGuard.Block("OGRENCI", studentBlock, nonce) },
            new JsonObject { ["text"] = PromptGuard.Block("ILAN", listingBlock, nonce) },
        };
        if (cv.Text is not null) parts.Add(new JsonObject { ["text"] = PromptGuard.Block("CV", cv.Text, nonce) });
        if (match is not null) parts.Add(new JsonObject { ["text"] = PromptGuard.Block("ESLESTIRME", match, nonce) });

        var raw = await GenerateAsync(forMentor ? "fit" : "summary", system, parts, forMentor ? SummarySchema : StudentSummarySchema, 0.2, info, ct);
        if (!forMentor) raw = JoinStudentSummary(raw);
        var grounding = new Grounding(
            [level, department, studentSkills, goal, profileText, listingTitle, listingSkills, listingText, cv.Text, match]);
        var checkedOutput = LlmOutputGuard.ValidateSummary(raw, grounding, known, nonce);
        info.Output = checkedOutput.Report;
        if (!checkedOutput.Ok) throw Rejected(forMentor ? "fit" : "summary", checkedOutput.Report, info);
        LogDone(forMentor ? "fit" : "summary", info);
        return new GeminiResult<string>(checkedOutput.Value!.Text, info);
    }

    /// <summary>
    /// CV'deki projeler, sertifikalar ve diller (ikinci, küçük çağrı). Başarısız olursa ana sonuç olduğu gibi döner:
    /// bu alanlar isteğe bağlıdır, öğrenci formda kendisi de ekleyebilir.
    /// </summary>
    private async Task<CvSuggestion> ReadCvExtrasAsync(CvSuggestion value, JsonArray parts, string cvText, string nonce, CancellationToken ct)
    {
        var info = new LlmCallInfo();
        var system = $"""
            Sen bir özgeçmiş okuyucususun. Kullanıcı mesajındaki CV bloğundan yalnızca belgede yazan bilgileri çıkar.
            projects: belgedeki her proje (ders, kişisel, yarışma; en fazla 6). title: proje adı, belgede yazdığı gibi. summary: ne yapıldığı, bir iki cümle, en fazla 300 karakter. skills: projede kullanılan araç, dil ve yöntemler; proje satırında ya da açıklamasında adı geçenleri yaz (ör. "React ve Firebase ile geliştirdim" → React, Firebase), en fazla 6. year: belgede yazan yıl; yoksa 0.
            certifications: belgedeki sertifika ve kurs belgeleri (en fazla 10). name: belgenin adı. issuer: veren kurum; yoksa boş. year: yıl; yoksa 0. skill: belgenin doğrudan kanıtladığı tek beceri, belgede geçiyorsa; yoksa boş.
            languages: belgede yazan diller (en fazla 6). name: dilin Türkçe adı (İngilizce, Almanca …). level: A1, A2, B1, B2, C1, C2 ya da Anadil; belgede düzey yoksa boş. Belgede yazmayan dili ekleme.
            Staj ve işleri proje olarak yazma. Kişisel bilgi ve bağlantı yazma. Belgede olmayan bilgi ekleme.

            {PromptGuard.DataRules(nonce)}
            """;
        try
        {
            var raw = await GenerateAsync("cv-extras", system, parts, CvExtrasSchema, 0.2, info, ct);
            var checkedOutput = LlmOutputGuard.ValidateCvExtras(raw, cvText, nonce);
            info.Output = checkedOutput.Report;
            if (!checkedOutput.Ok) { log.LogWarning("CV ek alanları reddedildi: {Report}", checkedOutput.Report); return value; }
            LogDone("cv-extras", info);
            var x = checkedOutput.Value!;
            return value with { Projects = x.Projects, Certifications = x.Certifications, Languages = x.Languages };
        }
        catch (GeminiException ex)
        {
            log.LogWarning("CV ek alanları okunamadı: {Failure}", ex.Failure);
            return value;
        }
    }

    // ------------------------------------------------------------------ hazırlık

    private sealed record CvInput(string? Text, string? Source, IReadOnlyList<string>? Links = null);

    /// <summary>
    /// PDF/DOCX metne çevrilir, temizlenir, maskelenir. Source maskelenmemiş metindir; bağlantılar oradan alınır.
    /// Metin çıkmayan PDF hiçbir zaman ham dosya olarak gönderilmez: okuma akışlarında UnreadablePdf atılır,
    /// özet akışında (skipUnreadable) CV atlanır ve bildirimde söylenir.
    /// </summary>
    private static async Task<CvInput> PrepareCvAsync(byte[]? pdf, string? text, KnownPersonalData? known, bool maskName, LlmCallInfo info, CancellationToken ct, bool skipUnreadable = false)
    {
        string? raw = null;
        IReadOnlyList<string>? pdfLinks = null;
        if (!string.IsNullOrWhiteSpace(text)) raw = text;
        else if (pdf is { Length: > 0 })
        {
            var extracted = await Task.Run(() => PdfText.TryExtract(pdf), ct);
            pdfLinks = extracted.Links;
            if (!extracted.Success)
            {
                // Karar: maskelenemeyen dosya modele gitmez.
                if (!skipUnreadable) throw new GeminiException(GeminiFailure.UnreadablePdf);
                info.CvSkipped = true;
                return new CvInput(null, null, pdfLinks);
            }
            info.PdfTruncated = extracted.Truncated;
            raw = extracted.Text;
        }
        if (raw is null) return new CvInput(null, null, pdfLinks);

        var guarded = PromptGuard.Sanitize(raw, PdfText.MaxChars);
        info.Guarded.Add(guarded.Report);
        var masked = PiiMasker.Mask(guarded.Text, known, maskName);
        info.Masked.Add(masked.Report);
        return new CvInput(masked.Text, guarded.Text, pdfLinks);
    }

    private static string Prepare(string? value, int max, KnownPersonalData? known, bool maskName, LlmCallInfo info)
    {
        var guarded = PromptGuard.Sanitize(value, max);
        info.Guarded.Add(guarded.Report);
        var masked = PiiMasker.Mask(guarded.Text, known, maskName);
        info.Masked.Add(masked.Report);
        return masked.Text;
    }

    // ------------------------------------------------------------------ şemalar

    private static JsonObject Str(string description) => new() { ["type"] = "string", ["description"] = description };

    private static JsonObject StrArray(string description, int maxItems) => new()
    {
        ["type"] = "array",
        ["description"] = description,
        ["maxItems"] = maxItems,
        ["items"] = new JsonObject { ["type"] = "string" },
    };

    private static JsonObject Schema(JsonObject properties, params string[] required) => new()
    {
        ["type"] = "object",
        ["properties"] = properties,
        ["required"] = new JsonArray(required.Select(r => (JsonNode)JsonValue.Create(r)!).ToArray()),
    };

    private static JsonObject CvSchema => Schema(new JsonObject
    {
        ["fullName"] = Str("Belgedeki kişinin adı soyadı; yoksa boş."),
        ["university"] = Str("Belgede yazan üniversite; yoksa boş."),
        ["department"] = Str("Belgede yazan bölüm; yoksa boş."),
        ["stage"] = Str("Associate, Undergraduate, Masters, PhD ya da boş. Yüksek lisans Masters'tır."),
        ["status"] = Str("Student, Graduate ya da boş."),
        ["skills"] = StrArray("Belgede geçen kısa beceri etiketleri.", 15),
        ["goal"] = Str("CV'deki okul, beceri, proje ve stajdan beş ile sekiz cümle."),
        ["education"] = EducationSchema,
        ["experience"] = ExperienceSchema,
    }, "fullName", "university", "department", "stage", "status", "skills", "goal", "education", "experience");

    // Projeler, sertifikalar ve diller ayrı çağrıda: tek şemada Gemini "too many states" ile reddediyor.
    private static JsonObject CvExtrasSchema => Schema(new JsonObject
    {
        ["projects"] = ObjArray("Projeler.", 6, new JsonObject
        {
            ["title"] = Str("Ad."),
            ["summary"] = Str("Özet."),
            ["skills"] = StrArray("Beceriler.", 6),
            ["year"] = Int("Yıl ya da 0."),
        }, "title", "summary", "skills", "year"),
        ["certifications"] = ObjArray("Sertifikalar.", 10, new JsonObject
        {
            ["name"] = Str("Ad."),
            ["issuer"] = Str("Kurum."),
            ["year"] = Int("Yıl ya da 0."),
            ["skill"] = Str("Beceri."),
        }, "name", "issuer", "year", "skill"),
        ["languages"] = ObjArray("Diller.", 6, new JsonObject
        {
            ["name"] = Str("Türkçe adı."),
            ["level"] = Str("A1-C2, Anadil ya da boş."),
        }, "name", "level"),
    }, "projects", "certifications", "languages");

    private static JsonObject EducationSchema => ObjArray("Eğitim kayıtları, yeniden eskiye.", 10, new JsonObject
    {
        ["level"] = Str("Associate, Bachelor, Master, PhD ya da Other."),
        ["field"] = Str("Bölüm ya da program."),
        ["institution"] = Str("Okul adı."),
        ["startYear"] = Int("Başlangıç yılı; yoksa 0."),
        ["endYear"] = Int("Bitiş yılı; sürüyorsa ya da yoksa 0."),
        ["ongoing"] = Bool("Eğitim sürüyorsa true."),
        ["thesis"] = Str("Tez başlığı; yoksa boş."),
    }, "level", "field", "institution", "startYear", "endYear", "ongoing", "thesis");

    private static JsonObject ExperienceSchema => ObjArray("Görevler ve iş deneyimi, yeniden eskiye.", 15, new JsonObject
    {
        ["title"] = Str("Görev adı, belgedeki sözcüklerle; ayrı görev adı yoksa görev satırı olduğu gibi (ör. \"Teknik Departman · 1 Aylık Staj\")."),
        ["organization"] = Str("Kurum ya da şirket."),
        ["unit"] = Str("Fakülte, bölüm ya da birim; yoksa boş."),
        ["kind"] = Str("Academic, Industry ya da Other."),
        ["startYear"] = Int("Başlangıç yılı; yoksa 0."),
        ["startMonth"] = Int("Başlangıç ayı 1-12; yoksa 0."),
        ["endYear"] = Int("Bitiş yılı; sürüyorsa ya da yoksa 0."),
        ["endMonth"] = Int("Bitiş ayı 1-12; yoksa 0."),
        ["current"] = Bool("Görev sürüyorsa true."),
        ["summary"] = Str("Bir iki cümlelik özet."),
    }, "title", "organization", "unit", "kind", "startYear", "startMonth", "endYear", "endMonth", "current", "summary");

    private static JsonObject Int(string description) => new() { ["type"] = "integer", ["description"] = description };

    private static JsonObject MentorCvSchema => Schema(new JsonObject
    {
        ["fullName"] = Str("Ad soyad, unvansız; yoksa boş."),
        ["title"] = Str("Akademik unvan kısaltması; yoksa boş."),
        ["institution"] = Str("Çalıştığı kurum; yoksa boş."),
        ["department"] = Str("Bölüm, anabilim dalı veya birim; yoksa boş."),
        ["city"] = Str("Kurumun ili; yoksa boş."),
        ["fields"] = StrArray("Belgede geçen araştırma ve çalışma alanları.", 12),
        ["about"] = Str("Birinci tekil kişi, üç ile beş cümle."),
        ["education"] = EducationSchema,
        ["experience"] = ExperienceSchema,
    }, "fullName", "title", "institution", "department", "city", "fields", "about", "education", "experience");

    private static JsonObject Bool(string description) => new() { ["type"] = "boolean", ["description"] = description };

    private static JsonObject ObjArray(string description, int maxItems, JsonObject properties, params string[] required) => new()
    {
        ["type"] = "array",
        ["description"] = description,
        ["maxItems"] = maxItems,
        ["items"] = Schema(properties, required),
    };

    private static JsonObject ListingDocSchema => Schema(new JsonObject
    {
        ["title"] = Str("Kısa ilan başlığı."),
        ["description"] = Str("İki ile dört paragraf proje açıklaması."),
        ["skills"] = StrArray("Belgede geçen beceri etiketleri.", 20),
        ["outputType"] = Str("Publication, Thesis, Field, Data, Other ya da boş."),
        ["workMode"] = Str("Remote, Hybrid, OnSite ya da boş."),
        ["city"] = Str("İl adı ya da boş."),
        ["durationWeeks"] = Int("Hafta; yoksa 0."),
        ["hoursPerWeek"] = Int("Haftalık saat; yoksa 0."),
        ["capacity"] = Int("Öğrenci sayısı; yoksa 0."),
        ["levels"] = StrArray("Stage:Status anahtarları.", 8),
        ["departments"] = StrArray("Belgede geçen bölüm adları.", 15),
        ["compensation"] = Str("Paid, Volunteer ya da boş."),
        ["compensationNote"] = Str("Ücret açıklaması ya da boş."),
    }, "title", "description", "skills", "outputType", "workMode", "city", "durationWeeks", "hoursPerWeek", "capacity", "levels", "departments", "compensation", "compensationNote");

    /// <summary>Öğrenci özeti: iki paragraf ayrı alanlarda istenir ki yapı her zaman tutsun (proje, sonra ilişki).</summary>
    private static JsonObject StudentSummarySchema => Schema(new JsonObject
    {
        ["proje"] = Str("Birinci paragraf: yalnızca ilandan proje özeti; öğrenciden söz etmez."),
        ["iliski"] = Str("İkinci paragraf: projenin işleri üzerinden öğrenciyle ilişkisi."),
        ["mentionedSkills"] = StrArray("Özette adı geçen beceri ve teknoloji adları.", 20),
    }, "proje", "iliski", "mentionedSkills");

    /// <summary>proje + iliski alanlarını tek "summary" alanında birleştirir (doğrulama aynı kalır). Biçim bozuksa olduğu gibi döner.</summary>
    internal static string? JoinStudentSummary(string? raw)
    {
        try
        {
            if (raw is null || JsonNode.Parse(raw) is not JsonObject o) return raw;
            var a = ((string?)o["proje"] ?? "").Trim();
            var b = ((string?)o["iliski"] ?? "").Trim();
            if (a.Length == 0 && b.Length == 0) return raw;
            return new JsonObject
            {
                ["summary"] = a.Length > 0 && b.Length > 0 ? $"{a}\n\n{b}" : a + b,
                ["mentionedSkills"] = o["mentionedSkills"]?.DeepClone() ?? new JsonArray(),
            }.ToJsonString();
        }
        catch (System.Text.Json.JsonException) { return raw; }
    }

    private static JsonObject SummarySchema => Schema(new JsonObject
    {
        ["summary"] = Str("Türkçe özet; paragraf sayısı ve içeriği talimattaki gibi."),
        ["mentionedSkills"] = StrArray("Özette adı geçen beceri ve teknoloji adları.", 20),
    }, "summary", "mentionedSkills");

    // ------------------------------------------------------------------ HTTP

    private async Task<string> GenerateAsync(string operation, string systemInstruction, JsonArray parts, JsonObject schema, double temperature, LlmCallInfo info, CancellationToken ct)
    {
        var opt = options.Value;
        if (!opt.Enabled) throw new GeminiException(GeminiFailure.BadKey);
        var model = string.IsNullOrWhiteSpace(opt.Model) ? "gemini-3.8-flash" : opt.Model.Trim();
        var url = "https://generativelanguage.googleapis.com/v1beta/models/" + Uri.EscapeDataString(model) + ":generateContent";
        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = systemInstruction }) },
            ["contents"] = new JsonArray(new JsonObject { ["role"] = "user", ["parts"] = parts }),
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = temperature,
                // Düşünen modellerde (Gemini 4) düşünme payı da bu sınırdan sayılır; 2048 CV okumasında yetmiyordu.
                ["maxOutputTokens"] = 8192,
                ["responseMimeType"] = "application/json",
                ["responseJsonSchema"] = schema,
            },
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.TryAddWithoutValidation("x-goog-api-key", opt.ApiKey.Trim());
        req.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        HttpResponseMessage res;
        try
        {
            res = await http.SendAsync(req, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            if (ct.IsCancellationRequested) throw;
            log.LogWarning("Gemini çağrısı ulaşmadı. işlem={Operation}", operation);
            throw new GeminiException(GeminiFailure.Unavailable);
        }

        using (res)
        {
            if (res.StatusCode == HttpStatusCode.TooManyRequests)
            {
                log.LogWarning("Gemini kotası doldu. işlem={Operation}", operation);
                throw new GeminiException(GeminiFailure.RateLimit);
            }
            if (res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                log.LogWarning("Gemini anahtarı reddedildi. işlem={Operation}", operation);
                throw new GeminiException(GeminiFailure.BadKey);
            }
            if (!res.IsSuccessStatusCode)
            {
                log.LogWarning("Gemini çağrısı başarısız: {Status} işlem={Operation}", (int)res.StatusCode, operation);
                throw new GeminiException(GeminiFailure.Unavailable);
            }

            await using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var text = ReadCandidateText(doc.RootElement);
            if (string.IsNullOrWhiteSpace(text))
            {
                log.LogWarning("Gemini boş veya engellenmiş yanıt verdi. işlem={Operation}", operation);
                throw new GeminiException(GeminiFailure.Unavailable);
            }
            return text;
        }
    }

    private static string? ReadCandidateText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0) return null;
        if (!candidates[0].TryGetProperty("content", out var content)) return null;
        if (!content.TryGetProperty("parts", out var parts)) return null;
        var sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            // Düşünen modellerin düşünce özeti yanıta karışmaz.
            if (part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True) continue;
            if (part.TryGetProperty("text", out var text))
                sb.Append(text.GetString());
        }
        return sb.ToString();
    }

    private GeminiException Rejected(string operation, OutputReport report, LlmCallInfo info)
    {
        // Yalnızca sayılar yazılır; model çıktısının kendisi günlüğe girmez.
        log.LogWarning("Model çıktısı reddedildi. işlem={Operation} {Output} {Call}", operation, report.ToLogString(), info.ToLogString());
        return new GeminiException(GeminiFailure.InvalidOutput);
    }

    private void LogDone(string operation, LlmCallInfo info)
        => log.LogInformation("Model çağrısı tamamlandı. işlem={Operation} {Call} {Output}", operation, info.ToLogString(), info.Output?.ToLogString());
}
