using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MyKids.Api.Infrastructure.Auth;
using MyKids.Api.Infrastructure.Http;

namespace MyKids.Api.Features.Auth;

[ApiController]
[Route("auth")]
[Tags("Auth")]
public sealed class AuthController(AuthService authService, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Creates a customer account. Call POST /auth/login afterwards to get a token.</summary>
    /// <response code="201">Account created (no token). Use login next.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="409">Email is already registered.</response>
    /// <response code="429">Too many auth attempts from this IP.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Me), null, user);
    }

    /// <summary>Exchanges email and password for an access token.</summary>
    /// <response code="200">Login succeeded; paste accessToken into Authorize.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="401">Email or password is wrong.</response>
    /// <response code="429">Too many auth attempts from this IP.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, cancellationToken);
        return response is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized", detail: "Invalid email or password.")
            : Ok(response);
    }

    /// <summary>Returns the account of the caller's token.</summary>
    /// <response code="200">The authenticated user.</response>
    /// <response code="401">Missing or invalid token.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<UserResponse> Me(CancellationToken cancellationToken) =>
        await authService.GetUserAsync(currentUser.Id, cancellationToken);
}
