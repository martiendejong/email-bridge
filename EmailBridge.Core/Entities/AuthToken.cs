namespace EmailBridge.Core.Entities;

public class AuthToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Token { get; set; } = string.Empty; // Hashed token
    public string TokenType { get; set; } = string.Empty; // "PasswordReset" or "MagicLink"
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}
