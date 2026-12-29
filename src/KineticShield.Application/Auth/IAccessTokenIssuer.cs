namespace KineticShield.Application.Auth;

public interface IAccessTokenIssuer
{
    AccessToken Issue(SignedInUser user);
}

/// <param name="Value">The signed token. Anyone who holds it is treated as the user until it expires.</param>
/// <param name="Lifetime">How long the token stays valid after it is issued.</param>
public sealed record AccessToken(string Value, TimeSpan Lifetime);
