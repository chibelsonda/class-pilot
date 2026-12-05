using System.Collections.Concurrent;

namespace ClassPilot.Api.Features.Auth.Services;

public sealed class PasswordResetRateLimiter
{
    private readonly ConcurrentDictionary<string, Bucket> buckets = new(StringComparer.Ordinal);

    public bool TryAcquire(
        IReadOnlyCollection<string> keys,
        int permitLimit,
        TimeSpan window,
        out TimeSpan retryAfter)
    {
        var now = DateTimeOffset.UtcNow;
        var selected = keys.Distinct(StringComparer.Ordinal).ToArray();
        var bucketValues = selected.Select(key => buckets.GetOrAdd(key, _ => new Bucket())).ToArray();

        lock (buckets)
        {
            foreach (var bucket in bucketValues)
            {
                if (now - bucket.StartedAt >= window)
                {
                    bucket.StartedAt = now;
                    bucket.Count = 0;
                }

                if (bucket.Count >= permitLimit)
                {
                    retryAfter = bucket.StartedAt.Add(window) - now;
                    return false;
                }
            }

            foreach (var bucket in bucketValues) bucket.Count++;
        }

        retryAfter = TimeSpan.Zero;
        return true;
    }

    private sealed class Bucket
    {
        public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

        public int Count { get; set; }
    }
}
