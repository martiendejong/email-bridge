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
[Route("api/connections")]
public class ApiConnectionsController : ControllerBase
{
    private readonly EmailBridgeDbContext _db;
    private readonly IEncryptionService _encryption;

    public ApiConnectionsController(EmailBridgeDbContext db, IEncryptionService encryption)
    {
        _db = db;
        _encryption = encryption;
    }

    [HttpGet]
    public async Task<ActionResult<List<ApiConnectionResponseDto>>> GetConnections()
    {
        var userId = GetUserId();
        var connections = await _db.ApiConnections
            .Where(c => c.UserId == userId && c.IsActive)
            .Select(c => new ApiConnectionResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                CreatedAt = c.CreatedAt,
                LastUsedAt = c.LastUsedAt,
                IsActive = c.IsActive,
                Token = null // Never return token in list
            })
            .ToListAsync();

        return Ok(connections);
    }

    [HttpPost]
    public async Task<ActionResult<ApiConnectionResponseDto>> CreateConnection(CreateApiConnectionDto dto)
    {
        var userId = GetUserId();

        // Generate new token (32 random bytes → Base64)
        var token = _encryption.GenerateToken();
        var tokenHash = _encryption.HashToken(token);

        var connection = new ApiConnection
        {
            UserId = userId,
            Name = dto.Name,
            TokenHash = tokenHash,
            EncryptedToken = _encryption.Encrypt(token), // Store encrypted for recovery
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _db.ApiConnections.Add(connection);
        await _db.SaveChangesAsync();

        // Return with plain token (SHOW ONCE!)
        return Ok(new ApiConnectionResponseDto
        {
            Id = connection.Id,
            Name = connection.Name,
            CreatedAt = connection.CreatedAt,
            LastUsedAt = connection.LastUsedAt,
            IsActive = connection.IsActive,
            Token = token // ONLY time token is returned
        });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> RevokeConnection(int id)
    {
        var userId = GetUserId();
        var connection = await _db.ApiConnections
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (connection == null)
        {
            return NotFound();
        }

        connection.IsActive = false;
        await _db.SaveChangesAsync();

        return Ok(new { message = "Connection revoked" });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> RenameConnection(int id, CreateApiConnectionDto dto)
    {
        var userId = GetUserId();
        var connection = await _db.ApiConnections
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (connection == null)
        {
            return NotFound();
        }

        connection.Name = dto.Name;
        await _db.SaveChangesAsync();

        return Ok(new { message = "Connection renamed" });
    }

    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.Parse(userIdClaim ?? "0");
    }
}
