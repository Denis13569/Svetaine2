using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Auth;

/// <summary>All permission checks are server-side and scoped to the specific park.</summary>
public sealed class ParkAccessService(WindGuardDbContext db)
{
    public static int? UserId(ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirstValue("sub"), out var id) ? id : null;

    public static bool IsAdmin(ClaimsPrincipal user) => user.IsInRole(Roles.Administrator);
    public static bool IsManager(ClaimsPrincipal user) => user.IsInRole(Roles.Manager);
    public static bool IsTechnician(ClaimsPrincipal user) => user.IsInRole(Roles.Technician);

    private async Task<bool> Member(ClaimsPrincipal user, int parkId)
    {
        var id = UserId(user);
        return id.HasValue && await db.ParkMemberships.AsNoTracking()
            .AnyAsync(m => m.UserId == id.Value && m.ParkId == parkId);
    }

    public async Task<bool> CanRead(ClaimsPrincipal user, int parkId) =>
        IsAdmin(user) || await Member(user, parkId);

    public async Task<bool> CanManage(ClaimsPrincipal user, int parkId) =>
        IsAdmin(user) || (IsManager(user) && await Member(user, parkId));

    public async Task<bool> CanCreateFault(ClaimsPrincipal user, int parkId) =>
        IsAdmin(user) || await Member(user, parkId);

    public async Task<bool> CanEditFault(ClaimsPrincipal user, int parkId, int faultId)
    {
        if (await CanManage(user, parkId)) return true;
        if (!IsTechnician(user) || !await Member(user, parkId)) return false;
        var id = UserId(user);
        return id.HasValue && await db.FaultAssignments.AsNoTracking()
            .AnyAsync(a => a.FaultId == faultId && a.TechnicianUserId == id.Value);
    }

    public IQueryable<WindPark> VisibleParks(ClaimsPrincipal user)
    {
        if (IsAdmin(user)) return db.Parks.AsNoTracking();
        var id = UserId(user) ?? -1;
        return db.Parks.AsNoTracking()
            .Where(p => db.ParkMemberships.Any(m => m.ParkId == p.Id && m.UserId == id));
    }
}
