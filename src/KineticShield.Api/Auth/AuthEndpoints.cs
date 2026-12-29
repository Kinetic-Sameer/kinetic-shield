using System.ComponentModel.DataAnnotations;
using KineticShield.Application.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace KineticShield.Api.Auth;

/// <summary>The Auth endpoints from the OpenAPI contract.</summary>
public static class AuthEndpoints
{
    public const string LoginPath = "/api/v1/auth/login";

    public static IEndpointRouteBuilder MapKineticShieldAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost(LoginPath, Login)
            .WithName("login")
            .WithTags("Auth")
            .WithSummary("Sign in with email and password")
            .ProducesValidationProblem()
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
            return TypedResults.Problem(
                "The email or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        // The token is a credential, so no cache may keep a copy.
        context.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(TokenResponse.From(result));
    }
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
        var (user, token) = result;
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
