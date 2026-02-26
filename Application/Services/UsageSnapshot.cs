namespace RateLimiting.ApiKey.Application.Services;

public sealed class UsageSnapshot
{
    public string ClientId { get; init; } = "unknown";
    public int TotalRequests { get; init; }
    public DateTimeOffset LastSeenUtc { get; init; }
    public IReadOnlyList<EndpointUsageItem> TopEndpoints { get; init; } = Array.Empty<EndpointUsageItem>();
}

public sealed class EndpointUsageItem
{
    public string Path { get; init; } = string.Empty;
    public int Count { get; init; }
}
