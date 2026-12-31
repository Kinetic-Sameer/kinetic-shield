namespace KineticShield.Application.Auth;

/// <summary>
/// Refresh tokens keep a user signed in after the access token expires. Each one works once: using it
/// returns its replacement. All the tokens that follow from one sign-in are a family.
/// </summary>
public interface IRefreshTokens
{
    /// <summary>Starts a new family for a user who has just signed in.</summary>
    Task<RefreshToken> IssueAsync(Guid userId);

    /// <summary>
    /// Swaps a token for a new one. Returns null when the token does not work. If that is because it was
    /// already used, somebody may have stolen it, so the whole family stops working.
    /// </summary>
    Task<RotatedRefreshToken?> RotateAsync(string token);

    /// <summary>Ends the token's family. Returns false when the token does not work.</summary>
    Task<bool> RevokeAsync(string token);
}

/// <param name="Value">The secret to hand to the browser. Only a hash of it is stored.</param>
/// <param name="ExpiresAt">When the user has to sign in again. Every token in a family has the same value.</param>
public sealed record RefreshToken(string Value, DateTimeOffset ExpiresAt);

public sealed record RotatedRefreshToken(Guid UserId, RefreshToken Token);
