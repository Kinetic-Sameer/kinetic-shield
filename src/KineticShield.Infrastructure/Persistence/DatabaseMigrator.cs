using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Infrastructure.Persistence;

public static class DatabaseMigrator
{
    /// <summary>
    /// Applies any migrations the database does not have yet. Only call this in development:
    /// in production, schema changes should be a deliberate deployment step.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        // DbContext is scoped to a request. There is no request at startup, so make a scope.
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
        await database.MigrateAsync(cancellationToken);
    }
}
