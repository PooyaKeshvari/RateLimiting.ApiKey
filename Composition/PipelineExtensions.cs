using RateLimiting.ApiKey.Presentation.Middleware;

namespace RateLimiting.ApiKey.Composition;

public static class PipelineExtensions
{
    public static WebApplication UseRateLimitingApi(this WebApplication app)
    {
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.UseRateLimiter();
        app.UseMiddleware<ApiKeyMiddleware>();

        app.MapControllers().RequireRateLimiting(ServiceRegistrationExtensions.RateLimitingPolicyName);
        app.MapGet("/", () => Results.Ok(new { service = "RateLimiting.ApiKey", status = "Running" }));
        app.MapHealthChecks("/health");

        return app;
    }
}
