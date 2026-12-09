namespace MyKids.Api.Infrastructure.Data;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending EF Core migrations when the app starts.</summary>
    public bool MigrateOnStartup { get; init; }

    /// <summary>Insert demo users and products when the app starts (skipped if they already exist).</summary>
    public bool SeedOnStartup { get; init; }
}
