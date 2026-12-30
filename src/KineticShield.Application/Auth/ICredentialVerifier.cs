namespace KineticShield.Application.Auth;

public interface ICredentialVerifier
{
    /// <summary>
    /// Returns the user, or null when the email is unknown or the password is wrong. Callers cannot tell
    /// which, so they cannot leak it. Both cases must also take about the same time.
    /// </summary>
    Task<SignedInUser?> VerifyAsync(string email, string password);
}
