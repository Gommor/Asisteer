using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>Uyum açıklamasının bir satırı: ölçüt tam, kısmen ya da hiç karşılanmıyor.</summary>
/// <summary>Neutral: eksik değil, yalnızca ek artı yok (konu uyumu zayıfken; 2.7).</summary>
public enum FitKind { Yes, Partial, No, Neutral }

/// <param name="IsHours">Haftalık süre satırı: açıklamada "Süre" başlığında, diğer koşullar "Konum"da (2.7.9).</param>
public sealed record FitLine(FitKind Kind, string Text, bool IsHours = false)
{
    public string Mark => Kind switch { FitKind.Yes => "✓", FitKind.Partial => "~", FitKind.Neutral => "–", _ => "✗" };
    public string Css => Kind switch { FitKind.Yes => "fit-yes", FitKind.Partial => "fit-partial", FitKind.Neutral => "fit-neutral", _ => "fit-no" };
}

/// <summary>
/// Yerel SBERT modelini bir kez yükler ve paylaştırır. Model klasörü <c>Matching:ModelPath</c> (varsayılan
/// <c>../modeller/turkish-e5</c>, yani depo kökündeki <c>modeller/</c>; Docker'da <c>/modeller/turkish-e5</c>). Klasör yoksa ya da yüklenemezse eşleştirme anlamsal katman olmadan çalışır ve uyarı yazılır.
/// Eşleştirmede dış servis kullanılmaz.
/// </summary>
public sealed class EmbeddingHost(IConfiguration config, IWebHostEnvironment env, ILogger<EmbeddingHost> log)
{
    private readonly Lazy<CachedEmbedder?> embedder = new(() =>
    {
        var path = config["Matching:ModelPath"] ?? "../modeller/turkish-e5";
        if (!Path.IsPathRooted(path)) path = Path.Combine(env.ContentRootPath, path);
        if (!File.Exists(Path.Combine(path, "asisteer_model.json")))
        {
            log.LogWarning("Eşleştirme modeli bulunamadı ({Path}); anlamsal katman kapalı.", path);
            return null;
        }
        try
        {
            var provider = OnnxEmbeddingProvider.Load(path, config.GetValue("Matching:Threads", 0));
            log.LogInformation("Eşleştirme modeli yüklendi: {Model}", provider.ModelId);
            return new CachedEmbedder(provider);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Eşleştirme modeli yüklenemedi; anlamsal katman kapalı.");
            return null;
        }
    });

    public CachedEmbedder? Embedder => embedder.Value;
}

/// <summary>
/// Eşleştirmenin site tarafı: motoru (<see cref="FitEngine"/>) profil ve ilanlarla çalıştırır, sonuçları saklar,
/// kullanım olaylarını kaydeder. Puan, sıra, etiket ve gerekçe yalnızca motordan gelir; yapay zekâ kullanılmaz.
/// Sayfa açılışında saklanan rapor okunur; profil ya da ilan değişince yeniden hesaplanır.
/// </summary>
public class MatchService(AppDbContext db, EmbeddingHost host, ILogger<MatchService> log)
{
    public FitEngine Engine => new(host.Embedder);

    /// <summary>Saklanan eşleşmenin sürümü: motor + beceri ağacı + model. Biri değişince yeniden hesaplanır.</summary>
    public string CurrentVersion => $"{FitWeights.Default.EngineVersion}.{SkillTree.Version}{(host.Embedder is null ? "" : "s")}";

    /// <summary>Canlı rapor (saklanmaz).</summary>
    public FitReport Report(StudentProfile s, Listing l) =>
        Engine.Evaluate(CandidateInput.From(s), ListingInput.From(l), Clock.Today());

    /// <summary>
    /// Öğrencinin saklanan (güncel sürümdeki) eşleşmeleri. Profil, ilan ya da motor değişince yeniden hesaplandıkları için
    /// sayfalar bunları okur; satırı olmayan ilan (başvurulamayan, kontenjanı dolu) gerektiğinde anında hesaplanır.
    /// </summary>
    public async Task<Dictionary<Guid, MatchResult>> StoredAsync(Guid studentId, IReadOnlyCollection<Guid>? listingIds = null)
    {
        var version = CurrentVersion;
        var q = db.MatchResults.AsNoTracking().Where(m => m.StudentId == studentId && m.EngineVersion == version);
        if (listingIds is not null) q = q.Where(m => listingIds.Contains(m.ListingId));
        return await q.ToDictionaryAsync(m => m.ListingId);
    }

    /// <summary>Saklanan rapor varsa o, yoksa anında hesap.</summary>
    public FitReport ReportOrStored(StudentProfile s, Listing l, IReadOnlyDictionary<Guid, MatchResult> stored) =>
        stored.TryGetValue(l.Id, out var row) && row.Report is { } rep ? rep : Report(s, l);

    /// <summary>Başvuruyu engelleyen kesin koşul; yoksa null. Gömme gerektirmez.</summary>
    public static string? Block(StudentProfile s, Listing l) =>
        FitEngine.Block(CandidateInput.From(s), ListingInput.From(l), Clock.Today());

    /// <summary>Öğrencinin tüm yayındaki ilanlarla eşleşmelerini yeniden hesaplar; yalnızca başvurulabilir olanlar saklanır.</summary>
    public async Task RecomputeForStudentAsync(Guid studentId)
    {
        // Önce hesap (yavaş kısım: dil modeli), sonra kısa ve tek seferlik yazma.
        var rows = new List<MatchResult>();
        var student = await db.StudentProfiles.AsNoTracking().Include(s => s.Department).FirstOrDefaultAsync(s => s.UserId == studentId);
        if (student?.PublishedAt is not null)
        {
            var listings = await db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published).ToListAsync();
            var engine = Engine;
            var candidate = CandidateInput.From(student);
            var today = Clock.Today();
            var version = CurrentVersion;
            foreach (var l in listings)
            {
                var input = ListingInput.From(l);
                // Başvurulamayan ilan saklanmaz; dil modelini boşuna çalıştırmamak için önce kesin koşullara bakılır.
                if (FitEngine.Block(candidate, input, today) is not null) continue;
                var report = engine.Evaluate(candidate, input, today);
                if (report.Eligible) rows.Add(ToRow(studentId, l.Id, report, version));
            }
        }
        await ReplaceAsync(m => m.StudentId == studentId, rows);
    }

    /// <summary>
    /// Profil değişti, yeni hesap arka planda: eski profile göre saklanan sonuçlar silinir ki hesap sürerken panel ve
    /// ilanlar sayfası profilde artık olmayan proje ya da beceriyle gerekçe göstermesin. Hesap bitmeden sunucu kapanırsa
    /// açılıştaki <see cref="RecomputeStaleAsync"/> satırı olmayan öğrenciyi yeniden hesaplar.
    /// </summary>
    public Task ClearForStudentAsync(Guid studentId) => ReplaceAsync(m => m.StudentId == studentId, []);

    /// <summary>İlanın yayındaki öğrencilerle eşleşmelerini yeniden hesaplar. İlan yayında değilse eşleşmeler silinir.</summary>
    public async Task RecomputeForListingAsync(Guid listingId)
    {
        var rows = new List<MatchResult>();
        var listing = await db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == listingId);
        if (listing is { Status: ListingStatus.Published })
        {
            Engine.Warm(ListingInput.From(listing));
            var students = await db.StudentProfiles.AsNoTracking().Include(s => s.Department).Where(s => s.PublishedAt != null).ToListAsync();
            var engine = Engine;
            var input = ListingInput.From(listing);
            var today = Clock.Today();
            var version = CurrentVersion;
            foreach (var s in students)
            {
                var report = engine.Evaluate(CandidateInput.From(s), input, today);
                if (report.Eligible) rows.Add(ToRow(s.UserId, listingId, report, version));
            }
        }
        await ReplaceAsync(m => m.ListingId == listingId, rows);
    }

    /// <summary>
    /// Eşleşme satırlarını tek işlemde değiştirir. Aynı öğrenci için istek (profil yayını) ile arka plan işi aynı anda
    /// yazarsa birincil anahtar çakışıyordu; yazmalar bu kilitle sıraya girer (site tek sunucuda çalışır).
    /// </summary>
    private static readonly SemaphoreSlim WriteGate = new(1, 1);

    private async Task ReplaceAsync(System.Linq.Expressions.Expression<Func<MatchResult, bool>> scope, List<MatchResult> rows)
    {
        await WriteGate.WaitAsync();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.MatchResults.Where(scope).ExecuteDeleteAsync();
            db.MatchResults.AddRange(rows);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        finally
        {
            WriteGate.Release();
        }
    }

    /// <summary>
    /// Yayındaki ilanların vektörlerini önbelleğe alır; açılışta bir kez çalışır. Önbellek bellekte tutulduğu için sunucu
    /// yeniden başlayınca boşalır; bu yapılmazsa ilk öğrencinin profil yayını bütün ilanların hesabını bekliyordu.
    /// </summary>
    public async Task<int> WarmListingsAsync(CancellationToken ct)
    {
        if (host.Embedder is null) return 0;
        var listings = await db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published).ToListAsync(ct);
        var engine = Engine;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var l in listings)
        {
            ct.ThrowIfCancellationRequested();
            engine.Warm(ListingInput.From(l));
        }
        log.LogInformation("İlan vektörleri hazır: {Count} ilan, {Seconds:F1} sn", listings.Count, sw.Elapsed.TotalSeconds);
        return listings.Count;
    }

    /// <summary>
    /// Motor, beceri ağacı ya da model değiştiyse (ya da göçte eşleşmeler silindiyse) eşleşmesi eski sürümde kalan
    /// yayındaki öğrencileri yeniden hesaplar. Arka plan işi açılışta çağırır.
    /// </summary>
    public async Task<int> RecomputeStaleAsync(CancellationToken ct)
    {
        var version = CurrentVersion;
        var anyListing = await db.Listings.AsNoTracking().AnyAsync(l => l.Status == ListingStatus.Published, ct);
        if (!anyListing) return 0;
        var published = await db.StudentProfiles.AsNoTracking().Where(s => s.PublishedAt != null).Select(s => s.UserId).ToListAsync(ct);
        var current = await db.MatchResults.AsNoTracking().Where(m => m.EngineVersion == version)
            .Select(m => m.StudentId).Distinct().ToListAsync(ct);
        var stale = await db.MatchResults.AsNoTracking().Where(m => m.EngineVersion != version)
            .Select(m => m.StudentId).Distinct().ToListAsync(ct);
        // Eski sürümde satırı olanlar ve hiç satırı olmayanlar (göç sonrası) yeniden hesaplanır.
        var todo = published.Where(id => stale.Contains(id) || !current.Contains(id)).ToList();
        foreach (var id in todo)
        {
            ct.ThrowIfCancellationRequested();
            await RecomputeForStudentAsync(id);
        }
        if (todo.Count > 0) log.LogInformation("Eşleşmeler yeniden hesaplandı: {Count} öğrenci, sürüm {Version}", todo.Count, version);
        return todo.Count;
    }

    /// <summary>Kullanım olayı (açma, kaydetme, başvuru, kabul). Kişisel veri içermez.</summary>
    public async Task LogAsync(Guid studentId, Guid listingId, MatchEventKind kind, int? rank = null)
    {
        db.MatchEvents.Add(await NewEventAsync(studentId, listingId, kind, rank));
        await db.SaveChangesAsync();
    }

    /// <summary>Öneri listesinde gösterilen ilanlar, sıralarıyla (1'den başlar).</summary>
    /// <summary>Kaydedilmemiş olay; o anki uyum etiketi saklanan eşleşmeden doldurulur.</summary>
    public async Task<MatchEvent> NewEventAsync(Guid studentId, Guid listingId, MatchEventKind kind, int? rank = null)
    {
        var version = CurrentVersion;
        var band = await db.MatchResults.AsNoTracking()
            .Where(m => m.StudentId == studentId && m.ListingId == listingId && m.EngineVersion == version)
            .Select(m => (int?)m.Band).FirstOrDefaultAsync();
        return new MatchEvent { StudentId = studentId, ListingId = listingId, Kind = kind, Rank = rank, Band = band, EngineVersion = version };
    }

    /// <summary>Öğrencinin ilanlara verdiği güncel geri bildirim (yalnızca Liked ya da Disliked; geri alınanlar yok).</summary>
    public async Task<Dictionary<Guid, MatchEventKind>> FeedbackAsync(Guid studentId)
    {
        var rows = await db.MatchEvents.AsNoTracking()
            .Where(e => e.StudentId == studentId && (e.Kind == MatchEventKind.Liked || e.Kind == MatchEventKind.Disliked || e.Kind == MatchEventKind.FeedbackCleared))
            .Select(e => new { e.ListingId, e.Kind, e.Id }).ToListAsync();
        return rows.GroupBy(r => r.ListingId)
            .Select(g => g.OrderByDescending(r => r.Id).First())
            .Where(r => r.Kind != MatchEventKind.FeedbackCleared)
            .ToDictionary(r => r.ListingId, r => r.Kind);
    }

    /// <summary>Açık geri bildirimi olay olarak yazar (geçmiş silinmez; değerlendirme için hepsi saklanır).</summary>
    public Task SetFeedbackAsync(Guid studentId, Guid listingId, MatchEventKind kind) =>
        kind is MatchEventKind.Liked or MatchEventKind.Disliked or MatchEventKind.FeedbackCleared
            ? LogAsync(studentId, listingId, kind)
            : throw new ArgumentOutOfRangeException(nameof(kind));

    public async Task LogShownAsync(Guid studentId, IReadOnlyList<Guid> listingIds, int firstRank)
    {
        var version = CurrentVersion;
        var bands = await db.MatchResults.AsNoTracking()
            .Where(m => m.StudentId == studentId && listingIds.Contains(m.ListingId) && m.EngineVersion == version)
            .ToDictionaryAsync(m => m.ListingId, m => m.Band);
        for (var i = 0; i < listingIds.Count; i++)
            db.MatchEvents.Add(new MatchEvent { StudentId = studentId, ListingId = listingIds[i], Kind = MatchEventKind.Shown, Rank = firstRank + i, Band = bands.TryGetValue(listingIds[i], out var b) ? b : null, EngineVersion = version });
        await db.SaveChangesAsync();
    }

    private static MatchResult ToRow(Guid studentId, Guid listingId, FitReport report, string version) => new()
    {
        StudentId = studentId,
        ListingId = listingId,
        Score = report.Score,
        Band = report.Band,
        Reasons = report.Strengths.ToList(),
        Report = report,
        EngineVersion = version,
        ComputedAt = DateTimeOffset.UtcNow,
    };
}
