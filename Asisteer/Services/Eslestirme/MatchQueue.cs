using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Asisteer.Services;

/// <summary>
/// Profil yayınından sonraki eşleşme hesabını arka plana alır: dil modeli birkaç saniyeden (ilan vektörleri hazırsa)
/// birkaç dakikaya (sunucu yeni açıldıysa) sürebilir; öğrenci bu sürede dönen bir sayfa beklemesin, paneline geçsin.
/// Panel hesap bitene kadar "uygun ilanların hesaplanıyor" der ve kendini yeniler. Site tek sunucuda çalışır.
/// Hesap sürerken profil yeniden kaydedilirse istek atılmaz: hesap bitince son profille bir kez daha yapılır.
/// </summary>
public sealed class MatchQueue
{
    private readonly Channel<Guid> channel = Channel.CreateUnbounded<Guid>();
    // Öğrenci başına istek sayacı: işçi hesaptan önce okur; bittiğinde sayaç değiştiyse yeni bir kayıt gelmiştir.
    private readonly ConcurrentDictionary<Guid, int> pending = new();

    public void Enqueue(Guid studentId)
    {
        var first = false;
        pending.AddOrUpdate(studentId, _ => { first = true; return 1; }, (_, n) => n + 1);
        if (first) channel.Writer.TryWrite(studentId);
    }

    public bool IsPending(Guid studentId) => pending.ContainsKey(studentId);

    internal ChannelReader<Guid> Reader => channel.Reader;

    internal int Requests(Guid studentId) => pending.TryGetValue(studentId, out var n) ? n : 0;

    /// <summary>Hesap bitti: arada yeni istek yoksa kuyruktan çıkar ve true döner; varsa false (yeniden hesaplanmalı).</summary>
    internal bool Done(Guid studentId, int seen) => pending.TryRemove(new KeyValuePair<Guid, int>(studentId, seen));

    internal void Drop(Guid studentId) => pending.TryRemove(studentId, out _);
}

public sealed class MatchQueueWorker(MatchQueue queue, IServiceScopeFactory scopes, ILogger<MatchQueueWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await foreach (var id in queue.Reader.ReadAllAsync(stop))
        {
            try
            {
                int seen;
                do
                {
                    seen = queue.Requests(id);
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<MatchService>().RecomputeForStudentAsync(id);
                }
                while (!queue.Done(id, seen));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Profil yayınından sonraki eşleşme hesabı hata verdi.");
                queue.Drop(id);
            }
        }
    }
}
