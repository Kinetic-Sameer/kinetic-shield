using System.Net;
using System.Net.Http.Headers;
using KineticShield.Application.Auth;
using KineticShield.Domain.Users;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace KineticShield.Api.Tests.Security;

/// <summary>
/// The policies and token checks, on endpoints that exist only here. The API has no endpoint
/// for a single role yet. Needs no database, because a token is checked without one.
/// </summary>
public sealed class AuthorizationTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseTestSigningKey()
            .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1")
            .ConfigureServices(services => services.AddSingleton<IStartupFilter, TestEndpoints>()));

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Theory]
    [InlineData(Roles.Owner, Roles.Auditor, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Admin, Roles.Auditor, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Auditor, Roles.Auditor, HttpStatusCode.OK)]
    [InlineData(Roles.Auditor, Roles.Owner, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Owner, Roles.Owner, HttpStatusCode.OK)]
    [InlineData(Roles.Auditor, Roles.Admin, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Admin, Roles.Admin, HttpStatusCode.OK)]
    public async Task Each_policy_lets_in_only_its_own_role(string role, string policy, HttpStatusCode expected)
    {
        using var response = await GetAsync($"/test/{policy}", IssueToken(role));

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Forbidden)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task An_endpoint_that_says_nothing_about_access_needs_a_signed_in_user()
    {
        using var anonymous = await GetAsync("/test/unmarked", token: null);
        using var signedIn = await GetAsync("/test/unmarked", IssueToken(Roles.Owner));

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal("application/problem+json", anonymous.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("other key")]
    [InlineData("other audience")]
    [InlineData("other algorithm")]
    [InlineData("unsigned")]
    public async Task A_bad_token_gets_401(string problem)
    {
        using var response = await GetAsync($"/test/{Roles.Auditor}", CreateToken(problem));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        // Says that a token is needed, and not what was wrong with this one.
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task A_token_made_by_this_test_works_when_nothing_is_wrong_with_it()
    {
        using var response = await GetAsync($"/test/{Roles.Auditor}", CreateToken("nothing"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpResponseMessage> GetAsync(string path, string? token)
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
        return await client.GetAsync(new Uri(path, UriKind.Relative));
    }

    private string IssueToken(string role) => _factory.Services.GetRequiredService<IAccessTokenIssuer>()
        .Issue(new SignedInUser(Guid.NewGuid(), "user@example.com", "Test", [role], DateTimeOffset.UtcNow))
        .Value;

    private static string CreateToken(string problem)
    {
        var (key, algorithm) = problem switch
        {
            "other key" => (new byte[32], SecurityAlgorithms.HmacSha256),
            // HMAC pads keys with zeros, so this is the right key. Only the algorithm is wrong.
            "other algorithm" => ([.. TestSigningKey.Bytes, .. new byte[32]], SecurityAlgorithms.HmacSha512),
            _ => (TestSigningKey.Bytes, SecurityAlgorithms.HmacSha256),
        };
        var issued = DateTime.UtcNow.AddMinutes(-20);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "kinetic-shield",
            Audience = problem == "other audience" ? "another-api" : "kinetic-shield-api",
            IssuedAt = issued,
            NotBefore = issued,
            Expires = issued.AddMinutes(problem == "expired" ? 15 : 30),
            SigningCredentials = problem == "unsigned" ? null : new SigningCredentials(new SymmetricSecurityKey(key), algorithm),
            Claims = new Dictionary<string, object> { ["sub"] = Guid.NewGuid().ToString(), ["roles"] = Roles.Auditor },
        });
    }

    /// <summary>Adds endpoints that go through the API's real middleware.</summary>
    private sealed class TestEndpoints : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Picks the endpoint before the API's middleware runs. The API then authorises and runs it like its own.
            app.UseRouting();
            next(app);
            app.UseEndpoints(routes =>
            {
                foreach (var role in (string[])[Roles.Admin, Roles.Auditor, Roles.Owner])
                {
                    routes.MapGet($"/test/{role}", () => "ok").RequireAuthorization(role);
                }

                routes.MapGet("/test/unmarked", () => "ok");
            });
        };
    }
}
