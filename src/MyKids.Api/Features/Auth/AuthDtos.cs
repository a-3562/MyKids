using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Auth;

/// <summary>Creates a customer account.</summary>
/// <example>
/// {
///   "email": "new.customer@example.com",
///   "password": "Customer_Pass@2026",
///   "fullName": "New Customer"
/// }
/// </example>
public sealed record RegisterRequest(string Email, string Password, string FullName);

/// <summary>Credentials for an access token.</summary>
/// <example>
/// {
///   "email": "sara@mykids.local",
///   "password": "Customer_Pass@2026"
/// }
/// </example>
public sealed record LoginRequest(string Email, string Password);

/// <summary>Public account details returned after login or from /auth/me.</summary>
public sealed record UserResponse(Guid Id, string Email, string FullName, UserRole Role);

/// <summary>Access token plus the authenticated user.</summary>
public sealed record AuthResponse(string AccessToken, string TokenType, DateTime ExpiresAt, UserResponse User);
