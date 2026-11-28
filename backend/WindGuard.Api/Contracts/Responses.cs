using WindGuard.Api.Domain;

namespace WindGuard.Api.Contracts;

public sealed record ResourceLink(string Href);
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items, int Page, int PageSize, int Total, int TotalPages,
    IReadOnlyDictionary<string, ResourceLink> Links);

public sealed record ParkResponse(
    int Id, string Name, string Location, string Description, string Status, DateTime CreatedAt,
    IReadOnlyDictionary<string, ResourceLink> Links)
{
    public static ParkResponse From(WindPark p) => new(
        p.Id, p.Name, p.Location, p.Description, p.Status, p.CreatedAt,
        new Dictionary<string, ResourceLink> {
            ["self"] = new($"/api/parks/{p.Id}"),
            ["turbines"] = new($"/api/parks/{p.Id}/turbines"),
            ["summary"] = new($"/api/parks/{p.Id}/summary")
        });
}

public sealed record TurbineResponse(
    int Id, int ParkId, string Name, string Manufacturer, string Model,
    decimal RatedPowerKw, string Status, DateTime CreatedAt,
    IReadOnlyDictionary<string, ResourceLink> Links)
{
    public static TurbineResponse From(WindTurbine t) => new(
        t.Id, t.ParkId, t.Name, t.Manufacturer, t.Model, t.RatedPowerKw, t.Status, t.CreatedAt,
        new Dictionary<string, ResourceLink> {
            ["self"] = new($"/api/parks/{t.ParkId}/turbines/{t.Id}"),
            ["park"] = new($"/api/parks/{t.ParkId}"),
            ["faults"] = new($"/api/parks/{t.ParkId}/turbines/{t.Id}/faults")
        });
}

public sealed record FaultResponse(
    int Id, int ParkId, int TurbineId, string Title, string Description, string Priority,
    string Status, DateTime ReportedAt, IReadOnlyDictionary<string, ResourceLink> Links)
{
    public static FaultResponse From(FaultReport f, int parkId) => new(
        f.Id, parkId, f.TurbineId, f.Title, f.Description, f.Priority, f.Status, f.ReportedAt,
        new Dictionary<string, ResourceLink> {
            ["self"] = new($"/api/parks/{parkId}/turbines/{f.TurbineId}/faults/{f.Id}"),
            ["turbine"] = new($"/api/parks/{parkId}/turbines/{f.TurbineId}"),
            ["park"] = new($"/api/parks/{parkId}")
        });
}

public sealed record ParkSummary(
    int ParkId, string ParkName, int TotalTurbines, int OperatingTurbines,
    int TotalFaults, int ActiveFaults, int CriticalFaults);
