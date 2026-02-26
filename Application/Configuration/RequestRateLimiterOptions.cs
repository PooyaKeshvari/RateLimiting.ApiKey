namespace RateLimiting.ApiKey.Application.Configuration;

public sealed class RequestRateLimiterOptions
{
    public const string SectionName = "RateLimiting";

    public int PermitLimit { get; set; } = 5;
    public int WindowSeconds { get; set; } = 10;
}
