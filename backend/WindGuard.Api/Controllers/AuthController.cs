using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Auth;
using WindGuard.Api.Contracts;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(
    WindGuardDbContext db, TokenService tokens, PasswordHasher<AppUser> passwords) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var name = request.DisplayName.Trim();
        if (name.Length < 2) return BadRequest(new { message = "Vardas negali būti tuščias." });
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Paskyra su šiuo el. paštu jau egzistuoja." });

        // Public registration can NEVER choose manager or administrator.
        var user = new AppUser { Email = email, DisplayName = name, Role = Roles.Technician };
        user.PasswordHash = passwords.HashPassword(user, request.Password);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (await db.Users.AnyAsync(u => u.Email == email))
                return Conflict(new { message = "Paskyra su šiuo el. paštu jau egzistuoja." });
            throw;
        }
        var issued = tokens.Issue(user);
        db.RefreshTokens.Add(issued.Stored);
        await db.SaveChangesAsync();
        return StatusCode(201, issued.Response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !user.IsActive ||
            passwords.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Neteisingi prisijungimo duomenys." });

        var issued = tokens.Issue(user);
        db.RefreshTokens.Add(issued.Stored);
        await db.SaveChangesAsync();
        return Ok(issued.Response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        var hash = TokenService.HashRefreshToken(request.RefreshToken);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var saved = await db.RefreshTokens.Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (saved is null)
            return Unauthorized(new { message = "Netinkamas atnaujinimo žetonas." });

        if (saved.RevokedAtUtc is not null)
        {
            // Refresh token reuse: revoke the user's sessions, including access tokens.
            var activeTokens = await db.RefreshTokens
                .Where(t => t.UserId == saved.UserId && t.RevokedAtUtc == null).ToListAsync();
            foreach (var item in activeTokens) item.RevokedAtUtc = DateTime.UtcNow;
            saved.User.TokenVersion++;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Unauthorized(new { message = "Atnaujinimo žetonas jau panaudotas." });
        }

        if (!saved.User.IsActive || saved.ExpiresAtUtc <= DateTime.UtcNow)
            return Unauthorized(new { message = "Atnaujinimo žetonas nebegalioja." });

        var issued = tokens.Issue(saved.User);
        saved.RevokedAtUtc = DateTime.UtcNow;
        saved.ReplacedByTokenHash = issued.Stored.TokenHash;
        db.RefreshTokens.Add(issued.Stored);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(issued.Response);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var id = ParkAccessService.UserId(User);
        if (id is null) return Unauthorized();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id.Value);
        if (user is null) return Unauthorized();

        user.TokenVersion++;  // Immediately invalidates all existing access tokens.
        var activeTokens = await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null).ToListAsync();
        foreach (var item in activeTokens) item.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var id = ParkAccessService.UserId(User);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return Unauthorized();
        var parks = await db.ParkMemberships.AsNoTracking()
            .Where(m => m.UserId == user.Id).Select(m => m.ParkId).ToListAsync();
        return Ok(new { user.Id, user.Email, user.DisplayName, user.Role, user.IsActive, parkIds = parks });
    }
}
