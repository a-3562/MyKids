using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Auth;

public sealed record RegisterRequest(string Email, string Password, string FullName);

public sealed record LoginRequest(string Email, string Password);

public sealed record UserResponse(Guid Id, string Email, string FullName, UserRole Role);

public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAt, UserResponse User);
