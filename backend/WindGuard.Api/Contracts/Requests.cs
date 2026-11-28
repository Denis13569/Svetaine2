using System.ComponentModel.DataAnnotations;

namespace WindGuard.Api.Contracts;

public sealed class ParkRequest
{
    [Required, NotBlank, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, NotBlank, StringLength(160, MinimumLength = 2)]
    public string Location { get; set; } = "";

    [StringLength(1000)]
    public string? Description { get; set; } = "";

    [Required, RegularExpression("^(active|planned|inactive)$")]
    public string Status { get; set; } = "active";
}

public sealed class TurbineRequest
{
    [Required, NotBlank, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, NotBlank, StringLength(120, MinimumLength = 2)]
    public string Manufacturer { get; set; } = "";

    [Required, NotBlank, StringLength(120, MinimumLength = 2)]
    public string Model { get; set; } = "";

    [Range(typeof(decimal), "0.01", "100000.00")]
    public decimal RatedPowerKw { get; set; }

    [Required, RegularExpression("^(operating|stopped|maintenance)$")]
    public string Status { get; set; } = "operating";
}

public sealed class FaultRequest
{
    [Required, NotBlank, StringLength(160, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required, NotBlank, StringLength(2000, MinimumLength = 5)]
    public string Description { get; set; } = "";

    [Required, RegularExpression("^(low|medium|high|critical)$")]
    public string Priority { get; set; } = "medium";

    [Required, RegularExpression("^(new|in_progress|resolved|closed)$")]
    public string Status { get; set; } = "new";
}
