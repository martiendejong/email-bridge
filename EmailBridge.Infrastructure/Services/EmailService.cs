using EmailBridge.Core.DTOs;
using EmailBridge.Core.Entities;
using EmailBridge.Core.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit;
using MimeKit;

namespace EmailBridge.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IEncryptionService _encryption;
    private const int SmtpTimeout = 15000; // 15 seconds
    private const int ImapTimeout = 30000; // 30 seconds

    public EmailService(IEncryptionService encryption)
    {
        _encryption = encryption;
    }

    public async Task<SendResult> SendEmailAsync(EmailAccount account, SendEmailDto dto)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(account.FromName, account.FromEmail));
            message.To.Add(MailboxAddress.Parse(dto.To));
            message.Subject = dto.Subject;

            var bodyBuilder = new BodyBuilder();
            if (dto.IsHtml)
                bodyBuilder.HtmlBody = dto.Body;
            else
                bodyBuilder.TextBody = dto.Body;

            // Add attachments
            if (dto.Attachments != null)
            {
                foreach (var attachment in dto.Attachments)
                {
                    var bytes = Convert.FromBase64String(attachment.Base64Content);
                    bodyBuilder.Attachments.Add(attachment.Filename, bytes);
                }
            }

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient { Timeout = SmtpTimeout };
            await client.ConnectAsync(account.SmtpServer, account.SmtpPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            return new SendResult { Success = true };
        }
        catch (Exception ex)
        {
            return new SendResult { Success = false, ErrorMessage = ex.Message };
        }
    }

    public async Task<List<EmailMessageDto>> FetchMessagesAsync(EmailAccount account, string folder, int limit, int offset, string? search = null)
    {
        var messages = new List<EmailMessageDto>();

        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var mailFolder = await client.GetFolderAsync(folder);
            await mailFolder.OpenAsync(FolderAccess.ReadOnly);

            // Build search query
            SearchQuery query = SearchQuery.All;
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = SearchQuery.SubjectContains(search)
                    .Or(SearchQuery.BodyContains(search))
                    .Or(SearchQuery.FromContains(search));
            }

            var uids = await mailFolder.SearchAsync(query);
            var messagesToFetch = uids.Reverse().Skip(offset).Take(limit);

            foreach (var uid in messagesToFetch)
            {
                var msg = await mailFolder.GetMessageAsync(uid);
                messages.Add(MapToDto(msg, uid.ToString()));
            }

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error, return empty list
        }

        return messages;
    }

    public async Task<EmailMessageDto?> GetMessageByIdAsync(EmailAccount account, string messageId)
    {
        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var inbox = await client.GetFolderAsync("INBOX");
            await inbox.OpenAsync(FolderAccess.ReadOnly);

            if (UniqueId.TryParse(messageId, out var uid))
            {
                var msg = await inbox.GetMessageAsync(uid);
                await client.DisconnectAsync(true);
                return MapToDto(msg, messageId, includeAttachments: true);
            }

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error
        }

        return null;
    }

    public async Task<List<string>> GetFoldersAsync(EmailAccount account)
    {
        var folders = new List<string>();

        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var personal = client.GetFolder(client.PersonalNamespaces[0]);
            var subfolders = await personal.GetSubfoldersAsync(StatusItems.None, false);
            foreach (var folder in subfolders)
            {
                folders.Add(folder.FullName);
            }

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error
        }

        return folders;
    }

    public async Task MoveMessageAsync(EmailAccount account, string messageId, string targetFolder)
    {
        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var inbox = await client.GetFolderAsync("INBOX");
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            if (UniqueId.TryParse(messageId, out var uid))
            {
                var destination = await client.GetFolderAsync(targetFolder);
                await inbox.MoveToAsync(uid, destination);
            }

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error
        }
    }

    public async Task DeleteMessageAsync(EmailAccount account, string messageId, bool permanent)
    {
        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var inbox = await client.GetFolderAsync("INBOX");
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            if (UniqueId.TryParse(messageId, out var uid))
            {
                if (permanent)
                {
                    await inbox.AddFlagsAsync(uid, MessageFlags.Deleted, true);
                    await inbox.ExpungeAsync();
                }
                else
                {
                    var trash = await client.GetFolderAsync("Trash");
                    await inbox.MoveToAsync(uid, trash);
                }
            }

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error
        }
    }

    public async Task MarkAsReadAsync(EmailAccount account, string messageId, bool isRead)
    {
        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var inbox = await client.GetFolderAsync("INBOX");
            await inbox.OpenAsync(FolderAccess.ReadWrite);

            if (UniqueId.TryParse(messageId, out var uid))
            {
                if (isRead)
                    await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true);
                else
                    await inbox.RemoveFlagsAsync(uid, MessageFlags.Seen, true);
            }

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error
        }
    }

    public async Task CreateFolderAsync(EmailAccount account, string folderName)
    {
        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);

            var personal = client.GetFolder(client.PersonalNamespaces[0]);
            await personal.CreateAsync(folderName, true);

            await client.DisconnectAsync(true);
        }
        catch (Exception)
        {
            // Log error
        }
    }

    public async Task<ConnectionTestResultDto> TestSmtpAsync(EmailAccount account)
    {
        try
        {
            using var client = new SmtpClient { Timeout = SmtpTimeout };
            await client.ConnectAsync(account.SmtpServer, account.SmtpPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);
            await client.DisconnectAsync(true);

            return new ConnectionTestResultDto
            {
                Success = true,
                Message = "SMTP connection successful"
            };
        }
        catch (Exception ex)
        {
            return new ConnectionTestResultDto
            {
                Success = false,
                Message = "SMTP connection failed",
                ErrorDetails = ex.Message
            };
        }
    }

    public async Task<ConnectionTestResultDto> TestImapAsync(EmailAccount account)
    {
        try
        {
            using var client = new ImapClient { Timeout = ImapTimeout };
            await client.ConnectAsync(account.ImapServer, account.ImapPort, account.UseSsl);

            var password = _encryption.Decrypt(account.EncryptedSmtpPassword);
            await client.AuthenticateAsync(account.SmtpUsername, password);
            await client.DisconnectAsync(true);

            return new ConnectionTestResultDto
            {
                Success = true,
                Message = "IMAP connection successful"
            };
        }
        catch (Exception ex)
        {
            return new ConnectionTestResultDto
            {
                Success = false,
                Message = "IMAP connection failed",
                ErrorDetails = ex.Message
            };
        }
    }

    private EmailMessageDto MapToDto(MimeMessage msg, string id, bool includeAttachments = false)
    {
        var dto = new EmailMessageDto
        {
            Id = id,
            Subject = msg.Subject ?? string.Empty,
            From = msg.From.ToString(),
            To = msg.To.ToString(),
            Body = msg.HtmlBody ?? msg.TextBody ?? string.Empty,
            IsRead = false, // Will be set from IMessageSummary if needed
            HasAttachments = msg.Attachments.Any(),
            Timestamp = msg.Date.DateTime
        };

        if (includeAttachments && msg.Attachments.Any())
        {
            dto.Attachments = new List<AttachmentDto>();
            foreach (var attachment in msg.Attachments.OfType<MimePart>())
            {
                using var ms = new MemoryStream();
                if (attachment.Content != null)
                {
                    attachment.Content.DecodeTo(ms);
                    dto.Attachments.Add(new AttachmentDto
                    {
                        Filename = attachment.FileName ?? "attachment",
                        Base64Content = Convert.ToBase64String(ms.ToArray())
                    });
                }
            }
        }

        return dto;
    }
}
