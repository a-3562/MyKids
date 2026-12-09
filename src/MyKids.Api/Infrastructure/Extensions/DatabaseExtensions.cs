using Microsoft.EntityFrameworkCore;
using MyKids.Api.Infrastructure.Auth;
using MyKids.Api.Infrastructure.Data;
using MyKids.Api.Infrastructure.Data.Interceptors;

namespace MyKids.Api.Infrastructure.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'Default' is not configured.");
        }

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<AuditInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
                sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null));
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditInterceptor>());
        });

        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        // Seed settings are validated when the seeder first reads them, so they are only
        // required in environments that actually seed.
        services.AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName))
            .ValidateDataAnnotations();

        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<DbSeeder>();

        return services;
    }
}
