using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers database access and other outside-world services. EF Core and
    /// PostgreSQL are wired in here on Day 3.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services;
    }
}
