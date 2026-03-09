namespace EmailBridge.Core.DTOs;

public class EmailMessageDto
{
    public string Id { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public bool HasAttachments { get; set; }
    public string Folder { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public List<AttachmentDto>? Attachments { get; set; }
}
