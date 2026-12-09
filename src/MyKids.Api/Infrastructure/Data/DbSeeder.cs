using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyKids.Api.Domain.Entities;
using MyKids.Api.Domain.Enums;
using MyKids.Api.Infrastructure.Auth;

namespace MyKids.Api.Infrastructure.Data;

/// <summary>
/// Inserts demo data. Safe to run on every startup: each set is skipped if it already exists.
/// </summary>
public sealed class DbSeeder(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    IOptions<SeedOptions> seedOptions,
    ILogger<DbSeeder> logger)
{
    private static readonly (string Name, string Category, decimal Price, int Stock, string Description)[] Products =
    [
        ("Last Teddy Bear", "Toys", 24.99m, 1, "Only one left: use it to try two customers buying at the same time."),
        ("Wooden Building Blocks (50 pcs)", "Toys", 19.50m, 40, "Natural wood blocks for ages 2+."),
        ("Remote Control Car", "Toys", 45.00m, 15, "Rechargeable RC car with 2.4 GHz remote."),
        ("Jigsaw Puzzle 100 pcs", "Toys", 9.99m, 60, "Animal-themed puzzle for ages 5+."),
        ("Plush Bunny", "Toys", 14.75m, 25, "Soft, washable plush toy."),
        ("Kids Cotton T-Shirt", "Clothes", 8.99m, 100, "100% cotton, sizes 2-10."),
        ("Winter Jacket", "Clothes", 39.90m, 20, "Water-resistant hooded jacket."),
        ("Rain Boots", "Clothes", 17.25m, 30, "Non-slip rubber boots."),
        ("Pajama Set", "Clothes", 12.50m, 45, "Two-piece cotton pajamas."),
        ("Picture Book: The Little Star", "Books", 6.99m, 80, "Bedtime story picture book."),
        ("First Words Board Book", "Books", 5.49m, 70, "Sturdy board book for toddlers."),
        ("Kids Science Encyclopedia", "Books", 22.00m, 18, "Illustrated science facts for ages 7+."),
        ("School Backpack", "School", 27.99m, 35, "Ergonomic backpack with padded straps."),
        ("Colored Pencils (24)", "School", 4.99m, 150, "Pre-sharpened colored pencils."),
        ("Lunch Box Set", "School", 11.49m, 50, "BPA-free lunch box with bottle.")
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var admin = await SeedUsersAsync(cancellationToken);
        await SeedProductsAsync(admin.Id, cancellationToken);
    }

    private async Task<User> SeedUsersAsync(CancellationToken cancellationToken)
    {
        var options = seedOptions.Value;
        var adminEmail = User.NormalizeEmail(options.AdminEmail);

        var existingAdmin = await db.Users.FirstOrDefaultAsync(u => u.Email == adminEmail, cancellationToken);
        if (existingAdmin is not null)
        {
            logger.LogInformation("Seed users skipped: admin already exists");
            return existingAdmin;
        }

        var admin = User.Create(adminEmail, passwordHasher.Hash(options.AdminPassword), "System Admin", UserRole.Admin);
        var customerHash = passwordHasher.Hash(options.CustomerPassword);

        db.Users.AddRange(
            admin,
            User.Create("sara@mykids.local", customerHash, "Sara Ahmad", UserRole.Customer),
            User.Create("omar@mykids.local", customerHash, "Omar Khalil", UserRole.Customer));

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded admin and 2 customers");
        return admin;
    }

    private async Task SeedProductsAsync(Guid adminId, CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seed products skipped: products already exist");
            return;
        }

        foreach (var (name, category, price, stock, description) in Products)
        {
            var product = Product.Create(name, description, category, price);
            var adjustment = product.AdjustStock(stock, AdjustmentReason.InitialStock, performedBy: adminId);

            db.Products.Add(product);
            db.InventoryAdjustments.Add(adjustment);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Count} products", Products.Length);
    }
}
