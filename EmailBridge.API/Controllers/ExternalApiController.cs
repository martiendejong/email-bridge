using EmailBridge.Core.DTOs;
using EmailBridge.Core.Interfaces;
using EmailBridge.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailBridge.API.Controllers;

[ApiController]
[Route("api/external")]
public class ExternalApiController : ControllerBase
{
    private readonly EmailBridgeDbContext _db;
    private readonly IEmailService _emailService;
    private readonly IEncryptionService _encryption;

    public ExternalApiController(
        EmailBridgeDbContext db,
        IEmailService emailService,
        IEncryptionService encryption)
    {
        _db = db;
        _emailService = emailService;
        _encryption = encryption;
    }

    [HttpPost("send")]
    public async Task<ActionResult> SendEmail(SendEmailDto dto)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        var result = await _emailService.SendEmailAsync(account, dto);

        if (!result.Success)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        // Update last used timestamp
        await UpdateTokenLastUsed();

        return Ok(new { message = "Email sent successfully" });
    }

    [HttpGet("messages")]
    public async Task<ActionResult<List<EmailMessageDto>>> GetMessages(
        [FromQuery] string folder = "INBOX",
        [FromQuery] int limit = 50,
        [FromQuery] int offset = 0,
        [FromQuery] string? search = null)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        var messages = await _emailService.FetchMessagesAsync(account, folder, limit, offset, search);

        await UpdateTokenLastUsed();

        return Ok(messages);
    }

    [HttpGet("message/{id}")]
    public async Task<ActionResult<EmailMessageDto>> GetMessage(string id)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        var message = await _emailService.GetMessageByIdAsync(account, id);

        if (message == null)
        {
            return NotFound();
        }

        await UpdateTokenLastUsed();

        return Ok(message);
    }

    [HttpGet("folders")]
    public async Task<ActionResult<List<string>>> GetFolders()
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        var folders = await _emailService.GetFoldersAsync(account);

        await UpdateTokenLastUsed();

        return Ok(folders);
    }

    [HttpPost("move")]
    public async Task<ActionResult> MoveMessage([FromBody] MoveMessageDto dto)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        await _emailService.MoveMessageAsync(account, dto.MessageId, dto.TargetFolder);

        await UpdateTokenLastUsed();

        return Ok(new { message = "Message moved successfully" });
    }

    [HttpPost("delete")]
    public async Task<ActionResult> DeleteMessage([FromBody] DeleteMessageDto dto)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        await _emailService.DeleteMessageAsync(account, dto.MessageId, dto.Permanent);

        await UpdateTokenLastUsed();

        return Ok(new { message = "Message deleted successfully" });
    }

    [HttpPost("mark-read")]
    public async Task<ActionResult> MarkAsRead([FromBody] MarkReadDto dto)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        await _emailService.MarkAsReadAsync(account, dto.MessageId, dto.IsRead);

        await UpdateTokenLastUsed();

        return Ok(new { message = "Message updated successfully" });
    }

    [HttpPost("create-folder")]
    public async Task<ActionResult> CreateFolder([FromBody] CreateFolderDto dto)
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        await _emailService.CreateFolderAsync(account, dto.FolderName);

        await UpdateTokenLastUsed();

        return Ok(new { message = "Folder created successfully" });
    }

    [HttpGet("sync")]
    public async Task<ActionResult> TriggerSync()
    {
        var account = await AuthenticateAndGetAccount();
        if (account == null)
        {
            return Unauthorized(new { message = "Invalid API token or email account not configured" });
        }

        // Trigger manual sync (fetch recent messages and store in DB)
        var messages = await _emailService.FetchMessagesAsync(account, "INBOX", 50, 0);

        var existingIds = await _db.SyncedMessages
            .Where(m => m.EmailAccountId == account.Id)
            .Select(m => m.ExternalMessageId)
            .ToListAsync();

        var newMessages = messages
            .Where(m => !existingIds.Contains(m.Id))
            .Select(m => new Core.Entities.SyncedMessage
            {
                EmailAccountId = account.Id,
                ExternalMessageId = m.Id,
                Subject = m.Subject,
                From = m.From,
                To = m.To,
                Body = m.Body,
                IsRead = m.IsRead,
                HasAttachments = m.HasAttachments,
                Folder = m.Folder,
                Timestamp = m.Timestamp,
                SyncedAt = DateTime.UtcNow
            })
            .ToList();

        if (newMessages.Any())
        {
            await _db.SyncedMessages.AddRangeAsync(newMessages);
            await _db.SaveChangesAsync();
        }

        await UpdateTokenLastUsed();

        return Ok(new { message = $"Synced {newMessages.Count} new messages" });
    }

    private async Task<Core.Entities.EmailAccount?> AuthenticateAndGetAccount()
    {
        // Get token from header
        var token = Request.Headers["X-Api-Token"].FirstOrDefault();
        var email = Request.Headers["X-Email"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        // Verify token
        var tokenHash = _encryption.HashToken(token);
        var connection = await _db.ApiConnections
            .Include(c => c.User)
            .ThenInclude(u => u.EmailAccounts)
            .FirstOrDefaultAsync(c => c.TokenHash == tokenHash && c.IsActive);

        if (connection == null)
        {
            return null;
        }

        // Get email account for this user matching the email header
        var account = connection.User.EmailAccounts
            .FirstOrDefault(a => a.FromEmail == email && a.IsActive);

        // Store connection ID in HttpContext for UpdateTokenLastUsed
        HttpContext.Items["ConnectionId"] = connection.Id;

        return account;
    }

    private async Task UpdateTokenLastUsed()
    {
        if (HttpContext.Items.TryGetValue("ConnectionId", out var connectionId) && connectionId is int id)
        {
            var connection = await _db.ApiConnections.FindAsync(id);
            if (connection != null)
            {
                connection.LastUsedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }
    }
}

public class MoveMessageDto
{
    public string MessageId { get; set; } = string.Empty;
    public string TargetFolder { get; set; } = string.Empty;
}

public class DeleteMessageDto
{
    public string MessageId { get; set; } = string.Empty;
    public bool Permanent { get; set; }
}

public class MarkReadDto
{
    public string MessageId { get; set; } = string.Empty;
    public bool IsRead { get; set; }
}

public class CreateFolderDto
{
    public string FolderName { get; set; } = string.Empty;
}
