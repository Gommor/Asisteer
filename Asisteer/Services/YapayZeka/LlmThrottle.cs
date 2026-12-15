using System.Collections.Concurrent;

namespace Asisteer.Services;

/// <summary>
/// Kullanıcı başına kayan pencereli istek sınırı. Model çağrıları ücretsiz kotadan ve kullanıcının verisinden
/// harcadığı için tekrar tekrar basılan düğmeler ve otomatik denemeler sınırlandırılır.
/// Uygulamada sayaç veritabanında tutulur (<see cref="ILlmCallStore"/>): yeniden başlatma sınırı sıfırlamaz.
/// Depo verilmezse (testler) bellek içi çalışır.
/// </summary>
public sealed class LlmThrottle
{
    public const int DefaultLimit = 8;
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromMinutes(10);

    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> _calls = new();
    private readonly ILlmCallStore? _store;

    public LlmThrottle() : this(DefaultLimit, DefaultWindow, TimeProvider.System) { }

    public LlmThrottle(ILlmCallStore store) : this(DefaultLimit, DefaultWindow, TimeProvider.System, store) { }

    public LlmThrottle(int limit, TimeSpan window, TimeProvider time, ILlmCallStore? store = null)
    {
        _limit = limit;
        _window = window;
        _time = time;
        _store = store;
    }

    /// <summary>İstek hakkı varsa kullanır ve true döner; yoksa false ve ne kadar beklenmesi gerektiğini verir.</summary>
    public bool TryAcquire(Guid userId, out TimeSpan retryAfter)
    {
        var now = _time.GetUtcNow();
        if (_store is not null)
        {
            // Aynı kullanıcının eşzamanlı istekleri sırayla sayılsın.
            lock (_calls.GetOrAdd(userId, _ => new Queue<DateTimeOffset>()))
            {
                var recent = _store.Recent(userId, now - _window);
                if (recent.Count >= _limit)
                {
                    retryAfter = _window - (now - recent.Min());
                    return false;
                }
                _store.Add(userId, now);
                retryAfter = TimeSpan.Zero;
                return true;
            }
        }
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
