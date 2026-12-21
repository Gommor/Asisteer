using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Asisteer.Services;

/// <summary>
/// Profil yayınından sonraki eşleşme hesabını arka plana alır: dil modeli birkaç saniyeden (ilan vektörleri hazırsa)
/// birkaç dakikaya (sunucu yeni açıldıysa) sürebilir; öğrenci bu sürede dönen bir sayfa beklemesin, paneline geçsin.
/// Panel hesap bitene kadar "uygun ilanların hesaplanıyor" der ve kendini yeniler. Site tek sunucuda çalışır.
/// </summary>
public sealed class MatchQueue
{
    private readonly Channel<Guid> channel = Channel.CreateUnbounded<Guid>();
    private readonly ConcurrentDictionary<Guid, byte> pending = new();

    public void Enqueue(Guid studentId)
    {
        if (pending.TryAdd(studentId, 0)) channel.Writer.TryWrite(studentId);
    }

    public bool IsPending(Guid studentId) => pending.ContainsKey(studentId);

    internal ChannelReader<Guid> Reader => channel.Reader;

    internal void Done(Guid studentId) => pending.TryRemove(studentId, out _);
}

public sealed class MatchQueueWorker(MatchQueue queue, IServiceScopeFactory scopes, ILogger<MatchQueueWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await foreach (var id in queue.Reader.ReadAllAsync(stop))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<MatchService>().RecomputeForStudentAsync(id);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Profil yayınından sonraki eşleşme hesabı hata verdi.");
            }
            finally
            {
                queue.Done(id);
            }
        }
    }
}
