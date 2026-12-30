namespace KineticShield.Application.Auth;

public interface IUserReader
{
    /// <summary>Reads the user with their current roles. Returns null when the user no longer exists.</summary>
    Task<SignedInUser?> FindAsync(Guid id);
}
