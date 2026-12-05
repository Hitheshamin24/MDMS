
namespace MDMS.Infrastructure.Identity;

public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    // Store only the SHA-256 hash, never the raw token.
    public string TokenHash { get; set; } = string.Empty;

    // Identifies refresh tokens belonging to the same session.
    public Guid TokenFamilyId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Sliding expiration: renewed on successful rotation.
    public DateTime ExpiresAt { get; set; }

    // Fixed 30-day maximum session lifetime.
    public DateTime AbsoluteExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public string? CreatedByIp { get; set; }

    public ApplicationUser? User { get; set; }
}
