using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KineticShield.Infrastructure.Identity;

/// <summary>
/// Does the same work as checking a real password, for emails that have no account.
/// A singleton, so the hash to compare with is made once and not on every request.
/// </summary>
internal sealed class UnknownUserPassword
{
    private static readonly AppUser Nobody = new() { DisplayName = "" };

    private readonly PasswordHasher<AppUser> _hasher;
    private readonly string _hash;

    public UnknownUserPassword(IOptions<PasswordHasherOptions> options)
    {
        _hasher = new PasswordHasher<AppUser>(options);
        _hash = _hasher.HashPassword(Nobody, RandomNumberGenerator.GetHexString(32));
    }

    public void Verify(string password) => _hasher.VerifyHashedPassword(Nobody, _hash, password);
}
