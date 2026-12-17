using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WindGuard.Api.Auth;
using WindGuard.Api.Data;
using WindGuard.Api.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new()
{
    Title = "WindGuard REST API",
    Version = "v2",
    Description = "Vėjo parkai, jėgainės ir gedimai. JWT, 3 rolės, refresh token rotacija."
}));

var connection = builder.Configuration.GetConnectionString("WindGuard")
    ?? throw new InvalidOperationException("Nenustatyta ConnectionStrings:WindGuard.");
builder.Services.AddDbContext<WindGuardDbContext>(options => options.UseMySQL(connection));

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 32)
    throw new InvalidOperationException("Nustatykite Jwt__SigningKey (bent 32 UTF-8 baitų) kaip aplinkos kintamąjį arba user-secret.");
if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience))
    throw new InvalidOperationException("Nustatykite Jwt:Issuer ir Jwt:Audience.");
if (jwt.AccessMinutes is < 1 or > 60 || jwt.RefreshDays is < 1 or > 30)
    throw new InvalidOperationException("Leistina JWT trukmė: access 1–60 min., refresh 1–30 dienų.");

builder.Services.AddSingleton(jwt);
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<ParkAccessService>();
builder.Services.AddScoped<PasswordHasher<AppUser>>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = "role",
            NameClaimType = "sub",
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var claims = context.Principal;
                var sub = claims?.FindFirst("sub")?.Value;
                var role = claims?.FindFirst("role")?.Value;
                var version = claims?.FindFirst("ver")?.Value;
                if (!int.TryParse(sub, out var userId) || !int.TryParse(version, out var tokenVersion))
                {
                    context.Fail("Trūksta JWT naudotojo ID arba versijos.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<WindGuardDbContext>();
                var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
                if (user is null || !user.IsActive || user.Role != role || user.TokenVersion != tokenVersion)
                    context.Fail("JWT atšauktas, naudotojas neaktyvus arba pasikeitė teisės.");
            }
        };
    });
builder.Services.AddAuthorization();

// CORS in production is restricted to explicitly configured frontend origins.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (builder.Environment.IsDevelopment())
    allowedOrigins = allowedOrigins.Append("http://localhost:5173").Distinct().ToArray();
builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "docs";
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "WindGuard API");
    });
    // The policy is applied globally below for both local and hosted frontend.
}

if (app.Configuration.GetValue("Database:InitializeOnStartup", app.Environment.IsDevelopment()))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<WindGuardDbContext>();
    // The L1 database was created using EnsureCreated and lacks EF migration history.
    await db.Database.EnsureCreatedAsync();
    await AuthSchemaInitializer.EnsureAuthTablesAsync(db);
    if (app.Environment.IsDevelopment())
        await DemoSeeder.SeedAsync(db);
    await AuthSchemaInitializer.BootstrapAdminAsync(db, app.Configuration, app.Logger);
}

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", async (WindGuardDbContext db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "healthy" })
        : Results.Problem("MySQL neprieinama.", statusCode: 503))
    .AllowAnonymous()
    .WithName("Health")
    .WithTags("Health");

app.MapControllers();
app.Run();
public partial class Program { }
