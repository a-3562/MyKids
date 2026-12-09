using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Infrastructure.Auth;

public interface ICurrentUser
{
    /// <summary>The authenticated user's id. Only use on endpoints that require authentication.</summary>
    Guid Id { get; }

    bool IsAdmin { get; }
}

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid Id =>
        Guid.TryParse(httpContextAccessor.HttpContext?.User.FindFirst(AuthClaims.UserId)?.Value, out var id)
            ? id
            : throw new InvalidOperationException("No authenticated user on this request.");

    public bool IsAdmin => httpContextAccessor.HttpContext?.User.IsInRole(nameof(UserRole.Admin)) ?? false;
}
