namespace RateLimiting.ApiKey.Application.Services;

public interface IRequestUsageTracker
{
    void Track(string clientId, string requestPath);
    UsageSnapshot GetSnapshot(string clientId, int top);
}
