using EmailBridge.Core.DTOs;
using EmailBridge.Core.Entities;
using EmailBridge.Core.Interfaces;
using EmailBridge.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EmailBridge.API.Controllers;

[Authorize]
[ApiController]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    private readonly EmailBridgeDbContext _db;
    private readonly IEncryptionService _encryption;
    private readonly IEmailService _emailService;

    public SettingsController(
        EmailBridgeDbContext db,
        IEncryptionService encryption,
        IEmailService emailService)
    {
        _db = db;
        _encryption = encryption;
        _emailService = emailService;
    }

    [HttpGet("email")]
    public async Task<ActionResult<EmailSettingsResponseDto>> GetEmailSettings()
    {
        var userId = GetUserId();
        var account = await _db.EmailAccounts.FirstOrDefaultAsync(a => a.UserId == userId && a.IsActive);

        if (account == null)
        {
            return Ok(new EmailSettingsResponseDto { IsConfigured = false });
        }

        return Ok(new EmailSettingsResponseDto
        {
            SmtpServer = account.SmtpServer,
            SmtpPort = account.SmtpPort,
            SmtpUsername = account.SmtpUsername,
            ImapServer = account.ImapServer,
            ImapPort = account.ImapPort,
            FromEmail = account.FromEmail,
            FromName = account.FromName,
            UseSsl = account.UseSsl,
            IsConfigured = true
        });
    }

    [HttpPut("email")]
    public async Task<ActionResult> UpdateEmailSettings(EmailSettingsDto dto)
    {
        var userId = GetUserId();
        var account = await _db.EmailAccounts.FirstOrDefaultAsync(a => a.UserId == userId && a.IsActive);

        if (account == null)
        {
            account = new EmailAccount
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };
            _db.EmailAccounts.Add(account);
        }

        account.SmtpServer = dto.SmtpServer;
        account.SmtpPort = dto.SmtpPort;
        account.SmtpUsername = dto.SmtpUsername;
        account.EncryptedSmtpPassword = _encryption.Encrypt(dto.SmtpPassword);
        account.ImapServer = dto.ImapServer;
        account.ImapPort = dto.ImapPort;
        account.FromEmail = dto.FromEmail;
        account.FromName = dto.FromName;
        account.UseSsl = dto.UseSsl;
        account.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new { message = "Email settings updated successfully" });
    }

    [HttpPost("email/test")]
    public async Task<ActionResult<Dictionary<string, ConnectionTestResultDto>>> TestEmailSettings(EmailSettingsDto dto)
    {
        // Create temporary account for testing
        var tempAccount = new EmailAccount
        {
            SmtpServer = dto.SmtpServer,
            SmtpPort = dto.SmtpPort,
            SmtpUsername = dto.SmtpUsername,
            EncryptedSmtpPassword = _encryption.Encrypt(dto.SmtpPassword),
            ImapServer = dto.ImapServer,
            ImapPort = dto.ImapPort,
            UseSsl = dto.UseSsl
        };

        var results = new Dictionary<string, ConnectionTestResultDto>
        {
            { "smtp", await _emailService.TestSmtpAsync(tempAccount) },
            { "imap", await _emailService.TestImapAsync(tempAccount) }
        };

        return Ok(results);
    }

    [HttpDelete("email")]
    public async Task<ActionResult> DeleteEmailAccount()
    {
        var userId = GetUserId();
        var account = await _db.EmailAccounts.FirstOrDefaultAsync(a => a.UserId == userId && a.IsActive);

        if (account != null)
        {
            account.IsActive = false;
            account.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return Ok(new { message = "Email account removed" });
    }

    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.Parse(userIdClaim ?? "0");
    }
}
