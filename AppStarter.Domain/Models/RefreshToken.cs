namespace AppStarter.Domain.Models
{
    /// <summary>
    /// One row per signed-in DEVICE. The app keeps the refresh token itself; the database keeps only its hash.
    /// Every refresh gives a new token and "uses up" the old one (rotation), so a stolen token works at most once
    /// and its use by a thief is noticed (see AuthService.RefreshAsync).
    /// </summary>
    public class RefreshToken
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        /// <summary>SHA-256 of the token (never the token itself).</summary>
        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAtUtc { get; set; }

        /// <summary>Set when the token is used up (refreshed), signed out, or revoked.</summary>
        public DateTime? RevokedAtUtc { get; set; }

        /// <summary>The hash of the token that replaced this one when it was refreshed.</summary>
        public string? ReplacedByTokenHash { get; set; }

        public string? CreatedByIp { get; set; }

        /// <summary>The User-Agent of the device, to show "where am I signed in".</summary>
        public string? DeviceInfo { get; set; }

        public bool IsActive => RevokedAtUtc == null && ExpiresAtUtc > DateTime.UtcNow;
    }
}
