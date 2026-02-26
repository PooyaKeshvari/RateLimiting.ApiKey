using System.Collections.Concurrent;
using System.Threading;

namespace RateLimiting.ApiKey.Application.Services;

public sealed class InMemoryRequestUsageTracker : IRequestUsageTracker
{
    private readonly ConcurrentDictionary<string, ClientUsageBucket> _clients = new();

    public void Track(string clientId, string requestPath)
    {
        var normalizedClientId = string.IsNullOrWhiteSpace(clientId) ? "unknown" : clientId.Trim();
        var normalizedPath = string.IsNullOrWhiteSpace(requestPath) ? "/" : requestPath.Trim().ToLowerInvariant();

        var bucket = _clients.GetOrAdd(normalizedClientId, _ => new ClientUsageBucket());
        bucket.TrackPath(normalizedPath);
    }

    public UsageSnapshot GetSnapshot(string clientId, int top)
    {
        var normalizedClientId = string.IsNullOrWhiteSpace(clientId) ? "unknown" : clientId.Trim();
        if (!_clients.TryGetValue(normalizedClientId, out var bucket))
        {
            return new UsageSnapshot
            {
                ClientId = normalizedClientId,
                LastSeenUtc = DateTimeOffset.MinValue
            };
        }

        return bucket.ToSnapshot(normalizedClientId, top);
    }

    private sealed class ClientUsageBucket
    {
        private readonly ConcurrentDictionary<string, int> _pathCounts = new();
        private int _totalRequests;
        private long _lastSeenUnixSeconds;

        public void TrackPath(string path)
        {
            _pathCounts.AddOrUpdate(path, 1, (_, count) => count + 1);
            Interlocked.Increment(ref _totalRequests);
            Interlocked.Exchange(ref _lastSeenUnixSeconds, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        public UsageSnapshot ToSnapshot(string clientId, int top)
        {
            var take = Math.Clamp(top, 1, 20);
            var topPaths = _pathCounts
                .Select(pair => new EndpointUsageItem
                {
                    Path = pair.Key,
                    Count = pair.Value
                })
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.Path, StringComparer.Ordinal)
                .Take(take)
                .ToList();

            var lastSeen = Interlocked.Read(ref _lastSeenUnixSeconds);

            return new UsageSnapshot
            {
                ClientId = clientId,
                TotalRequests = _totalRequests,
                LastSeenUtc = lastSeen == 0
                    ? DateTimeOffset.MinValue
                    : DateTimeOffset.FromUnixTimeSeconds(lastSeen),
                TopEndpoints = topPaths
            };
        }
    }
}
