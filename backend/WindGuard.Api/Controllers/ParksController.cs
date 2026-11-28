using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Contracts;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Controllers;

[ApiController]
[Route("api/parks")]
[Produces("application/json")]
public sealed class ParksController(WindGuardDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ParkResponse>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null, [FromQuery] string? status = null)
    {
        if (!Paging.Valid(page, pageSize)) return BadRequest(Paging.Error);
        var query = db.Parks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search) || x.Location.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);
        var total = await query.CountAsync();
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();
        return Ok(Paging.Create(items.Select(ParkResponse.From).ToList(),
            page, pageSize, total, "/api/parks"));
    }

    [HttpGet("{parkId:int}")]
    public async Task<ActionResult<ParkResponse>> Get(int parkId)
    {
        var park = await db.Parks.AsNoTracking().FirstOrDefaultAsync(x => x.Id == parkId);
        return park is null ? NotFound() : Ok(ParkResponse.From(park));
    }

    [HttpPost]
    public async Task<ActionResult<ParkResponse>> Create([FromBody] ParkRequest request)
    {
        var park = new WindPark {
            Name = request.Name.Trim(), Location = request.Location.Trim(),
            Description = request.Description?.Trim() ?? "", Status = request.Status
        };
        db.Parks.Add(park);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { parkId = park.Id }, ParkResponse.From(park));
    }

    [HttpPut("{parkId:int}")]
    public async Task<ActionResult<ParkResponse>> Update(int parkId, [FromBody] ParkRequest request)
    {
        var park = await db.Parks.FindAsync(parkId);
        if (park is null) return NotFound();
        park.Name = request.Name.Trim();
        park.Location = request.Location.Trim();
        park.Description = request.Description?.Trim() ?? "";
        park.Status = request.Status;
        await db.SaveChangesAsync();
        return Ok(ParkResponse.From(park));
    }

    [HttpDelete("{parkId:int}")]
    public async Task<IActionResult> Delete(int parkId)
    {
        var park = await db.Parks.FindAsync(parkId);
        if (park is null) return NotFound();
        if (await db.Turbines.AnyAsync(x => x.ParkId == parkId))
            return Conflict(new { message = "Negalima šalinti parko, kuriame yra jėgainių." });
        db.Parks.Remove(park);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{parkId:int}/summary")]
    public async Task<ActionResult<ParkSummary>> Summary(int parkId)
    {
        var park = await db.Parks.AsNoTracking().FirstOrDefaultAsync(x => x.Id == parkId);
        if (park is null) return NotFound();
        var turbines = db.Turbines.AsNoTracking().Where(x => x.ParkId == parkId);
        var faults = db.Faults.AsNoTracking().Where(x => x.Turbine.ParkId == parkId);
        return Ok(new ParkSummary(
            park.Id, park.Name,
            await turbines.CountAsync(),
            await turbines.CountAsync(x => x.Status == "operating"),
            await faults.CountAsync(),
            await faults.CountAsync(x => x.Status == "new" || x.Status == "in_progress"),
            await faults.CountAsync(x => x.Priority == "critical" &&
                (x.Status == "new" || x.Status == "in_progress"))));
    }
}
