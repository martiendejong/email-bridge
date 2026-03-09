namespace EmailBridge.Core.DTOs;

public class CreateApiConnectionDto
{
    public string Name { get; set; } = string.Empty;
}

public class ApiConnectionResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public bool IsActive { get; set; }
    public string? Token { get; set; } // Only populated on creation, null otherwise
}
