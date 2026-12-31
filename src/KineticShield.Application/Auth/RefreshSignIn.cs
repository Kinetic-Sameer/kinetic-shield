namespace KineticShield.Application.Auth;

/// <summary>Use case: swap a refresh token for a new access token and the next refresh token.</summary>
public sealed class RefreshSignIn(IRefreshTokens refreshTokens, IUserReader users, IAccessTokenIssuer accessTokens)
{
    /// <summary>Returns null when the user has to sign in again.</summary>
    public async Task<SignInResult?> ExecuteAsync(string refreshToken)
    {
        var rotated = await refreshTokens.RotateAsync(refreshToken);
        if (rotated is null)
        {
            return null;
        }

        // Read again rather than copied from the old token, so a changed role takes effect at the next refresh.
        var user = await users.FindAsync(rotated.UserId);
        return user is null ? null : new SignInResult(user, accessTokens.Issue(user), rotated.Token);
    }
}
