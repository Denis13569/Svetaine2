using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Auth;
using WindGuard.Api.Data;

namespace WindGuard.Api.Controllers;

/// <summary>Read-only fault assignment information; writes remain in FaultsController.</summary>
[ApiController]
[Authorize]
[Route("api/parks/{parkId:int}/turbines/{turbineId:int}/faults/{faultId:int}/assignment")]
public sealed class FaultAssignmentReadController(WindGuardDbContext db, ParkAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(int parkId, int turbineId, int faultId)
    {
        if (!await access.CanRead(User, parkId)) return Forbid();
        if (!await db.Faults.AsNoTracking().AnyAsync(f =>
            f.Id == faultId && f.TurbineId == turbineId && f.Turbine.ParkId == parkId))
            return NotFound();

        var technicianId = await db.FaultAssignments.AsNoTracking()
            .Where(x => x.FaultId == faultId)
            .Select(x => (int?)x.TechnicianUserId)
            .FirstOrDefaultAsync();
        return Ok(new { technicianUserId = technicianId });
    }
}
