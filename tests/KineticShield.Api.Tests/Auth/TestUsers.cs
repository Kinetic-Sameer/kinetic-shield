using KineticShield.Domain.Users;
using KineticShield.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Api.Tests.Auth;

internal static class TestUsers
{
    public const string Password = "correct horse battery";

    /// <summary>Adds an auditor with a new email, so tests that share a database do not share users.</summary>
    public static async Task<AppUser> AddAuditorAsync(this PostgresApiFactory factory)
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
