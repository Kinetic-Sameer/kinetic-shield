using System.Net;
using System.Net.Http.Json;
using System.Text;
using KineticShield.Api.Auth;
using KineticShield.Domain.Users;
using KineticShield.Infrastructure.Identity;
using KineticShield.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace KineticShield.Api.Tests.Auth;

/// <summary>Rotation, reuse detection and logout, against a real PostgreSQL database.</summary>
public sealed class RefreshTokenTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task Login_sets_a_cookie_that_scripts_and_other_sites_cannot_use()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();

        using var response = await LoginAsync(client, user);

        var cookie = ReadCookie(response);
        Assert.Equal("ks_refresh", cookie.Name.ToString());
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/api/v1/auth", cookie.Path.ToString());
        Assert.InRange(cookie.Expires!.Value, DateTimeOffset.UtcNow.AddDays(13), DateTimeOffset.UtcNow.AddDays(14));
        Assert.DoesNotContain(cookie.Value.ToString(), await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_database_holds_no_usable_token()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        var token = await LoginAndReadTokenAsync(client, user);

        var session = Assert.Single(await SessionsAsync(user));

        Assert.Equal(32, session.TokenHash.Length);
        Assert.DoesNotContain(token.Split('.')[1], Encoding.Latin1.GetString(session.TokenHash), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refresh_returns_a_new_access_token_and_a_new_refresh_token()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        using var login = await LoginAsync(client, user);
        var first = ReadCookie(login);

        using var refresh = await PostAsync(client, AuthEndpoints.RefreshPath, first.Value.ToString());

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        Assert.True(refresh.Headers.CacheControl?.NoStore);
        var second = ReadCookie(refresh);
        Assert.NotEqual(first.Value, second.Value);
        // Refreshing does not extend the sign-in.
        Assert.Equal(first.Expires, second.Expires);
        var before = await login.Content.ReadFromJsonAsync<TokenResponse>();
        var after = await refresh.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotEqual(before!.AccessToken, after!.AccessToken);
        Assert.Equal(user.Id, after.User.Id);
    }

    [Fact]
    public async Task Refresh_picks_up_a_changed_role()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        var token = await LoginAndReadTokenAsync(client, user);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var stored = await users.FindByIdAsync(user.Id.ToString());
            Assert.True((await users.AddToRoleAsync(stored!, Roles.Admin)).Succeeded);
        }

        using var refresh = await PostAsync(client, AuthEndpoints.RefreshPath, token);

        var body = await refresh.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.Equal([Roles.Admin, Roles.Auditor], body!.User.Roles.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(AuthEndpoints.RefreshPath)]
    [InlineData(AuthEndpoints.LogoutPath)]
    public async Task Using_an_old_token_revokes_the_whole_family(string path)
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        var otherFamily = await LoginAndReadTokenAsync(client, user);
        var first = await LoginAndReadTokenAsync(client, user);
        var second = await RefreshAndReadTokenAsync(client, first);
        var third = await RefreshAndReadTokenAsync(client, second);

        using var reuse = await PostAsync(client, path, first);
        using var current = await PostAsync(client, AuthEndpoints.RefreshPath, third);
        using var other = await PostAsync(client, AuthEndpoints.RefreshPath, otherFamily);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, current.StatusCode);
        // The user's other sign-ins, such as on their phone, are left alone.
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task Two_requests_at_once_cannot_both_use_one_token()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        var token = await LoginAndReadTokenAsync(client, user);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => PostAsync(client, AuthEndpoints.RefreshPath, token)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.NotNull(Assert.Single(await SessionsAsync(user)).RevokedAt);
    }

    [Fact]
    public async Task Logout_revokes_the_token_and_clears_the_cookie()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        var token = await LoginAndReadTokenAsync(client, user);

        using var logout = await PostAsync(client, AuthEndpoints.LogoutPath, token);
        using var refresh = await PostAsync(client, AuthEndpoints.RefreshPath, token);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        AssertCleared(logout);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_does_not_work_and_the_next_login_deletes_it()
    {
        var user = await factory.AddAuditorAsync();
        using var client = CreateClient();
        var token = await LoginAndReadTokenAsync(client, user);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<RefreshSession>()
                .Where(session => session.UserId == user.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(session => session.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        }

        using var refresh = await PostAsync(client, AuthEndpoints.RefreshPath, token);
        await LoginAndReadTokenAsync(client, user);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.True(Assert.Single(await SessionsAsync(user)).ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Theory]
    [InlineData(AuthEndpoints.RefreshPath, null)]
    [InlineData(AuthEndpoints.LogoutPath, null)]
    [InlineData(AuthEndpoints.RefreshPath, "nonsense")]
    [InlineData(AuthEndpoints.LogoutPath, "nonsense")]
    [InlineData(AuthEndpoints.RefreshPath, "0123456789abcdef0123456789abcdef.unknown")]
    public async Task A_missing_or_unknown_token_gets_401_and_clears_the_cookie(string path, string? token)
    {
        using var client = CreateClient();

        using var response = await PostAsync(client, path, token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        AssertCleared(response);
    }

    /// <summary>Does not store cookies, so that each test chooses which token to send, including old ones.</summary>
    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, AppUser user) =>
        client.PostAsJsonAsync(
            new Uri(AuthEndpoints.LoginPath, UriKind.Relative),
            new LoginRequest(user.Email!, TestUsers.Password));

    private static async Task<string> LoginAndReadTokenAsync(HttpClient client, AppUser user)
    {
        using var response = await LoginAsync(client, user);
        return ReadCookie(response).Value.ToString();
    }

    private static async Task<string> RefreshAndReadTokenAsync(HttpClient client, string token)
    {
        using var response = await PostAsync(client, AuthEndpoints.RefreshPath, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return ReadCookie(response).Value.ToString();
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative));
        if (token is not null)
        {
            request.Headers.Add(HeaderNames.Cookie, $"ks_refresh={token}");
        }

        return await client.SendAsync(request);
    }

    private static SetCookieHeaderValue ReadCookie(HttpResponseMessage response) =>
        SetCookieHeaderValue.Parse(Assert.Single(response.Headers.GetValues(HeaderNames.SetCookie)));

    private static void AssertCleared(HttpResponseMessage response)
    {
        var cookie = ReadCookie(response);
        Assert.Equal("", cookie.Value.ToString());
        // A browser only removes a cookie when the path matches too.
        Assert.Equal("/api/v1/auth", cookie.Path.ToString());
        Assert.Equal(DateTimeOffset.UnixEpoch, cookie.Expires);
    }

    private async Task<List<RefreshSession>> SessionsAsync(AppUser user)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<RefreshSession>()
            .AsNoTracking()
            .Where(session => session.UserId == user.Id)
            .ToListAsync();
    }
}
