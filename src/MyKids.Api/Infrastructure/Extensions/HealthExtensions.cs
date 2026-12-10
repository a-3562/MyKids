using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MyKids.Api.Infrastructure.Data;

namespace MyKids.Api.Infrastructure.Extensions;

public static class HealthExtensions
{
    private static readonly string[] LiveTags = ["live"];
    private static readonly string[] ReadyTags = ["ready"];

    public static IServiceCollection AddHealthChecksEndpoints(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: LiveTags)
            .AddDbContextCheck<AppDbContext>("database", tags: ReadyTags);

        return services;
    }

    /// <summary>
    /// Maps /health/live (process only) and /health/ready (SQL Server).
    /// Both are public and skipped by the global rate limiter so probes never get 429.
    /// </summary>
    public static WebApplication MapHealthCheckEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("live")
            })
            .AllowAnonymous()
            .DisableRateLimiting();

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready")
            })
            .AllowAnonymous()
            .DisableRateLimiting();

        return app;
    }
}
