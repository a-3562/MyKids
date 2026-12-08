using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Domain.Entities;

public class User : IAuditable
{
    private User()
    {
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static User Create(string email, string passwordHash, string fullName, UserRole role)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = NormalizeEmail(email),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            Role = role
        };
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
