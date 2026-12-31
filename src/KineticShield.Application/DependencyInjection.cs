using KineticShield.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the use cases.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddScoped<SignIn>()
            .AddScoped<RefreshSignIn>();
}
