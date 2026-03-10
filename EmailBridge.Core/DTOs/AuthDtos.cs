namespace EmailBridge.Core.DTOs;

public class ForgotPasswordDto
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordDto
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class MagicLinkRequestDto
{
    public string Email { get; set; } = string.Empty;
}

public class MagicLinkVerifyDto
{
    public string Token { get; set; } = string.Empty;
}
