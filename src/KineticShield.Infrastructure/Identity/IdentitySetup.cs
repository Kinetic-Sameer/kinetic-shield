using KineticShield.Application.Auth;
using KineticShield.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Infrastructure.Identity;

internal static class IdentitySetup
{
    /// <summary>
    /// NIST SP 800-63B-4 asks for at least 15 characters when a password is the only sign-in factor.
    /// </summary>
    private const int MinimumPasswordLength = 15;

    public static IServiceCollection AddKineticShieldIdentity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // NIST: length matters, and rules such as "one capital and one digit" must not be imposed.
                options.Password.RequiredLength = MinimumPasswordLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton<UnknownUserPassword>();
        services.AddScoped<ICredentialVerifier, CredentialVerifier>();
        services.AddScoped<IUserReader, UserReader>();
        services.AddScoped<IRefreshTokens, RefreshTokens>();

        services.AddSingleton(TimeProvider.System);
        var jwt = JwtSettings.Read(configuration);
        services.AddSingleton(jwt);
        services.AddSingleton(jwt.ToValidationParameters());
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        return services;
    }
}
