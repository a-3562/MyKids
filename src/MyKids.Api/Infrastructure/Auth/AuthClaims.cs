using Microsoft.IdentityModel.JsonWebTokens;

namespace MyKids.Api.Infrastructure.Auth;

/// <summary>Short JWT claim names used in tokens and when reading the current user.</summary>
public static class AuthClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;

    public const string Role = "role";
}
