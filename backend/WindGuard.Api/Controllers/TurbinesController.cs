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
[Route("api/parks/{parkId:int}/turbines")]
[Produces("application/json")]
public sealed class TurbinesController(WindGuardDbContext db, ParkAccessService access) : ControllerBase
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
        if (!await access.CanRead(User, parkId)) return Forbid();
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();

        var query = db.Turbines.AsNoTracking().Where(t => t.ParkId == parkId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.Name.Contains(search) || t.Manufacturer.Contains(search) || t.Model.Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(t => t.Status == status);
        var total = await query.CountAsync();
        var items = await query.OrderBy(t => t.Id).Skip((page - 1) * pageSize)
            .Take(pageSize).ToListAsync();
        return Ok(Paging.Create(items.Select(TurbineResponse.From).ToList(),
            page, pageSize, total, $"/api/parks/{parkId}/turbines", search, status));
    }

    [HttpGet("{turbineId:int}")]
    [ProducesResponseType(typeof(TurbineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurbineResponse>> Get(int parkId, int turbineId)
    {
        if (!await access.CanRead(User, parkId)) return Forbid();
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
        if (!await access.CanManage(User, parkId)) return Forbid();
        if (!await db.Parks.AnyAsync(p => p.Id == parkId)) return NotFound();
        if (await db.Turbines.AnyAsync(t => t.ParkId == parkId && t.Name == request.Name.Trim()))
            return Conflict(new { message = "Jėgainės pavadinimas šiame parke jau naudojamas." });

        var turbine = new WindTurbine
        {
            ParkId = parkId, Name = request.Name.Trim(), Manufacturer = request.Manufacturer.Trim(),
            Model = request.Model.Trim(), RatedPowerKw = request.RatedPowerKw, Status = request.Status
        };
        db.Turbines.Add(turbine);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { parkId, turbineId = turbine.Id }, TurbineResponse.From(turbine));
    }

    [HttpPut("{turbineId:int}")]
    [ProducesResponseType(typeof(TurbineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurbineResponse>> Update(
        int parkId, int turbineId, [FromBody] TurbineRequest request)
    {
        if (!await access.CanManage(User, parkId)) return Forbid();
        var turbine = await db.Turbines.FirstOrDefaultAsync(t => t.Id == turbineId && t.ParkId == parkId);
        if (turbine is null) return NotFound();
        if (await db.Turbines.AnyAsync(t => t.ParkId == parkId && t.Id != turbineId && t.Name == request.Name.Trim()))
            return Conflict(new { message = "Jėgainės pavadinimas šiame parke jau naudojamas." });

        turbine.Name = request.Name.Trim();
        turbine.Manufacturer = request.Manufacturer.Trim();
        turbine.Model = request.Model.Trim();
        turbine.RatedPowerKw = request.RatedPowerKw;
        turbine.Status = request.Status;
        await db.SaveChangesAsync();
        return Ok(TurbineResponse.From(turbine));
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpDelete("{turbineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int parkId, int turbineId)
    {
        var turbine = await db.Turbines.FirstOrDefaultAsync(t => t.Id == turbineId && t.ParkId == parkId);
        if (turbine is null) return NotFound();
        if (await db.Faults.AnyAsync(f => f.TurbineId == turbineId))
            return Conflict(new { message = "Negalima šalinti jėgainės su gedimais." });
        db.Turbines.Remove(turbine);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
