namespace KineticShield.Application.Auth;

/// <summary>A user whose identity has been checked, without anything that belongs only in the database.</summary>
public sealed record SignedInUser(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt);
