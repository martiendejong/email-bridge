namespace EmailBridge.Core.Entities;

public class SyncedMessage
{
    public int Id { get; set; }
    public int EmailAccountId { get; set; }
    public string ExternalMessageId { get; set; } = string.Empty; // IMAP UID or Message-ID
    public string Subject { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public bool HasAttachments { get; set; }
    public string Folder { get; set; } = "INBOX";
    public DateTime Timestamp { get; set; }
    public DateTime SyncedAt { get; set; }

    // Navigation properties
    public EmailAccount EmailAccount { get; set; } = null!;
}
