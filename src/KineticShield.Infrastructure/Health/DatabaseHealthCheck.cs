using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace KineticShield.Infrastructure.Health;

/// <summary>
/// Runs a trivial query to prove PostgreSQL is reachable and accepts our credentials.
/// If it throws or times out, the health check service logs the error and reports Unhealthy.
/// </summary>
internal sealed class DatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
