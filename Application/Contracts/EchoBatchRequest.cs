namespace RateLimiting.ApiKey.Application.Contracts;

public sealed class EchoBatchRequest
{
    public IReadOnlyList<string> Values { get; set; } = [];
    public bool Uppercase { get; set; }
}
