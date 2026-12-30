using KineticShield.Application.Auth;

namespace KineticShield.Api.Auth;

/// <summary>The refresh token's cookie, as described by RefreshCookie in docs/api/openapi.yaml.</summary>
internal static class RefreshCookie
{
    public const string Name = "ks_refresh";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Set(HttpResponse response, RefreshToken token) =>
        response.Cookies.Append(Name, token.Value, Options(token.ExpiresAt));

    public static void Clear(HttpResponse response) => response.Cookies.Delete(Name, Options());

    private static CookieOptions Options(DateTimeOffset? expires = null) => new()
    {
        // Scripts cannot read it, so an XSS bug cannot steal it.
        HttpOnly = true,
        Secure = true,
        // Other sites cannot make the browser send it, so they cannot refresh or sign out for the user.
        SameSite = SameSiteMode.Strict,
        // Only the auth endpoints need it, so no other request carries it.
        Path = AuthEndpoints.BasePath,
        Expires = expires,
    };
}
