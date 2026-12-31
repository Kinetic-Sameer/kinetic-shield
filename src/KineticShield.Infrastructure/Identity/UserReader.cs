using KineticShield.Application.Auth;
using Microsoft.AspNetCore.Identity;

namespace KineticShield.Infrastructure.Identity;

internal sealed class UserReader(UserManager<AppUser> users) : IUserReader
{
    public async Task<SignedInUser?> FindAsync(Guid id) =>
        await users.FindByIdAsync(id.ToString()) is { } user ? await users.ToSignedInUserAsync(user) : null;
}

internal static class UserManagerExtensions
{
    public static async Task<SignedInUser> ToSignedInUserAsync(this UserManager<AppUser> users, AppUser user) =>
        new(user.Id, user.Email!, user.DisplayName, [.. await users.GetRolesAsync(user)], user.CreatedAt);
}
