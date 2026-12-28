namespace KineticShield.Domain.Users;

/// <summary>What a user may do. The names match the Role schema in docs/api/openapi.yaml.</summary>
public static class Roles
{
    /// <summary>Manages the app itself.</summary>
    public const string Admin = "Admin";

    /// <summary>Runs audits for shops.</summary>
    public const string Auditor = "Auditor";

    /// <summary>Owns a shop. Can only see that shop's results.</summary>
    public const string Owner = "Owner";
}
