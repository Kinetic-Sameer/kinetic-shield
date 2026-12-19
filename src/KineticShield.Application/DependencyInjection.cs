using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers use cases and validators. Empty for now: the first ones arrive in sprint 2.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services) => services;
}
