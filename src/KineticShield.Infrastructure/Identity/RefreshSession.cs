namespace KineticShield.Infrastructure.Identity;

/// <summary>
/// One sign-in on one browser, and so one family of refresh tokens. It holds only the current token's hash.
/// A token names its session, so an older token is recognised because its hash no longer matches.
/// </summary>
public sealed class RefreshSession
{
    public required Guid Id { get; init; }

    public required Guid UserId { get; init; }

    /// <summary>SHA-256 of the current token, so a leaked database cannot be used to sign in.</summary>
    public required byte[] TokenHash { get; set; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; set; }

    /// <summary>Set by signing out, or when an old token is used again.</summary>
    public DateTimeOffset? RevokedAt { get; set; }
}
