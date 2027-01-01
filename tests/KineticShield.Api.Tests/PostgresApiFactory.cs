using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace KineticShield.Api.Tests;

/// <summary>
/// Hosts the API in memory, connected to a throwaway PostgreSQL container.
/// Uses the same image as docker-compose.yml, so tests and local runs behave alike.
/// </summary>
public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public Task InitializeAsync() => _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseTestSigningKey()
            .UseTestClientAddresses()
            .UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
}
