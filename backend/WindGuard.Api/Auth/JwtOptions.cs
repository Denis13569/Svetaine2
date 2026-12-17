namespace WindGuard.Api.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "WindGuard";
    public string Audience { get; set; } = "WindGuard.Client";
    public string SigningKey { get; set; } = "";
    public int AccessMinutes { get; set; } = 15;
    public int RefreshDays { get; set; } = 7;
}
