using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace KineticShield.Infrastructure.Identity;

/// <summary>Who issues the access tokens, who they are for, and the key that signs them.</summary>
internal sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey SigningKey)
{
    /// <summary>HMAC-SHA256 needs a key at least as long as its output, which is 32 bytes (RFC 7518, section 3.2).</summary>
    private const int MinimumKeyBytes = 32;

    /// <summary>
    /// Stops at startup when the key is missing or weak, because anyone who guesses it can sign in as anyone.
    /// </summary>
    public static JwtSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection("Jwt");
        return new JwtSettings(Required(section, "Issuer"), Required(section, "Audience"), ReadKey(section["SigningKey"]));
    }

    private static string Required(IConfigurationSection section, string name) =>
        section[name] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{section.Path}:{name} is missing.");

    private static SymmetricSecurityKey ReadKey(string? base64)
    {
        // The messages never include the value, because startup errors end up in the logs.
        if (string.IsNullOrWhiteSpace(base64))
        {
            throw new InvalidOperationException(
                "The JWT signing key is missing. Set Jwt:SigningKey with user secrets or the Jwt__SigningKey "
                + "environment variable. See 'Running locally' in the README.");
        }

        var key = new byte[base64.Length];
        if (!Convert.TryFromBase64String(base64, key, out var length) || length < MinimumKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey must be at least {MinimumKeyBytes} random bytes in base64. "
                + "Make one with: openssl rand -base64 32");
        }

        return new SymmetricSecurityKey(key[..length]);
    }
}
