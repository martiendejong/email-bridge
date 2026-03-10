using EmailBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmailBridge.Infrastructure.Data;

public class EmailBridgeDbContext : DbContext
{
    public EmailBridgeDbContext(DbContextOptions<EmailBridgeDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<ApiConnection> ApiConnections => Set<ApiConnection>();
    public DbSet<EmailAccount> EmailAccounts => Set<EmailAccount>();
    public DbSet<SyncedMessage> SyncedMessages => Set<SyncedMessage>();
    public DbSet<AuthToken> AuthTokens => Set<AuthToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
        });

        // ApiConnection configuration
        modelBuilder.Entity<ApiConnection>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TokenHash);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.TokenHash).IsRequired();
            entity.Property(e => e.EncryptedToken).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasOne(e => e.User)
                .WithMany(u => u.ApiConnections)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // EmailAccount configuration
        modelBuilder.Entity<EmailAccount>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SmtpServer).IsRequired().HasMaxLength(255);
            entity.Property(e => e.SmtpUsername).IsRequired().HasMaxLength(255);
            entity.Property(e => e.EncryptedSmtpPassword).IsRequired();
            entity.Property(e => e.ImapServer).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FromEmail).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FromName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasOne(e => e.User)
                .WithMany(u => u.EmailAccounts)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SyncedMessage configuration
        modelBuilder.Entity<SyncedMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ExternalMessageId).IsUnique();
            entity.Property(e => e.ExternalMessageId).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Subject).HasMaxLength(500);
            entity.Property(e => e.From).HasMaxLength(255);
            entity.Property(e => e.To).HasMaxLength(255);
            entity.Property(e => e.Folder).HasMaxLength(100);
            entity.Property(e => e.Timestamp).IsRequired();
            entity.Property(e => e.SyncedAt).IsRequired();

            entity.HasOne(e => e.EmailAccount)
                .WithMany(a => a.SyncedMessages)
                .HasForeignKey(e => e.EmailAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // AuthToken configuration
        modelBuilder.Entity<AuthToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Token);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(255);
            entity.Property(e => e.TokenType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ExpiresAt).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
