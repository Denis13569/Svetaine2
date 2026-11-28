using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using WindGuard.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options => {
    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

var connection = builder.Configuration.GetConnectionString("WindGuard")
    ?? throw new InvalidOperationException("Nenustatyta ConnectionStrings:WindGuard.");
builder.Services.AddDbContext<WindGuardDbContext>(options => options.UseMySQL(connection));
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new() {
    Title = "WindGuard REST API", Version = "v1",
    Description = "L1: vėjo parkai → jėgainės → gedimų pranešimai."
}));

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => {
        options.RoutePrefix = "docs";
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "WindGuard v1");
    });

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<WindGuardDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DemoSeeder.SeedAsync(db);
}
app.UseStatusCodePages();
app.MapControllers();
app.Run();
public partial class Program { }
