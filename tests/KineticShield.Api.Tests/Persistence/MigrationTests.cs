using KineticShield.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Api.Tests.Persistence;

/// <summary>The test host runs in the Development environment, where startup applies migrations.</summary>
public sealed class MigrationTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task Startup_in_development_applies_every_migration()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

        Assert.NotEmpty(await database.GetAppliedMigrationsAsync());
        Assert.Empty(await database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Migrations_match_the_model()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;

        // Fails when an entity changed but nobody ran "dotnet ef migrations add".
        Assert.False(database.HasPendingModelChanges());
    }
}
