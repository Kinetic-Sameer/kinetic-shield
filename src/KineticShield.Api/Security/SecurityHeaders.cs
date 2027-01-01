namespace KineticShield.Api.Security;

/// <summary>Headers that tell a browser to be stricter with the API's responses.</summary>
public static class SecurityHeaders
{
    /// <summary>The API returns data, not pages, so a browser should load nothing and never show it in a frame.</summary>
    private const string ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

    private const string StrictTransportSecurity = "max-age=31536000; includeSubDomains";

    public static IApplicationBuilder UseSecurityHeaders(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var isDevelopment = app.Environment.IsDevelopment();

        return app.Use((context, next) =>
        {
            // Added just before the response is sent, because the error handler clears headers set earlier.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";

                // The Scalar page is only served in development, and needs its own scripts and styles.
                if (!isDevelopment || !context.Request.Path.StartsWithSegments("/scalar"))
                {
                    headers.ContentSecurityPolicy = ContentSecurityPolicy;
                }

                // Browsers ignore it over HTTP. In development it would force HTTPS on everything on localhost.
                if (!isDevelopment && context.Request.IsHttps)
                {
                    headers.StrictTransportSecurity = StrictTransportSecurity;
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
    }
}
