using Microsoft.AspNetCore.Identity;

namespace KineticShield.Infrastructure.Identity;

/// <summary>
/// Someone who can sign in. Lives in Infrastructure, because it inherits from ASP.NET Core Identity
/// and Domain depends on no packages. The user name is always the email address.
/// </summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }

    /// <summary>Set by the database when the user is added.</summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
