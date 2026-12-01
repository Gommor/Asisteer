using System.Collections.Concurrent;

namespace Asisteer.Services;

/// <summary>
/// Kullanıcı başına kayan pencereli istek sınırı. Model çağrıları ücretsiz kotadan ve kullanıcının verisinden
/// harcadığı için tekrar tekrar basılan düğmeler ve otomatik denemeler sınırlandırılır.
/// Bellek içidir: uygulama yeniden başlayınca sıfırlanır ve birden çok sunucuda paylaşılmaz (belgelenmiş sınır).
/// </summary>
public sealed class LlmThrottle
{
    public const int DefaultLimit = 8;
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);

    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> _calls = new();

    public LlmThrottle() : this(DefaultLimit, DefaultWindow, TimeProvider.System) { }

    public LlmThrottle(int limit, TimeSpan window, TimeProvider time)
    {
        _limit = limit;
        _window = window;
        _time = time;
    }

    /// <summary>İstek hakkı varsa kullanır ve true döner; yoksa false ve ne kadar beklenmesi gerektiğini verir.</summary>
    public bool TryAcquire(Guid userId, out TimeSpan retryAfter)
    {
        var now = _time.GetUtcNow();
        var queue = _calls.GetOrAdd(userId, _ => new Queue<DateTimeOffset>());
        lock (queue)
        {
            while (queue.Count > 0 && now - queue.Peek() >= _window) queue.Dequeue();
            if (queue.Count >= _limit)
            {
                retryAfter = _window - (now - queue.Peek());
                return false;
            }
            queue.Enqueue(now);
            retryAfter = TimeSpan.Zero;
        }
        if (_calls.Count > 5000) Purge(now);
        return true;
    }

    /// <summary>Kullanıcıya gösterilen bekleme cümlesi.</summary>
    public static string Message(TimeSpan retryAfter)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalMinutes));
        return $"Kısa sürede çok fazla yapay zekâ isteği yaptın. {minutes} dakika sonra tekrar dene.";
    }

    private void Purge(DateTimeOffset now)
    {
        foreach (var (id, queue) in _calls)
        {
            bool stale;
            lock (queue) stale = queue.Count == 0 || now - queue.Peek() >= _window && now - queue.Last() >= _window;
            if (stale) _calls.TryRemove(id, out _);
        }
    }
}
