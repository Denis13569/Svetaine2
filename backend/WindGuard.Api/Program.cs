using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "WindGuard REST API",
        Version = "v1",
        Description = "L1: vėjo parkai (1:N) jėgainės (1:N) gedimų pranešimai. 15 CRUD/LIST operacijų."
    });
});

var connectionString = builder.Configuration.GetConnectionString("WindGuard")
    ?? throw new InvalidOperationException(
        "Nenurodyta duomenų bazės jungtis: ConnectionStrings:WindGuard.");

builder.Services.AddDbContext<WindGuardDbContext>(options =>
    options.UseMySQL(connectionString));

// Intended for the future React/TypeScript L3 client in local development only.
builder.Services.AddCors(options => options.AddPolicy("LocalReact", policy =>
    policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "docs";
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "WindGuard API v1");
    });
    app.UseCors("LocalReact");

    // L1 only: create and fill a disposable local database for demonstration.
    // Subsequent labs should replace EnsureCreated with EF Core migrations.
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<WindGuardDbContext>();
    await database.Database.EnsureCreatedAsync();
    await DemoSeeder.SeedAsync(database);
}

app.MapGet("/health", async (WindGuardDbContext db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "healthy", database = "connected" })
        : Results.Problem("MySQL neprieinama.", statusCode: 503))
    .WithName("Health")
    .WithTags("Health");

app.MapControllers();
app.Run();

public partial class Program { }
