using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Contracts;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Controllers;

[ApiController]
[Route("api/parks/{parkId:int}/turbines/{turbineId:int}/faults")]
[Produces("application/json")]
public sealed class FaultsController(WindGuardDbContext db) : ControllerBase
{
    private Task<bool> TurbineExists(int parkId, int turbineId) =>
        db.Turbines.AnyAsync(x => x.Id == turbineId && x.ParkId == parkId);

    [HttpGet]
    public async Task<ActionResult<PagedResult<FaultResponse>>> List(
        int parkId, int turbineId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10, [FromQuery] string? search = null,
        [FromQuery] string? priority = null, [FromQuery] string? status = null)
    {
        if (!Paging.Valid(page, pageSize)) return BadRequest(Paging.Error);
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var query = db.Faults.AsNoTracking().Where(x => x.TurbineId == turbineId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Title.Contains(search) || x.Description.Contains(search));
        if (!string.IsNullOrWhiteSpace(priority))
            query = query.Where(x => x.Priority == priority);
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);
        var total = await query.CountAsync();
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();
        return Ok(Paging.Create(items.Select(f => FaultResponse.From(f, parkId)).ToList(),
            page, pageSize, total, $"/api/parks/{parkId}/turbines/{turbineId}/faults"));
    }

    [HttpGet("{faultId:int}")]
    public async Task<ActionResult<FaultResponse>> Get(int parkId, int turbineId, int faultId)
    {
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = await db.Faults.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == faultId && x.TurbineId == turbineId);
        return fault is null ? NotFound() : Ok(FaultResponse.From(fault, parkId));
    }

    [HttpPost]
    public async Task<ActionResult<FaultResponse>> Create(
        int parkId, int turbineId, [FromBody] FaultRequest request)
    {
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = new FaultReport {
            TurbineId = turbineId, Title = request.Title.Trim(),
            Description = request.Description.Trim(), Priority = request.Priority,
            Status = request.Status
        };
        db.Faults.Add(fault);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get),
            new { parkId, turbineId, faultId = fault.Id }, FaultResponse.From(fault, parkId));
    }

    [HttpPut("{faultId:int}")]
    public async Task<ActionResult<FaultResponse>> Update(
        int parkId, int turbineId, int faultId, [FromBody] FaultRequest request)
    {
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = await db.Faults.FirstOrDefaultAsync(x => x.Id == faultId && x.TurbineId == turbineId);
        if (fault is null) return NotFound();
        fault.Title = request.Title.Trim();
        fault.Description = request.Description.Trim();
        fault.Priority = request.Priority;
        fault.Status = request.Status;
        await db.SaveChangesAsync();
        return Ok(FaultResponse.From(fault, parkId));
    }

    [HttpDelete("{faultId:int}")]
    public async Task<IActionResult> Delete(int parkId, int turbineId, int faultId)
    {
        if (!await TurbineExists(parkId, turbineId)) return NotFound();
        var fault = await db.Faults.FirstOrDefaultAsync(x => x.Id == faultId && x.TurbineId == turbineId);
        if (fault is null) return NotFound();
        db.Faults.Remove(fault);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
