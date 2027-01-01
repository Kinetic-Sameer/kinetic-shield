using Microsoft.Net.Http.Headers;

namespace KineticShield.Api.Security;

/// <summary>
/// Which other sites may call the API from a browser. None by default, because the web app is served from
/// the same origin. To allow one, list it under Cors:AllowedOrigins.
/// </summary>
public static class CorsSetup
{
    public static IServiceCollection AddKineticShieldCors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        if (origins.Any(origin => origin.Contains('*', StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Cors:AllowedOrigins must list exact origins. Wildcards are not allowed.");
        }

        return services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(origins)
            .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete)
            .WithHeaders(HeaderNames.Authorization, HeaderNames.ContentType, HeaderNames.IfMatch)
            .WithExposedHeaders(HeaderNames.ETag, HeaderNames.Location, HeaderNames.RetryAfter)
            // Lets the browser send the refresh cookie.
            .AllowCredentials()));
    }
}
