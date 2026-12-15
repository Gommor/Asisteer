using Asisteer.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Asisteer.Services;

/// <summary>İçerik güvenlik politikası. Satır içi stil özniteliklerine izin verilir; satır içi betik yalnızca tek kullanımlık değerle.</summary>
public static class Csp
{
    public static string Policy(string nonce) => string.Join("; ",
        "default-src 'self'",
        $"script-src 'self' 'nonce-{nonce}'",
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
        "font-src 'self' https://fonts.gstatic.com",
        "img-src 'self' data:",
        "connect-src 'self'",
        "frame-ancestors 'none'",
        "base-uri 'self'",
        "object-src 'none'",
        // Google ve ORCID girişleri yönlendirmeyle başlar; form gönderiminden sonraki yönlendirmeye izin verilmeli.
        "form-action 'self' https://accounts.google.com https://orcid.org https://sandbox.orcid.org");
}

/// <summary>/saglik: veritabanına bağlanılabiliyor mu.</summary>
public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default) =>
        await db.Database.CanConnectAsync(ct) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Veritabanına bağlanılamıyor.");
}
