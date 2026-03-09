namespace EmailBridge.Core.Entities;

public class ApiConnection
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty; // "My CRM Integration"
    public string TokenHash { get; set; } = string.Empty; // For validation
    public string EncryptedToken { get; set; } = string.Empty; // AES-256, show once on creation
    public DateTime? LastUsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public User User { get; set; } = null!;
}
