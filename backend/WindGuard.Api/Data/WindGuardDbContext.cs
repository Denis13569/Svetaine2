using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Domain;

namespace WindGuard.Api.Data;

public sealed class WindGuardDbContext(DbContextOptions<WindGuardDbContext> options) : DbContext(options)
{
    public DbSet<WindPark> Parks => Set<WindPark>();
    public DbSet<WindTurbine> Turbines => Set<WindTurbine>();
    public DbSet<FaultReport> Faults => Set<FaultReport>();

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
    }
}
