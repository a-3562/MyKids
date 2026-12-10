using Microsoft.EntityFrameworkCore;
using MyKids.Api.Domain.Entities;
using MyKids.Api.Domain.Enums;
using MyKids.Api.Domain.Exceptions;
using MyKids.Api.Infrastructure.Auth;
using MyKids.Api.Infrastructure.Data;

namespace MyKids.Api.Features.Auth;

public sealed class AuthService(AppDbContext db, IPasswordHasher passwordHasher, IJwtTokenService tokenService)
{
    // Verified against when the email is unknown, so a login takes the same time either way
    // and response timing does not reveal which emails are registered.
    private static readonly Lazy<string> DummyHash = new(() => BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString(), 12));

    /// <summary>Creates the account only. The client must call login to get a token.</summary>
    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);

        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        // New accounts are always customers; admins only come from seed data.
        var user = User.Create(email, passwordHasher.Hash(request.Password), request.FullName, UserRole.Customer);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            throw new ConflictException("An account with this email already exists.");
        }

        return new UserResponse(user.Id, user.Email, user.FullName, user.Role);
    }

    /// <returns>The token, or <c>null</c> when the email or password is wrong.</returns>
    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        var passwordValid = passwordHasher.Verify(request.Password, user?.PasswordHash ?? DummyHash.Value);

        return user is not null && passwordValid ? CreateResponse(user) : null;
    }

    public async Task<UserResponse> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserResponse(u.Id, u.Email, u.FullName, u.Role))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("User", userId);
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = tokenService.CreateToken(user);
        return new AuthResponse(token, "Bearer", expiresAt, new UserResponse(user.Id, user.Email, user.FullName, user.Role));
    }
}
