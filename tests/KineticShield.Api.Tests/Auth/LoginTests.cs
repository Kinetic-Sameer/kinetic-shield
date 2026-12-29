using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using KineticShield.Api.Auth;
using KineticShield.Domain.Users;
using KineticShield.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace KineticShield.Api.Tests.Auth;

/// <summary>POST /auth/login against a real PostgreSQL database.</summary>
public sealed class LoginTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task Valid_credentials_return_a_signed_token_that_lasts_at_most_15_minutes()
    {
        var user = await AddAuditorAsync();
        using var client = factory.CreateClient();

        using var response = await LoginAsync(client, user.Email!, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(body);
        Assert.Equal("Bearer", body.TokenType);
        Assert.InRange(body.ExpiresIn, 1, 15 * 60);
        Assert.Equal((user.Id, user.Email, "Test Auditor"), (body.User.Id, body.User.Email, body.User.DisplayName));
        Assert.Equal([Roles.Auditor], body.User.Roles);

        var result = await ValidateAsync(body.AccessToken, TestSigningKey.Bytes);
        Assert.True(result.IsValid, result.Exception?.Message);
        var token = (JsonWebToken)result.SecurityToken;
        Assert.Equal(user.Id.ToString(), token.Subject);
        Assert.Equal([Roles.Auditor], token.Claims.Where(claim => claim.Type == "roles").Select(claim => claim.Value));
        Assert.Equal(TimeSpan.FromSeconds(body.ExpiresIn), token.ValidTo - token.IssuedAt);
        Assert.InRange(token.ValidTo, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(15));
    }

    [Fact]
    public async Task The_token_does_not_validate_with_another_key()
    {
        var user = await AddAuditorAsync();
        using var client = factory.CreateClient();
        using var response = await LoginAsync(client, user.Email!, Password);
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>();

        var result = await ValidateAsync(body!.AccessToken, new byte[32]);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task The_token_holds_no_name_or_email()
    {
        var user = await AddAuditorAsync();
        using var client = factory.CreateClient();
        using var response = await LoginAsync(client, user.Email!, Password);
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>();

        var claims = new JsonWebToken(body!.AccessToken).Claims.Select(claim => claim.Type);

        Assert.Equal(["aud", "exp", "iat", "iss", "jti", "nbf", "roles", "sub"], claims.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Unknown_user_and_wrong_password_get_the_same_401()
    {
        var user = await AddAuditorAsync();
        using var client = factory.CreateClient();

        using var wrongPassword = await LoginAsync(client, user.Email!, "not the right password");
        using var unknownUser = await LoginAsync(client, $"{Guid.NewGuid()}@example.com", Password);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);
        Assert.Equal("application/problem+json", wrongPassword.Content.Headers.ContentType?.MediaType);
        Assert.Equal(await ReadWithoutTraceIdAsync(wrongPassword), await ReadWithoutTraceIdAsync(unknownUser));
    }

    [Theory]
    [InlineData("""{"email":"","password":"x"}""", "email")]
    [InlineData("""{"email":"not-an-email","password":"x"}""", "email")]
    [InlineData("""{"email":"nul\u0000@example.com","password":"x"}""", "email")]
    [InlineData("""{"email":"a@example.com","password":""}""", "password")]
    public async Task Invalid_input_returns_400_and_names_the_field(string json, string field)
    {
        using var client = factory.CreateClient();
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(new Uri(AuthEndpoints.LoginPath, UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([field], problem.GetProperty("errors").EnumerateObject().Select(error => error.Name));
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Theory]
    [InlineData("", "Jwt__SigningKey")]
    [InlineData("not base64!", "at least 32 random bytes")]
    [InlineData("dG9vIHNob3J0", "at least 32 random bytes")] // "too short"
    public async Task Startup_stops_when_the_signing_key_is_missing_or_weak(string key, string expected)
    {
        await using var api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1")
            .UseSetting("Jwt:SigningKey", key));

        var error = Assert.Throws<InvalidOperationException>(() => api.Services);

        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
        if (key.Length > 0)
        {
            Assert.DoesNotContain(key, error.Message, StringComparison.Ordinal);
        }
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync(new Uri(AuthEndpoints.LoginPath, UriKind.Relative), new LoginRequest(email, password));

    private static Task<TokenValidationResult> ValidateAsync(string token, byte[] key) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "kinetic-shield",
            ValidAudience = "kinetic-shield-api",
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        });

    /// <summary>The trace ID is different on every request, so leave it out of the comparison.</summary>
    private static async Task<string> ReadWithoutTraceIdAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>();
        Assert.True(problem!.Remove("traceId"));
        return JsonSerializer.Serialize(problem);
    }

    private async Task<AppUser> AddAuditorAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = $"{Guid.NewGuid()}@example.com";
        var user = new AppUser { UserName = email, Email = email, DisplayName = "Test Auditor" };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, Roles.Auditor)).Succeeded);
        return user;
    }
}
