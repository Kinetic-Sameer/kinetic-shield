using KineticShield.Infrastructure.Health;
using KineticShield.Infrastructure.Identity;
using KineticShield.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace KineticShield.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Read from user secrets in development and from an environment variable in Docker Compose.</summary>
    public const string ConnectionStringName = "Database";

    /// <summary>
    /// Registers database access and other outside-world services.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Stop at startup with a fix, rather than fail on the first query.
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Set it with user secrets or the "
                + $"ConnectionStrings__{ConnectionStringName} environment variable. See 'Running locally' in the README.");
        }

        // One data source for the whole app, because it owns the connection pool.
        services.AddNpgsqlDataSource(connectionString);
        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));

        services.AddKineticShieldIdentity(configuration);

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"], timeout: TimeSpan.FromSeconds(3));

        return services;
    }
}
