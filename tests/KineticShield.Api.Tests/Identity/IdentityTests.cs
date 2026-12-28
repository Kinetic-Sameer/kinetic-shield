using KineticShield.Domain.Users;
using KineticShield.Infrastructure.Identity;
using KineticShield.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Api.Tests.Identity;

public sealed class IdentityTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private const string GoodPassword = "correct horse battery";

    [Fact]
    public async Task Migrations_add_the_three_roles()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var names = await database.Roles.Select(role => role.Name!).ToListAsync();

        Assert.Equal([Roles.Admin, Roles.Auditor, Roles.Owner], names.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("aaaabbbbccccdd", false)] // 14 characters
    [InlineData("Aa1!Aa1!", false)] // mixes every kind of character, but is short
    [InlineData("aaaabbbbccccddd", true)] // 15 characters, all lowercase
    [InlineData("pässphrase with spaces and ünicode that runs on for over 64 characters", true)]
    public async Task Passwords_are_judged_by_length_alone(string password, bool accepted)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var result = await users.CreateAsync(NewUser($"{Guid.NewGuid()}@example.com"), password);

        Assert.Equal(accepted, result.Succeeded);
    }

    [Fact]
    public async Task Two_users_cannot_share_an_email_in_different_case()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.True((await users.CreateAsync(NewUser("shared@example.com"), GoodPassword)).Succeeded);

        var result = await users.CreateAsync(NewUser("Shared@Example.com"), GoodPassword);

        Assert.Contains(result.Errors, error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
    }

    [Fact]
    public async Task Startup_adds_the_development_auditor_once_and_then_leaves_it_alone()
    {
        const string email = "seeded@example.com";
        await using (var first = WithSeed(email, GoodPassword))
        {
            _ = first.Services;
        }

        await using var second = WithSeed(email, "a different password");
        await using var scope = second.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var user = await users.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.Equal([Roles.Auditor], await users.GetRolesAsync(user));
        Assert.True(await users.CheckPasswordAsync(user, GoodPassword));
        Assert.DoesNotContain(GoodPassword, user.PasswordHash!, StringComparison.Ordinal);
        Assert.InRange(user.CreatedAt, DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddMinutes(5));
    }

    [Fact]
    public async Task Startup_adds_no_account_when_the_seed_password_is_missing()
    {
        await using var api = WithSeed("nobody@example.com", password: "");
        await using var scope = api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        Assert.Null(await users.FindByEmailAsync("nobody@example.com"));
    }

    [Fact]
    public async Task Startup_stops_when_the_seed_password_breaks_the_rules()
    {
        await using var api = WithSeed("weak@example.com", "too short");

        var error = Assert.Throws<InvalidOperationException>(() => api.Services);

        Assert.Contains("at least 15 characters", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("too short", error.Message, StringComparison.Ordinal);
    }

    private static AppUser NewUser(string email) => new() { UserName = email, Email = email, DisplayName = "Test" };

    /// <summary>Starts another copy of the API on the same database, with these seed settings.</summary>
    private WebApplicationFactory<Program> WithSeed(string email, string password) =>
        factory.WithWebHostBuilder(builder => builder
            .UseSetting("SeedAuditor:Email", email)
            .UseSetting("SeedAuditor:Password", password));
}
