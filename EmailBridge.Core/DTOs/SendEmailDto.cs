namespace EmailBridge.Core.DTOs;

public class SendEmailDto
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsHtml { get; set; } = true;
    public List<AttachmentDto>? Attachments { get; set; }
}

public class AttachmentDto
{
    public string Filename { get; set; } = string.Empty;
    public string Base64Content { get; set; } = string.Empty;
}
