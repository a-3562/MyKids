using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MyKids.Api.Infrastructure.Data;

public static class DatabaseInitializer
{
    /// <summary>
    /// Applies migrations and seeds demo data, depending on <see cref="DatabaseOptions"/>.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.MigrateOnStartup && !options.SeedOnStartup)
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<AppDbContext>>();

        if (options.MigrateOnStartup)
        {
            logger.LogInformation("Applying database migrations");
            await services.GetRequiredService<AppDbContext>().Database.MigrateAsync(app.Lifetime.ApplicationStopping);
        }

        if (options.SeedOnStartup)
        {
            await services.GetRequiredService<DbSeeder>().SeedAsync(app.Lifetime.ApplicationStopping);
        }
    }
}
