using System.Threading.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using MyKids.Api.Infrastructure.Http;

namespace MyKids.Api.Infrastructure.Extensions;

public static class HttpExtensions
{
    public static IServiceCollection AddHttpPolicies(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // API endpoints: 5 requests per minute per client IP.
            // Swagger, OpenAPI and health are excluded so docs stay usable.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (IsExcludedFromRateLimit(context.Request.Path))
                {
                    return RateLimitPartition.GetNoLimiter("docs-and-health");
                }

                return RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => PerMinute(5));
            });

            // Login and register: 5 requests per minute per client IP.
            options.AddPolicy(RateLimitPolicies.Auth, context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => PerMinute(5)));
        });

        services.AddResponseCompression(options =>
        {
            options.Providers.Add<GzipCompressionProvider>();
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Append("application/problem+json");
        });

        return services;
    }

    private static string ClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static bool IsExcludedFromRateLimit(PathString path) =>
        path.StartsWithSegments("/swagger")
        || path.StartsWithSegments("/openapi")
        || path.StartsWithSegments("/health");

    private static FixedWindowRateLimiterOptions PerMinute(int permits) => new()
    {
        PermitLimit = permits,
        Window = TimeSpan.FromMinutes(1)
    };
}
