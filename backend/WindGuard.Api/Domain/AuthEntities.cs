namespace WindGuard.Api.Domain;

public static class Roles
{
    public const string Administrator = "administrator";
    public const string Manager = "manager";
    public const string Technician = "technician";
    public const string ManagerOrAdministrator = Manager + "," + Administrator;
}

public sealed class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Technician;
    public bool IsActive { get; set; } = true;
    public int TokenVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ParkMembership
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int ParkId { get; set; }
    public WindPark Park { get; set; } = null!;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StoredRefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string TokenHash { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
}

public sealed class FaultAssignment
{
    public int FaultId { get; set; }
    public FaultReport Fault { get; set; } = null!;
    public int TechnicianUserId { get; set; }
    public AppUser Technician { get; set; } = null!;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}
