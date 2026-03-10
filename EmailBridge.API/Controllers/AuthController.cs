using EmailBridge.Core.DTOs;
using EmailBridge.Core.Entities;
using EmailBridge.Core.Interfaces;
using EmailBridge.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BCrypt.Net;

namespace EmailBridge.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly EmailBridgeDbContext _db;
    private readonly IConfiguration _config;
    private readonly IEmailService _emailService;

    public AuthController(EmailBridgeDbContext db, IConfiguration config, IEmailService emailService)
    {
        _db = db;
        _config = config;
        _emailService = emailService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        // Check if user exists
        if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
        {
            return BadRequest(new { message = "User already exists" });
        }

        // Create user
        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, 12),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // Generate JWT
        var token = GenerateJwtToken(user);

        return Ok(new AuthResponseDto
        {
            Token = token,
            Email = user.Email,
            Expiry = DateTime.UtcNow.AddDays(7)
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid credentials" });
        }

        var token = GenerateJwtToken(user);

        return Ok(new AuthResponseDto
        {
            Token = token,
            Email = user.Email,
            Expiry = DateTime.UtcNow.AddDays(7)
        });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            // Don't reveal if user exists - security best practice
            return Ok(new { message = "If this email exists, a reset link has been sent" });
        }

        // Generate secure token
        var tokenBytes = RandomNumberGenerator.GetBytes(32);
        var plainToken = Convert.ToBase64String(tokenBytes);
        var hashedToken = BCrypt.Net.BCrypt.HashPassword(plainToken, 12);

        // Create auth token
        var authToken = new AuthToken
        {
            UserId = user.Id,
            Token = hashedToken,
            TokenType = "PasswordReset",
            ExpiresAt = DateTime.UtcNow.AddHours(1), // 1 hour expiry
            CreatedAt = DateTime.UtcNow
        };

        _db.AuthTokens.Add(authToken);
        await _db.SaveChangesAsync();

        // Get user's email settings to send email
        var emailAccount = await _db.EmailAccounts
            .FirstOrDefaultAsync(e => e.UserId == user.Id && e.IsActive);

        if (emailAccount != null)
        {
            var resetLink = $"{Request.Scheme}://{Request.Host}/reset-password?token={Uri.EscapeDataString(plainToken)}";
            var emailMessage = new SendEmailDto
            {
                To = user.Email,
                Subject = "Password Reset Request",
                Body = $@"
                    <h2>Password Reset Request</h2>
                    <p>You requested a password reset for your Email Bridge account.</p>
                    <p>Click the link below to reset your password:</p>
                    <p><a href=""{resetLink}"">Reset Password</a></p>
                    <p>This link will expire in 1 hour.</p>
                    <p>If you didn't request this, please ignore this email.</p>
                ",
                IsHtml = true
            };

            await _emailService.SendEmailAsync(emailAccount, emailMessage);
        }

        return Ok(new { message = "If this email exists, a reset link has been sent" });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
    {
        // Find valid, unused token
        var authTokens = await _db.AuthTokens
            .Where(t => t.TokenType == "PasswordReset"
                && t.ExpiresAt > DateTime.UtcNow
                && t.UsedAt == null)
            .Include(t => t.User)
            .ToListAsync();

        AuthToken? matchingToken = null;
        foreach (var token in authTokens)
        {
            if (BCrypt.Net.BCrypt.Verify(dto.Token, token.Token))
            {
                matchingToken = token;
                break;
            }
        }

        if (matchingToken == null)
        {
            return BadRequest(new { message = "Invalid or expired reset token" });
        }

        // Update password
        matchingToken.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword, 12);
        matchingToken.User.UpdatedAt = DateTime.UtcNow;
        matchingToken.UsedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(new { message = "Password reset successfully" });
    }

    [HttpPost("magic-link")]
    public async Task<IActionResult> RequestMagicLink(MagicLinkRequestDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null)
        {
            // Don't reveal if user exists
            return Ok(new { message = "If this email exists, a login link has been sent" });
        }

        // Generate secure token
        var tokenBytes = RandomNumberGenerator.GetBytes(32);
        var plainToken = Convert.ToBase64String(tokenBytes);
        var hashedToken = BCrypt.Net.BCrypt.HashPassword(plainToken, 12);

        // Create auth token
        var authToken = new AuthToken
        {
            UserId = user.Id,
            Token = hashedToken,
            TokenType = "MagicLink",
            ExpiresAt = DateTime.UtcNow.AddMinutes(15), // 15 minute expiry
            CreatedAt = DateTime.UtcNow
        };

        _db.AuthTokens.Add(authToken);
        await _db.SaveChangesAsync();

        // Get user's email settings to send email
        var emailAccount = await _db.EmailAccounts
            .FirstOrDefaultAsync(e => e.UserId == user.Id && e.IsActive);

        if (emailAccount != null)
        {
            var loginLink = $"{Request.Scheme}://{Request.Host}/magic-login?token={Uri.EscapeDataString(plainToken)}";
            var emailMessage = new SendEmailDto
            {
                To = user.Email,
                Subject = "Your Login Link",
                Body = $@"
                    <h2>Email Bridge Login</h2>
                    <p>Click the link below to log in to your Email Bridge account:</p>
                    <p><a href=""{loginLink}"">Log In Now</a></p>
                    <p>This link will expire in 15 minutes.</p>
                    <p>If you didn't request this, please ignore this email.</p>
                ",
                IsHtml = true
            };

            await _emailService.SendEmailAsync(emailAccount, emailMessage);
        }

        return Ok(new { message = "If this email exists, a login link has been sent" });
    }

    [HttpGet("verify-magic-link")]
    public async Task<ActionResult<AuthResponseDto>> VerifyMagicLink([FromQuery] string token)
    {
        // Find valid, unused token
        var authTokens = await _db.AuthTokens
            .Where(t => t.TokenType == "MagicLink"
                && t.ExpiresAt > DateTime.UtcNow
                && t.UsedAt == null)
            .Include(t => t.User)
            .ToListAsync();

        AuthToken? matchingToken = null;
        foreach (var authToken in authTokens)
        {
            if (BCrypt.Net.BCrypt.Verify(token, authToken.Token))
            {
                matchingToken = authToken;
                break;
            }
        }

        if (matchingToken == null)
        {
            return BadRequest(new { message = "Invalid or expired login link" });
        }

        // Mark token as used
        matchingToken.UsedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // Generate JWT
        var jwtToken = GenerateJwtToken(matchingToken.User);

        return Ok(new AuthResponseDto
        {
            Token = jwtToken,
            Email = matchingToken.User.Email,
            Expiry = DateTime.UtcNow.AddDays(7)
        });
    }

    private string GenerateJwtToken(User user)
    {
        var secret = _config["Jwt:Secret"] ?? throw new InvalidOperationException("JWT secret not configured");
        var issuer = _config["Jwt:Issuer"] ?? "EmailBridge";
        var audience = _config["Jwt:Audience"] ?? "EmailBridgeUsers";
        var expiryDays = int.Parse(_config["Jwt:ExpiryDays"] ?? "7");

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(expiryDays),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
