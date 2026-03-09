namespace EmailBridge.Core.Entities;

public class EmailAccount
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string SmtpServer { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string SmtpUsername { get; set; } = string.Empty;
    public string EncryptedSmtpPassword { get; set; } = string.Empty; // AES-256-CBC
    public string ImapServer { get; set; } = string.Empty;
    public int ImapPort { get; set; }
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;
    public ICollection<SyncedMessage> SyncedMessages { get; set; } = new List<SyncedMessage>();
}
