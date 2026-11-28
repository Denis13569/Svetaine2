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
    // LIST: filtering + pagination + navigation links.
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ParkResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ParkResponse>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null, [FromQuery] string? status = null)
    {
        if (!Paging.Valid(page, pageSize)) return BadRequest(Paging.Error);
        search = search?.Trim();
        status = status?.Trim();

        var query = db.Parks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Location.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status == status);

        var total = await query.CountAsync();
        var parks = await query.OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Ok(Paging.Create(parks.Select(ParkResponse.From).ToList(),
            page, pageSize, total, "/api/parks", search: search, status: status));
    }

    [HttpGet("{parkId:int}")]
    [ProducesResponseType(typeof(ParkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ParkResponse>> Get(int parkId)
    {
        var park = await db.Parks.AsNoTracking().FirstOrDefaultAsync(p => p.Id == parkId);
        return park is null ? NotFound() : Ok(ParkResponse.From(park));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ParkResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ParkResponse>> Create([FromBody] ParkRequest request)
    {
        var park = new WindPark
        {
            Name = request.Name.Trim(),
            Location = request.Location.Trim(),
            Description = request.Description?.Trim() ?? "",
            Status = request.Status
        };
        db.Parks.Add(park);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { parkId = park.Id }, ParkResponse.From(park));
    }

    [HttpPut("{parkId:int}")]
    [ProducesResponseType(typeof(ParkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ParkResponse>> Update(int parkId, [FromBody] ParkRequest request)
    {
        var park = await db.Parks.FirstOrDefaultAsync(p => p.Id == parkId);
        if (park is null) return NotFound();

        park.Name = request.Name.Trim();
        park.Location = request.Location.Trim();
        park.Description = request.Description?.Trim() ?? "";
        park.Status = request.Status;
        await db.SaveChangesAsync();

        return Ok(ParkResponse.From(park));
    }

    [HttpDelete("{parkId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int parkId)
    {
        var park = await db.Parks.FindAsync(parkId);
        if (park is null) return NotFound();
        if (await db.Turbines.AnyAsync(t => t.ParkId == parkId))
            return Conflict(new { message = "Negalima šalinti parko, kol jame yra jėgainių." });

        db.Parks.Remove(park);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // Composite resource combining park, turbines and faults.
    [HttpGet("{parkId:int}/summary")]
    [ProducesResponseType(typeof(ParkSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ParkSummary>> Summary(int parkId)
    {
        var park = await db.Parks.AsNoTracking().FirstOrDefaultAsync(p => p.Id == parkId);
        if (park is null) return NotFound();

        var turbines = db.Turbines.AsNoTracking().Where(t => t.ParkId == parkId);
        var faults = db.Faults.AsNoTracking().Where(f => f.Turbine.ParkId == parkId);
        return Ok(new ParkSummary(
            park.Id, park.Name,
            await turbines.CountAsync(),
            await turbines.CountAsync(t => t.Status == "operating"),
            await faults.CountAsync(),
            await faults.CountAsync(f => f.Status == "new" || f.Status == "in_progress"),
            await faults.CountAsync(f => f.Priority == "critical"
                && (f.Status == "new" || f.Status == "in_progress"))));
    }
}
