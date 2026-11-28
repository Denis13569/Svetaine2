using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Contracts;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Controllers;

[ApiController]
[Route("api/parks/{parkId:int}/turbines")]
[Produces("application/json")]
public sealed class TurbinesController(WindGuardDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TurbineResponse>>> List(
        int parkId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null, [FromQuery] string? status = null)
    {
        if (!Paging.Valid(page, pageSize)) return BadRequest(Paging.Error);
        if (!await db.Parks.AnyAsync(x => x.Id == parkId)) return NotFound();
        var query = db.Turbines.AsNoTracking().Where(x => x.ParkId == parkId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search) || x.Model.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);
        var total = await query.CountAsync();
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();
        return Ok(Paging.Create(items.Select(TurbineResponse.From).ToList(),
            page, pageSize, total, $"/api/parks/{parkId}/turbines"));
    }

    [HttpGet("{turbineId:int}")]
    public async Task<ActionResult<TurbineResponse>> Get(int parkId, int turbineId)
    {
        var turbine = await db.Turbines.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == turbineId && x.ParkId == parkId);
        return turbine is null ? NotFound() : Ok(TurbineResponse.From(turbine));
    }

    [HttpPost]
    public async Task<ActionResult<TurbineResponse>> Create(int parkId, [FromBody] TurbineRequest request)
    {
        if (!await db.Parks.AnyAsync(x => x.Id == parkId)) return NotFound();
        if (await db.Turbines.AnyAsync(x => x.ParkId == parkId && x.Name == request.Name.Trim()))
            return Conflict(new { message = "Šiame parke jėgainė tokiu pavadinimu jau egzistuoja." });
        var turbine = new WindTurbine {
            ParkId = parkId, Name = request.Name.Trim(), Manufacturer = request.Manufacturer.Trim(),
            Model = request.Model.Trim(), RatedPowerKw = request.RatedPowerKw, Status = request.Status
        };
        db.Turbines.Add(turbine);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { parkId, turbineId = turbine.Id }, TurbineResponse.From(turbine));
    }

    [HttpPut("{turbineId:int}")]
    public async Task<ActionResult<TurbineResponse>> Update(
        int parkId, int turbineId, [FromBody] TurbineRequest request)
    {
        var turbine = await db.Turbines.FirstOrDefaultAsync(x => x.Id == turbineId && x.ParkId == parkId);
        if (turbine is null) return NotFound();
        if (await db.Turbines.AnyAsync(x => x.ParkId == parkId &&
            x.Id != turbineId && x.Name == request.Name.Trim()))
            return Conflict(new { message = "Šiame parke jėgainė tokiu pavadinimu jau egzistuoja." });
        turbine.Name = request.Name.Trim();
        turbine.Manufacturer = request.Manufacturer.Trim();
        turbine.Model = request.Model.Trim();
        turbine.RatedPowerKw = request.RatedPowerKw;
        turbine.Status = request.Status;
        await db.SaveChangesAsync();
        return Ok(TurbineResponse.From(turbine));
    }

    [HttpDelete("{turbineId:int}")]
    public async Task<IActionResult> Delete(int parkId, int turbineId)
    {
        var turbine = await db.Turbines.FirstOrDefaultAsync(x => x.Id == turbineId && x.ParkId == parkId);
        if (turbine is null) return NotFound();
        if (await db.Faults.AnyAsync(x => x.TurbineId == turbineId))
            return Conflict(new { message = "Negalima šalinti jėgainės, turinčios gedimų įrašų." });
        db.Turbines.Remove(turbine);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
