using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Auth;
using WindGuard.Api.Contracts;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Controllers;

[ApiController]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[Route("api/parks/{parkId:int}/turbines/{turbineId:int}/faults")]
[Produces("application/json")]
public sealed class FaultsController(WindGuardDbContext db, ParkAccessService access) : ControllerBase
{
    private Task<bool> TurbineExists(int parkId, int turbineId) =>
        db.Turbines.AnyAsync(t => t.Id == turbineId && t.ParkId == parkId);

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<FaultResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<FaultResponse>>> List(
        int parkId, int turbineId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10, [FromQuery] string? search = null,
        [FromQuery] string? priority = null, [FromQuery] string? status = null)
    {
        if (!Paging.Valid(page, pageSize)) return BadRequest(Paging.Error);
        if (!await access.CanRead(User, parkId)) return Forbid();
        if (!await TurbineExists(parkId, turbineId)) return NotFound();

        var query = db.Faults.AsNoTracking().Where(f => f.TurbineId == turbineId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(f => f.Title.Contains(search) || f.Description.Contains(search));
        if (!string.IsNullOrWhiteSpace(priority)) query = query.Where(f => f.Priority == priority);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(f => f.Status == status);

        var total = await query.CountAsync();
        var items = await query.OrderBy(f => f.Id).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();
        return Ok(Paging.Create(items.Select(f => FaultResponse.From(f, parkId)).ToList(),
            page, pageSize, total, $"/api/parks/{parkId}/turbines/{turbineId}/faults", search, status, priority));
    }

    [HttpGet("{faultId:int}")]
    [ProducesResponseType(typeof(FaultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FaultResponse>> Get(int parkId, int turbineId, int faultId)
    {
        if (!await access.CanRead(User, parkId)) return Forbid();
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = await db.Faults.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == faultId && f.TurbineId == turbineId);
        return fault is null ? NotFound() : Ok(FaultResponse.From(fault, parkId));
    }

    [HttpPost]
    [ProducesResponseType(typeof(FaultResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FaultResponse>> Create(
        int parkId, int turbineId, [FromBody] FaultRequest request)
    {
        if (!await access.CanCreateFault(User, parkId)) return Forbid();
        if (!await TurbineExists(parkId, turbineId)) return NotFound();

        var fault = new FaultReport
        {
            TurbineId = turbineId, Title = request.Title.Trim(),
            Description = request.Description.Trim(), Priority = request.Priority, Status = request.Status
        };
        db.Faults.Add(fault);
        await db.SaveChangesAsync();

        if (ParkAccessService.IsTechnician(User))
        {
            var id = ParkAccessService.UserId(User);
            if (id.HasValue)
            {
                db.FaultAssignments.Add(new FaultAssignment
                {
                    FaultId = fault.Id, TechnicianUserId = id.Value
                });
                await db.SaveChangesAsync();
            }
        }
        return CreatedAtAction(nameof(Get),
            new { parkId, turbineId, faultId = fault.Id }, FaultResponse.From(fault, parkId));
    }

    [HttpPut("{faultId:int}")]
    [ProducesResponseType(typeof(FaultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FaultResponse>> Update(
        int parkId, int turbineId, int faultId, [FromBody] FaultRequest request)
    {
        if (!await access.CanRead(User, parkId)) return Forbid();
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = await db.Faults.FirstOrDefaultAsync(f => f.Id == faultId && f.TurbineId == turbineId);
        if (fault is null) return NotFound();
        if (!await access.CanEditFault(User, parkId, faultId)) return Forbid();

        fault.Title = request.Title.Trim();
        fault.Description = request.Description.Trim();
        fault.Priority = request.Priority;
        fault.Status = request.Status;
        await db.SaveChangesAsync();
        return Ok(FaultResponse.From(fault, parkId));
    }

    [Authorize(Roles = Roles.ManagerOrAdministrator)]
    [HttpDelete("{faultId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int parkId, int turbineId, int faultId)
    {
        if (!await access.CanManage(User, parkId)) return Forbid();
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = await db.Faults.FirstOrDefaultAsync(f => f.Id == faultId && f.TurbineId == turbineId);
        if (fault is null) return NotFound();

        db.Faults.Remove(fault);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = Roles.ManagerOrAdministrator)]
    [HttpPut("{faultId:int}/assignment")]
    public async Task<IActionResult> Assign(int parkId, int turbineId, int faultId,
        [FromBody] AssignmentRequest request)
    {
        if (!await access.CanManage(User, parkId)) return Forbid();
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        if (!await db.Faults.AnyAsync(f => f.Id == faultId && f.TurbineId == turbineId)) return NotFound();

        var technician = await db.Users.AsNoTracking().FirstOrDefaultAsync(u =>
            u.Id == request.TechnicianUserId && u.Role == Roles.Technician && u.IsActive);
        if (technician is null) return BadRequest(new { message = "Aktyvus technikas nerastas." });
        if (!await db.ParkMemberships.AnyAsync(m =>
            m.UserId == technician.Id && m.ParkId == parkId))
            return Conflict(new { message = "Technikas nepriskirtas šiam parkui." });

        var assignment = await db.FaultAssignments.FindAsync(faultId);
        if (assignment is null)
            db.FaultAssignments.Add(new FaultAssignment
            {
                FaultId = faultId, TechnicianUserId = technician.Id
            });
        else
        {
            assignment.TechnicianUserId = technician.Id;
            assignment.AssignedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        return Ok(new { faultId, technicianUserId = technician.Id });
    }
}
