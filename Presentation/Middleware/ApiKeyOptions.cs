namespace RateLimiting.ApiKey.Presentation.Middleware;

public sealed class ApiKeyOptions
{
    public const string SectionName = "Security";
    public string ApiKey { get; set; } = string.Empty;
}
