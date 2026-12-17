using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Auth;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Controllers;

/// <summary>Scoped technician directory for a park manager assigning fault work.</summary>
[ApiController]
[Authorize(Roles = Roles.ManagerOrAdministrator)]
[Route("api/parks/{parkId:int}/technicians")]
public sealed class ParkTechniciansController(WindGuardDbContext db, ParkAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int parkId)
    {
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();
        if (!await access.CanManage(User, parkId)) return Forbid();
        var technicians = await db.ParkMemberships.AsNoTracking()
            .Where(m => m.ParkId == parkId && m.User.Role == Roles.Technician && m.User.IsActive)
            .OrderBy(m => m.User.DisplayName)
            .Select(m => new {
                id = m.UserId,
                email = m.User.Email,
                displayName = m.User.DisplayName,
                role = m.User.Role,
                isActive = m.User.IsActive
            })
            .ToListAsync();
        return Ok(technicians);
    }
}
