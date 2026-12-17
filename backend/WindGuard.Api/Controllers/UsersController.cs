using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Contracts;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;
using WindGuard.Api.Auth;

namespace WindGuard.Api.Controllers;

/// <summary>Role changes and park memberships may only be managed by administrators.</summary>
[ApiController]
[Authorize(Roles = Roles.Administrator)]
[Route("api/users")]
[Produces("application/json")]
public sealed class UsersController(WindGuardDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await db.Users.AsNoTracking().OrderBy(u => u.Id)
            .Select(u => new { u.Id, u.Email, u.DisplayName, u.Role, u.IsActive })
            .ToListAsync());

    [HttpPut("{userId:int}/role")]
    public async Task<IActionResult> ChangeRole(int userId, [FromBody] ChangeRoleRequest request)
    {
        var target = await db.Users.FindAsync(userId);
        if (target is null) return NotFound();

        if (target.Role == Roles.Administrator && request.Role != Roles.Administrator &&
            await db.Users.CountAsync(u => u.Role == Roles.Administrator && u.IsActive) <= 1)
            return Conflict(new { message = "Negalima pašalinti paskutinio administratoriaus." });

        target.Role = request.Role;
        target.TokenVersion++;
        var tokens = await db.RefreshTokens.Where(t => t.UserId == target.Id &&
            t.RevokedAtUtc == null).ToListAsync();
        foreach (var token in tokens) token.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { target.Id, target.Email, target.Role });
    }
}

[ApiController]
[Authorize(Roles = Roles.Administrator)]
[Route("api/parks/{parkId:int}/members")]
[Produces("application/json")]
public sealed class ParkMembersController(WindGuardDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int parkId)
    {
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();
        var members = await db.ParkMemberships.AsNoTracking().Where(m => m.ParkId == parkId)
            .Select(m => new { m.UserId, m.User.Email, m.User.DisplayName, m.User.Role })
            .ToListAsync();
        return Ok(members);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int parkId, [FromBody] MembershipRequest request)
    {
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.UserId);
        if (user is null) return NotFound(new { message = "Naudotojas nerastas." });
        if (!user.IsActive) return Conflict(new { message = "Paskyra neaktyvi." });
        if (await db.ParkMemberships.AnyAsync(m => m.UserId == user.Id && m.ParkId == parkId))
            return Conflict(new { message = "Naudotojas jau turi prieigą prie šio parko." });

        var membership = new ParkMembership { ParkId = parkId, UserId = user.Id };
        db.ParkMemberships.Add(membership);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new { parkId },
            new { membership.Id, membership.ParkId, membership.UserId });
    }

    [HttpDelete("{userId:int}")]
    public async Task<IActionResult> Remove(int parkId, int userId)
    {
        var membership = await db.ParkMemberships.FirstOrDefaultAsync(m =>
            m.ParkId == parkId && m.UserId == userId);
        if (membership is null) return NotFound();
        db.ParkMemberships.Remove(membership);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
