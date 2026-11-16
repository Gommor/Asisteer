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
