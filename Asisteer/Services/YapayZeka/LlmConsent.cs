using Asisteer.Data;
using Microsoft.EntityFrameworkCore;

namespace Asisteer.Services;

/// <summary>Bir model çağrısı için onay kararı.</summary>
/// <param name="Allowed">Çağrı yapılabilir mi?</param>
/// <param name="ShouldStore">Formdaki onay kutusundan yeni onay doğdu; kaydedilmeli.</param>
public readonly record struct ConsentDecision(bool Allowed, bool ShouldStore);

/// <summary>
/// Öğrencinin yapay zekâ ile işleme için açık rızası tek yerden yönetilir. Onay yoksa CV okuma, ilan özeti,
/// akademisyenin uyum yazısı ve öneri sıralaması modele gitmez; kural tabanlı eşleşme çalışmaya devam eder.
/// </summary>
public static class LlmConsent
{
    public const string FormValue = "evet";

    /// <summary>Kayıtlı onay varsa serbest; yoksa yalnızca bu istekteki işaretli kutu onay sayılır.</summary>
    public static ConsentDecision Decide(bool stored, string? formValue)
    {
        if (stored) return new(true, false);
        return formValue == FormValue ? new(true, true) : new(false, false);
    }

    public static Task<bool> HasAsync(AppDbContext db, Guid studentId, CancellationToken ct = default)
        => db.Users.AsNoTracking().AnyAsync(u => u.Id == studentId && u.LlmConsentAt != null, ct);

    public static async Task GrantAsync(AppDbContext db, Guid studentId, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == studentId, ct);
        if (user is null || user.LlmConsentAt is not null) return;
        user.LlmConsentAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Onayı geri alır ve onaya dayanan, modelle üretilmiş özetleri siler. Eşleşme sırası çağıran tarafta yenilenir.</summary>
    public static async Task WithdrawAsync(AppDbContext db, Guid studentId, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == studentId, ct);
        if (user is not null) user.LlmConsentAt = null;
        var summaries = await db.ListingSummaries.Where(s => s.StudentId == studentId).ToListAsync(ct);
        db.ListingSummaries.RemoveRange(summaries);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Formdan veya kayıttan gelen karar uygulanır: yeni onay varsa saklanır. Çağrı serbest mi döner.</summary>
    public static async Task<bool> EnsureAsync(AppDbContext db, Guid studentId, string? formValue, CancellationToken ct = default)
    {
        var decision = Decide(await HasAsync(db, studentId, ct), formValue);
        if (decision.ShouldStore) await GrantAsync(db, studentId, ct);
        return decision.Allowed;
    }
}
