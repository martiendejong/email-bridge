namespace EmailBridge.Core.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public ICollection<ApiConnection> ApiConnections { get; set; } = new List<ApiConnection>();
    public ICollection<EmailAccount> EmailAccounts { get; set; } = new List<EmailAccount>();
}
