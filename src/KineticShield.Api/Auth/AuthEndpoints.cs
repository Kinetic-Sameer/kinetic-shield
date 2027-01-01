using System.ComponentModel.DataAnnotations;
using KineticShield.Api.Security;
using KineticShield.Application.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace KineticShield.Api.Auth;

/// <summary>The Auth endpoints from the OpenAPI contract.</summary>
public static class AuthEndpoints
{
    public const string BasePath = "/api/v1/auth";
    public const string LoginPath = $"{BasePath}/login";
    public const string RefreshPath = $"{BasePath}/refresh";
    public const string LogoutPath = $"{BasePath}/logout";

    /// <summary>The same for a missing, expired, used or unknown token, so the answer gives nothing away.</summary>
    private const string SignInAgain = "Your session has ended. Sign in again.";

    public static IEndpointRouteBuilder MapKineticShieldAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost(LoginPath, Login)
            .WithName("login")
            .WithTags("Auth")
            .WithSummary("Sign in with email and password")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(LoginRateLimit.Policy)
            .AllowAnonymous();

        // Anonymous, because the refresh cookie proves who is calling and the access token may have expired.
        app.MapPost(RefreshPath, Refresh)
            .WithName("refreshToken")
            .WithTags("Auth")
            .WithSummary("Rotate the refresh token and get a new access token")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .AllowAnonymous();

        app.MapPost(LogoutPath, Logout)
            .WithName("logout")
            .WithTags("Auth")
            .WithSummary("Revoke the refresh token")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .AllowAnonymous();
        return app;
    }

    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> Login(
        LoginRequest request,
        SignIn signIn,
        HttpContext context)
    {
        var result = await signIn.ExecuteAsync(request.Email, request.Password);
        if (result is null)
        {
            // One message for both cases, so nobody can use login to find out which emails have an account.
            return Unauthorized("The email or password is incorrect.");
        }

        return SignedIn(context.Response, result);
    }

    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> Refresh(
        RefreshSignIn refreshSignIn,
        HttpContext context)
    {
        var token = RefreshCookie.Read(context.Request);
        var result = token is null ? null : await refreshSignIn.ExecuteAsync(token);
        if (result is null)
        {
            RefreshCookie.Clear(context.Response);
            return Unauthorized(SignInAgain);
        }

        return SignedIn(context.Response, result);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Logout(
        IRefreshTokens refreshTokens,
        HttpContext context)
    {
        var token = RefreshCookie.Read(context.Request);
        var revoked = token is not null && await refreshTokens.RevokeAsync(token);

        // Clear it either way: a cookie that does not work is no use to the browser.
        RefreshCookie.Clear(context.Response);
        return revoked ? TypedResults.NoContent() : Unauthorized(SignInAgain);
    }

    private static Ok<TokenResponse> SignedIn(HttpResponse response, SignInResult result)
    {
        // The tokens are credentials, so no cache may keep a copy.
        response.Headers.CacheControl = "no-store";
        RefreshCookie.Set(response, result.RefreshToken);
        return TypedResults.Ok(TokenResponse.From(result));
    }

    private static ProblemHttpResult Unauthorized(string detail) =>
        TypedResults.Problem(detail, statusCode: StatusCodes.Status401Unauthorized);
}

/// <summary>Matches the LoginRequest schema in docs/api/openapi.yaml.</summary>
public sealed record LoginRequest(
    // Also rejects control characters, which PostgreSQL cannot store and would answer with an error.
    [property: Required, MaxLength(256)]
    [property: RegularExpression(@"[^@\s\p{C}]+@[^@\s\p{C}]+", ErrorMessage = "Must be a valid email address.")]
    string Email,
    [property: Required]
    string Password);

/// <summary>Matches the TokenResponse schema in docs/api/openapi.yaml.</summary>
public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn, UserResponse User)
{
    public static TokenResponse From(SignInResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var (user, token, _) = result;
        return new TokenResponse(
            token.Value,
            "Bearer",
            (int)token.Lifetime.TotalSeconds,
            new UserResponse(user.Id, user.Email, user.DisplayName, user.Roles, user.CreatedAt));
    }
}

/// <summary>Matches the User schema in docs/api/openapi.yaml.</summary>
public sealed record UserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt);
