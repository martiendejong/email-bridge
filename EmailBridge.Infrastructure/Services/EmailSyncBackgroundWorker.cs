using EmailBridge.Core.Entities;
using EmailBridge.Core.Interfaces;
using EmailBridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EmailBridge.Infrastructure.Services;

public class EmailSyncBackgroundWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<EmailSyncBackgroundWorker> _logger;
    private readonly int _intervalMinutes;

    public EmailSyncBackgroundWorker(
        IServiceProvider serviceProvider,
        ILogger<EmailSyncBackgroundWorker> logger,
        int intervalMinutes = 5)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _intervalMinutes = intervalMinutes;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email Sync Background Worker started (interval: {Interval} minutes)", _intervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncAllAccountsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during email sync");
            }

            await Task.Delay(TimeSpan.FromMinutes(_intervalMinutes), stoppingToken);
        }

        _logger.LogInformation("Email Sync Background Worker stopped");
    }

    private async Task SyncAllAccountsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EmailBridgeDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var activeAccounts = await dbContext.EmailAccounts
            .Where(a => a.IsActive)
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Syncing {Count} active email accounts", activeAccounts.Count);

        foreach (var account in activeAccounts)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                await SyncAccountAsync(account, emailService, dbContext, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to sync account {AccountId}", account.Id);
                // Continue with next account
            }
        }
    }

    private async Task SyncAccountAsync(
        EmailAccount account,
        IEmailService emailService,
        EmailBridgeDbContext dbContext,
        CancellationToken cancellationToken)
    {
        try
        {
            // Fetch recent messages (last 50)
            var messages = await emailService.FetchMessagesAsync(account, "INBOX", 50, 0);

            var existingIds = await dbContext.SyncedMessages
                .Where(m => m.EmailAccountId == account.Id)
                .Select(m => m.ExternalMessageId)
                .ToListAsync(cancellationToken);

            var newMessages = messages
                .Where(m => !existingIds.Contains(m.Id))
                .Select(m => new SyncedMessage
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
                await dbContext.SyncedMessages.AddRangeAsync(newMessages, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Synced {Count} new messages for account {AccountId}",
                    newMessages.Count, account.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing account {AccountId}", account.Id);
            throw;
        }
    }
}
