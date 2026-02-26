using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using RateLimiting.ApiKey.Application.Services;

namespace RateLimiting.ApiKey.Presentation.Middleware;

public sealed class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ApiKeyOptions _options;
    private readonly IRequestUsageTracker _usageTracker;

    public ApiKeyMiddleware(
        RequestDelegate next,
        IOptions<ApiKeyOptions> options,
        IRequestUsageTracker usageTracker)
    {
        _next = next;
        _options = options.Value;
        _usageTracker = usageTracker;
    }

    public async Task Invoke(HttpContext context)
    {
        if (IsPublicPath(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var providedKey = context.Request.Headers["X-Api-Key"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(providedKey) || !SecureEquals(providedKey, _options.ApiKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Unauthorized",
                status = 401,
                detail = "A valid X-Api-Key header is required."
            });
            return;
        }

        var clientId = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        _usageTracker.Track(clientId, context.Request.Path.Value ?? "/");

        await _next(context);
    }

    private static bool IsPublicPath(PathString path)
    {
        return path == "/" ||
               path.StartsWithSegments("/health") ||
               path.StartsWithSegments("/swagger");
    }

    private static bool SecureEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);

        return leftBytes.Length == rightBytes.Length &&
               CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
