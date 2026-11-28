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
    [ProducesResponseType(typeof(PagedResult<TurbineResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<TurbineResponse>>> List(
        int parkId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null, [FromQuery] string? status = null)
    {
        if (!Paging.Valid(page, pageSize)) return BadRequest(Paging.Error);
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();
        search = search?.Trim();
        status = status?.Trim();

        var query = db.Turbines.AsNoTracking().Where(t => t.ParkId == parkId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.Name.Contains(search)
                || t.Manufacturer.Contains(search) || t.Model.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(t => t.Status == status);

        var total = await query.CountAsync();
        var turbines = await query.OrderBy(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return Ok(Paging.Create(turbines.Select(TurbineResponse.From).ToList(),
            page, pageSize, total, $"/api/parks/{parkId}/turbines",
            search: search, status: status));
    }

    [HttpGet("{turbineId:int}")]
    [ProducesResponseType(typeof(TurbineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurbineResponse>> Get(int parkId, int turbineId)
    {
        var turbine = await db.Turbines.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == turbineId && t.ParkId == parkId);
        return turbine is null ? NotFound() : Ok(TurbineResponse.From(turbine));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TurbineResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurbineResponse>> Create(int parkId, [FromBody] TurbineRequest request)
    {
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();
        var name = request.Name.Trim();
        if (await NameTaken(parkId, name))
            return Conflict(new { message = "Šiame parke jau yra jėgainė tokiu pavadinimu." });

        var turbine = new WindTurbine
        {
            ParkId = parkId,
            Name = name,
            Manufacturer = request.Manufacturer.Trim(),
            Model = request.Model.Trim(),
            RatedPowerKw = request.RatedPowerKw,
            Status = request.Status
        };
        db.Turbines.Add(turbine);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // A parallel request may have inserted the same (parkId, name).
            if (await NameTaken(parkId, name))
                return Conflict(new { message = "Šiame parke jau yra jėgainė tokiu pavadinimu." });
            throw;
        }
        return CreatedAtAction(nameof(Get),
            new { parkId, turbineId = turbine.Id }, TurbineResponse.From(turbine));
    }

    [HttpPut("{turbineId:int}")]
    [ProducesResponseType(typeof(TurbineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurbineResponse>> Update(
        int parkId, int turbineId, [FromBody] TurbineRequest request)
    {
        var turbine = await db.Turbines
            .FirstOrDefaultAsync(t => t.Id == turbineId && t.ParkId == parkId);
        if (turbine is null) return NotFound();
        var name = request.Name.Trim();
        if (await NameTaken(parkId, name, turbineId))
            return Conflict(new { message = "Šiame parke jau yra jėgainė tokiu pavadinimu." });

        turbine.Name = name;
        turbine.Manufacturer = request.Manufacturer.Trim();
        turbine.Model = request.Model.Trim();
        turbine.RatedPowerKw = request.RatedPowerKw;
        turbine.Status = request.Status;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (await NameTaken(parkId, name, turbineId))
                return Conflict(new { message = "Šiame parke jau yra jėgainė tokiu pavadinimu." });
            throw;
        }
        return Ok(TurbineResponse.From(turbine));
    }

    [HttpDelete("{turbineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int parkId, int turbineId)
    {
        var turbine = await db.Turbines
            .FirstOrDefaultAsync(t => t.Id == turbineId && t.ParkId == parkId);
        if (turbine is null) return NotFound();
        if (await db.Faults.AnyAsync(f => f.TurbineId == turbineId))
            return Conflict(new { message = "Negalima šalinti jėgainės, turinčios gedimų." });

        db.Turbines.Remove(turbine);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private Task<bool> NameTaken(int parkId, string name, int excludeId = 0) =>
        db.Turbines.AsNoTracking().AnyAsync(t =>
            t.ParkId == parkId && t.Name == name && t.Id != excludeId);
}
