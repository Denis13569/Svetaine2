using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Data;

public sealed class WindGuardDbContext(DbContextOptions<WindGuardDbContext> options) : DbContext(options)
{
    public DbSet<WindPark> Parks => Set<WindPark>();
    public DbSet<WindTurbine> Turbines => Set<WindTurbine>();
    public DbSet<FaultReport> Faults => Set<FaultReport>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<ParkMembership> ParkMemberships => Set<ParkMembership>();
    public DbSet<StoredRefreshToken> RefreshTokens => Set<StoredRefreshToken>();
    public DbSet<FaultAssignment> FaultAssignments => Set<FaultAssignment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<WindPark>(e =>
        {
            e.ToTable("wind_parks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Location).HasMaxLength(160).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasMany(x => x.Turbines).WithOne(x => x.Park)
                .HasForeignKey(x => x.ParkId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<WindTurbine>(e =>
        {
            e.ToTable("wind_turbines");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Manufacturer).HasMaxLength(120).IsRequired();
            e.Property(x => x.Model).HasMaxLength(120).IsRequired();
            e.Property(x => x.RatedPowerKw).HasPrecision(12, 2);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.ParkId, x.Name }).IsUnique();
            e.HasMany(x => x.Faults).WithOne(x => x.Turbine)
                .HasForeignKey(x => x.TurbineId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<FaultReport>(e =>
        {
            e.ToTable("fault_reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(160).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Priority).HasMaxLength(20).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.TurbineId, x.Status });
        });

        model.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
            e.Property(x => x.Role).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });

        model.Entity<ParkMembership>(e =>
        {
            e.ToTable("park_memberships");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.ParkId }).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Park).WithMany().HasForeignKey(x => x.ParkId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<StoredRefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<FaultAssignment>(e =>
        {
            e.ToTable("fault_assignments");
            e.HasKey(x => x.FaultId);
            e.HasOne(x => x.Fault).WithOne().HasForeignKey<FaultAssignment>(x => x.FaultId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Technician).WithMany().HasForeignKey(x => x.TechnicianUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
