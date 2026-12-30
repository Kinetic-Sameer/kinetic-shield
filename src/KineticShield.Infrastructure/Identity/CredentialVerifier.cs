using KineticShield.Application.Auth;
using Microsoft.AspNetCore.Identity;

namespace KineticShield.Infrastructure.Identity;

internal sealed class CredentialVerifier(UserManager<AppUser> users, UnknownUserPassword unknownUser) : ICredentialVerifier
{
    public async Task<SignedInUser?> VerifyAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            // Hashing is slow on purpose. Skipping it here would make unknown emails answer faster,
            // which tells an attacker which emails have an account.
            unknownUser.Verify(password);
            return null;
        }

        return await users.CheckPasswordAsync(user, password) ? await users.ToSignedInUserAsync(user) : null;
    }
}
