using MyKids.Api.Features.Auth;

namespace MyKids.Api.Infrastructure.Extensions;

public static class FeatureExtensions
{
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();

        return services;
    }
}
