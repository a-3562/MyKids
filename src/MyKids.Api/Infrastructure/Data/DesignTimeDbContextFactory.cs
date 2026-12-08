using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MyKids.Api.Infrastructure.Data;

/// <summary>
/// Used only by <c>dotnet ef</c> to build the model for migrations; it never opens a connection.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=MyKids;Trusted_Connection=False;")
            .Options;

        return new AppDbContext(options);
    }
}
