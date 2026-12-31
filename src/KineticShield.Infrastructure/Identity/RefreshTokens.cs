using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using KineticShield.Application.Auth;
using KineticShield.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KineticShield.Infrastructure.Identity;

/// <summary>
/// Refresh tokens of the form "session id.secret". Every change is a single UPDATE that names the hash it
/// expects, so when two requests use the same token at once, PostgreSQL lets only one of them succeed.
/// </summary>
internal sealed partial class RefreshTokens(AppDbContext database, TimeProvider clock, ILogger<RefreshTokens> logger)
    : IRefreshTokens
{
    /// <summary>Counted from sign-in and not extended by refreshing, so a stolen session cannot last forever.</summary>
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    public async Task<RefreshToken> IssueAsync(Guid userId)
    {
        var now = clock.GetUtcNow();
        var session = Guid.NewGuid();
        var token = NewToken(session);
        var expiresAt = now + Lifetime;

        // Tidy up here, so expired sessions do not pile up and need a clean-up job.
        await Sessions.Where(old => old.UserId == userId && old.ExpiresAt <= now).ExecuteDeleteAsync();

        Sessions.Add(new RefreshSession
        {
            Id = session,
            UserId = userId,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = expiresAt,
        });
        await database.SaveChangesAsync();
        return new RefreshToken(token, expiresAt);
    }

    public async Task<RotatedRefreshToken?> RotateAsync(string token)
    {
        if (!TryReadSession(token, out var id))
        {
            return null;
        }

        var next = NewToken(id);
        var (oldHash, nextHash) = (Hash(token), Hash(next));
        var updated = await Active(id)
            .Where(session => session.TokenHash == oldHash)
            .ExecuteUpdateAsync(set => set.SetProperty(session => session.TokenHash, nextHash));
        if (updated == 0)
        {
            await RevokeAfterReuseAsync(id);
            return null;
        }

        var current = await Sessions.AsNoTracking().SingleOrDefaultAsync(session => session.Id == id);
        return current is null
            ? null
            : new RotatedRefreshToken(current.UserId, new RefreshToken(next, current.ExpiresAt));
    }

    public async Task<bool> RevokeAsync(string token)
    {
        if (!TryReadSession(token, out var id))
        {
            return false;
        }

        var hash = Hash(token);
        if (await RevokeAsync(Active(id).Where(session => session.TokenHash == hash)))
        {
            return true;
        }

        await RevokeAfterReuseAsync(id);
        return false;
    }

    private DbSet<RefreshSession> Sessions => database.Set<RefreshSession>();

    private IQueryable<RefreshSession> Active(Guid id)
    {
        var now = clock.GetUtcNow();
        return Sessions.Where(session => session.Id == id && session.RevokedAt == null && session.ExpiresAt > now);
    }

    /// <summary>
    /// The session is active but the token is not its current one, so two parties hold tokens for it.
    /// There is no way to tell which is the real user, so end it for both.
    /// </summary>
    private async Task RevokeAfterReuseAsync(Guid id)
    {
        if (await RevokeAsync(Active(id)))
        {
            LogReuse(logger, id);
        }
    }

    private async Task<bool> RevokeAsync(IQueryable<RefreshSession> sessions)
    {
        DateTimeOffset? now = clock.GetUtcNow();
        return await sessions.ExecuteUpdateAsync(set => set.SetProperty(session => session.RevokedAt, now)) > 0;
    }

    private static string NewToken(Guid session) =>
        $"{session:N}.{Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32))}";

    private static bool TryReadSession(string token, out Guid session) =>
        Guid.TryParseExact(token.Split('.', 2)[0], "N", out session);

    /// <summary>A fast hash is enough: unlike a password, a token is 256 random bits, which nobody can guess.</summary>
    private static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    [LoggerMessage(LogLevel.Warning, "An old refresh token was used again, so session {SessionId} was revoked.")]
    private static partial void LogReuse(ILogger logger, Guid sessionId);
}
