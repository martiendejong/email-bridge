using EmailBridge.Core.DTOs;
using EmailBridge.Core.Entities;

namespace EmailBridge.Core.Interfaces;

public interface IEmailService
{
    // SMTP Operations
    Task<SendResult> SendEmailAsync(EmailAccount account, SendEmailDto message);

    // IMAP Operations
    Task<List<EmailMessageDto>> FetchMessagesAsync(EmailAccount account, string folder, int limit, int offset, string? search = null);
    Task<EmailMessageDto?> GetMessageByIdAsync(EmailAccount account, string messageId);
    Task<List<string>> GetFoldersAsync(EmailAccount account);
    Task MoveMessageAsync(EmailAccount account, string messageId, string targetFolder);
    Task DeleteMessageAsync(EmailAccount account, string messageId, bool permanent);
    Task MarkAsReadAsync(EmailAccount account, string messageId, bool isRead);
    Task CreateFolderAsync(EmailAccount account, string folderName);

    // Connection Testing
    Task<ConnectionTestResultDto> TestSmtpAsync(EmailAccount account);
    Task<ConnectionTestResultDto> TestImapAsync(EmailAccount account);
}

public class SendResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
