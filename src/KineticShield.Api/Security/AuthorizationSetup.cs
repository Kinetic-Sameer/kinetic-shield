using KineticShield.Domain.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace KineticShield.Api.Security;

/// <summary>Reads the access token on each request and decides who may call what.</summary>
public static class AuthorizationSetup
{
    /// <summary>
    /// Adds one policy per role, named after it, so an endpoint says RequireAuthorization(Roles.Auditor).
    /// Roles do not include each other: an Admin who also runs audits needs the Auditor role too.
    /// </summary>
    public static IServiceCollection AddKineticShieldAuthorization(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<TokenValidationParameters>((options, parameters) =>
            {
                options.TokenValidationParameters = parameters;
                // Keep the claim names from the token, instead of renaming them to long XML ones.
                options.MapInboundClaims = false;
                // Do not tell a caller why their token was refused.
                options.IncludeErrorDetails = false;
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Roles.Admin, policy => policy.RequireRole(Roles.Admin))
            .AddPolicy(Roles.Auditor, policy => policy.RequireRole(Roles.Auditor))
            .AddPolicy(Roles.Owner, policy => policy.RequireRole(Roles.Owner))
            // Applies to every endpoint that says nothing about access, so forgetting to protect one fails safe.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAssertion(IsSignedInOrUnknownPath).Build());
        return services;
    }

    /// <summary>A path with no endpoint has nothing to protect, so let it reach the normal 404.</summary>
    private static bool IsSignedInOrUnknownPath(AuthorizationHandlerContext context) =>
        context.User.Identity?.IsAuthenticated == true
        || (context.Resource is HttpContext http && http.GetEndpoint() is null);
}
