using Asisteer.Data;

namespace Asisteer.Services;

/// <summary>Yapay zekâ çağrılarının sayacı veritabanında: uygulama yeniden başlasa ya da birden çok kopya çalışsa da sınır korunur.</summary>
public interface ILlmCallStore
{
    IReadOnlyList<DateTimeOffset> Recent(Guid userId, DateTimeOffset since);
    void Add(Guid userId, DateTimeOffset at);
}

public sealed class DbLlmCallStore(IServiceScopeFactory scopes) : ILlmCallStore
{
    public IReadOnlyList<DateTimeOffset> Recent(Guid userId, DateTimeOffset since)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return db.LlmCalls.Where(c => c.UserId == userId && c.At >= since).Select(c => c.At).ToList();
    }

    public void Add(Guid userId, DateTimeOffset at)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.LlmCalls.Add(new LlmCall { UserId = userId, At = at });
        db.SaveChanges();
    }
}
