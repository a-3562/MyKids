namespace MyKids.Api.Infrastructure.Http;

public static class RateLimitPolicies
{
    /// <summary>Stricter per-IP limit for login and register, to slow down password guessing.</summary>
    public const string Auth = "auth";
}
