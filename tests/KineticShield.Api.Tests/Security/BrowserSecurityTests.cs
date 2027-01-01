using System.Net;
using KineticShield.Api.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Api.Tests.Security;

/// <summary>Security headers and CORS. Needs no database, because no request here reaches one.</summary>
public sealed class BrowserSecurityTests
{
    private const string WebApp = "https://app.example.com";

    [Theory]
    [InlineData("/no-such-path", HttpStatusCode.NotFound)]
    [InlineData("/throw", HttpStatusCode.InternalServerError)] // The error handler clears headers set before it
    public async Task Every_response_has_the_security_headers(string path, HttpStatusCode expected)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", Header(response, "Content-Security-Policy"));
        Assert.Equal("max-age=31536000; includeSubDomains", Header(response, "Strict-Transport-Security"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
    }

    [Theory]
    [InlineData(WebApp, true)]
    [InlineData("https://evil.example.com", false)]
    [InlineData("http://app.example.com", false)]
    [InlineData("null", false)]
    public async Task Cors_allows_only_the_listed_origin(string origin, bool allowed)
    {
        await using var factory = CreateFactory(WebApp);

        using var response = await PreflightAsync(factory, origin);

        Assert.Equal(allowed ? WebApp : null, Header(response, "Access-Control-Allow-Origin"));
        Assert.Equal(allowed ? "true" : null, Header(response, "Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Cors_allows_no_origin_by_default()
    {
        await using var factory = CreateFactory();

        using var response = await PreflightAsync(factory, WebApp);

        Assert.Null(Header(response, "Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Startup_stops_when_cors_has_a_wildcard()
    {
        await using var factory = CreateFactory("*");

        Assert.Throws<InvalidOperationException>(() => factory.Services);
    }

    private static async Task<HttpResponseMessage> PreflightAsync(WebApplicationFactory<Program> factory, string origin)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, new Uri(AuthEndpoints.LoginPath, UriKind.Relative));
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return await client.SendAsync(request);
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;

    private static WebApplicationFactory<Program> CreateFactory(string? allowedOrigin = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder
                .UseEnvironment("Production")
                .UseTestSigningKey()
                .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1")
                .ConfigureServices(services => services.AddSingleton<IStartupFilter, ThrowingPathFilter>());
            if (allowedOrigin is not null)
            {
                builder.UseSetting("Cors:AllowedOrigins:0", allowedOrigin);
            }
        });

    private sealed class ThrowingPathFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/throw", branch => branch.Run(_ => throw new InvalidOperationException("Test")));
        };
    }
}
