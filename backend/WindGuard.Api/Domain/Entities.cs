namespace WindGuard.Api.Domain;

public sealed class WindPark
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<WindTurbine> Turbines { get; set; } = [];
}

public sealed class WindTurbine
{
    public int Id { get; set; }
    public int ParkId { get; set; }
    public WindPark Park { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Model { get; set; } = "";
    public decimal RatedPowerKw { get; set; }
    public string Status { get; set; } = "operating";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<FaultReport> Faults { get; set; } = [];
}

public sealed class FaultReport
{
    public int Id { get; set; }
    public int TurbineId { get; set; }
    public WindTurbine Turbine { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Priority { get; set; } = "medium";
    public string Status { get; set; } = "new";
    public DateTime ReportedAt { get; set; } = DateTime.UtcNow;
}
