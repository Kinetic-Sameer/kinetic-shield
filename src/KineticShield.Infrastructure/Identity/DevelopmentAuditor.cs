using KineticShield.Domain.Users;
using KineticShield.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KineticShield.Infrastructure.Identity;

public static partial class DevelopmentAuditor
{
    /// <summary>
    /// Adds one auditor to sign in with, from the "SeedAuditor" settings. Only call this in development.
    /// The password has no default: without one, no account is added. An existing account is left alone.
    /// </summary>
    public static async Task SeedDevelopmentAuditorAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var settings = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetSection("SeedAuditor");
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DevelopmentAuditor));

        var password = settings["Password"];
        if (string.IsNullOrEmpty(password))
        {
            LogSkipped(logger);
            return;
        }

        var email = settings["Email"] ?? throw new InvalidOperationException("SeedAuditor:Email is missing.");
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        if (await users.FindByEmailAsync(email) is not null)
        {
            return;
        }

        // One transaction, so a failure cannot leave a user behind without the role.
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
        await using var transaction = await database.BeginTransactionAsync();
        var user = new AppUser { UserName = email, Email = email, DisplayName = settings["DisplayName"] ?? email };
        ThrowIfFailed(await users.CreateAsync(user, password));
        ThrowIfFailed(await users.AddToRoleAsync(user, Roles.Auditor));
        await transaction.CommitAsync();
        LogAdded(logger);
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not add the development auditor. " + string.Join(' ', result.Errors.Select(error => error.Description)));
        }
    }

    [LoggerMessage(LogLevel.Information, "No development auditor added, because SeedAuditor:Password is not set. See the README.")]
    private static partial void LogSkipped(ILogger logger);

    [LoggerMessage(LogLevel.Information, "Added the development auditor.")]
    private static partial void LogAdded(ILogger logger);
}
