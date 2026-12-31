namespace KineticShield.Application.Auth;

/// <summary>Use case: swap an email and password for an access token and a refresh token.</summary>
public sealed class SignIn(ICredentialVerifier credentials, IAccessTokenIssuer accessTokens, IRefreshTokens refreshTokens)
{
    /// <summary>Returns null when the email and password do not match an account.</summary>
    public async Task<SignInResult?> ExecuteAsync(string email, string password)
    {
        var user = await credentials.VerifyAsync(email, password);
        return user is null
            ? null
            : new SignInResult(user, accessTokens.Issue(user), await refreshTokens.IssueAsync(user.Id));
    }
}

public sealed record SignInResult(SignedInUser User, AccessToken AccessToken, RefreshToken RefreshToken);
