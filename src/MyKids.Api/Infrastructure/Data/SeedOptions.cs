using System.ComponentModel.DataAnnotations;

namespace MyKids.Api.Infrastructure.Data;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    [Required]
    [EmailAddress]
    public string AdminEmail { get; init; } = "admin@mykids.local";

    [Required]
    [MinLength(8)]
    public string AdminPassword { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string CustomerPassword { get; init; } = string.Empty;
}
