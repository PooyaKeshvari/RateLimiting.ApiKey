using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.OpenApi.Models;
using RateLimiting.ApiKey.Application.Configuration;
using RateLimiting.ApiKey.Application.Services;
using RateLimiting.ApiKey.Presentation.Middleware;

namespace RateLimiting.ApiKey.Composition;

public static class ServiceRegistrationExtensions
{
    public const string RateLimitingPolicyName = "per-ip-fixed";

    public static IServiceCollection AddRateLimitingApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Rate Limiting + API Key",
                Version = "v1",
                Description = "Shows API-key middleware and per-IP fixed-window rate limiting."
            });
        });
        services.AddProblemDetails();
        services.AddHealthChecks();
        services.AddSingleton<IRequestUsageTracker, InMemoryRequestUsageTracker>();

        services.AddOptions<ApiKeyOptions>()
            .Bind(configuration.GetSection(ApiKeyOptions.SectionName))
            .Validate(
                static options => !string.IsNullOrWhiteSpace(options.ApiKey) && options.ApiKey.Length >= 16,
                "Security:ApiKey must be at least 16 characters.")
            .ValidateOnStart();

        services.AddOptions<RequestRateLimiterOptions>()
            .Bind(configuration.GetSection(RequestRateLimiterOptions.SectionName))
            .Validate(static options => options.PermitLimit is > 0 and <= 200, "RateLimiting:PermitLimit must be between 1 and 200.")
            .Validate(static options => options.WindowSeconds is >= 1 and <= 300, "RateLimiting:WindowSeconds must be between 1 and 300.")
            .ValidateOnStart();

        var limiterOptions = configuration
            .GetSection(RequestRateLimiterOptions.SectionName)
            .Get<RequestRateLimiterOptions>() ?? new RequestRateLimiterOptions();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitingPolicyName, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limiterOptions.PermitLimit,
                        Window = TimeSpan.FromSeconds(limiterOptions.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.OnRejected = async (context, token) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    title = "Too Many Requests",
                    status = 429,
                    detail = "Rate limit exceeded. Try again in a few seconds."
                }, cancellationToken: token);
            };
        });

        return services;
    }
}
