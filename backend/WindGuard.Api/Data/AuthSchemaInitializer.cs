using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Data;

/// <summary>
/// Non-destructive L1 -> L2 upgrade: L1 used EnsureCreated and has no EF migration history.
/// CREATE TABLE IF NOT EXISTS preserves all existing parks, turbines and faults.
/// This is a lab transition only; production schema evolution should use migrations.
/// </summary>
public static class AuthSchemaInitializer
{
    public static async Task EnsureAuthTablesAsync(WindGuardDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS users (
              Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
              Email VARCHAR(256) NOT NULL,
              DisplayName VARCHAR(120) NOT NULL,
              PasswordHash VARCHAR(512) NOT NULL,
              Role VARCHAR(20) NOT NULL,
              IsActive TINYINT(1) NOT NULL,
              TokenVersion INT NOT NULL,
              CreatedAtUtc DATETIME(6) NOT NULL,
              UNIQUE KEY IX_users_Email (Email)
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS park_memberships (
              Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
              UserId INT NOT NULL,
              ParkId INT NOT NULL,
              CreatedAtUtc DATETIME(6) NOT NULL,
              UNIQUE KEY IX_park_memberships_UserId_ParkId (UserId, ParkId),
              KEY IX_park_memberships_ParkId (ParkId),
              CONSTRAINT FK_membership_user FOREIGN KEY (UserId) REFERENCES users (Id) ON DELETE CASCADE,
              CONSTRAINT FK_membership_park FOREIGN KEY (ParkId) REFERENCES wind_parks (Id) ON DELETE CASCADE
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS refresh_tokens (
              Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
              UserId INT NOT NULL,
              TokenHash VARCHAR(64) NOT NULL,
              CreatedAtUtc DATETIME(6) NOT NULL,
              ExpiresAtUtc DATETIME(6) NOT NULL,
              RevokedAtUtc DATETIME(6) NULL,
              ReplacedByTokenHash VARCHAR(64) NULL,
              UNIQUE KEY IX_refresh_tokens_TokenHash (TokenHash),
              KEY IX_refresh_tokens_UserId (UserId),
              CONSTRAINT FK_refresh_user FOREIGN KEY (UserId) REFERENCES users (Id) ON DELETE CASCADE
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS fault_assignments (
              FaultId INT NOT NULL PRIMARY KEY,
              TechnicianUserId INT NOT NULL,
              AssignedAtUtc DATETIME(6) NOT NULL,
              KEY IX_fault_assignments_TechnicianUserId (TechnicianUserId),
              CONSTRAINT FK_assignment_fault FOREIGN KEY (FaultId) REFERENCES fault_reports (Id) ON DELETE CASCADE,
              CONSTRAINT FK_assignment_user FOREIGN KEY (TechnicianUserId) REFERENCES users (Id) ON DELETE RESTRICT
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """);
    }

    public static async Task BootstrapAdminAsync(WindGuardDbContext db, IConfiguration config,
        ILogger logger)
    {
        var email = config["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = config["BootstrapAdmin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            if (!await db.Users.AnyAsync(u => u.Role == Roles.Administrator))
                logger.LogWarning("Nėra administratoriaus. Nustatykite BootstrapAdmin__Email ir BootstrapAdmin__Password.");
            return;
        }

        if (password.Length < 12)
            throw new InvalidOperationException("Bootstrap admin slaptažodis turi būti bent 12 simbolių.");
        if (await db.Users.AnyAsync(u => u.Role == Roles.Administrator))
            return;
        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException("Bootstrap admin el. paštas jau registruotas kaip paprastas naudotojas.");

        var admin = new AppUser
        {
            Email = email,
            DisplayName = "Sistemos administratorius",
            Role = Roles.Administrator
        };
        admin.PasswordHash = new PasswordHasher<AppUser>().HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Sukurtas pradinis administratorius: {Email}.", email);
    }
}
